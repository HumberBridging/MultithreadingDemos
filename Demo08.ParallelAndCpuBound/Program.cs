using System.Diagnostics;

namespace Demo08ParallelAndCpuBound;

// ---------------------------------------------------------------------------
// SLIDE 9 (Part 2) - "For CPU-bound code, use parallelism."
//
// One scenario: when parallel makes it SLOWER, and how to aggregate
// correctly. Parallel.* is for expensive, independent CPU work - for I/O you
// want Task.WhenAll (Demo 07).
// ---------------------------------------------------------------------------
public static class Program
{
    public static void Main()
    {
        Console.WriteLine($"Logical cores on this machine: {Environment.ProcessorCount}");

        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("=== Demo 08 - Parallel and CPU-bound work ====================");
            Console.WriteLine("  1) When parallel makes it SLOWER");
            Console.WriteLine("  0) Exit");
            Console.Write("Choice: ");

            switch (Console.ReadLine())
            {
                case "1": WhenParallelHurts(); break;
                case "0": return;
                default: Console.WriteLine("Pick 0-1."); break;
            }
        }
    }

    // --- 1 -----------------------------------------------------------------
    private static void WhenParallelHurts()
    {
        var items = Enumerable.Range(0, 2_000_000).ToArray();

        Console.WriteLine();
        Console.WriteLine("  The body here is trivial: multiply by two. Overhead dominates.");
        Console.WriteLine();

        var sw = Stopwatch.StartNew();
        var total = 0L;
        foreach (var i in items) total += i * 2L;
        Console.WriteLine($"    Sequential : {sw.ElapsedMilliseconds,5} ms   (sum {total:N0})");

        sw.Restart();
        var shared = 0L;
        var gate = new object();
        Parallel.ForEach(items, i =>
        {
            lock (gate) { shared += i * 2L; }
        });
        Console.WriteLine($"    Parallel + lock : {sw.ElapsedMilliseconds,5} ms   (sum {shared:N0})");

        sw.Restart();
        var partitioned = 0L;
        Parallel.ForEach(items,
            () => 0L,
            (i, _, local) => local + i * 2L,
            local => Interlocked.Add(ref partitioned, local));
        Console.WriteLine($"    Parallel + local state : {sw.ElapsedMilliseconds,5} ms   (sum {partitioned:N0})");

        Console.WriteLine();
        Console.WriteLine("  Middle row is usually the SLOWEST of the three: every iteration");
        Console.WriteLine("  fights for one lock, so the threads spend their time queueing.");
        Console.WriteLine("  The third row gives each thread its own accumulator and combines");
        Console.WriteLine("  once at the end - that is how you parallelise an aggregation.");
        Console.WriteLine();
        Console.WriteLine("  Takeaway: parallel is a tool for EXPENSIVE, INDEPENDENT work items.");
    }
}
