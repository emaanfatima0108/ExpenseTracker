namespace ExpenseTracker.Models;

/// <summary>
/// Abstract base class for every income or expense record.
/// IncomeTransaction and ExpenseTransaction inherit from it (inheritance)
/// and override GetSignedAmount / GetDisplayText (polymorphism).
/// </summary>
public abstract class Transaction
{
    private decimal _amount;
    private string _description = string.Empty;

    public int Id { get; set; }

    /// <summary>Encapsulation: an amount must always be greater than zero.</summary>
    public decimal Amount
    {
        get => _amount;
        set
        {
            if (value <= 0)
                throw new ArgumentException("Amount must be greater than zero.");
            if (value > 999_999_999m)
                throw new ArgumentException("Amount is too large.");
            _amount = decimal.Round(value, 2);
        }
    }

    public DateTime Date { get; set; } = DateTime.Today;

    public Category Category { get; set; } = null!;

    public string Description
    {
        get => _description;
        set => _description = value?.Trim() ?? string.Empty;
    }

    public abstract TransactionType Type { get; }

    /// <summary>Positive for income, negative for expense.</summary>
    public abstract decimal GetSignedAmount();

    public virtual string GetDisplayText() => $"{Date:dd MMM yyyy} - {Description}";

    /// <summary>Property pattern: an expense above 10,000 is highlighted in the grid.</summary>
    public bool IsLarge => this is ExpenseTransaction { Amount: > 10_000m };

    /// <summary>Read-only computed properties used by the DataGrid.</summary>
    public string CategoryName => Category?.Name ?? "(none)";
    public string TypeText => Type.ToString();
}
