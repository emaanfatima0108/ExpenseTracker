using System.Globalization;

namespace ExpenseTracker.Data;

/// <summary>
/// Helpers that convert between C# types and the text stored in SQLite.
/// Money is stored as TEXT so the C# decimal value is kept exactly (no floating-point rounding).
/// </summary>
internal static class DbConvert
{
    public const string DateFormat = "yyyy-MM-dd";

    public static string ToDb(decimal value) => value.ToString(CultureInfo.InvariantCulture);
    public static string ToDb(DateTime value) => value.ToString(DateFormat, CultureInfo.InvariantCulture);

    public static decimal ToDecimal(object value) =>
        decimal.Parse(Convert.ToString(value, CultureInfo.InvariantCulture)!, NumberStyles.Number, CultureInfo.InvariantCulture);

    public static DateTime ToDate(string value) =>
        DateTime.ParseExact(value, DateFormat, CultureInfo.InvariantCulture);
}
