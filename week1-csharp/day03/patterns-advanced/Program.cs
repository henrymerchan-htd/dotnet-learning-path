// =====================================================================
//  Day 3: enums + pattern matching
//  switch expressions, type / relational / logical / property / list patterns
//  Run: dotnet run
// =====================================================================

// ---------------------------------------------------------------------
// 1. Enum + switch expression
// ---------------------------------------------------------------------
Console.WriteLine("=== 1. Enum + switch expression ===");
foreach (OrderStatus status in Enum.GetValues<OrderStatus>())
{
    string label = status switch
    {
        OrderStatus.Pending => "Waiting for payment",
        OrderStatus.Paid => "Preparing",
        OrderStatus.Shipped => "On its way",
        OrderStatus.Cancelled => "Cancelled",
        _ => "Unknown"
    };
    Console.WriteLine($"{status} ({(int)status}): {label}");   // enums are numbers underneath
}

// ---------------------------------------------------------------------
// 2. Relational + logical patterns: >, <, and, or, not
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 2. Relational / logical ===");
foreach (int temp in new[] { -5, 12, 25, 38 })
{
    string feel = temp switch
    {
        < 0 => "freezing",
        >= 0 and < 15 => "cold",
        >= 15 and < 30 => "nice",
        _ => "hot"
    };
    Console.WriteLine($"{temp}°C is {feel}");
}

int age = 70;
if (age is < 13 or > 65)                       // chained comparison TS can't do
{
    Console.WriteLine("Discount!");
}

// ---------------------------------------------------------------------
// 3. Type patterns: check the type AND get a typed variable
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 3. Type patterns ===");
object[] things = [42, "hello", 3.5, null!, new Order(1, 120m, OrderStatus.Paid)];
foreach (object? thing in things)
{
    string description = thing switch
    {
        int n => $"an int: {n}",
        string s => $"a string of length {s.Length}",
        Order o => $"order #{o.Id}",
        null => "null",
        _ => $"something else: {thing.GetType().Name}"
    };
    Console.WriteLine(description);
}

// ---------------------------------------------------------------------
// 4. Property patterns: match on an object's properties
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 4. Property patterns ===");
List<Order> orders =
[
    new(1, 20m, OrderStatus.Pending),
    new(2, 250m, OrderStatus.Paid),
    new(3, 80m, OrderStatus.Shipped),
    new(4, 500m, OrderStatus.Cancelled)
];

foreach (Order order in orders)
{
    decimal shipping = order switch
    {
        { Status: OrderStatus.Cancelled } => 0m,
        { Total: >= 200m } => 0m,               // free shipping for big orders
        { Total: >= 50m } => 4.99m,
        _ => 9.99m
    };
    Console.WriteLine($"Order {order.Id} ({order.Total}, {order.Status}): shipping {shipping}");
}

if (orders[1] is { Status: OrderStatus.Paid, Total: > 100m } bigPaid)   // match + capture
{
    Console.WriteLine($"Big paid order: #{bigPaid.Id}");
}

// ---------------------------------------------------------------------
// 5. List patterns: match on the shape of an array/list
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 5. List patterns ===");
int[][] samples = [[], [7], [1, 2], [1, 2, 3, 4, 5]];
foreach (int[] numbers in samples)
{
    string shape = numbers switch
    {
        [] => "empty",
        [var only] => $"one item: {only}",
        [var a, var b] => $"two items: {a} and {b}",
        [var first, .., var last] => $"starts with {first}, ends with {last}"   // ".." = anything in between
    };
    Console.WriteLine(shape);
}

string[] command = ["move", "north", "3"];
string result = command switch
{
    ["help"] => "Showing help",
    ["move", var direction, var steps] => $"Moving {steps} steps {direction}",
    _ => "Unknown command"
};
Console.WriteLine(result);

// ---------------------------------------------------------------------
// 6. is not null / is null
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 6. is not null ===");
Order? maybe = orders.FirstOrDefault(o => o.Id == 99);
Console.WriteLine(maybe is null ? "No order 99" : "Found it");


// =====================================================================
//  TYPES
// =====================================================================
public enum OrderStatus
{
    Pending,       // 0
    Paid,          // 1
    Shipped,       // 2
    Cancelled      // 3
}

public record Order(int Id, decimal Total, OrderStatus Status);
