using ExpenseTracker.Data;
using ExpenseTracker.Models;

namespace ExpenseTracker.Services;

/// <summary>Monthly budgets: usage calculation, status and threshold notifications.</summary>
public class BudgetService
{
    private readonly BudgetRepository _repository;
    private readonly TransactionService _transactionService;

    /// <summary>Raised when an expense pushes a budget to 80 % or 100 %.</summary>
    public event EventHandler<BudgetAlertEventArgs>? BudgetThresholdReached;

    public event EventHandler? BudgetsChanged;

    public BudgetService(BudgetRepository repository, TransactionService transactionService)
    {
        _repository = repository;
        _transactionService = transactionService;

        // Subscribe to the custom event: re-check budgets whenever a transaction is added.
        _transactionService.TransactionAdded += OnTransactionAdded;
    }

    /// <summary>Pattern matching with relational patterns.</summary>
    public static BudgetStatus GetStatus(double percentUsed) => percentUsed switch
    {
        >= 100 => BudgetStatus.Exceeded,
        >= 80 => BudgetStatus.Warning,
        _ => BudgetStatus.Safe
    };

    /// <summary>Returns spent, remaining and percent used as a tuple.</summary>
    public (decimal Spent, decimal Remaining, double PercentUsed) GetUsage(Budget budget, IEnumerable<Transaction> transactions)
    {
        decimal spent = SpentFor(budget, transactions);
        decimal remaining = budget.LimitAmount - spent;
        double percent = budget.LimitAmount == 0 ? 0 : (double)(spent / budget.LimitAmount * 100m);
        return (spent, remaining, percent);
    }

    private static decimal SpentFor(Budget budget, IEnumerable<Transaction> transactions) =>
        transactions
            .OfType<ExpenseTransaction>()
            .Where(t => t.Date.Month == budget.Month && t.Date.Year == budget.Year)
            .Where(t => budget.Category is null || t.Category.Id == budget.Category.Id)
            .Sum(t => t.Amount);

    /// <summary>Budgets for a month with Spent and Status filled in.</summary>
    public List<Budget> GetBudgetsWithUsage(int month, int year)
    {
        var budgets = _repository.GetByMonth(month, year);
        var transactions = _transactionService.GetAll();
        foreach (var b in budgets)
            Fill(b, transactions);
        return budgets;
    }

    /// <summary>The overall budget for a month (or null if none is set).</summary>
    public Budget? GetOverallBudget(int month, int year, List<Transaction>? transactions = null)
    {
        var budget = _repository.Find(month, year, null);
        if (budget is not null)
            Fill(budget, transactions ?? _transactionService.GetAll());
        return budget;
    }

    private void Fill(Budget b, IEnumerable<Transaction> transactions)
    {
        var (spent, _, percent) = GetUsage(b, transactions);
        b.Spent = spent;
        b.Status = GetStatus(percent);
    }

    /// <summary>Creates a new budget or updates the existing one for the same month and category.</summary>
    public Budget Save(int month, int year, Category? category, decimal limit)
    {
        if (category is { Id: <= 0 })
            category = null; // the "Overall" placeholder

        var budget = _repository.Find(month, year, category?.Id) ?? new Budget();
        budget.Month = month;
        budget.Year = year;
        budget.Category = category;
        budget.LimitAmount = limit;   // validates > 0

        CheckAgainstOverall(budget);

        if (budget.Id == 0) _repository.Add(budget);
        else _repository.Update(budget);

        BudgetsChanged?.Invoke(this, EventArgs.Empty);
        return budget;
    }

    /// <summary>Rule: category budgets in a month cannot add up to more than the overall budget.</summary>
    private void CheckAgainstOverall(Budget budget)
    {
        var monthBudgets = _repository.GetByMonth(budget.Month, budget.Year)
                                      .Where(b => b.Id != budget.Id)
                                      .ToList();

        var overall = budget.IsOverall ? budget : monthBudgets.FirstOrDefault(b => b.IsOverall);
        if (overall is null) return;

        decimal categoryTotal = monthBudgets.Where(b => !b.IsOverall).Sum(b => b.LimitAmount)
                              + (budget.IsOverall ? 0 : budget.LimitAmount);

        if (categoryTotal > overall.LimitAmount)
            throw new BudgetLimitException(
                $"Category budgets for {budget.PeriodText} would total {AppSettings.Format(categoryTotal)}, " +
                $"which is more than the overall budget of {AppSettings.Format(overall.LimitAmount)}.", budget);
    }

    public void Delete(int id)
    {
        _repository.Delete(id);
        BudgetsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Event handler: raises BudgetThresholdReached when an expense crosses 80 % or 100 %.</summary>
    private void OnTransactionAdded(object? sender, Transaction t)
    {
        if (t is not ExpenseTransaction expense)
            return;

        try
        {
            var transactions = _transactionService.GetAll();
            var affected = _repository.GetByMonth(expense.Date.Month, expense.Date.Year)
                                      .Where(b => b.Category is null || b.Category.Id == expense.Category.Id);

            foreach (var budget in affected)
            {
                Fill(budget, transactions);
                double percentBefore = (double)((budget.Spent - expense.Amount) / budget.LimitAmount * 100m);
                var before = GetStatus(percentBefore);

                if (budget.Status > before)
                    BudgetThresholdReached?.Invoke(this, new BudgetAlertEventArgs(budget, budget.Status));
            }
        }
        catch (Exception ex)
        {
            Logger.Write(ex, "Budget check after adding a transaction");
        }
    }
}
