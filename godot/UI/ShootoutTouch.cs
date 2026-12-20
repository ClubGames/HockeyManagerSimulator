using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The phone controls of the played match and the shootout, as in the original (PlayMatch.tsx TouchControls,
/// touchLayout.ts): a transparent layer over the whole rink. A floating skating stick on the left 42 %, the skill
/// stick in the middle of the right half (NHL style: back and up — slap shot, a flick — wrist shot, sideways — dekes,
/// a poke on defence), and the right thumb's cluster from the corner: the shot the biggest, under the thumb; pass,
/// deke and burst in an arc above it; the situation's extras (the gamepad's NHL buttons) in an outer arc; the draw's
/// wide button left of it; the bench's calls as a row at the top right. Mirrored for a left-handed player.
/// Regions: 0 the skating stick, 4 the skill stick, 100 + an InteractiveInput action for a button, 200 + i for a call.
/// </summary>
internal partial class ShootoutTouch : Control
{
    internal const int Move = 0, Skill = 4, ButtonBase = 100, CallBase = 200, PauseRegion = 300;
    private bool pauseShown;
    /// <summary>The clean match screen on a phone: a pause button in the top right corner (the only control besides the pads).</summary>
    internal void SetPauseShown(bool value){if(value==pauseShown)return;pauseShown=value;QueueRedraw();}
    internal bool PauseShown=>pauseShown;
    internal bool PauseClear()=>!pauseShown||CallRects().All(c=>!c.Box.Intersects(PauseRect.Grow(4)));
    internal Rect2 PauseRect=>new(Size.X-8-40,6,40,40);
    internal static readonly string[] Calls = { "change", "pull", "timeout" };
    private Vector2 stick, skill, skillOrigin;
    private bool lefty, skillEnabled, passEnabled;
    internal void SetLefty(bool value){lefty=value;QueueRedraw();}
    internal void SetSkillEnabled(bool value){skillEnabled=value;QueueRedraw();}
    /// <summary>The match buttons (pass, switch, the extras, the draw, the calls); a shootout has only shot, deke and burst.</summary>
    internal void SetPassEnabled(bool value){passEnabled=value;QueueRedraw();}
    private readonly HashSet<int> active = new();
    private float scale=1,shiftX,shiftY,opacity=1;private bool solid,floating;private Vector2? stickOrigin;
    // the situation (PlayHud): its extras, the labels of the three main buttons, the draw, the calls
    private string context="carry",shootLabel="Бросок",passLabel="Пас",dekeLabel="Финт";
    private bool faceoff,callsEnabled,pulled,timeoutAvailable=true;
    private string? swipeFlash;private ulong swipeAt;

    /// <summary>The extra buttons by the situation (PlayMatch.tsx TOUCH_EXTRA).</summary>
    private static readonly Dictionary<string,(int Action,string Label)[]> Extra=new()
    {
        ["carry"]=new[]{(InteractiveInput.Lb,"Верхом"),(InteractiveInput.Lift,"Прикрыть"),(InteractiveInput.Pin,"У борта"),(InteractiveInput.R3,"Конёк"),(InteractiveInput.Hustle,"Ускор.")},
        ["support"]=new[]{(InteractiveInput.R3,"На конёк"),(InteractiveInput.Hustle,"Ускор.")},
        ["defend"]=new[]{(InteractiveInput.Lb,"Блок"),(InteractiveInput.Lift,"Подбить"),(InteractiveInput.Pin,"К борту"),(InteractiveInput.Push,"Толчок"),(InteractiveInput.R3,"Бедро"),(InteractiveInput.Vision,"Обзор")},
        ["celebrate"]=new[]{(InteractiveInput.O,"Лук"),(InteractiveInput.Pin,"Трибуны"),(InteractiveInput.Vision,"Клюшка"),(InteractiveInput.R3,"Кулак")},
        ["stop"]=new[]{(InteractiveInput.Fight,"Драка")},
    };
    /// <summary>Kept for the old narrow-screen grid; the original cluster fits every screen.</summary>
    internal bool GridActions{get;set;}
    internal float ButtonScale=>scale;internal bool Floating=>floating;internal Vector2 Shift=>new(shiftX,shiftY);
    internal string Context=>context;
    /// <summary>Over the whole rink stack.</summary>
    internal static void DockBottom(ShootoutTouch t)=>t.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    /// <summary>The touch settings (TouchSettings.tsx): button size, opacity, a floating or fixed stick, the shift from the corner.</summary>
    internal void ApplySettings(PreviewSettingsStore settings,float baseHeight)
    {
        scale=float.Parse(settings.Get("touchSize"),System.Globalization.CultureInfo.InvariantCulture);
        string alpha=settings.Get("touchAlpha");opacity=alpha=="faint"?.45f:1f;solid=alpha=="solid";
        floating=settings.Get("touchStick")!="fixed";
        shiftX=int.Parse(settings.Get("touchShiftX"));shiftY=Math.Min(int.Parse(settings.Get("touchShiftY")),140);
        CustomMinimumSize=Vector2.Zero;QueueRedraw();
    }
    /// <summary>The rink's situation (state.hud): which extras show, the main buttons' labels, the draw button, the calls.</summary>
    internal bool SetSituation(string? ctx,string? shoot,string? pass,string? deke,bool draw,bool calls,bool goaliePulled,bool timeout)
    {
        ctx=ctx!=null&&Extra.ContainsKey(ctx)?ctx:"carry";
        bool changed=ctx!=context||draw!=faceoff||calls!=callsEnabled;
        shoot=string.IsNullOrEmpty(shoot)?"Бросок":shoot;pass=string.IsNullOrEmpty(pass)?"Пас":pass;deke=string.IsNullOrEmpty(deke)?"Финт":deke;
        if(changed||shoot!=shootLabel||pass!=passLabel||deke!=dekeLabel||goaliePulled!=pulled||timeout!=timeoutAvailable)QueueRedraw();
        context=ctx;shootLabel=shoot;passLabel=pass;dekeLabel=deke;faceoff=draw;callsEnabled=calls;pulled=goaliePulled;timeoutAvailable=timeout;
        return changed;
    }
    internal void FlashSwipe(string? text){swipeFlash=text;swipeAt=Time.GetTicksMsec();QueueRedraw();}

    // ---- geometry: original px from the cluster's corner, fitted into the rink ----
    private float K=>scale;
    private float R=>Math.Max(180,155*K+6);
    private readonly record struct Spot(float X,float Y,float Size);
    private Spot Arc(double a,float r,float size)=>new(Math.Max(2,40*K-(float)Math.Cos(a)*r-size*K/2)+shiftX,40*K+(float)Math.Sin(a)*r-size*K/2+shiftY,size*K);
    /// <summary>The outer arc's buttons now: the switch (not on defence, at a stoppage or after a goal) and the situation's extras.</summary>
    internal (int Action,string Label)[] Outer()
    {
        if(!passEnabled)return Array.Empty<(int,string)>();
        var list=new List<(int,string)>();
        if(context is not ("defend" or "celebrate" or "stop"))list.Add((InteractiveInput.Swap,"Смена"));
        list.AddRange(Extra[context]);return list.ToArray();
    }
    private IEnumerable<(int Action,Spot S,string Label)> Spots()
    {
        yield return (InteractiveInput.Shoot,new Spot(shiftX,shiftY,80*K),shootLabel);
        if(passEnabled)yield return (InteractiveInput.Pass,Arc(Math.PI,100*K,64),passLabel);
        yield return (InteractiveInput.Deke,Arc(Math.PI*.75,100*K,54),dekeLabel);
        yield return (InteractiveInput.Sprint,Arc(Math.PI*.5,100*K,54),"Рывок");
        var outer=Outer();
        for(int i=0;i<outer.Length;i++)yield return (outer[i].Action,Arc(outer.Length>1?Math.PI+(Math.PI*.5-Math.PI)*(i/(double)(outer.Length-1)):Math.PI*.75,R,50),outer[i].Label);
    }
    /// <summary>The calls' row: below the on-ice HUD card (top left) and the manpower tag.</summary>
    internal const float CallsTop=50;
    /// <summary>The calls' row shows when the rink leaves the cluster at least 60 % of its size under it; on a tiny rink
    /// the calls stay in the bench menu, on the keys and the pad (they would cover the buttons).</summary>
    internal bool CallsShown
    {
        get
        {
            if(!callsEnabled||!passEnabled)return false;
            float h=0;foreach(var (_,s,_) in Spots())h=Math.Max(h,s.Y+s.Size);
            return h<=0||Size.Y-(CallsTop+26+8)-8>=h*.6f;
        }
    }
    private float TopReserve=>CallsShown?CallsTop+26+8:34;
    /// <summary>How much the cluster shrinks to fit the rink (1: as the original's px).</summary>
    private float Fit
    {
        get
        {
            float w=0,h=0;foreach(var (_,s,_) in Spots()){w=Math.Max(w,s.X+s.Size);h=Math.Max(h,s.Y+s.Size);}
            if(w<=0||Size.X<=0||Size.Y<=0)return 1;
            return Math.Clamp(Math.Min((Size.Y-TopReserve-8)/h,Size.X*.6f/(w+8)),.2f,1f);
        }
    }
    private Rect2 Box(Spot s,float f)
    {
        float size=s.Size*f,x=8+s.X*f,y=Size.Y-8-s.Y*f-size;
        return new Rect2(lefty?x:Size.X-x-size,y,size,size);
    }
    private Rect2 FaceoffRect(float f)
    {
        float w=136*K*f,h=64*K*f,x=8+(232*K+shiftX)*f,y=Size.Y-8-(10*K+shiftY)*f-h;
        return new Rect2(lefty?x:Size.X-x-w,y,w,h);
    }
    private Rect2 MoveZone()=>new(lefty?Size.X*.58f:0,Size.Y*.16f,Size.X*.42f,Size.Y*.84f);
    private Rect2 SkillZone(float f)
    {
        float gap=8+(250*K+shiftX)*f,a=Size.X*.44f,b=Size.X-gap;
        if(b-a<40)return new Rect2();
        return lefty?new Rect2(gap,Size.Y*.16f,b-a,Size.Y*.84f):new Rect2(a,Size.Y*.16f,b-a,Size.Y*.84f);
    }
    private IEnumerable<(int Region,Rect2 Box,string Label,bool Enabled)> CallRects()
    {
        if(!CallsShown)yield break;
        var font=UiTheme.Semibold??ThemeDB.FallbackFont;float y=CallsTop,h=26;
        string[] Labels(bool brief)=>Calls.Select(c=>c switch{"change"=>brief?"Смена":"Смена звена","pull"=>pulled?(brief?"Вратаря":"Вратаря в ворота"):(brief?"Без вратаря":"Снять вратаря"),_=>brief?"ТО":"Тайм-аут"}).ToArray();
        var labels=Labels(false);
        if(labels.Sum(t=>font.GetStringSize(t,fontSize:11).X+24+6)>Size.X-16)labels=Labels(true);
        float x=Size.X-8;
        for(int i=0;i<Calls.Length;i++)
        {
            float w=font.GetStringSize(labels[i],fontSize:11).X+24;x-=w;
            yield return (CallBase+i,new Rect2(x,y,w,h),labels[i],Calls[i]!="timeout"||timeoutAvailable);x-=6;
        }
    }
    private float StickRadius=>56*Math.Min(1.2f,K);
    private const float SkillRadius=60;
    private Vector2 FixedStick=>new(lefty?Size.X-76:76,Size.Y-80);

    // ---- hit testing ----
    internal Vector2 LocalPoint(Vector2 global)=>GetGlobalTransformWithCanvas().AffineInverse()*global;
    internal int Region(Vector2 global)
    {
        var p=LocalPoint(global);
        if(p.X<0||p.Y<0||p.X>Size.X||p.Y>Size.Y)return -1;
        if(pauseShown&&PauseRect.Grow(4).HasPoint(p))return PauseRegion;
        foreach(var c in CallRects())if(c.Box.HasPoint(p))return c.Enabled?c.Region:-1;
        float f=Fit;
        if(faceoff&&passEnabled&&FaceoffRect(f).HasPoint(p))return ButtonBase+InteractiveInput.Faceoff;
        // a thumb near a button still presses it: a few px of slack round each circle, the nearest wins
        int best=-1;float bestD=float.MaxValue;
        foreach(var (action,s,_) in Spots()){var r=Box(s,f);float d=p.DistanceTo(r.GetCenter());if(d<=r.Size.X/2+6&&d<bestD){bestD=d;best=ButtonBase+action;}}
        if(best>=0)return best;
        if(skillEnabled&&SkillZone(f) is {Size.X:>0} z&&z.HasPoint(p))return Skill;
        if(MoveZone().HasPoint(p))return Move;
        return -1;
    }
    /// <summary>Every region shown now (for the smoke and the layout check).</summary>
    internal IEnumerable<int> Regions()
    {
        yield return Move;if(skillEnabled&&SkillZone(Fit).Size.X>0)yield return Skill;
        foreach(var (a,_,_) in Spots())yield return ButtonBase+a;
        if(faceoff&&passEnabled)yield return ButtonBase+InteractiveInput.Faceoff;
        foreach(var c in CallRects())yield return c.Region;
    }
    /// <summary>The middle of a region on the screen (global canvas coordinates).</summary>
    internal Vector2 CenterOf(int region)
    {
        float f=Fit;Vector2 local;
        if(region==Move)local=MoveZone().GetCenter()+new Vector2(0,Size.Y*.1f);
        else if(region==Skill)local=SkillZone(f).GetCenter();
        else if(region==ButtonBase+InteractiveInput.Faceoff&&faceoff)local=FaceoffRect(f).GetCenter();
        else if(region>=CallBase)local=CallRects().First(c=>c.Region==region).Box.GetCenter();
        else local=Box(Spots().First(s=>ButtonBase+s.Action==region).S,f).GetCenter();
        return GetGlobalTransformWithCanvas()*local;
    }
    /// <summary>The deke button with the puck takes a swipe (PlayMatch.tsx dekeSwipe).</summary>
    internal bool IsDekeSwipe(int region)=>region==ButtonBase+InteractiveInput.Deke&&context=="carry";
    // Every shown region: inside the layer, the buttons apart, each centre reaches its own region; both hands.
    internal void ValidateRegions()
    {
        bool oldLefty=lefty;
        try
        {
            foreach(bool left in new[]{false,true})
            {
                lefty=left;float f=Fit;var boxes=new List<(int,Rect2)>();
                foreach(var (a,s,_) in Spots())boxes.Add((ButtonBase+a,Box(s,f)));
                if(faceoff&&passEnabled)boxes.Add((ButtonBase+InteractiveInput.Faceoff,FaceoffRect(f)));
                foreach(var c in CallRects())boxes.Add((c.Region,c.Box));
                foreach(var (region,r) in boxes)
                {
                    if(r.Size.X<=0||r.Position.X<-1||r.Position.Y<-1||r.End.X>Size.X+1||r.End.Y>Size.Y+1)throw new Exception($"Touch region {region} out of bounds: {r} / {Size}");
                    if(Region(GetGlobalTransformWithCanvas()*r.GetCenter())!=region)throw new Exception($"Touch region {region} not reachable");
                }
                var circles=boxes.Where(b=>b.Item1>=ButtonBase&&b.Item1<CallBase&&b.Item1!=ButtonBase+InteractiveInput.Faceoff).ToList();
                for(int i=0;i<circles.Count;i++)for(int j=0;j<i;j++)
                    if(circles[i].Item2.GetCenter().DistanceTo(circles[j].Item2.GetCenter())<(circles[i].Item2.Size.X+circles[j].Item2.Size.X)/2-1)throw new Exception("Touch regions overlap");
                if(Region(GetGlobalTransformWithCanvas()*(MoveZone().GetCenter()+new Vector2(0,Size.Y*.1f)))!=Move)throw new Exception("Touch stick zone not reachable");
            }
        }
        finally {lefty=oldLefty;}
    }

    // ---- the sticks ----
    /// <summary>A finger lands on the skating zone: a floating stick centres there, a fixed one stays at its corner.</summary>
    internal void BeginStick(Vector2 global){stickOrigin=floating?LocalPoint(global):null;}
    internal Vector2 Direction(Vector2 global)=>StickVector(LocalPoint(global)-(stickOrigin??FixedStick),StickRadius);
    internal Vector2 SkillDirection(Vector2 global,Vector2 origin)=>StickVector(LocalPoint(global)-origin,SkillRadius);
    /// <summary>playInput.ts stickVector: the thumb's offset as a vector of length ≤ 1, a 12 % dead zone.</summary>
    internal static Vector2 StickVector(Vector2 d,float radius){float len=d.Length();if(len<radius*.12f)return Vector2.Zero;return d*(Math.Min(1,len/radius)/len);}
    internal void SetStick(Vector2 value){stick=value;active.Add(Move);QueueRedraw();}
    internal void SetSkill(Vector2 origin,Vector2 value){skillOrigin=origin;skill=value;active.Add(Skill);skillUsed=true;QueueRedraw();}
    internal void SetActive(int region,bool value){if(value)active.Add(region);else active.Remove(region);if(region==Move&&!value){stick=Vector2.Zero;stickOrigin=null;}if(region==Skill&&!value)skill=Vector2.Zero;if(region==Skill&&value)skillUsed=true;QueueRedraw();}
    internal void SetState(Vector2 value,bool sprint,bool shoot,bool deke){stick=value;stickOrigin=null;active.Clear();skill=Vector2.Zero;QueueRedraw();}
    public override void _Process(double delta)
    {
        if(swipeFlash!=null&&Time.GetTicksMsec()-swipeAt>520){swipeFlash=null;QueueRedraw();}
        if(!skillHintGone&&Time.GetTicksMsec()>=skillHintUntil){skillHintGone=true;QueueRedraw();}
    }
    private ulong skillHintUntil=Time.GetTicksMsec()+9000;private bool skillUsed,skillHintGone;

    // ---- drawing: see-through, a faint tint and a thin outline; the labels keep a shadow so they read over the ice ----
    public override void _Draw()
    {
        using var _prof = PerfMeter.Scope("кнопки-рисунок"); 
        var font=UiTheme.Semibold??ThemeDB.FallbackFont;
        float f=Fit,a=opacity;
        if(pauseShown)
        {
            var pr=PauseRect;var c=pr.GetCenter();DrawCircle(c,pr.Size.X/2,new Color(.03f,.06f,.11f,.62f));DrawArc(c,pr.Size.X/2,0,Mathf.Tau,32,new Color(1,1,1,.28f),1.5f,true);
            DrawRect(new Rect2(c+new Vector2(-7,-8),new Vector2(5,16)),Colors.White);DrawRect(new Rect2(c+new Vector2(2,-8),new Vector2(5,16)),Colors.White);
        }
        var shadow=new Color(0,0,0,.55f);
        void Text(Vector2 center,string text,int size,Color color,float width)
        {
            var pos=new Vector2(center.X-width/2,center.Y+size*.36f);
            DrawStringOutline(font,pos,text,HorizontalAlignment.Center,width,size,3,shadow);
            DrawString(font,pos,text,HorizontalAlignment.Center,width,size,color);
        }
        // the skating stick: a dashed hint at its corner, or the ring where the thumb is
        float sr=StickRadius;
        if(active.Contains(Move))
        {
            var o=stickOrigin??FixedStick;
            DrawCircle(o,sr,new Color(1,1,1,.06f*a));DrawArc(o,sr,0,Mathf.Tau,48,new Color(1,1,1,.3f*a),1.5f,true);
            var knob=o+stick*sr;DrawCircle(knob,24,new Color(1,1,1,.4f*a));DrawArc(knob,24,0,Mathf.Tau,32,new Color(1,1,1,.5f*a),1.5f,true);
        }
        else
        {
            var c=floating?new Vector2(lefty?Size.X-20-56:20+56,Size.Y-24-56):FixedStick;
            Dashed(c,56,new Color(1,1,1,(floating?.25f:.4f)*a));if(!floating)DrawCircle(c,56,new Color(1,1,1,.05f*a));
            Text(c,"стик",10,new Color(1,1,1,(floating?.5f:.6f)*a),112);
        }
        // the skill stick
        if(skillEnabled&&SkillZone(f) is {Size.X:>0} zone)
        {
            if(active.Contains(Skill))
            {
                DrawCircle(skillOrigin,SkillRadius,new Color(1,1,1,.06f*a));DrawArc(skillOrigin,SkillRadius,0,Mathf.Tau,48,new Color(PreviewUi.Ice,.45f*a),1.5f,true);
                var knob=skillOrigin+skill*SkillRadius;DrawCircle(knob,24,new Color(PreviewUi.Ice,.45f*a));
            }
            else
            {
                var c=new Vector2(lefty?zone.Position.X+8+56:zone.End.X-8-56,Size.Y-40-56);
                Dashed(c,56,new Color(PreviewUi.Ice,.35f*a));
                // the three ways are spelled out only for the first seconds (and until the stick is used): then just its name,
                // so the words do not sit on the ice for the whole match
                bool explain=!skillUsed&&Time.GetTicksMsec()<skillHintUntil;
                Text(c+new Vector2(0,explain?-14:0),"клюшка",10,new Color(PreviewUi.Ice,.8f*a),112);
                if(explain)
                {
                    Text(c+new Vector2(0,2),"назад и вперёд — щелчок",8,new Color(1,1,1,.55f*a),112);
                    Text(c+new Vector2(0,14),"рывок вперёд — кистевой",8,new Color(1,1,1,.55f*a),112);
                    Text(c+new Vector2(0,26),"вбок — финт",8,new Color(1,1,1,.55f*a),112);
                }
            }
        }
        // the cluster
        foreach(var (action,s,label) in Spots())
        {
            var r=Box(s,f);var c=r.GetCenter();float rad=r.Size.X/2;bool on=active.Contains(ButtonBase+action);
            bool shot=action==InteractiveInput.Shoot,extra=action>=InteractiveInput.Poke;
            Color fill=on?new Color(1,1,1,.3f):shot?new Color(UiTheme.Accent,.3f):new Color(0,0,0,extra?.25f:.15f);
            Color rim=shot?new Color(UiTheme.Accent,.6f):new Color(1,1,1,extra?.2f:.3f);
            if(solid&&!on){fill=new Color(0,0,0,.5f);rim=new Color(1,1,1,.6f);}
            DrawCircle(c,rad*(on?.95f:1),new Color(fill,fill.A*a));DrawArc(c,rad*(on?.95f:1),0,Mathf.Tau,40,new Color(rim,rim.A*a),1.5f,true);
            int size=(int)Math.Round(Math.Clamp(rad*(shot?.3f:extra?.34f:.36f),8,15));
            Text(c,label,size,new Color(1,1,1,.9f*a),rad*2-4);
            if(IsDekeSwipe(ButtonBase+action))
            {
                // the four ways, faintly round the label
                var dim=new Color(1,1,1,.45f*a);int t=Math.Max(7,(int)(rad*.22f));
                DrawString(font,c+new Vector2(-t/2f,-rad+t+2),"▲",HorizontalAlignment.Left,-1,t,dim);DrawString(font,c+new Vector2(-t/2f,rad-3),"▼",HorizontalAlignment.Left,-1,t,dim);
                DrawString(font,c+new Vector2(-rad+3,t*.36f),"◀",HorizontalAlignment.Left,-1,t,dim);DrawString(font,c+new Vector2(rad-t-3,t*.36f),"▶",HorizontalAlignment.Left,-1,t,dim);
                if(swipeFlash!=null)
                {
                    var tw=font.GetStringSize(swipeFlash,fontSize:10).X+12;var box=new Rect2(c.X-tw/2,r.Position.Y-24,tw,18);
                    DrawStyleBox(UiTheme.Flat(new Color(0,0,0,.6f),4,0,0),box);Text(box.GetCenter(),swipeFlash,10,PreviewUi.Ice,tw);
                }
            }
        }
        // the draw: one big button left of the cluster, pressed as the puck falls
        if(faceoff&&passEnabled)
        {
            var r=FaceoffRect(f);bool on=active.Contains(ButtonBase+InteractiveInput.Faceoff);
            DrawStyleBox(UiTheme.Flat(new Color(on?Colors.White:PreviewUi.Ice,(on?.3f:.35f)*a),16,0,0,new Color(PreviewUi.Ice,.7f*a),1),r);
            Text(r.GetCenter(),"Вбрасывание",(int)Math.Clamp(r.Size.Y*.24f,10,14),Colors.White,r.Size.X);
        }
        // the bench's calls: a row at the top right, out of the thumbs' way
        foreach(var (region,box,label,enabled) in CallRects())
        {
            bool on=active.Contains(region);float k=enabled?1:.4f;
            DrawStyleBox(UiTheme.Flat(new Color(on?Colors.White:Colors.Black,(on?.3f:.25f)*k),13,0,0,new Color(1,1,1,.25f*k),1),box);
            Text(box.GetCenter(),label,11,new Color(1,1,1,.9f*k),box.Size.X);
        }
    }
    private void Dashed(Vector2 c,float r,Color color)
    {
        const int n=28;for(int i=0;i<n;i+=1){if(i%2==1)continue;float a0=Mathf.Tau*i/n,a1=Mathf.Tau*(i+1)/n;DrawArc(c,r,a0,a1,4,color,1.2f,true);}
    }
}
