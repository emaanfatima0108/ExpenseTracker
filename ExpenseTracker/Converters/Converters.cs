using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using ExpenseTracker.Models;

namespace ExpenseTracker.Converters;

/// <summary>decimal → "Rs. 1,234.00"</summary>
public class CurrencyConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is decimal d ? AppSettings.Format(d) : string.Empty;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

/// <summary>BudgetStatus → colour (green / amber / red). Used for progress bars and badges.</summary>
public class BudgetStatusToBrushConverter : IValueConverter
{
    private static readonly Brush Safe = Freeze(new SolidColorBrush(Color.FromRgb(0x22, 0xA0, 0x6B)));
    private static readonly Brush Warning = Freeze(new SolidColorBrush(Color.FromRgb(0xF5, 0x9E, 0x0B)));
    private static readonly Brush Exceeded = Freeze(new SolidColorBrush(Color.FromRgb(0xDC, 0x26, 0x26)));

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value switch
    {
        BudgetStatus.Exceeded => Exceeded,
        BudgetStatus.Warning => Warning,
        _ => Safe
    };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;

    private static Brush Freeze(Brush b) { b.Freeze(); return b; }
}

/// <summary>TransactionType → green for income, red for expense.</summary>
public class TransactionTypeToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is TransactionType.Income
            ? new SolidColorBrush(Color.FromRgb(0x16, 0xA3, 0x4A))
            : new SolidColorBrush(Color.FromRgb(0xDC, 0x26, 0x26));

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

/// <summary>"#FF7043" → SolidColorBrush</summary>
public class HexToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        try
        {
            if (value is string hex && !string.IsNullOrWhiteSpace(hex))
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        }
        catch (FormatException) { }
        return Brushes.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

/// <summary>decimal → red if negative, dark otherwise (for balances).</summary>
public class SignToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is decimal d && d < 0
            ? new SolidColorBrush(Color.FromRgb(0xDC, 0x26, 0x26))
            : new SolidColorBrush(Color.FromRgb(0x0F, 0x17, 0x2A));

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

/// <summary>bool → Visible/Collapsed; pass "Invert" as parameter to reverse.</summary>
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        bool flag = value is true;
        if (parameter is "Invert") flag = !flag;
        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

/// <summary>ReportPeriod enum → readable text.</summary>
public class PeriodToTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value switch
    {
        ReportPeriod.ThisMonth => "This month",
        ReportPeriod.LastMonth => "Last month",
        ReportPeriod.ThisYear => "This year",
        ReportPeriod.SelectedMonth => "Choose a month…",
        _ => value?.ToString() ?? string.Empty
    };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

/// <summary>True when the bound string equals the parameter (used to highlight the active menu item).</summary>
public class EqualsConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        Equals(value?.ToString(), parameter?.ToString());

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
