namespace ExpenseTracker.Models;

/// <summary>Kind of transaction. Stored in the database as an integer.</summary>
public enum TransactionType
{
    Income = 0,
    Expense = 1
}

/// <summary>How much of a budget has been used.</summary>
public enum BudgetStatus
{
    Safe,       // below 80 %
    Warning,    // 80 % – 99 %
    Exceeded    // 100 % or more
}

/// <summary>Time period shown in the Reports screen.</summary>
public enum ReportPeriod
{
    ThisMonth,
    LastMonth,
    ThisYear,
    SelectedMonth
}
