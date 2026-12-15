// =====================================================================
//  Day 4: collections
//  Array, List<T>, Dictionary<TKey,TValue>, HashSet<T>
//  IEnumerable<T> vs IList<T> vs IReadOnlyList<T>
//  Run: dotnet run
// =====================================================================

// ---------------------------------------------------------------------
// 1. Array: fixed size
// ---------------------------------------------------------------------
Console.WriteLine("=== 1. Array ===");
string[] days = ["Mon", "Tue", "Wed"];
days[0] = "Monday";                        // change a value: OK
// days.Add("Thu");                        // ❌ arrays can't grow
Console.WriteLine($"{days.Length} days, first = {days[0]}, last = {days[^1]}");   // ^1 = last item
Console.WriteLine(string.Join(", ", days[0..2]));   // range: index 0 up to (not including) 2

// ---------------------------------------------------------------------
// 2. List<T>: grows and shrinks (like a TS array)
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 2. List<T> ===");
List<string> names = ["Ana", "Bob"];
names.Add("Cy");                           // push
names.Insert(0, "Zoe");                    // add at an index
names.Remove("Bob");                       // remove by value
Console.WriteLine($"{string.Join(", ", names)} (Count = {names.Count})");
Console.WriteLine($"IndexOf(\"Cy\") = {names.IndexOf("Cy")}, IndexOf(\"X\") = {names.IndexOf("X")}");   // -1 = not found
// names[10];                              // ❌ throws ArgumentOutOfRangeException (TS would give undefined)

// ---------------------------------------------------------------------
// 3. Dictionary<TKey,TValue>: key → value (like a TS Map)
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 3. Dictionary ===");
Dictionary<string, decimal> prices = new()
{
    ["apple"] = 0.50m,
    ["bread"] = 2.20m
};
prices["milk"] = 1.10m;                    // add (or replace if the key exists)
prices["apple"] = 0.55m;                   // replace

foreach (KeyValuePair<string, decimal> pair in prices)
{
    Console.WriteLine($"{pair.Key}: {pair.Value}");
}

// prices["cheese"];                       // ❌ KeyNotFoundException
if (prices.TryGetValue("cheese", out decimal cheese))   // ✅ safe lookup
{
    Console.WriteLine(cheese);
}
else
{
    Console.WriteLine("No cheese");
}
Console.WriteLine($"Has bread? {prices.ContainsKey("bread")}");

// ---------------------------------------------------------------------
// 4. HashSet<T>: unique values, fast "contains" (like a TS Set)
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 4. HashSet ===");
HashSet<string> tags = ["csharp", "dotnet"];
Console.WriteLine(tags.Add("csharp"));     // False: already there, not added twice
Console.WriteLine(tags.Add("linq"));       // True
Console.WriteLine(tags.Contains("dotnet"));

HashSet<string> otherTags = ["linq", "sql"];
tags.IntersectWith(otherTags);             // keep only the common ones
Console.WriteLine(string.Join(", ", tags));   // linq

// ---------------------------------------------------------------------
// 5. IEnumerable<T> vs IList<T> vs IReadOnlyList<T>
//    Same list, seen through different "views" that allow different things.
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 5. Collection interfaces ===");
List<int> numbers = [1, 2, 3];

IEnumerable<int> canOnlyLoop = numbers;    // only foreach / LINQ; no Count, no index
IReadOnlyList<int> canRead = numbers;      // + Count and [index], but no Add/Remove
IList<int> canChange = numbers;            // + Add / Remove / Insert

foreach (int n in canOnlyLoop) Console.Write($"{n} ");
Console.WriteLine();
Console.WriteLine($"Count {canRead.Count}, first {canRead[0]}");
canChange.Add(4);
// canRead.Add(5);                         // ❌ not allowed through IReadOnlyList

// Rule of thumb for method signatures:
//   parameter → ask for the LEAST you need (IEnumerable<T>)
//   return    → promise what's safe (IReadOnlyList<T>), not your internal List<T>
Console.WriteLine($"Sum = {Total(numbers)}, evens = {string.Join(",", Evens(numbers))}");

static int Total(IEnumerable<int> values)           // accepts arrays, lists, sets, LINQ results...
{
    int sum = 0;
    foreach (int v in values) sum += v;
    return sum;
}

static IReadOnlyList<int> Evens(IEnumerable<int> values)   // caller can read but not modify
    => values.Where(v => v % 2 == 0).ToList();
