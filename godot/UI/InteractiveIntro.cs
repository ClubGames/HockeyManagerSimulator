using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using HockeyManagerSimulator.Game;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The teams' entrance over the 3D match (LiveScene3D's intro with its captions): before the opening faceoff of the
/// first period, with the 3D view on and matchIntro set, the match waits while Rink3DView plays MatchIntro; the chapter
/// over the picture, the close-up's card (number, name, role, team, this season's numbers) and «Пропустить ▸».
/// </summary>
internal partial class InteractivePeriod
{
    private static readonly System.Collections.Generic.Dictionary<string, string> ShotLabel = new() { ["goalie"] = "Вратарь", ["captain"] = "Капитан", ["leader"] = "Лидер команды" };
    private Control? introOverlay; private Label? introChapter, introName, introSub, introLine; private PanelContainer? introCard; private StyleBoxFlat? introCardStyle;
    private Godot.Button? introSkip;
    private bool introWaiting;
    internal bool IntroRunning => rink3d != null && rink3d.IntroActive;

    /// <summary>The entrance is wanted: the first period not started yet, the 3D view, matchIntro on (not under the smokes).</summary>
    private bool IntroWanted()
    {
        if (!match || !view3d || failed || Ended || Break) return false;
        if (Str(state["kind"]) is "so" or "ot3" or "ot5") return false;
        if ((state["period"]?.GetValue<int>() ?? 1) != 1 || (state["clock"]?.GetValue<double>() ?? 0) > .01) return false;
        return PreviewSettingsStore.Open().Get("matchIntro") == "true";
    }
    private void MaybeStartIntro()
    {
        if (Online && !onlineReadyForIntro) return; // (online: once the first picture is there, OnlineProcess)
        if (!CleanByDefault || !IntroWanted()) return;
        StartIntro();
    }
    private bool StartIntro()
    {
        JsonObject? roster;
        try { roster = game.IntroRoster(); } catch (Exception) { return false; }
        PushFrame3D();
        if (!rink3d.BeginIntro(roster)) return false;
        BuildIntroOverlay(); introOverlay!.Visible = true; introWaiting = true;
        rink3d.IntroEnded -= IntroFinished; rink3d.IntroEnded += IntroFinished;
        UpdateIntroOverlay();
        return true;
    }
    private void IntroFinished()
    {
        if (introWaiting) SessionTrail.Mark("матч: выход команд закончился");
        introWaiting = false; if (introOverlay != null) introOverlay.Visible = false;
        accumulator = 0; ClearInput();
    }
    private void SkipIntro() { if (rink3d.IntroActive) rink3d.EndIntro(); }
    /// <summary>The emulator run: past the entrance to the play itself (true when an entrance was running).</summary>
    internal bool SkipIntroForDevice() { if (!rink3d.IntroActive) return false; SkipIntro(); return true; }
    /// <summary>Space, Enter or the pad's A skips the entrance (Esc still pauses it).</summary>
    private bool IntroInput(InputEvent e)
    {
        if (!IntroRunning || paused) return false;
        bool skip = (e is InputEventKey k && k.Pressed && !k.Echo && (k.Keycode is Key.Space or Key.Enter or Key.KpEnter || k.PhysicalKeycode is Key.Space or Key.Enter))
            || (e is InputEventJoypadButton j && j.Pressed && j.ButtonIndex == JoyButton.A)
            || (e is InputEventScreenTouch t && t.Pressed && t.DoubleTap);
        if (!skip) return false;
        SkipIntro(); GetViewport().SetInputAsHandled(); return true;
    }
    /// <summary>Each frame while it runs: held by a pause or a window over it; the captions follow it.</summary>
    private bool IntroProcess()
    {
        if (!introWaiting) return false;
        if (!rink3d.IntroActive) { IntroFinished(); return false; }
        rink3d.IntroHold = paused || report != null || liveGoalReplay != null || ModalOpen;
        UpdateIntroOverlay();
        return true;
    }

    private void BuildIntroOverlay()
    {
        if (introOverlay != null) return;
        introOverlay = new Control { Name = "IntroOverlay", MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        introOverlay.SetAnchorsPreset(LayoutPreset.FullRect);
        rinkArea.AddChild(introOverlay);
        // the chapter over the picture (top left) and the skip button (top right)
        var top = new MarginContainer { Name = "IntroTop", MouseFilter = MouseFilterEnum.Ignore };
        top.SetAnchorsPreset(LayoutPreset.TopWide);
        foreach (var side in new[] { "left", "right", "top" }) top.AddThemeConstantOverride("margin_" + side, 12);
        introOverlay.AddChild(top);
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; top.AddChild(row);
        var chip = new PanelContainer { Name = "IntroChapterChip", MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        chip.AddThemeStyleboxOverride("panel", Box(new Color(0, 0, 0, .55f), new Color(1, 1, 1, .12f), 6));
        introChapter = Label("", 13, Ice, true); introChapter.Name = "IntroChapter"; introChapter.AutowrapMode = TextServer.AutowrapMode.Off; introChapter.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        chip.AddChild(introChapter); row.AddChild(chip);
        row.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        introSkip = Button("Пропустить ▸"); introSkip.Name = "IntroSkip"; introSkip.FocusMode = FocusModeEnum.None; introSkip.Pressed += SkipIntro;
        row.AddChild(introSkip);
        // the close-up's card (bottom left, over the pads' gap): a stripe of the team's colour, number and name, role · team, the season
        var bottom = new MarginContainer { Name = "IntroBottom", MouseFilter = MouseFilterEnum.Ignore };
        bottom.SetAnchorsPreset(LayoutPreset.BottomLeft); bottom.GrowVertical = GrowDirection.Begin;
        foreach (var side in new[] { "left", "bottom" }) bottom.AddThemeConstantOverride("margin_" + side, 14);
        introOverlay.AddChild(bottom);
        introCard = new PanelContainer { Name = "IntroCard", MouseFilter = MouseFilterEnum.Ignore, Visible = false, CustomMinimumSize = new Vector2(240, 0) };
        introCardStyle = Box(new Color(.03f, .06f, .1f, .82f), new Color(1, 1, 1, .1f), 10); introCardStyle.BorderWidthLeft = 5;
        introCard.AddThemeStyleboxOverride("panel", introCardStyle);
        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; col.AddThemeConstantOverride("separation", 2); introCard.AddChild(col);
        introName = Label("", 20, Text, true); introName.Name = "IntroName"; introName.AutowrapMode = TextServer.AutowrapMode.Off;
        introSub = Label("", 12, Muted); introSub.Name = "IntroSub"; introSub.AutowrapMode = TextServer.AutowrapMode.Off;
        introLine = Label("", 12, Ice); introLine.Name = "IntroSeason"; introLine.AutowrapMode = TextServer.AutowrapMode.Off;
        col.AddChild(introName); col.AddChild(introSub); col.AddChild(introLine);
        bottom.AddChild(introCard);
    }
    private void UpdateIntroOverlay()
    {
        if (introOverlay == null || introChapter == null || introCard == null) return;
        introChapter.Text = rink3d.IntroChapter.ToUpperInvariant();
        if (rink3d.IntroShot is MatchIntro.Shot shot)
        {
            var who = metadata["players"]?[shot.Id]; var team = metadata[shot.Side == 1 ? "away" : "home"];
            string number = who?["number"] is JsonValue nv ? nv.ToJsonString().Trim('"') : "";
            introName!.Text = (number.Length > 0 && number != "null" ? "#" + number + " " : "") + Str(who?["name"], "Игрок");
            introSub!.Text = ShotLabel.GetValueOrDefault(shot.Kind, "") + " · " + Str(team?["name"], shot.Side == 1 ? "Гости" : "Хозяева");
            string? line = StatLines.SeasonLine(who); introLine!.Text = line ?? ""; introLine.Visible = line != null;
            introCardStyle!.BorderColor = rink.KitFor(shot.Side).Jersey; introCardStyle.BorderWidthTop = introCardStyle.BorderWidthRight = introCardStyle.BorderWidthBottom = 0;
            introCard.Visible = true;
        }
        else introCard.Visible = false;
    }

    /// <summary>Smoke: the entrance with the real roster (Rink3DView.IntroSmoke) and its captions over the period screen.</summary>
    private void IntroSmoke()
    {
        bool was = view3d; SetView3D(true);
        var roster = game.IntroRoster();
        if (roster["roster"] is not JsonArray list || list.Count < 12) throw new Exception("Intro roster too short: " + (roster["roster"] as JsonArray)?.Count);
        GD.Print("3D intro: ", rink3d.IntroSmoke(roster));
        // with the period screen: it starts, holds the match, shows a close-up card, skips
        var before = state["clock"]?.GetValue<double>() ?? 0;
        if (!StartIntro()) throw new Exception("Intro did not start over the period");
        var plan = rink3d.IntroPlan!; if (plan.Shots.Count > 0) { rink3d.SeekIntro(plan.Shots[0].T0 + .4); UpdateIntroOverlay(); if (introCard?.Visible != true || introName!.Text.Length == 0) throw new Exception("Intro close-up card missing"); }
        _Process(.1); if ((state["clock"]?.GetValue<double>() ?? 0) != before) throw new Exception("The match ran during the intro");
        SkipIntro(); if (IntroRunning || introOverlay!.Visible) throw new Exception("Intro skip did not hand over");
        SetView3D(was);
    }
    /// <summary>The review pictures: the entrance over the period screen at `t` s (a negative t ends it and restores the chosen view).</summary>
    internal bool IntroForCapture(double t)
    {
        if (t < 0) { SkipIntro(); ApplyViewSettings(PreviewSettingsStore.Open()); return true; }
        if (!IntroRunning) { SetView3D(true); if (!StartIntro()) return false; }
        rink3d.SeekIntro(t); UpdateIntroOverlay(); return IntroRunning;
    }
    /// <summary>The moments the review pictures show: the visitors' entrance in the show, the anthem, the first close-up, the skate to the faceoff.</summary>
    internal double[] IntroMomentsForCapture()
    {
        if (!IntroRunning) { SetView3D(true); if (!StartIntro()) return Array.Empty<double>(); }
        var plan = rink3d.IntroPlan!; var T = plan.T;
        return new[] { T.Away + 4, T.Anthem + 2, plan.Shots.Count > 0 ? plan.Shots[0].T0 + 1.2 : T.Posts + 2, T.Settle + 2.5 };
    }
}
