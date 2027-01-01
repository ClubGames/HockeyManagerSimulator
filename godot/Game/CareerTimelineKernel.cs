using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Jint;

namespace HockeyManagerSimulator.Game;

/// <summary>Builds a read-only period presentation from a verified persisted journal.</summary>
public static class CareerTimelineKernel
{
    public static JsonObject Prepare(string script,string careerSource,string input,string liveSource="",string live3Source="",string live4Source="",string live5Source="",bool adviceOnly=false,string live6Source="",bool statsOnly=false,string live7Source="")
    {
        var state=JsonNode.Parse(input) as JsonObject??throw new FormatException("Нет состояния карьеры.");
        var journal=state["godotMatch"] as JsonObject??throw new InvalidOperationException("Нет активного матча.");
        string hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(careerSource)));
        int version=journal["version"]?.GetValue<int>()??0;
        string liveHash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(liveSource))),live3Hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(live3Source))),live4Hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(live4Source))),live5Hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(live5Source))),live6Hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(live6Source))),live7Hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(live7Source)));
        if((version!=1&&version!=2&&version!=3&&version!=4&&version!=5&&version!=6&&version!=7)||journal["engine"]?.GetValue<string>()!=hash||(version==2&&(string.IsNullOrWhiteSpace(liveSource)||journal["liveEngine"]?.GetValue<string>()!=liveHash))||(version==3&&(string.IsNullOrWhiteSpace(live3Source)||journal["liveEngine"]?.GetValue<string>()!=live3Hash))||(version==4&&(string.IsNullOrWhiteSpace(live4Source)||journal["liveEngine"]?.GetValue<string>()!=live4Hash))||(version==5&&(string.IsNullOrWhiteSpace(live5Source)||journal["liveEngine"]?.GetValue<string>()!=live5Hash))||(version==6&&(string.IsNullOrWhiteSpace(live6Source)||journal["liveEngine"]?.GetValue<string>()!=live6Hash))||(version==7&&(string.IsNullOrWhiteSpace(live7Source)||journal["liveEngine"]?.GetValue<string>()!=live7Hash)))throw new InvalidOperationException("Журнал создан другой версией движка; просмотр недоступен.");
        if(adviceOnly&&(journal["revealPending"]?.GetValue<bool>()==true||journal["view"]?["status"]?.GetValue<string>() is not ("playing" or "ot")))throw new InvalidOperationException("Советы доступны только после просмотра периода.");
        if(statsOnly&&(journal["revealPending"]?.GetValue<bool>()==true||journal["view"]?["status"]?.GetValue<string>() is not ("playing" or "ot" or "so" or "done")))throw new InvalidOperationException("Статистика доступна только после просмотра отрезка.");
        if(adviceOnly&&statsOnly)throw new ArgumentException("Несовместимые режимы просмотра.");
        if(string.IsNullOrWhiteSpace(script))throw new InvalidOperationException("Движок просмотра периода не найден.");
        var ts = TimeSpan.FromMinutes(2);
        var data = EngineCache.Run(EngineCache.Key(script, ts, 0, true), script, ts, 0, true, engine =>
        {
            engine.SetValue("__state", input);
            string result = engine.Evaluate(statsOnly ? "HockeyMatchTimeline.prepare(__state, false, true)" : adviceOnly ? "HockeyMatchTimeline.prepare(__state, true)" : "HockeyMatchTimeline.prepare(__state)").AsString();
            return JsonNode.Parse(result) as JsonObject??throw new FormatException("Нет данных периода.");
        });
        if(!JsonNode.DeepEquals(data["view"],journal["view"])||data["randomAfter"]?.GetValue<uint>()!=journal["randomAfter"]?.GetValue<uint>())throw new InvalidOperationException("Журнал не совпадает с исходной симуляцией. Просмотр заблокирован.");
        data.Remove("view");data.Remove("randomAfter");return data;
    }
}
