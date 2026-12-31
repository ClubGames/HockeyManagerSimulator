using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>Paged, filterable event text supplied by the verified reveal stream, never a simulation result.</summary>
internal partial class CareerRevealedLog : VBoxContainer
{
    private readonly bool wholeMatch,shootout;private readonly string prefix,homeId,awayId,home,away;
    private readonly List<JsonElement> shown=new();private readonly Dictionary<string,Button> filterButtons=new();private string filter="all",teamFilter="*",periodFilter="*";private readonly HashSet<string> periodKeys=new();private OptionButton? periods;private int page;private bool follow=true,dirty=true;
    private VBoxContainer host=null!;private Label count=null!,text=null!;private Button previous=null!,next=null!;
    internal string DisplayText=>text.Text;
    internal string CountText=>count.Text;
    internal CareerRevealedLog(bool wholeMatch=false,bool shootout=false,string homeId="",string awayId="",string home="",string away="")
    {this.wholeMatch=wholeMatch;this.shootout=shootout;this.homeId=homeId;this.awayId=awayId;this.home=home;this.away=away;prefix=wholeMatch?"MatchLog":"PeriodLog";Name=prefix;SizeFlagsHorizontal=SizeFlags.ExpandFill;}
    private static string S(JsonElement e,string key)=>e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
    public override void _Ready()
    {
        var toggle=Button(wholeMatch?"Лента всех показанных событий":"Лента показанных событий");toggle.Name=prefix+"Toggle";AddChild(toggle);
        host=new VBoxContainer{Name=prefix+"Host",Visible=false,SizeFlagsHorizontal=SizeFlags.ExpandFill};AddChild(host);
        host.AddChild(Label(wholeMatch?"Только события уже просмотренных отрезков.":shootout?"Только показанные попытки этой серии.":"Только события показанной части текущего отрезка.",11,Muted));
        var filters=new HFlowContainer();host.AddChild(filters);
        foreach(var (key,title) in new[]{("all","Все"),("goals","Голы"),("penalties","Удаления"),("shots","Броски"),("other","Другие")})
        {
            var b=Button(title);b.Name=prefix+"Filter_"+key;b.ToggleMode=true;filterButtons[key]=b;filters.AddChild(b);
            b.Pressed+=()=>{filter=key;MarkFilter();follow=true;dirty=true;Flush();};
        }
        MarkFilter();
        if(homeId.Length>0&&awayId.Length>0)
        {
            host.AddChild(Label("Команда (события без указанной команды видны во вкладке «Обе»)",11,Muted));var teams=new OptionButton{Name=prefix+"Team",SizeFlagsHorizontal=SizeFlags.ExpandFill,FitToLongestItem=false,ClipText=true};host.AddChild(teams);
            foreach(var (id,title) in new[]{("*","Обе команды"),(homeId,"Хозяева · "+home),(awayId,"Гости · "+away)}){teams.AddItem(title);teams.SetItemMetadata(teams.ItemCount-1,id);}
            teams.ItemSelected+=i=>{teamFilter=teams.GetItemMetadata((int)i).AsString();follow=true;dirty=true;Flush();};
        }
        if(wholeMatch)
        {
            host.AddChild(Label("Отрезок",11,Muted));periods=new OptionButton{Name=prefix+"Period",SizeFlagsHorizontal=SizeFlags.ExpandFill,FitToLongestItem=false,ClipText=true};host.AddChild(periods);periods.AddItem("Все отрезки");periods.SetItemMetadata(0,"*");
            periods.ItemSelected+=i=>{periodFilter=periods.GetItemMetadata((int)i).AsString();follow=true;dirty=true;Flush();};foreach(var e in shown)EnsurePeriod(e);
        }
        count=Label("",11,Ice);count.Name=prefix+"Count";host.AddChild(count);text=Label("",11,Text);text.Name=prefix+"Text";host.AddChild(text);
        var pages=new HFlowContainer();host.AddChild(pages);previous=Button("← Ранее");previous.Name=prefix+"Previous";pages.AddChild(previous);next=Button("Позднее →");next.Name=prefix+"Next";pages.AddChild(next);
        previous.Pressed+=()=>{page=Math.Max(0,page-1);follow=false;dirty=true;Flush();};next.Pressed+=()=>{page++;dirty=true;Flush();};
        toggle.Pressed+=()=>{host.Visible=!host.Visible;if(host.Visible){dirty=true;Flush();}};
    }
    private void MarkFilter()
    {
        foreach(var (key,button) in filterButtons)
        {
            bool selected=key==filter;button.SetPressedNoSignal(selected);var style=Box(selected?new Color(Ice.R,Ice.G,Ice.B,.15f):Panel2,selected?Ice:Line);
            button.AddThemeStyleboxOverride("normal",style);button.AddThemeStyleboxOverride("pressed",style);
        }
    }
    internal static void Smoke(Node parent)
    {
        using var data=JsonDocument.Parse("""[{"period":1,"time":"12:00","type":"goal","team":"h","text":"Ранний гол"},{"period":2,"time":"08:00","type":"penalty","team":"a","text":"Удаление"},{"period":5,"time":"1-й раунд","type":"so_goal","team":"h","shootout":true,"text":"Буллит, первый раунд"},{"period":5,"time":"1-й раунд","type":"so_miss","team":"a","shootout":true,"text":"Буллит, промах"}]""");
        var log=new CareerRevealedLog(wholeMatch:true,homeId:"h",awayId:"a",home:"Хозяева",away:"Гости");parent.AddChild(log);foreach(var e in data.RootElement.EnumerateArray())log.Append(e);
        if(log.FindChild("MatchLogToggle",true,false) is not Button toggle||log.FindChild("MatchLogFilter_goals",true,false) is not Button goals)throw new Exception("Match log controls unavailable");
        toggle.EmitSignal(Godot.Button.SignalName.Pressed);if(!log.DisplayText.Contains("1П 12:00 · Ранний гол")||!log.DisplayText.Contains("2П 08:00 · Удаление")||!log.DisplayText.Contains("Б · 1-й раунд · Буллит")||log.DisplayText.Contains("ОТ2"))throw new Exception("Match log period or shootout labels are wrong");
        goals.EmitSignal(Godot.Button.SignalName.Pressed);if(!goals.ButtonPressed||log.DisplayText.Contains("Удаление")||!log.DisplayText.Contains("Ранний гол")||!log.DisplayText.Contains("Буллит"))throw new Exception("Match log goal filter is wrong");
        if(log.FindChild("MatchLogFilter_shots",true,false) is not Button shots||log.FindChild("MatchLogFilter_other",true,false) is not Button other)throw new Exception("Match shot filters unavailable");
        shots.EmitSignal(Godot.Button.SignalName.Pressed);if(!log.DisplayText.Contains("Буллит, промах")||log.DisplayText.Contains("Удаление"))throw new Exception("Shootout attempts missing from shot filter");other.EmitSignal(Godot.Button.SignalName.Pressed);if(log.DisplayText.Contains("Буллит"))throw new Exception("Shootout attempts classified as other events");
        if(log.FindChild("MatchLogFilter_all",true,false) is not Button all||log.FindChild("MatchLogTeam",true,false) is not OptionButton teams||log.FindChild("MatchLogPeriod",true,false) is not OptionButton periods)throw new Exception("Match log team or period filter missing");
        all.EmitSignal(Godot.Button.SignalName.Pressed);if(!all.ButtonPressed||goals.ButtonPressed)throw new Exception("Selected event filter is not marked");teams.Select(1);teams.EmitSignal(OptionButton.SignalName.ItemSelected,1L);if(!log.DisplayText.Contains("Ранний гол")||!log.DisplayText.Contains("первый раунд")||log.DisplayText.Contains("Удаление")||log.DisplayText.Contains("промах"))throw new Exception("Team filter mixed sides");
        int soIndex=-1;for(int i=0;i<periods.ItemCount;i++)if(periods.GetItemMetadata(i).AsString()=="so")soIndex=i;if(soIndex<0)throw new Exception("Shootout period missing");periods.Select(soIndex);periods.EmitSignal(OptionButton.SignalName.ItemSelected,(long)soIndex);if(log.DisplayText.Contains("Ранний гол")||!log.DisplayText.Contains("первый раунд"))throw new Exception("Shootout period filter is wrong");
        teams.Select(2);teams.EmitSignal(OptionButton.SignalName.ItemSelected,2L);if(!log.DisplayText.Contains("промах")||log.DisplayText.Contains("первый раунд"))throw new Exception("Combined period and team filter is wrong");
        parent.RemoveChild(log);log.QueueFree();
    }
    private static string PeriodKey(JsonElement e)
    {
        if(e.TryGetProperty("shootout",out var so)&&so.ValueKind==JsonValueKind.True)return "so";
        return e.TryGetProperty("period",out var p)&&p.ValueKind==JsonValueKind.Number&&p.TryGetInt32(out int n)&&n>0?n.ToString(System.Globalization.CultureInfo.InvariantCulture):"unknown";
    }
    private void EnsurePeriod(JsonElement e)
    {
        if(periods==null)return;string key=PeriodKey(e);if(!periodKeys.Add(key))return;
        string title=key switch {"so"=>"Буллиты","unknown"=>"Без периода",_=>int.Parse(key,System.Globalization.CultureInfo.InvariantCulture) switch { <=3=>$"{key}-й период",4=>"Овертайм",var n=>$"Овертайм {n-3}" }};
        periods.AddItem(title);periods.SetItemMetadata(periods.ItemCount-1,key);
    }
    internal void Append(JsonElement e){if(S(e,"text").Length==0)return;shown.Add(e.Clone());EnsurePeriod(e);dirty=true;}
    internal void Flush()
    {
        if(!IsInsideTree()||!host.Visible||!dirty)return;dirty=false;
        bool Select(JsonElement e){if(teamFilter!="*"&&S(e,"team")!=teamFilter||periodFilter!="*"&&PeriodKey(e)!=periodFilter)return false;string type=S(e,"type");return filter switch {"goals"=>type is "goal" or "so_goal","penalties"=>type=="penalty","shots"=>type is "goal" or "shot" or "miss" or "so_goal" or "so_miss","other"=>type is not ("goal" or "so_goal" or "so_miss" or "shot" or "miss" or "penalty"),_=>true};}
        var filtered=shown.Where(Select).ToArray();const int size=20;int pages=Math.Max(1,(filtered.Length+size-1)/size);page=follow?pages-1:Math.Clamp(page,0,pages-1);if(page==pages-1)follow=true;
        count.Text=$"Событий: {filtered.Length} · страница {page+1}/{pages}";previous.Disabled=page==0;next.Disabled=page>=pages-1;
        var rows=filtered.Skip(page*size).Take(size).Select(e=>{
            string time=S(e,"time"),type=S(e,"type"),period="";
            if(wholeMatch&&e.TryGetProperty("shootout",out var so)&&so.ValueKind==JsonValueKind.True)period="Б · ";
            else if(wholeMatch&&e.TryGetProperty("period",out var p)&&p.ValueKind==JsonValueKind.Number&&p.TryGetInt32(out int n))period=n<=3?n+"П ":n==4?"ОТ ":"ОТ"+(n-3)+" ";
            string description=S(e,"text");return period+(time.Length>0?time+" · ":"")+((type is "so_goal" or "so_miss")&&!description.StartsWith("Буллит",StringComparison.Ordinal)?"Буллит · ":"")+description;
        });
        text.Text=filtered.Length==0?"Нет показанных событий в этом фильтре.":string.Join("\n",rows);
    }
}
