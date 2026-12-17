using System.Globalization;
using System.Text;
using ExpenseTracker.Models;

namespace ExpenseTracker.Services;

/// <summary>Writes transactions to a CSV file using StreamWriter.</summary>
public class CsvExportService
{
    public int Export(IEnumerable<Transaction> transactions, string filePath)
    {
        int count = 0;
        // UTF-8 with BOM so Excel opens it correctly.
        using var writer = new StreamWriter(filePath, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        writer.WriteLine("Id,Date,Type,Category,Description,Amount");

        foreach (var t in transactions)
        {
            writer.WriteLine(string.Join(",",
                t.Id.ToString(CultureInfo.InvariantCulture),
                t.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                t.Type.ToString(),
                Escape(t.CategoryName),
                Escape(t.Description),
                t.Amount.ToString("0.00", CultureInfo.InvariantCulture)));
            count++;
        }
        return count;
    }

    /// <summary>Quotes a value if it contains a comma, quote or new line.</summary>
    private static string Escape(string value)
    {
        if (value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0)
            return value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
