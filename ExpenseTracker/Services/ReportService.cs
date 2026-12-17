using ExpenseTracker.Models;

namespace ExpenseTracker.Services;

/// <summary>Produces monthly and category-wise report data with LINQ.</summary>
public class ReportService
{
    /// <summary>Converts a report period into a date range (tuple + switch expression).</summary>
    public (DateTime From, DateTime To) GetRange(ReportPeriod period, int month, int year)
    {
        var today = DateTime.Today;
        var thisMonth = new DateTime(today.Year, today.Month, 1);

        return period switch
        {
            ReportPeriod.ThisMonth => (thisMonth, thisMonth.AddMonths(1).AddDays(-1)),
            ReportPeriod.LastMonth => (thisMonth.AddMonths(-1), thisMonth.AddDays(-1)),
            ReportPeriod.ThisYear => (new DateTime(today.Year, 1, 1), new DateTime(today.Year, 12, 31)),
            ReportPeriod.SelectedMonth => (new DateTime(year, month, 1), new DateTime(year, month, 1).AddMonths(1).AddDays(-1)),
            _ => throw new ArgumentOutOfRangeException(nameof(period))
        };
    }

    public List<Transaction> InRange(IEnumerable<Transaction> items, DateTime from, DateTime to) =>
        items.Where(t => t.Date >= from && t.Date <= to).ToList();

    /// <summary>Income, expense and net savings for a period.</summary>
    public (decimal Income, decimal Expense, decimal Net) GetSummary(IEnumerable<Transaction> items, DateTime from, DateTime to)
    {
        var range = InRange(items, from, to);
        decimal income = range.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount);
        decimal expense = range.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount);
        return (income, expense, income - expense);
    }

    /// <summary>Category name → total spent (Dictionary).</summary>
    public Dictionary<string, decimal> GetCategoryTotals(IEnumerable<Transaction> items, DateTime from, DateTime to) =>
        items.OfType<ExpenseTransaction>()
             .Where(t => t.Date >= from && t.Date <= to)
             .GroupBy(t => t.Category.Name)
             .ToDictionary(g => g.Key, g => g.Sum(t => t.Amount));

    /// <summary>Category-wise breakdown with share of total and colours for the charts.</summary>
    public List<CategoryTotal> GetCategoryBreakdown(IEnumerable<Transaction> items, DateTime from, DateTime to)
    {
        var expenses = items.OfType<ExpenseTransaction>()
                            .Where(t => t.Date >= from && t.Date <= to)
                            .ToList();

        decimal grandTotal = expenses.Sum(t => t.Amount);
        if (grandTotal == 0)
            return new List<CategoryTotal>();

        var groups = expenses
            .GroupBy(t => new { t.Category.Id, t.Category.Name, t.Category.ColorHex })
            .Select(g => new { g.Key.Name, g.Key.ColorHex, Total = g.Sum(t => t.Amount) })
            .OrderByDescending(x => x.Total)
            .ToList();

        decimal max = groups.Max(g => g.Total);

        return groups.Select(g => new CategoryTotal
        {
            Name = g.Name,
            ColorHex = g.ColorHex,
            Total = g.Total,
            SharePercent = (double)(g.Total / grandTotal * 100m),
            RelativePercent = (double)(g.Total / max * 100m)
        }).ToList();
    }
}
