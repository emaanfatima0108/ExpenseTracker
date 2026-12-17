using System.Collections.ObjectModel;
using ExpenseTracker.Models;
using ExpenseTracker.Services;
using Microsoft.Win32;

namespace ExpenseTracker.ViewModels;

public class TransactionsViewModel : BaseViewModel
{
    private List<Transaction> _all = new();

    // ---- form fields ----
    private TransactionType _formType = TransactionType.Expense;
    private string _amountText = string.Empty;
    private DateTime? _formDate = DateTime.Today;
    private Category? _formCategory;
    private string _formDescription = string.Empty;
    private Transaction? _selectedTransaction;
    private string _errorMessage = string.Empty;

    // ---- filters ----
    private string _searchText = string.Empty;
    private string _filterType = "All";
    private Category? _filterCategory;
    private DateTime? _fromDate;
    private DateTime? _toDate;
    private string _resultText = string.Empty;

    public TransactionType[] TransactionTypes { get; } = Enum.GetValues<TransactionType>();
    public string[] FilterTypes { get; } = { "All", "Income", "Expense" };

    public ObservableCollection<Category> Categories { get; } = new();
    public ObservableCollection<Category> FilterCategories { get; } = new();
    public ObservableCollection<Transaction> Transactions { get; } = new();

    private static readonly Category AllCategories = new() { Id = 0, Name = "All categories" };

    public TransactionType FormType { get => _formType; set => SetProperty(ref _formType, value); }
    public string AmountText { get => _amountText; set { SetProperty(ref _amountText, value); ErrorMessage = string.Empty; } }
    public DateTime? FormDate { get => _formDate; set => SetProperty(ref _formDate, value); }
    public Category? FormCategory { get => _formCategory; set => SetProperty(ref _formCategory, value); }
    public string FormDescription { get => _formDescription; set => SetProperty(ref _formDescription, value); }
    public string ErrorMessage { get => _errorMessage; set => SetProperty(ref _errorMessage, value); }
    public string ResultText { get => _resultText; set => SetProperty(ref _resultText, value); }

    public bool IsEditing => SelectedTransaction is not null;
    public string FormTitle => IsEditing ? "Edit Transaction" : "Add Transaction";

    public Transaction? SelectedTransaction
    {
        get => _selectedTransaction;
        set
        {
            if (!SetProperty(ref _selectedTransaction, value)) return;
            if (value is not null) LoadIntoForm(value);
            OnPropertyChanged(nameof(IsEditing));
            OnPropertyChanged(nameof(FormTitle));
        }
    }

    // Filters re-run the search as soon as they change (search-as-you-type).
    public string SearchText { get => _searchText; set { if (SetProperty(ref _searchText, value)) ApplyFilter(); } }
    public string FilterType { get => _filterType; set { if (SetProperty(ref _filterType, value)) ApplyFilter(); } }
    public Category? FilterCategory { get => _filterCategory; set { if (SetProperty(ref _filterCategory, value)) ApplyFilter(); } }
    public DateTime? FromDate { get => _fromDate; set { if (SetProperty(ref _fromDate, value)) ApplyFilter(); } }
    public DateTime? ToDate { get => _toDate; set { if (SetProperty(ref _toDate, value)) ApplyFilter(); } }

    public RelayCommand AddCommand { get; }
    public RelayCommand UpdateCommand { get; }
    public RelayCommand DeleteCommand { get; }
    public RelayCommand ClearFormCommand { get; }
    public RelayCommand ClearFiltersCommand { get; }
    public RelayCommand ExportCommand { get; }

    public TransactionsViewModel()
    {
        AddCommand = new RelayCommand(Add);
        UpdateCommand = new RelayCommand(Update, () => IsEditing);
        DeleteCommand = new RelayCommand(Delete, () => IsEditing);
        ClearFormCommand = new RelayCommand(ClearForm);
        ClearFiltersCommand = new RelayCommand(ClearFilters);
        ExportCommand = new RelayCommand(Export, () => Transactions.Count > 0);

        AppServices.Categories.CategoriesChanged += (_, _) => Refresh();
    }

    public override void Refresh()
    {
        UiHelper.TryRun(() =>
        {
            var selectedFormId = FormCategory?.Id;
            var selectedFilterId = FilterCategory?.Id;

            var cats = AppServices.Categories.GetAll();
            Categories.Clear();
            FilterCategories.Clear();
            FilterCategories.Add(AllCategories);
            foreach (var c in cats)
            {
                Categories.Add(c);
                FilterCategories.Add(c);
            }
            FormCategory = Categories.FirstOrDefault(c => c.Id == selectedFormId);
            _filterCategory = FilterCategories.FirstOrDefault(c => c.Id == selectedFilterId) ?? AllCategories;
            OnPropertyChanged(nameof(FilterCategory));

            _all = AppServices.Transactions.GetAll();
            ApplyFilter();
        }, "Loading transactions");
    }

    private void ApplyFilter()
    {
        TransactionType? type = FilterType switch
        {
            "Income" => TransactionType.Income,
            "Expense" => TransactionType.Expense,
            _ => null
        };

        var results = AppServices.Transactions.Search(_all, SearchText, type, FilterCategory, FromDate, ToDate);

        Transactions.Clear();
        foreach (var t in results)
            Transactions.Add(t);

        var (income, expense, balance) = AppServices.Transactions.GetSummary(results);
        ResultText = $"{results.Count} of {_all.Count} transactions   |   Income {AppSettings.Format(income)}   " +
                     $"Expense {AppSettings.Format(expense)}   Net {AppSettings.Format(balance)}";
    }

    private Transaction BuildFromForm()
    {
        var amount = UiHelper.ParseAmount(AmountText);
        return TransactionService.Create(FormType, amount, FormDate, FormCategory, FormDescription);
    }

    private void Add()
    {
        ErrorMessage = string.Empty;
        bool ok = UiHelper.TryRun(() =>
        {
            var t = BuildFromForm();
            AppServices.Transactions.Add(t);
        }, "Save transaction");

        if (ok)
        {
            ClearForm();
            Refresh();
        }
    }

    private void Update()
    {
        if (SelectedTransaction is null) return;
        int id = SelectedTransaction.Id;

        bool ok = UiHelper.TryRun(() =>
        {
            var t = BuildFromForm();   // may switch Income <-> Expense, so build a new object
            t.Id = id;
            AppServices.Transactions.Update(t);
        }, "Update transaction");

        if (ok)
        {
            ClearForm();
            Refresh();
        }
    }

    private void Delete()
    {
        if (SelectedTransaction is not { } t) return;
        if (!UiHelper.Confirm($"Delete this transaction?\n\n{t.GetDisplayText()}\n{t.Type}: {AppSettings.Format(t.Amount)}",
                              "Delete Transaction"))
            return;

        if (UiHelper.TryRun(() => AppServices.Transactions.Delete(t.Id), "Delete transaction"))
        {
            ClearForm();
            Refresh();
        }
    }

    /// <summary>Called from the view when the Delete key is pressed in the grid.</summary>
    public void DeleteSelected() => Delete();

    private void LoadIntoForm(Transaction t)
    {
        FormType = t.Type;
        AmountText = t.Amount.ToString("0.##");
        FormDate = t.Date;
        FormCategory = Categories.FirstOrDefault(c => c.Id == t.Category.Id);
        FormDescription = t.Description;
    }

    private void ClearForm()
    {
        _selectedTransaction = null;
        OnPropertyChanged(nameof(SelectedTransaction));
        OnPropertyChanged(nameof(IsEditing));
        OnPropertyChanged(nameof(FormTitle));
        FormType = TransactionType.Expense;
        AmountText = string.Empty;
        FormDate = DateTime.Today;
        FormDescription = string.Empty;
        ErrorMessage = string.Empty;
    }

    private void ClearFilters()
    {
        _searchText = string.Empty; OnPropertyChanged(nameof(SearchText));
        _filterType = "All"; OnPropertyChanged(nameof(FilterType));
        _filterCategory = AllCategories; OnPropertyChanged(nameof(FilterCategory));
        _fromDate = null; OnPropertyChanged(nameof(FromDate));
        _toDate = null; OnPropertyChanged(nameof(ToDate));
        ApplyFilter();
    }

    private void Export()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Export transactions to CSV",
            Filter = "CSV files (*.csv)|*.csv",
            FileName = $"transactions_{DateTime.Today:yyyy-MM-dd}.csv"
        };
        if (dialog.ShowDialog() != true) return;

        int count = 0;
        if (UiHelper.TryRun(() => count = AppServices.CsvExport.Export(Transactions, dialog.FileName), "CSV export"))
            UiHelper.Info($"{count} transaction(s) exported to:\n{dialog.FileName}", "Export Complete");
    }
}
