namespace ExpenseTracker.Services;

/// <summary>Writes technical error details to a plain-text log file.</summary>
public static class Logger
{
    private static readonly object _lock = new();

    public static void Write(Exception ex, string? context = null)
    {
        try
        {
            Directory.CreateDirectory(AppSettings.DataFolder);
            var entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {context ?? "Error"}{Environment.NewLine}" +
                        $"{ex}{Environment.NewLine}{new string('-', 60)}{Environment.NewLine}";
            lock (_lock)
                File.AppendAllText(AppSettings.LogPath, entry);
        }
        catch
        {
            // Logging must never crash the application.
        }
    }
}
