// =====================================================================
//  Day 3 BUILD: an IRepository<T> interface with an in-memory
//  implementation for the library domain.
//  (Week 2's LibraryApi reuses the same idea behind a Web API.)
//  Run: dotnet run
// =====================================================================

IRepository<Book> books = new InMemoryRepository<Book>();      // code depends on the INTERFACE
IRepository<Member> members = new InMemoryRepository<Member>(); // same class, different T

books.Add(new Book { Title = "Clean Code", Author = "Robert C. Martin" });
books.Add(new Book { Title = "Dune", Author = "Frank Herbert" });
members.Add(new Member { Name = "Ana" });

Console.WriteLine("All books:");
foreach (Book b in books.GetAll())
{
    Console.WriteLine($"  #{b.Id} {b.Title} by {b.Author}");
}

Book? dune = books.GetById(2);
Console.WriteLine($"GetById(2): {dune?.Title}");
Console.WriteLine($"GetById(99): {books.GetById(99)?.Title ?? "(not found)"}");   // null → fallback

dune!.Title = "Dune (Deluxe)";                                 // ! : we know id 2 exists
Console.WriteLine($"Update: {books.Update(dune)}");             // True
Console.WriteLine($"Delete 1: {books.Delete(1)}");              // True
Console.WriteLine($"Delete 1 again: {books.Delete(1)}");        // False: already gone
Console.WriteLine($"Books left: {books.GetAll().Count}, members: {members.GetAll().Count}");


// =====================================================================
//  TYPES
// =====================================================================

// Anything stored in a repository must have an Id (the "T extends { id: number }" of C#).
public interface IEntity
{
    int Id { get; set; }
}

public class Book : IEntity
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
}

public class Member : IEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

// The contract: WHAT a repository can do.
public interface IRepository<T> where T : class, IEntity
{
    IReadOnlyList<T> GetAll();
    T? GetById(int id);           // null when not found
    T Add(T entity);              // returns it with its new Id
    bool Update(T entity);        // false when not found
    bool Delete(int id);          // false when not found
}

// The implementation: HOW (a Dictionary Id → item).
public class InMemoryRepository<T> : IRepository<T> where T : class, IEntity
{
    private readonly Dictionary<int, T> _items = new();
    private int _nextId = 1;

    public IReadOnlyList<T> GetAll() => _items.Values.ToList();   // a copy, so callers can't change ours

    public T? GetById(int id) => _items.GetValueOrDefault(id);

    public T Add(T entity)
    {
        entity.Id = _nextId++;    // the repository, not the caller, decides the Id
        _items[entity.Id] = entity;
        return entity;
    }

    public bool Update(T entity)
    {
        if (!_items.ContainsKey(entity.Id)) return false;
        _items[entity.Id] = entity;
        return true;
    }

    public bool Delete(int id) => _items.Remove(id);
}
