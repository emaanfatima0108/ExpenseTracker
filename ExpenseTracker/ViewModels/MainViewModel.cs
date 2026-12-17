namespace ExpenseTracker.ViewModels;

/// <summary>Controls navigation between the five modules.</summary>
public class MainViewModel : BaseViewModel
{
    private BaseViewModel _currentView;
    private string _currentPage = "Dashboard";

    public DashboardViewModel Dashboard { get; } = new();
    public TransactionsViewModel Transactions { get; } = new();
    public CategoriesViewModel Categories { get; } = new();
    public BudgetsViewModel Budgets { get; } = new();
    public ReportsViewModel Reports { get; } = new();

    public BaseViewModel CurrentView
    {
        get => _currentView;
        private set => SetProperty(ref _currentView, value);
    }

    public string CurrentPage
    {
        get => _currentPage;
        private set => SetProperty(ref _currentPage, value);
    }

    public RelayCommand NavigateCommand { get; }

    public MainViewModel()
    {
        _currentView = Dashboard;
        NavigateCommand = new RelayCommand(p => Navigate(p as string ?? "Dashboard"));
        Dashboard.Refresh();
    }

    public void Navigate(string page)
    {
        BaseViewModel target = page switch
        {
            "Transactions" => Transactions,
            "Categories" => Categories,
            "Budgets" => Budgets,
            "Reports" => Reports,
            _ => Dashboard
        };
        target.Refresh();
        CurrentPage = page;
        CurrentView = target;
    }
}
