using System.Diagnostics;

namespace Demo05Synchronization;

// ---------------------------------------------------------------------------
// SLIDE 11 - Thread synchronization
//
// Every option runs the SAME scenario so the differences are about the tool,
// not the workload: several threads want to use one shared "printer".
// ---------------------------------------------------------------------------
public static class Program
{
    private static readonly object Gate = new();
    private static readonly Stopwatch Clock = Stopwatch.StartNew();

    public static void Main()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("=== Demo 05 - Thread Synchronization =========================");
            Console.WriteLine("  MUTUAL EXCLUSION - one at a time");
            Console.WriteLine("    1) No synchronization at all (the baseline mess)");
            Console.WriteLine("    2) lock");
            Console.WriteLine("    3) Monitor + try/finally  (what happens when it throws)");
            Console.WriteLine("    4) Mutex");
            Console.WriteLine("  THROTTLING - N at a time");
            Console.WriteLine("    5) SemaphoreSlim (allow 3 concurrent)");
            Console.WriteLine("  SIGNALLING - wait for something to happen");
            Console.WriteLine("    6) ManualResetEventSlim - 1 writer, many readers");
            Console.WriteLine("    7) AutoResetEvent - a turnstile, one thread per signal");
            Console.WriteLine("  READ-HEAVY DATA");
            Console.WriteLine("    8) ReaderWriterLockSlim");
            Console.WriteLine("    9) Cheat sheet: which one do I reach for?");
            Console.WriteLine("    0) Exit");
            Console.Write("Choice: ");

            switch (Console.ReadLine())
            {
                case "1": NoSync(); break;
                case "2": WithLock(); break;
                case "3": WithMonitor(); break;
                case "4": WithMutex(); break;
                case "5": WithSemaphore(); break;
                case "6": WithManualResetEvent(); break;
                case "7": WithAutoResetEvent(); break;
                case "8": WithReaderWriterLock(); break;
                case "9": CheatSheet(); break;
                case "0": return;
                default: Console.WriteLine("Pick 0-9."); break;
            }
        }
    }

    // --- 1 -----------------------------------------------------------------
    private static void NoSync()
    {
        Header("5 threads all use the printer at once. Watch the jobs interleave.");
        RunWorkers(5, id => Print(id, "printing", 1200));
        Footer("The 'printer' produced garbage: every job overlapped every other job.");
    }

    // --- 2 -----------------------------------------------------------------
    private static void WithLock()
    {
        Header("Same 5 threads, but the printing happens inside lock (Gate).");
        RunWorkers(5, id =>
        {
            Log(id, "waiting for the printer");
            lock (Gate)
            {
                Print(id, "printing", 1200);
            }
        });
        Footer("Clean output, but total time is now the SUM. The lock serialised everything.");
    }

    // --- 3 -----------------------------------------------------------------
    private static void WithMonitor()
    {
        Header("lock is just syntax sugar for Monitor.Enter / Monitor.Exit in a try-finally.");
        Console.WriteLine("Every second job throws. Watch that the lock is still released.");
        Console.WriteLine();

        RunWorkers(5, id =>
        {
            var lockTaken = false;
            try
            {
                Monitor.Enter(Gate, ref lockTaken);
                Log(id, "entered the critical section");
                Thread.Sleep(600);

                if (id % 2 == 0)
                    throw new InvalidOperationException($"Job {id} jammed the printer");

                Log(id, "finished cleanly");
            }
            catch (InvalidOperationException ex)
            {
                Log(id, $"ERROR - {ex.Message}");
            }
            finally
            {
                if (lockTaken) Monitor.Exit(Gate);
                Log(id, "released the lock");
            }
        });

        Footer("Without the finally block, one exception would deadlock every remaining thread.");
    }

    // --- 4 -----------------------------------------------------------------
    private static void WithMutex()
    {
        Header("Mutex - like lock, but it is an OS kernel object.");
        Console.WriteLine("Slower than lock. Worth it only when you need what lock cannot do:");
        Console.WriteLine("a NAMED mutex is visible to other PROCESSES on the machine.");
        Console.WriteLine();

        using var mutex = new Mutex();

        RunWorkers(4, id =>
        {
            Log(id, "waiting on the mutex");
            mutex.WaitOne();
            try
            {
                Print(id, "printing", 900);
            }
            finally
            {
                mutex.ReleaseMutex();   // must be released by the SAME thread that took it
            }
        });

        Footer("A Mutex has thread affinity: releasing it from another thread throws.");
    }

    // --- 5 -----------------------------------------------------------------
    private static void WithSemaphore()
    {
        Header("SemaphoreSlim(3) - a counter, not a lock. Up to 3 threads inside at once.");
        Console.WriteLine("This is how you throttle: 'at most 3 concurrent calls to that API'.");
        Console.WriteLine();

        using var semaphore = new SemaphoreSlim(initialCount: 3, maxCount: 3);

        RunWorkers(9, id =>
        {
            Log(id, "waiting for a slot");
            semaphore.Wait();
            try
            {
                Print(id, $"working (slots left: {semaphore.CurrentCount})", 1000);
            }
            finally
            {
                semaphore.Release();
            }
        });

        Footer("Jobs came through in batches of 3. SemaphoreSlim also has WaitAsync() - " +
               "the only one of these that plays nicely with async/await.");
    }

    // --- 6 -----------------------------------------------------------------
    private static void WithManualResetEvent()
    {
        Header("ManualResetEventSlim - a gate. Set() opens it and it STAYS open.");
        Console.WriteLine("Scenario: 4 readers must not read until the writer has finished.");
        Console.WriteLine();

        using var dataReady = new ManualResetEventSlim(initialState: false);
        var threads = new List<Thread>();

        var writer = new Thread(() =>
        {
            Log(0, "writer is loading the data...");
            Thread.Sleep(2500);
            Log(0, "writer done - opening the gate for everyone");
            dataReady.Set();
        }) { Name = "writer", IsBackground = true };

        threads.Add(writer);
        writer.Start();

        for (var i = 1; i <= 4; i++)
        {
            var id = i;
            var reader = new Thread(() =>
            {
                Log(id, "reader waiting at the gate");
                dataReady.Wait();
                Log(id, "reader is through - reading data");
            }) { IsBackground = true };

            threads.Add(reader);
            reader.Start();
        }

        foreach (var t in threads) t.Join();
        Footer("One Set() released ALL four readers at the same moment.");
    }

    // --- 7 -----------------------------------------------------------------
    private static void WithAutoResetEvent()
    {
        Header("AutoResetEvent - a turnstile. Each Set() lets exactly ONE thread through,");
        Console.WriteLine("then it closes itself again.");
        Console.WriteLine("Started with initialState: true so the first thread walks straight in.");
        Console.WriteLine();

        using var turnstile = new AutoResetEvent(initialState: true);

        RunWorkers(4, id =>
        {
            Log(id, "queued at the turnstile");
            turnstile.WaitOne();
            Print(id, "through the turnstile", 900);
            turnstile.Set();          // let the next one in
        });

        Footer("Never Set() this from the outside 'to get things moving' - you will let a " +
               "thread into a critical section that another thread is still using.");
    }

    // --- 8 -----------------------------------------------------------------
    private static void WithReaderWriterLock()
    {
        Header("ReaderWriterLockSlim - many readers together, writers exclusive.");
        Console.WriteLine("Use when reads massively outnumber writes (caches, config, lookups).");
        Console.WriteLine();

        using var rwLock = new ReaderWriterLockSlim();
        var threads = new List<Thread>();

        for (var i = 1; i <= 5; i++)
        {
            var id = i;
            var reader = new Thread(() =>
            {
                rwLock.EnterReadLock();
                try
                {
                    Log(id, $"READING (concurrent readers: {rwLock.CurrentReadCount})");
                    Thread.Sleep(1200);
                }
                finally { rwLock.ExitReadLock(); }
            }) { IsBackground = true };

            threads.Add(reader);
            reader.Start();
        }

        Thread.Sleep(300);

        var writer = new Thread(() =>
        {
            Log(99, "writer wants exclusive access...");
            rwLock.EnterWriteLock();
            try
            {
                Log(99, "WRITING - everybody else is locked out");
                Thread.Sleep(1000);
            }
            finally { rwLock.ExitWriteLock(); }
        }) { IsBackground = true };

        threads.Add(writer);
        writer.Start();

        foreach (var t in threads) t.Join();
        Footer("The five readers overlapped. The writer waited for all of them, then ran alone.");
    }

    // --- 9 -----------------------------------------------------------------
    private static void CheatSheet()
    {
        Console.WriteLine();
        Console.WriteLine("  I need to...                                  Use");
        Console.WriteLine("  ------------------------------------------    ---------------------");
        Console.WriteLine("  increment / swap a single number              Interlocked");
        Console.WriteLine("  protect a few lines of shared state           lock");
        Console.WriteLine("  ...and handle exceptions explicitly           Monitor + try/finally");
        Console.WriteLine("  limit concurrency to N                        SemaphoreSlim(N)");
        Console.WriteLine("  do the same, inside async code                SemaphoreSlim.WaitAsync");
        Console.WriteLine("  block until something is ready (once)         ManualResetEventSlim");
        Console.WriteLine("  release one waiter per signal                 AutoResetEvent");
        Console.WriteLine("  many readers, rare writer                     ReaderWriterLockSlim");
        Console.WriteLine("  coordinate across PROCESSES                   named Mutex / Semaphore");
        Console.WriteLine("  share a collection between threads            System.Collections.Concurrent");
        Console.WriteLine();
        Console.WriteLine("  Best answer of all: do not share mutable state. Demo 06 and 07 show");
        Console.WriteLine("  how Tasks let you return results instead of mutating a shared field.");
    }

    // --- helpers ------------------------------------------------------------
    private static void RunWorkers(int count, Action<int> work)
    {
        var sw = Stopwatch.StartNew();
        var threads = new Thread[count];

        for (var i = 0; i < count; i++)
        {
            var id = i + 1;
            threads[i] = new Thread(() => work(id)) { IsBackground = true, Name = $"worker-{id}" };
        }

        foreach (var t in threads) t.Start();
        foreach (var t in threads) t.Join();

        sw.Stop();
        Console.WriteLine();
        Console.WriteLine($"  Total wall-clock time: {sw.ElapsedMilliseconds} ms");
    }

    private static void Print(int id, string what, int durationMs)
    {
        Log(id, $"START  {what}");
        Thread.Sleep(durationMs);
        Log(id, $"END    {what}");
    }

    private static void Log(int id, string message) =>
        Console.WriteLine($"  [{Clock.Elapsed.TotalSeconds,6:F2}s] job {id,2} (thread {Environment.CurrentManagedThreadId,3}) : {message}");

    private static void Header(string text)
    {
        Console.WriteLine();
        Console.WriteLine(text);
        Console.WriteLine();
    }

    private static void Footer(string text)
    {
        Console.WriteLine();
        Console.WriteLine($"  >> {text}");
    }
}
