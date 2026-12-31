using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using HockeyManagerSimulator.Game;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

// Decisions are rendered only for a private Godot slot, from the current saved state.
// Each interactive decision (press, room event, offer, RFA, waiver, preseason) is a compact
// «decision card» on the inbox page that opens a full-screen modal window (CareerSurfaceWindow);
// the window holds every button of the decision and closes on confirm, Escape, or backdrop click.
internal partial class CareerInboxPanel : VBoxContainer
{
    private readonly JsonElement _state;
    private Label _status = null!;
    internal event Action<string,JsonObject>? ActionRequested;
    internal event Action<string,string>? NavigateRequested;
    internal event Action<CareerSurfaceWindow>? SurfaceRequested;
    private readonly TaskCompletionSource<bool> _tasksReady=new();private bool _tasksStarted;private VBoxContainer _taskBox=null!;private Label _taskStatus=null!;
    // State kept from the snapshot: the same source the original boxed decisions read, kept
    // private so the decision windows re-read it live at open time.
    private JsonElement _players = default; private JsonElement _teams = default; private JsonElement _scoutKnowledge = default;
    private string _userId = ""; private string _season = ""; private double _scoutLevel = 1;
    internal Task<bool> TasksReady(){if(!_tasksStarted){_tasksStarted=true;_=LoadTasks(_taskBox,_taskStatus);}return _tasksReady.Task;}
    internal CareerInboxPanel(JsonElement state){_state=state;}
    private static JsonElement Get(JsonElement o,string k)=>o.ValueKind==JsonValueKind.Object&&o.TryGetProperty(k,out var v)?v:default;
    private static string Str(JsonElement o,string k)=>Get(o,k).ValueKind==JsonValueKind.String?Get(o,k).GetString()??"":"";
    private static long Num(JsonElement o,string k)=>Get(o,k).ValueKind==JsonValueKind.Number&&Get(o,k).TryGetInt64(out var n)?n:0;
    private static double DNum(JsonElement o,string k)=>Get(o,k).ValueKind==JsonValueKind.Number?Get(o,k).GetDouble():0;
    internal void SetStatus(string text){if(_status!=null)_status.Text=text;}

    private double RawKnowledge(string id){var v=Get(_scoutKnowledge,id);return v.ValueKind==JsonValueKind.Number?v.GetDouble():0;}
    private string Player(string id){string name=Str(Get(_players,id),"name");return name.Length==0?id:name;}
    private string Team(string id){string name=Str(Get(_teams,id),"name");return name.Length==0?id:name;}
    private string PlayerDetail(string id,bool own)
    {
        var p=Get(_players,id);if(p.ValueKind!=JsonValueKind.Object)return id;
        string name=Str(p,"name");if(name.Length==0)name=id;
        string pos=Str(p,"position");long age=Num(p,"age");
        var c=Get(p,"contract");double sal=DNum(c,"salary")/1e6;long yrs=Num(c,"years");
        string ovrText="—",potText="";
        var ovEl=Get(p,"overall");var potEl=Get(p,"potential");
        if(ovEl.ValueKind==JsonValueKind.Number&&ovEl.TryGetInt32(out int ov))
        {
            var est=CareerScouting.Overall(id,_season,ov,RawKnowledge(id),_scoutLevel,own);
            ovrText=est.Exact?$"{est.Value}":$"{est.Value}±{est.Error}";
            if(potEl.ValueKind==JsonValueKind.Number&&potEl.TryGetInt32(out int pot))
            {
                var pest=CareerScouting.Potential(id,_season,ov,pot,(int)age,RawKnowledge(id),_scoutLevel,own);
                potText=pest.Exact?$" (пот {pest.Value})":$" (пот {pest.Value}±{pest.Error})";
            }
        }
        string posTag=pos.Length>0?pos+" · ":"";
        string ageTag=age>0?$"{age} л · ":"";
        string conTag=sal>0?$"{sal:0.##} млн"+(yrs>0?$"×{yrs}г":""):"без контр.";
        return $"{posTag}{name} · {ageTag}OVR {ovrText}{potText} · {conTag}";
    }
    private double SumSalary(JsonElement ids)
    {
        if(ids.ValueKind!=JsonValueKind.Array)return 0;double s=0;
        foreach(var e in ids.EnumerateArray())if(e.ValueKind==JsonValueKind.String)s+=DNum(Get(Get(_players,e.GetString()??""),"contract"),"salary");
        return s;
    }
    private void AddPlayerList(VBoxContainer parent,string heading,Color tone,JsonElement ids,bool own)
    {
        var card=new PanelContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};
        var sb=new StyleBoxFlat{BgColor=new Color(tone,0.08f),BorderColor=new Color(tone,0.32f),ContentMarginLeft=10,ContentMarginRight=10,ContentMarginTop=6,ContentMarginBottom=6};
        sb.SetCornerRadiusAll(8);sb.SetBorderWidthAll(1);sb.BorderWidthLeft=3;card.AddThemeStyleboxOverride("panel",sb);
        var col=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};col.AddThemeConstantOverride("separation",2);card.AddChild(col);
        col.AddChild(Label(heading,10,tone,true));
        if(ids.ValueKind==JsonValueKind.Array&&ids.GetArrayLength()>0)
            foreach(var e in ids.EnumerateArray())if(e.ValueKind==JsonValueKind.String)col.AddChild(Label("• "+PlayerDetail(e.GetString()??"",own),12,Text));
        else col.AddChild(Label("—",12,Muted));
        parent.AddChild(card);
    }
    private string Effects(JsonElement option)
    {
        var e=Get(option,"effects");var parts=new System.Collections.Generic.List<string>();
        foreach(var (key,label) in new[]{("morale","мораль команды"),("board","руководство"),("fans","болельщики"),("budget","бюджет"),("playerMorale","мораль игрока")}){long v=Num(e,key);if(v!=0)parts.Add(label+" "+(v>0?"+":"")+v);}
        string pid=Str(e,"playerId");if(pid.Length>0)parts.Add("игрок: "+Player(pid));
        if(Get(e,"promise").ValueKind==JsonValueKind.Object)parts.Add("даётся обещание");
        string role=Str(e,"role");if(role.Length>0)parts.Add(role=="C"?"назначение капитаном":"назначение ассистентом");
        string flag=Str(e,"tradeFlag");if(flag.Length>0)parts.Add(flag=="block"?"игрок выставлен на обмен":"игрок не продаётся");
        return parts.Count>0?"\n"+string.Join(" · ",parts):"";
    }

    // ——— compact decision cards (the inbox keeps the list; the content lives in the window) ———
    private void DecisionCard(string kind,string id,string title,string summary)
    {
        var box=PanelBox(this,title);
        string key=id.Length>0?"_"+id:"";
        box.Name="InboxDecision_"+kind+key;
        if(summary.Length>0)box.AddChild(Label(summary,11,Muted));
        var open=Button("Открыть решение");open.Name="InboxOpen_"+kind+key;MakeGhost(open);open.SizeFlagsHorizontal=SizeFlags.ExpandFill;open.CustomMinimumSize=new Vector2(0,36);open.ClipText=true;open.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;box.AddChild(open);
        open.Pressed+=()=>OpenDecisionByTask(kind,id);
    }

    private CareerSurfaceWindow OpenDecision(string name,string title)
    {
        var w=new CareerSurfaceWindow(title);w.Name=name;SurfaceRequested?.Invoke(w);return w;
    }

    /// <summary>
    /// Every window button closes the window first, then fires the career action — the panel
    /// rebuilds once the action completes, so the window dies with the hub refresh.
    /// </summary>
    private void DecisionButton(Control parent,string label,string command,JsonObject args,CareerSurfaceWindow w,string? confirm=null,string? name=null)
    {
        var b=Button(label);b.Alignment=HorizontalAlignment.Left;b.AutowrapMode=TextServer.AutowrapMode.WordSmart;b.SizeFlagsHorizontal=SizeFlags.ExpandFill;if(name!=null)b.Name=name;parent.AddChild(b);
        if(confirm==null)b.Pressed+=()=>{w.Close();ActionRequested?.Invoke(command,args);};
        else {var dialog=new ConfirmationDialog{Title="Подтвердите решение",DialogText=confirm};AddChild(dialog);dialog.Confirmed+=()=>{w.Close();ActionRequested?.Invoke(command,args);};b.Pressed+=()=>PopupSized(dialog,w);}
    }

    private string ExtractDecisionId(string taskId)
    {
        foreach(var key in new[]{"offer-","rfa-","event-","preseason-","press-"})
            if(taskId.StartsWith(key))return taskId.Substring(key.Length);
        return taskId;
    }

    private void OpenDecisionByTask(string kind,string id)
    {
        switch(kind)
        {
            case "press":OpenPressDecision();break;
            case "preseason":OpenPreseasonDecision();break;
            case "event":OpenEventDecision(id);break;
            case "offer":OpenOfferDecision(id);break;
            case "rfa":OpenRfaDecision(id);break;
            case "waiver":OpenWaiverDecision(id);break;
        }
    }

    private void OpenPressDecision()
    {
        var press=Get(_state,"press");
        if(press.ValueKind!=JsonValueKind.Object)return;
        var w=OpenDecision("PressWindow","Пресс-конференция · "+Str(press,"title"));
        w.Body.AddChild(Label(Str(press,"topic")+" · "+Str(press,"reporter"),12,Ice));
        w.Body.AddChild(Label(Str(press,"question"),14));
        var options=Get(press,"options");
        if(options.ValueKind==JsonValueKind.Array)foreach(var o in options.EnumerateArray()){string id=Str(o,"id"),text=Str(o,"text"),hint=Str(o,"hint");DecisionButton(w.Body,text+Effects(o)+(hint.Length>0?"\n"+hint:""),"press",new JsonObject{["option"]=id},w,null,"PressOption_"+id);}
        DecisionButton(w.Body,"Без комментариев","press",new JsonObject{["option"]=null},w);
    }

    private void OpenEventDecision(string id)
    {
        if(!long.TryParse(id,out long eid))return;
        var events=Get(_state,"roomEvents");
        foreach(var e in (events.ValueKind==JsonValueKind.Array?events.EnumerateArray():Enumerable.Empty<JsonElement>()))
        {
            if(Num(e,"id")!=eid)continue;
            var w=OpenDecision("EventWindow_"+eid,"Раздевалка · "+Str(e,"title"));
            w.Body.AddChild(Label(Str(e,"text"),13));
            w.Body.AddChild(Label($"Ответить до дня {Num(e,"expires")}",12,Muted));
            var options=Get(e,"options");
            if(options.ValueKind==JsonValueKind.Array)foreach(var o in options.EnumerateArray()){string oid=Str(o,"id"),hint=Str(o,"hint");DecisionButton(w.Body,Str(o,"text")+Effects(o)+(hint.Length>0?"\n"+hint:""),"room",new JsonObject{["id"]=eid,["option"]=oid},w);}
            return;
        }
    }

    private void OpenOfferDecision(string id)
    {
        if(!long.TryParse(id,out long oid))return;
        var offers=Get(_state,"offers");
        foreach(var o in (offers.ValueKind==JsonValueKind.Array?offers.EnumerateArray():Enumerable.Empty<JsonElement>()))
        {
            if(Num(o,"id")!=oid)continue;
            long offerId=oid;string fromId=Str(o,"from");var rec=Get(Get(_teams,fromId),"record");
            string recText=rec.ValueKind==JsonValueKind.Object?$" ({Num(rec,"w")+Num(rec,"otw")+Num(rec,"sow")}-{Num(rec,"l")}-{Num(rec,"otl")+Num(rec,"sol")})":"";
            var w=OpenDecision("OfferWindow_"+offerId,"Входящий обмен · "+Team(fromId)+recText);
            AddPlayerList(w.Body,"ПОЛУЧАЕМ (оценка скаутов)",Color.FromHtml("#34d399"),Get(o,"give"),false);
            AddPlayerList(w.Body,"ОТДАЁМ (ваш состав)",Color.FromHtml("#f59e0b"),Get(o,"get"),true);
            double salIn=SumSalary(Get(o,"give")),salOut=SumSalary(Get(o,"get")),delta=(salIn-salOut)/1e6;
            string deltaStr=Math.Abs(delta)<0.005?"без изменения ФОТ":$"изменение ФОТ: {(delta>0?"+":"")}{delta:0.##} млн";
            string reason=Str(o,"reason");
            w.Body.AddChild(Label($"{deltaStr}  ·  Срок: день {Num(o,"expires")}"+(reason.Length>0?"\n"+reason:""),12,Muted));
            var row=new GridContainer{Columns=3,SizeFlagsHorizontal=SizeFlags.ExpandFill};row.AddThemeConstantOverride("h_separation",6);row.AddThemeConstantOverride("v_separation",6);w.Body.AddChild(row);
            DecisionButton(row,"Принять","offer",new JsonObject{["id"]=offerId,["accept"]=true},w,"Принять предложение обмена?");
            DecisionButton(row,"Отклонить","offer",new JsonObject{["id"]=offerId,["accept"]=false},w);
            var counter=Button("Изменить");counter.Name="InboxCounter_"+offerId;counter.SizeFlagsHorizontal=SizeFlags.ExpandFill;row.AddChild(counter);
            counter.Pressed+=()=>{w.Close();NavigateRequested?.Invoke("tradeCounter",offerId.ToString());};
            return;
        }
    }

    private void OpenRfaDecision(string id)
    {
        if(!long.TryParse(id,out long rid))return;
        var rfa=Get(_state,"rfaOffers");
        foreach(var o in (rfa.ValueKind==JsonValueKind.Array?rfa.EnumerateArray():Enumerable.Empty<JsonElement>()))
        {
            if(Num(o,"id")!=rid)continue;
            string pid=Str(o,"playerId");
            var w=OpenDecision("RfaWindow_"+rid,"Оффершит · "+Player(pid));
            w.Body.AddChild(Label(PlayerDetail(pid,true),12,Ice));
            w.Body.AddChild(Label($"От клуба: {Team(Str(o,"fromTeamId"))}  ·  Предложено: {Num(o,"salary")/1000000.0:0.##} млн × {Num(o,"years")} лет  ·  компенсация {Num(o,"compensation")/1000000.0:0.##} млн",13));
            var row=new GridContainer{Columns=2,SizeFlagsHorizontal=SizeFlags.ExpandFill};row.AddThemeConstantOverride("h_separation",6);row.AddThemeConstantOverride("v_separation",6);w.Body.AddChild(row);
            DecisionButton(row,"Повторить контракт","rfa",new JsonObject{["id"]=rid,["match"]=true},w,"Повторить условия оффершита?");
            DecisionButton(row,"Отпустить за компенсацию","rfa",new JsonObject{["id"]=rid,["match"]=false},w,"Отпустить игрока за компенсацию?");
            return;
        }
    }

    private void OpenWaiverDecision(string pid)
    {
        if(pid.Length==0)return;
        var waivers=Get(_state,"waivers");
        foreach(var w in (waivers.ValueKind==JsonValueKind.Array?waivers.EnumerateArray():Enumerable.Empty<JsonElement>()))
        {
            if(Str(w,"playerId")!=pid)continue;
            if(Str(w,"fromTeamId")==_userId)return;
            var win=OpenDecision("WaiverWindow_"+pid,"Драфт отказов · "+Player(pid));
            win.Body.AddChild(Label(PlayerDetail(pid,false),12,Ice));
            win.Body.AddChild(Label($"{Team(Str(w,"fromTeamId"))} · до дня {Num(w,"expiresDay")}",12,Muted));
            DecisionButton(win.Body,"Забрать игрока","claim",new JsonObject{["id"]=pid},win,"Забрать выбранного игрока с его контрактом?");
            return;
        }
    }

    private void OpenPreseasonDecision()
    {
        var preseason=Get(_state,"preseason");
        if(Str(_state,"phase")!="season"||Num(_state,"day")!=0||preseason.ValueKind!=JsonValueKind.Object||Get(preseason,"done").ValueKind==JsonValueKind.True)return;
        var w=OpenDecision("PreseasonWindow","Предсезонный турнир · "+Str(preseason,"name"));
        w.Body.AddChild(Label("Матчи не идут в зачёт; при начале сезона оставшиеся туры сыграются автоматически.",12,Muted));
        var games=Get(preseason,"games");
        if(games.ValueKind==JsonValueKind.Array)foreach(var g in games.EnumerateArray()){var r=Get(g,"result");w.Body.AddChild(Label($"{Str(g,"date")} · {Team(Str(g,"home"))} — {Team(Str(g,"away"))}: "+(r.ValueKind==JsonValueKind.Object?$"{Num(r,"home")}:{Num(r,"away")}":"—"),12));}
        var row=new HFlowContainer();
        w.Body.AddChild(row);
        DecisionButton(row,"Тур: основной состав","preseason",new JsonObject{["mode"]="main"},w);
        DecisionButton(row,"Тур: молодёжь","preseason",new JsonObject{["mode"]="youth"},w);
    }

    public override void _Ready()
    {
        _players=Get(_state,"players");_teams=Get(_state,"teams");_userId=Str(_state,"userTeamId");
        _season=Str(Get(_state,"league"),"season");
        var userTeam=Get(_teams,_userId);
        _scoutKnowledge=Get(Get(_state,"scouting"),"knowledge");
        var scoutFac=Get(Get(userTeam,"facilities"),"scouting");
        _scoutLevel=scoutFac.ValueKind==JsonValueKind.Number?scoutFac.GetDouble():1;

        Name="CareerInbox"; SizeFlagsHorizontal=SizeFlags.ExpandFill;AddThemeConstantOverride("separation",10);
        AddChild(Label("ВХОДЯЩИЕ И РЕШЕНИЯ",20,Text,true));
        AddChild(Label("Новые предложения и события могут истечь. Быстрая симуляция останавливается при появлении новой важной задачи.",12,Ice));
        _status=Label("",12,Ice);_status.Name="InboxStatus";AddChild(_status);
        _taskBox=PanelBox(this,"Задачи карьеры");_taskBox.Name="CareerInboxTasks";_taskStatus=Label("Загрузка задач…",12,Muted);_taskStatus.Name="CareerInboxTasksStatus";_taskBox.AddChild(_taskStatus);
        if(Str(_state,"phase")=="offseason")
        {
            var summary=Get(_state,"summaries");var plan=Get(_state,"offseason");var box=PanelBox(this,"Итоги сезона и межсезонье");
            if(summary.ValueKind==JsonValueKind.Array&&summary.GetArrayLength()>0){var last=summary[summary.GetArrayLength()-1];box.AddChild(Label($"{Str(last,"season")} · {Str(last,"userResult")} · чемпион: {Team(Str(last,"champion"))}",13,Ice));}
            var expiring=Get(plan,"expiring");if(expiring.ValueKind==JsonValueKind.Array){box.AddChild(Label($"Истекли контракты: {expiring.GetArrayLength()}. Переговоры и драфт — во вкладке «Контракты».",12,Muted));foreach(var id in expiring.EnumerateArray())if(id.ValueKind==JsonValueKind.String){string pid=id.GetString()??"";bool rfaFlag=Num(Get(_players,pid),"age")<28;box.AddChild(Label($"• [{(rfaFlag?"ОСА":"НСА")}] {PlayerDetail(pid,true)}",12));}}
        }
        int count=0;
        var press=Get(_state,"press");
        if(press.ValueKind==JsonValueKind.Object)
        {
            count++;
            DecisionCard("press","","Пресс-конференция · "+Str(press,"title"),Str(press,"topic")+" — открой вопрос в окне");
        }
        var events=Get(_state,"roomEvents");
        if(events.ValueKind==JsonValueKind.Array)foreach(var e in events.EnumerateArray())
        {
            count++;long id=Num(e,"id");
            DecisionCard("event",id.ToString(),"Раздевалка · "+Str(e,"title"),"Ответить до дня "+Num(e,"expires"));
        }
        var offers=Get(_state,"offers");
        if(offers.ValueKind==JsonValueKind.Array)foreach(var o in offers.EnumerateArray())
        {
            count++;long id=Num(o,"id");string fromId=Str(o,"from");
            int giveCount=Get(o,"give").ValueKind==JsonValueKind.Array?Get(o,"give").GetArrayLength():0;int getCount=Get(o,"get").ValueKind==JsonValueKind.Array?Get(o,"get").GetArrayLength():0;
            DecisionCard("offer",id.ToString(),"Входящий обмен · "+Team(fromId),$"Получаем {giveCount} · отдаём {getCount} · открыть предложение");
        }
        var rfa=Get(_state,"rfaOffers");
        if(rfa.ValueKind==JsonValueKind.Array)foreach(var o in rfa.EnumerateArray())
        {
            count++;long id=Num(o,"id");
            double offerSal=Num(o,"salary")/1000000.0;long offerYears=Num(o,"years");
            DecisionCard("rfa",id.ToString(),"Оффершит · "+Player(Str(o,"playerId")),$"Предложено: {offerSal:0.##} млн × {offerYears} лет · открыть оффершит");
        }
        var waivers=Get(_state,"waivers");
        if(waivers.ValueKind==JsonValueKind.Array)foreach(var w in waivers.EnumerateArray())
        {
            string pid=Str(w,"playerId");if(Str(w,"fromTeamId")==_userId)continue;count++;
            DecisionCard("waiver",pid,"Драфт отказов · "+Player(pid),Team(Str(w,"fromTeamId"))+" · до дня "+Num(w,"expiresDay"));
        }
        var preseason=Get(_state,"preseason");
        if(Str(_state,"phase")=="season"&&Num(_state,"day")==0&&preseason.ValueKind==JsonValueKind.Object&&Get(preseason,"done").ValueKind!=JsonValueKind.True)
        {
            count++;
            var games=Get(preseason,"games");
            DecisionCard("preseason","","Предсезонный турнир · "+Str(preseason,"name"),games.ValueKind==JsonValueKind.Array?$"Турнир · {games.GetArrayLength()} матчей · не в зачёт":"Турнир · не в зачёт");
        }
        if(count==0)AddChild(Label("Ожидающих решений нет.",13,Muted));
    }

    private async Task LoadTasks(VBoxContainer host,Label status)
    {
        string script=Godot.FileAccess.GetFileAsString("res://assets/runtime/inbox-kernel.js"),input=_state.GetRawText();JsonArray? tasks=null;string? error=null;
        try{tasks=await JsThread.Run(()=>new CareerInboxKernel(script).List(input));}catch(Exception e){error=e.Message;}
        Callable.From(()=>{
            if(!GodotObject.IsInstanceValid(this)){_tasksReady.TrySetResult(false);return;}
            try
            {
                if(error!=null||tasks==null){status.Text="Не удалось загрузить задачи: "+error;_tasksReady.TrySetResult(false);return;}
                bool matchActive=Get(_state,"godotMatch").ValueKind==JsonValueKind.Object;
                status.Text=(tasks.Count==0?"Задач нет.":$"Задач: {tasks.Count}.")+(matchActive?" Скрытие доступно после завершения или отмены матча.":"");
                foreach(var node in tasks)
                {
                    if(node is not JsonObject task)continue;
                    string id=task["id"]?.GetValue<string>()??"",kind=task["kind"]?.GetValue<string>()??"",severity=task["severity"]?.GetValue<string>()??"",title=task["title"]?.GetValue<string>()??"",text=task["text"]?.GetValue<string>()??"",view=task["view"]?.GetValue<string>()??"",player=task["playerId"]?.GetValue<string>()??"";
                    var card=PanelBox(host,(severity=="urgent"?"СРОЧНО · ":severity=="warn"?"ВАЖНО · ":"")+title);card.Name="CareerInboxTask";card.SetMeta("task_id",id);card.AddChild(Label(text,12,Text));
                    var row=new HFlowContainer();card.AddChild(row);bool decision=kind is "press" or "event" or "preseason" or "offer" or "rfa";
                    var open=Button(decision?"К решению":"Открыть раздел");open.Name="InboxTaskOpen";row.AddChild(open);
                    open.Pressed+=()=>{if(decision)OpenDecisionByTask(kind,ExtractDecisionId(id));else NavigateRequested?.Invoke(view,player);};
                    if(kind is not ("press" or "event" or "preseason"))
                    {
                        var dismiss=Button("Скрыть задачу");dismiss.Disabled=matchActive;dismiss.Name="InboxDismissButton";dismiss.SetMeta("task_id",id);row.AddChild(dismiss);dismiss.Pressed+=()=>ActionRequested?.Invoke("dismissInbox",new JsonObject{["id"]=id});
                    }
                }
                _tasksReady.TrySetResult(true);
            }
            catch(Exception e){status.Text="Не удалось показать задачи: "+e.Message;_tasksReady.TrySetResult(false);}
        }).CallDeferred();
    }
}
