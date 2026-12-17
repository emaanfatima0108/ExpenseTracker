using ExpenseTracker.Data;
using ExpenseTracker.Models;

namespace ExpenseTracker.Services;

/// <summary>Business rules for transactions: validation, totals, search and filtering.</summary>
public class TransactionService
{
    private readonly TransactionRepository _repository;

    /// <summary>Raised after a new transaction is saved.</summary>
    public event EventHandler<Transaction>? TransactionAdded;

    /// <summary>Raised after any add, edit or delete so screens can refresh.</summary>
    public event EventHandler? TransactionsChanged;

    public TransactionService(TransactionRepository repository) => _repository = repository;

    public List<Transaction> GetAll() => _repository.GetAll();

    /// <summary>Factory: builds the correct derived class for the chosen type.</summary>
    public static Transaction Create(TransactionType type, decimal amount, DateTime? date,
                                     Category? category, string? description)
    {
        Transaction t = type switch
        {
            TransactionType.Income => new IncomeTransaction(),
            TransactionType.Expense => new ExpenseTransaction(),
            _ => throw new ArgumentException("Please choose Income or Expense.")
        };

        t.Amount = amount;                       // setter validates > 0
        t.Date = date ?? throw new ArgumentException("Please select a valid date.");
        t.Category = category ?? throw new ArgumentException("Please select a category.");
        t.Description = description ?? string.Empty;
        Validate(t);
        return t;
    }

    public static void Validate(Transaction t)
    {
        if (t.Amount <= 0)
            throw new ArgumentException("Amount must be greater than zero.");
        if (t.Category is null || t.Category.Id <= 0)
            throw new ArgumentException("Please select a category.");
        if (t.Date.Year < 2000)
            throw new ArgumentException("Date must be in the year 2000 or later.");
        if (t.Date.Date > DateTime.Today)
            throw new ArgumentException("Date cannot be in the future.");
        if (t.Description.Length > 200)
            throw new ArgumentException("Description must be 200 characters or fewer.");
    }

    public void Add(Transaction t)
    {
        Validate(t);
        _repository.Add(t);
        OnTransactionAdded(t);
        OnTransactionsChanged();
    }

    public void Update(Transaction t)
    {
        Validate(t);
        _repository.Update(t);
        OnTransactionsChanged();
    }

    public void Delete(int id)
    {
        _repository.Delete(id);
        OnTransactionsChanged();
    }

    protected virtual void OnTransactionAdded(Transaction t) => TransactionAdded?.Invoke(this, t);
    protected virtual void OnTransactionsChanged() => TransactionsChanged?.Invoke(this, EventArgs.Empty);

    // ------------------------------------------------------------------
    //  Calculations (LINQ + tuples)
    // ------------------------------------------------------------------

    public (decimal Income, decimal Expense, decimal Balance) GetSummary(IEnumerable<Transaction> items)
    {
        var list = items as IList<Transaction> ?? items.ToList();
        decimal income = list.OfType<IncomeTransaction>().Sum(t => t.Amount);
        decimal expense = list.OfType<ExpenseTransaction>().Sum(t => t.Amount);
        return (income, expense, income - expense);
    }

    /// <summary>Polymorphic balance: each object returns its own signed amount.</summary>
    public decimal GetBalance(IEnumerable<Transaction> items) => items.Sum(t => t.GetSignedAmount());

    public List<Transaction> GetRecent(IEnumerable<Transaction> items, int count = 10) =>
        items.OrderByDescending(t => t.Date).ThenByDescending(t => t.Id).Take(count).ToList();

    /// <summary>Search by keyword and filter by type, category and date range.</summary>
    public List<Transaction> Search(IEnumerable<Transaction> items, string? keyword,
                                    TransactionType? type, Category? category,
                                    DateTime? from, DateTime? to)
    {
        var query = items;

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var k = keyword.Trim();
            query = query.Where(t => t.Description.Contains(k, StringComparison.OrdinalIgnoreCase)
                                  || t.CategoryName.Contains(k, StringComparison.OrdinalIgnoreCase));
        }
        if (type is not null)
            query = query.Where(t => t.Type == type);
        if (category is { Id: > 0 })
            query = query.Where(t => t.Category.Id == category.Id);
        if (from is not null)
            query = query.Where(t => t.Date >= from.Value.Date);
        if (to is not null)
            query = query.Where(t => t.Date <= to.Value.Date);

        return query.OrderByDescending(t => t.Date).ThenByDescending(t => t.Id).ToList();
    }
}
