using System.Collections.ObjectModel;
using ExpenseTracker.Models;
using ExpenseTracker.Services;

namespace ExpenseTracker.ViewModels;

public class BudgetsViewModel : BaseViewModel
{
    private static readonly Category OverallOption = new() { Id = 0, Name = "Overall (all expenses)" };

    private int _month = DateTime.Today.Month;
    private int _year = DateTime.Today.Year;
    private Category? _formCategory = OverallOption;
    private string _limitText = string.Empty;
    private Budget? _selectedBudget;
    private string _summaryText = string.Empty;

    public List<KeyValuePair<int, string>> Months => UiHelper.Months;
    public List<int> Years => UiHelper.Years;

    public ObservableCollection<Category> CategoryOptions { get; } = new();
    public ObservableCollection<Budget> Budgets { get; } = new();

    public int Month { get => _month; set { if (SetProperty(ref _month, value)) LoadBudgets(); } }
    public int Year { get => _year; set { if (SetProperty(ref _year, value)) LoadBudgets(); } }
    public Category? FormCategory { get => _formCategory; set => SetProperty(ref _formCategory, value); }
    public string LimitText { get => _limitText; set => SetProperty(ref _limitText, value); }
    public string SummaryText { get => _summaryText; set => SetProperty(ref _summaryText, value); }

    public Budget? SelectedBudget
    {
        get => _selectedBudget;
        set
        {
            if (!SetProperty(ref _selectedBudget, value) || value is null) return;
            FormCategory = value.Category is null
                ? OverallOption
                : CategoryOptions.FirstOrDefault(c => c.Id == value.Category.Id);
            LimitText = value.LimitAmount.ToString("0.##");
        }
    }

    public RelayCommand SaveCommand { get; }
    public RelayCommand DeleteCommand { get; }
    public RelayCommand ClearCommand { get; }

    public BudgetsViewModel()
    {
        SaveCommand = new RelayCommand(Save);
        DeleteCommand = new RelayCommand(Delete, () => SelectedBudget is not null);
        ClearCommand = new RelayCommand(ClearForm);

        AppServices.Transactions.TransactionsChanged += (_, _) => LoadBudgets();
        AppServices.Categories.CategoriesChanged += (_, _) => Refresh();
    }

    public override void Refresh()
    {
        UiHelper.TryRun(() =>
        {
            var selectedId = FormCategory?.Id ?? 0;
            CategoryOptions.Clear();
            CategoryOptions.Add(OverallOption);
            foreach (var c in AppServices.Categories.GetAll())
                CategoryOptions.Add(c);
            FormCategory = CategoryOptions.FirstOrDefault(c => c.Id == selectedId) ?? OverallOption;
        }, "Loading categories");
        LoadBudgets();
    }

    private void LoadBudgets()
    {
        UiHelper.TryRun(() =>
        {
            var budgets = AppServices.Budgets.GetBudgetsWithUsage(Month, Year);
            Budgets.Clear();
            foreach (var b in budgets) Budgets.Add(b);

            int warnings = budgets.Count(b => b.Status == BudgetStatus.Warning);
            int exceeded = budgets.Count(b => b.Status == BudgetStatus.Exceeded);
            SummaryText = budgets.Count == 0
                ? $"No budgets set for {new DateTime(Year, Month, 1):MMMM yyyy}."
                : $"{budgets.Count} budget(s) for {new DateTime(Year, Month, 1):MMMM yyyy}  •  " +
                  $"{budgets.Count - warnings - exceeded} safe, {warnings} warning, {exceeded} exceeded";
        }, "Loading budgets");
    }

    private void Save()
    {
        bool ok = UiHelper.TryRun(() =>
        {
            var limit = UiHelper.ParseAmount(LimitText);
            AppServices.Budgets.Save(Month, Year, FormCategory, limit);
        }, "Save budget");

        if (ok)
        {
            ClearForm();
            LoadBudgets();
        }
    }

    private void Delete()
    {
        if (SelectedBudget is not { } b) return;
        if (!UiHelper.Confirm($"Delete the {b.CategoryName} budget for {b.PeriodText}?", "Delete Budget")) return;

        if (UiHelper.TryRun(() => AppServices.Budgets.Delete(b.Id), "Delete budget"))
        {
            ClearForm();
            LoadBudgets();
        }
    }

    private void ClearForm()
    {
        _selectedBudget = null;
        OnPropertyChanged(nameof(SelectedBudget));
        FormCategory = OverallOption;
        LimitText = string.Empty;
    }
}
