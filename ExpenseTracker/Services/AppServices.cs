using ExpenseTracker.Data;

namespace ExpenseTracker.Services;

/// <summary>Creates the single shared instance of every service when the app starts.</summary>
public static class AppServices
{
    public static DatabaseHelper Database { get; private set; } = null!;
    public static TransactionService Transactions { get; private set; } = null!;
    public static CategoryService Categories { get; private set; } = null!;
    public static BudgetService Budgets { get; private set; } = null!;
    public static ReportService Reports { get; private set; } = null!;
    public static CsvExportService CsvExport { get; private set; } = null!;

    public static void Initialize(string databasePath)
    {
        Database = new DatabaseHelper(databasePath);
        Database.Initialize();

        Transactions = new TransactionService(new TransactionRepository(Database));
        Categories = new CategoryService(new CategoryRepository(Database));
        Budgets = new BudgetService(new BudgetRepository(Database), Transactions);
        Reports = new ReportService();
        CsvExport = new CsvExportService();
    }
}
