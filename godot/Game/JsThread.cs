using System;
using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;

namespace HockeyManagerSimulator.Game;

/// <summary>
/// Threads with a large stack for Jint. Jint is a recursive interpreter, and the original's scripts (PlayRink,
/// the career engine) go deep. On Android the thread pool's threads and Godot's own main thread have stacks of
/// about 1 MB, against 8 MB on Linux and 1.5 MB+ on Windows: building a rink session overflowed it and the whole
/// process died — a native stack overflow cannot be caught. Every Jint call made through here runs on a thread
/// with <see cref="StackBytes"/> of stack (address space only; pages are committed as they are touched).
/// </summary>
public static class JsThread
{
    public const int StackBytes = 128 * 1024 * 1024;

    /// <summary>A one-off background job on its own big-stack thread (for Task.Run call sites that use Jint).</summary>
    public static Task<T> Run<T>(Func<T> work)
    {
        var done = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { done.SetResult(work()); }
            catch (Exception e) { done.SetException(e); }
        }, StackBytes) { IsBackground = true, Name = "Jint job" };
        thread.Start();
        return done.Task;
    }
    public static Task Run(Action work) => Run<object?>(() => { work(); return null; });

    /// <summary>
    /// One long-lived big-stack thread that owns an engine: every call on it is run there and the caller waits
    /// (the 60 Hz rink ticks come from Godot's main thread). Calls made from the worker itself run inline.
    /// </summary>
    public sealed class Worker : IDisposable
    {
        private readonly BlockingCollection<Action> _queue = new();
        private readonly Thread _thread;
        public Worker(string name)
        {
            // above normal: on a phone the scheduler then keeps the 60 Hz rink on a fast core next to the render thread
            _thread = new Thread(Loop, StackBytes) { IsBackground = true, Name = name, Priority = ThreadPriority.AboveNormal };
            _thread.Start();
        }
        private void Loop()
        {
            try { foreach (var work in _queue.GetConsumingEnumerable()) work(); }
            catch (ObjectDisposedException) { }
        }
        public T Invoke<T>(Func<T> work)
        {
            if (Thread.CurrentThread == _thread) return work();
            T result = default!; ExceptionDispatchInfo? error = null;
            using var done = new ManualResetEventSlim(false);
            _queue.Add(() =>
            {
                try { result = work(); }
                catch (Exception e) { error = ExceptionDispatchInfo.Capture(e); }
                finally { done.Set(); }
            });
            done.Wait();
            error?.Throw();
            return result;
        }
        public void Invoke(Action work) => Invoke<object?>(() => { work(); return null; });
        /// <summary>Queues `work` on the thread and returns at once (it reports its own outcome).</summary>
        public void Post(Action work) => _queue.Add(work);
        public void Dispose() { try { _queue.CompleteAdding(); } catch (ObjectDisposedException) { } }
    }
}
