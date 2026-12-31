using System;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The scene after the final siren over the 3D match (LiveScene3D's outro with its captions): a match over, the 3D view
/// on and matchOutro set, Rink3DView plays MatchOutro before the match's report opens; the chapter over the picture,
/// whose moment it is (the star, the captain with the Cup, the team) and «К итогам матча ▸».
/// </summary>
internal partial class InteractivePeriod
{
    private Control? outroOverlay; private Label? outroChapter, outroName, outroSub; private PanelContainer? outroCard; private StyleBoxFlat? outroCardStyle;
    private Godot.Button? outroSkip;
    private bool outroWaiting, outroTried;
    internal bool OutroRunning => rink3d != null && rink3d.OutroActive;

    /// <summary>The scene is wanted: a match just over, the 3D view, matchOutro on.</summary>
    private bool OutroWanted() => match && view3d && !failed && Ended && PreviewSettingsStore.Open().Get("matchOutro") == "true";
    /// <summary>At the final siren: true while the scene holds the report back.</summary>
    private bool MaybeStartOutro()
    {
        if (outroTried) return outroWaiting;
        outroTried = true;
        if (!CleanByDefault || !OutroWanted()) return false;
        return StartOutro();
    }
    private bool StartOutro()
    {
        JsonObject? spec, roster;
        try { spec = game.OutroSpec(); roster = game.IntroRoster(); } catch (Exception) { return false; }
        if (spec == null) return false;
        PushFrame3D();
        bool flip = state["flip"] is JsonValue fv && fv.TryGetValue<bool>(out bool f) && f;
        if (!rink3d.BeginOutro(spec, roster, flip)) return false;
        BuildOutroOverlay(); outroOverlay!.Visible = true; outroWaiting = true;
        rink3d.OutroEnded -= OutroFinished; rink3d.OutroEnded += OutroFinished;
        UpdateOutroOverlay();
        return true;
    }
    /// <summary>Over (played out or skipped): the picture stays on its last moment, the report opens over it.</summary>
    private void OutroFinished()
    {
        if (!outroWaiting) return;
        outroWaiting = false; if (outroOverlay != null) outroOverlay.Visible = false;
        if (match && !resultOpened) { resultOpened = true; OpenReport(); }
    }
    private void SkipOutro() { if (rink3d.OutroActive) rink3d.EndOutro(); else OutroFinished(); }
    /// <summary>Space, Enter or the pad's A skips the scene (Esc still leaves).</summary>
    private bool OutroInput(InputEvent e)
    {
        if (!outroWaiting) return false;
        bool skip = (e is InputEventKey k && k.Pressed && !k.Echo && (k.Keycode is Key.Space or Key.Enter or Key.KpEnter || k.PhysicalKeycode is Key.Space or Key.Enter))
            || (e is InputEventJoypadButton j && j.Pressed && j.ButtonIndex == JoyButton.A)
            || (e is InputEventScreenTouch t && t.Pressed && t.DoubleTap);
        if (!skip) return false;
        SkipOutro(); GetViewport().SetInputAsHandled(); return true;
    }
    /// <summary>Each frame while it runs: held by a window over it; the captions follow it.</summary>
    private void OutroProcess()
    {
        if (!outroWaiting) return;
        if (!rink3d.OutroActive) { OutroFinished(); return; }
        rink3d.OutroHold = report != null || liveGoalReplay != null || ModalOpen || exit.Visible;
        UpdateOutroOverlay();
    }

    private void BuildOutroOverlay()
    {
        if (outroOverlay != null) return;
        outroOverlay = new Control { Name = "OutroOverlay", MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        outroOverlay.SetAnchorsPreset(LayoutPreset.FullRect);
        rinkArea.AddChild(outroOverlay);
        // the chapter over the picture (top left) and the way on to the report (top right)
        var top = new MarginContainer { Name = "OutroTop", MouseFilter = MouseFilterEnum.Ignore };
        top.SetAnchorsPreset(LayoutPreset.TopWide);
        foreach (var side in new[] { "left", "right", "top" }) top.AddThemeConstantOverride("margin_" + side, 12);
        outroOverlay.AddChild(top);
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; top.AddChild(row);
        var chip = new PanelContainer { Name = "OutroChapterChip", MouseFilter = MouseFilterEnum.Ignore };
        chip.AddThemeStyleboxOverride("panel", Box(new Color(0, 0, 0, .55f), new Color(1, 1, 1, .12f), 6));
        outroChapter = Label("", 13, Ice, true); outroChapter.Name = "OutroChapter"; outroChapter.AutowrapMode = TextServer.AutowrapMode.Off; outroChapter.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        chip.AddChild(outroChapter); row.AddChild(chip);
        row.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        outroSkip = Button("К итогам матча ▸"); outroSkip.Name = "OutroSkip"; outroSkip.FocusMode = FocusModeEnum.None; outroSkip.Pressed += SkipOutro;
        row.AddChild(outroSkip);
        // whose moment it is (bottom left): a stripe of the winners' colour, the name (or the team), the team (or the line)
        var bottom = new MarginContainer { Name = "OutroBottom", MouseFilter = MouseFilterEnum.Ignore };
        bottom.SetAnchorsPreset(LayoutPreset.BottomLeft); bottom.GrowVertical = GrowDirection.Begin;
        foreach (var side in new[] { "left", "bottom" }) bottom.AddThemeConstantOverride("margin_" + side, 14);
        outroOverlay.AddChild(bottom);
        outroCard = new PanelContainer { Name = "OutroCard", MouseFilter = MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(240, 0) };
        outroCardStyle = Box(new Color(.03f, .06f, .1f, .82f), new Color(1, 1, 1, .1f), 10); outroCardStyle.BorderWidthLeft = 5;
        outroCard.AddThemeStyleboxOverride("panel", outroCardStyle);
        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; col.AddThemeConstantOverride("separation", 2); outroCard.AddChild(col);
        outroName = Label("", 20, Text, true); outroName.Name = "OutroName"; outroName.AutowrapMode = TextServer.AutowrapMode.Off;
        outroSub = Label("", 12, Muted); outroSub.Name = "OutroSub"; outroSub.AutowrapMode = TextServer.AutowrapMode.Off;
        col.AddChild(outroName); col.AddChild(outroSub);
        bottom.AddChild(outroCard);
    }
    private void UpdateOutroOverlay()
    {
        if (outroOverlay == null || outroChapter == null || rink3d.OutroPlan is not MatchOutro.Plan plan) return;
        var ch = rink3d.OutroChapter!; var shot = rink3d.OutroShot;
        outroChapter.Text = ch.Title.ToUpperInvariant();
        string? whoId = ch.Who ?? (shot is { Kind: "star" or "lift" or "lap" } ? shot.Id : null);
        var who = whoId != null ? metadata["players"]?[whoId] as JsonObject : null;
        int w = plan.Spec.Winner; string team = Str(metadata[w == 1 ? "away" : "home"]?["name"], w == 1 ? "Гости" : "Хозяева");
        if (who != null)
        {
            string number = who["number"] is JsonValue nv ? nv.ToJsonString().Trim('"') : "";
            outroName!.Text = (number.Length > 0 && number != "null" ? "#" + number + " " : "") + Str(who["name"], "Игрок");
        }
        else outroName!.Text = team;
        string? sub = ch.Sub ?? (who != null ? team : null);
        outroSub!.Text = sub ?? ""; outroSub.Visible = sub != null;
        outroCardStyle!.BorderColor = rink.KitFor(w).Jersey; outroCardStyle.BorderWidthTop = outroCardStyle.BorderWidthRight = outroCardStyle.BorderWidthBottom = 0;
    }

    /// <summary>Smoke: the scene with the real roster and the last frame (Rink3DView.OutroSmoke), then over the period screen: it
    /// starts at the siren, holds the report back, captions it, skips on to the report.</summary>
    private void OutroSmoke()
    {
        bool was = view3d; SetView3D(true);
        if (report != null) CloseReport();
        var roster = game.IntroRoster();
        bool flip = state["flip"] is JsonValue fv && fv.TryGetValue<bool>(out bool f) && f;
        GD.Print("3D outro: ", rink3d.OutroSmoke(roster, flip));
        var spec = game.OutroSpec() ?? throw new Exception("No outro spec at the end of the match");
        if (spec["winner"] is null || spec["kind"] is null) throw new Exception("Outro spec: " + spec.ToJsonString());
        resultOpened = false;
        if (!StartOutro()) throw new Exception("Outro did not start over the period");
        var plan = rink3d.OutroPlan!;
        rink3d.SeekOutro(plan.T.Mob - 1); UpdateOutroOverlay();
        if (outroChapter?.Text.Length is not > 0 || outroName!.Text.Length == 0) throw new Exception("Outro caption missing");
        _Process(.1); if (report != null) throw new Exception("The report opened during the outro");
        SkipOutro(); if (OutroRunning || outroOverlay!.Visible || report == null) throw new Exception("Outro skip did not hand over to the report");
        CloseReport(); rink3d.ClearOutro();
        SetView3D(was);
    }
    /// <summary>The review pictures: the scene over the period screen at `t` s (a negative t ends it).</summary>
    internal bool OutroForCapture(double t, JsonObject? spec = null)
    {
        if (t < 0) { rink3d.OutroHold = false; if (rink3d.OutroShown) { rink3d.ClearOutro(); outroWaiting = false; if (outroOverlay != null) outroOverlay.Visible = false; } ApplyViewSettings(PreviewSettingsStore.Open()); return true; }
        if (!rink3d.OutroShown)
        {
            SetView3D(true);
            var roster = game.IntroRoster(); bool flip = state["flip"] is JsonValue fv && fv.TryGetValue<bool>(out bool f) && f;
            PushFrame3D();
            if (!rink3d.BeginOutro(spec ?? game.OutroSpec(), roster, flip)) return false;
            BuildOutroOverlay(); outroOverlay!.Visible = true;
        }
        rink3d.OutroHold = true; rink3d.SeekOutro(t); UpdateOutroOverlay(); return true;
    }
    /// <summary>The moments the review pictures show (a Cup final over the current frame): the mob at the goalie, the handshake
    /// line, the Cup lifted, the champions' photo.</summary>
    internal double[] OutroMomentsForCapture()
    {
        var spec = new JsonObject { ["winner"] = 0, ["kind"] = "cup", ["score"] = new JsonArray(3, 2), ["series"] = new JsonArray(4, 3), ["cup"] = "Кубок Гагарина", ["season"] = "2026/27" };
        var roster = game.IntroRoster(); bool flip = state["flip"] is JsonValue fv && fv.TryGetValue<bool>(out bool f) && f;
        SetView3D(true); PushFrame3D();
        var star = (roster["roster"] as JsonArray)?.OfType<JsonObject>().FirstOrDefault(o => o["side"]?.GetValue<int>() == 0 && o["goalie"]?.GetValue<bool>() != true)?["id"]?.GetValue<string>();
        if (star != null) spec["star"] = star;
        if (!rink3d.BeginOutro(spec, roster, flip) || rink3d.OutroPlan is not MatchOutro.Plan plan) return Array.Empty<double>();
        BuildOutroOverlay(); outroOverlay!.Visible = true; rink3d.OutroHold = true;
        var T = plan.T;
        return new[] { 2.4, plan.Line != null ? (plan.Line.T0 + plan.Line.T1) / 2 : T.Mob, T.Lift + 1.2, T.Photo + 2 };
    }
}
