using System.Windows;
using ExpenseTracker.Models;
using ExpenseTracker.Services;
using Microsoft.Data.Sqlite;

namespace ExpenseTracker.ViewModels;

/// <summary>Runs an action and turns exceptions into friendly messages (structured exception handling).</summary>
public static class UiHelper
{
    public static bool TryRun(Action action, string operation)
    {
        try
        {
            action();
            return true;
        }
        catch (BudgetLimitException ex)
        {
            MessageBox.Show(ex.Message, "Budget Rule", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (ArgumentException ex)
        {
            MessageBox.Show(ex.Message, "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(ex.Message, "Not Allowed", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19) // constraint violation
        {
            Logger.Write(ex, operation);
            MessageBox.Show("This change breaks a database rule (for example a duplicate name or a record that is still in use).",
                            "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (SqliteException ex)
        {
            Logger.Write(ex, operation);
            MessageBox.Show($"The {operation.ToLower()} could not be completed. Please try again.",
                            "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Logger.Write(ex, operation);
            MessageBox.Show($"File error: {ex.Message}", "File Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        return false;
    }

    public static bool Confirm(string message, string title = "Please Confirm") =>
        MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    public static void Info(string message, string title = "Personal Expense Tracker") =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);

    /// <summary>Parses an amount typed by the user (accepts commas like 1,500.50).</summary>
    public static decimal ParseAmount(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Please enter an amount.");
        if (!decimal.TryParse(text.Trim(), System.Globalization.NumberStyles.Number,
                              System.Globalization.CultureInfo.CurrentCulture, out var amount))
            throw new ArgumentException("Amount must be a number, for example 1500 or 1500.50.");
        if (amount <= 0)
            throw new ArgumentException("Amount must be greater than zero.");
        return amount;
    }

    public static List<KeyValuePair<int, string>> Months { get; } =
        Enumerable.Range(1, 12)
                  .Select(m => new KeyValuePair<int, string>(m, new DateTime(2000, m, 1).ToString("MMMM")))
                  .ToList();

    public static List<int> Years { get; } =
        Enumerable.Range(DateTime.Today.Year - 5, 7).Reverse().ToList();
}
