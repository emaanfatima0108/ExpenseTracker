# Personal Expense Tracker

A WPF desktop application (C#, .NET 8, SQLite) built from the project proposal by
Adeeba Malik (FA23-BSE-005) and Emaan Fatima (FA23-BSE-027).

## How to run on Windows

### Option A – Visual Studio 2022 (recommended)
1. Install **Visual Studio 2022 Community** with the **".NET desktop development"** workload
   (this includes the .NET 8 SDK).
2. Unzip this folder and double-click **`ExpenseTracker.sln`**.
3. Press **F5** (or the green ▶ Start button).
   The first build downloads the `Microsoft.Data.Sqlite` NuGet package, so you need internet once.
   After that the app works fully offline.

### Option B – Command line
1. Install the **.NET 8 SDK** from https://dotnet.microsoft.com/download/dotnet/8.0
2. Open a terminal in this folder and run:
   ```
   dotnet run --project ExpenseTracker
   ```

### Make a standalone .exe (optional)
```
dotnet publish ExpenseTracker -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```
The .exe is created in `ExpenseTracker\bin\Release\net8.0-windows\win-x64\publish\`.

## Where the data is stored
`%LocalAppData%\ExpenseTracker\expense_tracker.db` (SQLite database)
`%LocalAppData%\ExpenseTracker\error.log` (technical error log)

To start fresh, close the app and delete `expense_tracker.db`. You can open the database with
**DB Browser for SQLite** to inspect the tables.

## Project structure

```
ExpenseTracker/
  Models/       Transaction (abstract), IncomeTransaction, ExpenseTransaction, Category, Budget,
                CategoryTotal, Enums, BudgetLimitException (+ BudgetAlertEventArgs)
  Data/         DatabaseHelper, IRepository<T>, TransactionRepository, CategoryRepository,
                BudgetRepository, DbConvert
  Services/     TransactionService, CategoryService, BudgetService, ReportService,
                CsvExportService, Logger, AppServices
  ViewModels/   BaseViewModel, RelayCommand, MainViewModel, DashboardViewModel,
                TransactionsViewModel, CategoriesViewModel, BudgetsViewModel, ReportsViewModel, UiHelper
  Views/        DashboardView, TransactionsView, CategoriesView, BudgetsView, ReportsView (XAML)
  Converters/   Currency, BudgetStatus→colour, TransactionType→colour, Hex→brush, etc.
  Controls/     PieChart (drawn with WPF geometry, no chart library needed)
  App.xaml      Styles, colours, global exception handler
  MainWindow    Sidebar navigation
```

## Functional requirements → where they are implemented

| ID | Feature | Where |
|---|---|---|
| FR-01/02/03 | Totals, 10 recent transactions, budget % | Dashboard |
| FR-04–09 | Add / edit / delete (with confirmation), search, filter, validation | Transactions screen, `TransactionService` |
| FR-10–12 | Default categories, add / rename / recolour / delete, reassign on delete | Categories screen, `CategoryService` |
| FR-13–15 | Overall or per-category monthly budgets, spent/remaining/%, 80% & 100% alerts | Budgets screen, `BudgetService` |
| FR-16–18 | Monthly summary, category-wise report, table + pie + bar charts | Reports screen, `ReportService` |
| FR-19 | Local SQLite storage | `DatabaseHelper`, repositories |
| FR-20 | Export to CSV | Transactions and Reports screens, `CsvExportService` |

## Advanced C# concepts → where to find them

| Concept | Example in code |
|---|---|
| Encapsulation | `Transaction.Amount`, `Category.Name`, `Budget.Month` setters validate values |
| Inheritance | `IncomeTransaction` / `ExpenseTransaction` : `Transaction`; all view-models : `BaseViewModel` |
| Polymorphism | `GetSignedAmount()` / `GetDisplayText()` overrides; `IRepository<T>` implementations |
| Properties | auto, validated, computed (`Budget.Remaining`, `PercentUsed`), change-notifying (view-models) |
| Collections | `List<T>`, `ObservableCollection<T>`, `Dictionary<string, decimal>` (`ReportService.GetCategoryTotals`) |
| Enums | `TransactionType`, `BudgetStatus`, `ReportPeriod` |
| Tuples | `GetSummary()` → `(Income, Expense, Balance)`; `GetUsage()` → `(Spent, Remaining, PercentUsed)`; `GetRange()` |
| LINQ | search/filter, grouping by category, totals, recent 10 |
| Pattern matching | `BudgetService.GetStatus` (relational), `Transaction.IsLarge` (property pattern), type patterns, `catch … when` filters |
| Exception handling | `UiHelper.TryRun`, custom `BudgetLimitException`, `App.OnUnhandledException`, `using` for connections/streams |
| File & database | parameterized SQLite CRUD; CSV via `StreamWriter`; log via `File.AppendAllText` |
| Data binding | every view; `INotifyPropertyChanged`; value converters |
| Events | `TransactionAdded`, `TransactionsChanged`, `BudgetThresholdReached`, WPF `PreviewKeyDown` (Delete key) |

## Notes
- Amounts are stored as exact decimal text in SQLite (no floating-point rounding), satisfying NFR-04.
- A seventh default category, **Salary**, was added so income transactions have a category to use.
- Dates in the future are rejected; expenses above Rs. 10,000 are highlighted in the grid.
- Category budgets in one month cannot add up to more than that month's overall budget
  (this raises the custom `BudgetLimitException`).
