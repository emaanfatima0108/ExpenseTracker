using System.Collections.ObjectModel;
using ExpenseTracker.Models;
using ExpenseTracker.Services;

namespace ExpenseTracker.ViewModels;

public class CategoriesViewModel : BaseViewModel
{
    private Category? _selectedCategory;
    private string _newName = string.Empty;
    private string _newColor = "#42A5F5";
    private string _editName = string.Empty;
    private string _editColor = "#42A5F5";
    private Category? _reassignTarget;

    public ObservableCollection<Category> Categories { get; } = new();
    public ObservableCollection<Category> ReassignOptions { get; } = new();

    /// <summary>Colours the user can pick for a category.</summary>
    public List<string> Palette { get; } = new()
    {
        "#EF5350", "#FF7043", "#FFB300", "#FDD835", "#9CCC65", "#66BB6A", "#26A69A", "#26C6DA",
        "#42A5F5", "#5C6BC0", "#7E57C2", "#AB47BC", "#EC407A", "#8D6E63", "#78909C", "#607D8B"
    };

    public string NewName { get => _newName; set => SetProperty(ref _newName, value); }
    public string NewColor { get => _newColor; set => SetProperty(ref _newColor, value); }
    public string EditName { get => _editName; set => SetProperty(ref _editName, value); }
    public string EditColor { get => _editColor; set => SetProperty(ref _editColor, value); }
    public Category? ReassignTarget { get => _reassignTarget; set => SetProperty(ref _reassignTarget, value); }

    public bool HasSelection => SelectedCategory is not null;
    public bool SelectedIsUsed => SelectedCategory is { UsageCount: > 0 };

    public Category? SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (!SetProperty(ref _selectedCategory, value)) return;
            EditName = value?.Name ?? string.Empty;
            EditColor = value?.ColorHex ?? "#42A5F5";
            ReassignOptions.Clear();
            if (value is not null)
                foreach (var c in Categories.Where(c => c.Id != value.Id))
                    ReassignOptions.Add(c);
            ReassignTarget = null;
            OnPropertyChanged(nameof(HasSelection));
            OnPropertyChanged(nameof(SelectedIsUsed));
        }
    }

    public RelayCommand AddCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand DeleteCommand { get; }
    public RelayCommand PickNewColorCommand { get; }
    public RelayCommand PickEditColorCommand { get; }

    public CategoriesViewModel()
    {
        AddCommand = new RelayCommand(Add, () => !string.IsNullOrWhiteSpace(NewName));
        SaveCommand = new RelayCommand(Save, () => HasSelection);
        DeleteCommand = new RelayCommand(Delete, () => HasSelection);
        PickNewColorCommand = new RelayCommand(p => NewColor = p as string ?? NewColor);
        PickEditColorCommand = new RelayCommand(p => EditColor = p as string ?? EditColor);
    }

    public override void Refresh()
    {
        UiHelper.TryRun(() =>
        {
            var selectedId = SelectedCategory?.Id;
            Categories.Clear();
            foreach (var c in AppServices.Categories.GetAll())
                Categories.Add(c);

            _selectedCategory = null;
            SelectedCategory = Categories.FirstOrDefault(c => c.Id == selectedId);
        }, "Loading categories");
    }

    private void Add()
    {
        if (UiHelper.TryRun(() => AppServices.Categories.Add(NewName, NewColor), "Add category"))
        {
            NewName = string.Empty;
            Refresh();
        }
    }

    private void Save()
    {
        if (SelectedCategory is not { } cat) return;
        if (UiHelper.TryRun(() => AppServices.Categories.Update(cat, EditName, EditColor), "Rename category"))
            Refresh();
    }

    private void Delete()
    {
        if (SelectedCategory is not { } cat) return;

        int used = cat.UsageCount;
        string message = used switch
        {
            0 => $"Delete the category \"{cat.Name}\"?",
            _ when ReassignTarget is null =>
                $"\"{cat.Name}\" is used by {used} transaction(s).\n\nChoose a category under \"Move its transactions to\" first, then delete again.",
            _ => $"Move {used} transaction(s) from \"{cat.Name}\" to \"{ReassignTarget.Name}\" and delete \"{cat.Name}\"?\n\nAny budgets for \"{cat.Name}\" will also be removed."
        };

        if (used > 0 && ReassignTarget is null)
        {
            UiHelper.Info(message, "Category In Use");
            return;
        }
        if (!UiHelper.Confirm(message, "Delete Category")) return;

        if (UiHelper.TryRun(() => AppServices.Categories.Delete(cat, ReassignTarget), "Delete category"))
        {
            _selectedCategory = null;
            Refresh();
        }
    }
}
