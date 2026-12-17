using System.Collections.ObjectModel;
using ExpenseTracker.Models;
using ExpenseTracker.Services;

namespace ExpenseTracker.ViewModels;

public class DashboardViewModel : BaseViewModel
{
    private decimal _totalIncome, _totalExpense, _balance, _monthIncome, _monthExpense;
    private bool _hasBudget;
    private double _budgetPercent;
    private BudgetStatus _budgetStatus;
    private string _budgetText = string.Empty;
    private int _transactionCount;

    public decimal TotalIncome { get => _totalIncome; set => SetProperty(ref _totalIncome, value); }
    public decimal TotalExpense { get => _totalExpense; set => SetProperty(ref _totalExpense, value); }
    public decimal Balance { get => _balance; set => SetProperty(ref _balance, value); }
    public decimal MonthIncome { get => _monthIncome; set => SetProperty(ref _monthIncome, value); }
    public decimal MonthExpense { get => _monthExpense; set => SetProperty(ref _monthExpense, value); }
    public int TransactionCount
    {
        get => _transactionCount;
        set { if (SetProperty(ref _transactionCount, value)) OnPropertyChanged(nameof(HasTransactions)); }
    }
    public bool HasTransactions => TransactionCount > 0;

    public bool HasBudget { get => _hasBudget; set => SetProperty(ref _hasBudget, value); }
    public double BudgetPercent { get => _budgetPercent; set => SetProperty(ref _budgetPercent, value); }
    public BudgetStatus BudgetStatus { get => _budgetStatus; set => SetProperty(ref _budgetStatus, value); }
    public string BudgetText { get => _budgetText; set => SetProperty(ref _budgetText, value); }

    public string MonthTitle => DateTime.Today.ToString("MMMM yyyy");

    public ObservableCollection<Transaction> RecentTransactions { get; } = new();
    public ObservableCollection<Budget> MonthBudgets { get; } = new();

    public DashboardViewModel()
    {
        // Custom events keep the dashboard up to date automatically.
        AppServices.Transactions.TransactionsChanged += (_, _) => Refresh();
        AppServices.Budgets.BudgetsChanged += (_, _) => Refresh();
        AppServices.Categories.CategoriesChanged += (_, _) => Refresh();
    }

    public override void Refresh()
    {
        UiHelper.TryRun(() =>
        {
            var all = AppServices.Transactions.GetAll();
            TransactionCount = all.Count;

            var (income, expense, balance) = AppServices.Transactions.GetSummary(all);
            TotalIncome = income;
            TotalExpense = expense;
            Balance = balance;

            var today = DateTime.Today;
            var thisMonth = all.Where(t => t.Date.Month == today.Month && t.Date.Year == today.Year).ToList();
            (MonthIncome, MonthExpense, _) = AppServices.Transactions.GetSummary(thisMonth);

            RecentTransactions.Clear();
            foreach (var t in AppServices.Transactions.GetRecent(all, 10))
                RecentTransactions.Add(t);

            var budgets = AppServices.Budgets.GetBudgetsWithUsage(today.Month, today.Year);
            MonthBudgets.Clear();
            foreach (var b in budgets) MonthBudgets.Add(b);

            var overall = budgets.FirstOrDefault(b => b.IsOverall);
            HasBudget = overall is not null;
            if (overall is not null)
            {
                BudgetPercent = overall.PercentUsed;
                BudgetStatus = overall.Status;
                BudgetText = $"{AppSettings.Format(overall.Spent)} of {AppSettings.Format(overall.LimitAmount)} used " +
                             $"({overall.PercentUsed:F0}%) — {AppSettings.Format(overall.Remaining)} remaining";
            }
            else
            {
                BudgetPercent = 0;
                BudgetStatus = BudgetStatus.Safe;
                BudgetText = budgets.Count > 0
                    ? "No overall budget set for this month. Category budgets are shown below."
                    : "No budget set for this month. Open Budgets to set a monthly limit.";
            }
        }, "Dashboard load");
    }
}
