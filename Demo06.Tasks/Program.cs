using System.Diagnostics;

namespace Demo06Tasks;

// ---------------------------------------------------------------------------
// SLIDES 6, 7 (Part 2) - Task Based Asynchronous Pattern
//
// A Task is a PROMISE OF A RESULT, not a thread. Some tasks never touch a
// thread at all (see option 6). That single sentence is the whole module.
// ---------------------------------------------------------------------------
public static class Program
{
    public static async Task Main()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("=== Demo 06 - Tasks ==========================================");
            Console.WriteLine("  1) Task.Run and the task lifecycle");
            Console.WriteLine("  2) Task<T> - getting a value back");
            Console.WriteLine("  3) WhenAll and WhenAny");
            Console.WriteLine("  4) Cancellation with CancellationTokenSource");
            Console.WriteLine("  5) Exceptions: await vs .Result");
            Console.WriteLine("  6) Task.Delay vs Thread.Sleep - the thread you did not use");
            Console.WriteLine("  0) Exit");
            Console.Write("Choice: ");

            switch (Console.ReadLine())
            {
                case "1": await LifecycleAsync(); break;
                case "2": await ResultsAsync(); break;
                case "3": await WhenAllWhenAnyAsync(); break;
                case "4": await CancellationAsync(); break;
                case "5": await ExceptionsAsync(); break;
                case "6": await DelayVsSleepAsync(); break;
                case "0": return;
                default: Console.WriteLine("Pick 0-6."); break;
            }
        }
    }

    // --- 1 -----------------------------------------------------------------
    private static async Task LifecycleAsync()
    {
        Console.WriteLine();
        Console.WriteLine($"  Main thread id: {Environment.CurrentManagedThreadId}");

        var task = Task.Run(() =>
        {
            Console.WriteLine($"    Task body running on thread {Environment.CurrentManagedThreadId} " +
                              $"(pool thread: {Thread.CurrentThread.IsThreadPoolThread})");
            Thread.Sleep(1500);
            Console.WriteLine("    Task body finished");
        });

        Console.WriteLine($"  Immediately after Task.Run : {task.Status}");
        await Task.Delay(300);
        Console.WriteLine($"  300 ms later               : {task.Status}");

        await task;

        Console.WriteLine($"  After await                : {task.Status}");
        Console.WriteLine($"  IsCompletedSuccessfully    : {task.IsCompletedSuccessfully}");
        Console.WriteLine();
        Console.WriteLine("  Task.Run queues work on the THREAD POOL. You did not create a thread,");
        Console.WriteLine("  you borrowed one - and you got a handle to the outcome.");
    }

    // --- 2 -----------------------------------------------------------------
    private static async Task ResultsAsync()
    {
        Console.WriteLine();
        Console.WriteLine("  With threads, returning a value meant mutating a shared field.");
        Console.WriteLine("  With Task<T> the result comes back to you. No shared state, no lock.");
        Console.WriteLine();

        Task<int> countTask = Task.Run(() =>
        {
            var total = 0;
            for (var i = 1; i <= 5_000_000; i++) total += i % 7;
            return total;
        });

        Console.WriteLine("  Main thread is free while that runs...");

        var result = await countTask;
        Console.WriteLine($"  Result: {result:N0}");
        Console.WriteLine();
        Console.WriteLine("  'await countTask' unwraps Task<int> into int.");
        Console.WriteLine("  '.Result' would do the same thing but BLOCK the calling thread. Do not.");
    }

    // --- 3 -----------------------------------------------------------------
    private static async Task WhenAllWhenAnyAsync()
    {
        Console.WriteLine();
        Console.WriteLine("  WhenAll - wait for every task, collect every result.");

        var sw = Stopwatch.StartNew();

        var tasks = new[]
        {
            SimulateServiceCallAsync("inventory", 1500),
            SimulateServiceCallAsync("pricing",   1000),
            SimulateServiceCallAsync("shipping",  2000)
        };

        var results = await Task.WhenAll(tasks);

        Console.WriteLine($"  All three finished in {sw.ElapsedMilliseconds} ms (slowest was 2000 ms)");
        foreach (var r in results) Console.WriteLine($"    {r}");

        Console.WriteLine();
        Console.WriteLine("  WhenAny - take the first answer and move on (e.g. mirrored servers).");

        sw.Restart();

        var mirrors = new List<Task<string>>
        {
            SimulateServiceCallAsync("mirror-eu", 2500),
            SimulateServiceCallAsync("mirror-us", 900),
            SimulateServiceCallAsync("mirror-ap", 1800)
        };

        var winner = await Task.WhenAny(mirrors);
        Console.WriteLine($"  First responder after {sw.ElapsedMilliseconds} ms: {await winner}");
        Console.WriteLine();
        Console.WriteLine("  The two losers are STILL RUNNING. WhenAny does not cancel them -");
        Console.WriteLine("  that is your job (option 4).");

        await Task.WhenAll(mirrors);

        Console.WriteLine();
        Console.WriteLine("  WhenAny and a FAULTED winner - WhenAny itself never throws.");

        var t1 = Task.Delay(1000).ContinueWith(_ => throw new Exception("Task 1 failed"));
        var t2 = Task.Delay(1000).ContinueWith(_ => throw new Exception("Task 2 failed"));

        var completedTask = await Task.WhenAny(t1, t2);   // does NOT throw, even though the winner faulted

        Console.WriteLine($"  Winner status: {completedTask.Status}");
        if (completedTask.IsFaulted)
        {
            // Nothing was thrown for us - we have to look at the winner ourselves
            // (or 'await completedTask', which WOULD rethrow its exception here).
            foreach (var inner in completedTask.Exception.InnerExceptions)
                Console.WriteLine($"  Task failed with exception: {inner.Message}");
        }

        // The loser also faulted. Observe it too, so its exception is not silently lost.
        var loser = completedTask == t1 ? t2 : t1;
        try { await loser; }
        catch (Exception ex) { Console.WriteLine($"  The other task failed as well: {ex.Message}"); }
    }

    private static async Task<string> SimulateServiceCallAsync(string name, int ms)
    {
        await Task.Delay(ms);
        return $"{name} responded after {ms} ms";
    }

    // --- 4 -----------------------------------------------------------------
    private static async Task CancellationAsync()
    {
        Console.WriteLine();
        Console.WriteLine("  Counting to 10, but we cancel after 3 seconds.");
        Console.WriteLine("  Cancellation in .NET is COOPERATIVE: nobody kills your task, you");
        Console.WriteLine("  have to check the token and stop.");
        Console.WriteLine();

        using var cts = new CancellationTokenSource();
        cts.CancelAfter(TimeSpan.FromSeconds(3));

        try
        {
            await CountAsync(10, cts.Token);
            Console.WriteLine("  Counted all the way to 10.");
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("  Caught OperationCanceledException - clean, expected shutdown.");
        }

        Console.WriteLine();
        Console.WriteLine("  Note ThrowIfCancellationRequested() vs just returning: throwing puts");
        Console.WriteLine("  the task into the Canceled state, which callers can detect.");
        Console.WriteLine("  Silently returning makes a cancelled task look successful.");
    }

    private static async Task CountAsync(int max, CancellationToken token)
    {
        for (var i = 1; i <= max; i++)
        {
            token.ThrowIfCancellationRequested();
            Console.WriteLine($"    {i}");
            await Task.Delay(700, token);
        }
    }

    // --- 5 -----------------------------------------------------------------
    private static async Task ExceptionsAsync()
    {
        Console.WriteLine();
        Console.WriteLine("  (a) await unwraps the exception - ordinary try/catch works:");

        try
        {
            await FailingTaskAsync("boom A");
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine($"      caught {ex.GetType().Name}: {ex.Message}");
        }

        Console.WriteLine();
        Console.WriteLine("  (b) .Wait() / .Result wrap it in an AggregateException:");

        try
        {
            FailingTaskAsync("boom B").Wait();
        }
        catch (AggregateException ex)
        {
            Console.WriteLine($"      caught {ex.GetType().Name}");
            foreach (var inner in ex.InnerExceptions)
                Console.WriteLine($"        inner -> {inner.GetType().Name}: {inner.Message}");
        }

        Console.WriteLine();
        Console.WriteLine("  (c) WhenAll: await surfaces only the FIRST exception.");
        Console.WriteLine("      The full set is on the returned Task.");

        var tasks = new[]
        {
            FailingTaskAsync("first failure"),
            FailingTaskAsync("second failure"),
            Task.Delay(100)
        };

        var whenAll = Task.WhenAll(tasks);

        try
        {
            await whenAll;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"      await gave us just: {ex.Message}");
            Console.WriteLine($"      whenAll.Exception holds all {whenAll.Exception.InnerExceptions.Count}:");
            foreach (var inner in whenAll.Exception.InnerExceptions)
                Console.WriteLine($"        - {inner.Message}");
        }
    }

    private static async Task FailingTaskAsync(string message)
    {
        await Task.Delay(200);
        throw new InvalidOperationException(message);
    }

    // --- 6 -----------------------------------------------------------------
    private static async Task DelayVsSleepAsync()
    {
        Console.WriteLine();
        Console.WriteLine("  50 operations that each 'wait' 2 seconds.");
        Console.WriteLine();
        Console.WriteLine("  Heads up: the FIRST run below is slow on purpose. The thread pool");
        Console.WriteLine("  injects new threads only gradually, so 50 blocked threads take a");
        Console.WriteLine("  while to service. That delay IS the demo.");
        Console.WriteLine();

        ThreadPool.GetAvailableThreads(out var before, out _);
        Console.WriteLine($"  Available pool worker threads at rest: {before}");

        Console.WriteLine();
        Console.WriteLine("  -- Thread.Sleep inside Task.Run (blocking) --");
        var sw = Stopwatch.StartNew();
        var blocking = Enumerable.Range(0, 50)
                                 .Select(_ => Task.Run(() => Thread.Sleep(2000)))
                                 .ToArray();

        await Task.Delay(500);
        ThreadPool.GetAvailableThreads(out var during, out _);
        Console.WriteLine($"     Available pool threads mid-run: {during}  (starved: {before - during} in use)");

        await Task.WhenAll(blocking);
        Console.WriteLine($"     Finished in {sw.ElapsedMilliseconds} ms");

        Console.WriteLine();
        Console.WriteLine("  -- Task.Delay (non-blocking) --");
        sw.Restart();
        var nonBlocking = Enumerable.Range(0, 50)
                                    .Select(_ => Task.Delay(2000))
                                    .ToArray();

        await Task.Delay(500);
        ThreadPool.GetAvailableThreads(out var during2, out _);
        Console.WriteLine($"     Available pool threads mid-run: {during2}  (barely moved)");

        await Task.WhenAll(nonBlocking);
        Console.WriteLine($"     Finished in {sw.ElapsedMilliseconds} ms");

        Console.WriteLine();
        Console.WriteLine("  Same work, very different cost - and the blocking run is SLOWER,");
        Console.WriteLine("  because the pool only adds threads gradually. That is starvation.");
        Console.WriteLine("  Thread.Sleep parks a thread. Task.Delay parks NOTHING - it registers");
        Console.WriteLine("  a timer callback and the thread goes back to the pool.");
        Console.WriteLine();
        Console.WriteLine("  This is the slide-3 line made real: async is not about speed,");
        Console.WriteLine("  it is about not wasting threads.");
    }
}
