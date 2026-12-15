// =====================================================================
//  ASYNC PROGRAMMING IN C#: from simple to complex
//  Run with:  dotnet run
//
//  Quick map to TypeScript:
//    Task           ≈ Promise<void>
//    Task<T>        ≈ Promise<T>
//    Task.WhenAll   ≈ Promise.all
//    Task.WhenAny   ≈ Promise.race
//    Task.Delay(ms) ≈ a "sleep" that doesn't freeze the program
//
//  Every Task.Delay below is a stand-in for real waiting (HTTP call,
//  database query, file read...).
// =====================================================================

using System.Diagnostics;                            // gives us Stopwatch, to measure how long things take


// ---------------------------------------------------------------------
// LEVEL 1: your first async method (Task = work that finishes later)
// ---------------------------------------------------------------------
Console.WriteLine("=== LEVEL 1: async / await ===");
await BrewCoffeeAsync();                             // start it AND wait until it finishes
Console.WriteLine("Done!");                          // runs only after the coffee is ready

async Task BrewCoffeeAsync()                         // async = uses await inside; Task = finishes later, no value
{
    Console.WriteLine("Brewing coffee...");          // runs immediately
    await Task.Delay(1000);                          // wait 1 second WITHOUT freezing the program
    Console.WriteLine("Coffee ready!");              // runs after the wait
}


// ---------------------------------------------------------------------
// LEVEL 2: returning a value (Task<T> = a T that arrives later)
// ---------------------------------------------------------------------
Console.WriteLine("\n=== LEVEL 2: Task<T> return values ===");
string coffee = await MakeCoffeeAsync();             // await "unwraps" Task<string> into a plain string
Console.WriteLine($"Got: {coffee}");                 // Got: Latte

var notAwaited = MakeCoffeeAsync();                  // ❌ no await: we get the TASK (the buzzer), not the coffee
Console.WriteLine($"Without await, is it a Task<string>? {notAwaited is Task<string>}"); // True: a Task, not a string
Console.WriteLine($"Is the coffee ready yet? {notAwaited.IsCompleted}");                 // False: still brewing
await notAwaited;                                    // (finish it so it doesn't run loose in the background)


// ---------------------------------------------------------------------
// LEVEL 3: sequential (one after another): total = sum of all times
// ---------------------------------------------------------------------
Console.WriteLine("\n=== LEVEL 3: Sequential ===");
var watch = Stopwatch.StartNew();                    // start a timer

string drink = await MakeCoffeeAsync();              // 1 second...
string food = await MakeToastAsync();                // ...then 2 more seconds (waits for coffee first)

Console.WriteLine($"{drink} + {food} in {watch.Elapsed.TotalSeconds:F1}s"); // ≈ 3.0s (1 + 2)


// ---------------------------------------------------------------------
// LEVEL 4: parallel with Task.WhenAll: total = the SLOWEST one
// ---------------------------------------------------------------------
Console.WriteLine("\n=== LEVEL 4a: Task.WhenAll ===");
watch.Restart();                                     // reset the timer

Task<string> coffeeTask = MakeCoffeeAsync();         // START coffee (calling = starting; no await yet)
Task<string> toastTask = MakeToastAsync();           // START toast at the same time

await Task.WhenAll(coffeeTask, toastTask);           // now wait for BOTH to finish

Console.WriteLine($"{coffeeTask.Result} + {toastTask.Result} in {watch.Elapsed.TotalSeconds:F1}s"); // ≈ 2.0s
                                                     // .Result is safe ONLY because WhenAll already finished

Console.WriteLine("\n=== LEVEL 4b: WhenAll returns all results ===");
watch.Restart();
string[] drinks = await Task.WhenAll(                // same return type → we get an array of results
    MakeDrinkAsync("Latte"),                         // each takes 1 second...
    MakeDrinkAsync("Tea"),
    MakeDrinkAsync("Juice"));
Console.WriteLine($"{string.Join(", ", drinks)} in {watch.Elapsed.TotalSeconds:F1}s"); // ...all together ≈ 1.0s

Console.WriteLine("\n=== LEVEL 4c: WhenAll over a list vs a foreach loop ===");
List<int> patientIds = [1, 2, 3, 4, 5];              // five "API calls" of 0.5s each

watch.Restart();
var slowNames = new List<string>();                  // the SLOW way: await inside a loop
foreach (int id in patientIds)
{
    slowNames.Add(await GetPatientNameAsync(id));    // waits for each call before starting the next
}
Console.WriteLine($"foreach + await: {watch.Elapsed.TotalSeconds:F1}s"); // ≈ 2.5s

watch.Restart();
IEnumerable<Task<string>> nameTasks = patientIds.Select(id => GetPatientNameAsync(id)); // start ALL calls
string[] fastNames = await Task.WhenAll(nameTasks);  // wait for all of them together
Console.WriteLine($"WhenAll:         {watch.Elapsed.TotalSeconds:F1}s → {string.Join(", ", fastNames)}"); // ≈ 0.5s


// ---------------------------------------------------------------------
// LEVEL 5: first one wins with Task.WhenAny
// ---------------------------------------------------------------------
Console.WriteLine("\n=== LEVEL 5a: Task.WhenAny ===");
Task<string> fastServer = GetFromServerAsync("Server A", 500);  // finishes after 0.5s
Task<string> slowServer = GetFromServerAsync("Server B", 1500); // finishes after 1.5s

Task<string> winner = await Task.WhenAny(fastServer, slowServer); // 1st await: get the TASK that finished first
string winnerData = await winner;                    // 2nd await: get that task's VALUE
Console.WriteLine(winnerData);                       // Data from Server A
await slowServer;                                    // (let the loser finish quietly before moving on)

Console.WriteLine("\n=== LEVEL 5b: WhenAny as a timeout ===");
Task<string> work = GetFromServerAsync("Slow server", 3000); // takes 3 seconds
Task timeout = Task.Delay(1000);                     // an "alarm clock" that rings after 1 second

Task finished = await Task.WhenAny(work, timeout);   // whichever finishes first
if (finished == timeout)                             // did the alarm ring first?
{
    Console.WriteLine("Took too long, giving up!");  // yes → this line runs
}
else
{
    Console.WriteLine(await work);                   // no → use the real result
}
// NOTE: "work" keeps running in the background. WhenAny only stops WAITING for it.
// To actually stop it, use cancellation (Level 7).


// ---------------------------------------------------------------------
// LEVEL 6: errors in async code
// ---------------------------------------------------------------------
Console.WriteLine("\n=== LEVEL 6a: try/catch around await ===");
try
{
    string data = await FailingCallAsync("Server is down"); // the exception is thrown AT the await
    Console.WriteLine(data);                         // never runs
}
catch (HttpRequestException ex)                      // catch it like normal code
{
    Console.WriteLine($"Network error: {ex.Message}");
}

Console.WriteLine("\n=== LEVEL 6b: errors with WhenAll ===");
Task<string> okTask = GetFromServerAsync("A", 500);  // this one works
Task<string> badTask = FailingCallAsync("Boom");     // this one fails
try
{
    await Task.WhenAll(okTask, badTask);             // throws because one task failed
}
catch (Exception ex)
{
    Console.WriteLine($"Something failed: {ex.Message}");               // only the FIRST error is thrown
    Console.WriteLine($"okTask still succeeded? {okTask.IsCompletedSuccessfully}"); // True
}


// ---------------------------------------------------------------------
// LEVEL 7: cancelling with a CancellationToken
// ---------------------------------------------------------------------
Console.WriteLine("\n=== LEVEL 7: CancellationToken ===");
using (var cts = new CancellationTokenSource())      // the "stop button" (using = cleaned up at the end)
{
    cts.CancelAfter(1200);                           // press it automatically after 1.2 seconds
    try
    {
        await DownloadAsync(cts.Token);              // pass the token (the "wire" to the stop button)
    }
    catch (OperationCanceledException)               // thrown when the token is cancelled
    {
        Console.WriteLine("Download cancelled");
    }
}


// ---------------------------------------------------------------------
// LEVEL 8: everything together (a patient dashboard)
// ---------------------------------------------------------------------
Console.WriteLine("\n=== LEVEL 8: Real-world dashboard ===");
var service = new DashboardService();                // the class is at the bottom of the file
using (var pageCts = new CancellationTokenSource(TimeSpan.FromSeconds(3))) // the whole page: max 3 seconds
{
    watch.Restart();
    try
    {
        Dashboard dashboard = await service.LoadAsync(patientId: 7, pageCts.Token);
        Console.WriteLine($"{dashboard.PatientName}: {dashboard.Appointments.Count} appointments, " +
                          $"{dashboard.Prescriptions.Count} prescriptions, insurance: {dashboard.Insurance}");
        Console.WriteLine($"Loaded in {watch.Elapsed.TotalSeconds:F1}s (one by one it would take ~4.2s)");
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine("Dashboard took too long");
    }
}


// ---------------------------------------------------------------------
// COMMON MISTAKES (comments only, not executed)
// ---------------------------------------------------------------------
// ❌ string data = GetDataAsync().Result;   → blocks the thread, can deadlock. Use: await GetDataAsync()
// ❌ async void SaveAsync() { }             → caller can't await it; errors crash the app. Use: async Task
// ❌ SaveAsync();  (no await)               → starts it, never waits, errors are lost. Use: await SaveAsync()
// ❌ foreach (...) await CallAsync(x);      → one at a time when they're independent. Use: Task.WhenAll
// ❌ Task<string> GetData()                 → works, but add the "Async" suffix: GetDataAsync()


// =====================================================================
//  HELPER METHODS (local functions used by the levels above)
// =====================================================================

async Task<string> MakeCoffeeAsync()                 // Task<string> = "a string, later"
{
    await Task.Delay(1000);                          // 1 second
    return "Latte";                                  // return a plain string; async wraps it in a Task
}

async Task<string> MakeToastAsync()
{
    await Task.Delay(2000);                          // 2 seconds
    return "Toast";
}

async Task<string> MakeDrinkAsync(string name)
{
    await Task.Delay(1000);                          // 1 second
    return name;                                     // give back the drink's name
}

async Task<string> GetPatientNameAsync(int id)
{
    await Task.Delay(500);                           // pretend API call: 0.5 seconds
    return $"Patient {id}";
}

async Task<string> GetFromServerAsync(string name, int delayMs)
{
    await Task.Delay(delayMs);                       // each "server" takes a different time
    return $"Data from {name}";
}

async Task<string> FailingCallAsync(string message)
{
    await Task.Delay(200);                           // wait a bit...
    throw new HttpRequestException(message);         // ...then fail
}

async Task DownloadAsync(CancellationToken token)    // accepts a token so callers can stop it
{
    for (int i = 1; i <= 5; i++)                     // a "download" in 5 parts
    {
        await Task.Delay(500, token);                // Task.Delay stops early if the token is cancelled
        Console.WriteLine($"Downloaded part {i}/5");
    }
}


// =====================================================================
//  TYPES (must come after all top-level code)
// =====================================================================

public record Dashboard(                             // the data the page needs, in one record
    string PatientName,
    List<string> Appointments,
    List<string> Prescriptions,
    string Insurance);

public class DashboardService
{
    public async Task<Dashboard> LoadAsync(int patientId, CancellationToken token)
    {
        // STEP 1 (sequential): we need the patient before anything else
        string name = await GetPatientNameAsync(patientId, token);

        // STEP 2 (parallel): these three don't depend on each other, so start them all at once
        Task<List<string>> appointmentsTask = GetAppointmentsAsync(patientId, token);
        Task<List<string>> prescriptionsTask = GetPrescriptionsAsync(patientId, token);
        Task<string> insuranceTask = GetInsuranceWithTimeoutAsync(patientId, token);

        await Task.WhenAll(appointmentsTask, prescriptionsTask, insuranceTask); // wait for all three

        // STEP 3: everything finished, so .Result is safe here
        return new Dashboard(name, appointmentsTask.Result, prescriptionsTask.Result, insuranceTask.Result);
    }

    // Insurance is optional: give it 1 second max, otherwise show "unavailable"
    private async Task<string> GetInsuranceWithTimeoutAsync(int id, CancellationToken token)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(token); // stops if the page stops
        Task<string> work = GetInsuranceAsync(id, timeoutCts.Token); // the slow call
        Task timeout = Task.Delay(1000, token);      // the 1-second alarm

        Task finished = await Task.WhenAny(work, timeout); // first one wins
        if (finished == work)
        {
            return await work;                       // got an answer in time
        }
        timeoutCts.Cancel();                         // timed out: actually STOP the slow call
        return "unavailable";
    }

    // --- pretend API calls ---
    private async Task<string> GetPatientNameAsync(int id, CancellationToken token)
    {
        await Task.Delay(300, token);                // 0.3s
        return "Ana Lopez";
    }

    private async Task<List<string>> GetAppointmentsAsync(int id, CancellationToken token)
    {
        await Task.Delay(800, token);                // 0.8s
        return ["Mon 9:00 Cardiology", "Thu 14:00 Lab"];
    }

    private async Task<List<string>> GetPrescriptionsAsync(int id, CancellationToken token)
    {
        await Task.Delay(600, token);                // 0.6s
        return ["Atorvastatin 20mg"];
    }

    private async Task<string> GetInsuranceAsync(int id, CancellationToken token)
    {
        await Task.Delay(2500, token);               // 2.5s: a slow external system
        return "BlueCross";
    }
}
