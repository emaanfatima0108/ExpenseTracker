namespace ExpenseTracker;

/// <summary>Application-wide settings.</summary>
public static class AppSettings
{
    /// <summary>Currency display label (single currency, PKR by default).</summary>
    public static string CurrencySymbol { get; set; } = "Rs.";

    /// <summary>Folder in %LocalAppData% where the database and log file are kept.</summary>
    public static string DataFolder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ExpenseTracker");

    public static string DatabasePath => Path.Combine(DataFolder, "expense_tracker.db");
    public static string LogPath => Path.Combine(DataFolder, "error.log");

    public static string Format(decimal amount) =>
        amount < 0 ? $"-{CurrencySymbol} {Math.Abs(amount):N2}" : $"{CurrencySymbol} {amount:N2}";
}
