using ExpenseTracker.Models;
using Microsoft.Data.Sqlite;

namespace ExpenseTracker.Data;

public class CategoryRepository : IRepository<Category>
{
    private readonly DatabaseHelper _db;

    public CategoryRepository(DatabaseHelper db) => _db = db;

    public List<Category> GetAll()
    {
        var list = new List<Category>();
        using var connection = _db.CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT c.Id, c.Name, c.ColorHex, c.IsDefault,
                   (SELECT COUNT(*) FROM Transactions t WHERE t.CategoryId = c.Id) AS UsageCount
            FROM Categories c
            ORDER BY c.Name COLLATE NOCASE;
            """;
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            list.Add(Map(reader));
        return list;
    }

    public Category? GetById(int id)
    {
        using var connection = _db.CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT c.Id, c.Name, c.ColorHex, c.IsDefault,
                   (SELECT COUNT(*) FROM Transactions t WHERE t.CategoryId = c.Id) AS UsageCount
            FROM Categories c WHERE c.Id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", id);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? Map(reader) : null;
    }

    public void Add(Category item)
    {
        using var connection = _db.CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Categories (Name, ColorHex, IsDefault) VALUES ($name, $color, $isDefault);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$name", item.Name);
        cmd.Parameters.AddWithValue("$color", item.ColorHex);
        cmd.Parameters.AddWithValue("$isDefault", item.IsDefault ? 1 : 0);
        item.Id = Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Update(Category item)
    {
        using var connection = _db.CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "UPDATE Categories SET Name = $name, ColorHex = $color WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$name", item.Name);
        cmd.Parameters.AddWithValue("$color", item.ColorHex);
        cmd.Parameters.AddWithValue("$id", item.Id);
        cmd.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        using var connection = _db.CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM Categories WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public bool NameExists(string name, int excludeId = 0)
    {
        using var connection = _db.CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM Categories WHERE Name = $name COLLATE NOCASE AND Id <> $id;";
        cmd.Parameters.AddWithValue("$name", name.Trim());
        cmd.Parameters.AddWithValue("$id", excludeId);
        return Convert.ToInt64(cmd.ExecuteScalar()) > 0;
    }

    public int CountUsage(int categoryId)
    {
        using var connection = _db.CreateConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM Transactions WHERE CategoryId = $id;";
        cmd.Parameters.AddWithValue("$id", categoryId);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    /// <summary>Moves all transactions of one category to another, then deletes the old category (in one DB transaction).</summary>
    public void ReassignAndDelete(int fromCategoryId, int toCategoryId)
    {
        using var connection = _db.CreateConnection();
        using var tx = connection.BeginTransaction();
        try
        {
            using (var move = connection.CreateCommand())
            {
                move.Transaction = tx;
                move.CommandText = "UPDATE Transactions SET CategoryId = $to WHERE CategoryId = $from;";
                move.Parameters.AddWithValue("$to", toCategoryId);
                move.Parameters.AddWithValue("$from", fromCategoryId);
                move.ExecuteNonQuery();
            }
            using (var delete = connection.CreateCommand())
            {
                delete.Transaction = tx;
                delete.CommandText = "DELETE FROM Categories WHERE Id = $id;";
                delete.Parameters.AddWithValue("$id", fromCategoryId);
                delete.ExecuteNonQuery();
            }
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    private static Category Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0),
        Name = r.GetString(1),
        ColorHex = r.GetString(2),
        IsDefault = r.GetInt32(3) == 1,
        UsageCount = r.GetInt32(4)
    };
}
