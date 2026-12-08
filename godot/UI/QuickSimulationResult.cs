using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>Immediate, unsaved result; it is not the on-ice interactive quick-play mode.</summary>
internal partial class QuickSimulationResult : Control
{
    private readonly JsonElement data;
    internal JsonElement Data=>data;
    internal event Action? Closed;
    internal QuickSimulationResult(JsonElement data){this.data=data;Name="QuickSimulationResult";}
    private static string TextOf(JsonElement e,string key)=>e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
    private static int Number(JsonElement e,string key)=>e.TryGetProperty(key,out var v)&&v.TryGetInt32(out int n)?n:0;
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);var bg=Background();AddChild(bg);bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var scroll=new ScrollContainer{Name="QuickResultScroll",HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,FollowFocus=true};AddChild(scroll);scroll.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);scroll.OffsetLeft=16;scroll.OffsetTop=16;scroll.OffsetRight=-16;scroll.OffsetBottom=-16;
        var body=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};body.AddThemeConstantOverride("separation",10);scroll.AddChild(body);
        var back=Button("← К выбору команд");back.Name="QuickResultBack";body.AddChild(back);back.Pressed+=()=>Closed?.Invoke();
        var h=data.GetProperty("home");var a=data.GetProperty("away");var result=data.GetProperty("result");var players=data.GetProperty("players");string home=TextOf(h,"name"),away=TextOf(a,"name"),homeId=TextOf(h,"id"),awayId=TextOf(a,"id");
        bool so=result.TryGetProperty("so",out var soValue)&&soValue.ValueKind==JsonValueKind.True,ot=result.TryGetProperty("ot",out var otValue)&&otValue.ValueKind==JsonValueKind.True;string kind=TextOf(data,"kind");
        body.AddChild(Label(kind=="so"?"СИМУЛЯЦИЯ СЕРИИ БУЛЛИТОВ":"СИМУЛЯЦИЯ ТОВАРИЩЕСКОГО МАТЧА",20,Ice,true));
        var score=Label($"{home}  {Number(result,"homeScore")} : {Number(result,"awayScore")}  {away}"+(so?" · Б":ot?" · ОТ":""),22,Text,true);score.Name="QuickResultScore";body.AddChild(score);
        body.AddChild(Label("Результат рассчитан сразу по движку оригинала и никуда не сохранён. Управление игроком и просмотр матча на льду пока не перенесены. Выбор формы на расчёт не влияет.",12,Muted));
        if(kind=="match")
        {
            var hs=result.GetProperty("homeStats");var @as=result.GetProperty("awayStats");
            body.AddChild(Label($"Броски: {Number(hs,"shots")} : {Number(@as,"shots")} · Штраф: {Number(hs,"pim")} : {Number(@as,"pim")} мин · Силовые: {Number(hs,"hits")} : {Number(@as,"hits")}",12,Text));
            if(result.TryGetProperty("periodScores",out var periods)&&periods.ValueKind==JsonValueKind.Array)body.AddChild(Label("По отрезкам: "+string.Join(" · ",periods.EnumerateArray().Where(p=>p.ValueKind==JsonValueKind.Array&&p.GetArrayLength()==2).Select(p=>$"{p[0].GetInt32()}:{p[1].GetInt32()}")),12,Muted));
            if(result.TryGetProperty("shotMap",out var shots)&&shots.ValueKind==JsonValueKind.Array){var toggle=Button("Карта бросков · xG");body.AddChild(toggle);var map=new VBoxContainer{Visible=false,SizeFlagsHorizontal=SizeFlags.ExpandFill};body.AddChild(map);toggle.Pressed+=()=>{map.Visible=!map.Visible;if(map.Visible&&map.GetChildCount()==0)map.AddChild(new CareerShotMap(shots.Clone(),players.Clone(),home,away));};}
        }
        var log=new CareerRevealedLog(wholeMatch:true,homeId:homeId,awayId:awayId,home:home,away:away);body.AddChild(log);
        if(result.TryGetProperty("events",out var events)&&events.ValueKind==JsonValueKind.Array)
        {
            int finalPeriod=Number(result,"periods");
            foreach(var e in events.EnumerateArray())
            {
                if(so&&Number(e,"period")==finalPeriod){var marked=JsonNode.Parse(e.GetRawText())!.AsObject();marked["shootout"]=true;using var doc=JsonDocument.Parse(marked.ToJsonString());log.Append(doc.RootElement);}
                else log.Append(e);
            }
        }
        back.GrabFocus();
    }
}
