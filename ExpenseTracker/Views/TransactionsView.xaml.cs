using System.Windows.Controls;
using System.Windows.Input;
using ExpenseTracker.ViewModels;

namespace ExpenseTracker.Views;

public partial class TransactionsView : UserControl
{
    public TransactionsView()
    {
        InitializeComponent();
        Loaded += (_, _) => AmountBox.Focus();
    }

    /// <summary>Standard WPF event handling: Delete key removes the selected transaction.</summary>
    private void TransactionsGrid_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Delete && DataContext is TransactionsViewModel { IsEditing: true } vm)
        {
            vm.DeleteSelected();
            e.Handled = true;
        }
    }
}
