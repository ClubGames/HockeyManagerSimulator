using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// Market.tsx «Интерес» and «Запрос за сезон»: the original askingSalary / playerInterest / talksLeft, run by the bundled
/// career kernel on the JS thread (its own engine, read-only). One request per shown state, the answer is cached.
/// </summary>
internal static class CareerQuotes
{
    internal sealed record Quote(double Ask, int Interest, int Left);
    private static CareerSimulationKernel? _kernel;
    private static string? _source;
    private static string? _key;
    private static Task<IReadOnlyDictionary<string, Quote>>? _pending;
    internal const int RefuseBelow = 25;
    private static double Num(System.Text.Json.Nodes.JsonNode? n, double fallback) => n is System.Text.Json.Nodes.JsonValue v && v.TryGetValue<double>(out var d) && double.IsFinite(d) ? d : fallback;
    internal static (string Text, Godot.Color Tone) Interest(int score) => score < RefuseBelow ? ("отказ", Godot.Color.FromHtml("#E5323E"))
        : score < 45 ? ("слабый", Godot.Color.FromHtml("#F2B544")) : score < 70 ? ("средний", Godot.Color.FromHtml("#8FD8F0")) : ("высокий", Godot.Color.FromHtml("#3FCF8E"));
    /// <summary>SeasonDesk.tsx data for the decision review at <paramref name="index"/> (career-kernel.ts desk).</summary>
    internal static Task<System.Text.Json.Nodes.JsonObject> Desk(JsonElement state, int index)
    {
        string json = state.GetRawText();
        _source ??= Godot.FileAccess.GetFileAsString("res://assets/runtime/career-kernel.js");
        string source = _source;
        return JsThread.Run(() =>
        {
            try { _kernel ??= new CareerSimulationKernel(source); return _kernel.Desk(json, index); }
            catch { _kernel = null; throw; }
        });
    }
    /// <summary>Quotes of the free agents of this state (null until the kernel answers; the task completes on a worker thread).</summary>
    internal static Task<IReadOnlyDictionary<string, Quote>> For(JsonElement state, IEnumerable<string> ids)
    {
        string json = state.GetRawText(); var list = ids.Distinct().Take(400).ToArray();
        string key = json.Length + ":" + json.GetHashCode() + ":" + string.Join(",", list);
        if (_key == key && _pending != null && !_pending.IsFaulted) return _pending;
        _source ??= Godot.FileAccess.GetFileAsString("res://assets/runtime/career-kernel.js");
        string source = _source;
        _key = key;
        return _pending = JsThread.Run<IReadOnlyDictionary<string, Quote>>(() =>
        {
            try
            {
                _kernel ??= new CareerSimulationKernel(source);
                var result = _kernel.Quotes(json, list); var map = new Dictionary<string, Quote>();
                foreach (var (id, node) in result)
                    if (node != null) map[id] = new Quote(Num(node["ask"], 0), (int)Math.Round(Num(node["interest"], 50)), (int)Math.Round(Num(node["left"], 3)));
                return map;
            }
            catch { _kernel = null; throw; }
        });
    }
}
