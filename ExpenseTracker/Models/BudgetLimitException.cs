namespace ExpenseTracker.Models;

/// <summary>Custom exception for budget rule violations.</summary>
public class BudgetLimitException : Exception
{
    public Budget? Budget { get; }

    public BudgetLimitException(string message, Budget? budget = null) : base(message)
    {
        Budget = budget;
    }
}

/// <summary>Data sent with the BudgetThresholdReached event.</summary>
public class BudgetAlertEventArgs : EventArgs
{
    public Budget Budget { get; }
    public BudgetStatus Status { get; }

    public BudgetAlertEventArgs(Budget budget, BudgetStatus status)
    {
        Budget = budget;
        Status = status;
    }

    public string Message => Status switch
    {
        BudgetStatus.Exceeded =>
            $"You have exceeded your {Budget.CategoryName} budget for {Budget.PeriodText}.\n" +
            $"Spent {AppSettings.Format(Budget.Spent)} of {AppSettings.Format(Budget.LimitAmount)} ({Budget.PercentUsed:F0}%).",
        BudgetStatus.Warning =>
            $"You have used {Budget.PercentUsed:F0}% of your {Budget.CategoryName} budget for {Budget.PeriodText}.\n" +
            $"Remaining: {AppSettings.Format(Budget.Remaining)}.",
        _ => string.Empty
    };
}
