// =====================================================================
//  Day 5: exceptions and cleanup
//  try / catch / finally, custom exceptions, throw vs throw ex,
//  using / IDisposable, await using / IAsyncDisposable
//  Run: dotnet run
// =====================================================================

// ---------------------------------------------------------------------
// 1. try / catch / finally
// ---------------------------------------------------------------------
Console.WriteLine("=== 1. try / catch / finally ===");
foreach (string input in new[] { "10", "abc", "0" })
{
    try
    {
        int divisor = int.Parse(input);          // throws FormatException for "abc"
        Console.WriteLine($"100 / {divisor} = {100 / divisor}");   // throws DivideByZeroException for 0
    }
    catch (FormatException)                      // catch specific types first...
    {
        Console.WriteLine($"'{input}' is not a number");
    }
    catch (DivideByZeroException ex)
    {
        Console.WriteLine($"Can't divide by zero: {ex.Message}");
    }
    finally                                      // ALWAYS runs: success, error, or return
    {
        Console.WriteLine($"  (finished '{input}')");
    }
}

// Tip: for user input, prefer TryParse (no exception) over Parse + catch.

// ---------------------------------------------------------------------
// 2. Custom exceptions + "when" filters
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 2. Custom exceptions ===");
var account = new Account(balance: 50m);
try
{
    account.Withdraw(80m);
}
catch (InsufficientFundsException ex) when (ex.Missing > 20m)   // "when": only catch if the condition is true
{
    Console.WriteLine($"Big shortfall: missing {ex.Missing}");
}
catch (InsufficientFundsException ex)
{
    Console.WriteLine($"Small shortfall: missing {ex.Missing}");
}

// ---------------------------------------------------------------------
// 3. Re-throwing: "throw;" keeps the original stack trace, "throw ex;" loses it
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 3. Re-throw ===");
try
{
    try
    {
        account.Withdraw(1000m);
    }
    catch (InsufficientFundsException)
    {
        Console.WriteLine("Logging the error, then passing it on...");
        throw;                                   // ✅ re-throw the SAME exception
    }
}
catch (Exception ex)
{
    Console.WriteLine($"Outer handler got: {ex.GetType().Name}");
}

// ---------------------------------------------------------------------
// 4. using + IDisposable: guaranteed cleanup (files, connections, locks)
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 4. using / IDisposable ===");
using (var connection = new FakeConnection("db-1"))    // Dispose() runs at the closing brace
{
    connection.Query("SELECT 1");
}

try
{
    using var connection2 = new FakeConnection("db-2"); // "using declaration": disposed at the end of the block
    connection2.Query("SELECT 2");
    throw new InvalidOperationException("Something failed mid-query");
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"Caught: {ex.Message} (and the connection was still closed ↑)");
}

// ---------------------------------------------------------------------
// 5. await using + IAsyncDisposable: async cleanup
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 5. await using ===");
await using (var writer = new FakeAsyncWriter())
{
    await writer.WriteAsync("hello");
}                                                // DisposeAsync() is awaited here


// =====================================================================
//  TYPES
// =====================================================================

// A custom exception: inherit from Exception, name ends with "Exception".
public class InsufficientFundsException(decimal missing)
    : Exception($"Insufficient funds: missing {missing}")
{
    public decimal Missing { get; } = missing;
}

public class Account(decimal balance)
{
    public decimal Balance { get; private set; } = balance;

    public void Withdraw(decimal amount)
    {
        if (amount > Balance)
        {
            throw new InsufficientFundsException(amount - Balance);
        }
        Balance -= amount;
    }
}

public class FakeConnection : IDisposable
{
    private readonly string _name;

    public FakeConnection(string name)
    {
        _name = name;
        Console.WriteLine($"Open {_name}");
    }

    public void Query(string sql) => Console.WriteLine($"  {_name}: {sql}");

    public void Dispose() => Console.WriteLine($"Close {_name}");   // the cleanup
}

public class FakeAsyncWriter : IAsyncDisposable
{
    public async Task WriteAsync(string text)
    {
        await Task.Delay(50);
        Console.WriteLine($"Wrote '{text}'");
    }

    public async ValueTask DisposeAsync()
    {
        await Task.Delay(50);                    // e.g. flush buffers to disk
        Console.WriteLine("Flushed and closed the writer");
    }
}
