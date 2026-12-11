# Multithreading & Async — Demo Solution

Open `MultithreadingDemos.sln`. Every project is a standalone, runnable menu app —
nothing is commented out, so you can jump straight to any option live in class.

Requires the .NET 10 SDK (Visual Studio 2026 or later). Run the demos in Debug (the default for `dotnet run` and F5). `Demo09.ResponsiveUi` is WinForms and is Windows-only;
the other eight are plain console apps.

```bash
cd Demo03.RaceConditions
dotnet run
```

## Map: demo → slide

| Project | Part | Slides | Menu highlights |
|---|---|---|---|
| `Demo01.SequentialVsThreads` | 1 | 5 | sequential vs threads vs threads+Join |
| `Demo02.ThreadBasics` | 1 | 4, 7, 8 | process/thread info, ThreadPool, fg vs bg, ThreadState, priority |
| `Demo03.RaceConditions` | 1 | 9 | bank story, guaranteed lost updates, lock, Interlocked, benchmark, closure trap |
| `Demo04.Deadlocks` | 1 | 10 | live deadlock (self-detecting), lock ordering, `Monitor.TryEnter` |
| `Demo05.Synchronization` | 1 | 11 | lock, Monitor, Mutex, SemaphoreSlim, MRE, ARE, ReaderWriterLockSlim, cheat sheet |
| `Demo06.Tasks` | 2 | 6, 7 | lifecycle, `Task<T>`, WhenAll/WhenAny, cancellation, exceptions, `Task.Delay` vs `Thread.Sleep` |
| `Demo07.AsyncAwait` | 2 | 9, 11, 12 | blocking baseline, await, loop vs WhenAll, I/O vs CPU, `async void`, sync-over-async |
| `Demo08.ParallelAndCpuBound` | 2 | 9 | when parallel hurts (lock vs local state) |
| `Demo09.ResponsiveUi` | 2 | 10, 11, 12 | frozen UI, Task.Run, await, WhenAll, `.Result` deadlock, `async void` crash, cancellation, `IProgress<T>` |

## Demos that deliberately break

| Where | What happens | Recovery |
|---|---|---|
| `Demo04` option 1 | real deadlock | self-detects after 5 s, returns to menu |
| `Demo07` option 5 | terminates the process | requires typing `CRASH` first |
| `Demo09` button 5 | hangs the UI permanently | confirmation dialog; end via Task Manager / stop debugger |
| `Demo09` button 6 | terminates the process | confirmation dialog; restart the app |

Run `Demo06` option 6 before class once — it takes
20–40 seconds by design (thread pool starvation is the point).
