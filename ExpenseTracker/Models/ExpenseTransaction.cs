namespace ExpenseTracker.Models;

public class ExpenseTransaction : Transaction
{
    public override TransactionType Type => TransactionType.Expense;

    public override decimal GetSignedAmount() => -Amount;

    public override string GetDisplayText() => $"{base.GetDisplayText()} ({CategoryName})";
}
