using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>Season review, draft and expiring-contract decisions from the current career snapshot.</summary>
internal partial class CareerOffseasonPanel : VBoxContainer
{
    private readonly JsonElement state;
    private Label status=null!;
    internal event Action<string,JsonObject>? ActionRequested;
    internal event Action<string>? NegotiateRequested;
    private static JsonElement Get(JsonElement o,string k)=>o.ValueKind==JsonValueKind.Object&&o.TryGetProperty(k,out var v)?v:default;
    private static string S(JsonElement o,string k)=>Get(o,k).ValueKind==JsonValueKind.String?Get(o,k).GetString()??"":"";
    private static int N(JsonElement o,string k)=>Get(o,k).ValueKind==JsonValueKind.Number&&Get(o,k).TryGetInt32(out int n)?n:0;
    private static double D(JsonElement o,string k)=>Get(o,k).ValueKind==JsonValueKind.Number?Get(o,k).GetDouble():0;
    private static bool B(JsonElement o,string k)=>Get(o,k).ValueKind==JsonValueKind.True;
    internal CareerOffseasonPanel(JsonElement state){this.state=state;SizeFlagsHorizontal=SizeFlags.ExpandFill;}
    private void Action(Control parent,string title,string command,JsonObject args,string? warning=null,string? name=null)
    {
        var b=Button(title);b.AutowrapMode=TextServer.AutowrapMode.WordSmart;b.SizeFlagsHorizontal=SizeFlags.ExpandFill;if(name!=null)b.Name=name;parent.AddChild(b);
        if(warning==null)b.Pressed+=()=>ActionRequested?.Invoke(command,args);
        else {var d=new ConfirmationDialog{Title="Подтвердите решение",DialogText=warning};AddChild(d);d.Confirmed+=()=>ActionRequested?.Invoke(command,args);b.Pressed+=()=>PopupSized(d,this);}
    }
    public override void _Ready()
    {
        Name="CareerOffseason";AddThemeConstantOverride("separation",10);AddChild(Label("СЕЗОН И МЕЖСЕЗОНЬЕ",20,Text,true));
        status=Label("",12,Ice);status.Name="OffseasonStatus";AddChild(status);
        var players=Get(state,"players");var teams=Get(state,"teams");string user=S(state,"userTeamId");
        string Player(string id){var name=S(Get(players,id),"name");return name.Length>0?name:id;}
        string Team(string id){var name=S(Get(teams,id),"name");return name.Length>0?name:id;}
        var summaries=Get(state,"summaries");var review=PanelBox(this,"Итоги сезонов");
        if(summaries.ValueKind==JsonValueKind.Array&&summaries.GetArrayLength()>0)
        {
            foreach(var summary in summaries.EnumerateArray().Reverse().Take(10))
            {
                review.AddChild(Label($"{S(summary,"season")} · чемпион: {Team(S(summary,"champion"))} · {S(summary,"userResult")}",13,Ice,true));
                review.AddChild(Label($"Ваш клуб: {N(summary,"userPoints")} очков · место {N(summary,"userPlace")} · {S(summary,"board")}",12));
                if(Get(summary,"revenue").ValueKind==JsonValueKind.Number)review.AddChild(Label($"Доход {D(summary,"revenue")/1e6:0.##} млн · зарплаты {D(summary,"payroll")/1e6:0.##} млн · решение руководства {D(summary,"boardBonus")/1e6:+0.##;-0.##;0} млн",12,Muted));
                var awards=Get(summary,"awards");if(awards.ValueKind==JsonValueKind.Array)foreach(var a in awards.EnumerateArray())review.AddChild(Label($"{S(a,"title")}: {Player(S(a,"player"))} · {S(a,"value")}",12,Muted));
            }
        } else review.AddChild(Label("Итоги появятся после завершения сезона.",12,Muted));
        var playoffs=Get(state,"playoffs");var series=Get(playoffs,"series");
        if(series.ValueKind==JsonValueKind.Array&&series.GetArrayLength()>0)
        {
            var bracket=PanelBox(this,"Серии плей-офф");
            foreach(var game in series.EnumerateArray())
            {
                var wins=Get(game,"wins");string score=wins.ValueKind==JsonValueKind.Array&&wins.GetArrayLength()==2?$"{wins[0]}:{wins[1]}":"—";
                bracket.AddChild(Label($"Раунд {N(game,"round")+1} · {Team(S(game,"high"))} — {Team(S(game,"low"))} · {score}"+(B(game,"done")?" · завершена":""),12));
            }
        }
        var plan=Get(state,"offseason");if(S(state,"phase")=="offseason"&&plan.ValueKind==JsonValueKind.Object)
        {
            Action(this,"Начать следующий сезон","nextSeason",new JsonObject(),"Оставшийся драфт будет завершён автоматически, нерешённые контракты уйдут на рынок, а ожидающие оффершиты очистятся. Начать следующий сезон?","OffseasonNextSeason");
            var expiring=Get(plan,"expiring");var contracts=PanelBox(this,"Истекающие контракты");
            contracts.AddChild(Label("Продлите договор, отпустите игрока или закрепите права ОСА. При запуске сезона оставшиеся игроки уйдут автоматически.",12,Muted));
            if(expiring.ValueKind!=JsonValueKind.Array||expiring.GetArrayLength()==0)contracts.AddChild(Label("Нерешённых контрактов нет.",12,Muted));
            else foreach(var entry in expiring.EnumerateArray())
            {
                if(entry.ValueKind!=JsonValueKind.String)continue;string id=entry.GetString()??"";var p=Get(players,id);if(p.ValueKind!=JsonValueKind.Object)continue;
                var row=PanelBox(contracts,"");bool rfa=N(p,"age")<28;var c=Get(p,"contract");
                row.AddChild(Label($"{Player(id)} · {S(p,"position")} · {N(p,"age")} лет · {(rfa?"ОСА":"НСА")}\nОклад {D(c,"salary")/1e6:0.##} млн · рейтинг {N(p,"overall")}",13,Text));
                // Clean equal-width grid for contract decisions
                var decisions=new GridContainer{Columns=rfa?3:2,SizeFlagsHorizontal=SizeFlags.ExpandFill};decisions.AddThemeConstantOverride("h_separation",6);decisions.AddThemeConstantOverride("v_separation",6);row.AddChild(decisions);
                var negotiate=Button("Переговоры");negotiate.Name="OffseasonNegotiate_"+id;negotiate.SizeFlagsHorizontal=SizeFlags.ExpandFill;MakePrimary(negotiate);decisions.AddChild(negotiate);negotiate.Pressed+=()=>NegotiateRequested?.Invoke(id);
                if(rfa)Action(decisions,"Сохранить права ОСА","qualify",new JsonObject{["id"]=id},"Игрок покинет состав и станет свободным агентом, но права ОСА останутся у клуба. Возможен оффершит. Продолжить?","OffseasonQualify_"+id);
                Action(decisions,"Отпустить без прав","letGo",new JsonObject{["id"]=id},"Игрок уйдёт на рынок свободных агентов без сохранения прав. Продолжить?","OffseasonLetGo_"+id);
                foreach(var child in decisions.GetChildren())if(child is Control cc)cc.CustomMinimumSize=new Vector2(0,Math.Max(cc.CustomMinimumSize.Y,40));
            }
            var progressions=Get(plan,"progressions");var growth=PanelBox(this,"Развитие вашего клуба");
            var changed=progressions.ValueKind==JsonValueKind.Array?progressions.EnumerateArray().Where(x=>S(Get(players,S(x,"id")),"teamId")==user).OrderByDescending(x=>Math.Abs(N(x,"to")-N(x,"from"))).ToArray():Array.Empty<JsonElement>();
            if(changed.Length==0)growth.AddChild(Label("Нет изменений.",12,Muted));
            foreach(var x in changed)growth.AddChild(Label($"{Player(S(x,"id"))} · {N(x,"from")} → {N(x,"to")} · {S(x,"plan")}",12));
            var draft=Get(plan,"draft");if(draft.ValueKind==JsonValueKind.Object)
            {
                var box=PanelBox(this,"Ярмарка юниоров");var order=Get(draft,"order");int index=N(draft,"pickIndex"),rounds=N(draft,"rounds");
                bool complete=B(draft,"completed");int size=order.ValueKind==JsonValueKind.Array?order.GetArrayLength():0;
                string onClock=size>0&&index<rounds*size?order[index%size].GetString()??"":"";
                box.AddChild(Label(complete?"Драфт завершён.":$"Раунд {(size>0?index/size+1:0)} · выбор #{index+1}/{rounds*size} · ход: {Team(onClock)}",13,Ice));
                var picks=Get(draft,"picks");if(picks.ValueKind==JsonValueKind.Array)foreach(var pick in picks.EnumerateArray().Reverse().Take(12))box.AddChild(Label($"#{N(pick,"overallPick")} · {Team(S(pick,"teamId"))} · {Player(S(pick,"playerId"))}",12,Muted));
                var prospects=Get(draft,"prospects");if(!complete&&prospects.ValueKind==JsonValueKind.Array)
                {
                    var picker=new OptionButton{Name="OffseasonProspect",FitToLongestItem=false,ClipText=true,SizeFlagsHorizontal=SizeFlags.ExpandFill};box.AddChild(picker);
                    var meta=new Dictionary<string,JsonElement>();foreach(var prospect in prospects.EnumerateArray()){string id=S(prospect,"id");if(Get(players,id).ValueKind!=JsonValueKind.Object)continue;meta[id]=prospect;picker.AddItem(Player(id)+" · "+S(Get(players,id),"position"));picker.SetItemMetadata(picker.ItemCount-1,id);}
                    var detail=Label("",12,Muted);box.AddChild(detail);
                    void Details(){if(picker.Selected<0){detail.Text="Нет доступных юниоров.";return;}string id=picker.GetItemMetadata(picker.Selected).AsString();var p=Get(players,id);var pr=meta[id];var range=Get(pr,"potRange");detail.Text=$"{N(p,"age")} лет · {S(pr,"school")} · оценка {S(pr,"grade")} · {S(pr,"tag")}"+(range.ValueKind==JsonValueKind.Array&&range.GetArrayLength()==2?$" · потенциал {range[0]}–{range[1]}":"");}
                    picker.ItemSelected+=_=>Details();Details();
                    var choose=Button("Выбрать юниора");choose.Name="OffseasonDraftPick";choose.Disabled=picker.ItemCount==0||onClock!=user;box.AddChild(choose);choose.Pressed+=()=>{if(picker.Selected>=0)ActionRequested?.Invoke("draft",new JsonObject{["id"]=picker.GetItemMetadata(picker.Selected).AsString()});};
                    Action(box,"Завершить автоматически","draftAuto",new JsonObject(),"Оставшиеся выборы, включая ваш клуб, будут сделаны автоматически.","OffseasonDraftAuto");
                }
            }
        }
        var retired=Get(plan,"retired");if(retired.ValueKind==JsonValueKind.Array&&retired.GetArrayLength()>0)
        {
            var end=PanelBox(this,"Завершили карьеру");foreach(var h in retired.EnumerateArray().Take(30))end.AddChild(Label($"{S(h,"name")} · {S(h,"position")} · {S(h,"teamName")} · {N(h,"age")} лет · {N(h,"gp")} игр",12));
        }
        var trophies=Get(state,"trophies");var trophyBox=PanelBox(this,"Трофеи клуба");
        if(trophies.ValueKind!=JsonValueKind.Array||trophies.GetArrayLength()==0)trophyBox.AddChild(Label("Трофеев пока нет.",12,Muted));
        else foreach(var t in trophies.EnumerateArray())trophyBox.AddChild(Label($"{S(t,"title")} · {S(t,"season")}",12,Ice));
        var hall=Get(state,"hallOfFame");var legend=PanelBox(this,"Зал славы");
        if(hall.ValueKind!=JsonValueKind.Array||hall.GetArrayLength()==0)legend.AddChild(Label("Записей пока нет.",12,Muted));
        else foreach(var h in hall.EnumerateArray().Reverse().Take(30))
        {
            string id=S(h,"id"),name=S(h,"name");legend.AddChild(Label($"{name} · №{N(h,"number")} · {S(h,"teamName")} · {S(h,"retiredSeason")} · игр {N(h,"gp")} · {(B(h,"jerseyRetired")?"номер выведен":"номер свободен")}",12,Ice));
            if(S(h,"teamId")==user)Action(legend,B(h,"jerseyRetired")?"Вернуть номер":"Вывести номер","hallJersey",new JsonObject{["id"]=id},$"Изменить статус номера игрока {name}?","HallJersey_"+id);
        }
    }
    internal void SetStatus(string text){if(status!=null)status.Text=text;}
}
