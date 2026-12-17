using System.Collections.ObjectModel;
using ExpenseTracker.Models;
using ExpenseTracker.Services;
using Microsoft.Win32;

namespace ExpenseTracker.ViewModels;

public class ReportsViewModel : BaseViewModel
{
    private ReportPeriod _period = ReportPeriod.ThisMonth;
    private int _month = DateTime.Today.Month;
    private int _year = DateTime.Today.Year;
    private decimal _income, _expense, _net;
    private string _periodText = string.Empty;
    private List<CategoryTotal> _chartData = new();
    private List<Transaction> _periodTransactions = new();
    private bool _hasData;

    public ReportPeriod[] Periods { get; } = Enum.GetValues<ReportPeriod>();
    public List<KeyValuePair<int, string>> Months => UiHelper.Months;
    public List<int> Years => UiHelper.Years;

    public ReportPeriod Period
    {
        get => _period;
        set
        {
            if (!SetProperty(ref _period, value)) return;
            OnPropertyChanged(nameof(IsMonthPickerEnabled));
            Refresh();
        }
    }
    public int Month { get => _month; set { if (SetProperty(ref _month, value)) Refresh(); } }
    public int Year { get => _year; set { if (SetProperty(ref _year, value)) Refresh(); } }
    public bool IsMonthPickerEnabled => Period == ReportPeriod.SelectedMonth;

    public decimal Income { get => _income; set => SetProperty(ref _income, value); }
    public decimal Expense { get => _expense; set => SetProperty(ref _expense, value); }
    public decimal Net { get => _net; set => SetProperty(ref _net, value); }
    public string PeriodText { get => _periodText; set => SetProperty(ref _periodText, value); }
    public bool HasData { get => _hasData; set => SetProperty(ref _hasData, value); }

    public ObservableCollection<CategoryTotal> CategoryTotals { get; } = new();

    /// <summary>A new list each time, so the pie chart redraws.</summary>
    public List<CategoryTotal> ChartData { get => _chartData; set => SetProperty(ref _chartData, value); }

    public RelayCommand ExportCommand { get; }

    public ReportsViewModel()
    {
        ExportCommand = new RelayCommand(Export, () => _periodTransactions.Count > 0);
        AppServices.Transactions.TransactionsChanged += (_, _) => Refresh();
        AppServices.Categories.CategoriesChanged += (_, _) => Refresh();
    }

    public override void Refresh()
    {
        UiHelper.TryRun(() =>
        {
            var reports = AppServices.Reports;
            var all = AppServices.Transactions.GetAll();
            var (from, to) = reports.GetRange(Period, Month, Year);

            PeriodText = Period == ReportPeriod.ThisYear
                ? $"{from:dd MMM yyyy} – {to:dd MMM yyyy}"
                : from.ToString("MMMM yyyy");

            (Income, Expense, Net) = reports.GetSummary(all, from, to);
            _periodTransactions = reports.InRange(all, from, to);

            var breakdown = reports.GetCategoryBreakdown(all, from, to);
            CategoryTotals.Clear();
            foreach (var row in breakdown) CategoryTotals.Add(row);
            ChartData = breakdown;
            HasData = breakdown.Count > 0;
        }, "Building report");
    }

    private void Export()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Export report transactions to CSV",
            Filter = "CSV files (*.csv)|*.csv",
            FileName = $"report_{PeriodText.Replace(' ', '_').Replace("–", "to")}.csv"
        };
        if (dialog.ShowDialog() != true) return;

        int count = 0;
        if (UiHelper.TryRun(() => count = AppServices.CsvExport.Export(
                _periodTransactions.OrderBy(t => t.Date), dialog.FileName), "CSV export"))
            UiHelper.Info($"{count} transaction(s) exported to:\n{dialog.FileName}", "Export Complete");
    }
}
