using System;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Jint;

namespace HockeyManagerSimulator.Game;

/// <summary>
/// Process-wide cache of Jint engines, keyed by the script they execute. Every call site used to build a new
/// engine out of the ~740 KB career script and pay the load+compile+execute cost on every action — that, not
/// the file read itself, is the largest single piece of the "everything is slow" lag. The runtime scripts are
/// immutable for the process lifetime, so each distinct (script, timeout, recursion, Math port) combination
/// keeps one engine.
///
/// Jint engines are not safe for concurrent use, so each entry is serialized under its own gate for the whole
/// of <see cref="Run{T}"/>; callers must never use an engine outside the gate. Any error inside the work drops
/// the entry so the next call rebuilds it — the same posture as fresh-engine-per-call (an engine that threw is
/// not safe to reuse).
/// </summary>
internal static class EngineCache
{
    private sealed class Entry
    {
        public readonly object Gate = new();
        public Engine? Engine;
    }

    private static readonly ConcurrentDictionary<string, Entry> Entries = new();
    private static readonly object Gate = new();

    /// <summary>Stable key for a (script, options) combination. Hashing the whole script keeps identical
    /// contents distinct without relying on string interning or reference identity.</summary>
    public static string Key(string script, TimeSpan timeout, int recursion, bool v8Math)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(script))) + "|" + timeout.TotalMilliseconds + "|" + recursion + "|" + v8Math;

    /// <summary>Returns the engine for <paramref name="key"/>, building it on first use (script execute +
    /// Math port installed, as the original per-call path did). On any error inside <paramref name="work"/>
    /// the entry is dropped and the exception rethrown.</summary>
    public static T Run<T>(string key, string script, TimeSpan timeout, int recursion, bool v8Math, Func<Engine, T> work)
    {
        Entry entry;
        lock (Gate) { entry = Entries.GetOrAdd(key, _ => new Entry()); }
        lock (entry.Gate)
        {
            try
            {
                if (entry.Engine == null)
                {
                    var engine = recursion > 0
                        ? new Engine(o => o.TimeoutInterval(timeout).LimitRecursion(recursion))
                        : new Engine(o => o.TimeoutInterval(timeout));
                    if (v8Math) V8Math.Install(engine);
                    engine.Execute(script);
                    entry.Engine = engine;
                }
                return work(entry.Engine);
            }
            catch
            {
                Entries.TryRemove(key, out _);
                throw;
            }
        }
    }

    /// <summary>Drops the cached engine so the next call rebuilds it. Kernels keep their own invalidation
    /// flags on top of this.</summary>
    public static void Drop(string key) => Entries.TryRemove(key, out _);
}
