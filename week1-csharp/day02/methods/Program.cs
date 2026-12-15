// =====================================================================
//  METHODS & FUNCTIONS IN C#: all the common ways to write them
//  Run with:  dotnet run
//
//  File layout (required order in a top-level Program.cs):
//    1. Top-level code (calls + local functions)  ← runs top to bottom
//    2. Type declarations (classes, enums...)      ← must be at the END
// =====================================================================


// ---------------------------------------------------------------------
// 1. REGULAR METHOD (block body)
//    Shape:  returnType Name(parameters) { body }
// ---------------------------------------------------------------------
Console.WriteLine("=== 1. Regular method ===");     // print a section title
int sum = Add(2, 3);                                 // call Add with 2 and 3, store the result in sum
Console.WriteLine(sum);                              // prints 5

int Add(int a, int b)                                // returns an int, named Add, takes two ints
{                                                    // start of the method body
    int result = a + b;                              // add the two inputs, keep the answer in result
    return result;                                   // send the answer back to the caller
}                                                    // end of the method body


// ---------------------------------------------------------------------
// 2. VOID METHOD: does something but returns nothing
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 2. Void method ===");     // "\n" adds an empty line before the title
SayHello("Ana");                                     // call it; there's no result to store

void SayHello(string name)                           // "void" = this method returns nothing
{
    Console.WriteLine($"Hello, {name}!");            // $"..." puts the value of name inside the text
}                                                    // no "return" needed in a void method


// ---------------------------------------------------------------------
// 3. EXPRESSION-BODIED METHOD: a one-liner using =>
//    Same as a regular method, just shorter. No { } and no "return".
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 3. Expression-bodied ===");
Console.WriteLine(Multiply(4, 5));                   // prints 20

int Multiply(int a, int b) => a * b;                 // "=>" means: return the value of a * b


// ---------------------------------------------------------------------
// 4. OPTIONAL PARAMETERS and NAMED ARGUMENTS
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 4. Optional & named parameters ===");
Console.WriteLine(PriceWithTax(100m));               // uses the default rate → 107
Console.WriteLine(PriceWithTax(100m, 0.10m));        // passes its own rate → 110
Console.WriteLine(PriceWithTax(rate: 0.20m, price: 100m)); // named arguments: any order → 120

decimal PriceWithTax(decimal price, decimal rate = 0.07m)  // "= 0.07m" makes rate optional
    => price * (1 + rate);                           // price plus the tax percentage


// ---------------------------------------------------------------------
// 5. PARAMS: accept any number of arguments
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 5. params ===");
Console.WriteLine(SumAll(1, 2));                     // 2 arguments → 3
Console.WriteLine(SumAll(1, 2, 3, 4, 5));            // 5 arguments → 15

int SumAll(params int[] numbers)                     // "params" packs all arguments into an array
{
    int total = 0;                                   // start the running total at zero
    foreach (int n in numbers)                       // go through each number passed in
    {
        total += n;                                  // add it to the total
    }
    return total;                                    // return the final total
}


// ---------------------------------------------------------------------
// 6. RETURNING SEVERAL VALUES
//    a) with a tuple (modern, preferred)
//    b) with "out" parameters (older style, e.g. int.TryParse)
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 6a. Tuple return ===");
var (min, max) = MinMax([5, 1, 9, 3]);               // call it and unpack the tuple into two variables
Console.WriteLine($"min={min}, max={max}");          // prints min=1, max=9

(int Min, int Max) MinMax(int[] values)              // return type is a tuple with two named ints
    => (values.Min(), values.Max());                 // build and return the tuple

Console.WriteLine("\n=== 6b. out parameter ===");
if (TryDivide(10, 2, out int answer))                // "out int answer" declares a variable the method fills in
{
    Console.WriteLine($"10 / 2 = {answer}");         // runs only if TryDivide returned true
}
if (!TryDivide(10, 0, out _))                        // "out _" = "I don't care about this value"
{
    Console.WriteLine("Can't divide by zero");       // runs because TryDivide returned false
}

bool TryDivide(int a, int b, out int result)         // returns success (bool) + the result through "out"
{
    if (b == 0)                                      // dividing by zero isn't allowed
    {
        result = 0;                                  // an out parameter MUST be assigned before returning
        return false;                                // report failure
    }
    result = a / b;                                  // do the division
    return true;                                     // report success
}


// ---------------------------------------------------------------------
// 7. REF PARAMETER: the method changes the caller's variable
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 7. ref parameter ===");
int counter = 10;                                    // a normal variable
AddOne(ref counter);                                 // pass the variable ITSELF, not a copy
Console.WriteLine(counter);                          // prints 11: the original was changed

void AddOne(ref int value)                           // "ref" = work directly on the caller's variable
{
    value++;                                         // increase it by 1
}


// ---------------------------------------------------------------------
// 8. LAMBDAS stored in variables (delegates: Func and Action)
//    Func<inputs..., return>  → returns a value (LAST type = return type)
//    Action<inputs...>        → returns nothing
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 8. Lambdas (Func / Action) ===");
Func<int, int, int> subtract = (a, b) => a - b;      // takes two ints, returns an int
Func<int, bool> isEven = n => n % 2 == 0;            // takes an int, returns true/false
Action<string> shout = text => Console.WriteLine(text.ToUpper()); // takes a string, returns nothing
Func<int, int> squareAndLog = x =>                   // a lambda can have several lines...
{
    int squared = x * x;                             // ...then it needs { }
    Console.WriteLine($"squaring {x}");              // do some extra work
    return squared;                                  // ...and an explicit return
};

Console.WriteLine(subtract(10, 4));                  // call it like a method → 6
Console.WriteLine(isEven(7));                        // → False
shout("hello");                                      // → HELLO
Console.WriteLine(squareAndLog(3));                  // → "squaring 3" then 9


// ---------------------------------------------------------------------
// 9. PASSING A FUNCTION INTO A METHOD (why delegates/lambdas matter)
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 9. Passing a function as a parameter ===");
List<int> nums = [-3, 4, 7, 10, -1, 12];             // some test numbers

Console.WriteLine(string.Join(", ", Filter(nums, n => n % 2 == 0)));  // evens → 4, 10, 12
Console.WriteLine(string.Join(", ", Filter(nums, n => n > 0)));       // positives → 4, 7, 10, 12
Console.WriteLine(string.Join(", ", Filter(nums, isEven)));           // reuse the lambda from section 8
Console.WriteLine(string.Join(", ", nums.Where(n => n > 9)));         // LINQ's built-in version → 10, 12

List<int> Filter(List<int> numbers, Func<int, bool> rule) // "rule" is a function: int in, bool out
{
    var result = new List<int>();                    // empty list to collect the numbers that pass
    foreach (var n in numbers)                       // check each number
    {
        if (rule(n))                                 // ask the passed-in rule about this number
        {
            result.Add(n);                           // it passed, so keep it
        }
    }
    return result;                                   // give back only the numbers that passed
}


// ---------------------------------------------------------------------
// 10. GENERIC METHOD: works with any type T
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 10. Generic method ===");
Console.WriteLine(FirstOrFallback([5, 6, 7], 0));               // T = int → 5
Console.WriteLine(FirstOrFallback(new List<string>(), "none")); // T = string, empty list → none

T FirstOrFallback<T>(List<T> items, T fallback)      // <T> = placeholder type chosen by the caller
    => items.Count > 0 ? items[0] : fallback;        // first item if there is one, otherwise the fallback


// ---------------------------------------------------------------------
// 11. ITERATOR METHOD: yield return (like TransactionRecords)
//     Produces items one at a time while a foreach asks for them.
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 11. Iterator (yield return) ===");
foreach (int n in CountTo(3))                        // ask CountTo for values one by one
{
    Console.WriteLine(n);                            // prints 1, 2, 3
}

IEnumerable<int> CountTo(int limit)                  // returns "a sequence you can loop over"
{
    for (int i = 1; i <= limit; i++)                 // count from 1 up to limit
    {
        yield return i;                              // hand out one value, pause until the next is requested
    }
}


// ---------------------------------------------------------------------
// 12. ASYNC METHOD: for work that waits (web, database, files)
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 12. Async method ===");
string data = await LoadDataAsync();                 // "await" = wait for it without blocking the program
Console.WriteLine(data);                             // prints "data loaded"

async Task<string> LoadDataAsync()                   // Task<string> = "a string that arrives later" (like Promise<string>)
{
    await Task.Delay(500);                           // pretend to wait 0.5 seconds (like a web call)
    return "data loaded";                            // the value the caller receives after awaiting
}


// ---------------------------------------------------------------------
// 13. INSTANCE vs STATIC METHODS (inside a class; the class is at the bottom)
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 13. Instance vs static ===");
var account = new BankAccount(100m);                 // create an object (runs the constructor)
account.Deposit(50m);                                // INSTANCE method: called on an object
Console.WriteLine(account.Balance);                  // prints 150
Console.WriteLine(BankAccount.IsValidAmount(-5m));   // STATIC method: called on the class name → False


// ---------------------------------------------------------------------
// 14. EXTENSION METHOD: looks like a built-in method of an existing type
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 14. Extension method ===");
Console.WriteLine("   ".IsBlank());                  // calling our own method on a string → True
Console.WriteLine("hello".Shout());                  // → HELLO!


// ---------------------------------------------------------------------
// 15. MATCH: a generic method that takes TWO functions
//     public TResult Match<TResult>(Func<T, TResult> onSuccess,
//                                   Func<ResultError, TResult> onFailure)
//     (Result<T> and ResultError are declared at the bottom of the file)
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 15. Match ===");
Result<int> good = Result<int>.Success(42);          // a successful result that carries the int 42
Result<int> bad = Result<int>.Failure(new ResultError("NOT_FOUND", "Nothing here")); // a failed one

string goodText = good.Match(                        // TResult = string (both functions return a string)
    onSuccess: value => $"It worked: {value}",       // runs if successful; receives the value (an int)
    onFailure: error => $"It failed: {error.Message}"); // runs if failed; receives the error
string badText = bad.Match(                          // same call on the failed result
    onSuccess: value => $"It worked: {value}",       // skipped this time
    onFailure: error => $"It failed: {error.Message}"); // this one runs
Console.WriteLine(goodText);                         // It worked: 42
Console.WriteLine(badText);                          // It failed: Nothing here

int statusCode = bad.Match(                          // TResult = int this time: Match can return ANY type
    onSuccess: _ => 200,                             // "_" = I receive the value but don't need it
    onFailure: _ => 404);                            // the failure path returns 404
Console.WriteLine(statusCode);                       // 404


// ---------------------------------------------------------------------
// 16. EXECUTEASYNC: a private, async, generic method that takes an async function
//     private async Task<Result<T>> ExecuteAsync<T>(string operation,
//                                                   Func<Task<Result<T>>> apiCall)
//     (PatientApi is declared at the bottom of the file)
// ---------------------------------------------------------------------
Console.WriteLine("\n=== 16. ExecuteAsync ===");
var api = new PatientApi();                          // create the object that "talks to the server"

Result<string> found = await api.GetPatientNameAsync(7);     // valid id → success
Result<string> missing = await api.GetPatientNameAsync(-1);  // invalid id → a normal failure
Result<int> crashed = await api.GetAppointmentCountAsync(7); // the "server" throws → caught by ExecuteAsync

Console.WriteLine(found.Match(                       // turn each result into one line of text
    name => $"OK: {name}",                           // success: show the name
    error => $"Error {error.Code}: {error.Message}")); // failure: show the error
Console.WriteLine(missing.Match(
    name => $"OK: {name}",
    error => $"Error {error.Code}: {error.Message}"));
Console.WriteLine(crashed.Match(
    count => $"OK: {count} appointments",            // T is int here, so "count" is an int
    error => $"Error {error.Code}: {error.Message}"));


// =====================================================================
//  TYPE DECLARATIONS: must come AFTER all top-level code
// =====================================================================

public class BankAccount                             // a class: data (balance) + behavior (methods)
{
    public decimal Balance { get; private set; }     // anyone can read; only this class can change it

    public BankAccount(decimal startingBalance)      // CONSTRUCTOR: same name as the class, no return type
    {
        Balance = startingBalance;                   // set the starting value when "new" is used
    }

    public void Deposit(decimal amount)              // INSTANCE method: works on THIS account's balance
    {
        if (!IsValidAmount(amount))                  // reuse the static helper below
        {
            throw new ArgumentException("Amount must be positive"); // stop with an error for bad input
        }
        Balance += amount;                           // add the money
    }

    public static bool IsValidAmount(decimal amount) // STATIC method: needs no account, only its input
        => amount > 0;                               // true when the amount is positive
}

public static class StringExtensions                 // extension methods must live in a static class
{
    public static bool IsBlank(this string? text)    // "this string" = can be called as text.IsBlank()
        => string.IsNullOrWhiteSpace(text);          // true for null, "" or only spaces

    public static string Shout(this string text)     // another extension on string
        => text.ToUpper() + "!";                     // uppercase plus an exclamation mark
}

public record ResultError(string Code, string Message); // a small record describing what went wrong

public class Result<T>                               // generic class: T = the type of the value on success
{
    public bool IsSuccess { get; }                   // true = worked, false = failed
    public T? Value { get; }                         // the value (only meaningful on success)
    public ResultError? Error { get; }               // the error (only meaningful on failure)

    private Result(bool isSuccess, T? value, ResultError? error) // private: create results only via Success/Failure
    {
        IsSuccess = isSuccess;                       // store whether it worked
        Value = value;                               // store the value (or default)
        Error = error;                               // store the error (or null)
    }

    public static Result<T> Success(T value)         // static "factory" method for a successful result
        => new(true, value, null);                   // success: has a value, no error

    public static Result<T> Failure(ResultError error) // static factory method for a failed result
        => new(false, default, error);               // failure: no value ("default"), has an error

    public TResult Match<TResult>(                   // returns TResult, a type the CALLER picks
        Func<T, TResult> onSuccess,                  // function: takes the value (T), returns TResult
        Func<ResultError, TResult> onFailure)        // function: takes the error, returns TResult
    {
        if (IsSuccess)                               // which path are we on?
        {
            return onSuccess(Value!);                // success: call the first function with the value
        }                                            // ("!" tells the compiler: trust me, it's not null here)
        return onFailure(Error!);                    // failure: call the second function with the error
    }
}

public class PatientApi                              // pretend client that calls a remote server
{
    public Task<Result<string>> GetPatientNameAsync(int id) // public method: get a patient's name
        => ExecuteAsync("GetPatientName", async () =>       // hand the real work to ExecuteAsync as a lambda
        {
            await Task.Delay(200);                   // pretend we're waiting for the server
            if (id <= 0)                             // pretend the server rejects bad ids
            {
                return Result<string>.Failure(new ResultError("NOT_FOUND", $"No patient with id {id}"));
            }
            return Result<string>.Success($"Patient #{id}: Ana"); // pretend the server answered
        });

    public Task<Result<int>> GetAppointmentCountAsync(int id) // public method: count appointments
        => ExecuteAsync<int>("GetAppointmentCount", async () => // <int> written explicitly: the lambda
        {                                                       // never returns, so C# can't guess T
            await Task.Delay(200);                   // pretend we're waiting for the server
            throw new HttpRequestException("Server is down"); // simulate a crash
        });

    private async Task<Result<T>> ExecuteAsync<T>(   // private: only this class can use this helper
        string operation,                            // a name for the operation, used in the log lines
        Func<Task<Result<T>>> apiCall)               // a function with NO inputs that returns Task<Result<T>>
    {
        Console.WriteLine($"[{operation}] starting..."); // shared logging, written ONCE for every call
        try                                          // protect against exceptions
        {
            Result<T> result = await apiCall();      // run the passed-in function and wait for its result
            Console.WriteLine($"[{operation}] done, success = {result.IsSuccess}");
            return result;                           // pass the result back unchanged
        }
        catch (Exception ex)                         // the call crashed (network down, bug, etc.)
        {
            Console.WriteLine($"[{operation}] crashed: {ex.Message}");
            return Result<T>.Failure(new ResultError("UNEXPECTED", ex.Message)); // turn the crash into a normal failure
        }
    }
}
