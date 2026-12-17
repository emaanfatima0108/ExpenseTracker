using System.Windows;
using System.Windows.Threading;
using ExpenseTracker.Models;
using ExpenseTracker.Services;
using ExpenseTracker.ViewModels;
using Microsoft.Data.Sqlite;

namespace ExpenseTracker;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Last line of defence: log any unexpected error instead of crashing.
        DispatcherUnhandledException += OnUnhandledException;

        try
        {
            AppServices.Initialize(AppSettings.DatabasePath);
        }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException)
        {
            Logger.Write(ex, "Database initialisation");
            MessageBox.Show($"The database could not be opened or created.\n\n{ex.Message}\n\nLocation: {AppSettings.DatabasePath}",
                            "Startup Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        // Custom event: show a warning when a budget reaches 80 % or 100 %.
        AppServices.Budgets.BudgetThresholdReached += OnBudgetThresholdReached;

        var window = new MainWindow { DataContext = new MainViewModel() };
        MainWindow = window;
        window.Show();
    }

    private void OnBudgetThresholdReached(object? sender, BudgetAlertEventArgs e)
    {
        var (title, icon) = e.Status switch
        {
            BudgetStatus.Exceeded => ("Budget Exceeded", MessageBoxImage.Error),
            _ => ("Budget Warning", MessageBoxImage.Warning)
        };
        MessageBox.Show(e.Message, title, MessageBoxButton.OK, icon);
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Logger.Write(e.Exception, "Unhandled exception");
        MessageBox.Show("Something went wrong, but your data is safe.\n\n" + e.Exception.Message +
                        $"\n\nDetails were written to:\n{AppSettings.LogPath}",
                        "Unexpected Error", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
