using ExpenseTracker.Models;
using Microsoft.Data.Sqlite;

namespace ExpenseTracker.Data;

/// <summary>
/// Creates the SQLite database file and tables on first launch and
/// hands out open connections to the repositories.
/// </summary>
public class DatabaseHelper
{
    private readonly string _connectionString;

    public string DatabasePath { get; }

    public DatabaseHelper(string databasePath)
    {
        DatabasePath = databasePath;
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate
        }.ToString();
    }

    /// <summary>Opens a connection with foreign-key checks switched on.</summary>
    public SqliteConnection CreateConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();
        return connection;
    }

    /// <summary>Creates tables (if missing) and inserts the default categories.</summary>
    public void Initialize()
    {
        var folder = Path.GetDirectoryName(DatabasePath);
        if (!string.IsNullOrEmpty(folder))
            Directory.CreateDirectory(folder);

        using var connection = CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS Categories (
                Id        INTEGER PRIMARY KEY AUTOINCREMENT,
                Name      TEXT    NOT NULL UNIQUE COLLATE NOCASE,
                ColorHex  TEXT    NOT NULL DEFAULT '#607D8B',
                IsDefault INTEGER NOT NULL DEFAULT 0
            );

            CREATE TABLE IF NOT EXISTS Transactions (
                Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                Type        INTEGER NOT NULL CHECK (Type IN (0, 1)),
                Amount      TEXT    NOT NULL CHECK (CAST(Amount AS REAL) > 0),
                Date        TEXT    NOT NULL,
                CategoryId  INTEGER NOT NULL REFERENCES Categories(Id),
                Description TEXT    NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS Budgets (
                Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                Month       INTEGER NOT NULL CHECK (Month BETWEEN 1 AND 12),
                Year        INTEGER NOT NULL,
                CategoryId  INTEGER NULL REFERENCES Categories(Id) ON DELETE CASCADE,
                LimitAmount TEXT    NOT NULL CHECK (CAST(LimitAmount AS REAL) > 0)
            );

            CREATE INDEX IF NOT EXISTS IX_Transactions_Date     ON Transactions(Date);
            CREATE INDEX IF NOT EXISTS IX_Transactions_Category ON Transactions(CategoryId);
            """;
        cmd.ExecuteNonQuery();

        SeedDefaultCategories(connection);
    }

    private static void SeedDefaultCategories(SqliteConnection connection)
    {
        using var count = connection.CreateCommand();
        count.CommandText = "SELECT COUNT(*) FROM Categories;";
        if (Convert.ToInt64(count.ExecuteScalar()) > 0)
            return;

        // Six expense categories from the proposal + one for income.
        var defaults = new List<Category>
        {
            new("Food",           "#FF7043", true),
            new("Education",      "#42A5F5", true),
            new("Shopping",       "#AB47BC", true),
            new("Transportation", "#26A69A", true),
            new("Bills",          "#FFB300", true),
            new("Entertainment",  "#EC407A", true),
            new("Salary",         "#66BB6A", true)
        };

        using var tx = connection.BeginTransaction();
        foreach (var c in defaults)
        {
            using var insert = connection.CreateCommand();
            insert.Transaction = tx;
            insert.CommandText = "INSERT INTO Categories (Name, ColorHex, IsDefault) VALUES ($name, $color, 1);";
            insert.Parameters.AddWithValue("$name", c.Name);
            insert.Parameters.AddWithValue("$color", c.ColorHex);
            insert.ExecuteNonQuery();
        }
        tx.Commit();
    }
}
