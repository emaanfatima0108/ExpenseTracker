namespace ExpenseTracker.Models;

/// <summary>A spending/income category such as Food or Transportation.</summary>
public class Category
{
    private string _name = string.Empty;
    private string _colorHex = "#607D8B";

    public int Id { get; set; }

    /// <summary>Encapsulation: the name can never be empty and is always trimmed.</summary>
    public string Name
    {
        get => _name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Category name cannot be empty.");
            if (value.Trim().Length > 40)
                throw new ArgumentException("Category name must be 40 characters or fewer.");
            _name = value.Trim();
        }
    }

    /// <summary>Colour used in reports, e.g. "#FF7043".</summary>
    public string ColorHex
    {
        get => _colorHex;
        set => _colorHex = string.IsNullOrWhiteSpace(value) ? "#607D8B" : value;
    }

    public bool IsDefault { get; set; }

    /// <summary>Number of transactions using this category (runtime only, not stored).</summary>
    public int UsageCount { get; set; }

    public Category() { }

    public Category(string name, string colorHex = "#607D8B", bool isDefault = false)
    {
        Name = name;
        ColorHex = colorHex;
        IsDefault = isDefault;
    }

    public override string ToString() => Name;

    // Two Category objects with the same Id are the same category.
    // This lets ComboBox.SelectedItem match objects loaded at different times.
    public override bool Equals(object? obj) => obj is Category other && other.Id == Id;
    public override int GetHashCode() => Id.GetHashCode();
}
