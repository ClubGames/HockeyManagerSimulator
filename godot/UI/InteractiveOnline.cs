using System;
using System.Text.Json.Nodes;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The online match on the match screen (OnlineMatch.tsx): the kernel is online-match.js — the web's HostMatch on the
/// host's device, GuestMatch on the guest's — and the wire goes through <see cref="NetTake"/> / <see cref="NetSend"/>
/// every frame. The match never stops: the menu hands this player's team to the AI meanwhile, breaks wait for both
/// players' «ready», the entrance holds the host until both screens have shown it.
/// </summary>
internal partial class InteractivePeriod
{
    /// <summary>Online: the peer's match lines since the last frame ('\n'-separated, empty: none).</summary>
    internal Func<string>? NetTake;
    /// <summary>Online: one line for the peer.</summary>
    internal Action<string>? NetSend;
    /// <summary>Online: the other player's name (the waits and the menu say it).</summary>
    internal string PeerName = "Соперник";
    /// <summary>Online, after the final: «Реванш — в лобби».</summary>
    internal event Action? RematchRequested;
    private bool Online => game.IsOnline;
    private Button? rematchButton;
    private bool onlineHeld, onlineIntroTried;
    private string onlineKey = "";
    private const string IdlePad = "{\"idle\":true}";

    private void BuildOnline()
    {
        if (!Online) return;
        rematchButton = Button("Реванш — в лобби", true); rematchButton.Name = "OnlineRematch"; MakePrimary(rematchButton);
        rematchButton.SizeFlagsHorizontal = SizeFlags.ExpandFill; rematchButton.Visible = false; reportActions.AddChild(rematchButton);
        rematchButton.Pressed += () => RematchRequested?.Invoke();
    }

    /// <summary>The peer's lines into the match, its lines out to the peer.</summary>
    private void OnlineWire(string incoming)
    {
        string outgoing = game.Pump(incoming);
        if (outgoing.Length == 0 || NetSend == null) return;
        foreach (var line in outgoing.Split('\n')) if (line.Length > 0) NetSend(line);
    }

    /// <summary>The frame of an online match (instead of the local loop in _Process).</summary>
    private void OnlineProcess(double delta)
    {
        if (failed) return;
        // the entrance once the first picture is there (the guest's comes with the host's first block)
        if (!onlineIntroTried && state["frame"] is JsonObject) { onlineIntroTried = true; onlineReadyForIntro = true; MaybeStartIntro(); }
        bool intro = IntroProcess();
        if (intro != onlineHeld) { onlineHeld = intro; try { game.Hold(intro); } catch (Exception) { } }
        OutroProcess();
        try
        {
            OnlineWire(NetTake?.Invoke() ?? "");
            if (Ended) return;
            accumulator = Math.Min(accumulator + Math.Clamp(delta, 0, .1), .1); int count = 0;
            bool steering = !paused && !intro && !Break && report == null && liveGoalReplay == null && !ModalOpen;
            while (accumulator >= 1.0 / 60 && count++ < 4 && !Ended)
            {
                accumulator -= 1.0 / 60;
                state = game.Tick(steering ? input.NextPad() : IdlePad);
                GameAudio.Instance?.MatchEvents(state, metadata["userSide"]?.GetValue<int>() ?? 0);
                OnlineToasts();
            }
            OnlineWire("");
            if (count == 0 && !Ended) return;
            // breaks and waits: only when something changed (UpdateState grabs the focus there)
            var o = state["online"];
            string key = $"{Str(state["phase"])}|{Str(o?["view"])}|{Str(o?["status"])}|{o?["ready"]?.ToJsonString()}|{o?["away"]?.ToJsonString()}|{o?["waiting"]}|{o?["held"]}|{Ended}";
            bool live = Str(state["phase"]) == "playing" && o?["waiting"]?.GetValue<bool>() != true;
            if (live || key != onlineKey || Ended) { onlineKey = key; UpdateState(); }
        }
        catch (Exception e) { failed = true; ClearInput(); status.Text = "Ошибка сетевого матча: " + e.Message; pause.Disabled = true; next.Disabled = true; }
    }
    private bool onlineReadyForIntro;

    private void OnlineToasts()
    {
        if (state["online"]?["toasts"] is not JsonArray toasts) return;
        foreach (var t in toasts) if (Str(t?["text"]) is string text && text.Length > 0) rink.Toast(text, 2.4);
    }

    /// <summary>The online words over the HUD (UpdateState's last step).</summary>
    private void OnlineDecorate()
    {
        if (!Online) return;
        var o = state["online"];
        bool mineReady = o?["ready"]?[0]?.GetValue<bool>() == true, peerAway = o?["away"]?[1]?.GetValue<bool>() == true, waiting = o?["waiting"]?.GetValue<bool>() == true;
        simRestButton.Visible = false; replayButton.Disabled = true;
        if (rematchButton != null) rematchButton.Visible = Ended;
        if (Break)
        {
            next.Disabled = mineReady; shootersButton.Visible = false;
            if (mineReady) { next.Text = $"Ждём: {PeerName}…"; status.Text = $"Перерыв · ждём, пока {PeerName} будет готов"; }
            else status.Text = o?["ready"]?[1]?.GetValue<bool>() == true ? $"Перерыв · {PeerName} уже готов" : "Перерыв · счёт и удаления перенесены";
        }
        else if (Ended) status.Text = "Матч завершён · сетевой матч не сохраняется";
        else if (waiting) status.Text = "Ждём соперника: его устройство готовит матч…";
        else if (paused) status.Text = $"Меню · матч идёт: {PeerName} играет дальше, вашей командой пока управляет компьютер";
        else if (peerAway) status.Text = $"{PeerName} в меню — его командой пока играет компьютер";
        if (Ended && rematchButton != null && !resultOpened) rematchButton.GrabFocus();
    }

    /// <summary>The menu smoke: where the online match is on this screen.</summary>
    internal (string Phase, bool Waiting, bool Failed, string Status, bool Steering) OnlineSmoke() =>
        (Str(state["phase"]), state["online"]?["waiting"]?.GetValue<bool>() == true, failed, status.Text, Str(state["hud"]?["ctl"]).Length > 0);
    private string OnlineCommandText(string command) => command switch
    {
        "change" => "Смена звена", "changeF" => "Смена звена нападения", "changeD" => "Смена пары защитников",
        "pull" => "Снятие или возврат вратаря запрошены", "forecheck" => "Форчекинг переключён", "breakout" => "Выход из зоны переключён",
        _ => "Тайм-аут запрошен",
    };
}
