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

    // ---- drawing: frosted dark-glass broadcast style with category colour coding, soft shadows & crisp vector icons ----
    private static (Color Tint, Color Rim) CategoryStyle(int action) => action switch
    {
        InteractiveInput.Shoot => (UiTheme.Accent, Color.FromHtml("#ff6b77")),
        InteractiveInput.Sprint or InteractiveInput.Hustle => (UiTheme.Good, Color.FromHtml("#6ef5a9")),
        InteractiveInput.Pin or InteractiveInput.Push or InteractiveInput.R3 => (Color.FromHtml("#f59e0b"), Color.FromHtml("#fbbf24")),
        InteractiveInput.Fight or InteractiveInput.O => (UiTheme.Gold, Color.FromHtml("#fde047")),
        InteractiveInput.Vision => (Color.FromHtml("#94a3b8"), Color.FromHtml("#cbd5e1")),
        _ => (UiTheme.Primary, Color.FromHtml("#7dd8f7")),
    };

    private void DrawActionIcon(int action, Vector2 c, float s, Color col)
    {
        float w = Math.Max(1.2f, s * .17f);
        switch (action)
        {
            case InteractiveInput.Shoot: // stylized puck + speed lines
                DrawLine(c + new Vector2(-s, s * .15f), c + new Vector2(-s * .35f, s * .15f), new Color(col, .65f), w);
                DrawLine(c + new Vector2(-s * .85f, -s * .32f), c + new Vector2(-s * .25f, -s * .32f), new Color(col, .5f), w * .85f);
                DrawCircle(c + new Vector2(s * .3f, 0), s * .42f, col);
                DrawArc(c + new Vector2(s * .3f, 0), s * .42f, 0, Mathf.Tau, 14, Colors.White, Math.Max(.8f, w * .45f), true);
                break;
            case InteractiveInput.Sprint or InteractiveInput.Hustle: // double forward chevron
                for (int k = 0; k < 2; k++)
                {
                    float ox = (k - .5f) * s * .55f;
                    DrawLine(c + new Vector2(ox - s * .28f, -s * .52f), c + new Vector2(ox + s * .28f, 0), col, w);
                    DrawLine(c + new Vector2(ox + s * .28f, 0), c + new Vector2(ox - s * .28f, s * .52f), col, w);
                }
                break;
            case InteractiveInput.Pass: // directional arrow
                DrawLine(c + new Vector2(-s * .7f, 0), c + new Vector2(s * .65f, 0), col, w);
                DrawLine(c + new Vector2(s * .18f, -s * .45f), c + new Vector2(s * .68f, 0), col, w);
                DrawLine(c + new Vector2(s * .18f, s * .45f), c + new Vector2(s * .68f, 0), col, w);
                break;
            case InteractiveInput.Swap: // two opposing arrows
                DrawLine(c + new Vector2(-s * .62f, -s * .26f), c + new Vector2(s * .58f, -s * .26f), col, w * .9f);
                DrawLine(c + new Vector2(s * .22f, -s * .56f), c + new Vector2(s * .6f, -s * .26f), col, w * .9f);
                DrawLine(c + new Vector2(s * .62f, s * .26f), c + new Vector2(-s * .58f, s * .26f), col, w * .9f);
                DrawLine(c + new Vector2(-s * .22f, s * .56f), c + new Vector2(-s * .6f, s * .26f), col, w * .9f);
                break;
            case InteractiveInput.Deke: // zig-zag wave
                DrawPolyline(new[] {
                    c + new Vector2(-s * .75f, s * .28f), c + new Vector2(-s * .22f, -s * .42f),
                    c + new Vector2(s * .25f, s * .38f), c + new Vector2(s * .75f, -s * .28f)
                }, col, w);
                break;
            case InteractiveInput.Lb: // shield
                DrawPolyline(new[] {
                    c + new Vector2(0, -s * .65f), c + new Vector2(s * .58f, -s * .38f),
                    c + new Vector2(s * .48f, s * .24f), c + new Vector2(0, s * .68f),
                    c + new Vector2(-s * .48f, s * .24f), c + new Vector2(-s * .58f, -s * .38f),
                    c + new Vector2(0, -s * .65f)
                }, col, w);
                break;
            case InteractiveInput.Lift: // angled stick lift
                DrawLine(c + new Vector2(-s * .55f, s * .55f), c + new Vector2(s * .45f, -s * .45f), col, w);
                DrawLine(c + new Vector2(s * .1f, -s * .55f), c + new Vector2(s * .5f, -s * .5f), col, w);
                DrawLine(c + new Vector2(s * .5f, -s * .5f), c + new Vector2(s * .55f, -s * .1f), col, w);
                break;
            case InteractiveInput.Pin: // board wall + impact
                DrawLine(c + new Vector2(s * .5f, -s * .65f), c + new Vector2(s * .5f, s * .65f), col, w * 1.25f);
                DrawLine(c + new Vector2(-s * .62f, 0), c + new Vector2(s * .2f, 0), col, w);
                DrawLine(c + new Vector2(-s * .1f, -s * .35f), c + new Vector2(s * .22f, 0), col, w);
                DrawLine(c + new Vector2(-s * .1f, s * .35f), c + new Vector2(s * .22f, 0), col, w);
                break;
            case InteractiveInput.Push or InteractiveInput.R3: // impact burst
                DrawCircle(c, s * .22f, col);
                for (int i = 0; i < 6; i++)
                {
                    float ang = Mathf.Tau * i / 6;
                    DrawLine(c + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * s * .38f,
                        c + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * s * .72f, col, w * .9f);
                }
                break;
            case InteractiveInput.Vision: // eye
                DrawArc(c + new Vector2(0, s * .28f), s * .82f, -Mathf.Pi * .76f, -Mathf.Pi * .24f, 12, col, w, true);
                DrawArc(c + new Vector2(0, -s * .28f), s * .82f, Mathf.Pi * .24f, Mathf.Pi * .76f, 12, col, w, true);
                DrawCircle(c, s * .22f, col);
                break;
            case InteractiveInput.Fight: // crossed bolts
                DrawLine(c + new Vector2(-s * .52f, -s * .52f), c + new Vector2(s * .52f, s * .52f), col, w);
                DrawLine(c + new Vector2(s * .52f, -s * .52f), c + new Vector2(-s * .52f, s * .52f), col, w);
                break;
            default: // subtle dot
                DrawCircle(c, s * .25f, col);
                break;
        }
    }

    public override void _Draw()
    {
        using var _prof = PerfMeter.Scope("кнопки-рисунок"); 
        var font=UiTheme.Bold??UiTheme.Semibold??ThemeDB.FallbackFont;
        float f=Fit,a=opacity;
        if(pauseShown)
        {
            var pr=PauseRect;var c=pr.GetCenter();float r=pr.Size.X/2;
            DrawCircle(c+new Vector2(0,2),r+1,new Color(0,0,0,.35f));
            DrawCircle(c,r,new Color(.03f,.06f,.12f,.78f));
            DrawArc(c,r,0,Mathf.Tau,28,new Color(1,1,1,.26f),1.4f,true);
            DrawArc(c,r-1.5f,-Mathf.Pi*.82f,-Mathf.Pi*.18f,14,new Color(1,1,1,.18f),1.1f,true);
            DrawStyleBox(UiTheme.Flat(Colors.White,2,0,0),new Rect2(c+new Vector2(-6,-8),new Vector2(4.2f,16)));
            DrawStyleBox(UiTheme.Flat(Colors.White,2,0,0),new Rect2(c+new Vector2(1.8f,-8),new Vector2(4.2f,16)));
        }
        var shadow=new Color(0,0,0,.65f);
        void Text(Vector2 center,string text,int size,Color color,float width)
        {
            var pos=new Vector2(center.X-width/2,center.Y+size*.36f);
            DrawStringOutline(font,pos,text,HorizontalAlignment.Center,width,size,2,shadow);
            DrawString(font,pos,text,HorizontalAlignment.Center,width,size,color);
        }
        // the skating stick: dark frosted halo under crisp dashed ring so it reads on bright ice too
        float sr=StickRadius;
        if(active.Contains(Move))
        {
            var o=stickOrigin??FixedStick;
            DrawCircle(o,sr,new Color(.03f,.06f,.12f,.26f*a));
            DrawArc(o,sr,0,Mathf.Tau,40,new Color(1,1,1,.55f*a),1.8f,true);
            var knob=o+stick*sr;
            DrawCircle(knob+new Vector2(0,2),24,new Color(0,0,0,.35f*a));
            DrawCircle(knob,23,new Color(1,1,1,.46f*a));
            DrawArc(knob,23,0,Mathf.Tau,28,new Color(UiTheme.Primary,.85f*a),1.8f,true);
        }
        else
        {
            var c=floating?new Vector2(lefty?Size.X-20-56:20+56,Size.Y-24-56):FixedStick;
            DrawCircle(c,56,new Color(.03f,.06f,.12f,(floating?.14f:.24f)*a));
            Dashed(c,56,new Color(1,1,1,(floating?.5f:.65f)*a));
            // subtle cardinal arrows
            var chev=new Color(1,1,1,(floating?.38f:.52f)*a);
            DrawCircle(c+new Vector2(0,-38),2.2f,chev);DrawCircle(c+new Vector2(0,38),2.2f,chev);
            DrawCircle(c+new Vector2(-38,0),2.2f,chev);DrawCircle(c+new Vector2(38,0),2.2f,chev);
            Text(c,"СТИК",9,new Color(1,1,1,(floating?.78f:.88f)*a),112);
        }
        // the skill stick: darker outer halo + bright ice-cyan dashes so it stays visible over white ice
        if(skillEnabled&&SkillZone(f) is {Size.X:>0} zone)
        {
            if(active.Contains(Skill))
            {
                DrawCircle(skillOrigin,SkillRadius,new Color(.03f,.08f,.14f,.30f*a));
                DrawArc(skillOrigin,SkillRadius,0,Mathf.Tau,40,new Color(UiTheme.Primary,.8f*a),1.8f,true);
                var knob=skillOrigin+skill*SkillRadius;
                DrawCircle(knob,23,new Color(UiTheme.Primary,.55f*a));
                DrawArc(knob,23,0,Mathf.Tau,28,new Color(Colors.White,.8f*a),1.5f,true);
            }
            else
            {
                var c=new Vector2(lefty?zone.Position.X+8+56:zone.End.X-8-56,Size.Y-40-56);
                DrawCircle(c,56,new Color(.02f,.08f,.15f,.18f*a));
                Dashed(c,56,new Color(UiTheme.Primary,.72f*a));
                bool explain=!skillUsed&&Time.GetTicksMsec()<skillHintUntil;
                Text(c+new Vector2(0,explain?-14:0),"КЛЮШКА",9,new Color(Color.FromHtml("#9ee6ff"),.92f*a),112);
                if(explain)
                {
                    Text(c+new Vector2(0,2),"назад-вперёд — щелчок",8,new Color(1,1,1,.78f*a),112);
                    Text(c+new Vector2(0,14),"рывок вперёд — кистевой",8,new Color(1,1,1,.78f*a),112);
                    Text(c+new Vector2(0,26),"вбок — финт",8,new Color(1,1,1,.78f*a),112);
                }
            }
        }
        // the action cluster: frosted dark-glass circles + category tint + vector icon + crisp label
        foreach(var (action,s,label) in Spots())
        {
            var r=Box(s,f);var c=r.GetCenter();bool on=active.Contains(ButtonBase+action);
            float rad=(r.Size.X/2)*(on?.93f:1f);
            bool shot=action==InteractiveInput.Shoot,extra=action>=InteractiveInput.Poke;
            var (tint,rimCol)=CategoryStyle(action);
            float baseAlpha=solid?.78f:shot?.68f:extra?.56f:.60f;
            Color darkBase=new Color(.025f,.055f,.11f,baseAlpha*a);
            Color tintFill=on?new Color(tint,.58f*a):darkBase.Lerp(new Color(tint,baseAlpha*a),shot?.52f:.16f);
            Color rim=on?Colors.White:new Color(rimCol,(shot?.92f:extra?.62f:.75f)*a);

            // soft drop shadow
            DrawCircle(c+new Vector2(0,on?1:2.5f),rad+1,new Color(0,0,0,(on?.25f:.38f)*a));
            // frosted disc
            DrawCircle(c,rad,tintFill);
            // top specular sheen
            DrawArc(c,rad-2,-Mathf.Pi*.82f,-Mathf.Pi*.18f,16,new Color(1,1,1,(on?.45f:.20f)*a),Math.Max(1.2f,rad*.055f),true);
            // crisp outer rim
            DrawArc(c,rad,0,Mathf.Tau,36,rim,shot?2.1f:1.5f,true);

            // vector icon above short label (when circle is large enough)
            bool showIcon=rad>=19;
            if(showIcon)
            {
                var iconCol=new Color(on?Colors.White:rimCol.Lightened(.18f),.95f*a);
                DrawActionIcon(action,c+new Vector2(0,-rad*.24f),rad*(shot?.28f:.27f),iconCol);
            }
            int size=(int)Math.Round(Math.Clamp(rad*(shot?.27f:extra?.31f:.32f),8,13));
            Text(showIcon?c+new Vector2(0,rad*.30f):c,label,size,new Color(1,1,1,(on?1f:.96f)*a),rad*2-6);

            if(IsDekeSwipe(ButtonBase+action))
            {
                var dim=new Color(rimCol,.65f*a);int t=Math.Max(6,(int)(rad*.19f));
                DrawString(font,c+new Vector2(-t/2f,-rad+t+1),"▲",HorizontalAlignment.Left,-1,t,dim);
                DrawString(font,c+new Vector2(-t/2f,rad-2),"▼",HorizontalAlignment.Left,-1,t,dim);
                DrawString(font,c+new Vector2(-rad+3,t*.36f),"◀",HorizontalAlignment.Left,-1,t,dim);
                DrawString(font,c+new Vector2(rad-t-2,t*.36f),"▶",HorizontalAlignment.Left,-1,t,dim);
                if(swipeFlash!=null)
                {
                    var tw=font.GetStringSize(swipeFlash,fontSize:10).X+14;var box=new Rect2(c.X-tw/2,r.Position.Y-24,tw,19);
                    DrawStyleBox(UiTheme.Flat(new Color(.02f,.05f,.10f,.88f),99,0,0,new Color(UiTheme.Primary,.6f),1),box);
                    Text(box.GetCenter(),swipeFlash,10,UiTheme.Primary,tw);
                }
            }
        }
        // the draw: prominent ice-glass pill left of the cluster
        if(faceoff&&passEnabled)
        {
            var r=FaceoffRect(f);bool on=active.Contains(ButtonBase+InteractiveInput.Faceoff);
            var sb=UiTheme.Flat(new Color(on?UiTheme.Primary:new Color(.03f,.09f,.18f),(on?.85f:.78f)*a),16,0,0,new Color(UiTheme.Primary,.92f*a),2);
            sb.ShadowColor=new Color(0,0,0,.38f);sb.ShadowSize=8;
            DrawStyleBox(sb,r);
            Text(r.GetCenter(),"ВБРАСЫВАНИЕ",(int)Math.Clamp(r.Size.Y*.21f,10,13),Colors.White,r.Size.X-8);
        }
        // the bench's calls: solid dark-glass pills with category status dots so they pop cleanly over the crowd
        foreach(var (region,box,label,enabled) in CallRects())
        {
            bool on=active.Contains(region);float k=enabled?1:.45f;int idx=region-CallBase;
            Color dot=idx==0?UiTheme.Primary:idx==1?(pulled?UiTheme.Accent:UiTheme.Good):UiTheme.Gold;
            var sb=UiTheme.Flat(new Color(on?dot:new Color(.03f,.06f,.12f),(on?.65f:.76f)*k),13,0,0,new Color(1,1,1,(on?.75f:.20f)*k),1);
            sb.ShadowColor=new Color(0,0,0,.32f);sb.ShadowSize=6;
            DrawStyleBox(sb,box);
            DrawCircle(new Vector2(box.Position.X+8,box.GetCenter().Y),2.8f,new Color(dot,k));
            Text(box.GetCenter()+new Vector2(3,0),label,11,new Color(1,1,1,.95f*k),box.Size.X-14);
        }
    }
    private void Dashed(Vector2 c,float r,Color color)
    {
        const int n=28;for(int i=0;i<n;i+=1){if(i%2==1)continue;float a0=Mathf.Tau*i/n,a1=Mathf.Tau*(i+1)/n;DrawArc(c,r,a0,a1,3,color,1.5f,true);}
    }
}
