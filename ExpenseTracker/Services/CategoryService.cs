using ExpenseTracker.Data;
using ExpenseTracker.Models;

namespace ExpenseTracker.Services;

/// <summary>Rules for adding, renaming and deleting categories.</summary>
public class CategoryService
{
    private readonly CategoryRepository _repository;

    public event EventHandler? CategoriesChanged;

    public CategoryService(CategoryRepository repository) => _repository = repository;

    public List<Category> GetAll() => _repository.GetAll();

    public Category Add(string name, string colorHex)
    {
        var category = new Category(name, colorHex);   // validates name
        if (_repository.NameExists(category.Name))
            throw new ArgumentException($"A category named \"{category.Name}\" already exists.");

        _repository.Add(category);
        OnChanged();
        return category;
    }

    public void Update(Category category, string newName, string colorHex)
    {
        if (string.IsNullOrWhiteSpace(newName))
            throw new ArgumentException("Category name cannot be empty.");
        if (_repository.NameExists(newName, category.Id))
            throw new ArgumentException($"A category named \"{newName.Trim()}\" already exists.");

        category.Name = newName;
        category.ColorHex = colorHex;
        _repository.Update(category);
        OnChanged();
    }

    public int CountUsage(Category category) => _repository.CountUsage(category.Id);

    /// <summary>
    /// Deletes a category. If transactions still use it, they must be moved to
    /// <paramref name="reassignTo"/>; otherwise an exception explains why it cannot be deleted.
    /// </summary>
    public void Delete(Category category, Category? reassignTo = null)
    {
        int used = _repository.CountUsage(category.Id);

        if (used == 0)
        {
            _repository.Delete(category.Id);
        }
        else
        {
            if (reassignTo is null || reassignTo.Id <= 0)
                throw new InvalidOperationException(
                    $"\"{category.Name}\" is used by {used} transaction(s). Choose another category to move them to before deleting.");
            if (reassignTo.Id == category.Id)
                throw new InvalidOperationException("Choose a different category to move the transactions to.");

            _repository.ReassignAndDelete(category.Id, reassignTo.Id);
        }
        OnChanged();
    }

    private void OnChanged() => CategoriesChanged?.Invoke(this, EventArgs.Empty);
}
