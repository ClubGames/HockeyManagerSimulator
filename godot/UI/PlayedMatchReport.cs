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
    private readonly JsonObject data, metadata, replayInfo;
    private readonly Func<int,JsonObject> loadReplay;
    private ScrollContainer scroll = null!;
    private Button back = null!;
    private CareerGoalReplay? activeReplay;
    internal event Action? Closed;
    /// <summary>Raised when the user asks to leave the report and return all the way to the menu.</summary>
    internal event Action? MenuClose;
    internal PlayedMatchReport(JsonObject data, JsonObject metadata, JsonObject replayInfo, Func<int,JsonObject> loadReplay)
    { this.data=data;this.metadata=metadata;this.replayInfo=replayInfo;this.loadReplay=loadReplay;Name="PlayedMatchReport"; }
    private static string Str(JsonNode? n,string fallback="") => n is JsonValue v&&v.TryGetValue<string>(out var s)?s:fallback;
    private static int Int(JsonNode? n) => n is JsonValue v&&v.TryGetValue<int>(out var x)?x:0;
    private string Player(string id)=>Str(metadata["players"]?[id]?["name"],id);
    private string? ShirtNumber(string id)=>metadata["players"]?[id]?["number"] is JsonValue n?n.ToJsonString().Trim('"'):null;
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
    // PreviewUi.Label deliberately wraps paragraphs. Short report badges and scoreboard values instead keep
    // their intrinsic width. In Godot, ClipText/OverrunBehavior deliberately reduces a Label/Button minimum
    // width to 1/0 px; using it here makes an HBox collapse the text instead of keeping it readable.
    private static Label SingleLine(Label label)
    {
        label.AutowrapMode = TextServer.AutowrapMode.Off;
        label.ClipText = false;
        label.TextOverrunBehavior = TextServer.OverrunBehavior.NoTrimming;
        return label;
    }
    private static Button SingleLine(Button button)
    {
        button.AutowrapMode = TextServer.AutowrapMode.Off;
        button.ClipText = false;
        button.TextOverrunBehavior = TextServer.OverrunBehavior.NoTrimming;
        return button;
    }
    private static StyleBoxFlat CardBox(Color bg, Color border, int r = 12, int px = 14, int py = 11, int leftBar = 1)
    {
        var sb = new StyleBoxFlat
        {
            BgColor = bg, BorderColor = border,
            ContentMarginLeft = px, ContentMarginRight = px, ContentMarginTop = py, ContentMarginBottom = py,
            ShadowColor = new Color(0, 0, 0, 0.35f), ShadowSize = 10, ShadowOffset = new Vector2(0, 3),
        };
        sb.SetCornerRadiusAll(r); sb.SetBorderWidthAll(1); sb.BorderWidthLeft = leftBar;
        return sb;
    }
    private static VBoxContainer GlassCard(VBoxContainer body, string title, string? badge = null, Color? accent = null)
    {
        var c = accent ?? Ice;
        var panel = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        panel.AddThemeStyleboxOverride("panel", CardBox(new Color(0.05f, 0.085f, 0.145f, 0.94f), new Color(1, 1, 1, 0.10f)));
        var col = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; col.AddThemeConstantOverride("separation", 6);
        panel.AddChild(col);
        var hdr = new HFlowContainer(); hdr.AddThemeConstantOverride("h_separation", 8); hdr.AddThemeConstantOverride("v_separation", 4); col.AddChild(hdr);
        hdr.AddChild(new ColorRect { Color = c, CustomMinimumSize = new Vector2(3, 14), SizeFlagsVertical = SizeFlags.ShrinkCenter });
        hdr.AddChild(SingleLine(Label(title.ToUpperInvariant(), 11, c, true)));
        if (!string.IsNullOrEmpty(badge))
        {
            var pill = new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter, SizeFlagsHorizontal = SizeFlags.ShrinkEnd };
            var ps = new StyleBoxFlat { BgColor = new Color(c, 0.16f), BorderColor = new Color(c, 0.35f), ContentMarginLeft = 7, ContentMarginRight = 7, ContentMarginTop = 1, ContentMarginBottom = 1 };
            ps.SetCornerRadiusAll(999); ps.SetBorderWidthAll(1); pill.AddThemeStyleboxOverride("panel", ps);
            pill.AddChild(SingleLine(Label(badge, 10, Colors.White, true))); hdr.AddChild(pill);
        }
        body.AddChild(panel);
        return col;
    }
    private void Section(VBoxContainer body, string title, string contents, string name, Color? accent = null, string? badge = null)
    {
        var section = GlassCard(body, title, badge, accent);
        var label = Label(contents, 12, Text); label.Name = name; section.AddChild(label);
    }
    private static void StatBarRow(VBoxContainer parent, string labelText, int hVal, int aVal, string hText, string aText, Color hCol, Color aCol)
    {
        var row = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; row.AddThemeConstantOverride("separation", 2); parent.AddChild(row);
        var top = new HFlowContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; top.AddThemeConstantOverride("h_separation", 6); top.AddThemeConstantOverride("v_separation", 2); row.AddChild(top);
        var hl = SingleLine(Label(hText, 12, Colors.White, true)); hl.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; top.AddChild(hl);
        var mid = SingleLine(Label(labelText, 11, Muted)); mid.HorizontalAlignment = HorizontalAlignment.Center; mid.SizeFlagsHorizontal = SizeFlags.ExpandFill; top.AddChild(mid);
        var al = SingleLine(Label(aText, 12, Colors.White, true)); al.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; top.AddChild(al);
        float sum = Math.Max(1, hVal + aVal);
        var bar = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 5) }; bar.AddThemeConstantOverride("separation", 3); row.AddChild(bar);
        var hBox = new ColorRect { Color = hCol, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = Math.Max(0.06f, hVal / sum) };
        var aBox = new ColorRect { Color = aCol, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = Math.Max(0.06f, aVal / sum) };
        bar.AddChild(hBox); bar.AddChild(aBox);
    }
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);var bg=Background();AddChild(bg);bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        scroll=new ScrollContainer{Name="PlayedReportScroll",HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,FollowFocus=true};AddChild(scroll);scroll.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        scroll.OffsetLeft=14;scroll.OffsetTop=10;scroll.OffsetRight=-14;scroll.OffsetBottom=-10;
        var body=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};body.AddThemeConstantOverride("separation",10);scroll.AddChild(body);
        // Header controls flow as whole buttons on a phone instead of being squeezed into vertical text.
        var topRow=new HFlowContainer{Name="PlayedReportHeader",SizeFlagsHorizontal=SizeFlags.ExpandFill};topRow.AddThemeConstantOverride("h_separation",10);topRow.AddThemeConstantOverride("v_separation",6);body.AddChild(topRow);
        back=SingleLine(Button("← Назад к матчу"));MakeGhost(back);back.Name="PlayedReportBack";back.SizeFlagsHorizontal=SizeFlags.ShrinkBegin;topRow.AddChild(back);back.Pressed+=()=>Closed?.Invoke();
        bool done=Str(data["phase"])=="done",live=Str(data["phase"])=="playing";
        var phasePill=new PanelContainer{Name="PlayedReportPhase",SizeFlagsHorizontal=SizeFlags.ShrinkEnd,SizeFlagsVertical=SizeFlags.ShrinkCenter};
        Color phaseCol=done?Color.FromHtml("#34d399"):live?Color.FromHtml("#fbbf24"):Ice;
        var ppSb=new StyleBoxFlat{BgColor=new Color(phaseCol,0.16f),BorderColor=new Color(phaseCol,0.45f),ContentMarginLeft=10,ContentMarginRight=10,ContentMarginTop=3,ContentMarginBottom=3};
        ppSb.SetCornerRadiusAll(999);ppSb.SetBorderWidthAll(1);phasePill.AddThemeStyleboxOverride("panel",ppSb);
        phasePill.AddChild(SingleLine(Label(done?"ИТОГИ МАТЧА":live?"ПРОТОКОЛ · ПАУЗА":"ПРОТОКОЛ · ПЕРЕРЫВ",10,phaseCol,true)));
        topRow.AddChild(phasePill);
        var menuButton=SingleLine(Button("В меню"));menuButton.Name="PlayedReportMenu";menuButton.SizeFlagsHorizontal=SizeFlags.ShrinkEnd;
        menuButton.TooltipText="Завершить и выйти в меню";
        menuButton.Pressed+=()=>MenuClose?.Invoke();
        topRow.AddChild(menuButton);

        // Hero Match Center Scoreboard Card
        var kits=RinkPainter.KitsFrom(metadata);
        Color hAccent=kits.Length>0?(kits[0].Jersey.Luminance>0.82f?kits[0].Trim:kits[0].Jersey):Color.FromHtml("#38bdf8");
        Color aAccent=kits.Length>1?(kits[1].Jersey.Luminance>0.82f?kits[1].Trim:kits[1].Jersey):Color.FromHtml("#f43f5e");
        var score=data["score"] as JsonArray;string home=Str(metadata["home"]?["short"],"Хозяева"),away=Str(metadata["away"]?["short"],"Гости");
        var hero=new PanelContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};
        hero.AddThemeStyleboxOverride("panel",CardBox(new Color(0.055f,0.085f,0.14f,0.9f),new Color(0.49f,0.91f,1f,0.14f),12,14,12));
        var heroCol=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};heroCol.AddThemeConstantOverride("separation",10);hero.AddChild(heroCol);
        // Flow whole labels rather than squeezing them into one HBox. In particular, a narrow phone gets
        // the score on its own line instead of one-pixel-wide team names.
        var heroRow=new HFlowContainer{Name="PlayedReportHero",SizeFlagsHorizontal=SizeFlags.ExpandFill};heroRow.AddThemeConstantOverride("h_separation",10);heroRow.AddThemeConstantOverride("v_separation",4);heroCol.AddChild(heroRow);
        var hLbl=SingleLine(Label(home,17,Colors.White,true));hLbl.Name="PlayedReportHome";hLbl.SizeFlagsHorizontal=SizeFlags.ExpandFill;heroRow.AddChild(hLbl);
        var scoreLabel=SingleLine(Label($"Х {home}  {Int(score?[0])} : {Int(score?[1])}  {away} Г",26,Colors.White,true));scoreLabel.Name="PlayedReportScore";scoreLabel.Visible=false;heroCol.AddChild(scoreLabel);
        var bigScore=SingleLine(Label($"{Int(score?[0])} : {Int(score?[1])}",34,Colors.White,true));bigScore.SizeFlagsHorizontal=SizeFlags.ShrinkCenter;bigScore.HorizontalAlignment=HorizontalAlignment.Center;heroRow.AddChild(bigScore);
        var aLbl=SingleLine(Label(away,17,Colors.White,true));aLbl.Name="PlayedReportAway";aLbl.SizeFlagsHorizontal=SizeFlags.ExpandFill;aLbl.HorizontalAlignment=HorizontalAlignment.Right;heroRow.AddChild(aLbl);
        var accentBar=new HBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};accentBar.AddThemeConstantOverride("separation",4);heroCol.AddChild(accentBar);
        accentBar.AddChild(new ColorRect{Color=hAccent,CustomMinimumSize=new Vector2(0,4),SizeFlagsHorizontal=SizeFlags.ExpandFill});
        accentBar.AddChild(new ColorRect{Color=aAccent,CustomMinimumSize=new Vector2(0,4),SizeFlagsHorizontal=SizeFlags.ExpandFill});

        var periods=data["periodScores"] as JsonArray;bool shootout=data["shootout"] is JsonArray;
        if(periods!=null)
        {
            var pills=new HFlowContainer{Name="PlayedReportPeriodChips"};pills.AddThemeConstantOverride("h_separation",6);pills.AddThemeConstantOverride("v_separation",4);heroCol.AddChild(pills);
            var parts=new System.Collections.Generic.List<string>();
            for(int i=0;i<periods.Count;i++)
            {
                var p=periods[i];int homeP=Int(p?[0]),awayP=Int(p?[1]);
                string label=shootout&&i==periods.Count-1?"Б":i<3?(i+1).ToString(CultureInfo.InvariantCulture):"ОТ";
                parts.Add($"{label} {homeP}:{awayP}");
                var pChip=new PanelContainer{SizeFlagsHorizontal=SizeFlags.ShrinkBegin,SizeFlagsVertical=SizeFlags.ShrinkCenter};
                int winner=homeP>awayP?0:awayP>homeP?1:-1;
                Color winnerAccent=winner==0?hAccent:winner==1?aAccent:Ice;
                var pSb=new StyleBoxFlat{BgColor=new Color(winner>-1?winnerAccent:Color.FromHtml("#1e293b"),0.14f),BorderColor=new Color(winnerAccent,winner>-1?0.55f:0.30f),ContentMarginLeft=8,ContentMarginRight=8,ContentMarginTop=2,ContentMarginBottom=2};
                pSb.SetCornerRadiusAll(999);pSb.SetBorderWidthAll(1);pChip.AddThemeStyleboxOverride("panel",pSb);
                var col=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ShrinkBegin};col.AddThemeConstantOverride("separation",0);pChip.AddChild(col);
                col.AddChild(SingleLine(Label($"{label} · {(winner==0?"Х":winner==1?"Г":"—")}",8,new Color(0.86f,0.92f,0.98f),true)));
                col.AddChild(SingleLine(Label($"{homeP}:{awayP}",13,winner==0?hAccent:winner==1?aAccent:Colors.White,true)));
                pills.AddChild(pChip);
            }
            // The shootout row is a series tally, not a goal scored in regulation/overtime. The final
            // score already contains the winner's one-point bonus, so use it for the result line.
            string winnerLine=done ? (Int(score?[0])>Int(score?[1])?" · Х выиграл":Int(score?[0])<Int(score?[1])?" · Г выиграл":" · ничья") : " · текущий отрезок не завершён";
            var line=Label("По отрезкам: "+string.Join(" · ",parts)+winnerLine,11,Muted);line.Name="PlayedReportPeriods";line.AutowrapMode=TextServer.AutowrapMode.WordSmart;line.SizeFlagsHorizontal=SizeFlags.ExpandFill;heroCol.AddChild(line);
        }
        if(shootout){var so=(JsonArray)data["shootout"]!;heroCol.AddChild(Label($"Буллиты {Int(so[0])}:{Int(so[1])} · {(live?"текущая серия":"победителю добавлена одна шайба")}.",11,Muted));}
        heroCol.AddChild(Label("Только сыгранные события · время до конца периода · вне карьеры.",10,Muted));
        body.AddChild(hero);

        // Dual-color visual team comparison card
        var stats=data["stats"] as JsonArray;var h=stats?[0];var a=stats?[1];
        var statCard=GlassCard(body,"Статистика матча",accent:Ice);
        StatBarRow(statCard,"Броски в створ",Int(h?["shots"]),Int(a?["shots"]),$"{Int(h?["shots"])}",$"{Int(a?["shots"])}",hAccent,aAccent);
        StatBarRow(statCard,"Силовые приёмы",Int(h?["hits"]),Int(a?["hits"]),$"{Int(h?["hits"])}",$"{Int(a?["hits"])}",hAccent,aAccent);
        StatBarRow(statCard,"Штрафные минуты",Int(h?["pim"]),Int(a?["pim"]),$"{Int(h?["pim"])}",$"{Int(a?["pim"])}",hAccent,aAccent);
        StatBarRow(statCard,"Большинство (голы/попытки)",Int(h?["ppGoals"]),Int(a?["ppGoals"]),$"{Int(h?["ppGoals"])}/{Int(h?["ppChances"])}",$"{Int(a?["ppGoals"])}/{Int(a?["ppChances"])}",hAccent,aAccent);
        var statsSummary=Label($"Броски в створ: {Int(h?["shots"])} : {Int(a?["shots"])}  ·  Силовые: {Int(h?["hits"])} : {Int(a?["hits"])}  ·  Штраф: {Int(h?["pim"])} : {Int(a?["pim"])}  ·  Большинство: {Int(h?["ppGoals"])}/{Int(h?["ppChances"])} : {Int(a?["ppGoals"])}/{Int(a?["ppChances"])}",10,Muted);
        statsSummary.Name="PlayedReportStats";statCard.AddChild(statsSummary);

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
        // The ruling of the referee at each removal: the player, the infraction, the length he ruled, the ejection.
        var penalties=events?.Where(e=>Str(e?["type"])=="penalty").Select(e=>{
            string name=Player(Str(e?["player"])),reason=Str(e?["penReason"]),len=Str(e?["penLen"]);
            bool ejected=e?["ejected"]?.GetValue<bool>()==true;
            string body=reason.Length>0?$"{name} — {reason}":Str(e?["text"]);
            return $"{Period(Int(e?["period"]))} · {Str(e?["time"])} · {Team(e?["team"])} · {body}{(len.Length>0&&body.ToLowerInvariant().IndexOf(len.ToLowerInvariant(),StringComparison.Ordinal)<0?" ("+len+")":"")}{(ejected?" · до конца матча":"")}";
        }).ToArray()??Array.Empty<string>();
        Section(body,"Голы",goals.Length==0?(done?"Голов с игры не было.":"Голов с игры пока нет."):string.Join("\n",goals),"PlayedReportGoals",Color.FromHtml("#34d399"),goals.Length.ToString(CultureInfo.InvariantCulture));
        if(live&&goals.Length>0)body.AddChild(Label("Для записей голов закройте протокол и нажмите «Повтор».",11,Muted));
        if(!live&&goals.Length>0)
        {
            var section=GlassCard(body,"Записи голов",goals.Length.ToString(CultureInfo.InvariantCulture),Color.FromHtml("#38bdf8"));
            section.AddChild(Label("Позиции из сыгранного матча · последние 20 голов (без буллитов).",11,Muted));
            var info=replayInfo["goals"] as JsonArray;
            var host=new VBoxContainer{Name="PlayedGoalReplayHost",SizeFlagsHorizontal=SizeFlags.ExpandFill};
            for(int i=0;i<goals.Length;i++)
            {
                int index=i;var entry=info!=null&&i<info.Count?info[i]:null;
                bool available=entry?["available"]?.GetValue<bool>()==true;
                var rowCard=new PanelContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};
                rowCard.AddThemeStyleboxOverride("panel",CardBox(new Color(0.08f,0.125f,0.20f,0.66f),new Color(1,1,1,0.075f),10,12,8,0));
                var row=new HFlowContainer{Name=$"PlayedGoalReplayRow_{i}",SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsVertical=SizeFlags.ShrinkCenter};row.AddThemeConstantOverride("h_separation",12);row.AddThemeConstantOverride("v_separation",6);rowCard.AddChild(row);section.AddChild(rowCard);
                var badge=Label((i+1).ToString(CultureInfo.InvariantCulture),15,Colors.White,true);
                badge.HorizontalAlignment=HorizontalAlignment.Center;badge.VerticalAlignment=VerticalAlignment.Center;
                badge.CustomMinimumSize=new Vector2(38,38);badge.SizeFlagsVertical=SizeFlags.ShrinkCenter;badge.SizeFlagsHorizontal=SizeFlags.ShrinkBegin;
                var badgeSb=new StyleBoxFlat{BgColor=new Color(Ice,0.16f),BorderColor=new Color(Ice,0.5f),ContentMarginLeft=0,ContentMarginRight=0,ContentMarginTop=0,ContentMarginBottom=0};
                badgeSb.SetCornerRadiusAll(999);badgeSb.SetBorderWidthAll(1);badge.AddThemeStyleboxOverride("normal",badgeSb);
                row.AddChild(badge);
                var middle=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill,CustomMinimumSize=new Vector2(160,0)};middle.AddThemeConstantOverride("separation",3);row.AddChild(middle);
                var summary=Label($"Гол {i+1} · {goals[i]}",12,Text);summary.Name=$"PlayedGoalReplaySummary_{i}";summary.AutowrapMode=TextServer.AutowrapMode.WordSmart;summary.SizeFlagsHorizontal=SizeFlags.ExpandFill;middle.AddChild(summary);
                var open=Button(available?"▶ Смотреть":"Нет записи");open.Name=$"PlayedGoalReplay_{i}";open.Disabled=!available;open.SizeFlagsHorizontal=SizeFlags.ShrinkEnd;open.SizeFlagsVertical=SizeFlags.ShrinkCenter;open.CustomMinimumSize=new Vector2(150,34);row.AddChild(open);
                string note=Str(entry?["reason"])=="limit"?"Запись удалена из памяти: лимит 20 голов.":"Запись недоступна.";
                if(available)
                {
                    bool shortStart=entry?["shortStart"]?.GetValue<bool>()==true,shortEnd=entry?["shortEnd"]?.GetValue<bool>()==true;
                    note=shortStart&&shortEnd?"Начало и конец записи сокращены.":shortStart?"Начало записи сокращено.":shortEnd?"Конец записи сокращён.":"";
                    open.Pressed+=()=>{
                        foreach(Node child in host.GetChildren()){host.RemoveChild(child);child.QueueFree();}activeReplay=null;
                        try {
                            var result=loadReplay(index);if(result["clip"] is not JsonObject clip)throw new FormatException("Запись недоступна.");
                            using var doc=JsonDocument.Parse(clip.ToJsonString());
                            if(note.Length>0)host.AddChild(Label(note,12,Ice));
                            var hint=Label("Когда выбрана кнопка воспроизведения: пробел/A — пауза, стрелки влево/вправо или LB/RB — перемотка на 2 секунды.",11,Muted);hint.Name="PlayedGoalReplayHint";host.AddChild(hint);
                            var playback=new CareerGoalReplay(doc.RootElement.Clone(),goals[index],recorded:true,kits:kits,number:ShirtNumber){Metadata=metadata,Broadcast=ReplayBroadcast.FromRecorded(metadata,entry)};host.AddChild(playback);activeReplay=playback;
                            if(playback.FindChild("ReplayPlay",true,false) is Button play)play.GrabFocus();
                        } catch(Exception ex) {var error=Label("Не удалось открыть запись: "+ex.Message,12,Muted);error.Name="PlayedGoalReplayError";host.AddChild(error);}
                        var close=Button("Закрыть запись");close.Name="PlayedGoalReplayClose";host.AddChild(close);
                        if(activeReplay==null)close.GrabFocus();
                        close.Pressed+=()=>{activeReplay=null;foreach(Node child in host.GetChildren()){host.RemoveChild(child);child.QueueFree();}open.GrabFocus();};
                        Callable.From(()=>{if(GodotObject.IsInstanceValid(this)&&GodotObject.IsInstanceValid(host)&&IsInsideTree()&&host.IsInsideTree())scroll.EnsureControlVisible(host);}).CallDeferred();
                    };
                }
                if(note.Length>0){var label=Label(note,11,Muted);label.Name=$"PlayedGoalReplayNote_{i}";label.AutowrapMode=TextServer.AutowrapMode.WordSmart;label.SizeFlagsHorizontal=SizeFlags.ExpandFill;middle.AddChild(label);}
            }
            section.AddChild(host);
        }
        Section(body,"Удаления",penalties.Length==0?(done?"Удалений не было.":"Удалений пока нет."):string.Join("\n",penalties),"PlayedReportPenalties",Color.FromHtml("#f59e0b"),penalties.Length.ToString(CultureInfo.InvariantCulture));
        if(live&&data["boxed"] is JsonArray boxed)
        {
            var lines=new System.Collections.Generic.List<string>();
            for(int side=0;side<2;side++)if(boxed[side] is JsonArray entries)foreach(var entry in entries){
                string name=Player(Str(entry?["id"]));double left=entry?["left"]?.GetValue<double>()??0;
                lines.Add($"{(side==0?"Х":"Г")} · {(side==0?home:away)} · {name} · {Clock(left)} игрового времени");
            }
            Section(body,"Игроки в боксе · меньшинство",(lines.Count==0?"Нет игроков в боксе, уменьшающих состав.":string.Join("\n",lines))+"\nВзаимные и дисциплинарные удаления без меньшинства здесь не показаны.","PlayedReportLiveBox",Color.FromHtml("#ef4444"));
        }
        if(!done&&data["carry"] is JsonArray carry)
        {
            var lines=new System.Collections.Generic.List<string>();
            for(int side=0;side<2;side++)if(carry[side] is JsonArray entries)foreach(var entry in entries)
            {
                string name=Player(Str(entry?["id"]));bool ejected=entry?["ejected"]?.GetValue<bool>()==true,full=entry?["fullStrength"]?.GetValue<bool>()==true;
                double left=entry?["left"]?.GetValue<double>()??0;
                lines.Add($"{(side==0?"Х":"Г")} · {(side==0?home:away)} · {name} · {(ejected?"до конца матча":"до окончания: "+Clock(left)+" игрового времени")}{(full&&!ejected?" · без уменьшения состава":"")}");
            }
            Section(body,"Перенос удалений",lines.Count==0?"Незаконченных удалений нет.":string.Join("\n",lines),"PlayedReportCarry",Color.FromHtml("#f59e0b"));
        }
        if(data["attempts"] is JsonArray attempts&&attempts.Count>0)
        {
            var lines=attempts.Select(x=>$"Раунд {Int(x?["round"])} · {(Int(x?["side"])==0?"Х":"Г")} · {(Int(x?["side"])==0?home:away)} · {Player(Str(x?["shooter"]))} — {(x?["goal"]?.GetValue<bool>()==true?"гол":"не забит")}");
            Section(body,"Буллиты",string.Join("\n",lines),"PlayedReportAttempts",Color.FromHtml("#38bdf8"),attempts.Count.ToString(CultureInfo.InvariantCulture));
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
    // Shortcuts are scoped to the playback button: other report buttons and the
    // seek slider retain normal keyboard/gamepad focus and activation behaviour.
    private bool PlaybackFocused()=>activeReplay!=null&&activeReplay.FindChild("ReplayPlay",true,false) is Button play&&play.HasFocus();
    internal bool PlaybackKey(Key key)
    {
        if(!PlaybackFocused())return false;
        if(key==Key.Space){activeReplay!.TogglePlayback();return true;}
        if(key is Key.Left or Key.Right){activeReplay!.SeekBy(key==Key.Left?-2:2);return true;}
        return false;
    }
    internal bool PlaybackButton(JoyButton button)
    {
        if(!PlaybackFocused())
        {
            // Godot 4.4.1 ui_accept has no gamepad mapping: activate the focused
            // report button (back, map, goal replay entries) explicitly.
            if(button==JoyButton.A&&GetViewport()?.GuiGetFocusOwner() is Godot.Button focused&&focused is not OptionButton&&!focused.Disabled&&IsAncestorOf(focused))
            {focused.EmitSignal(Godot.Button.SignalName.Pressed);return true;}
            return false;
        }
        if(button==JoyButton.A){activeReplay!.TogglePlayback();return true;}
        if(button is JoyButton.LeftShoulder or JoyButton.RightShoulder){activeReplay!.SeekBy(button==JoyButton.LeftShoulder?-2:2);return true;}
        return false;
    }
    internal void LiveBoxSmoke()
    {
        var teams=new JsonObject{["home"]=new JsonObject{["id"]="h",["short"]="Х"},["away"]=new JsonObject{["id"]="a",["short"]="Г"},
            ["players"]=new JsonObject{["hp"]=new JsonObject{["name"]="Игрок Х"},["ap"]=new JsonObject{["name"]="Игрок Г"}}};
        var sample=new JsonObject{["phase"]="playing",["score"]=new JsonArray(0,0),["stats"]=new JsonArray(new JsonObject(),new JsonObject()),["events"]=new JsonArray(),
            ["boxed"]=new JsonArray(new JsonArray(new JsonObject{["id"]="hp",["left"]=.1}),new JsonArray(new JsonObject{["id"]="ap",["left"]=120.1}))};
        var mock=new PlayedMatchReport(sample,teams,new JsonObject(),_=>throw new Exception("Unexpected replay load"));var parent=GetParent();parent.AddChild(mock);
        try{
            if(mock.FindChild("PlayedReportLiveBox",true,false) is not Label box||!box.Text.Contains("Х · Х · Игрок Х · 00:01")||!box.Text.Contains("Г · Г · Игрок Г · 02:01")||!box.Text.Contains("Взаимные")||mock.FindChild("PlayedReportCarry",true,false)!=null)throw new Exception("Live box side, player or time wrong");
        }finally{parent.RemoveChild(mock);mock.QueueFree();}
        back.GrabFocus();
    }
    internal bool CloseReplay()
    {
        if(FindChild("PlayedGoalReplayClose",true,false) is not Button close)return false;
        close.EmitSignal(Godot.Button.SignalName.Pressed);return true;
    }
    internal bool ReplaySmoke(bool leaveOpen=false)
    {
        if(replayInfo["goals"] is not JsonArray entries||entries.Count==0)return false;
        int selected=-1;
        for(int i=0;i<entries.Count;i++){
            if(FindChild($"PlayedGoalReplay_{i}",true,false) is not Button button)throw new Exception("Goal replay control missing");
            bool available=entries[i]?["available"]?.GetValue<bool>()==true;
            if(button.Disabled==available)throw new Exception("Goal replay availability wrong");
            if(available&&selected<0)selected=i;
        }
        if(selected<0)return false;
        var open=(Button)FindChild($"PlayedGoalReplay_{selected}",true,false);open.EmitSignal(Godot.Button.SignalName.Pressed);
        if(FindChild("CareerGoalReplay",true,false) is not CareerGoalReplay replay||FindChild("ReplayDisclaimer",true,false) is not Label disclaimer||!disclaimer.Text.Contains("Записанные позиции"))throw new Exception("Recorded goal replay missing or mislabeled");
        replay.Smoke();
        if(!CloseReplay())throw new Exception("Goal replay close missing");
        if(FindChild("CareerGoalReplay",true,false)!=null||CloseReplay())throw new Exception("Goal replay did not close");
        if(leaveOpen)open.EmitSignal(Godot.Button.SignalName.Pressed);
        return true;
    }
    internal void MissingReplaySmoke()
    {
        var events=new JsonArray();
        for(int i=0;i<4;i++)events.Add(new JsonObject{["type"]="goal",["period"]=i+1,["time"]=$"0{i}:12",["team"]=i%2==0?"home":"away",["text"]=$"Автор {i+1}"});
        var sample=new JsonObject{["phase"]="break",["score"]=new JsonArray(4,0),["stats"]=new JsonArray(new JsonObject(),new JsonObject()),["events"]=events};
        var teams=new JsonObject{["home"]=new JsonObject{["id"]="home",["short"]="Х"},["away"]=new JsonObject{["id"]="away",["short"]="Г"},["players"]=new JsonObject()};
        var infos=JsonNode.Parse("{\"goals\":[{\"available\":true,\"shortStart\":true,\"shortEnd\":true,\"reason\":null},{\"available\":false,\"shortStart\":false,\"shortEnd\":false,\"reason\":\"limit\"},{\"available\":false,\"shortStart\":false,\"shortEnd\":false,\"reason\":\"unavailable\"},{\"available\":true,\"shortStart\":false,\"shortEnd\":false,\"reason\":null}]}")!.AsObject();
        var clip=JsonNode.Parse("{\"duration\":4,\"release\":0.25,\"goal\":0.5,\"label\":\"Бросок\",\"scorer\":\"p\",\"attacking\":0,\"dir\":-1,\"touches\":[{\"id\":\"p\",\"t0\":0,\"t1\":0.5}],\"celebrations\":[{\"id\":\"p\",\"kind\":\"celKnee\",\"t0\":0.5,\"t1\":0.75,\"start\":0.5}],\"tracks\":[{\"id\":\"p\",\"side\":0,\"keys\":[{\"t\":0,\"x\":10,\"y\":50,\"h\":0},{\"t\":1,\"x\":20,\"y\":50,\"h\":0}]}],\"puck\":[{\"t\":0,\"x\":10,\"y\":50,\"h\":0},{\"t\":1,\"x\":30,\"y\":50,\"h\":0}]}")!.AsObject();
        clip["celebrations"]!.AsArray().Add(new JsonObject{["id"]="p",["kind"]="future",["t0"]=.6,["t1"]=.7,["start"]=.6});
        int loads=0;var mock=new PlayedMatchReport(sample,teams,infos,index=>{loads++;return new JsonObject{["clip"]=index==0?clip.DeepClone():null};});
        var parent=GetParent();parent.AddChild(mock);
        try{
            if(mock.FindChild("PlayedGoalReplay_1",true,false) is not Button limit||!limit.Disabled||mock.FindChild("PlayedGoalReplay_2",true,false) is not Button missing||!missing.Disabled||loads!=0)throw new Exception("Unavailable replay was enabled or eagerly loaded");
            if(mock.FindChild("PlayedGoalReplayNote_0",true,false) is not Label shortened||!shortened.Text.Contains("Начало и конец")||mock.FindChild("PlayedGoalReplayNote_1",true,false) is not Label removed||!removed.Text.Contains("лимит")||mock.FindChild("PlayedGoalReplayNote_2",true,false) is not Label absent||!absent.Text.Contains("недоступна"))throw new Exception("Replay status warning missing");
            if(mock.FindChild("PlayedGoalReplaySummary_1",true,false) is not Label second||!second.Text.Contains("Гол 2 · 2 период · 01:12 · Г · Г · Автор 2")||mock.FindChild("PlayedGoalReplaySummary_3",true,false) is not Label overtime||!overtime.Text.Contains("Гол 4 · ОТ · 03:12 · Г · Г · Автор 4"))throw new Exception("Goal list lost period, time, team or scorer");
            if(mock.PlaybackKey(Key.Space)||mock.PlaybackButton(JoyButton.LeftShoulder))throw new Exception("Replay shortcuts captured report controls");
            if(mock.FindChild("PlayedGoalReplay_0",true,false) is not Button open)throw new Exception("Replay fixture missing");
            open.GrabFocus();if(!mock.PlaybackButton(JoyButton.A))throw new Exception("Gamepad A did not activate focused goal replay entry");
            if(loads!=1||mock.FindChild("CareerGoalReplay",true,false) is not CareerGoalReplay playback)throw new Exception("Short replay fixture failed");
            if(!mock.PlaybackKey(Key.Space)||playback.Playing||!mock.PlaybackButton(JoyButton.A)||!playback.Playing)throw new Exception("Focused replay pause shortcuts failed");
            if(mock.PlaybackButton(JoyButton.DpadRight))throw new Exception("Replay shortcut blocked gamepad focus navigation");
            if(!mock.PlaybackButton(JoyButton.RightShoulder)||playback.Playing||Math.Abs(playback.Time-2)>1e-9||!mock.PlaybackKey(Key.Left)||playback.Time!=0)throw new Exception("Focused replay seek shortcuts failed");
            if(playback.FindChild("ReplayRestart",true,false) is not Button restart)throw new Exception("Replay restart missing");restart.GrabFocus();
            if(mock.PlaybackKey(Key.Space)||mock.PlaybackButton(JoyButton.DpadLeft)||mock.PlaybackButton(JoyButton.LeftShoulder))throw new Exception("Replay shortcuts captured another focused control");
            if(!mock.PlaybackButton(JoyButton.A)||!playback.Playing)throw new Exception("Gamepad A did not activate focused replay restart");
            playback.ModeForSmoke(false); // (the 2D picture names the scorer's halo and the possession rings)
            if(playback.FindChild("ReplayLegend",true,false) is not Label legend||!legend.Text.Contains("автор гола")||!legend.Text.Contains("записанное владение")||playback.FindChild("ReplayAnnotation",true,false) is not Label annotation||!annotation.Text.Contains("Атака ←")||annotation.Text.Contains("празднование"))throw new Exception("Recorded replay annotations missing or premature");
            if(playback.FindChild("ReplaySeek",true,false) is not HSlider seek)throw new Exception("Replay seek missing");seek.Value=.5;
            if(!annotation.Text.Contains("на одном колене")||!annotation.Text.Contains("анимация — в 3D"))throw new Exception("Recorded celebration missing on seek");
            seek.Value=.65;if(annotation.Text.Contains("празднование"))throw new Exception("Unknown celebration incorrectly showed an earlier gesture");
            seek.Value=.71;if(!annotation.Text.Contains("на одном колене"))throw new Exception("Known celebration did not resume after unknown gesture");
            seek.Value=.75;if(annotation.Text.Contains("празднование"))throw new Exception("Recorded celebration outlived its interval");
            playback.ModeForSmoke(true);seek.Value=.71;
            if(!playback.Use3D||!legend.Text.Contains("камера «Авто»")||!annotation.Text.Contains("Празднование: ")||!annotation.Text.Contains("на одном колене")||annotation.Text.Contains("анимация — в 3D"))throw new Exception("3D replay annotations: "+legend.Text+" | "+annotation.Text);
            if(!mock.CloseReplay()||!open.HasFocus()||mock.PlaybackKey(Key.Space))throw new Exception("Short replay did not close or restore focus");
            if(mock.FindChild("PlayedGoalReplay_3",true,false) is not Button broken)throw new Exception("Broken replay fixture missing");broken.EmitSignal(Godot.Button.SignalName.Pressed);
            if(loads!=2||mock.FindChild("PlayedGoalReplayError",true,false) is not Godot.Label||mock.FindChild("PlayedGoalReplayClose",true,false) is not Button close||!close.HasFocus()||!mock.CloseReplay()||!broken.HasFocus())throw new Exception("Unavailable replay error could not close or restore focus");
        }finally{parent.RemoveChild(mock);mock.QueueFree();}
    }
    internal bool ScrollLiveBoxForCapture()
    {
        if(FindChild("PlayedReportLiveBox",true,false) is not Label box)return false;
        scroll.EnsureControlVisible(box);return true;
    }
    internal bool LiveBoxLayoutForCapture()
    {
        if(FindChild("PlayedReportLiveBox",true,false) is not Label box)return false;
        var bounds=scroll.GetGlobalRect();var r=box.GetGlobalRect();
        if(!box.IsVisibleInTree()||r.Size.X<=0||r.Size.Y<=0||r.Position.X<bounds.Position.X-1||r.Position.Y<bounds.Position.Y-1||r.End.X>bounds.End.X+1||r.End.Y>bounds.End.Y+1||box.GetVisibleLineCount()<box.GetLineCount())throw new Exception($"Live penalty box exceeds scroll viewport: {r}/{bounds}");
        return true;
    }
    internal bool ScrollGoalSummaryForCapture(int index)
    {
        if(FindChild($"PlayedGoalReplayRow_{index}",true,false) is not Control row)return false;
        scroll.EnsureControlVisible(row);return true;
    }
    internal bool GoalSummaryLayoutForCapture(int index)
    {
        if(FindChild($"PlayedGoalReplaySummary_{index}",true,false) is not Label summary||FindChild($"PlayedGoalReplay_{index}",true,false) is not Button button)return false;
        var bounds=scroll.GetGlobalRect();
        foreach(Control control in new Control[]{summary,button}){
            var r=control.GetGlobalRect();
            if(!control.IsVisibleInTree()||r.Size.X<=0||r.Size.Y<=0||r.Position.X<bounds.Position.X-1||r.Position.Y<bounds.Position.Y-1||r.End.X>bounds.End.X+1||r.End.Y>bounds.End.Y+1)throw new Exception($"Recorded goal control {control.Name} exceeds scroll viewport: {r}/{bounds}");
        }
        if(summary.Text.Length==0||summary.GetVisibleLineCount()<summary.GetLineCount())throw new Exception("Recorded goal description is clipped");
        return true;
    }
    internal bool ScrollReplayForCapture()
    {
        if(FindChild("ReplayPicture",true,false) is not Control rink)return false;
        scroll.EnsureControlVisible(rink);return rink.Size.X>0&&rink.Size.X<=scroll.Size.X+1;
    }
    internal bool LayoutForCapture()
    {
        var bounds=GetViewport().GetVisibleRect();
        foreach(Control c in new Control[]{scroll,back}){var r=c.GetGlobalRect();if(r.Size.X<=0||r.Size.Y<=0||r.Position.X<bounds.Position.X-1||r.Position.Y<bounds.Position.Y-1||r.End.X>bounds.End.X+1||r.End.Y>bounds.End.Y+1)throw new Exception($"Played report control {c.Name} exceeds viewport: {r}/{bounds}");}
        // Check the actual header and period widgets, not just the scroll container. A short label that has
        // collapsed to a narrow column is a layout failure even when the scrollbar itself fits the viewport.
        foreach(string name in new[]{"PlayedReportHeader","PlayedReportPhase","PlayedReportHero","PlayedReportPeriodChips","PlayedReportHome","PlayedReportAway","PlayedReportMenu"})
        {
            if(FindChild(name,true,false) is not Control c||!c.IsVisibleInTree())continue;
            if(c.Size.X<=0||c.Size.X>scroll.Size.X+1)throw new Exception($"Played report {name} exceeds the content width: {c.Size.X}/{scroll.Size.X}");
            foreach(Node node in c.FindChildren("*","Label",true,false))
                if(node is Label label&&label.IsVisibleInTree()&&label.GetVisibleLineCount()<label.GetLineCount())
                    throw new Exception($"Played report label {label.Text} is vertically clipped");
        }
        return true;
    }
}
