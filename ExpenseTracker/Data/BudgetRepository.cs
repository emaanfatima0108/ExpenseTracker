using ExpenseTracker.Models;
using Microsoft.Data.Sqlite;

namespace ExpenseTracker.Data;

public class BudgetRepository : IRepository<Budget>
{
    private const string SelectSql = """
        SELECT b.Id, b.Month, b.Year, b.LimitAmount,
               c.Id, c.Name, c.ColorHex, c.IsDefault
        FROM Budgets b
        LEFT JOIN Categories c ON c.Id = b.CategoryId
        """;

    private readonly DatabaseHelper _db;

    public BudgetRepository(DatabaseHelper db) => _db = db;

    public List<Budget> GetAll() => Query(SelectSql + " ORDER BY b.Year DESC, b.Month DESC;");

    public List<Budget> GetByMonth(int month, int year) =>
        Query(SelectSql + " WHERE b.Month = $m AND b.Year = $y ORDER BY (c.Id IS NOT NULL), c.Name;",
              ("$m", month), ("$y", year));

    public Budget? GetById(int id) =>
        Query(SelectSql + " WHERE b.Id = $id;", ("$id", id)).FirstOrDefault();

    /// <summary>Finds the budget for a month and category (null category = overall budget).</summary>
    public Budget? Find(int month, int year, int? categoryId) =>
        GetByMonth(month, year).FirstOrDefault(b => b.Category?.Id == categoryId);

    public void Add(Budget b)
    {
        using var connection = _db.CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Budgets (Month, Year, CategoryId, LimitAmount)
            VALUES ($m, $y, $cat, $limit);
            SELECT last_insert_rowid();
            """;
        AddParameters(cmd, b);
        b.Id = Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Update(Budget b)
    {
        using var connection = _db.CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "UPDATE Budgets SET Month = $m, Year = $y, CategoryId = $cat, LimitAmount = $limit WHERE Id = $id;";
        AddParameters(cmd, b);
        cmd.Parameters.AddWithValue("$id", b.Id);
        cmd.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        using var connection = _db.CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM Budgets WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    private static void AddParameters(SqliteCommand cmd, Budget b)
    {
        cmd.Parameters.AddWithValue("$m", b.Month);
        cmd.Parameters.AddWithValue("$y", b.Year);
        cmd.Parameters.AddWithValue("$cat", (object?)b.Category?.Id ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$limit", DbConvert.ToDb(b.LimitAmount));
    }

    private List<Budget> Query(string sql, params (string Name, object Value)[] parameters)
    {
        var list = new List<Budget>();
        using var connection = _db.CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in parameters)
            cmd.Parameters.AddWithValue(name, value);

        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new Budget
            {
                Id = r.GetInt32(0),
                Month = r.GetInt32(1),
                Year = r.GetInt32(2),
                LimitAmount = DbConvert.ToDecimal(r.GetValue(3)),
                Category = r.IsDBNull(4) ? null : new Category
                {
                    Id = r.GetInt32(4),
                    Name = r.GetString(5),
                    ColorHex = r.GetString(6),
                    IsDefault = r.GetInt32(7) == 1
                }
            });
        }
        return list;
    }
}
