namespace ExpenseTracker.Data;

/// <summary>Generic CRUD contract implemented by every repository.</summary>
public interface IRepository<T>
{
    List<T> GetAll();
    T? GetById(int id);
    void Add(T item);
    void Update(T item);
    void Delete(int id);
}
