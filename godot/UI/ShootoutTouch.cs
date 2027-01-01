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
    private bool lefty, skillEnabled, passEnabled, simple;
    internal void SetLefty(bool value){lefty=value;QueueRedraw();}
    internal void SetSkillEnabled(bool value){skillEnabled=value;QueueRedraw();}
    /// <summary>Compact mobile mode: only 2 large thumb-friendly buttons (Shoot + Pass/Switch/Faceoff) and no outer arc clutter.</summary>
    internal void SetSimple(bool value){if(simple==value)return;simple=value;QueueRedraw();}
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
        string alpha=settings.Get("touchAlpha");opacity=alpha=="faint"?.45f:alpha=="solid"?1f:.82f;solid=alpha=="solid";
        floating=settings.Get("touchStick")!="fixed";
        simple=settings.Get("touchSimple")=="true";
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
        if(simple)
        {
            // Minimalist mobile mode: 2 big, spaced, zero-clutter buttons (Shoot + Pass/Switch).
            yield return (InteractiveInput.Shoot,new Spot(shiftX,shiftY,92*K),shootLabel);
            if(passEnabled)yield return (InteractiveInput.Pass,Arc(Math.PI,112*K,70),passLabel);
            yield break;
        }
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
            if(!callsEnabled||!passEnabled||simple)return false;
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
    internal void SetStick(Vector2 value){if(active.Contains(Move)&&stick.DistanceSquaredTo(value)<.0025f)return;stick=value;active.Add(Move);QueueRedraw();}
    internal void SetSkill(Vector2 origin,Vector2 value){if(active.Contains(Skill)&&skillOrigin.DistanceSquaredTo(origin)<.25f&&skill.DistanceSquaredTo(value)<.0025f)return;skillOrigin=origin;skill=value;active.Add(Skill);skillUsed=true;QueueRedraw();}
    internal void SetActive(int region,bool value){if(value)active.Add(region);else active.Remove(region);if(region==Move&&!value){stick=Vector2.Zero;stickOrigin=null;}if(region==Skill&&!value)skill=Vector2.Zero;if(region==Skill&&value)skillUsed=true;QueueRedraw();}
    internal void SetState(Vector2 value,bool sprint,bool shoot,bool deke){stick=value;stickOrigin=null;active.Clear();skill=Vector2.Zero;QueueRedraw();}
    public override void _Process(double delta)
    {
        if(swipeFlash!=null&&Time.GetTicksMsec()-swipeAt>520){swipeFlash=null;QueueRedraw();}
        if(!skillHintGone&&Time.GetTicksMsec()>=skillHintUntil){skillHintGone=true;QueueRedraw();}
    }
    private ulong skillHintUntil=Time.GetTicksMsec()+9000;private bool skillUsed,skillHintGone;

    // ---- drawing: modern matte-obsidian broadcast game-pad aesthetic (no cartoon outlines, bold silhouettes, sleek dock) ----
    private static (Color Accent, Color Glow, bool Solid) CategoryStyle(int action) => action switch
    {
        InteractiveInput.Shoot => (Color.FromHtml("#f03e4d"), Color.FromHtml("#ff6b77"), true),
        InteractiveInput.Sprint or InteractiveInput.Hustle => (Color.FromHtml("#22c98c"), Color.FromHtml("#5ef2b8"), false),
        InteractiveInput.Pin or InteractiveInput.Push or InteractiveInput.R3 => (Color.FromHtml("#f59e0b"), Color.FromHtml("#fcd34d"), false),
        InteractiveInput.Fight or InteractiveInput.O => (Color.FromHtml("#eab308"), Color.FromHtml("#fde047"), false),
        InteractiveInput.Vision => (Color.FromHtml("#94a3b8"), Color.FromHtml("#e2e8f0"), false),
        _ => (Color.FromHtml("#38bdf8"), Color.FromHtml("#7dd3fc"), false),
    };

    private static StyleBoxFlat? _iconBar, _hintPill;
    private static readonly bool MobileDraw = OS.HasFeature("mobile");
    private static StyleBoxFlat? _swipePill, _faceoffBg, _callActive;
    private (int Region, Rect2 Box, string Label, bool Enabled)[] _callCache = Array.Empty<(int, Rect2, string, bool)>();
    private (bool Shown, bool Pulled, bool To, bool Lefty, float W, float H) _callCacheKey;
    private (int Region, Rect2 Box, string Label, bool Enabled)[] CachedCallRects()
    {
        var key = (CallsShown, pulled, timeoutAvailable, lefty, Size.X, Size.Y);
        if (key == _callCacheKey) return _callCache;
        _callCacheKey = key;
        _callCache = CallRects().ToArray();
        return _callCache;
    }
    private void DrawActionIcon(int action, Vector2 c, float s, Color col)
    {
        float w = Math.Max(1.6f, s * .24f);
        _iconBar ??= UiTheme.Flat(col, 2, 0, 0);
        switch (action)
        {
            case InteractiveInput.Shoot: // bold flying puck silhouette with tapered speed bars
                _iconBar.BgColor = new Color(col, .55f);
                DrawStyleBox(_iconBar, new Rect2(c + new Vector2(-s * 1.02f, -s * .44f), new Vector2(s * .68f, w * .9f)));
                _iconBar.BgColor = new Color(col, .8f);
                DrawStyleBox(_iconBar, new Rect2(c + new Vector2(-s * .85f, s * .02f), new Vector2(s * .55f, w * .9f)));
                DrawCircle(c + new Vector2(s * .35f, -s * .02f), s * .48f, col);
                DrawCircle(c + new Vector2(s * .35f, -s * .02f), s * .22f, new Color(0, 0, 0, .28f));
                break;
            case InteractiveInput.Sprint or InteractiveInput.Hustle: // bold double chevron arrows
                for (int k = 0; k < 2; k++)
                {
                    float ox = (k - .48f) * s * .62f;
                    DrawPolyline(new[] { c + new Vector2(ox - s * .30f, -s * .52f), c + new Vector2(ox + s * .26f, 0), c + new Vector2(ox - s * .30f, s * .52f) }, col, w, true);
                }
                break;
            case InteractiveInput.Pass: // solid crisp arrow
                DrawLine(c + new Vector2(-s * .72f, 0), c + new Vector2(s * .35f, 0), col, w, true);
                DrawColoredPolygon(new[] { c + new Vector2(s * .16f, -s * .48f), c + new Vector2(s * .82f, 0), c + new Vector2(s * .16f, s * .48f) }, col);
                break;
            case InteractiveInput.Swap: // bold bidirectional swap
                DrawLine(c + new Vector2(-s * .65f, -s * .28f), c + new Vector2(s * .35f, -s * .28f), col, w * .85f, true);
                DrawColoredPolygon(new[] { c + new Vector2(s * .22f, -s * .60f), c + new Vector2(s * .72f, -s * .28f), c + new Vector2(s * .22f, s * .04f) }, col);
                DrawLine(c + new Vector2(s * .65f, s * .28f), c + new Vector2(-s * .35f, s * .28f), col, w * .85f, true);
                DrawColoredPolygon(new[] { c + new Vector2(-s * .22f, -s * .04f), c + new Vector2(-s * .72f, s * .28f), c + new Vector2(-s * .22f, s * .60f) }, col);
                break;
            case InteractiveInput.Deke: // bold rounded zig-zag
                DrawPolyline(new[] {
                    c + new Vector2(-s * .78f, s * .26f), c + new Vector2(-s * .24f, -s * .46f),
                    c + new Vector2(s * .24f, s * .42f), c + new Vector2(s * .78f, -s * .28f)
                }, col, w, true);
                break;
            case InteractiveInput.Lb: // filled modern shield silhouette
                DrawColoredPolygon(new[] {
                    c + new Vector2(0, -s * .68f), c + new Vector2(s * .58f, -s * .40f),
                    c + new Vector2(s * .46f, s * .26f), c + new Vector2(0, s * .68f),
                    c + new Vector2(-s * .46f, s * .26f), c + new Vector2(-s * .58f, -s * .40f)
                }, new Color(col, .9f));
                DrawLine(c + new Vector2(0, -s * .34f), c + new Vector2(0, s * .26f), new Color(.03f, .07f, .14f, .65f), w * .65f);
                break;
            case InteractiveInput.Lift: // bold angled stick + motion spark
                DrawLine(c + new Vector2(-s * .58f, s * .56f), c + new Vector2(s * .44f, -s * .46f), col, w, true);
                DrawColoredPolygon(new[] { c + new Vector2(s * .08f, -s * .56f), c + new Vector2(s * .62f, -s * .62f), c + new Vector2(s * .56f, -s * .08f) }, col);
                break;
            case InteractiveInput.Pin: // thick wall + solid impact wedge
                _iconBar.BgColor = col;
                DrawStyleBox(_iconBar, new Rect2(c + new Vector2(s * .42f, -s * .66f), new Vector2(w * 1.1f, s * 1.32f)));
                DrawLine(c + new Vector2(-s * .70f, 0), c + new Vector2(s * .06f, 0), col, w, true);
                DrawColoredPolygon(new[] { c + new Vector2(-s * .08f, -s * .40f), c + new Vector2(s * .32f, 0), c + new Vector2(-s * .08f, s * .40f) }, col);
                break;
            case InteractiveInput.Push or InteractiveInput.R3: // solid shoulder/impact core + ring
                DrawCircle(c, s * .34f, col);
                DrawArc(c, s * .66f, 0, Mathf.Tau, 18, new Color(col, .75f), Math.Max(1.3f, w * .72f), true);
                break;
            case InteractiveInput.Vision: // solid sleek eye
                DrawArc(c + new Vector2(0, s * .36f), s * .88f, -Mathf.Pi * .76f, -Mathf.Pi * .24f, 14, col, w * .85f, true);
                DrawArc(c + new Vector2(0, -s * .36f), s * .88f, Mathf.Pi * .24f, Mathf.Pi * .76f, 14, col, w * .85f, true);
                DrawCircle(c, s * .28f, col);
                break;
            case InteractiveInput.Fight: // bold crossed stripes
                DrawLine(c + new Vector2(-s * .50f, -s * .50f), c + new Vector2(s * .50f, s * .50f), col, w, true);
                DrawLine(c + new Vector2(s * .50f, -s * .50f), c + new Vector2(-s * .50f, s * .50f), col, w, true);
                break;
            default:
                DrawCircle(c, s * .30f, col);
                break;
        }
    }

    private static StyleBoxFlat? _pauseBg,_dockBg,_pauseBar;

    public override void _Draw()
    {
        using var _prof = PerfMeter.Scope("кнопки-рисунок"); 
        var font=UiTheme.Bold??UiTheme.Semibold??ThemeDB.FallbackFont;
        var semi=UiTheme.Semibold??font;
        float f=Fit,a=opacity;
        if(pauseShown)
        {
            var pr=PauseRect;var c=pr.GetCenter();
            _pauseBg??=UiTheme.Flat(new Color(.035f,.065f,.125f,.88f),99,0,0,new Color(1,1,1,.16f),1);
            _pauseBg.BgColor=new Color(.03f,.06f,.12f,.88f*a);
            if(!MobileDraw){_pauseBg.ShadowColor=new Color(0,0,0,.40f*a);_pauseBg.ShadowSize=10;_pauseBg.ShadowOffset=new Vector2(0,3);}
            DrawStyleBox(_pauseBg,pr);
            _pauseBar??=UiTheme.Flat(Colors.White,2,0,0);
            DrawStyleBox(_pauseBar,new Rect2(c+new Vector2(-5.5f,-7.5f),new Vector2(3.8f,15)));
            DrawStyleBox(_pauseBar,new Rect2(c+new Vector2(1.7f,-7.5f),new Vector2(3.8f,15)));
        }
        // Clean modern text — NO cartoon black outline; crisp dark fills handle contrast!
        void CleanText(Font tf,Vector2 center,string text,int size,Color color,float width)
        {
            var pos=new Vector2(center.X-width/2,center.Y+size*.35f);
            DrawString(tf,pos,text,HorizontalAlignment.Center,width,size,color);
        }
        void HaloText(Vector2 center,string text,int size,Color color,float width)
        {
            var pos=new Vector2(center.X-width/2,center.Y+size*.35f);
            DrawString(font,pos+new Vector2(0,1),text,HorizontalAlignment.Center,width,size,new Color(0,0,0,.55f));
            DrawString(font,pos,text,HorizontalAlignment.Center,width,size,color);
        }
        // the skating stick: minimalist corner-arc ring (no cluttered dashed circle)
        float sr=StickRadius;
        if(active.Contains(Move))
        {
            var o=stickOrigin??FixedStick;
            DrawCircle(o,sr,new Color(.03f,.07f,.14f,.24f*a));
            DrawArc(o,sr,0,Mathf.Tau,MobileDraw?24:36,new Color(1,1,1,.58f*a),2.0f,true);
            var knob=o+stick*sr;
            DrawCircle(knob+new Vector2(0,2),22,new Color(0,0,0,.38f*a));
            DrawCircle(knob,21,new Color(1,1,1,.88f*a));
            DrawCircle(knob,12,new Color(UiTheme.Primary,.95f*a));
        }
        else
        {
            var c=floating?new Vector2(lefty?Size.X-20-56:20+56,Size.Y-24-56):FixedStick;
            DrawCircle(c,52,new Color(.03f,.07f,.14f,(floating?.16f:.28f)*a));
            Brackets(c,52,new Color(1,1,1,(floating?.58f:.72f)*a));
            DrawCircle(c,15,new Color(1,1,1,(floating?.12f:.22f)*a));
            HaloText(c,"СТИК",9,new Color(1,1,1,(floating?.82f:.92f)*a),90);
        }
        // the skill stick: minimalist cyan corner arcs with dark backing nub
        if(skillEnabled&&SkillZone(f) is {Size.X:>0} zone)
        {
            if(active.Contains(Skill))
            {
                DrawCircle(skillOrigin,SkillRadius,new Color(.02f,.08f,.16f,.26f*a));
                DrawArc(skillOrigin,SkillRadius,0,Mathf.Tau,MobileDraw?24:36,new Color(UiTheme.Primary,.85f*a),2.0f,true);
                var knob=skillOrigin+skill*SkillRadius;
                DrawCircle(knob+new Vector2(0,2),22,new Color(0,0,0,.38f*a));
                DrawCircle(knob,21,new Color(UiTheme.Primary,.90f*a));
                DrawCircle(knob,11,new Color(Colors.White,.92f*a));
            }
            else
            {
                var c=new Vector2(lefty?zone.Position.X+8+56:zone.End.X-8-56,Size.Y-40-56);
                DrawCircle(c,48,new Color(.02f,.07f,.15f,.22f*a));
                Brackets(c,48,new Color(Color.FromHtml("#38bdf8"),.75f*a));
                bool explain=!skillUsed&&Time.GetTicksMsec()<skillHintUntil;
                if(explain)
                {
                    var pill=new Rect2(c.X-58,c.Y-26,116,52);
                    _hintPill ??= UiTheme.Flat(new Color(.02f,.05f,.11f,.78f),12,0,0,new Color(UiTheme.Primary,.35f),1);
                    DrawStyleBox(_hintPill,pill);
                    CleanText(font,c+new Vector2(0,-15),"КЛЮШКА",9,Color.FromHtml("#7dd3fc"),108);
                    CleanText(semi,c+new Vector2(0,-2),"назад-вперёд · щелчок",8,new Color(1,1,1,.88f),108);
                    CleanText(semi,c+new Vector2(0,9),"вперёд · кистевой",8,new Color(1,1,1,.88f),108);
                    CleanText(semi,c+new Vector2(0,20),"вбок · финт",8,new Color(1,1,1,.88f),108);
                }
                else
                {
                    DrawCircle(c,15,new Color(UiTheme.Primary,.16f*a));
                    HaloText(c,"КЛЮШКА",8,new Color(Color.FromHtml("#bae6fd"),.92f*a),88);
                }
            }
        }
        // the action cluster: hero crimson primary, sculpted matte-obsidian inner trio, sleek compact outer chips
        foreach(var (action,s,label) in Spots())
        {
            var r=Box(s,f);var c=r.GetCenter();bool on=active.Contains(ButtonBase+action);
            bool shot=action==InteractiveInput.Shoot,extra=action>=InteractiveInput.Poke;
            // visual disc: outer contextual actions render sleeker & smaller (84%) while keeping the full generous hitbox!
            float rad=(r.Size.X/2)*(extra?.84f:1f)*(on?.91f:1f);
            var (accent,glow,isHero)=CategoryStyle(action);

            if(isHero)
            {
                // Hero CTA button: crisp crimson body with subtle glow (skip feathered multi-ring overdraw on mobile)
                DrawCircle(c+new Vector2(0,2.5f),rad+2,new Color(0,0,0,.34f*a));
                if(!MobileDraw)DrawCircle(c,rad+3,new Color(accent,(on?.45f:.22f)*a));
                DrawCircle(c,rad,new Color(on?glow:accent,(on?.96f:.90f)*a));
                DrawArc(c,rad-1.8f,-Mathf.Pi*.82f,-Mathf.Pi*.18f,12,new Color(1,1,1,.40f*a),Math.Max(1.4f,rad*.06f),!MobileDraw);
                DrawArc(c,rad,0,Mathf.Tau,22,new Color(1,1,1,(on?.95f:.55f)*a),1.5f,!MobileDraw);
            }
            else
            {
                // Modern matte-obsidian disc: rich solid dark surface (high contrast on ice!) + colored accent rim
                float alpha=(extra?.82f:.86f)*a;
                DrawCircle(c+new Vector2(0,on?1:2f),rad+1,new Color(0,0,0,(on?.24f:.38f)*a));
                DrawCircle(c,rad,on?new Color(accent,.88f*a):new Color(.035f,.068f,.13f,alpha));
                if(!on&&!MobileDraw)
                {
                    DrawCircle(c,rad-1,new Color(accent,extra?.08f:.12f));
                    DrawArc(c,rad-1.6f,-Mathf.Pi*.80f,-Mathf.Pi*.20f,10,new Color(1,1,1,.14f*a),1.2f,true);
                }
                DrawArc(c,rad,0,Mathf.Tau,18,on?Colors.White:new Color(glow,(extra?.58f:.78f)*a),extra?1.3f:1.7f,!MobileDraw);
            }

            bool showIcon=rad>=17;
            if(showIcon)
            {
                Color iconCol=isHero?Colors.White:on?UiTheme.OnPrimary:glow;
                DrawActionIcon(action,c+new Vector2(0,-rad*.24f),rad*(isHero?.29f:.28f),new Color(iconCol,.98f*a));
            }
            int size=(int)Math.Round(Math.Clamp(rad*(isHero?.27f:extra?.31f:.31f),8,13));
            Color txtCol=isHero?Colors.White:on?UiTheme.OnPrimary:new Color(1,1,1,.96f*a);
            CleanText(font,showIcon?c+new Vector2(0,rad*.34f):c,label,size,txtCol,rad*2-4);

            if(IsDekeSwipe(ButtonBase+action))
            {
                var dim=new Color(glow,.62f*a);int t=Math.Max(6,(int)(rad*.17f));
                DrawString(semi,c+new Vector2(-t/2f,-rad+t+1),"▲",HorizontalAlignment.Left,-1,t,dim);
                DrawString(semi,c+new Vector2(-t/2f,rad-2),"▼",HorizontalAlignment.Left,-1,t,dim);
                DrawString(semi,c+new Vector2(-rad+3,t*.36f),"◀",HorizontalAlignment.Left,-1,t,dim);
                DrawString(semi,c+new Vector2(rad-t-2,t*.36f),"▶",HorizontalAlignment.Left,-1,t,dim);
                if(swipeFlash!=null)
                {
                    var tw=semi.GetStringSize(swipeFlash,fontSize:10).X+16;var box=new Rect2(c.X-tw/2,r.Position.Y-26,tw,20);
                    _swipePill??=UiTheme.Flat(new Color(.03f,.06f,.12f,.92f),99,0,0,new Color(UiTheme.Primary,.7f),1);
                    DrawStyleBox(_swipePill,box);
                    CleanText(font,box.GetCenter(),swipeFlash,10,UiTheme.Primary,tw);
                }
            }
        }
        // the draw: sleek solid cyan-obsidian pill left of the cluster
        if(faceoff&&passEnabled)
        {
            var r=FaceoffRect(f);bool on=active.Contains(ButtonBase+InteractiveInput.Faceoff);
            _faceoffBg??=UiTheme.Flat(new Color(.04f,.10f,.20f,.90f),99,0,0,UiTheme.Primary,2);
            _faceoffBg.BgColor=on?UiTheme.Primary:new Color(.04f,.10f,.20f,.90f*a);
            _faceoffBg.BorderColor=new Color(UiTheme.Primary,.92f*a);
            _faceoffBg.ShadowSize=MobileDraw?0:8;_faceoffBg.ShadowColor=new Color(0,0,0,.38f);
            DrawStyleBox(_faceoffBg,r);
            CleanText(font,r.GetCenter(),"ВБРАСЫВАНИЕ",(int)Math.Clamp(r.Size.Y*.20f,10,12),on?UiTheme.OnPrimary:Colors.White,r.Size.X-10);
        }
        // the bench's calls: ONE cohesive floating dark-glass tactical dock pill at the top right!
        var calls=CachedCallRects();
        if(calls.Length>0)
        {
            float left=calls[^1].Box.Position.X,right=calls[0].Box.End.X,top=calls[0].Box.Position.Y,h=calls[0].Box.Size.Y;
            if(left>right){float tmp=left;left=right;right=tmp;foreach(var cc in calls){if(cc.Box.Position.X<left)left=cc.Box.Position.X;if(cc.Box.End.X>right)right=cc.Box.End.X;}}
            var dock=new Rect2(left-4,top-2,right-left+8,h+4);
            _dockBg??=UiTheme.Flat(new Color(.03f,.055f,.11f,.84f),99,0,0,new Color(1,1,1,.14f),1);
            _dockBg.BgColor=new Color(.03f,.055f,.11f,.86f*a);
            _dockBg.ShadowSize=MobileDraw?0:8;_dockBg.ShadowColor=new Color(0,0,0,.34f*a);_dockBg.ShadowOffset=new Vector2(0,3);
            DrawStyleBox(_dockBg,dock);
            _callActive??=UiTheme.Flat(new Color(1,1,1,.25f),99,0,0,Colors.White,1);
            for(int i=0;i<calls.Length;i++)
            {
                var (region,box,label,enabled)=calls[i];
                bool on=active.Contains(region);float k=enabled?1:.42f;int idx=region-CallBase;
                Color dot=idx==0?UiTheme.Primary:idx==1?(pulled?UiTheme.Accent:UiTheme.Good):UiTheme.Gold;
                if(on){_callActive.BgColor=new Color(dot,.35f);_callActive.BorderColor=dot;DrawStyleBox(_callActive,box);}
                DrawCircle(new Vector2(box.Position.X+10,box.GetCenter().Y),2.8f,new Color(dot,k));
                CleanText(semi,box.GetCenter()+new Vector2(4,0),label,11,new Color(1,1,1,.94f*k),box.Size.X-16);
                if(i+1<calls.Length)DrawRect(new Rect2(box.Position.X-3.5f,box.Position.Y+6,1,box.Size.Y-12),new Color(1,1,1,.14f));
            }
        }
    }
    private void Brackets(Vector2 c,float r,Color color)
    {
        for(int i=0;i<4;i++)
        {
            float mid=i*Mathf.Pi/2+Mathf.Pi/4;
            DrawArc(c,r,mid-.42f,mid+.42f,8,color,1.8f,true);
        }
    }
}
