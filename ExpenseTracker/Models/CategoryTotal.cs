namespace ExpenseTracker.Models;

/// <summary>One row of the category-wise report (also one slice of the pie chart).</summary>
public class CategoryTotal
{
    public string Name { get; init; } = string.Empty;
    public string ColorHex { get; init; } = "#607D8B";
    public decimal Total { get; init; }
    public double SharePercent { get; init; }

    /// <summary>Bar length relative to the largest category (0–100).</summary>
    public double RelativePercent { get; init; }
}
