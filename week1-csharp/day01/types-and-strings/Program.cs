// =====================================================================
//  Day 1: built-in types, var, string interpolation, raw strings, switch
//  Run: dotnet run
// =====================================================================

// ---------------------------------------------------------------------
// 1. Built-in types (TypeScript only has "number"; C# has several)
// ---------------------------------------------------------------------
int age = 30;                      // whole number, 32-bit (±2.1 billion)
long population = 8_100_000_000;   // whole number, 64-bit. "_" just helps readability
double distance = 12.5;            // fast, approximate → science, measurements
decimal price = 19.99m;            // exact base-10 → MONEY ("m" suffix required)
float ratio = 0.5f;                // smaller double → games, graphics ("f" suffix)
bool isActive = true;              // true / false
char grade = 'A';                  // ONE character, single quotes
string name = "Ana";               // text, double quotes

Console.WriteLine($"{age} {population} {distance} {price} {ratio} {isActive} {grade} {name}");

// double vs decimal: why money uses decimal
Console.WriteLine(0.1 + 0.2);      // 0.30000000000000004 (binary rounding)
Console.WriteLine(0.1m + 0.2m);    // 0.3 (exact)

// ---------------------------------------------------------------------
// 2. var: the type is inferred, but it's still fixed (not "any")
// ---------------------------------------------------------------------
var count = 10;                    // count is an int forever
// count = "ten";                  // ❌ compile error: can't assign a string to an int
Console.WriteLine(count.GetType().Name);   // Int32

// ---------------------------------------------------------------------
// 3. Strings
// ---------------------------------------------------------------------
string first = "Ana";
string last = "Lopez";
Console.WriteLine($"Hello, {first} {last}!");          // interpolation ($"...")
Console.WriteLine($"Price with tax: {price * 1.07m:F2}"); // :F2 = 2 decimal places
Console.WriteLine($"Name length: {first.Length}");

string path = @"C:\Users\ana\docs";                    // @"..." verbatim: backslashes are literal
Console.WriteLine(path);

// Raw string literal ("""): multi-line, quotes need no escaping. Great for JSON/SQL.
string json = """
    {
      "name": "Ana",
      "age": 30
    }
    """;
Console.WriteLine(json);

// Raw + interpolation: $"""...""" with {value}
string greeting = $"""
    Dear {first},
    Your order total is {price:C}.
    """;
Console.WriteLine(greeting);

// Common string methods
Console.WriteLine("  hi  ".Trim());                    // "hi"
Console.WriteLine("hello".ToUpper());                  // "HELLO"
Console.WriteLine("a,b,c".Split(',').Length);          // 3
Console.WriteLine("hello world".Contains("world"));    // True
Console.WriteLine(string.IsNullOrWhiteSpace("   "));   // True

// ---------------------------------------------------------------------
// 4. Control flow: if / switch statement / switch expression
// ---------------------------------------------------------------------
int score = 85;

if (score >= 90)
{
    Console.WriteLine("A");
}
else if (score >= 80)              // "else if" (two words), not "elif"
{
    Console.WriteLine("B");
}
else
{
    Console.WriteLine("C or lower");
}

// Classic switch statement (each case needs "break")
string day = "Sat";
switch (day)
{
    case "Sat":
    case "Sun":
        Console.WriteLine("Weekend");
        break;
    default:
        Console.WriteLine("Weekday");
        break;
}

// Modern switch EXPRESSION: returns a value
string letter = score switch
{
    >= 90 => "A",
    >= 80 => "B",
    >= 70 => "C",
    _ => "F"                       // "_" = anything else
};
Console.WriteLine($"Letter grade: {letter}");

// ---------------------------------------------------------------------
// 5. Loops + arrays + List<T>
// ---------------------------------------------------------------------
int[] numbers = [3, 1, 4, 1, 5];   // array: fixed size, .Length
List<string> names = ["Ana", "Bob"]; // List: grows, .Count
names.Add("Cy");

for (int i = 0; i < numbers.Length; i++)   // index starts at 0, stop BEFORE Length
{
    Console.Write($"{numbers[i]} ");
}
Console.WriteLine();

foreach (string n in names)        // like "for (const n of names)" in TS
{
    Console.WriteLine(n);
}

int countdown = 3;
while (countdown > 0)
{
    Console.WriteLine(countdown);
    countdown--;
}
