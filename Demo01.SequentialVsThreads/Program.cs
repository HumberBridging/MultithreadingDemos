using System.Diagnostics;

namespace Demo01SequentialVsThreads;

// ---------------------------------------------------------------------------
// SLIDE 5 - Sequential execution vs parallel
//
// Talking point: threads allow OVERLAP, not magic speed.
// The three methods below do the same total amount of waiting every time.
// Only the wall-clock time changes.
// ---------------------------------------------------------------------------
public static class Program
{
    public static void Main()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("=== Demo 01 - Sequential vs Threads ==========================");
            Console.WriteLine("  1) Run sequentially (one thread does everything)");
            Console.WriteLine("  2) Run on three threads - main does NOT wait");
            Console.WriteLine("  3) Run on three threads - main waits with Join()");
            Console.WriteLine("  0) Exit");
            Console.Write("Choice: ");

            switch (Console.ReadLine())
            {
                case "1": RunSequential(); break;
                case "2": RunThreadsWithoutJoin(); break;
                case "3": RunThreadsWithJoin(); break;
                case "0": return;
                default: Console.WriteLine("Pick 0-3."); break;
            }
        }
    }

    private static void RunSequential()
    {
        Banner("SEQUENTIAL");
        var sw = Stopwatch.StartNew();

        MethodA();
        MethodB();
        MethodC();

        sw.Stop();
        Console.WriteLine($"[main] All work finished. Elapsed: {sw.ElapsedMilliseconds} ms");
        Console.WriteLine("Notice: total time is the SUM of the three methods.");
    }

    private static void RunThreadsWithoutJoin()
    {
        Banner("THREADS - NO JOIN");
        var sw = Stopwatch.StartNew();

        var threadA = new Thread(MethodA) { Name = "Thread A" };
        var threadB = new Thread(MethodB) { Name = "Thread B" };
        var threadC = new Thread(MethodC) { Name = "Thread C" };

        threadA.Start();
        threadB.Start();
        threadC.Start();

        sw.Stop();
        Console.WriteLine($"[main] Main thread reached the end after {sw.ElapsedMilliseconds} ms.");
        Console.WriteLine("Notice: main claims to be done while the work is still running.");
        Console.WriteLine("These are FOREGROUND threads, so the process stays alive until they finish.");
        Console.WriteLine("(Wait for the 'Finished' lines before choosing the next option.)");
    }

    private static void RunThreadsWithJoin()
    {
        Banner("THREADS - WITH JOIN");
        var sw = Stopwatch.StartNew();

        var threads = new[]
        {
            new Thread(MethodA) { Name = "Thread A" },
            new Thread(MethodB) { Name = "Thread B" },
            new Thread(MethodC) { Name = "Thread C" }
        };

        foreach (var t in threads) t.Start();
        foreach (var t in threads) t.Join();   // <-- block main until each one ends

        sw.Stop();
        Console.WriteLine($"[main] All work finished. Elapsed: {sw.ElapsedMilliseconds} ms");
        Console.WriteLine("Notice: total time is now the LONGEST method, not the sum.");
        Console.WriteLine("Discussion: what did we pay for that? (complexity, no ordering guarantee)");
    }

    // --- the "work" -------------------------------------------------------
    // Each method waits a different way but the total wait is deliberately
    // different so students can see which one dominates the parallel run.

    private static void MethodA() => DoWork(nameof(MethodA), iterations: 20, delayMs: 100);   // ~2.0 s
    private static void MethodB() => DoWork(nameof(MethodB), iterations: 10, delayMs: 400);   // ~4.0 s
    private static void MethodC() => DoWork(nameof(MethodC), iterations: 100, delayMs: 10);   // ~1.0 s

    private static void DoWork(string name, int iterations, int delayMs)
    {
        var threadName = Thread.CurrentThread.Name ?? "main";
        var sw = Stopwatch.StartNew();

        Console.WriteLine($"  -> Started  {name,-8} on '{threadName}' (id {Environment.CurrentManagedThreadId})");

        for (var i = 0; i < iterations; i++)
        {
            Thread.Sleep(delayMs);   // pretend this is a database call or a file read
        }

        sw.Stop();
        Console.WriteLine($"  <- Finished {name,-8} on '{threadName}' (id {Environment.CurrentManagedThreadId}) after {sw.ElapsedMilliseconds} ms");
    }

    private static void Banner(string title)
    {
        Console.WriteLine();
        Console.WriteLine($"--- {title} ---");
        Console.WriteLine($"[main] Main thread id = {Environment.CurrentManagedThreadId}");
    }
}
