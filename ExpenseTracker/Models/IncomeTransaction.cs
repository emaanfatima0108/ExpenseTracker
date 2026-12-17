namespace ExpenseTracker.Models;

public class IncomeTransaction : Transaction
{
    public override TransactionType Type => TransactionType.Income;

    public override decimal GetSignedAmount() => Amount;
}
