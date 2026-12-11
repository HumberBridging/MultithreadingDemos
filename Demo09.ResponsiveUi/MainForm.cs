using System.Diagnostics;

namespace Demo09ResponsiveUi;

// ---------------------------------------------------------------------------
// SLIDE 10 (Part 2) - the async payoff, and slides 11-12 - what not to do.
//
// The "UI heartbeat" label ticks 10 times a second on a WinForms Timer.
// A WinForms Timer runs its Tick on the UI THREAD, so the moment the UI thread
// is blocked the heartbeat stops. That frozen counter is the whole demo -
// students can see the thread being held hostage.
//
// TEACHING ORDER
//   1  blocking            -> heartbeat freezes, window goes white
//   2  Task.Run            -> heartbeat fine, but watch the thread count
//   3  await sequential    -> heartbeat fine, no extra threads
//   4  await + WhenAll     -> same, and 5x faster
//   5  .Result             -> instant deadlock. Kill it with Task Manager.
//   6  async void          -> unhandled exception takes the process down
// ---------------------------------------------------------------------------
public partial class MainForm : Form
{
    private static readonly string[] Endpoints =
    {
        "/api/customers", "/api/orders", "/api/inventory", "/api/pricing", "/api/shipping"
    };

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };

    private const int SimulatedLatencyMs = 2000;

    private CancellationTokenSource _cts;
    private int _heartbeats;

    // Read once, on the UI thread, in Begin(). FetchBlocking runs on a POOL
    // thread in demo 2, and touching a Control from a non-UI thread is exactly
    // the cross-thread bug we spend the rest of the module avoiding.
    private bool _useRealHttp;

    public MainForm()
    {
        InitializeComponent();
        uiClock.Start();
        Log($"UI thread id = {Environment.CurrentManagedThreadId}");
        Log("Watch the heartbeat in the top right while each button runs.");
        Log("");
    }

    private void uiClock_Tick(object sender, EventArgs e)
    {
        _heartbeats++;
        lblClock.Text = $"UI heartbeat: {_heartbeats / 10.0:F1}s";
    }

    // === 1. Blocking =======================================================
    private void btnBlocking_Click(object sender, EventArgs e)
    {
        Begin("1. BLOCKING - synchronous calls on the UI thread");

        var sw = Stopwatch.StartNew();

        foreach (var endpoint in Endpoints)
        {
            var result = FetchBlocking(endpoint);
            Log($"   {result}");
        }

        Log($"   Total {sw.ElapsedMilliseconds} ms");
        Log("   The heartbeat did not move. The window would not repaint, could not");
        Log("   be dragged, and Windows was about to call it 'Not Responding'.");
        End();
    }

    // === 2. Task.Run =======================================================
    private async void btnTaskRun_Click(object sender, EventArgs e)
    {
        Begin("2. Task.Run - responsive, but this is the wrong tool for I/O");

        try
        {
            var sw = Stopwatch.StartNew();

            // Offloads the BLOCKING call to a thread pool thread.
            // The UI is free, but a thread is still sitting there doing nothing.
            var tasks = Endpoints.Select(endpoint => Task.Run(() => FetchBlocking(endpoint))).ToArray();

            ThreadPool.GetAvailableThreads(out var available, out _);
            Log($"   Pool worker threads still free: {available}");

            var results = await Task.WhenAll(tasks);
            foreach (var r in results) Log($"   {r}");

            Log($"   Total {sw.ElapsedMilliseconds} ms - and the heartbeat kept ticking.");
            Log("   But we burned 5 thread pool threads to do 5 nothings.");
            Log("   Fine for a 5-user desktop app. Fatal in a web API.");
        }
        catch (Exception ex)
        {
            Log($"   ERROR {ex.Message}");
        }
        finally
        {
            End();
        }
    }

    // === 3. await, sequentially ============================================
    private async void btnAwaitSequential_Click(object sender, EventArgs e)
    {
        Begin("3. await - naturally async, one call after another");

        _cts = new CancellationTokenSource();
        btnCancel.Enabled = true;

        var progressReporter = new Progress<int>(percent => progress.Value = percent);

        try
        {
            var sw = Stopwatch.StartNew();
            var done = 0;

            foreach (var endpoint in Endpoints)
            {
                var result = await FetchAsync(endpoint, _cts.Token);
                Log($"   {result}   (resumed on thread {Environment.CurrentManagedThreadId})");

                done++;
                ((IProgress<int>)progressReporter).Report(done * 100 / Endpoints.Length);
            }

            Log($"   Total {sw.ElapsedMilliseconds} ms");
            Log("   No extra threads at all. The UI thread went back to the message");
            Log("   loop during every wait and picked the work up again afterwards.");
            Log("   Still slow though - each await waits for the previous one.");
        }
        catch (OperationCanceledException)
        {
            Log("   Cancelled by the user.");
        }
        catch (Exception ex)
        {
            Log($"   ERROR {ex.Message}");
        }
        finally
        {
            btnCancel.Enabled = false;
            _cts.Dispose();
            _cts = null;
            End();
        }
    }

    // === 4. await + WhenAll ================================================
    private async void btnAwaitParallel_Click(object sender, EventArgs e)
    {
        Begin("4. await + Task.WhenAll - start them all, then wait once");

        _cts = new CancellationTokenSource();
        btnCancel.Enabled = true;

        try
        {
            var sw = Stopwatch.StartNew();

            var tasks = Endpoints.Select(endpoint => FetchAsync(endpoint, _cts.Token)).ToArray();
            var results = await Task.WhenAll(tasks);

            foreach (var r in results) Log($"   {r}");

            progress.Value = 100;
            Log($"   Total {sw.ElapsedMilliseconds} ms - roughly the time of ONE call.");
            Log("   Compare with button 1. Same five calls. No extra threads.");
        }
        catch (OperationCanceledException)
        {
            Log("   Cancelled by the user.");
        }
        catch (Exception ex)
        {
            Log($"   ERROR {ex.Message}");
        }
        finally
        {
            btnCancel.Enabled = false;
            _cts.Dispose();
            _cts = null;
            End();
        }
    }

    // === 5. The deadlock ===================================================
    private void btnDeadlock_Click(object sender, EventArgs e)
    {
        var answer = MessageBox.Show(
            "This will hang the application permanently.\r\n\r\n" +
            "You will have to end it from Task Manager (or stop the debugger).\r\n\r\n" +
            "Continue?",
            "Sync-over-async deadlock",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (answer != DialogResult.Yes) return;

        Begin("5. .Result on the UI thread - watch the heartbeat stop forever");

        // Why this deadlocks:
        //   1. FetchAsync starts and hits its first await.
        //   2. It captures the UI SynchronizationContext and returns an incomplete Task.
        //   3. .Result BLOCKS the UI thread waiting for that Task.
        //   4. When the delay finishes, the continuation is posted to the UI thread.
        //   5. The UI thread is blocked at step 3 and will never run it.
        //   -> Neither side can move. Forever.
        var result = FetchAsync("/api/customers", CancellationToken.None).Result;

        Log($"   {result}");   // unreachable
        End();
    }

    // === 6. async void =====================================================
    private void btnAsyncVoid_Click(object sender, EventArgs e)
    {
        var answer = MessageBox.Show(
            "This will terminate the application with an unhandled exception.\r\n\r\nContinue?",
            "async void",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (answer != DialogResult.Yes) return;

        Begin("6. async void - the try/catch below will NOT save us");

        try
        {
            BrokenFireAndForget();     // returns instantly, throws 500 ms later
            Log("   ...method returned. Looks fine, doesn't it?");
        }
        catch (Exception ex)
        {
            Log($"   This line never runs: {ex.Message}");
        }
    }

    private async void BrokenFireAndForget()
    {
        await Task.Delay(500);
        throw new InvalidOperationException("Nobody is holding a Task, so nobody can catch me.");
    }

    // === buttons ===========================================================
    private void btnCancel_Click(object sender, EventArgs e)
    {
        Log("   Cancel requested...");
        _cts?.Cancel();
    }

    private void btnClear_Click(object sender, EventArgs e)
    {
        lstOutput.Items.Clear();
        progress.Value = 0;
        lblStatus.Text = "Idle.";
    }

    // === the fake service ==================================================
    // Two versions of the same call. This pair is the heart of the demo.

    private string FetchBlocking(string endpoint)
    {
        if (_useRealHttp)
        {
            // .Result on an async API - sync over async, exactly what slide 12 warns about.
            var html = Http.GetStringAsync("https://example.com").Result;
            return $"{endpoint,-16} -> {html.Length} chars  [thread {Environment.CurrentManagedThreadId}]";
        }

        Thread.Sleep(SimulatedLatencyMs);      // a THREAD is parked here doing nothing
        return $"{endpoint,-16} -> 200 OK, 4096 bytes  [thread {Environment.CurrentManagedThreadId}]";
    }

    private async Task<string> FetchAsync(string endpoint, CancellationToken token)
    {
        if (_useRealHttp)
        {
            var html = await Http.GetStringAsync("https://example.com", token);
            return $"{endpoint,-16} -> {html.Length} chars  [thread {Environment.CurrentManagedThreadId}]";
        }

        await Task.Delay(SimulatedLatencyMs, token);   // NO thread is parked here
        return $"{endpoint,-16} -> 200 OK, 4096 bytes  [thread {Environment.CurrentManagedThreadId}]";
    }

    // === helpers ===========================================================
    private void Begin(string title)
    {
        _useRealHttp = chkRealHttp.Checked;
        SetButtons(false);
        progress.Value = 0;
        lblStatus.Text = title;
        Log(title);
    }

    private void End()
    {
        Log("");
        lblStatus.Text = "Idle.";
        SetButtons(true);
    }

    private void SetButtons(bool enabled)
    {
        btnBlocking.Enabled = enabled;
        btnTaskRun.Enabled = enabled;
        btnAwaitSequential.Enabled = enabled;
        btnAwaitParallel.Enabled = enabled;
        btnDeadlock.Enabled = enabled;
        btnAsyncVoid.Enabled = enabled;
    }

    private void Log(string message)
    {
        lstOutput.Items.Add(message);
        lstOutput.TopIndex = lstOutput.Items.Count - 1;
    }
}
