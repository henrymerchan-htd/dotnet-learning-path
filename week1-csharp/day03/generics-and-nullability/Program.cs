// =====================================================================
//  Day 3: generics (List<T>, Dictionary<TKey,TValue>, constraints)
//         and nullable reference types (string?, !, ?., ??, ??=)
//  Run: dotnet run
// =====================================================================

// ---------------------------------------------------------------------
// 1. Built-in generic collections
// ---------------------------------------------------------------------
Console.WriteLine("=== 1. List<T> and Dictionary<TKey,TValue> ===");
List<int> scores = [90, 85, 70];                          // T = int
scores.Add(100);

Dictionary<string, int> ages = new()                      // TKey = string, TValue = int
{
    ["Ana"] = 30,
    ["Bob"] = 25
};
ages["Cy"] = 41;                                          // add or replace by key

if (ages.TryGetValue("Bob", out int bobAge))              // safe lookup: no exception if missing
{
    Console.WriteLine($"Bob is {bobAge}");
}
Console.WriteLine($"{scores.Count} scores, {ages.Count} people");

// ---------------------------------------------------------------------
// 2. Your own generic method and class
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 2. Generic method + class ===");
Console.WriteLine(FirstOrFallback([5, 6], 0));            // T = int (inferred)
Console.WriteLine(FirstOrFallback(new List<string>(), "none"));   // T = string

var box = new Box<string>("hello");
Console.WriteLine(box.Get().ToUpper());                   // already a string: no cast

// ---------------------------------------------------------------------
// 3. Constraints: limit what T can be
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 3. Constraints ===");
Console.WriteLine(Max(3, 7));                             // int is IComparable<int>
Console.WriteLine(Max("apple", "pear"));                  // string too
// Max(new object(), new object());                       // ❌ object isn't IComparable<object>

var store = new IdStore<Customer>();                      // Customer is a class AND has an Id
store.Add(new Customer { Name = "Ana" });
store.Add(new Customer { Name = "Bob" });
Console.WriteLine(store.Find(2)?.Name);                   // Bob

// ---------------------------------------------------------------------
// 4. Nullable reference types (your new strictNullChecks)
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 4. Nullability ===");
string notNull = "always text";                           // can't be null (compiler warns if you try)
string? maybeNull = FindNickname("Bob");                  // "?" = might be null

// Console.WriteLine(maybeNull.Length);                   // ⚠ warning CS8602: possible null dereference

Console.WriteLine(maybeNull?.Length);                     // ?.  → null instead of crashing
Console.WriteLine(maybeNull ?? "(no nickname)");          // ??  → fallback when null
maybeNull ??= "Bobby";                                    // ??= → assign only if null
Console.WriteLine(maybeNull);

if (FindNickname("Ana") is not null)                      // pattern null check
{
    Console.WriteLine("Ana has a nickname");
}

string? fromConfig = Environment.GetEnvironmentVariable("HOME");
string home = fromConfig!;                                // !  "trust me, it's not null" (use rarely!)
Console.WriteLine($"{notNull}, home length {home.Length}");


// =====================================================================
//  LOCAL FUNCTIONS + TYPES
// =====================================================================

static T FirstOrFallback<T>(List<T> items, T fallback)     // <T> = type placeholder
    => items.Count > 0 ? items[0] : fallback;

static T Max<T>(T a, T b) where T : IComparable<T>        // constraint: T must be comparable
    => a.CompareTo(b) > 0 ? a : b;

static string? FindNickname(string name)                  // returns null when there's none
    => name == "Ana" ? "Annie" : null;

public class Box<T>(T content)                            // a generic class
{
    public T Get() => content;
}

public interface IHasId
{
    int Id { get; set; }
}

public class Customer : IHasId
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;      // default avoids a nullability warning
}

public class IdStore<T> where T : class, IHasId           // T must be a class AND have an Id
{
    private readonly Dictionary<int, T> _items = new();
    private int _nextId = 1;

    public void Add(T item)
    {
        item.Id = _nextId++;                              // allowed thanks to the IHasId constraint
        _items[item.Id] = item;
    }

    public T? Find(int id) => _items.GetValueOrDefault(id);   // null when missing (T is a class)
}
