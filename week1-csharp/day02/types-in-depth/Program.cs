// =====================================================================
//  Day 2: classes, constructors, properties, access modifiers,
//         records, structs, value vs reference, static, const vs readonly
//  Run: dotnet run
// =====================================================================

// ---------------------------------------------------------------------
// 1. Class: constructor, properties, private field, encapsulation
// ---------------------------------------------------------------------
Console.WriteLine("=== 1. Class + encapsulation ===");
var account = new BankAccount("Ana", 100m);
account.Deposit(50m);
Console.WriteLine(account.Withdraw(500m));         // False: not enough money
Console.WriteLine($"{account.Owner}: {account.Balance}");   // Ana: 150
// account.Balance = 1_000_000m;                   // ❌ private set: only the class can change it

// ---------------------------------------------------------------------
// 2. Properties: get / set / init
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 2. get / set / init ===");
var product = new Product { Sku = "BK-001", Name = "Notebook", Price = 4.99m };
product.Price = 3.99m;                             // ✅ "set": can change any time
// product.Sku = "OTHER";                          // ❌ "init": only during creation
Console.WriteLine($"{product.Sku} {product.Name} {product.Price}");

// ---------------------------------------------------------------------
// 3. Primary constructor (C# 12): parameters right after the class name
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 3. Primary constructor ===");
var greeter = new Greeter("Hello");
Console.WriteLine(greeter.Greet("Bob"));           // Hello, Bob!

// ---------------------------------------------------------------------
// 4. Record: data with VALUE equality, nice printing, "with" copies
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 4. Record ===");
var r1 = new PatientDto("Ana", 30);
var r2 = new PatientDto("Ana", 30);
Console.WriteLine(r1 == r2);                       // True: same values → equal
Console.WriteLine(r1);                             // PatientDto { Name = Ana, Age = 30 }
var older = r1 with { Age = 31 };                  // copy with one change; r1 is untouched
Console.WriteLine($"{r1.Age} → {older.Age}");

// ---------------------------------------------------------------------
// 5. Value type (struct) vs reference type (class)
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 5. struct vs class ===");
var p1 = new PointStruct { X = 1 };
var p2 = p1;                                       // struct: COPIES the data
p2.X = 99;
Console.WriteLine($"struct: p1.X = {p1.X}");       // 1: p1 unchanged

var c1 = new PointClass { X = 1 };
var c2 = c1;                                       // class: copies the REFERENCE (same object)
c2.X = 99;
Console.WriteLine($"class:  c1.X = {c1.X}");       // 99: same object, changed through c2

// Why == behaves differently:
Console.WriteLine(new PointClass { X = 1 } == new PointClass { X = 1 });  // False: two different objects
Console.WriteLine(new PointRecord(1) == new PointRecord(1));              // True: records compare values

// ---------------------------------------------------------------------
// 6. static, const, readonly
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 6. static / const / readonly ===");
var t1 = new Ticket();
var t2 = new Ticket();
Console.WriteLine($"{t1.Number}, {t2.Number}");    // 1, 2: numbers from a shared static counter
Console.WriteLine(Ticket.IssuedCount);             // 2: static → accessed on the CLASS name
Console.WriteLine(Ticket.Prefix);                  // const → also on the class name
Console.WriteLine(t1.CreatedAt <= DateTime.Now);   // readonly: set once in the constructor

// ---------------------------------------------------------------------
// 7. Access modifiers + inheritance preview (protected)
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 7. Access modifiers ===");
var manager = new Manager("Eva");
Console.WriteLine(manager.Describe());             // uses a protected member from the parent


// =====================================================================
//  TYPES (must come after the top-level code)
// =====================================================================

public class BankAccount
{
    private decimal _balance;                      // private: only this class sees it

    public BankAccount(string owner, decimal initialDeposit)   // constructor: same name, no return type
    {
        Owner = owner;
        _balance = initialDeposit;
    }

    public string Owner { get; }                   // get-only: set in the constructor, never again
    public decimal Balance => _balance;            // read-only property (expression-bodied)

    public void Deposit(decimal amount)
    {
        if (amount <= 0) throw new ArgumentException("Amount must be positive");
        _balance += amount;
    }

    public bool Withdraw(decimal amount)           // bool: tells the caller if it worked
    {
        if (amount <= 0 || amount > _balance) return false;
        _balance -= amount;
        return true;
    }
}

public class Product
{
    public string Sku { get; init; } = string.Empty;    // init: set only when created
    public string Name { get; set; } = string.Empty;    // set: change any time
    public decimal Price { get; set; }
}

public class Greeter(string greeting)              // primary constructor parameter
{
    public string Greet(string name) => $"{greeting}, {name}!";
}

public record PatientDto(string Name, int Age);    // positional record: one line

public struct PointStruct { public int X { get; set; } }
public class PointClass { public int X { get; set; } }
public record PointRecord(int X);

public class Ticket
{
    public const string Prefix = "TCK";            // const: compile-time value, never changes, implicitly static
    private static int _counter;                   // static: ONE copy shared by all tickets
    public static int IssuedCount => _counter;

    public readonly DateTime CreatedAt;            // readonly: assigned once (here or in the constructor)
    public int Number { get; }

    public Ticket()
    {
        _counter++;
        Number = _counter;
        CreatedAt = DateTime.Now;
    }
}

// public    → anyone
// private   → only this class (default for members)
// protected → this class + classes that inherit from it
// internal  → anything in the same project (default for top-level classes)
public class Employee
{
    protected string Name { get; }                 // children can use it, outsiders can't

    public Employee(string name) => Name = name;
}

public class Manager : Employee                    // ":" = inherits from Employee
{
    public Manager(string name) : base(name) { }   // pass the name up to Employee's constructor

    public string Describe() => $"{Name} is a manager";   // ✅ protected member is visible here
}
