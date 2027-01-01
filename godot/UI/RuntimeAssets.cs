using System.Collections.Concurrent;
using Godot;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The runtime scripts in res://assets/runtime/ are immutable for the life of the process
/// (they ship inside the build), so they are read at most once and reused everywhere.
/// </summary>
internal static class RuntimeAssets
{
    private static readonly ConcurrentDictionary<string, string> Cache = new();
    internal static string Read(string path) => Cache.GetOrAdd(path, p => Godot.FileAccess.GetFileAsString(p));
}
