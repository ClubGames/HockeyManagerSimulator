using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using HockeyManagerSimulator.Game;
using static HockeyManagerSimulator.UI.LegacyViewData;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>Saved shot locations and xG, not a replay. Touch, mouse and sequential controls work without hover.</summary>
internal partial class CareerShotMap : VBoxContainer
{
    private ShotMapData.Parsed parsed;
    private readonly JsonElement players;
    private readonly string home,away;
    private int team=-1,period=0,selected=-1;
    private bool danger,heat;private string strength="*";
    private readonly Dictionary<bool,Button> modes=new();
    private readonly Dictionary<int,Button> teamButtons=new(),periodButtons=new();
    private HFlowContainer periodsBar=null!;private OptionButton strengthChoice=null!;private Button dangerButton=null!;private Label totals=null!,inspector=null!,count=null!;private ShotRink rink=null!;
    private IReadOnlyList<ShotMapData.Shot> filtered=Array.Empty<ShotMapData.Shot>();
    internal CareerShotMap(JsonElement shots,JsonElement players,string home,string away)
    {parsed=ShotMapData.Read(shots);this.players=players;this.home=home;this.away=away;Name="CareerShotMap";SizeFlagsHorizontal=SizeFlags.ExpandFill;}
    public override void _Ready()
    {
        AddThemeConstantOverride("separation",8);AddChild(Label("КАРТА БРОСКОВ · xG",16,Text,true));
        AddChild(Label("Хозяева атакуют вправо, гости — влево. Точки сохранены движком; это не повтор матча.",12,Muted));
        if(parsed.Invalid>0)AddChild(Label($"Некорректных точек пропущено: {parsed.Invalid}.",12,Accent));
        var modeBar=new HFlowContainer();AddChild(modeBar);
        foreach(var (isHeat,title) in new[]{(false,"Карта xG"),(true,"Тепловая карта")})
        {var b=Button(title);b.Name=isHeat?"ShotMode_heat":"ShotMode_xg";modes[isHeat]=b;modeBar.AddChild(b);b.Pressed+=()=>{heat=isHeat;Refresh();};}
        var teams=new HFlowContainer();AddChild(teams);
        foreach(var (value,title) in new[]{(-1,"Обе команды"),(0,"Хозяева · "+home),(1,"Гости · "+away)}){var b=Button(title);b.Name="ShotTeam_"+value;teams.AddChild(b);teamButtons[value]=b;b.Pressed+=()=>{team=value;selected=-1;Refresh();};}
        periodsBar=new HFlowContainer();AddChild(periodsBar);EnsurePeriodButtons();
        AddChild(Label("Ситуация при броске",11,Muted));strengthChoice=new OptionButton{Name="ShotStrength",SizeFlagsHorizontal=SizeFlags.ExpandFill,FitToLongestItem=false,ClipText=true};AddChild(strengthChoice);
        foreach(var (key,title) in new[]{("*","Любой состав"),("EV","Равные составы"),("4v4","Четыре на четыре"),("PP","Большинство"),("SH","Меньшинство"),("EN","Пустые ворота"),("SO","Буллит"),("","Не указан")}){strengthChoice.AddItem(title);strengthChoice.SetItemMetadata(strengthChoice.ItemCount-1,key);}
        strengthChoice.ItemSelected+=i=>{strength=strengthChoice.GetItemMetadata((int)i).AsString();selected=-1;Refresh();};
        dangerButton=Button("Опасные xG ≥ 0.12");dangerButton.Name="ShotDanger";AddChild(dangerButton);dangerButton.Pressed+=()=>{danger=!danger;selected=-1;Refresh();};
        totals=Label("",12,Ice);totals.Name="ShotTotals";AddChild(totals);count=Label("",12,Muted);count.Name="ShotCount";AddChild(count);
        rink=new ShotRink();rink.Name="ShotRink";AddChild(rink);rink.Selected+=idx=>{selected=idx;RefreshSelection();};
        inspector=Label("",12,Text);inspector.Name="ShotInspector";AddChild(inspector);
        var select=new HFlowContainer();AddChild(select);var prev=Button("← Предыдущий");prev.Name="ShotPrevious";select.AddChild(prev);var next=Button("Следующий →");next.Name="ShotNext";select.AddChild(next);
        prev.Pressed+=()=>Move(-1);next.Pressed+=()=>Move(1);
        AddChild(Label("Гол — золотая обводка · сейв — заполненный круг · мимо — контур. Размер точки зависит от xG. На тепловой карте голубой → жёлтый → красный показывает относительную плотность угроз.",11,Muted));Refresh();
    }
    internal int TotalShotCount=>parsed.Shots.Count;
    internal void UpdateShots(JsonElement shots)
    {
        parsed=ShotMapData.Read(shots);if(IsInsideTree()){EnsurePeriodButtons();Refresh();}
    }
    private void EnsurePeriodButtons()
    {
        var allPeriods=new[]{0,1,2,3}.Concat(parsed.Shots.Select(s=>s.Period).Where(p=>p>3).Distinct().OrderBy(p=>p));
        foreach(var value in allPeriods){if(periodButtons.ContainsKey(value))continue;var b=Button(value==0?"Все периоды":value<=3?$"{value}П":value==4?"ОТ":$"П{value}");b.Name="ShotPeriod_"+value;periodsBar.AddChild(b);periodButtons[value]=b;b.Pressed+=()=>{period=value;selected=-1;Refresh();};}
    }
    private void Move(int direction){if(filtered.Count==0)return;int index=selected<0?filtered.Count-1:selected;selected=Math.Clamp(index+direction,0,filtered.Count-1);RefreshSelection();}
    private static void Mark(Button b,bool active)=>b.AddThemeStyleboxOverride("normal",Box(active?new Color(Ice.R,Ice.G,Ice.B,.15f):Panel2,active?Ice:Line));
    private void Refresh()
    {
        foreach(var (id,b) in modes)Mark(b,id==heat);foreach(var (id,b) in teamButtons)Mark(b,id==team);foreach(var (id,b) in periodButtons)Mark(b,id==period);Mark(dangerButton,danger);
        filtered=ShotMapData.Filter(parsed.Shots,team,period,danger,strength);var t=ShotMapData.Sum(parsed.Shots,period);
        string F(double n)=>n.ToString("0.00",CultureInfo.InvariantCulture);
        totals.Text=$"{(period==0?"xG за все периоды":"xG за период")}: {home} {F(t.HomeXg)} — {F(t.AwayXg)} {away} · опасные {t.HomeDanger}:{t.AwayDanger} · попытки {t.HomeShots}:{t.AwayShots}\nПятак/слот {t.SlotCrease[0]}:{t.SlotCrease[1]} · круги {t.Circles[0]}:{t.Circles[1]} · остальные зоны {t.Point[0]}:{t.Point[1]}";
        count.Text=filtered.Count==0?"Бросков по выбранному фильтру нет.":$"Показано {filtered.Count}. Итоги выше учитывают обе команды и все попытки выбранного периода, без остальных фильтров.";
        rink.SetHeat(heat,heat?ShotMapData.Heat(filtered):Array.Empty<ShotMapData.HeatCell>());
        rink.SetShots(filtered,selected);RefreshSelection();
    }
    private void RefreshSelection()
    {
        if(filtered.Count==0){inspector.Text="Нет выбранного броска.";rink.SetShots(filtered,-1);return;}
        int i=selected>=0&&selected<filtered.Count?selected:filtered.Count-1;var s=filtered[i];
        string name=s.Player.Length>0?GetText(Member(players,s.Player),"name",s.Player):"Бросок";
        string zone=s.Zone switch{"crease"=>"пятак","slot"=>"слот","circles"=>"круги вбрасывания","point"=>"синяя линия",_=>"периметр"};
        string kind=s.ShotType switch{"wrist"=>"кистевой","slap"=>"щелчок","snap"=>"сходу","backhand"=>"с неудобной","tip"=>"подправление","rebound"=>"добивание",_=>"бросок"};
        string situation=s.Strength switch{"EV"=>"равные составы","4v4"=>"4 на 4","PP"=>"большинство","SH"=>"меньшинство","EN"=>"пустые ворота","SO"=>"буллит",""=>"состав не указан",_=>"ситуация: "+s.Strength};
        string result=s.Outcome switch{"goal"=>"ГОЛ","save"=>"сейв",_=>"мимо"};
        inspector.Text=$"{i+1}/{filtered.Count} · {(s.Team==0?home:away)} · {(s.Period<=3?$"{s.Period}-й пер.":s.Period==4?"ОТ":$"период {s.Period}")} {s.Time} · {name}\n{zone} · {kind} · {situation} · xG {s.Xg.ToString("0.00",CultureInfo.InvariantCulture)} · {result}";
        rink.SetShots(filtered,selected);
    }
    /// <summary>Exercise filters on any real played-match map, including an empty period.</summary>
    internal void PlayedMapSmoke()
    {
        teamButtons[0].EmitSignal(Godot.Button.SignalName.Pressed);
        if(team!=0||filtered.Any(s=>s.Team!=0))throw new Exception("Played shot map team filter failed");
        teamButtons[-1].EmitSignal(Godot.Button.SignalName.Pressed);
        int first=parsed.Shots.FirstOrDefault()?.Period??1;periodButtons[first].EmitSignal(Godot.Button.SignalName.Pressed);
        if(period!=first||filtered.Any(s=>s.Period!=first))throw new Exception("Played shot map period filter failed");
        dangerButton.EmitSignal(Godot.Button.SignalName.Pressed);
        if(!danger||filtered.Any(s=>s.Xg<.12&&s.Outcome!="goal"))throw new Exception("Played shot map danger filter failed");
        dangerButton.EmitSignal(Godot.Button.SignalName.Pressed);periodButtons[0].EmitSignal(Godot.Button.SignalName.Pressed);
        modes[true].EmitSignal(Godot.Button.SignalName.Pressed);if(!heat||!rink.HeatVisible)throw new Exception("Played shot heat map failed");
        modes[false].EmitSignal(Godot.Button.SignalName.Pressed);if(heat||rink.HeatVisible)throw new Exception("Played shot heat map did not close");
        if(filtered.Count>0){if(FindChild("ShotPrevious",true,false) is not Button previous)throw new Exception("Played shot navigation missing");previous.EmitSignal(Godot.Button.SignalName.Pressed);if(selected<0||!inspector.Text.Contains("xG"))throw new Exception("Played shot inspection failed");}
    }
    internal void Smoke()
    {
        if(parsed.Shots.Count<3)throw new Exception("Shot map fixture missing");
        teamButtons[0].EmitSignal(Godot.Button.SignalName.Pressed);if(team!=0||filtered.Any(s=>s.Team!=0))throw new Exception("Shot team filter failed");
        periodButtons[2].EmitSignal(Godot.Button.SignalName.Pressed);dangerButton.EmitSignal(Godot.Button.SignalName.Pressed);
        if(period!=2||!danger||filtered.Any(s=>s.Period!=2||s.Xg<.12&&s.Outcome!="goal"))throw new Exception("Shot period/danger filter failed");
        teamButtons[-1].EmitSignal(Godot.Button.SignalName.Pressed);periodButtons[0].EmitSignal(Godot.Button.SignalName.Pressed);dangerButton.EmitSignal(Godot.Button.SignalName.Pressed);
        if(FindChild("ShotPrevious",true,false) is not Button previous)throw new Exception("Shot navigation missing");previous.EmitSignal(Godot.Button.SignalName.Pressed);if(selected<0||!inspector.Text.Contains("xG"))throw new Exception("Shot inspector failed");
        rink.SmokeClick(0);if(selected!=0)throw new Exception("Shot map pointer selection failed");
        strengthChoice.Select(3);strengthChoice.EmitSignal(OptionButton.SignalName.ItemSelected,3L);if(strength!="PP"||filtered.Count!=1||filtered.Any(s=>s.Strength!="PP")||!inspector.Text.Contains("большинство"))throw new Exception("Shot situation filter failed");strengthChoice.Select(0);strengthChoice.EmitSignal(OptionButton.SignalName.ItemSelected,0L);if(strength!="*")throw new Exception("Shot situation filter did not reset");
        modes[true].EmitSignal(Godot.Button.SignalName.Pressed);if(!heat||rink.HeatCellCount==0||!rink.HeatVisible)throw new Exception("Heat mode failed");
        teamButtons[1].EmitSignal(Godot.Button.SignalName.Pressed);if(!heat||filtered.Any(s=>s.Team!=1)||rink.HeatCellCount!=ShotMapData.Heat(filtered).Count)throw new Exception("Heat filter failed");
        teamButtons[-1].EmitSignal(Godot.Button.SignalName.Pressed);modes[false].EmitSignal(Godot.Button.SignalName.Pressed);if(heat||rink.HeatVisible)throw new Exception("Heat mode did not close");
    }
}

internal partial class ShotRink : Control
{
    private static readonly Color Home=Color.FromHtml("#38bdf8"),Away=Color.FromHtml("#f87171"),Gold=Color.FromHtml("#f5b82e");
    private IReadOnlyList<ShotMapData.Shot> shots=Array.Empty<ShotMapData.Shot>();private int selected;
    internal event Action<int>? Selected;
    private ImageTexture? heatTexture;private bool heat;internal bool HeatVisible=>heat;internal int HeatCellCount {get;private set;}
    internal ShotRink(){CustomMinimumSize=new Vector2(0,160);SizeFlagsHorizontal=SizeFlags.ExpandFill;MouseFilter=MouseFilterEnum.Stop;TextureFilter=CanvasItem.TextureFilterEnum.Linear;}
    internal void SetHeat(bool enabled,IReadOnlyList<ShotMapData.HeatCell> cells)
    {
        heat=enabled;HeatCellCount=cells.Count;heatTexture=null;
        if(enabled&&cells.Count>0)
        {
            using var image=Image.CreateEmpty(32,16,false,Image.Format.Rgba8);image.Fill(new Color(0,0,0,0));
            foreach(var cell in cells){var color=Color.FromHtml(cell.Fill);color.A=(float)cell.Opacity;image.SetPixel(cell.Column,cell.Row,color);}
            heatTexture=ImageTexture.CreateFromImage(image);
        }
        QueueRedraw();
    }
    internal void SetShots(IReadOnlyList<ShotMapData.Shot> value,int selection){shots=value;selected=selection;QueueRedraw();}
    private Rect2 Area(){float w=Math.Min(Size.X,Size.Y*2),h=w/2;return new Rect2((Size.X-w)/2,(Size.Y-h)/2,w,h);}
    private static Vector2 Point(Rect2 r,double x,double y)=>r.Position+new Vector2((float)(x/100*r.Size.X),(float)(y/100*r.Size.Y));
    public override void _Draw()
    {
        var r=Area();if(r.Size.X<1)return;float scale=r.Size.X/200;Vector2 P(double x,double y)=>r.Position+new Vector2((float)x*scale,(float)y*scale);
        DrawRect(r,Color.FromHtml("#0e1e32"));if(heat&&heatTexture!=null)DrawTextureRect(heatTexture,r,false);DrawRect(r,Color.FromHtml("#2b4263"),false,Math.Max(1,1.5f*scale));
        foreach(var (x,color) in new[]{(13.3,Color.FromHtml("#963c4a")),(75.7,Color.FromHtml("#256d8f")),(100.0,Color.FromHtml("#963c4a")),(124.3,Color.FromHtml("#256d8f")),(186.7,Color.FromHtml("#963c4a"))})DrawLine(P(x,2),P(x,98),color,Math.Max(1,scale));
        foreach(var (x,y) in new[]{(33.3,26.7),(33.3,73.3),(166.7,26.7),(166.7,73.3),(100.0,50.0)}){var color=x==100?Home:Away;DrawArc(P(x,y),15*scale,0,Mathf.Tau,48,new Color(color.R,color.G,color.B,.4f),Math.Max(1,.7f*scale));DrawCircle(P(x,y),Math.Max(1,1.1f*scale),color);}
        foreach(int x in new[]{13,187})DrawCircle(P(x,50),6.1f*scale,new Color(Home.R,Home.G,Home.B,.25f));
        for(int i=0;i<shots.Count;i++)
        {
            var s=shots[i];var p=Point(r,s.X,s.Y);float radius=(float)ShotMapData.Radius(s.Xg)*scale;var col=s.Team==0?Home:Away;
            if(heat&&s.Outcome!="goal"){DrawCircle(p,Math.Max(1,1.1f*scale),new Color(0.91f,0.93f,0.96f,.38f));}
            else if(s.Outcome=="goal"){DrawCircle(p,radius+2.2f*scale,new Color(Gold.R,Gold.G,Gold.B,.4f));DrawCircle(p,radius,col);DrawArc(p,radius,0,Mathf.Tau,24,Gold,Math.Max(1,1.35f*scale));DrawCircle(p,Math.Max(1,1.3f*scale),Colors.White);}
            else if(s.Outcome=="miss")DrawArc(p,radius,0,Mathf.Tau,24,col,Math.Max(1,scale));
            else DrawCircle(p,radius,new Color(col.R,col.G,col.B,s.Xg>=.12?.78f:.48f));
            if(i==selected)DrawArc(p,radius+2*scale,0,Mathf.Tau,24,Colors.White,Math.Max(1,scale));
        }
    }
    internal void SmokeClick(int index)
    {
        if(Size.X<2||Size.Y<2)Size=new Vector2(320,160);var s=shots[index];var click=new InputEventMouseButton { ButtonIndex=MouseButton.Left,Pressed=true,Position=Point(Area(),s.X,s.Y) };_GuiInput(click);
    }
    public override void _GuiInput(InputEvent e)
    {
        Vector2 point;if(e is InputEventMouseButton mouse&&mouse.ButtonIndex==MouseButton.Left&&mouse.Pressed)point=mouse.Position;else if(e is InputEventScreenTouch touch&&touch.Pressed)point=touch.Position;else return;
        var r=Area();int best=-1;float distance=18;for(int i=0;i<shots.Count;i++){float d=Point(r,shots[i].X,shots[i].Y).DistanceTo(point);if(d<=distance){best=i;distance=d;}}if(best>=0){Selected?.Invoke(best);AcceptEvent();}
    }
}
