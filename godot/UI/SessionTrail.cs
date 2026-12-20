using System;
using System.Collections.Generic;
using System.IO;
using Godot;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The last steps of the session in user://session-trail.txt. A native crash (Mono, the renderer) cannot be
/// caught, so the next start reads the file: if the previous session neither closed nor went to the background
/// after its last step, the menu says where it stopped, and the player can copy that into a report.
/// </summary>
internal static class SessionTrail
{
    private const int Keep = 24;
    private const string Clean = "— закрыто", Background = "— свёрнуто";
    private static readonly object Gate = new();
    private static readonly List<string> Lines = new();
    private static string? _path;

    /// <summary>The previous session's steps when it ended abnormally; null when it ended normally or there was none.</summary>
    internal static string? PreviousCrash { get; private set; }

    internal static void Begin()
    {
        lock (Gate)
        {
            if (_path != null) return;
            try
            {
                _path = ProjectSettings.GlobalizePath("user://session-trail.txt");
                if (File.Exists(_path))
                {
                    var previous = File.ReadAllLines(_path);
                    string last = previous.Length > 0 ? previous[^1] : "";
                    if (previous.Length > 0 && !last.EndsWith(Clean, StringComparison.Ordinal) && !last.EndsWith(Background, StringComparison.Ordinal))
                        PreviousCrash = string.Join("\n", previous);
                }
                Lines.Add($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} старт, {OS.GetName()} {OS.GetVersion()}, {OS.GetModelName()}, Godot {Godot.Engine.GetVersionInfo()["string"]}");
                Write();
            }
            catch (Exception e) { GD.PushWarning("Session trail unavailable: " + e.Message); _path = null; }
        }
    }

    /// <summary>Logs a step and remembers it (any thread).</summary>
    internal static void Say(string step)
    {
        GD.Print(step);
        Mark(step);
    }

    internal static void Mark(string step)
    {
        lock (Gate)
        {
            if (_path == null) return;
            Lines.Add($"{DateTime.Now:HH:mm:ss} {step}");
            if (Lines.Count > Keep) Lines.RemoveRange(1, Lines.Count - Keep); // the start line stays
            Write();
        }
    }

    internal static void Closed() => Mark(Clean);
    internal static void ToBackground() => Mark(Background);
    internal static void Resumed() => Mark("вернулись в игру");

    private static void Write()
    {
        try { File.WriteAllLines(_path!, Lines); } catch (IOException) { }
    }
}
