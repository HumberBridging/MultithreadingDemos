using System.Diagnostics;

namespace Demo02ThreadBasics;

// ---------------------------------------------------------------------------
// SLIDES 4, 7, 8 - Process vs thread, Thread class vs Thread Pool, priority
// ---------------------------------------------------------------------------
public static class Program
{
    public static void Main()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("=== Demo 02 - Thread Basics ==================================");
            Console.WriteLine("  1) Who am I?  (process + current thread info)");
            Console.WriteLine("  2) Thread Pool  (ThreadPool.QueueUserWorkItem)");
            Console.WriteLine("  3) Thread class - FOREGROUND thread");
            Console.WriteLine("  4) Thread class - BACKGROUND thread");
            Console.WriteLine("  5) Thread lifecycle (ThreadState)");
            Console.WriteLine("  6) Thread priority - is it a promise?");
            Console.WriteLine("  0) Exit");
            Console.Write("Choice: ");

            switch (Console.ReadLine())
            {
                case "1": WhoAmI(); break;
                case "2": ThreadPoolDemo(); break;
                case "3": ForegroundThreadDemo(); break;
                case "4": BackgroundThreadDemo(); break;
                case "5": ThreadStateDemo(); break;
                case "6": PriorityDemo(); break;
                case "0": return;
                default: Console.WriteLine("Pick 0-6."); break;
            }
        }
    }

    // --- 1 -----------------------------------------------------------------
    private static void WhoAmI()
    {
        var process = Process.GetCurrentProcess();
        var current = Thread.CurrentThread;

        Console.WriteLine();
        Console.WriteLine("PROCESS  (the OS-level container: memory, handles, resources)");
        Console.WriteLine($"  Name              : {process.ProcessName}");
        Console.WriteLine($"  PID               : {process.Id}");
        Console.WriteLine($"  Working set       : {process.WorkingSet64 / 1024 / 1024} MB");
        Console.WriteLine($"  OS threads alive  : {process.Threads.Count}");
        Console.WriteLine($"  Logical CPU cores : {Environment.ProcessorCount}");

        current.Name ??= "The Main Thread";

        Console.WriteLine();
        Console.WriteLine("THREAD  (a lightweight execution path INSIDE that process)");
        Console.WriteLine($"  Name              : {current.Name}");
        Console.WriteLine($"  Managed id        : {current.ManagedThreadId}");
        Console.WriteLine($"  Is background     : {current.IsBackground}");
        Console.WriteLine($"  Is thread pool    : {current.IsThreadPoolThread}");
        Console.WriteLine($"  Priority          : {current.Priority}");
        Console.WriteLine($"  State             : {current.ThreadState}");

        Console.WriteLine();
        Console.WriteLine("Key point: threads share the process address space. No isolation.");
        Console.WriteLine("One thread crashing the process takes every other thread with it.");
    }

    // --- 2 -----------------------------------------------------------------
    private static void ThreadPoolDemo()
    {
        ThreadPool.GetMinThreads(out var minWorker, out var minIo);
        ThreadPool.GetMaxThreads(out var maxWorker, out var maxIo);

        Console.WriteLine();
        Console.WriteLine($"Thread pool worker threads : min {minWorker}, max {maxWorker}");
        Console.WriteLine($"Thread pool I/O threads    : min {minIo}, max {maxIo}");
        Console.WriteLine();
        Console.WriteLine("Queueing 5 work items. We do NOT create threads - we ask to borrow them.");

        using var allDone = new CountdownEvent(5);

        for (var i = 1; i <= 5; i++)
        {
            var workItemNumber = i;   // capture a copy - see the closure trap in Demo 03

            ThreadPool.QueueUserWorkItem(_ =>
            {
                var t = Thread.CurrentThread;
                Console.WriteLine($"  Work item {workItemNumber} on pool thread {Environment.CurrentManagedThreadId} " +
                                  $"(background={t.IsBackground}, pooled={t.IsThreadPoolThread})");
                Thread.Sleep(1000);
                allDone.Signal();
            });
        }

        allDone.Wait();
        Console.WriteLine("All queued work items completed.");
        Console.WriteLine();
        Console.WriteLine("Pool threads are ALWAYS background threads - the process will not");
        Console.WriteLine("wait for them. That is why we needed a CountdownEvent here.");
    }

    // --- 3 -----------------------------------------------------------------
    private static void ForegroundThreadDemo()
    {
        Console.WriteLine();
        Console.WriteLine("A thread created with 'new Thread(...)' is a FOREGROUND thread by default.");
        Console.WriteLine("The process lives as long as at least one foreground thread lives.");

        var t = new Thread(SlowWork) { Name = "Foreground Worker", IsBackground = false };
        t.Start();

        Console.WriteLine("[main] Returning to the menu immediately - watch the worker keep going.");
    }

    // --- 4 -----------------------------------------------------------------
    private static void BackgroundThreadDemo()
    {
        Console.WriteLine();
        Console.WriteLine("Same code, but IsBackground = true.");
        Console.WriteLine("Choose 0 (Exit) right now: the process dies and this worker is killed mid-job.");

        var t = new Thread(SlowWork) { Name = "Background Worker", IsBackground = true };
        t.Start();
    }

    private static void SlowWork()
    {
        var name = Thread.CurrentThread.Name;
        Console.WriteLine($"  [{name}] started (id {Environment.CurrentManagedThreadId})");

        for (var i = 1; i <= 5; i++)
        {
            Thread.Sleep(1000);
            Console.WriteLine($"  [{name}] step {i} of 5");
        }

        Console.WriteLine($"  [{name}] completed");
    }

    // --- 5 -----------------------------------------------------------------
    private static void ThreadStateDemo()
    {
        var t = new Thread(() =>
        {
            Console.WriteLine($"    (inside the thread, state = {Thread.CurrentThread.ThreadState})");
            Thread.Sleep(1500);
        });

        Console.WriteLine();
        Console.WriteLine($"  Before Start()      : {t.ThreadState}");
        t.Start();
        Console.WriteLine($"  Right after Start() : {t.ThreadState}   <- may be Running or WaitSleepJoin");

        Thread.Sleep(500);
        Console.WriteLine($"  While sleeping      : {t.ThreadState}");

        t.Join();
        Console.WriteLine($"  After Join()        : {t.ThreadState}");

        Console.WriteLine();
        Console.WriteLine("ThreadState is a snapshot, not a guarantee. By the time you read it,");
        Console.WriteLine("the scheduler may already have moved on. Never branch on it.");
    }

    // --- 6 -----------------------------------------------------------------
    private static void PriorityDemo()
    {
        Console.WriteLine();
        Console.WriteLine("Two threads spin for 3 seconds. One is Lowest, one is Highest.");
        Console.WriteLine("Priority is a HINT to the OS scheduler, not a contract.");
        Console.WriteLine($"(This machine has {Environment.ProcessorCount} logical cores - with plenty of");
        Console.WriteLine(" cores free, both threads may finish about the same amount of work.)");
        Console.WriteLine();

        long lowCount = 0;
        long highCount = 0;
        var stop = false;

        var low = new Thread(() => { while (!Volatile.Read(ref stop)) lowCount++; })
        {
            Name = "Lowest",
            Priority = ThreadPriority.Lowest,
            IsBackground = true
        };

        var high = new Thread(() => { while (!Volatile.Read(ref stop)) highCount++; })
        {
            Name = "Highest",
            Priority = ThreadPriority.Highest,
            IsBackground = true
        };

        low.Start();
        high.Start();

        Thread.Sleep(3000);
        Volatile.Write(ref stop, true);

        low.Join();
        high.Join();

        Console.WriteLine($"  Lowest  priority iterations : {lowCount:N0}");
        Console.WriteLine($"  Highest priority iterations : {highCount:N0}");
        Console.WriteLine($"  Ratio (high / low)          : {(lowCount == 0 ? 0 : (double)highCount / lowCount):F2}x");
        Console.WriteLine();
        Console.WriteLine("Run it a few times. The ratio moves. That is the lesson:");
        Console.WriteLine("if your program's correctness depends on priority, it is already broken.");
    }
}
