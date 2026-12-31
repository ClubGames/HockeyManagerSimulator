using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using HockeyManagerSimulator.Game;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

// Only created for Godot career slots. All changes go through the original rules and save service.
public partial class CareerManagementPanel : VBoxContainer
{
    private readonly JsonElement _state;
    private OptionButton _own = null!, _target = null!, _coach = null!, _coachRole = null!;
    private SpinBox _coachSalary=null!, _coachYears=null!, _coachSigning=null!;
    private readonly List<SpinBox> _coachBonusAmounts=new();
    private static readonly (string Name,string Key)[] CoachBonusKinds={ ("Выход в плей-офф","playoffs"),("Второй раунд","round2"),("Финал конференции","confFinal"),("Финал Кубка","final"),("Кубок","cup") };
    private Label _status = null!;
    private CareerSurfaceWindow? _deskWindow;
    private readonly SemaphoreSlim _tradeGate=new(1,1);private int _tradeRequest;private CareerTradePreview? _tradeEngine;private Action? _tradeRefresh;
    internal void EnsureTradePreview()=>_tradeRefresh?.Invoke();
    private OptionButton _tradePartner=null!,_tradeDesired=null!;
    private SpinBox _tradeCash=null!;
    private readonly List<string> _tradeGive=new(),_tradeGet=new();
    private Action? _tradeShowSelection, _scoutRefresh;
    internal Control? TradeControl => _tradePartner;
    internal void SelectTradeOffer(string offerId)
    {
        var offers=Get(_state,"offers");if(offers.ValueKind!=JsonValueKind.Array)return;
        foreach(var offer in offers.EnumerateArray())
        {
            if(Get(offer,"id").ToString()!=offerId)continue;
            string[] Ids(string key){var ids=Get(offer,key);return ids.ValueKind==JsonValueKind.Array?ids.EnumerateArray().Where(x=>x.ValueKind==JsonValueKind.String).Select(x=>x.GetString()??"").Take(3).ToArray():Array.Empty<string>();}
            RestoreTrade(new TradeForm(Str(offer,"from"),"",Ids("get"),Ids("give"),0));
            _status.Text="Предложение открыто для изменения; исходящее предложение ещё не отправлено.";return;
        }
        _status.Text="Предложение больше недоступно.";
    }
    internal sealed record TradeForm(string Partner,string Desired,string[] Give,string[] Get,double Cash);
    private TradeForm CaptureTrade()=>new(Selected(_tradePartner),Selected(_tradeDesired),_tradeGive.ToArray(),_tradeGet.ToArray(),_tradeCash.Value);
    private void RestoreTrade(TradeForm? trade)
    {
        if(trade==null)return;
        Restore(_tradePartner,trade.Partner);if(_tradePartner.Selected>=0)_tradePartner.EmitSignal(OptionButton.SignalName.ItemSelected,(long)_tradePartner.Selected);
        Restore(_tradeDesired,trade.Desired);_tradeCash.Value=trade.Cash;
        string user=Str(_state,"userTeamId"),partner=Selected(_tradePartner);var players=Get(_state,"players");
        _tradeGive.Clear();_tradeGive.AddRange(trade.Give.Where(id=>Str(Get(players,id),"teamId")==user).Distinct().Take(3));
        _tradeGet.Clear();_tradeGet.AddRange(trade.Get.Where(id=>Str(Get(players,id),"teamId")==partner).Distinct().Take(3));
        _tradeShowSelection?.Invoke();
    }
    private LineEdit _contractSearch = null!;
    internal Control? ContractControl => _target;
    internal void SelectContract(string id) { _contractSearch.Text="";Restore(_target,id);if(_target.Selected>=0)_target.EmitSignal(OptionButton.SignalName.ItemSelected,(long)_target.Selected); }
    private SpinBox _salary = null!, _years = null!, _signing = null!, _bonusTarget = null!, _bonusAmount = null!;
    private CheckBox _nmc = null!, _twoWay = null!;
    private OptionButton _bonus = null!;
    private PanelContainer? _contractResultBox;
    private Label? _contractResultText;
    private Action? _contractBudgetRefresh;
    internal sealed record Bonus(string Kind,int Target,double Amount);
    private readonly List<Bonus> _bonuses=new();
    private Label _bonusSummary=null!;
    private void ShowBonuses() { if(_bonusSummary!=null)_bonusSummary.Text=_bonuses.Count==0?"Бонусы не добавлены.":"Добавлено: "+string.Join(" · ",_bonuses.Select(b=>$"{BonusLabel(b.Kind)}: цель {b.Target}, {b.Amount:0.##} млн"))+ $"\nВсего {_bonuses.Sum(b=>b.Amount):0.##} млн; максимум 50% оклада."; }
    private static string BonusLabel(string kind)=>kind switch {"goals"=>"голы","points"=>"очки","games"=>"матчи","wins"=>"победы","svpct"=>"% отражённых","shutouts"=>"сухие матчи","playoffs"=>"плей-офф","round2"=>"второй раунд","confFinal"=>"финал конференции","final"=>"финал","cup"=>"кубок",_=>kind};
    internal sealed record Form(string Target, double Salary, double Years, bool Nmc, bool TwoWay, double Signing, int Bonus, double BonusTarget, double BonusAmount,Bonus[] Bonuses,string CoachId,string CoachRole,double CoachSalary,double CoachYears,double CoachSigning,double[] CoachBonuses,TradeForm Trade);
    internal Form Capture() => new(Selected(_target),_salary.Value,_years.Value,_nmc.ButtonPressed,_twoWay.ButtonPressed,_signing.Value,_bonus.Selected,_bonusTarget.Value,_bonusAmount.Value,_bonuses.ToArray(),Selected(_coach),Selected(_coachRole),_coachSalary.Value,_coachYears.Value,_coachSigning.Value,_coachBonusAmounts.Select(x=>x.Value).ToArray(),CaptureTrade());
    internal void RestoreForm(Form? f) { if(f==null)return;Restore(_target,f.Target);if(_target.Selected>=0)_target.EmitSignal(OptionButton.SignalName.ItemSelected,(long)_target.Selected);_salary.Value=f.Salary;_years.Value=f.Years;_nmc.ButtonPressed=f.Nmc;_twoWay.ButtonPressed=f.TwoWay;_signing.Value=f.Signing;if(f.Bonus>=0&&f.Bonus<_bonus.ItemCount)_bonus.Select(f.Bonus);_bonusTarget.Value=f.BonusTarget;_bonusAmount.Value=f.BonusAmount;_bonuses.Clear();_bonuses.AddRange(f.Bonuses);ShowBonuses();Restore(_coach,f.CoachId);Restore(_coachRole,f.CoachRole);_coachSalary.Value=f.CoachSalary;_coachYears.Value=f.CoachYears;_coachSigning.Value=f.CoachSigning;for(int i=0;i<Math.Min(_coachBonusAmounts.Count,f.CoachBonuses.Length);i++)_coachBonusAmounts[i].Value=f.CoachBonuses[i];RestoreTrade(f.Trade); }
    public event Action<string, JsonObject>? ActionRequested;
    public event Action<string>? PlayerRequested;
    internal event Action<CareerSurfaceWindow>? SurfaceRequested;
    public string SelectedPlayer => Selected(_own);
    private static JsonElement Get(JsonElement obj, string key) => obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(key, out var v) ? v : default;
    private static string Str(JsonElement obj, string key) { var v = Get(obj,key); return v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : ""; }
    private static string Selected(OptionButton option) => option.Selected >= 0 ? option.GetItemMetadata(option.Selected).AsString() : "";
    private static OptionButton Picker(Control parent, string title)
    {
        parent.AddChild(Label(title,12,Muted));
        var p = new OptionButton { FitToLongestItem = false, ClipText = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0,36) }; parent.AddChild(p); return p;
    }
    private static void Add(OptionButton option, string name, string id) { option.AddItem(name); option.SetItemMetadata(option.ItemCount-1,id); }
    private static void Restore(OptionButton option, string id) { for (int i=0;i<option.ItemCount;i++) if(option.GetItemMetadata(i).AsString()==id) { option.Select(i); return; } }
    private void Send(string action, JsonObject? args = null) => ActionRequested?.Invoke(action,args ?? new JsonObject());
    private void AddAction(Control parent, string title, Action action, string? confirm = null, string? name = null)
    {
        var b=Button(title); if(name!=null)b.Name=name;
        if(parent is GridContainer){b.SizeFlagsHorizontal=SizeFlags.ExpandFill;b.ClipText=true;b.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;b.CustomMinimumSize=new Vector2(0,36);}
        parent.AddChild(b);
        if(confirm == null) b.Pressed += action;
        else { var dialog=new ConfirmationDialog { Title="Подтвердите действие", DialogText=confirm }; AddChild(dialog); dialog.Confirmed += action; b.Pressed += () => PopupSized(dialog,this); }
    }
    public CareerManagementPanel(JsonElement state) { _state=state; }
    public override void _Ready()
    {
        Name="CareerManagement"; SizeFlagsHorizontal=SizeFlags.ExpandFill; AddThemeConstantOverride("separation",10);
        AddChild(CareerChrome.ManagementSummary(_state));
        _status=Label("",13,Ice); _status.Name="ManagementStatus"; AddChild(_status);
        // Coaching.tsx: «Штаб и рынок» / «Подготовка и раздевалка» (ice when on); roles and farm moves get a third tab.
        _groupTitle=Label("",20,Text,true);_groupTitle.Name="ManagementPageTitle";_groupTitle.Visible=false;AddChild(_groupTitle);MoveChild(_groupTitle,0);
        _tabsRow=new HBoxContainer{Name="ManagementSections",SizeFlagsHorizontal=SizeFlags.ExpandFill};_tabsRow.AddThemeConstantOverride("separation",2);AddChild(_tabsRow);
        foreach(var (id,title) in new[]{("staff","Штаб и рынок"),("preparation","Подготовка и раздевалка"),("roster","Состав и роли")})
        {
            var b=Button(title);b.Name="ManageTab_"+id;b.CustomMinimumSize=new Vector2(0,38);b.SizeFlagsHorizontal=SizeFlags.ExpandFill;b.ClipText=true;b.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;_tabsRow.AddChild(b);_tabButtons[id]=b;string tab=id;
            b.Pressed+=()=>{_tab=tab;ShowGroup("manage");};
        }
        var players=Get(_state,"players"); var teams=Get(_state,"teams"); string user=Str(_state,"userTeamId"); var team=Get(teams,user);
        var ids=Get(team,"players");
        BuildRosterSection(players,ids);
        BuildPreparationSection(team);
        var contract=PanelBox(this,"Переговоры о контракте");contract.Name="ManageContracts";
        if(LegacyCapData.Read(_state) is { } negCap)
        {
            double? clubCapVal=LegacyCapData.ClubCap(_state);
            double? lCapVal=LegacyCapData.LeagueCap(_state);
            bool hasClubCap=clubCapVal is double;
            double shownCap=clubCapVal??negCap.Cap;
            double diff=shownCap-negCap.TotalPayroll;
            bool over=diff<0;
            double bud=Get(team,"budget").ValueKind==JsonValueKind.Number?Get(team,"budget").GetDouble():0;
            string extra=hasClubCap&&lCapVal is double lc&&lc>0&&Math.Abs(lc-shownCap)>=1?$" (потолок лиги: {CareerChrome.Money(lc)})":"";
            string debtTxt=over?(hasClubCap?$"ДОЛГ: −{CareerChrome.Money(-diff)}":$"Превышение: {CareerChrome.Money(-diff)}"):$"Свободно: {CareerChrome.Money(Math.Max(0,diff))}";
            contract.AddChild(Label($"Бюджет клуба: {CareerChrome.Money(bud)} · {(hasClubCap?"Бюджет на игроков":"ФОТ / потолок лиги")}: {CareerChrome.Money(negCap.TotalPayroll)} / {CareerChrome.Money(shownCap)}{extra} · {debtTxt}",11,over?Accent:Good));
        }
        contract.AddChild(Label("Выберите своего игрока или свободного агента. Отказ может изменить интерес и число попыток; результат сохраняется.",12,Muted));
        var search=_contractSearch=new LineEdit{PlaceholderText="Поиск по имени игрока",ClearButtonEnabled=true,CustomMinimumSize=new Vector2(0,36),SizeFlagsHorizontal=SizeFlags.ExpandFill};contract.AddChild(search);
        _target=Picker(contract,"Игрок для предложения"); _target.Name="ContractPlayer";var contractInfo=Label("",12,Ice);contract.AddChild(contractInfo);
        var choices=new List<(string Name,string Id)>();
        if(ids.ValueKind==JsonValueKind.Array) foreach(var id in ids.EnumerateArray()) { if(id.ValueKind!=JsonValueKind.String)continue; string k=id.GetString()??""; choices.Add((Str(Get(players,k),"name")+" · клуб",k)); }
        var free=Get(_state,"freeAgents"); if(free.ValueKind==JsonValueKind.Array) foreach(var id in free.EnumerateArray()) { if(id.ValueKind!=JsonValueKind.String)continue; string k=id.GetString()??""; var p=Get(players,k); if(p.ValueKind==JsonValueKind.Object)choices.Add((Str(p,"name")+" · свободный агент",k)); }
        void ShowContractInfo(){var p=Get(players,Selected(_target));var c=Get(p,"contract");string Value(JsonElement x,string key)=>Get(x,key).ValueKind==JsonValueKind.Number?Get(x,key).ToString():"—";string rating="рейтинг —";if(Get(p,"overall").ValueKind==JsonValueKind.Number&&Get(p,"overall").TryGetInt32(out int overall)){var raw=Get(Get(Get(_state,"scouting"),"knowledge"),Selected(_target));double k=raw.ValueKind==JsonValueKind.Number?raw.GetDouble():0;var level=Get(Get(team,"facilities"),"scouting");double n=level.ValueKind==JsonValueKind.Number?level.GetDouble():1;var estimate=CareerScouting.Overall(Selected(_target),Str(Get(_state,"league"),"season"),overall,k,n,Str(p,"teamId")==user);rating=$"рейтинг {estimate.Value}"+(estimate.Exact?"":$" ± {estimate.Error}")+$" · изучен {(int)Math.Floor(estimate.Knowledge+0.5)}%";}contractInfo.Text=$"{Str(p,"name")} · {Str(p,"position")} · возраст {Value(p,"age")} · {rating}\nТекущий оклад: {Value(c,"salary")} ₽ · лет: {Value(c,"years")}";_contractBudgetRefresh?.Invoke();}
        void FilterContracts(string query){string selected=Selected(_target);_target.Clear();foreach(var (name,id) in choices)if(query.Length==0||name.Contains(query,StringComparison.OrdinalIgnoreCase))Add(_target,name,id);Restore(_target,selected);ShowContractInfo();_scoutRefresh?.Invoke();}
        _target.ItemSelected+=_=>{ShowContractInfo();_scoutRefresh?.Invoke();};search.TextChanged+=v=>FilterContracts(v.Trim());FilterContracts("");
        contract.AddChild(Label("Оклад за сезон, млн",12,Muted)); var salary=_salary=new SpinBox { Name="ContractSalary", MinValue=0.1, MaxValue=1000, Step=0.1, Value=30, SizeFlagsHorizontal=SizeFlags.ExpandFill }; contract.AddChild(salary);
        var salQuick=new GridContainer{Columns=3,SizeFlagsHorizontal=SizeFlags.ExpandFill};salQuick.AddThemeConstantOverride("h_separation",6);contract.AddChild(salQuick);
        AddAction(salQuick,"−5 млн",()=>{salary.Value=Math.Max(0.1,salary.Value-5);});
        AddAction(salQuick,"+5 млн",()=>{salary.Value=Math.Min(1000,salary.Value+5);});
        AddAction(salQuick,"Текущий",()=>{var cur=Get(Get(players,Selected(_target)),"contract");if(Get(cur,"salary").ValueKind==JsonValueKind.Number)salary.Value=Math.Clamp(Get(cur,"salary").GetDouble()/1e6,0.1,1000);});
        contract.AddChild(Label("Срок, лет",12,Muted)); var years=_years=new SpinBox { MinValue=1, MaxValue=5, Step=1, Value=2, SizeFlagsHorizontal=SizeFlags.ExpandFill }; contract.AddChild(years);
        var nmc=_nmc=new CheckBox { Text="Запрет обмена" }; contract.AddChild(nmc); var twoWay=_twoWay=new CheckBox { Text="Двусторонний контракт" }; contract.AddChild(twoWay);
        contract.AddChild(Label("Подъёмные, млн",12,Muted));var signing=_signing=new SpinBox{MinValue=0,MaxValue=1000,Step=0.1,SizeFlagsHorizontal=SizeFlags.ExpandFill};contract.AddChild(signing);
        var bonus=_bonus=Picker(contract,"Бонус за достижение (по желанию)");bonus.Name="ContractBonusKind";foreach(var (name,key) in new[]{("Без бонуса",""),("Голы","goals"),("Очки","points"),("Матчи","games"),("Победы вратаря","wins"),("Процент отражённых × 1000","svpct"),("Сухие матчи","shutouts"),("Плей-офф","playoffs"),("Второй раунд","round2"),("Финал конференции","confFinal"),("Финал Кубка","final"),("Кубок","cup")})Add(bonus,name,key);
        contract.AddChild(Label("Цель бонуса (для командных достижений — 0)",12,Muted));var target=_bonusTarget=new SpinBox{Name="ContractBonusTarget",MinValue=0,MaxValue=1000,Step=1,SizeFlagsHorizontal=SizeFlags.ExpandFill};contract.AddChild(target);
        contract.AddChild(Label("Сумма бонуса, млн",12,Muted));var bonusAmount=_bonusAmount=new SpinBox{Name="ContractBonusAmount",MinValue=0,MaxValue=1000,Step=0.1,SizeFlagsHorizontal=SizeFlags.ExpandFill};contract.AddChild(bonusAmount);
        _bonusSummary=Label("Бонусы не добавлены.",12,Ice);_bonusSummary.Name="ContractBonusSummary";contract.AddChild(_bonusSummary);
        var bonusActions=new GridContainer{Columns=3,SizeFlagsHorizontal=SizeFlags.ExpandFill};bonusActions.AddThemeConstantOverride("h_separation",6);bonusActions.AddThemeConstantOverride("v_separation",6);contract.AddChild(bonusActions);
        AddAction(bonusActions,"Добавить",()=>{string key=Selected(bonus);if(key.Length==0||bonusAmount.Value<=0){_bonusSummary.Text="Выберите вид и положительную сумму бонуса.";return;}_bonuses.RemoveAll(b=>b.Kind==key);_bonuses.Add(new Bonus(key,(int)target.Value,bonusAmount.Value));ShowBonuses();},null,"ContractBonusAdd");
        AddAction(bonusActions,"Удалить",()=>{_bonuses.RemoveAll(b=>b.Kind==Selected(bonus));ShowBonuses();});
        AddAction(bonusActions,"Очистить",()=>{_bonuses.Clear();ShowBonuses();});
        contract.AddChild(Label("Можно добавлять несколько достижений. Суммарный бонус и подъёмные ограничены 50% оклада каждый.",12,Muted));
        var budgetPreview=Label("",12,Ice);budgetPreview.Name="ContractBudgetPreview";contract.AddChild(budgetPreview);
        void RefreshContractBudget()
        {
            var curCap=LegacyCapData.Read(_state); if(curCap==null){budgetPreview.Text="";return;}
            double? clubCapRaw=LegacyCapData.ClubCap(_state);
            bool hasClub=clubCapRaw is double;
            double shownCap=clubCapRaw??curCap.Cap;
            double? lCapRaw=LegacyCapData.LeagueCap(_state);
            double hard=lCapRaw is double lc && lc>0 ? lc : curCap.Cap;
            double bud=Get(team,"budget").ValueKind==JsonValueKind.Number?Get(team,"budget").GetDouble():0;
            var pl=Get(players,Selected(_target)); var pc=Get(pl,"contract");
            bool isOwn=Str(pl,"teamId")==user;
            int cy=Get(pc,"years").ValueKind==JsonValueKind.Number?Get(pc,"years").GetInt32():0;
            double cs=Get(pc,"salary").ValueKind==JsonValueKind.Number?Get(pc,"salary").GetDouble():0;
            string phase = Str(_state, "phase");
            double offerSal=salary.Value*1e6, signBon=signing.Value*1e6;
            if(isOwn && cy>=2)
            {
                double delta=offerSal-cs;
                string sign=delta>=0?"+":"−";
                budgetPreview.Text=$"Пересмотр контракта ({cy} г., {CareerChrome.Money(cs)}/год) · при {CareerChrome.Money(offerSal)} разница к ФОТ: {sign}{CareerChrome.Money(Math.Abs(delta))}";
                budgetPreview.AddThemeColorOverride("font_color",Ice);
                return;
            }
            if(isOwn && cy==1)
            {
                double delta=offerSal-cs;
                string sign=delta>=0?"+":"−";
                budgetPreview.Text=$"Продление: {CareerChrome.Money(cs)} → {CareerChrome.Money(offerSal)}/год ({sign}{CareerChrome.Money(Math.Abs(delta))} к ФОТ) · текущий ФОТ: {CareerChrome.Money(curCap.TotalPayroll)} / {CareerChrome.Money(shownCap)}";
                budgetPreview.AddThemeColorOverride("font_color",Ice);
                return;
            }
            double replacing=(isOwn && cy==0 && phase!="offseason")?cs:0;
            double afterPay=curCap.TotalPayroll + offerSal - replacing;
            string deltaNote=replacing>0?$" (изменение {(offerSal-replacing>=0?"+":"−")}{CareerChrome.Money(Math.Abs(offerSal-replacing))})":"";
            string labelCap=hasClub?"бюджет на игроков":"потолок лиги";
            if(hard>0 && afterPay>hard)
            {
                budgetPreview.Text=$"После подписания ФОТ: {CareerChrome.Money(afterPay)}{deltaNote} > потолка лиги ({CareerChrome.Money(hard)}) — будет отказ!";
                budgetPreview.AddThemeColorOverride("font_color",Accent);
            }
            else if(hasClub && afterPay>shownCap)
            {
                budgetPreview.Text=$"После подписания ФОТ: {CareerChrome.Money(afterPay)}{deltaNote} / {CareerChrome.Money(shownCap)} ({labelCap}) — ДОЛГ: −{CareerChrome.Money(afterPay-shownCap)}";
                budgetPreview.AddThemeColorOverride("font_color",Accent);
            }
            else if(!hasClub && bud < offerSal + signBon)
            {
                budgetPreview.Text=$"Внимание: не хватает общего бюджета клуба ({CareerChrome.Money(bud)} < {CareerChrome.Money(offerSal+signBon)}) — будет отказ!";
                budgetPreview.AddThemeColorOverride("font_color",Accent);
            }
            else
            {
                double leftSpace=Math.Max(0,shownCap-afterPay);
                budgetPreview.Text=$"После подписания ФОТ: {CareerChrome.Money(afterPay)}{deltaNote} / {CareerChrome.Money(shownCap)} ({labelCap}) · свободно {CareerChrome.Money(leftSpace)}";
                budgetPreview.AddThemeColorOverride("font_color",Good);
            }
        }
        _contractBudgetRefresh=RefreshContractBudget;
        salary.ValueChanged+=_=>RefreshContractBudget();
        signing.ValueChanged+=_=>RefreshContractBudget();
        RefreshContractBudget();
        _contractResultBox=new PanelContainer{Name="ContractResultBanner",SizeFlagsHorizontal=SizeFlags.ExpandFill,Visible=false};
        _contractResultText=Label("",12,Text);_contractResultText.AutowrapMode=TextServer.AutowrapMode.WordSmart;_contractResultBox.AddChild(_contractResultText);contract.AddChild(_contractResultBox);
        bool IsOwnNonExpired(string pid)
        {
            var pl=Get(players,pid);
            if(Str(pl,"teamId")!=user)return false;
            var pc=Get(pl,"contract");
            return Get(pc,"years").ValueKind==JsonValueKind.Number && Get(pc,"years").GetInt32()>0;
        }
        void SendContractOffer(string pid,double offerSalMln,int offerYears,bool offerNmc,bool offerTwoWay,double offerSigningMln,IReadOnlyList<Bonus> offerBonuses)
        {
            var bonuses=new JsonArray();
            foreach(var b in offerBonuses)bonuses.Add(new JsonObject{["kind"]=b.Kind,["target"]=b.Target,["amount"]=b.Amount*1000000});
            var payload=new JsonObject
            {
                ["id"]=pid,
                ["salary"]=offerSalMln*1000000,
                ["years"]=offerYears,
                ["nmc"]=offerNmc,
                ["twoWay"]=offerTwoWay,
                ["signing"]=offerSigningMln*1000000,
                ["bonuses"]=bonuses,
            };
            if(IsOwnNonExpired(pid))payload["rewrite"]=true;
            Send("contract",payload);
        }
        AddAction(contract,"Отправить предложение",()=>SendContractOffer(Selected(_target),salary.Value,(int)years.Value,nmc.ButtonPressed,twoWay.ButtonPressed,signing.Value,_bonuses),"Отправить предложение выбранному игроку?","ManageContract");
        if(contract.FindChild("ManageContract",true,false) is Godot.Button sendDeal)MakePrimary(sendDeal,Accent);
        var pitch=Picker(contract,"Заинтересовать игрока"); foreach(var (name,id) in new[]{("Обещать ведущую роль","role"),("Амбиции","ambition"),("Тренер","coach"),("Развитие","development"),("Переезд · 2 млн","relocation")})Add(pitch,name,id);
        AddAction(contract,"Обсудить проект",()=>Send("pitch",new JsonObject{["id"]=Selected(_target),["pitch"]=Selected(pitch)}),"Ведущая роль создаёт обязательство, а помощь с переездом стоит 2 млн. Применить выбранный аргумент?");
        void OpenNegotiationModal(string pid)
        {
            SelectContract(pid);
            var pl=Get(players,pid);
            if(pl.ValueKind!=JsonValueKind.Object)return;
            var pc=Get(pl,"contract");
            bool isOwn=Str(pl,"teamId")==user;
            int curYears=Get(pc,"years").ValueKind==JsonValueKind.Number?Get(pc,"years").GetInt32():0;
            double curSal=Get(pc,"salary").ValueKind==JsonValueKind.Number?Get(pc,"salary").GetDouble():0;
            bool isRewrite=isOwn && curYears>0;
            string pName=Str(pl,"name"),pPos=Str(pl,"position");
            int pAge=Get(pl,"age").ValueKind==JsonValueKind.Number?Get(pl,"age").GetInt32():0;
            string badge=isRewrite?(curYears==1?"Продление / пересмотр":"Пересмотр контракта"):isOwn?"Новый контракт":"Свободный агент";
            var modal=new ActionModal($"Переговоры · {pName}",$"{pPos} · {pAge} лет · {badge}");
            modal.Name="NegotiationModal";
            // Player snapshot header card
            var snap=new PanelContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};
            snap.AddThemeStyleboxOverride("panel",UiTheme.Flat(UiTheme.IsLight?UiTheme.Bg:new Color(1,1,1,.045f),10,12,10,UiTheme.Line,1));
            var snapCol=new VBoxContainer();snapCol.AddThemeConstantOverride("separation",3);snap.AddChild(snapCol);
            string ovrStr="—";
            if(Get(pl,"overall").ValueKind==JsonValueKind.Number&&Get(pl,"overall").TryGetInt32(out int ovrVal))
            {
                var raw=Get(Get(Get(_state,"scouting"),"knowledge"),pid);double kv=raw.ValueKind==JsonValueKind.Number?raw.GetDouble():0;
                var lvl=Get(Get(team,"facilities"),"scouting");double nl=lvl.ValueKind==JsonValueKind.Number?lvl.GetDouble():1;
                var est=CareerScouting.Overall(pid,Str(Get(_state,"league"),"season"),ovrVal,kv,nl,isOwn);
                ovrStr=est.Exact?$"{est.Value}":$"{est.Value}±{est.Error}";
            }
            snapCol.AddChild(Label($"Рейтинг: {ovrStr} · Текущий контракт: {(curSal>0?CareerChrome.Money(curSal)+"/год":"нет")} · Лет: {curYears}",12,Ice,true));
            if(LegacyCapData.Read(_state) is { } mcCap)
            {
                double? clubCapVal=LegacyCapData.ClubCap(_state);
                double shownCap=clubCapVal??mcCap.Cap;
                double freeCap=shownCap-mcCap.TotalPayroll;
                snapCol.AddChild(Label($"ФОТ: {CareerChrome.Money(mcCap.TotalPayroll)} / {CareerChrome.Money(shownCap)} · {(freeCap>=0?"свободно ":"долг −")}{CareerChrome.Money(Math.Abs(freeCap))}",11,freeCap>=0?Good:Accent));
            }
            modal.Body.AddChild(snap);
            // Offer controls inside the popup modal
            double initSal=curSal>0?Math.Clamp(curSal/1e6,0.1,1000):salary.Value;
            modal.Body.AddChild(Label("Оклад за сезон, млн",12,Muted));
            var mSal=new SpinBox{Name="ModalContractSalary",MinValue=0.1,MaxValue=1000,Step=0.1,Value=initSal,SizeFlagsHorizontal=SizeFlags.ExpandFill};
            modal.Body.AddChild(mSal);
            var mSalQuick=new GridContainer{Columns=3,SizeFlagsHorizontal=SizeFlags.ExpandFill};mSalQuick.AddThemeConstantOverride("h_separation",6);modal.Body.AddChild(mSalQuick);
            var bm=Button("−5 млн");bm.SizeFlagsHorizontal=SizeFlags.ExpandFill;bm.ClipText=true;bm.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;bm.Pressed+=()=>mSal.Value=Math.Max(0.1,mSal.Value-5);mSalQuick.AddChild(bm);
            var bp=Button("+5 млн");bp.SizeFlagsHorizontal=SizeFlags.ExpandFill;bp.ClipText=true;bp.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;bp.Pressed+=()=>mSal.Value=Math.Min(1000,mSal.Value+5);mSalQuick.AddChild(bp);
            var bc=Button("Текущий");bc.SizeFlagsHorizontal=SizeFlags.ExpandFill;bc.ClipText=true;bc.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;bc.Disabled=curSal<=0;bc.Pressed+=()=>mSal.Value=Math.Clamp(curSal/1e6,0.1,1000);mSalQuick.AddChild(bc);
            modal.Body.AddChild(Label("Срок, лет",12,Muted));
            var mYears=new SpinBox{Name="ModalContractYears",MinValue=1,MaxValue=5,Step=1,Value=Math.Clamp(curYears>0?curYears:2,1,5),SizeFlagsHorizontal=SizeFlags.ExpandFill};
            modal.Body.AddChild(mYears);
            modal.Body.AddChild(Label("Подъёмные, млн",12,Muted));
            var mSign=new SpinBox{Name="ModalContractSigning",MinValue=0,MaxValue=1000,Step=0.1,Value=0,SizeFlagsHorizontal=SizeFlags.ExpandFill};
            modal.Body.AddChild(mSign);
            var mFlags=new HFlowContainer();mFlags.AddThemeConstantOverride("h_separation",12);modal.Body.AddChild(mFlags);
            var mNmc=new CheckBox{Text="Запрет обмена",ButtonPressed=Get(pc,"nmc").ValueKind==JsonValueKind.True};mFlags.AddChild(mNmc);
            var mTwoWay=new CheckBox{Text="Двусторонний",ButtonPressed=Get(pc,"twoWay").ValueKind==JsonValueKind.True};mFlags.AddChild(mTwoWay);
            // Live cap-impact line
            var mCapPreview=Label("",12,Ice);modal.Body.AddChild(mCapPreview);
            void UpdateModalPreview()
            {
                if(LegacyCapData.Read(_state) is not { } capNow){mCapPreview.Text="";return;}
                double? cCap=LegacyCapData.ClubCap(_state);
                double capLim=cCap??capNow.Cap;
                double replacing=isOwn?curSal:0;
                double nextSal=mSal.Value*1e6;
                double delta=nextSal-replacing;
                double after=capNow.TotalPayroll+delta;
                string sign=delta>=0?"+":"−";
                double left=capLim-after;
                mCapPreview.Text=$"Изменение к ФОТ: {sign}{CareerChrome.Money(Math.Abs(delta))} · после: {CareerChrome.Money(after)} / {CareerChrome.Money(capLim)} ({(left>=0?"свободно ":"превышение ")}{CareerChrome.Money(Math.Abs(left))})";
                mCapPreview.AddThemeColorOverride("font_color",left>=0?Good:Accent);
            }
            mSal.ValueChanged+=_=>UpdateModalPreview();
            mSign.ValueChanged+=_=>UpdateModalPreview();
            UpdateModalPreview();
            // Optional bonus quick adder
            var mBonusList=new List<Bonus>(_bonuses);
            var mBonusHead=Label(mBonusList.Count==0?"Бонусы: нет":$"Бонусы: {mBonusList.Count}",11,Muted);modal.Body.AddChild(mBonusHead);
            var mBonusRow=new HFlowContainer();mBonusRow.AddThemeConstantOverride("h_separation",6);mBonusRow.AddThemeConstantOverride("v_separation",4);modal.Body.AddChild(mBonusRow);
            var mBonusKind=new OptionButton{CustomMinimumSize=new Vector2(150,34)};
            foreach(var (nm,ky) in new[]{("Без бонуса",""),("Голы","goals"),("Очки","points"),("Матчи","games"),("Победы","wins"),("Плей-офф","playoffs"),("Кубок","cup")})Add(mBonusKind,nm,ky);
            mBonusRow.AddChild(mBonusKind);
            var mBonusTgt=new SpinBox{MinValue=0,MaxValue=200,Step=1,Prefix="Цель: ",CustomMinimumSize=new Vector2(96,34)};mBonusRow.AddChild(mBonusTgt);
            var mBonusAmt=new SpinBox{MinValue=0,MaxValue=500,Step=0.1,Suffix=" млн",CustomMinimumSize=new Vector2(104,34)};mBonusRow.AddChild(mBonusAmt);
            var mBonusAdd=Button("+ Бонус");mBonusAdd.Pressed+=()=>{string k=Selected(mBonusKind);if(k.Length==0||mBonusAmt.Value<=0)return;mBonusList.RemoveAll(b=>b.Kind==k);mBonusList.Add(new Bonus(k,(int)mBonusTgt.Value,mBonusAmt.Value));mBonusHead.Text="Бонусы: "+string.Join(", ",mBonusList.Select(b=>$"{b.Kind} {b.Amount:0.#}м"));};mBonusRow.AddChild(mBonusAdd);
            var mBonusClr=Button("Сброс");mBonusClr.Pressed+=()=>{mBonusList.Clear();mBonusHead.Text="Бонусы: нет";};mBonusRow.AddChild(mBonusClr);
            // Pitch section right inside the modal
            modal.Body.AddChild(new HSeparator());
            var mPitchRow=new HBoxContainer();mPitchRow.AddThemeConstantOverride("separation",8);modal.Body.AddChild(mPitchRow);
            var mPitch=new OptionButton{SizeFlagsHorizontal=SizeFlags.ExpandFill,CustomMinimumSize=new Vector2(0,36)};
            foreach(var (nm,id2) in new[]{("Ведущая роль","role"),("Амбиции","ambition"),("Тренер","coach"),("Развитие","development"),("Переезд · 2 млн","relocation")})Add(mPitch,nm,id2);
            mPitchRow.AddChild(mPitch);
            var mPitchBtn=Button("Аргумент");mPitchBtn.Pressed+=()=>{modal.Close();Send("pitch",new JsonObject{["id"]=pid,["pitch"]=Selected(mPitch)});};mPitchRow.AddChild(mPitchBtn);
            // Footer actions
            var mOffer=Button("Предложить контракт");mOffer.Name="ModalContractOffer";MakePrimary(mOffer,Accent);
            mOffer.Pressed+=()=>{
                salary.Value=mSal.Value;
                years.Value=mYears.Value;
                signing.Value=mSign.Value;
                nmc.ButtonPressed=mNmc.ButtonPressed;
                twoWay.ButtonPressed=mTwoWay.ButtonPressed;
                _bonuses.Clear();_bonuses.AddRange(mBonusList);ShowBonuses();
                modal.Close();
                SendContractOffer(pid,mSal.Value,(int)mYears.Value,mNmc.ButtonPressed,mTwoWay.ButtonPressed,mSign.Value,mBonusList);
            };
            modal.Footer.AddChild(mOffer);
            if(isOwn)
            {
                var mRelease=Button("Расторгнуть");mRelease.Name="ModalContractRelease";
                mRelease.Pressed+=()=>{
                    modal.Close();
                    ActionModal.Confirm(this,$"Расторгнуть контракт · {pName}",
                        "Расторгнуть контракт по регламенту КХЛ (ст. 47)?\n\nОдносторонний: 25% остатка до 1 дек. / в межсезонье, 50% после 1 дек., +20% будущих сезонов и 20% в потолок текущего сезона.\nДвусторонний: 0% в межсезонье, 25% в сезоне.",
                        "Расторгнуть",()=>Send("release",new JsonObject{["id"]=pid}),danger:true);
                };
                modal.Footer.AddChild(mRelease);
            }
            var mClose=Button("Закрыть");mClose.Pressed+=modal.Close;modal.Footer.AddChild(mClose);
            modal.ShowOn(this);
        }
        // Clicking «Переговоры» on any player row opens the sleek themed negotiation popup modal.
        void Negotiate(string id){OpenNegotiationModal(id);}
        var marketList=PanelBox(this,"Рынок свободных агентов (НСА и ОСА)");marketList.Name="MarketList";CareerPlayerList.BuildMarket(marketList,_state,Negotiate);
        var contractsList=PanelBox(this,"Контракты · "+Str(team,"name"));contractsList.Name="ContractsList";CareerPlayerList.BuildContracts(contractsList,_state,Negotiate);
        if(contract.GetParent() is Control contractCard){int at=contractCard.GetIndex();if(marketList.GetParent() is Control mc)MoveChild(mc,at);if(contractsList.GetParent() is Control cc)MoveChild(cc,at+1);}
        var trade=PanelBox(this,"Обмен и денежные сделки");trade.Name="TradeDesk";
        if(LegacyCapData.Read(_state) is { } trCap)
        {
            double? clubCapVal=LegacyCapData.ClubCap(_state);
            double? lCapVal=LegacyCapData.LeagueCap(_state);
            bool hasClubCap=clubCapVal is double;
            double shownCap=clubCapVal??trCap.Cap;
            double diff=shownCap-trCap.TotalPayroll;
            bool over=diff<0;
            double bud=Get(team,"budget").ValueKind==JsonValueKind.Number?Get(team,"budget").GetDouble():0;
            string extra=hasClubCap&&lCapVal is double lc&&lc>0&&Math.Abs(lc-shownCap)>=1?$" (потолок лиги: {CareerChrome.Money(lc)})":"";
            string debtTxt=over?(hasClubCap?$"ДОЛГ: −{CareerChrome.Money(-diff)}":$"Превышение: {CareerChrome.Money(-diff)}"):$"Свободно: {CareerChrome.Money(Math.Max(0,diff))}";
            trade.AddChild(Label($"Бюджет клуба: {CareerChrome.Money(bud)} · {(hasClubCap?"Бюджет на игроков":"ФОТ / потолок лиги")}: {CareerChrome.Money(trCap.TotalPayroll)} / {CareerChrome.Money(shownCap)}{extra} · {debtTxt}",11,over?Accent:Good));
        }
        trade.AddChild(Label("Выберите игрока в списке и нажмите кнопку, чтобы добавить или убрать его. До трёх игроков с каждой стороны; положительная сумма — платит ваш клуб, отрицательная — партнёр.",12,Muted));
        var partner=_tradePartner=Picker(trade,"Клуб-партнёр");partner.Name="TradePartner";
        var order=Get(_state,"teamOrder"); if(order.ValueKind==JsonValueKind.Array) foreach(var entry in order.EnumerateArray()) { if(entry.ValueKind!=JsonValueKind.String)continue; string id=entry.GetString()??""; if(id!=user)Add(partner,Str(Get(teams,id),"name"),id); }
        var desired=_tradeDesired=Picker(trade,"Игрок партнёра");desired.Name="TradeDesired";
        void UpdatePartner()
        {
            desired.Clear(); var other=Get(Get(teams,Selected(partner)),"players");
            var scoutFacLocal=Get(Get(team,"facilities"),"scouting"); double scoutLvlLocal=scoutFacLocal.ValueKind==JsonValueKind.Number?scoutFacLocal.GetDouble():1;
            var knowLocal=Get(Get(_state,"scouting"),"knowledge"); string seasonLocal=Str(Get(_state,"league"),"season");
            if(other.ValueKind==JsonValueKind.Array) foreach(var entry in other.EnumerateArray())
            {
                if(entry.ValueKind!=JsonValueKind.String)continue; string id=entry.GetString()??""; var pl=Get(players,id);
                string pos=Str(pl,"position"); int age=Get(pl,"age").ValueKind==JsonValueKind.Number?Get(pl,"age").GetInt32():0;
                double sal=Get(Get(pl,"contract"),"salary").ValueKind==JsonValueKind.Number?Get(Get(pl,"contract"),"salary").GetDouble()/1e6:0;
                double rk=Get(knowLocal,id).ValueKind==JsonValueKind.Number?Get(knowLocal,id).GetDouble():0;
                string ovrTxt=""; if(Get(pl,"overall").ValueKind==JsonValueKind.Number&&Get(pl,"overall").TryGetInt32(out int ovv)){var est=CareerScouting.Overall(id,seasonLocal,ovv,rk,scoutLvlLocal,false);ovrTxt=est.Exact?$" · OVR {est.Value}":$" · OVR {est.Value}±{est.Error}";}
                string ageTxt=age>0?$" · {age}л":""; string salTxt=sal>0?$" · {sal:0.##}м":"";
                Add(desired,$"{Str(pl,"name")} · {pos}{ageTxt}{ovrTxt}{salTxt}",id);
            }
        }
        partner.ItemSelected += _ => UpdatePartner(); UpdatePartner();
        var tradePlayerInfo=Label("",12,Ice);tradePlayerInfo.Name="TradePlayerScouting";trade.AddChild(tradePlayerInfo);
        var giving=_tradeGive;var getting=_tradeGet;var selection=Label("Пока никто не выбран.",12,Ice);selection.Name="TradeSelection";trade.AddChild(selection);
        void ShowSelection(){selection.Text="Отдаём: "+(giving.Count==0?"—":string.Join(", ",giving.Select(id=>Str(Get(players,id),"name"))))+"\nПолучаем: "+(getting.Count==0?"—":string.Join(", ",getting.Select(id=>Str(Get(players,id),"name"))));_tradeRefresh?.Invoke();}
        _tradeShowSelection=ShowSelection;
        var pickTrade=new GridContainer{Columns=3,SizeFlagsHorizontal=SizeFlags.ExpandFill};pickTrade.AddThemeConstantOverride("h_separation",6);pickTrade.AddThemeConstantOverride("v_separation",6);trade.AddChild(pickTrade);
        void Toggle(List<string> list,string id){if(id.Length==0)return;if(list.Contains(id))list.Remove(id);else if(list.Count<3)list.Add(id);else _status.Text="Не больше трёх игроков с каждой стороны.";ShowSelection();}
        AddAction(pickTrade,"± Своего",()=>Toggle(giving,Selected(_own)),null,"TradeToggleOwn");
        AddAction(pickTrade,"± Партнёра",()=>Toggle(getting,Selected(desired)),null,"TradeToggleOther");
        AddAction(pickTrade,"Очистить",()=>{giving.Clear();getting.Clear();ShowSelection();},null,"TradeClear");
        trade.AddChild(Label("Доплата вашего клуба, млн (отрицательная — в вашу пользу)",12,Muted));var cash=_tradeCash=new SpinBox{Name="TradeCash",MinValue=-200,MaxValue=200,Step=0.1,Value=0,SizeFlagsHorizontal=SizeFlags.ExpandFill};trade.AddChild(cash);
        var tradeDetails=Label("",12,Ice);tradeDetails.Name="TradeDetails";trade.AddChild(tradeDetails);
        var tradeWindows=Label("",12,Muted);tradeWindows.Name="TradeWindows";trade.AddChild(tradeWindows);
        var verdict=Label("Выберите игроков, чтобы оценить предложение.",12,Muted);verdict.Name="TradeVerdict";
        var verdictBox=new PanelContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};var vs=UiTheme.Flat(new Color(1,1,1,.035f),3,10,8,Ice,0);vs.BorderWidthLeft=3;verdictBox.AddThemeStyleboxOverride("panel",vs);verdictBox.AddChild(verdict);trade.AddChild(verdictBox);
        var propose=Button("Предложить сделку");propose.Name="TradePropose";MakePrimary(propose,Accent);propose.Disabled=true;trade.AddChild(propose);
        string script=Godot.FileAccess.GetFileAsString("res://assets/runtime/trade-preview.js"),stateText=_state.GetRawText();
        JsonObject Offer(){var a=new JsonArray();var b=new JsonArray();foreach(string id in giving)a.Add(id);foreach(string id in getting)b.Add(id);return new JsonObject{["partner"]=Selected(partner),["give"]=a,["get"]=b,["cash"]=cash.Value*1000000};}
        void RefreshVerdict()
        {
            if(!IsVisibleInTree())return;int request=Interlocked.Increment(ref _tradeRequest);string offer=Offer().ToJsonString();verdict.Text="Оценка предложения…";verdict.RemoveMeta("verdict");propose.Disabled=true;
            _=Task.Run(async ()=>{
                await Task.Delay(250);await _tradeGate.WaitAsync();JsonObject? result=null,details=null;string? error=null;
                try{if(request!=Volatile.Read(ref _tradeRequest))return;await JsThread.Run(()=>{_tradeEngine??=new CareerTradePreview(script);result=_tradeEngine.Evaluate(stateText,offer);details=_tradeEngine.Details(stateText,offer);});}catch(Exception e){_tradeEngine=null;error=e.Message;}finally{_tradeGate.Release();}
                Callable.From(()=>{
                    if(!GodotObject.IsInstanceValid(this)||request!=Volatile.Read(ref _tradeRequest))return;
                    if(error!=null||result==null||details==null){verdict.Text="Не удалось оценить предложение: "+error;tradeDetails.Text="";tradeWindows.Text="";propose.Disabled=true;return;}
                    double Number(string key)=>details[key]?.GetValue<double>()??0;bool Flag(string key)=>details[key]?.GetValue<bool>()??false;
                    string limit=details["foreignLimit"]==null?"без лимита":details["foreignLimit"]!.GetValue<int>().ToString();
                    tradeDetails.Text=$"{details["window"]?["text"]?.GetValue<string>()}\nФОТ: {Number("beforePayroll")/1e6:0.##} → {Number("afterPayroll")/1e6:0.##} млн / потолок {Number("cap")/1e6:0.##} млн"+(Flag("capBlocked")?" · ПРЕВЫШЕНИЕ":Flag("salaryDump")?" · разгрузка ФОТ":"")+$"\nЛегионеры: {Number("beforeForeign"):0} → {Number("afterForeign"):0} / {limit}"+(Flag("foreignBlocked")?" · ПРЕВЫШЕНИЕ":"")+$"\nОценка ценности: отдаём {Number("giveValue"):0.0}, получаем {Number("getValue"):0.0} (чужие игроки — по данным скаутов)\nБюджет: наш {Number("userBudget")/1e6:0.##} млн · партнёра {Number("partnerBudget")/1e6:0.##} млн";
                    var windows=details["windows"] as JsonArray;tradeWindows.Text=windows==null?"":"Окна обменов:\n"+string.Join("\n",windows.Select(w=>{string status=w?["status"]?.GetValue<string>() switch {"active"=>"сейчас","past"=>"прошло",_=>"впереди"};int first=w?["startDay"]?.GetValue<int>()??0,last=w?["endDay"]?.GetValue<int>()??0;return $"• {w?["title"]?.GetValue<string>()} · {status} · дни {first+1}–{last+1}";}));
                    string state=result["status"]?.GetValue<string>()??"",reason=result["reason"]?.GetValue<string>()??"";
                    string title=state switch {"yes"=>"СОГЛАСЯТСЯ","close"=>"ПОЧТИ","no"=>"ОТКАЖУТ","blocked"=>"ОБМЕН НЕДОСТУПЕН",_=>"СОБЕРИТЕ СДЕЛКУ"};
                    verdict.Text=title+" · "+reason;propose.Disabled=state is not ("yes" or "close" or "no") || Flag("capBlocked") || Flag("foreignBlocked");verdict.SetMeta("verdict",state);
                }).CallDeferred();
            });
        }
        _tradeRefresh=RefreshVerdict;partner.ItemSelected+=_=>{getting.Clear();if(cash.Value<0)cash.Value=0;ShowSelection();};cash.ValueChanged+=_=>_tradeRefresh?.Invoke();
        JsonObject? pendingOffer=null;int confirmedRequest=0;
        propose.Pressed+=()=>{
            pendingOffer=Offer();confirmedRequest=Volatile.Read(ref _tradeRequest);
            string giveNames=giving.Count==0?"—":string.Join(", ",giving.Select(id=>Str(Get(players,id),"name")));
            string getNames=getting.Count==0?"—":string.Join(", ",getting.Select(id=>Str(Get(players,id),"name")));
            string cashLine=Math.Abs(cash.Value)<0.01?"Без доплаты":cash.Value>0?$"Вы доплачиваете {cash.Value:0.##} млн":$"Партнёр доплачивает {-cash.Value:0.##} млн";
            string msg=$"Партнёр: {Str(Get(teams,Selected(partner)),"name")}\n\nОтдаёте: {giveNames}\nПолучаете: {getNames}\n{cashLine}\n\n{verdict.Text}";
            ActionModal.Confirm(this,"Подтверждение обмена",msg,"Отправить сделку",()=>{
                if(pendingOffer==null||confirmedRequest!=Volatile.Read(ref _tradeRequest)){_status.Text="Условия изменились; проверьте предложение заново.";return;}
                Send("trade",pendingOffer);
            });
        };
        var block=new GridContainer{Columns=3,SizeFlagsHorizontal=SizeFlags.ExpandFill};block.AddThemeConstantOverride("h_separation",6);block.AddThemeConstantOverride("v_separation",6);trade.AddChild(block);
        foreach(var (title,flag) in new[]{("Выставить на обмен","block"),("Не продавать","keep"),("Снять отметку","")}) { string f=flag;AddAction(block,title,()=>Send("tradeFlag",new JsonObject{["id"]=Selected(_own),["flag"]=f==""?null:f})); }
        AddAction(trade,"Предложить блок клубам",()=>Send("shop"));
        var wants=Get(Get(_state,"tradeBlock"),"wants");trade.AddChild(Label("Кого ищем на рынке обменов",13,Ice));
        var positions=new Dictionary<string,CheckBox>();var posRow=new HFlowContainer();trade.AddChild(posRow);var currentPositions=Get(wants,"positions");
        foreach(string pos in new[]{"C","LW","RW","D","G"}){var check=new CheckBox{Text=pos,ButtonPressed=currentPositions.ValueKind==JsonValueKind.Array&&currentPositions.EnumerateArray().Any(v=>v.ValueKind==JsonValueKind.String&&v.GetString()==pos)};posRow.AddChild(check);positions[pos]=check;}
        trade.AddChild(Label("Минимальный рейтинг",12,Muted));var minOvr=new SpinBox{MinValue=0,MaxValue=85,Step=1,Value=Get(wants,"minOvr").ValueKind==JsonValueKind.Number?Get(wants,"minOvr").GetDouble():0,SizeFlagsHorizontal=SizeFlags.ExpandFill};trade.AddChild(minOvr);
        trade.AddChild(Label("Максимальный возраст",12,Muted));var maxAge=new SpinBox{MinValue=20,MaxValue=40,Step=1,Value=Get(wants,"maxAge").ValueKind==JsonValueKind.Number?Get(wants,"maxAge").GetDouble():40,SizeFlagsHorizontal=SizeFlags.ExpandFill};trade.AddChild(maxAge);
        trade.AddChild(Label("Максимальный оклад, млн (0 — без ограничения)",12,Muted));var maxSalary=new SpinBox{MinValue=0,MaxValue=1000,Step=0.1,Value=Get(wants,"maxSalary").ValueKind==JsonValueKind.Number?Get(wants,"maxSalary").GetDouble()/1e6:0,SizeFlagsHorizontal=SizeFlags.ExpandFill};trade.AddChild(maxSalary);
        AddAction(trade,"Сохранить пожелания",()=>{var ps=new JsonArray();foreach(var kv in positions)if(kv.Value.ButtonPressed)ps.Add(kv.Key);Send("tradeWants",new JsonObject{["positions"]=ps,["minOvr"]=(int)minOvr.Value,["maxAge"]=(int)maxAge.Value,["maxSalary"]=maxSalary.Value*1e6});},null,"TradeSaveWants");
        var suggestions=CareerTradeMarket.Suggestions(_state);var suggestionBox=PanelBox(trade,"Подходящие игроки по сохранённым пожеланиям");suggestionBox.Name="TradeSuggestions";
        if(suggestions.Count==0)suggestionBox.AddChild(Label("Нет подходящих игроков или пожелания ещё не заданы. Измените фильтр и сохраните его.",12,Muted));
        foreach(var suggestion in suggestions)
        {
            var candidate=suggestion;string score=candidate.Rating.Value+(candidate.Rating.Exact?"":$" ± {candidate.Rating.Error}");
            var strip=new PanelContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};strip.AddThemeStyleboxOverride("panel",UiTheme.Flat(new Color(1,1,1,.028f),3,10,6,new Color(1,1,1,.06f),1));suggestionBox.AddChild(strip);
            var row=new HBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};row.AddThemeConstantOverride("separation",8);strip.AddChild(row);
            var txt=Label($"{candidate.Name} · {candidate.Position} · {candidate.Age} лет · {Str(Get(teams,candidate.Team),"short")} · {score} · {candidate.Salary/1e6:0.##} млн",12,Ice);txt.SizeFlagsHorizontal=SizeFlags.ExpandFill;txt.AutowrapMode=TextServer.AutowrapMode.WordSmart;row.AddChild(txt);
            AddAction(row,"Открыть",()=>{RestoreTrade(new TradeForm(candidate.Team,candidate.Id,Array.Empty<string>(),new[]{candidate.Id},0));_status.Text="Игрок добавлен в предложение. Подберите ответную часть сделки выше.";},null,"TradeSuggestion_"+candidate.Id);
        }
        trade.AddChild(Label("Выкуп прав ОСА: выберите свободного агента в переговорах. Цена списывается из бюджета клуба.",12,Muted));
        var rights=Button("Выкупить права ОСА");rights.Name="BuyRfaRights";trade.AddChild(rights);rights.Pressed+=()=>{var p=Get(players,Selected(_target));string owner=Str(p,"rightsTeamId");if(owner.Length==0||owner==user||Str(p,"teamId").Length>0||Get(p,"age").ValueKind!=JsonValueKind.Number||Get(p,"age").GetInt32()>=28){_status.Text="У выбранного свободного агента нет доступных чужих прав.";return;}double sal=Get(Get(p,"contract"),"salary").ValueKind==JsonValueKind.Number?Get(Get(p,"contract"),"salary").GetDouble():0;double ovr=Get(p,"overall").ValueKind==JsonValueKind.Number?Get(p,"overall").GetDouble():0;double price=Math.Floor(ContractRules.OfferSheetCompensation(sal>0?sal:25000000,ovr)*.75+.5);string rId=Selected(_target);ActionModal.Confirm(this,"Выкуп прав ОСА",$"{Str(p,"name")}\nПрава принадлежат: {Str(Get(teams,owner),"name")}\nСтоимость выкупа: {price/1e6:0.##} млн","Выкупить права",()=>Send("buyRights",new JsonObject{["id"]=rId}));};

        var staff=PanelBox(this,"Тренеры и раздевалка");staff.Name="ManageStaff";
        var coaches=Get(team,"coaches");if(coaches.ValueKind==JsonValueKind.Array)foreach(var c in coaches.EnumerateArray())
        {
            string cStyle=Str(c,"style"); int cSkill=Get(c,"rating").ValueKind==JsonValueKind.Number?Get(c,"rating").GetInt32():0;
            string extra=(cSkill>0?$" · рейтинг {cSkill}":"")+(cStyle.Length>0?$" · {cStyle}":"");
            staff.AddChild(Label($"{(Str(c,"role")=="head"?"Главный":"Ассистент")}: {Str(c,"name")}{extra}",12,Ice));
        }
        var coach=_coach=Picker(staff,"Свободный тренер");var market=Get(_state,"coachMarket");if(market.ValueKind==JsonValueKind.Array)foreach(var c in market.EnumerateArray())
        {
            string cStyle=Str(c,"style"); int cSkill=Get(c,"rating").ValueKind==JsonValueKind.Number?Get(c,"rating").GetInt32():0;
            string cRole=Str(c,"role")=="head"?"Гл.":"Асс.";
            string extra=(cStyle.Length>0?$" · {cStyle}":"")+(cSkill>0?$" · {cSkill}":"");
            Add(coach,$"{Str(c,"name")} · {cRole}{extra}",Str(c,"id"));
        }
        var coachRole=_coachRole=Picker(staff,"Должность");Add(coachRole,"Главный тренер","head");Add(coachRole,"Ассистент","assistant");
        staff.AddChild(Label("Оклад тренера, млн за сезон",12,Muted));var coachSalary=_coachSalary=new SpinBox{MinValue=0,MaxValue=1000,Step=0.1,Value=10,SizeFlagsHorizontal=SizeFlags.ExpandFill};staff.AddChild(coachSalary);
        staff.AddChild(Label("Срок, лет",12,Muted));var coachYears=_coachYears=new SpinBox{MinValue=1,MaxValue=3,Step=1,Value=2,SizeFlagsHorizontal=SizeFlags.ExpandFill};staff.AddChild(coachYears);
        staff.AddChild(Label("Подъёмные тренера, млн",12,Muted));var coachSigning=_coachSigning=new SpinBox{MinValue=0,MaxValue=1000,Step=0.1,SizeFlagsHorizontal=SizeFlags.ExpandFill};staff.AddChild(coachSigning);
        staff.AddChild(Label("Бонусы за достижения команды, млн (0 — не включать). Сумма бонусов и подъёмные ограничены 50% оклада каждый.",12,Muted));
        foreach(var (name,key) in CoachBonusKinds){staff.AddChild(Label(name,12,Muted));var amount=new SpinBox{Name="CoachBonus_"+key,MinValue=0,MaxValue=1000,Step=0.1,SizeFlagsHorizontal=SizeFlags.ExpandFill};staff.AddChild(amount);_coachBonusAmounts.Add(amount);}
        var coachOfferBtn=Button("Предложить тренеру контракт");coachOfferBtn.SizeFlagsHorizontal=SizeFlags.ExpandFill;coachOfferBtn.ClipText=true;coachOfferBtn.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;coachOfferBtn.CustomMinimumSize=new Vector2(0,36);staff.AddChild(coachOfferBtn);
        coachOfferBtn.Pressed+=()=>{
            var bonuses=new JsonArray();var bonusLines=new List<string>();
            for(int i=0;i<CoachBonusKinds.Length;i++)if(_coachBonusAmounts[i].Value>0){bonuses.Add(new JsonObject{["kind"]=CoachBonusKinds[i].Key,["target"]=0,["amount"]=_coachBonusAmounts[i].Value*1000000});bonusLines.Add($"{CoachBonusKinds[i].Name}: {_coachBonusAmounts[i].Value:0.##} млн");}
            string cid=Selected(coach),cRole=Selected(coachRole),roleLabel=cRole=="head"?"Главный тренер":"Ассистент";
            string msg=$"Должность: {roleLabel}\nОклад: {coachSalary.Value:0.##} млн/год · Срок: {(int)coachYears.Value} г.\nПодъёмные: {coachSigning.Value:0.##} млн"+(bonusLines.Count>0?"\nБонусы: "+string.Join(", ",bonusLines):"")+"\n\nПри согласии тренер будет назначен на должность.";
            ActionModal.Confirm(this,"Предложение тренеру",msg,"Отправить",()=>Send("coachOffer",new JsonObject{["id"]=cid,["role"]=cRole,["salary"]=coachSalary.Value*1000000,["years"]=(int)coachYears.Value,["signing"]=coachSigning.Value*1000000,["bonuses"]=bonuses}));
        };
        var coachPitch=Picker(staff,"Аргумент в переговорах");foreach(var (name,key) in new[]{("Цели клуба","ambition"),("Гарантия полномочий","authority"),("Долгосрочный проект","project"),("Бюджет на штаб · 3 млн","staff")})Add(coachPitch,name,key);
        var coachPitchBtn=Button("Обсудить с тренером");coachPitchBtn.SizeFlagsHorizontal=SizeFlags.ExpandFill;coachPitchBtn.ClipText=true;coachPitchBtn.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;coachPitchBtn.CustomMinimumSize=new Vector2(0,36);staff.AddChild(coachPitchBtn);
        coachPitchBtn.Pressed+=()=>{string cid=Selected(coach),cp=Selected(coachPitch);int cy=(int)coachYears.Value;ActionModal.Confirm(this,"Обсудить с тренером","Гарантия полномочий увеличивает компенсацию при увольнении; бюджет на штаб стоит 3 млн. Применить аргумент?","Применить",()=>Send("coachPitch",new JsonObject{["id"]=cid,["pitch"]=cp,["years"]=cy}));};
        var coachFireBtn=Button("Уволить тренера на должности");coachFireBtn.SizeFlagsHorizontal=SizeFlags.ExpandFill;coachFireBtn.ClipText=true;coachFireBtn.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;coachFireBtn.CustomMinimumSize=new Vector2(0,36);staff.AddChild(coachFireBtn);
        coachFireBtn.Pressed+=()=>{string cRole=Selected(coachRole);ActionModal.Confirm(this,"Уволить тренера",$"Уволить {(cRole=="head"?"главного тренера":"ассистента")}? Компенсация рассчитывается по контракту.","Уволить",()=>Send("coachFire",new JsonObject{["role"]=cRole}),danger:true);};
        var meetings=new GridContainer{Columns=3,SizeFlagsHorizontal=SizeFlags.ExpandFill};meetings.AddThemeConstantOverride("h_separation",6);meetings.AddThemeConstantOverride("v_separation",6);staff.AddChild(meetings);
        foreach(var (title,kind) in new[]{("Поддержка","support"),("Требовательный разговор","demand"),("Сплочение","bonding")}){string k=kind,t=title;var mb=Button(t);mb.SizeFlagsHorizontal=SizeFlags.ExpandFill;mb.ClipText=true;mb.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;mb.CustomMinimumSize=new Vector2(0,36);meetings.AddChild(mb);mb.Pressed+=()=>ActionModal.Confirm(this,$"Собрание команды · {t}","Провести собрание с командой? Возможный эффект зависит от настроя раздевалки.","Провести",()=>Send("meeting",new JsonObject{["kind"]=k}));}
        var scouting=PanelBox(this,"Скаутинг");scouting.Name="ScoutingPanel";
        var scoutState=Get(_state,"scouting");var assignments=Get(scoutState,"assignments");var knowledge=Get(scoutState,"knowledge");
        var scoutFacility=Get(Get(team,"facilities"),"scouting");double scoutLevel=scoutFacility.ValueKind==JsonValueKind.Number?scoutFacility.GetDouble():1;
        int assignmentCount=assignments.ValueKind==JsonValueKind.Array?assignments.GetArrayLength():0;
        scouting.AddChild(Label($"Бюро: уровень {Math.Clamp((int)Math.Floor(scoutLevel+0.5),1,5)} · заданий {assignmentCount}/{CareerScouting.Slots(scoutLevel)}",13,Ice));
        scouting.AddChild(Label("Игрок партнёра выбирается в разделе обменов, свободный агент — в переговорах. Чужие рейтинги и потенциал показаны как скаутские оценки, а не скрытые значения.",12,Muted));
        double RawKnowledge(string id){var v=Get(knowledge,id);return v.ValueKind==JsonValueKind.Number?v.GetDouble():0;}
        string ScoutInfo(string id)
        {
            var p=Get(players,id);var overall=Get(p,"overall");var potential=Get(p,"potential");var age=Get(p,"age");
            if(p.ValueKind!=JsonValueKind.Object||overall.ValueKind!=JsonValueKind.Number||potential.ValueKind!=JsonValueKind.Number||age.ValueKind!=JsonValueKind.Number||!overall.TryGetInt32(out int ov)||!potential.TryGetInt32(out int pot)||!age.TryGetInt32(out int years))return "Игрок не выбран.";
            bool own=Str(p,"teamId")==user;string season=Str(Get(_state,"league"),"season");double raw=RawKnowledge(id);
            var rating=CareerScouting.Overall(id,season,ov,raw,scoutLevel,own);var future=CareerScouting.Potential(id,season,ov,pot,years,raw,scoutLevel,own);
            string Value(CareerScouting.Estimate x)=>x.Value+(x.Exact?"":$" ± {x.Error}");
            return $"{Str(p,"name")} · {Str(p,"position")} · {years} лет\nРейтинг {Value(rating)} · потенциал {Value(future)} · изученность {(int)Math.Floor(rating.Knowledge+0.5)}%";
        }
        var scoutPartner=Label("",12,Ice);scoutPartner.Name="ScoutPartnerInfo";scouting.AddChild(scoutPartner);
        var scoutAgent=Label("",12,Ice);scoutAgent.Name="ScoutAgentInfo";scouting.AddChild(scoutAgent);
        void RefreshScout(){tradePlayerInfo.Text=ScoutInfo(Selected(desired));scoutPartner.Text="Игрок партнёра: "+ScoutInfo(Selected(desired));scoutAgent.Text="Игрок для переговоров: "+ScoutInfo(Selected(_target));}
        _scoutRefresh=RefreshScout;desired.ItemSelected+=_=>RefreshScout();partner.ItemSelected+=_=>RefreshScout();RefreshScout();
        var scoutActions=new GridContainer{Columns=3,SizeFlagsHorizontal=SizeFlags.ExpandFill};scoutActions.AddThemeConstantOverride("h_separation",6);scoutActions.AddThemeConstantOverride("v_separation",6);scouting.AddChild(scoutActions);
        AddAction(scoutActions,"Игрок партнёра",()=>Send("scout",new JsonObject{["kind"]="player",["target"]=Selected(desired)}),null,"ScoutPartner");
        AddAction(scoutActions,"Агент",()=>Send("scout",new JsonObject{["kind"]="player",["target"]=Selected(_target)}),null,"ScoutAgent");
        AddAction(scoutActions,"Клуб",()=>Send("scout",new JsonObject{["kind"]="team",["target"]=Selected(partner)}),null,"ScoutTeam");
        if(assignmentCount==0)scouting.AddChild(Label("Скауты свободны.",12,Muted));
        if(assignments.ValueKind==JsonValueKind.Array)foreach(var task in assignments.EnumerateArray())
        {
            string k=Str(task,"kind"),scoutTarget=Str(task,"target");var since=Get(task,"since");long startDay=since.ValueKind==JsonValueKind.Number&&since.TryGetInt64(out long day)?day+1:0;
            string description;
            if(k=="team")
            {
                var club=Get(teams,scoutTarget);var rosterIds=Get(club,"players");double sum=0;int count=0;
                if(rosterIds.ValueKind==JsonValueKind.Array)foreach(var item in rosterIds.EnumerateArray())if(item.ValueKind==JsonValueKind.String){string id=item.GetString()??"";var p=Get(players,id);var ov=Get(p,"overall");if(ov.ValueKind==JsonValueKind.Number&&ov.TryGetInt32(out int value)){sum+=CareerScouting.Knowledge(value,RawKnowledge(id),Str(p,"teamId")==user);count++;}}
                description=$"Клуб «{Str(club,"name")}» · средняя изученность {(count>0?(int)Math.Floor(sum/count+0.5):0)}%";
            }
            else description=ScoutInfo(scoutTarget);
            scouting.AddChild(Label(description+$" · с дня {startDay}",12,Ice));
            AddAction(scouting,"Отозвать скаута",()=>Send("scoutCancel",new JsonObject{["kind"]=k,["target"]=scoutTarget}),null,"ScoutCancel_"+k+"_"+scoutTarget);
        }
        BuildFacilitiesSection(team);
        BuildDraftSection(players);
        ShowGroup(_group);
    }
    private void BuildRosterSection(JsonElement players, JsonElement ids)
    {
        var roster=PanelBox(this,"Состав и роли");roster.Name="ManageRoster";
        var pickRow=new HBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};pickRow.AddThemeConstantOverride("separation",8);roster.AddChild(Label("Игрок вашего клуба",12,Muted));roster.AddChild(pickRow);
        _own=new OptionButton{Name="ManageOwnPlayer",FitToLongestItem=false,ClipText=true,SizeFlagsHorizontal=SizeFlags.ExpandFill,CustomMinimumSize=new Vector2(0,36)};pickRow.AddChild(_own);
        if(ids.ValueKind==JsonValueKind.Array) foreach(var id in ids.EnumerateArray()) { if(id.ValueKind!=JsonValueKind.String)continue; string key=id.GetString()??""; var p=Get(players,key); Add(_own,$"{Str(p,"name")} · {Str(p,"position")}",key); }
        if(PlayerRequested!=null)AddAction(pickRow,"Карточка",()=>{string pid=Selected(_own);if(pid.Length>0)PlayerRequested?.Invoke(pid);},null,"ManageOpenPlayerCard");
        var roles=new GridContainer{Columns=3,SizeFlagsHorizontal=SizeFlags.ExpandFill};roles.AddThemeConstantOverride("h_separation",6);roles.AddThemeConstantOverride("v_separation",6); roster.AddChild(roles);
        foreach(var (title,role) in new[]{("Капитан","C"),("Ассистент","A"),("Снять роль","")}) { string r=role; AddAction(roles,title,()=>Send("role",new JsonObject { ["id"]=Selected(_own), ["role"]=r==""?null:r })); }
        var moves=new GridContainer{Columns=2,SizeFlagsHorizontal=SizeFlags.ExpandFill};moves.AddThemeConstantOverride("h_separation",6);moves.AddThemeConstantOverride("v_separation",6); roster.AddChild(moves);
        foreach(var (title,cmd) in new[]{("В фарм / отказы","farm"),("Вызвать из фарма","recall"),("В ДСБТ","ltir"),("Вывести из ДСБТ","activate"),("Игра с травмой","playHurt")}) { string c=cmd; AddAction(moves,title,()=>Send(c,new JsonObject { ["id"]=Selected(_own) })); }
        var relBtn=Button("Расторгнуть контракт");relBtn.SizeFlagsHorizontal=SizeFlags.ExpandFill;relBtn.ClipText=true;relBtn.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;relBtn.CustomMinimumSize=new Vector2(0,36);roster.AddChild(relBtn);
        relBtn.Pressed+=()=>{string pid=Selected(_own);string pName=Str(Get(players,pid),"name");ActionModal.Confirm(this,$"Расторгнуть контракт · {pName}","Расторгнуть контракт по регламенту КХЛ (ст. 47)?\n\nОдносторонний: 25% остатка до 1 дек. / в межсезонье, 50% после 1 дек., +20% будущих сезонов и 20% «мёртвых денег» в сезоне.\nДвусторонний: 0% в межсезонье, 25% в сезоне.","Расторгнуть",()=>Send("release",new JsonObject{["id"]=pid}),danger:true);};
    }
    private void BuildPreparationSection(JsonElement team)
    {
        var lines=PanelBox(this,"Подготовка и тактика");lines.Name="ManageLines";
        lines.AddChild(Label("Ручная расстановка пятёрок и спецбригад — в разделе «Звенья». Здесь — быстрый автосостав, подготовка и тактика.",11,Muted));
        var lineupActions=new GridContainer{Columns=2,SizeFlagsHorizontal=SizeFlags.ExpandFill};lineupActions.AddThemeConstantOverride("h_separation",6);lineupActions.AddThemeConstantOverride("v_separation",6); lines.AddChild(lineupActions);
        AddAction(lineupActions,"Автосостав",()=>Send("autoLineupBest"),null,"ManageAutoLineup");
        AddAction(lineupActions,"Поменять вратарей",()=>Send("swapGoalies"));
        bool wide=DisplayServer.WindowGetSize().X>=720;
        var prepGrid=new GridContainer{Columns=wide?2:1,SizeFlagsHorizontal=SizeFlags.ExpandFill};prepGrid.AddThemeConstantOverride("h_separation",10);prepGrid.AddThemeConstantOverride("v_separation",6);lines.AddChild(prepGrid);
        var focusCol=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};focusCol.AddThemeConstantOverride("separation",4);prepGrid.AddChild(focusCol);
        var focus=Picker(focusCol,"Командная подготовка"); foreach(var (name,id) in new[]{("Баланс","balanced"),("Атака","attack"),("Защита","defense"),("Спецбригады","special"),("Восстановление","recovery"),("Сыгранность","chemistry"),("Навыки","skills")})Add(focus,name,id);
        AddAction(focusCol,"Применить подготовку",()=>Send("focus",new JsonObject { ["focus"]=Selected(focus) }));
        var planCol=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};planCol.AddThemeConstantOverride("separation",4);prepGrid.AddChild(planCol);
        var plan=Picker(planCol,"Развитие игрока до 23 лет"); foreach(var (name,id) in new[]{("Баланс","balanced"),("Снайпер","sniper"),("Плеймейкер","playmaker"),("Двусторонний","twoway"),("Интенсивный","intensive"),("Вратарь: реакция","goalie_reflex"),("Вратарь: позиция","goalie_pos")})Add(plan,name,id);
        var planBtns=new GridContainer{Columns=2,SizeFlagsHorizontal=SizeFlags.ExpandFill};planBtns.AddThemeConstantOverride("h_separation",6);planCol.AddChild(planBtns);
        AddAction(planBtns,"Применить",()=>Send("training",new JsonObject { ["id"]=Selected(_own), ["plan"]=Selected(plan) }));
        AddAction(planBtns,"Авто молодёжи",()=>Send("trainingAuto"));
        var tacGrid=new GridContainer{Columns=wide?3:1,SizeFlagsHorizontal=SizeFlags.ExpandFill};tacGrid.AddThemeConstantOverride("h_separation",8);tacGrid.AddThemeConstantOverride("v_separation",4);lines.AddChild(tacGrid);
        var foreCol=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};tacGrid.AddChild(foreCol);
        var fore=Picker(foreCol,"Форчекинг"); foreach(var (n,id) in new[]{("Баланс","balanced"),("Агрессивный","aggressive"),("Ловушка","trap")})Add(fore,n,id);
        var styleCol=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};tacGrid.AddChild(styleCol);
        var style=Picker(styleCol,"Стиль атаки"); foreach(var (n,id) in new[]{("Баланс","balanced"),("Броски","shoot"),("Розыгрыш","cycle")})Add(style,n,id);
        var pullCol=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};tacGrid.AddChild(pullCol);
        var pull=Picker(pullCol,"Снятие вратаря"); foreach(var (n,id) in new[]{("Обычно","normal"),("Рано","early"),("Никогда","never")})Add(pull,n,id);
        var tactics=Get(team,"tactics"); Restore(fore,Str(tactics,"forecheck")); Restore(style,Str(tactics,"style")); Restore(pull,Str(tactics,"pullGoalie"));
        AddAction(lines,"Применить тактику",()=>Send("tactics",new JsonObject { ["forecheck"]=Selected(fore),["style"]=Selected(style),["pullGoalie"]=Selected(pull) }));
        // SeasonDesk.tsx: opponent preparation, the training week, chemistry and the decision review.
        // The desk is an interactive sub-surface; the hub opens it as a window instead of a permanent panel.
        var openDesk=Button("Открыть кабинет подготовки");openDesk.Name="OpenPreparationDesk";MakePrimary(openDesk,Ice);openDesk.SizeFlagsHorizontal=SizeFlags.ExpandFill;openDesk.CustomMinimumSize=new Vector2(0,44);lines.AddChild(openDesk);
        openDesk.Pressed+=()=>{if(_deskWindow!=null&&GodotObject.IsInstanceValid(_deskWindow)&&_deskWindow.IsInsideTree())return;var w=new CareerSurfaceWindow("Подготовка и раздевалка");w.Name="SeasonDeskWindow";_deskWindow=w;var desk=new CareerSeasonDesk(_state,(action,args)=>Send(action,args));w.Body.AddChild(desk);w.Closed+=()=>_deskWindow=null;SurfaceRequested?.Invoke(w);};
    }
    private void BuildFacilitiesSection(JsonElement team)
    {
        var facilities=PanelBox(this,"Инфраструктура");facilities.Name="ManageFacilities";
        var facState=Get(team,"facilities");
        var departments=new GridContainer{Columns=2,SizeFlagsHorizontal=SizeFlags.ExpandFill};departments.AddThemeConstantOverride("h_separation",6);departments.AddThemeConstantOverride("v_separation",6); facilities.AddChild(departments);
        foreach(var (name,key,desc) in new[]{("Медицина","medical","Быстрее восстановление и меньше травм"),("Академия","academy","Рост молодых игроков и драфт"),("Арена","arena","Доход с билетов и посещаемость"),("Скаутинг","scouting","Точность оценок и число заданий")})
        {
            string k=key;
            int lvl=Get(facState,k).ValueKind==JsonValueKind.Number?Math.Clamp((int)Math.Floor(Get(facState,k).GetDouble()+0.5),1,5):1;
            var card=new PanelContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};
            card.AddThemeStyleboxOverride("panel",UiTheme.Flat(new Color(1,1,1,0.035f),8,10,8,new Color(1,1,1,0.10f),1));
            var col=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};col.AddThemeConstantOverride("separation",3);card.AddChild(col);
            col.AddChild(Label($"{name} · ур. {lvl}/5",13,Ice,true));
            col.AddChild(Label(desc,11,Muted));
            var upBtn=Button(lvl>=5?"Максимум":"Улучшить");upBtn.Disabled=lvl>=5;upBtn.SizeFlagsHorizontal=SizeFlags.ExpandFill;upBtn.ClipText=true;upBtn.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;upBtn.CustomMinimumSize=new Vector2(0,36);col.AddChild(upBtn);
            if(lvl<5)upBtn.Pressed+=()=>ActionModal.Confirm(this,$"Улучшить · {name}",$"Уровень {lvl} → {lvl+1}\n{desc}\n\nСтоимость будет списана из бюджета клуба.","Улучшить",()=>Send("upgrade",new JsonObject{["key"]=k}));
            departments.AddChild(card);
        }
    }
    private void BuildDraftSection(JsonElement players)
    {
        if(Str(_state,"phase")!="offseason")return;
        var draft=Get(Get(_state,"offseason"),"draft"); var prospects=Get(draft,"prospects"); var box=PanelBox(this,"Юниорский драфт");box.Name="ManageDraft";
        box.AddChild(Label("Выбор выполняется только в очередь вашего клуба; остальные выборы можно завершить автоматически.",12,Muted));
        var pick=Picker(box,"Доступный юниор");
        if(prospects.ValueKind==JsonValueKind.Array) foreach(var prospect in prospects.EnumerateArray()) { string id=Str(prospect,"id"); var p=Get(players,id); Add(pick,$"{Str(p,"name")} · {Str(prospect,"grade")} · {Str(prospect,"tag")}",id); }
        AddAction(box,"Выбрать юниора",()=>Send("draft",new JsonObject { ["id"]=Selected(pick) }));
        AddAction(box,"Завершить драфт автоматически",()=>Send("draftAuto"),"Все оставшиеся выборы будут выполнены автоматически.");
    }
    internal void SetStatus(string message)
    {
        Color tone = message.StartsWith("✓ ПРИНЯТО", StringComparison.Ordinal) ? Good
            : message.StartsWith("≈ ПОЧТИ", StringComparison.Ordinal) ? Gold
            : message.StartsWith("✕ ОТКАЗ", StringComparison.Ordinal) ? Accent
            : Ice;
        if (_status != null) { _status.Text = message; _status.AddThemeColorOverride("font_color", tone); }
        bool isContractVerdict = message.StartsWith("✓ ПРИНЯТО", StringComparison.Ordinal)
            || message.StartsWith("≈ ПОЧТИ", StringComparison.Ordinal)
            || message.StartsWith("✕ ОТКАЗ", StringComparison.Ordinal);
        if (_contractResultBox != null && _contractResultText != null && isContractVerdict)
        {
            _contractResultBox.Visible = true;
            var style = UiTheme.Flat(new Color(tone, .14f), UiTheme.RadiusSmall, 12, 9, tone, 1);
            style.BorderWidthLeft = 3;
            _contractResultBox.AddThemeStyleboxOverride("panel", style);
            _contractResultText.Text = message;
            _contractResultText.AddThemeColorOverride("font_color", message.StartsWith("≈ ПОЧТИ", StringComparison.Ordinal) ? (UiTheme.IsLight ? Color.FromHtml("#9a6500") : Gold) : message.StartsWith("✓ ПРИНЯТО", StringComparison.Ordinal) ? Good : (UiTheme.IsLight ? Accent : Colors.White));
        }
    }
    private Label _groupTitle=null!; private HBoxContainer _tabsRow=null!; private string _group="manage"; private static string _tab="staff"; // the tab survives the rebuild after a decision
    private readonly Dictionary<string,Godot.Button> _tabButtons=new();
    /// <summary>
    /// The original has separate sections for the team (Coaching.tsx), trades, the market, contracts and the club;
    /// here one panel holds their forms and each career page shows its own part.
    /// </summary>
    internal void ShowGroup(string page)
    {
        if(page is not ("manage" or "trades" or "market" or "contracts" or "club"))return;
        _group=page; bool manage=page=="manage";
        if(FindChild("ManagementSummary",false,false) is Control summary)summary.Visible=manage;
        _tabsRow.Visible=manage;
        _groupTitle.Text=page switch{"trades"=>"ОБМЕНЫ","market"=>"РЫНОК","contracts"=>"КОНТРАКТЫ",_=>""};_groupTitle.Visible=_groupTitle.Text.Length>0;
        void Section(string name,bool on){if(FindChild(name,true,false) is Control body && body.GetParent() is Control card)card.Visible=on;}
        Section("ManageStaff",manage&&_tab=="staff");Section("ManageLines",manage&&_tab=="preparation");Section("ManageRoster",manage&&_tab=="roster");Section("ManageDraft",manage&&_tab=="roster");
        Section("TradeDesk",page=="trades");Section("ManageContracts",page is "market" or "contracts");Section("ScoutingPanel",page=="market");Section("MarketList",page=="market");Section("ContractsList",page=="contracts");Section("ManageFacilities",page=="club");
        foreach(var (id,b) in _tabButtons)
        {
            bool on=id==_tab;
            var n=UiTheme.Flat(on?new Color(Ice,.14f):new Color(0,0,0,0),0,10,7,on?Ice:new Color(1,1,1,.10f),0);n.BorderWidthBottom=on?3:1;
            var h=UiTheme.Flat(on?new Color(Ice,.20f):new Color(1,1,1,.05f),0,10,7,on?Ice:new Color(1,1,1,.25f),0);h.BorderWidthBottom=on?3:2;
            b.AddThemeStyleboxOverride("normal",n);
            b.AddThemeStyleboxOverride("hover",h);
            b.AddThemeStyleboxOverride("pressed",h);
            foreach(string k in new[]{"font_color","font_hover_color","font_focus_color"})b.AddThemeColorOverride(k,on?Colors.White:k=="font_hover_color"?Colors.White:Muted);
        }
    }
    internal string Group=>_group;
    internal void RestorePlayer(string id) { if(_own!=null)Restore(_own,id); }
}
