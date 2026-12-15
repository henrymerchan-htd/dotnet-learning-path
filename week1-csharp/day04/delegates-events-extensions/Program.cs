// =====================================================================
//  Day 4: lambdas, Func / Action, delegates, events,
//         extension methods and C# 14 extension members
//  Run: dotnet run
// =====================================================================

// ---------------------------------------------------------------------
// 1. Lambdas stored in Func / Action variables
//    Func<in..., out> → returns a value (LAST type = return type)
//    Action<in...>    → returns nothing
// ---------------------------------------------------------------------
Console.WriteLine("=== 1. Func / Action ===");
Func<int, int, int> add = (a, b) => a + b;
Func<int, bool> isEven = n => n % 2 == 0;
Action<string> log = message => Console.WriteLine($"[log] {message}");

log($"2 + 3 = {add(2, 3)}");
log($"Is 7 even? {isEven(7)}");

// ---------------------------------------------------------------------
// 2. Passing behaviour into a method (callbacks)
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 2. Functions as parameters ===");
List<int> numbers = [-3, 4, 7, 10, -1, 12];
Console.WriteLine(string.Join(", ", Filter(numbers, isEven)));       // a stored lambda
Console.WriteLine(string.Join(", ", Filter(numbers, n => n > 5)));   // an inline lambda
Console.WriteLine(string.Join(", ", Filter(numbers, IsPositive)));   // a normal method

// ---------------------------------------------------------------------
// 3. A custom delegate type (the older style; Func/Action usually replace it)
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 3. Custom delegate ===");
PriceRule blackFriday = price => price * 0.7m;
PriceRule memberDiscount = price => price - 5m;
Console.WriteLine(ApplyRules(100m, [blackFriday, memberDiscount]));  // 65.0

// ---------------------------------------------------------------------
// 4. Events (≈ Node's EventEmitter): subscribers get notified
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 4. Events ===");
var library = new Library();

library.BookReturned += (sender, e) => Console.WriteLine($"Email: '{e.Title}' was returned");   // subscribe
library.BookReturned += (sender, e) => Console.WriteLine($"Waitlist: notify next reader of '{e.Title}'");

library.Return("Dune");                     // both subscribers run

// ---------------------------------------------------------------------
// 5. Extension methods: add methods to a type you don't own
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 5. Extension methods ===");
Console.WriteLine("   ".IsBlank());          // True, looks like a built-in string method
Console.WriteLine("hello".Shout());          // HELLO!
Console.WriteLine(numbers.SumOfSquares());   // works on any IEnumerable<int>

// ---------------------------------------------------------------------
// 6. C# 14 extension members: extension BLOCKS can also add properties
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 6. C# 14 extension blocks ===");
string title = "domain-driven design";
Console.WriteLine(title.WordCount);          // an extension PROPERTY (new in C# 14)
Console.WriteLine(title.ToTitleCase());      // an extension method declared in the same block


// ---------------------------------------------------------------------
static List<int> Filter(List<int> items, Func<int, bool> rule)
{
    var result = new List<int>();
    foreach (int item in items)
    {
        if (rule(item)) result.Add(item);   // call the function that was passed in
    }
    return result;
}

static bool IsPositive(int n) => n > 0;

static decimal ApplyRules(decimal price, PriceRule[] rules)
{
    foreach (PriceRule rule in rules)
    {
        price = rule(price);
    }
    return price;
}

// =====================================================================
//  TYPES
// =====================================================================

public delegate decimal PriceRule(decimal price);   // "any method: decimal in, decimal out"

public class BookReturnedEventArgs(string title) : EventArgs
{
    public string Title { get; } = title;
}

public class Library
{
    // event = a list of subscribers; outsiders can only += / -=, not call it.
    public event EventHandler<BookReturnedEventArgs>? BookReturned;

    public void Return(string title)
    {
        Console.WriteLine($"Library: '{title}' returned");
        BookReturned?.Invoke(this, new BookReturnedEventArgs(title));   // ?. = only if someone subscribed
    }
}

// Classic extension methods: static class + static method + "this" on the first parameter
public static class StringExtensions
{
    public static bool IsBlank(this string? text) => string.IsNullOrWhiteSpace(text);

    public static string Shout(this string text) => text.ToUpper() + "!";
}

public static class NumberExtensions
{
    public static int SumOfSquares(this IEnumerable<int> values) => values.Sum(v => v * v);
}

// C# 14: an "extension block" declares the receiver once and can contain
// extension methods AND extension properties.
public static class TitleExtensions
{
    extension(string text)
    {
        public int WordCount => text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;

        public string ToTitleCase() =>
            string.Join(' ', text.Split(' ').Select(w => w.Length == 0 ? w : char.ToUpper(w[0]) + w[1..]));
    }
}
