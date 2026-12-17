using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ExpenseTracker.ViewModels;

/// <summary>Implements INotifyPropertyChanged once so every view-model inherits it.</summary>
public abstract class BaseViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    /// <summary>Reloads data from the database. Called when the screen is opened.</summary>
    public virtual void Refresh() { }
}
