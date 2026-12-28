using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using HockeyManagerSimulator.Game;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

// Decisions are rendered only for a private Godot slot, from the current saved state.
internal partial class CareerInboxPanel : VBoxContainer
{
    private readonly JsonElement _state;
    private Label _status = null!;
    internal event Action<string,JsonObject>? ActionRequested;
    internal event Action<string,string>? NavigateRequested;
    private readonly TaskCompletionSource<bool> _tasksReady=new();private bool _tasksStarted;private VBoxContainer _taskBox=null!;private Label _taskStatus=null!;
    internal Task<bool> TasksReady(){if(!_tasksStarted){_tasksStarted=true;_=LoadTasks(_taskBox,_taskStatus);}return _tasksReady.Task;}
    internal CareerInboxPanel(JsonElement state){_state=state;}
    private static JsonElement Get(JsonElement o,string k)=>o.ValueKind==JsonValueKind.Object&&o.TryGetProperty(k,out var v)?v:default;
    private static string Str(JsonElement o,string k)=>Get(o,k).ValueKind==JsonValueKind.String?Get(o,k).GetString()??"":"";
    private static long Num(JsonElement o,string k)=>Get(o,k).ValueKind==JsonValueKind.Number&&Get(o,k).TryGetInt64(out var n)?n:0;
    private void Action(Control parent,string label,string command,JsonObject args,string? confirm=null,string? name=null)
    {
        var b=Button(label); b.Alignment=HorizontalAlignment.Left;b.AutowrapMode=TextServer.AutowrapMode.WordSmart; b.SizeFlagsHorizontal=SizeFlags.ExpandFill; if(name!=null)b.Name=name;parent.AddChild(b);
        if(confirm==null)b.Pressed+=()=>ActionRequested?.Invoke(command,args);
        else {var dialog=new ConfirmationDialog{Title="Подтвердите решение",DialogText=confirm};AddChild(dialog);dialog.Confirmed+=()=>ActionRequested?.Invoke(command,args);b.Pressed+=()=>PopupSized(dialog,this);}
    }
    public override void _Ready()
    {
        Name="CareerInbox"; SizeFlagsHorizontal=SizeFlags.ExpandFill;AddThemeConstantOverride("separation",10);
        AddChild(Label("ВХОДЯЩИЕ И РЕШЕНИЯ",20,Text,true));
        AddChild(Label("Новые предложения и события могут истечь. Быстрая симуляция останавливается при появлении новой важной задачи.",12,Ice));
        _status=Label("",12,Ice);_status.Name="InboxStatus";AddChild(_status);
        _taskBox=PanelBox(this,"Задачи карьеры");_taskBox.Name="CareerInboxTasks";_taskStatus=Label("Загрузка задач…",12,Muted);_taskStatus.Name="CareerInboxTasksStatus";_taskBox.AddChild(_taskStatus);
        var players=Get(_state,"players");var teams=Get(_state,"teams");string user=Str(_state,"userTeamId");
        var userTeam=Get(teams,user);string season=Str(Get(_state,"league"),"season");
        var scoutKnowledge=Get(Get(_state,"scouting"),"knowledge");
        var scoutFac=Get(Get(userTeam,"facilities"),"scouting");
        double scoutLevel=scoutFac.ValueKind==JsonValueKind.Number?scoutFac.GetDouble():1;
        static double DNum(JsonElement o,string k)=>Get(o,k).ValueKind==JsonValueKind.Number?Get(o,k).GetDouble():0;
        double RawKnowledge(string id){var v=Get(scoutKnowledge,id);return v.ValueKind==JsonValueKind.Number?v.GetDouble():0;}
        string Player(string id){string name=Str(Get(players,id),"name");return name.Length==0?id:name;}
        string Team(string id){string name=Str(Get(teams,id),"name");return name.Length==0?id:name;}
        string PlayerDetail(string id,bool own)
        {
            var p=Get(players,id);if(p.ValueKind!=JsonValueKind.Object)return id;
            string name=Str(p,"name");if(name.Length==0)name=id;
            string pos=Str(p,"position");long age=Num(p,"age");
            var c=Get(p,"contract");double sal=DNum(c,"salary")/1e6;long yrs=Num(c,"years");
            string ovrText="—",potText="";
            var ovEl=Get(p,"overall");var potEl=Get(p,"potential");
            if(ovEl.ValueKind==JsonValueKind.Number&&ovEl.TryGetInt32(out int ov))
            {
                var est=CareerScouting.Overall(id,season,ov,RawKnowledge(id),scoutLevel,own);
                ovrText=est.Exact?$"{est.Value}":$"{est.Value}±{est.Error}";
                if(potEl.ValueKind==JsonValueKind.Number&&potEl.TryGetInt32(out int pot))
                {
                    var pest=CareerScouting.Potential(id,season,ov,pot,(int)age,RawKnowledge(id),scoutLevel,own);
                    potText=pest.Exact?$" (пот {pest.Value})":$" (пот {pest.Value}±{pest.Error})";
                }
            }
            string posTag=pos.Length>0?pos+" · ":"";
            string ageTag=age>0?$"{age} л · ":"";
            string conTag=sal>0?$"{sal:0.##} млн"+(yrs>0?$"×{yrs}г":""):"без контр.";
            return $"{posTag}{name} · {ageTag}OVR {ovrText}{potText} · {conTag}";
        }
        double SumSalary(JsonElement ids)
        {
            if(ids.ValueKind!=JsonValueKind.Array)return 0;double s=0;
            foreach(var e in ids.EnumerateArray())if(e.ValueKind==JsonValueKind.String)s+=DNum(Get(Get(players,e.GetString()??""),"contract"),"salary");
            return s;
        }
        void AddPlayerList(VBoxContainer parent,string heading,Color tone,JsonElement ids,bool own)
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
        string Effects(JsonElement option)
        {
            var e=Get(option,"effects");var parts=new System.Collections.Generic.List<string>();
            foreach(var (key,label) in new[]{("morale","мораль команды"),("board","руководство"),("fans","болельщики"),("budget","бюджет"),("playerMorale","мораль игрока")}){long v=Num(e,key);if(v!=0)parts.Add(label+" "+(v>0?"+":"")+v);}
            string pid=Str(e,"playerId");if(pid.Length>0)parts.Add("игрок: "+Player(pid));
            if(Get(e,"promise").ValueKind==JsonValueKind.Object)parts.Add("даётся обещание");
            string role=Str(e,"role");if(role.Length>0)parts.Add(role=="C"?"назначение капитаном":"назначение ассистентом");
            string flag=Str(e,"tradeFlag");if(flag.Length>0)parts.Add(flag=="block"?"игрок выставлен на обмен":"игрок не продаётся");
            return parts.Count>0?"\n"+string.Join(" · ",parts):"";
        }
        if(Str(_state,"phase")=="offseason")
        {
            var summary=Get(_state,"summaries");var plan=Get(_state,"offseason");var box=PanelBox(this,"Итоги сезона и межсезонье");
            if(summary.ValueKind==JsonValueKind.Array&&summary.GetArrayLength()>0){var last=summary[summary.GetArrayLength()-1];box.AddChild(Label($"{Str(last,"season")} · {Str(last,"userResult")} · чемпион: {Team(Str(last,"champion"))}",13,Ice));}
            var expiring=Get(plan,"expiring");if(expiring.ValueKind==JsonValueKind.Array){box.AddChild(Label($"Истекли контракты: {expiring.GetArrayLength()}. Переговоры и драфт — во вкладке «Контракты».",12,Muted));foreach(var id in expiring.EnumerateArray())if(id.ValueKind==JsonValueKind.String){string pid=id.GetString()??"";bool rfaFlag=Num(Get(players,pid),"age")<28;box.AddChild(Label($"• [{(rfaFlag?"ОСА":"НСА")}] {PlayerDetail(pid,true)}",12));}}
        }
        int count=0;var press=Get(_state,"press");
        if(press.ValueKind==JsonValueKind.Object)
        {
            count++;var box=PanelBox(this,"Пресс-конференция · "+Str(press,"title"));box.Name="InboxDecision_press";box.AddChild(Label(Str(press,"topic")+" · "+Str(press,"reporter"),12,Ice));box.AddChild(Label(Str(press,"question"),14));
            var options=Get(press,"options");if(options.ValueKind==JsonValueKind.Array)foreach(var o in options.EnumerateArray()){string id=Str(o,"id"),text=Str(o,"text"),hint=Str(o,"hint");Action(box,text+Effects(o)+(hint.Length>0?"\n"+hint:""),"press",new JsonObject{["option"]=id},null,"PressOption_"+id);}
            Action(box,"Без комментариев","press",new JsonObject{["option"]=null});
        }
        var events=Get(_state,"roomEvents");if(events.ValueKind==JsonValueKind.Array)foreach(var e in events.EnumerateArray())
        {
            count++;var id=Num(e,"id");var box=PanelBox(this,"Раздевалка · "+Str(e,"title"));box.Name="InboxDecision_event_"+id;box.AddChild(Label(Str(e,"text"),13));box.AddChild(Label($"Ответить до дня {Num(e,"expires")}",12,Muted));
            var options=Get(e,"options");if(options.ValueKind==JsonValueKind.Array)foreach(var o in options.EnumerateArray()){string oid=Str(o,"id"),hint=Str(o,"hint");Action(box,Str(o,"text")+Effects(o)+(hint.Length>0?"\n"+hint:""),"room",new JsonObject{["id"]=id,["option"]=oid});}
        }
        var offers=Get(_state,"offers");if(offers.ValueKind==JsonValueKind.Array)foreach(var o in offers.EnumerateArray())
        {
            count++;long id=Num(o,"id");string fromId=Str(o,"from");var rec=Get(Get(teams,fromId),"record");
            string recText=rec.ValueKind==JsonValueKind.Object?$" ({Num(rec,"w")+Num(rec,"otw")+Num(rec,"sow")}-{Num(rec,"l")}-{Num(rec,"otl")+Num(rec,"sol")})":"";
            var box=PanelBox(this,"Входящий обмен · "+Team(fromId)+recText);box.Name="InboxDecision_offer_"+id;
            AddPlayerList(box,"ПОЛУЧАЕМ (оценка скаутов)",Color.FromHtml("#34d399"),Get(o,"give"),false);
            AddPlayerList(box,"ОТДАЁМ (ваш состав)",Color.FromHtml("#f59e0b"),Get(o,"get"),true);
            double salIn=SumSalary(Get(o,"give")),salOut=SumSalary(Get(o,"get")),delta=(salIn-salOut)/1e6;
            string deltaStr=Math.Abs(delta)<0.005?"без изменения ФОТ":$"изменение ФОТ: {(delta>0?"+":"")}{delta:0.##} млн";
            string reason=Str(o,"reason");
            box.AddChild(Label($"{deltaStr}  ·  Срок: день {Num(o,"expires")}"+(reason.Length>0?"\n"+reason:""),12,Muted));
            var row=new GridContainer{Columns=3,SizeFlagsHorizontal=SizeFlags.ExpandFill};row.AddThemeConstantOverride("h_separation",6);row.AddThemeConstantOverride("v_separation",6);box.AddChild(row);
            Action(row,"Принять","offer",new JsonObject{["id"]=id,["accept"]=true},"Принять предложение обмена?");
            Action(row,"Отклонить","offer",new JsonObject{["id"]=id,["accept"]=false});
            var counter=Button("Изменить");counter.Name="InboxCounter_"+id;counter.SizeFlagsHorizontal=SizeFlags.ExpandFill;row.AddChild(counter);counter.Pressed+=()=>NavigateRequested?.Invoke("tradeCounter",id.ToString());
        }
        var rfa=Get(_state,"rfaOffers");if(rfa.ValueKind==JsonValueKind.Array)foreach(var o in rfa.EnumerateArray())
        {
            count++;long id=Num(o,"id");string pid=Str(o,"playerId");var box=PanelBox(this,"Оффершит · "+Player(pid));box.Name="InboxDecision_rfa_"+id;
            box.AddChild(Label(PlayerDetail(pid,true),12,Ice));
            box.AddChild(Label($"От клуба: {Team(Str(o,"fromTeamId"))}  ·  Предложено: {Num(o,"salary")/1000000.0:0.##} млн × {Num(o,"years")} лет  ·  компенсация {Num(o,"compensation")/1000000.0:0.##} млн",13));
            var row=new GridContainer{Columns=2,SizeFlagsHorizontal=SizeFlags.ExpandFill};row.AddThemeConstantOverride("h_separation",6);row.AddThemeConstantOverride("v_separation",6);box.AddChild(row);Action(row,"Повторить контракт","rfa",new JsonObject{["id"]=id,["match"]=true},"Повторить условия оффершита?");Action(row,"Отпустить за компенсацию","rfa",new JsonObject{["id"]=id,["match"]=false},"Отпустить игрока за компенсацию?");
        }
        var waivers=Get(_state,"waivers");if(waivers.ValueKind==JsonValueKind.Array)foreach(var w in waivers.EnumerateArray())
        {
            string id=Str(w,"playerId");if(Str(w,"fromTeamId")==user)continue;count++;var box=PanelBox(this,"Драфт отказов · "+Player(id));
            box.AddChild(Label(PlayerDetail(id,false),12,Ice));
            box.AddChild(Label($"{Team(Str(w,"fromTeamId"))} · до дня {Num(w,"expiresDay")}",12,Muted));
            Action(box,"Забрать игрока","claim",new JsonObject{["id"]=id},"Забрать выбранного игрока с его контрактом?");
        }
        var preseason=Get(_state,"preseason");if(Str(_state,"phase")=="season"&&Num(_state,"day")==0&&preseason.ValueKind==JsonValueKind.Object&&Get(preseason,"done").ValueKind!=JsonValueKind.True)
        {
            count++;var box=PanelBox(this,"Предсезонный турнир · "+Str(preseason,"name"));box.Name="InboxDecision_preseason";box.AddChild(Label("Матчи не идут в зачёт; при начале сезона оставшиеся туры сыграются автоматически.",12,Muted));
            var games=Get(preseason,"games");if(games.ValueKind==JsonValueKind.Array)foreach(var g in games.EnumerateArray()){var r=Get(g,"result");box.AddChild(Label($"{Str(g,"date")} · {Team(Str(g,"home"))} — {Team(Str(g,"away"))}: "+(r.ValueKind==JsonValueKind.Object?$"{Num(r,"home")}:{Num(r,"away")}":"—"),12));}
            var row=new HFlowContainer();box.AddChild(row);Action(row,"Тур: основной состав","preseason",new JsonObject{["mode"]="main"});Action(row,"Тур: молодёжь","preseason",new JsonObject{["mode"]="youth"});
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
                    var row=new HFlowContainer();card.AddChild(row);bool decision=kind is "press" or "event" or "preseason" or "offer" or "rfa";var open=Button(decision?"К решению":"Открыть раздел");open.Name="InboxTaskOpen";row.AddChild(open);open.Pressed+=()=>NavigateRequested?.Invoke(decision?"decision":view,decision?(kind is "press" or "preseason"?kind:id.Replace('-', '_')):player);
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
    internal void SetStatus(string text){if(_status!=null)_status.Text=text;}
}
