using System;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>Read-only books of an isolated, actually played match; never a career result.</summary>
internal partial class PlayedMatchReport : Control
{
    private readonly JsonObject data, metadata;
    private ScrollContainer scroll = null!;
    private Button back = null!;
    internal event Action? Closed;
    internal PlayedMatchReport(JsonObject data, JsonObject metadata)
    { this.data=data;this.metadata=metadata;Name="PlayedMatchReport"; }
    private static string Str(JsonNode? n,string fallback="") => n is JsonValue v&&v.TryGetValue<string>(out var s)?s:fallback;
    private static int Int(JsonNode? n) => n is JsonValue v&&v.TryGetValue<int>(out var x)?x:0;
    private string Player(string id)=>Str(metadata["players"]?[id]?["name"],id);
    private string Team(JsonNode? n)
    {
        string id=Str(n);
        if(id==Str(metadata["home"]?["id"]))return "Х · "+Str(metadata["home"]?["short"],"Хозяева");
        if(id==Str(metadata["away"]?["id"]))return "Г · "+Str(metadata["away"]?["short"],"Гости");
        return "—";
    }
    private static string Clock(double value)
    {
        int seconds=(int)Math.Ceiling(Math.Clamp(value,0,100000));
        return $"{seconds/60:00}:{seconds%60:00}";
    }
    private void Section(VBoxContainer body,string title,string contents,string name)
    {
        var section=PanelBox(body,title);var label=Label(contents,13,Text);label.Name=name;section.AddChild(label);
    }
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);var bg=Background();AddChild(bg);bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        scroll=new ScrollContainer{Name="PlayedReportScroll",HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,FollowFocus=true};AddChild(scroll);scroll.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        scroll.OffsetLeft=12;scroll.OffsetTop=8;scroll.OffsetRight=-12;scroll.OffsetBottom=-8;
        var body=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};body.AddThemeConstantOverride("separation",8);scroll.AddChild(body);
        back=Button("← Назад к матчу",true);back.Name="PlayedReportBack";body.AddChild(back);back.Pressed+=()=>Closed?.Invoke();
        bool done=Str(data["phase"])=="done";
        body.AddChild(Label(done?"ИТОГ УПРАВЛЯЕМОГО МАТЧА":"ПРОТОКОЛ · ПЕРЕРЫВ",20,Ice,true));
        var score=data["score"] as JsonArray;string home=Str(metadata["home"]?["short"],"Хозяева"),away=Str(metadata["away"]?["short"],"Гости");
        var scoreLabel=Label($"Х {home}  {Int(score?[0])} : {Int(score?[1])}  {away} Г",20,Text,true);scoreLabel.Name="PlayedReportScore";body.AddChild(scoreLabel);
        body.AddChild(Label("Только сыгранные события; время — до конца периода. Результат не сохраняется и не влияет на карьеру.",12,Muted));
        var periods=data["periodScores"] as JsonArray;bool shootout=data["shootout"] is JsonArray;
        if(periods!=null){var parts=periods.Select((p,i)=>$"{(shootout&&i==periods.Count-1?"Б":i<3?(i+1).ToString(CultureInfo.InvariantCulture):"ОТ")} {Int(p?[0])}:{Int(p?[1])}");
            var line=Label("По отрезкам: "+string.Join(" · ",parts),13,Ice);line.Name="PlayedReportPeriods";body.AddChild(line);}
        if(shootout){var so=(JsonArray)data["shootout"]!;body.AddChild(Label($"Буллиты {Int(so[0])}:{Int(so[1])}. В итоговый счёт победителю добавлена одна шайба.",12,Muted));}
        var stats=data["stats"] as JsonArray;var h=stats?[0];var a=stats?[1];
        Section(body,"Статистика",$"Броски в створ: {Int(h?["shots"])} : {Int(a?["shots"])}\nСиловые приёмы: {Int(h?["hits"])} : {Int(a?["hits"])}\nШтрафные минуты: {Int(h?["pim"])} : {Int(a?["pim"])}\nБольшинство: {Int(h?["ppGoals"])} / {Int(h?["ppChances"])} : {Int(a?["ppGoals"])} / {Int(a?["ppChances"])}","PlayedReportStats");
        if(data["shotMap"] is JsonArray shots)
        {
            var mapToggle=Button("Карта бросков · xG");mapToggle.Name="PlayedShotMapToggle";body.AddChild(mapToggle);
            var host=new VBoxContainer{Name="PlayedShotMapHost",Visible=false,SizeFlagsHorizontal=SizeFlags.ExpandFill};body.AddChild(host);
            mapToggle.Pressed+=()=>{
                host.Visible=!host.Visible;
                if(host.Visible&&host.GetChildCount()==0){using var shotDoc=JsonDocument.Parse(shots.ToJsonString());using var playerDoc=JsonDocument.Parse(metadata["players"]!.ToJsonString());
                    host.AddChild(new CareerShotMap(shotDoc.RootElement.Clone(),playerDoc.RootElement.Clone(),home,away));}
            };
        }
        var events=data["events"] as JsonArray;
        var goals=events?.Where(e=>Str(e?["type"])=="goal").Select(e=>$"{Period(Int(e?["period"]))} · {Str(e?["time"])} · {Team(e?["team"])} · {Str(e?["text"])}").ToArray()??Array.Empty<string>();
        var penalties=events?.Where(e=>Str(e?["type"])=="penalty").Select(e=>$"{Period(Int(e?["period"]))} · {Str(e?["time"])} · {Team(e?["team"])} · {Str(e?["text"])}").ToArray()??Array.Empty<string>();
        Section(body,"Голы",goals.Length==0?(done?"Голов с игры не было.":"Голов с игры пока нет."):string.Join("\n",goals),"PlayedReportGoals");
        Section(body,"Удаления",penalties.Length==0?(done?"Удалений не было.":"Удалений пока нет."):string.Join("\n",penalties),"PlayedReportPenalties");
        if(!done&&data["carry"] is JsonArray carry)
        {
            var lines=new System.Collections.Generic.List<string>();
            for(int side=0;side<2;side++)if(carry[side] is JsonArray entries)foreach(var entry in entries)
            {
                string name=Player(Str(entry?["id"]));bool ejected=entry?["ejected"]?.GetValue<bool>()==true,full=entry?["fullStrength"]?.GetValue<bool>()==true;
                double left=entry?["left"]?.GetValue<double>()??0;
                lines.Add($"{(side==0?"Х":"Г")} · {(side==0?home:away)} · {name} · {(ejected?"до конца матча":"до окончания: "+Clock(left)+" игрового времени")}{(full&&!ejected?" · без уменьшения состава":"")}");
            }
            Section(body,"Перенос удалений",lines.Count==0?"Незаконченных удалений нет.":string.Join("\n",lines),"PlayedReportCarry");
        }
        if(data["attempts"] is JsonArray attempts&&attempts.Count>0)
        {
            var lines=attempts.Select(x=>$"Раунд {Int(x?["round"])} · {(Int(x?["side"])==0?"Х":"Г")} · {(Int(x?["side"])==0?home:away)} · {Player(Str(x?["shooter"]))} — {(x?["goal"]?.GetValue<bool>()==true?"гол":"не забит")}");
            Section(body,"Буллиты",string.Join("\n",lines),"PlayedReportAttempts");
        }
        back.GrabFocus();
    }
    private static string Period(int p)=>p<=3?$"{p} период":"ОТ";
    internal bool ShowMapForCapture()
    {
        if(FindChild("PlayedShotMapToggle",true,false) is not Button toggle)return false;
        if(FindChild("PlayedShotMapHost",true,false) is not VBoxContainer host)return false;
        if(!host.Visible)toggle.EmitSignal(Godot.Button.SignalName.Pressed);
        return host.Visible&&FindChild("CareerShotMap",true,false) is CareerShotMap map&&map.TotalShotCount==(data["shotMap"] as JsonArray)?.Count;
    }
    internal bool ScrollMapForCapture()
    {
        if(FindChild("ShotRink",true,false) is not Control rink)return false;
        scroll.EnsureControlVisible(rink);return rink.Size.X>0&&rink.Size.X<=scroll.Size.X+1;
    }
    internal void MapSmoke()
    {
        if(!Team(metadata["home"]?["id"]).StartsWith("Х · ",StringComparison.Ordinal)||!Team(metadata["away"]?["id"]).StartsWith("Г · ",StringComparison.Ordinal))throw new Exception("Played report lost home/away identity");
        if(!ShowMapForCapture())throw new Exception("Played shot map did not open or lost shots");
        if(FindChild("CareerShotMap",true,false) is not CareerShotMap map)throw new Exception("Played shot map missing");map.PlayedMapSmoke();
        if(FindChild("PlayedShotMapToggle",true,false) is not Button toggle||FindChild("PlayedShotMapHost",true,false) is not VBoxContainer host)throw new Exception("Played shot map controls missing");
        toggle.EmitSignal(Godot.Button.SignalName.Pressed);if(host.Visible)throw new Exception("Played shot map did not close");
    }
    internal bool LayoutForCapture()
    {
        var bounds=GetViewport().GetVisibleRect();
        foreach(Control c in new Control[]{scroll,back}){var r=c.GetGlobalRect();if(r.Size.X<=0||r.Size.Y<=0||r.Position.X<bounds.Position.X-1||r.Position.Y<bounds.Position.Y-1||r.End.X>bounds.End.X+1||r.End.Y>bounds.End.Y+1)throw new Exception($"Played report control {c.Name} exceeds viewport: {r}/{bounds}");}
        return true;
    }
}
