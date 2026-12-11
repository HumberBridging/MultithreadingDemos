using System.Diagnostics;

namespace Demo04Deadlocks;

// ---------------------------------------------------------------------------
// SLIDE 10 - Deadlocks
//
// Two threads, two locks, opposite order. Each holds what the other needs.
// The demo threads are BACKGROUND threads and every wait has a timeout, so
// the app detects the deadlock and returns you to the menu instead of hanging.
// ---------------------------------------------------------------------------
public static class Program
{
    public static void Main()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("=== Demo 04 - Deadlocks ======================================");
            Console.WriteLine("  1) Deadlock it  (two transfers, opposite lock order)");
            Console.WriteLine("  2) Fix A: always take locks in the same order");
            Console.WriteLine("  3) Fix B: Monitor.TryEnter with a timeout");
            Console.WriteLine("  4) Why 'lock' around an await is a trap  (see Demo 07)");
            Console.WriteLine("  0) Exit");
            Console.Write("Choice: ");

            switch (Console.ReadLine())
            {
                case "1": DeadlockIt(); break;
                case "2": FixedByOrdering(); break;
                case "3": FixedByTimeout(); break;
                case "4": LockAroundAwaitNote(); break;
                case "0": return;
                default: Console.WriteLine("Pick 0-4."); break;
            }
        }
    }

    // --- 1 -----------------------------------------------------------------
    private static void DeadlockIt()
    {
        Console.WriteLine();
        Console.WriteLine("Thread 1: transfer A -> B   (locks A, then B)");
        Console.WriteLine("Thread 2: transfer B -> A   (locks B, then A)");
        Console.WriteLine();

        // Fresh lock objects per run - the deadlocked threads below never release
        // theirs, so we must not share them with the other menu options.
        var accountA = new object();
        var accountB = new object();

        var t1 = new Thread(() => Transfer("Thread 1", accountA, "A", accountB, "B")) { IsBackground = true };
        var t2 = new Thread(() => Transfer("Thread 2", accountB, "B", accountA, "A")) { IsBackground = true };

        t1.Start();
        t2.Start();

        var finished = t1.Join(TimeSpan.FromSeconds(5)) & t2.Join(TimeSpan.FromSeconds(5));

        Console.WriteLine();
        if (finished)
        {
            Console.WriteLine("Both transfers completed - you got lucky with the timing.");
            Console.WriteLine("Run it again. That unreliability is exactly the problem.");
        }
        else
        {
            Console.WriteLine("DEADLOCK. Neither thread will ever finish.");
            Console.WriteLine("Nothing crashed. No exception. No CPU usage. The work simply stops.");
            Console.WriteLine("In production this looks like 'the API got slow', which is why");
            Console.WriteLine("deadlocks are so expensive to diagnose.");
            Console.WriteLine();
            Console.WriteLine("(The two stuck threads are background threads and will be");
            Console.WriteLine(" cleaned up when you exit.)");
        }
    }

    private static void Transfer(string who, object firstLock, string firstName, object secondLock, string secondName)
    {
        Console.WriteLine($"  [{who}] wants {firstName}");
        lock (firstLock)
        {
            Console.WriteLine($"  [{who}] HOLDS {firstName}");
            Thread.Sleep(500);                       // let the other thread grab its first lock

            Console.WriteLine($"  [{who}] now wants {secondName} ...");
            lock (secondLock)
            {
                Console.WriteLine($"  [{who}] HOLDS {firstName} and {secondName} - transfer done");
            }
        }
    }

    // --- 2 -----------------------------------------------------------------
    private static void FixedByOrdering()
    {
        Console.WriteLine();
        Console.WriteLine("Same two transfers, but BOTH threads take A before B.");
        Console.WriteLine("A cycle is impossible if everyone walks the locks in the same direction.");
        Console.WriteLine();

        var accountA = new object();
        var accountB = new object();

        var t1 = new Thread(() => Transfer("Thread 1", accountA, "A", accountB, "B")) { IsBackground = true };
        var t2 = new Thread(() => Transfer("Thread 2", accountA, "A", accountB, "B")) { IsBackground = true };

        t1.Start();
        t2.Start();
        t1.Join();
        t2.Join();

        Console.WriteLine();
        Console.WriteLine("Completed. In real code the ordering rule is usually 'lock accounts by");
        Console.WriteLine("ascending account id' - a rule the whole codebase has to agree on.");
    }

    // --- 3 -----------------------------------------------------------------
    private static void FixedByTimeout()
    {
        Console.WriteLine();
        Console.WriteLine("Opposite order again, but the second lock is taken with");
        Console.WriteLine("Monitor.TryEnter(lock, timeout). If we cannot get it, we back off.");
        Console.WriteLine();

        var accountA = new object();
        var accountB = new object();

        var t1 = new Thread(() => TransferWithTimeout("Thread 1", accountA, "A", accountB, "B")) { IsBackground = true };
        var t2 = new Thread(() => TransferWithTimeout("Thread 2", accountB, "B", accountA, "A")) { IsBackground = true };

        t1.Start();
        t2.Start();
        t1.Join();
        t2.Join();

        Console.WriteLine();
        Console.WriteLine("Nothing hangs. Note the trade-off: we turned a deadlock into a");
        Console.WriteLine("failed operation that somebody now has to retry.");
    }

    private static void TransferWithTimeout(string who, object firstLock, string firstName, object secondLock, string secondName)
    {
        var sw = Stopwatch.StartNew();

        lock (firstLock)
        {
            Console.WriteLine($"  [{who}] HOLDS {firstName}");
            Thread.Sleep(500);

            var acquired = false;
            try
            {
                Monitor.TryEnter(secondLock, TimeSpan.FromSeconds(2), ref acquired);

                if (acquired)
                {
                    Console.WriteLine($"  [{who}] HOLDS {firstName} and {secondName} - transfer done");
                }
                else
                {
                    Console.WriteLine($"  [{who}] gave up on {secondName} after {sw.ElapsedMilliseconds} ms - backing off");
                }
            }
            finally
            {
                if (acquired) Monitor.Exit(secondLock);
            }
        }
    }

    // --- 4 -----------------------------------------------------------------
    private static void LockAroundAwaitNote()
    {
        Console.WriteLine();
        Console.WriteLine("You cannot write 'await' inside a lock block - the compiler rejects it.");
        Console.WriteLine();
        Console.WriteLine("    lock (_gate)");
        Console.WriteLine("    {");
        Console.WriteLine("        await SomethingAsync();   // CS1996 - compiler error");
        Console.WriteLine("    }");
        Console.WriteLine();
        Console.WriteLine("Why: lock ownership belongs to a THREAD. After an await, the");
        Console.WriteLine("continuation may resume on a different thread, so the release would");
        Console.WriteLine("come from a thread that never took the lock.");
        Console.WriteLine();
        Console.WriteLine("If you genuinely need to serialise async work, use SemaphoreSlim:");
        Console.WriteLine();
        Console.WriteLine("    await _gate.WaitAsync();");
        Console.WriteLine("    try  { await SomethingAsync(); }");
        Console.WriteLine("    finally { _gate.Release(); }");
        Console.WriteLine();
        Console.WriteLine("Demo 07 shows the other classic async deadlock: blocking on .Result.");
    }
}
