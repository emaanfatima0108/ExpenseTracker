using ExpenseTracker.Models;
using Microsoft.Data.Sqlite;

namespace ExpenseTracker.Data;

public class TransactionRepository : IRepository<Transaction>
{
    private const string SelectSql = """
        SELECT t.Id, t.Type, t.Amount, t.Date, t.Description,
               c.Id, c.Name, c.ColorHex, c.IsDefault
        FROM Transactions t
        JOIN Categories c ON c.Id = t.CategoryId
        """;

    private readonly DatabaseHelper _db;

    public TransactionRepository(DatabaseHelper db) => _db = db;

    public List<Transaction> GetAll()
    {
        var list = new List<Transaction>();
        using var connection = _db.CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = SelectSql + " ORDER BY t.Date DESC, t.Id DESC;";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            list.Add(Map(reader));
        return list;
    }

    public Transaction? GetById(int id)
    {
        using var connection = _db.CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = SelectSql + " WHERE t.Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? Map(reader) : null;
    }

    public void Add(Transaction t)
    {
        using var connection = _db.CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Transactions (Type, Amount, Date, CategoryId, Description)
            VALUES ($type, $amount, $date, $categoryId, $desc);
            SELECT last_insert_rowid();
            """;
        AddParameters(cmd, t);
        t.Id = Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Update(Transaction t)
    {
        using var connection = _db.CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            UPDATE Transactions
            SET Type = $type, Amount = $amount, Date = $date, CategoryId = $categoryId, Description = $desc
            WHERE Id = $id;
            """;
        AddParameters(cmd, t);
        cmd.Parameters.AddWithValue("$id", t.Id);
        if (cmd.ExecuteNonQuery() == 0)
            throw new InvalidOperationException("The transaction no longer exists.");
    }

    public void Delete(int id)
    {
        using var connection = _db.CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM Transactions WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    /// <summary>Parameterized queries prevent SQL injection.</summary>
    private static void AddParameters(SqliteCommand cmd, Transaction t)
    {
        cmd.Parameters.AddWithValue("$type", (int)t.Type);
        cmd.Parameters.AddWithValue("$amount", DbConvert.ToDb(t.Amount));
        cmd.Parameters.AddWithValue("$date", DbConvert.ToDb(t.Date));
        cmd.Parameters.AddWithValue("$categoryId", t.Category.Id);
        cmd.Parameters.AddWithValue("$desc", t.Description);
    }

    /// <summary>Pattern matching: the stored type decides which derived class is created.</summary>
    private static Transaction Map(SqliteDataReader r)
    {
        var type = (TransactionType)r.GetInt32(1);
        Transaction t = type switch
        {
            TransactionType.Income => new IncomeTransaction(),
            TransactionType.Expense => new ExpenseTransaction(),
            _ => throw new InvalidDataException($"Unknown transaction type {(int)type} in database.")
        };

        t.Id = r.GetInt32(0);
        t.Amount = DbConvert.ToDecimal(r.GetValue(2));
        t.Date = DbConvert.ToDate(r.GetString(3));
        t.Description = r.GetString(4);
        t.Category = new Category
        {
            Id = r.GetInt32(5),
            Name = r.GetString(6),
            ColorHex = r.GetString(7),
            IsDefault = r.GetInt32(8) == 1
        };
        return t;
    }
}
