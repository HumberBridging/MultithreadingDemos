using System.Diagnostics;

namespace Demo03RaceConditions;

// ---------------------------------------------------------------------------
// SLIDE 9 - Race conditions
//
// Two separate bugs live in this file and students routinely confuse them:
//
//   (a) RESULT RACE   - you read a value before the writers have finished.
//   (b) LOST UPDATE   - two threads read-modify-write the same field and one
//                       update silently disappears. balance++ is NOT atomic.
//
// Option 1 shows (a). Option 2 shows (b) and fails every single run.
// ---------------------------------------------------------------------------
public static class Program
{
    public static void Main()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("=== Demo 03 - Race Conditions ================================");
            Console.WriteLine("  1) Bank account - 'the answer should be 650'");
            Console.WriteLine("  2) Lost updates - guaranteed wrong every time");
            Console.WriteLine("  3) Fix A: lock");
            Console.WriteLine("  4) Fix B: Interlocked");
            Console.WriteLine("  5) Benchmark: no sync vs lock vs Interlocked");
            Console.WriteLine("  6) Bonus: the closure capture trap");
            Console.WriteLine("  0) Exit");
            Console.Write("Choice: ");

            switch (Console.ReadLine())
            {
                case "1": BankAccount(); break;
                case "2": LostUpdates(); break;
                case "3": FixedWithLock(); break;
                case "4": FixedWithInterlocked(); break;
                case "5": Benchmark(); break;
                case "6": ClosureTrap(); break;
                case "0": return;
                default: Console.WriteLine("Pick 0-6."); break;
            }
        }
    }

    // --- 1 : the story ------------------------------------------------------
    private static void BankAccount()
    {
        Console.WriteLine();
        Console.WriteLine("Opening balance 50, then +100, -500, +1000.");
        Console.WriteLine("On paper the closing balance is 650.");
        Console.WriteLine();

        var account = new BankAccount(50);

        var t1 = new Thread(account.Deposit100);
        var t2 = new Thread(account.Withdraw500);
        var t3 = new Thread(account.Deposit1000);

        t1.Start();
        t2.Start();
        t3.Start();

        Console.WriteLine($"  Balance read by main thread : {account.Balance}");
        Console.WriteLine("  ^ almost certainly NOT 650 - main read the field before the");
        Console.WriteLine("    three threads had done anything. That is a RESULT race.");

        t1.Join();
        t2.Join();
        t3.Join();

        Console.WriteLine($"  Balance after Join()        : {account.Balance}");
        Console.WriteLine();
        Console.WriteLine("Join() fixed the ordering. It did NOT make the account thread safe -");
        Console.WriteLine("option 2 shows what is still broken.");
    }

    // --- 2 : the real bug ---------------------------------------------------
    private static void LostUpdates()
    {
        const int threadCount = 4;
        const int incrementsPerThread = 250_000;
        var expected = threadCount * incrementsPerThread;

        Console.WriteLine();
        Console.WriteLine($"{threadCount} threads x {incrementsPerThread:N0} increments of a shared int.");
        Console.WriteLine($"Expected final value: {expected:N0}");
        Console.WriteLine();
        Console.WriteLine("Running 5 times so nobody can say 'it worked on my machine':");

        for (var run = 1; run <= 5; run++)
        {
            var counter = new UnsafeCounter();
            RunThreads(threadCount, () =>
            {
                for (var i = 0; i < incrementsPerThread; i++) counter.Increment();
            });

            var lost = expected - counter.Value;
            Console.WriteLine($"  Run {run}: got {counter.Value,10:N0}   lost {lost,10:N0} updates");
        }

        Console.WriteLine();
        Console.WriteLine("Why? 'count++' compiles to three steps:");
        Console.WriteLine("    1. read count into a register");
        Console.WriteLine("    2. add 1");
        Console.WriteLine("    3. write it back");
        Console.WriteLine("A second thread can read the OLD value between step 1 and step 3.");
        Console.WriteLine("Both threads then write the same number. One increment vanishes.");
    }

    // --- 3 -----------------------------------------------------------------
    private static void FixedWithLock()
    {
        const int threadCount = 4;
        const int incrementsPerThread = 250_000;
        var expected = threadCount * incrementsPerThread;

        var counter = new LockedCounter();
        var sw = Stopwatch.StartNew();

        RunThreads(threadCount, () =>
        {
            for (var i = 0; i < incrementsPerThread; i++) counter.Increment();
        });

        sw.Stop();

        Console.WriteLine();
        Console.WriteLine($"  Expected : {expected:N0}");
        Console.WriteLine($"  Actual   : {counter.Value:N0}   ({sw.ElapsedMilliseconds} ms)");
        Console.WriteLine();
        Console.WriteLine("lock() makes the three steps atomic by letting only one thread into");
        Console.WriteLine("the critical section at a time. Correct - but every other thread waits.");
    }

    // --- 4 -----------------------------------------------------------------
    private static void FixedWithInterlocked()
    {
        const int threadCount = 4;
        const int incrementsPerThread = 250_000;
        var expected = threadCount * incrementsPerThread;

        var counter = new InterlockedCounter();
        var sw = Stopwatch.StartNew();

        RunThreads(threadCount, () =>
        {
            for (var i = 0; i < incrementsPerThread; i++) counter.Increment();
        });

        sw.Stop();

        Console.WriteLine();
        Console.WriteLine($"  Expected : {expected:N0}");
        Console.WriteLine($"  Actual   : {counter.Value:N0}   ({sw.ElapsedMilliseconds} ms)");
        Console.WriteLine();
        Console.WriteLine("Interlocked.Increment is a single CPU instruction. No lock, no waiting.");
        Console.WriteLine("Rule of thumb: if the critical section is ONE simple operation on a");
        Console.WriteLine("number, reach for Interlocked. If it is several statements, use lock.");
    }

    // --- 5 -----------------------------------------------------------------
    private static void Benchmark()
    {
        const int threadCount = 4;
        const int incrementsPerThread = 250_000;
        var expected = threadCount * incrementsPerThread;

        Console.WriteLine();
        Console.WriteLine($"{threadCount} threads x {incrementsPerThread:N0} increments, expected {expected:N0}");
        Console.WriteLine();
        Console.WriteLine($"  {"Strategy",-14}{"Result",14}{"Correct",10}{"Time",10}");
        Console.WriteLine($"  {new string('-', 48)}");

        Measure("No sync", threadCount, incrementsPerThread, expected, new UnsafeCounter());
        Measure("lock", threadCount, incrementsPerThread, expected, new LockedCounter());
        Measure("Interlocked", threadCount, incrementsPerThread, expected, new InterlockedCounter());

        Console.WriteLine();
        Console.WriteLine("Discussion: the fastest column is also the wrong one. Correctness first.");
    }

    private static void Measure(string label, int threadCount, int perThread, int expected, ICounter counter)
    {
        var sw = Stopwatch.StartNew();
        RunThreads(threadCount, () =>
        {
            for (var i = 0; i < perThread; i++) counter.Increment();
        });
        sw.Stop();

        var ok = counter.Value == expected ? "yes" : "NO";
        Console.WriteLine($"  {label,-14}{counter.Value,14:N0}{ok,10}{sw.ElapsedMilliseconds + " ms",10}");
    }

    // --- 6 -----------------------------------------------------------------
    private static void ClosureTrap()
    {
        Console.WriteLine();
        Console.WriteLine("WRONG - the lambda captures the loop VARIABLE, not its value:");

        var threads = new List<Thread>();
        for (var i = 0; i < 5; i++)
        {
            var t = new Thread(() => Console.WriteLine($"    I think I am worker {i}"));
            threads.Add(t);
        }
        foreach (var t in threads) t.Start();
        foreach (var t in threads) t.Join();

        Console.WriteLine();
        Console.WriteLine("RIGHT - copy the value into a variable scoped to the iteration:");

        threads.Clear();
        for (var i = 0; i < 5; i++)
        {
            var workerNumber = i;
            var t = new Thread(() => Console.WriteLine($"    I am worker {workerNumber}"));
            threads.Add(t);
        }
        foreach (var t in threads) t.Start();
        foreach (var t in threads) t.Join();

        Console.WriteLine();
        Console.WriteLine("Note: 'foreach' variables were fixed in C# 5. Classic 'for' loops were not.");
    }

    // --- helper -------------------------------------------------------------
    private static void RunThreads(int count, Action work)
    {
        var threads = new Thread[count];

        for (var i = 0; i < count; i++) threads[i] = new Thread(() => work());
        foreach (var t in threads) t.Start();
        foreach (var t in threads) t.Join();
    }
}

public interface ICounter
{
    int Value { get; }
    void Increment();
}

public sealed class UnsafeCounter : ICounter
{
    private int _count;
    public int Value => _count;

    // Three machine operations pretending to be one.
    public void Increment() => _count++;
}

public sealed class LockedCounter : ICounter
{
    private readonly object _gate = new();
    private int _count;

    public int Value { get { lock (_gate) return _count; } }

    public void Increment()
    {
        lock (_gate)
        {
            _count++;
        }
    }
}

public sealed class InterlockedCounter : ICounter
{
    private int _count;
    public int Value => Volatile.Read(ref _count);
    public void Increment() => Interlocked.Increment(ref _count);
}

public sealed class BankAccount
{
    private int _balance;

    public BankAccount(int openingBalance) => _balance = openingBalance;

    public int Balance => _balance;

    public void Deposit100() => Apply(nameof(Deposit100), +100);
    public void Withdraw500() => Apply(nameof(Withdraw500), -500);
    public void Deposit1000() => Apply(nameof(Deposit1000), +1000);

    private void Apply(string name, int amount)
    {
        Console.WriteLine($"    [{name}] before: {_balance}");
        Thread.Sleep(50);              // widen the window so the race is visible
        _balance += amount;
        Console.WriteLine($"    [{name}] after : {_balance}");
    }
}
