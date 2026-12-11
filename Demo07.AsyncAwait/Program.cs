using System.Diagnostics;

namespace Demo07AsyncAwait;

// ---------------------------------------------------------------------------
// SLIDES 9, 11, 12 (Part 2) - async / await done properly
//
// FakeApi.GetAsync simulates a network call with Task.Delay - naturally async,
// no thread involved while it waits. FakeApi.GetBlocking is the same call
// written the old way. Comparing them is the whole point of this demo.
// ---------------------------------------------------------------------------
public static class Program
{
    public static async Task Main()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("=== Demo 07 - async / await ==================================");
            Console.WriteLine("  1) Blocking baseline - 5 calls, one after another");
            Console.WriteLine("  2) async/await - same order, thread never blocked");
            Console.WriteLine("  3) await in a loop vs Task.WhenAll");
            Console.WriteLine("  4) I/O bound vs CPU bound - the decision");
            Console.WriteLine("  5) Why 'async void' is banned (this one CAN crash the app)");
            Console.WriteLine("  6) Sync-over-async and thread pool starvation");
            Console.WriteLine("  0) Exit");
            Console.Write("Choice: ");

            switch (Console.ReadLine())
            {
                case "1": Blocking(); break;
                case "2": await AwaitedAsync(); break;
                case "3": await LoopVsWhenAllAsync(); break;
                case "4": await IoVsCpuAsync(); break;
                case "5": await AsyncVoidAsync(); break;
                case "6": await SyncOverAsyncAsync(); break;
                case "0": return;
                default: Console.WriteLine("Pick 0-6."); break;
            }
        }
    }

    // --- 1 -----------------------------------------------------------------
    private static void Blocking()
    {
        Console.WriteLine();
        var sw = Stopwatch.StartNew();

        foreach (var endpoint in FakeApi.Endpoints)
        {
            var data = FakeApi.GetBlocking(endpoint);
            Console.WriteLine($"  {data}");
        }

        Console.WriteLine($"  Total: {sw.ElapsedMilliseconds} ms on thread {Environment.CurrentManagedThreadId}");
        Console.WriteLine();
        Console.WriteLine("  One thread sat there doing nothing for the whole time. In a web API");
        Console.WriteLine("  that is one request-handling thread you cannot use for anyone else.");
    }

    // --- 2 -----------------------------------------------------------------
    private static async Task AwaitedAsync()
    {
        Console.WriteLine();
        var sw = Stopwatch.StartNew();

        Console.WriteLine($"  Before any await, thread = {Environment.CurrentManagedThreadId}");

        foreach (var endpoint in FakeApi.Endpoints)
        {
            var data = await FakeApi.GetAsync(endpoint);
            Console.WriteLine($"  {data}  (resumed on thread {Environment.CurrentManagedThreadId})");
        }

        Console.WriteLine($"  Total: {sw.ElapsedMilliseconds} ms");
        Console.WriteLine();
        Console.WriteLine("  Same elapsed time as option 1 - we did not make anything faster.");
        Console.WriteLine("  What changed: no thread was held during the waits, and the thread");
        Console.WriteLine("  id after each await may well be different from the one before it.");
    }

    // --- 3 -----------------------------------------------------------------
    private static async Task LoopVsWhenAllAsync()
    {
        Console.WriteLine();
        Console.WriteLine("  (a) await inside the loop - each call waits for the previous one:");

        var sw = Stopwatch.StartNew();
        foreach (var endpoint in FakeApi.Endpoints)
            await FakeApi.GetAsync(endpoint);
        Console.WriteLine($"      {sw.ElapsedMilliseconds} ms");

        Console.WriteLine();
        Console.WriteLine("  (b) start them all, then await the set:");

        sw.Restart();
        var tasks = FakeApi.Endpoints.Select(FakeApi.GetAsync).ToArray();
        var results = await Task.WhenAll(tasks);
        Console.WriteLine($"      {sw.ElapsedMilliseconds} ms");

        Console.WriteLine();
        foreach (var r in results) Console.WriteLine($"      {r}");

        Console.WriteLine();
        Console.WriteLine("  The bug in (a) is one of the most common in real code: people add");
        Console.WriteLine("  'async' everywhere and are confused that nothing got faster.");
        Console.WriteLine("  await inside a loop is still SEQUENTIAL. Concurrency comes from");
        Console.WriteLine("  starting the tasks before you await them.");
        Console.WriteLine();
        Console.WriteLine("  Caution: (b) hits the downstream service 5 times at once. If that");
        Console.WriteLine("  service has limits, throttle with SemaphoreSlim (Demo 05, option 5).");
    }

    // --- 4 -----------------------------------------------------------------
    private static async Task IoVsCpuAsync()
    {
        Console.WriteLine();
        Console.WriteLine("  Ask one question: is my code WAITING, or is it WORKING?");
        Console.WriteLine();
        Console.WriteLine("    WAITING (I/O bound)   db, http, files, queues");
        Console.WriteLine("      -> await the naturally async API. Never wrap it in Task.Run.");
        Console.WriteLine();
        Console.WriteLine("    WORKING (CPU bound)   hashing, image resize, big loops, parsing");
        Console.WriteLine("      -> the work needs a thread no matter what. Use Task.Run to get");
        Console.WriteLine("         it OFF the UI thread, or Parallel.* to use several cores.");
        Console.WriteLine();
        Console.WriteLine("  Running one of each:");
        Console.WriteLine();

        var sw = Stopwatch.StartNew();
        await FakeApi.GetAsync("io-bound-example");
        Console.WriteLine($"    I/O bound  : {sw.ElapsedMilliseconds} ms, ~0 CPU used");

        sw.Restart();
        var hash = await Task.Run(() => Cpu.HeavyHash(6_000_000));
        Console.WriteLine($"    CPU bound  : {sw.ElapsedMilliseconds} ms, one core pinned, result {hash}");

        Console.WriteLine();
        Console.WriteLine("  In an ASP.NET app, Task.Run for CPU work does NOT increase capacity -");
        Console.WriteLine("  it moves the work from one pool thread to another. It is only a win");
        Console.WriteLine("  when there is a UI thread you must keep free.");
    }

    // --- 5 -----------------------------------------------------------------
    private static async Task AsyncVoidAsync()
    {
        Console.WriteLine();
        Console.WriteLine("  (a) async Task - the exception comes back to the caller:");

        try
        {
            await ThrowsAsTaskAsync();
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine($"      caught it: {ex.Message}");
        }

        Console.WriteLine();
        Console.WriteLine("  (b) async void - there is no Task, so there is nothing to await and");
        Console.WriteLine("      nothing to catch. The exception is thrown on a pool thread and");
        Console.WriteLine("      terminates the PROCESS.");
        Console.WriteLine();
        Console.WriteLine("      The try/catch below looks correct and will not fire.");
        Console.WriteLine();
        Console.Write("      Type CRASH to prove it (anything else skips): ");

        if (Console.ReadLine()?.Trim().ToUpperInvariant() == "CRASH")
        {
            try
            {
                ThrowsAsVoid();          // returns immediately - the throw happens later
                await Task.Delay(1000);  // ... right about here, on another thread
            }
            catch (InvalidOperationException)
            {
                Console.WriteLine("      you will never see this line");
            }
        }
        else
        {
            Console.WriteLine("      Skipped.");
        }

        Console.WriteLine();
        Console.WriteLine("  The ONE legitimate async void: event handlers, because the event");
        Console.WriteLine("  signature returns void. Wrap the whole body in try/catch when you");
        Console.WriteLine("  write one. (See Demo 09.)");
    }

    private static async Task ThrowsAsTaskAsync()
    {
        await Task.Delay(200);
        throw new InvalidOperationException("thrown from an async Task method");
    }

    private static async void ThrowsAsVoid()
    {
        await Task.Delay(200);
        throw new InvalidOperationException("thrown from an async void method");
    }

    // --- 6 -----------------------------------------------------------------
    private static async Task SyncOverAsyncAsync()
    {
        Console.WriteLine();
        Console.WriteLine("  'Sync over async' = calling .Result or .Wait() on an async method.");
        Console.WriteLine();
        Console.WriteLine("  In a CONSOLE app there is no SynchronizationContext, so it does not");
        Console.WriteLine("  deadlock - it just wastes a thread:");

        var sw = Stopwatch.StartNew();
        var data = FakeApi.GetAsync("blocking-call").Result;   // <-- do not ship this
        Console.WriteLine($"      {data} ({sw.ElapsedMilliseconds} ms, thread blocked the whole time)");

        Console.WriteLine();
        Console.WriteLine("  In WinForms / WPF / classic ASP.NET the SAME LINE deadlocks instantly,");
        Console.WriteLine("  because the continuation needs the UI thread and the UI thread is");
        Console.WriteLine("  blocked waiting for the continuation. Demo 09 has the live version.");
        Console.WriteLine();
        Console.WriteLine("  The fix is never 'add ConfigureAwait(false) until it works'.");
        Console.WriteLine("  The fix is: async all the way up. If a method calls something async,");
        Console.WriteLine("  it becomes async too, all the way to the entry point.");

        await Task.CompletedTask;
    }
}

// ---------------------------------------------------------------------------
public static class FakeApi
{
    public static readonly string[] Endpoints =
    {
        "/api/customers", "/api/orders", "/api/inventory", "/api/pricing", "/api/shipping"
    };

    // Naturally asynchronous: no thread is used while this waits.
    public static async Task<string> GetAsync(string endpoint)
    {
        await Task.Delay(1500);
        return $"{endpoint,-16} -> 200 OK, 4096 bytes";
    }

    // The same call written the blocking way: a thread sits here doing nothing.
    public static string GetBlocking(string endpoint)
    {
        Thread.Sleep(1500);
        return $"{endpoint,-16} -> 200 OK, 4096 bytes";
    }
}

public static class Cpu
{
    // Genuinely CPU bound - no waiting anywhere, just work.
    public static int HeavyHash(int iterations)
    {
        var hash = 17;
        for (var i = 0; i < iterations; i++)
        {
            hash = unchecked(hash * 31 + (i % 97));
        }
        return hash;
    }
}
