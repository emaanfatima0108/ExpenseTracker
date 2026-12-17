namespace ExpenseTracker.Models;

/// <summary>
/// A monthly spending limit. Category == null means an overall budget
/// that covers all expenses in the month.
/// </summary>
public class Budget
{
    private int _month = DateTime.Today.Month;
    private int _year = DateTime.Today.Year;
    private decimal _limitAmount;

    public int Id { get; set; }

    public int Month
    {
        get => _month;
        set
        {
            if (value is < 1 or > 12)
                throw new ArgumentException("Month must be between 1 and 12.");
            _month = value;
        }
    }

    public int Year
    {
        get => _year;
        set
        {
            if (value is < 2000 or > 2100)
                throw new ArgumentException("Year must be between 2000 and 2100.");
            _year = value;
        }
    }

    public Category? Category { get; set; }

    public decimal LimitAmount
    {
        get => _limitAmount;
        set
        {
            if (value <= 0)
                throw new ArgumentException("Budget limit must be greater than zero.");
            _limitAmount = decimal.Round(value, 2);
        }
    }

    // ---- Runtime values filled in by BudgetService (not stored in the database) ----
    public decimal Spent { get; set; }
    public BudgetStatus Status { get; set; }

    // ---- Read-only computed properties ----
    public decimal Remaining => LimitAmount - Spent;
    public double PercentUsed => LimitAmount == 0 ? 0 : (double)(Spent / LimitAmount * 100m);
    public double ProgressValue => Math.Min(PercentUsed, 100);
    public bool IsOverall => Category is null;
    public string CategoryName => Category?.Name ?? "Overall (all expenses)";
    public string PeriodText => new DateTime(Year, Month, 1).ToString("MMMM yyyy");
}
