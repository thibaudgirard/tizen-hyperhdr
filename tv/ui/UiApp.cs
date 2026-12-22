using System;
using System.Collections.Generic;
using System.Diagnostics;
using Panel;
using Service;
using Tizen.Applications;
using Tizen.NUI;
using NuiTimer = Tizen.NUI.Timer;

class UiApp : NUIApplication
{
    const string SettingsKey = "settings", ResumeKey = "resume";
    static readonly TimeSpan PollEvery = TimeSpan.FromSeconds(1), ReplyTimeout = TimeSpan.FromSeconds(5),
        ResumeTimeout = TimeSpan.FromSeconds(10);

    readonly PanelModel panel = new PanelModel();
    readonly Stopwatch clock = Stopwatch.StartNew();
    PanelRenderer renderer;
    NuiTimer timer;
    TimeSpan sentAt, busyAt;
    int request;
    bool waiting, visible = true;
    readonly Queue<string> queued = new Queue<string>();

    protected override void OnCreate()
    {
        base.OnCreate();
        string saved = Preference.Contains(SettingsKey) ? Preference.Get<string>(SettingsKey) : null;
        try { if (saved != null) new Settings(saved); } catch (FormatException) { saved = null; }
        panel.Load(saved);
        panel.Resume = Preference.Contains(ResumeKey) && Preference.Get<bool>(ResumeKey);
        renderer = new PanelRenderer(Window.Instance);
        Window.Instance.KeyEvent += OnKey;
        Draw();
        Send("panel_opened");
        timer = new NuiTimer(250);
        timer.Tick += OnTick;
        timer.Start();
    }

    protected override void OnPause() { visible = false; base.OnPause(); }
    protected override void OnResume() { visible = true; base.OnResume(); }

    void Draw() => renderer.Render(PanelScene.Create(panel));

    bool OnTick(object sender, NuiTimer.TickEventArgs e)
    {
        if (panel.Resuming && clock.Elapsed > ResumeTimeout) { panel.Resuming = false; Draw(); }
        TimeSpan since = clock.Elapsed - sentAt;
        if (waiting && since > ReplyTimeout) { waiting = false; NoReply(); }
        if (waiting || !visible) return true;
        if (queued.Count > 0) Send(queued.Dequeue());
        else if (since > PollEvery || (panel.Busy && since > TimeSpan.FromMilliseconds(400))) Send("status");
        return true;
    }

    void NoReply() { panel.NoReply((clock.Elapsed - busyAt).TotalSeconds); Draw(); }

    // One request at a time; commands given meanwhile go out in order.
    void Request(string command) { if (waiting || queued.Count > 0) queued.Enqueue(command); else Send(command); }

    void Send(string command)
    {
        int id = ++request;
        waiting = true;
        sentAt = clock.Elapsed;
        try
        {
            var message = new AppControl { ApplicationId = "org.overscan.hyperhdr.service", Operation = AppControlOperations.Default };
            message.ExtraData.Add("command", command);
            if (command == "start" || command == "start_remote") message.ExtraData.Add("settings", panel.Spec);
            AppControl.SendLaunchRequest(message, (launch, reply, result) => { if (id == request) OnReply(command, reply); });
        }
        catch (Exception ex)
        {
            Tizen.Log.Warn("OverscanHDR", ex.Message);
            waiting = false;
            NoReply();
        }
    }

    static string Read(AppControl reply, string key) => reply.ExtraData.TryGet(key, out string value) ? value : "";

    void OnReply(string command, AppControl reply)
    {
        waiting = false;
        if (reply == null) { NoReply(); return; }
        panel.Failed = false;
        panel.Reached = true;
        string error = Read(reply, "error");
        // Keep a refused command's reason until the next command.
        if (error.Length > 0 || command != "status") panel.Error = error;
        // With a command still to send, this reply already describes the past.
        if (error.Length == 0 && queued.Count == 0)
        {
            panel.State = Read(reply, "state");
            panel.Running = Read(reply, "running") == "true";
            panel.Stopping = Read(reply, "stopping") == "true";
            panel.Active = Read(reply, "active");
            panel.ForcedStop = Read(reply, "forced_stop");
            if (panel.Running && !panel.Busy) panel.Resume = Read(reply, "resume") == "true";
        }
        else if (error.Length > 0) panel.Restarting = panel.Stopping = false;

        if (command == "panel_opened") panel.Resuming = Read(reply, "resuming") == "true";
        if (panel.Resuming && Read(reply, "image_acknowledged") == "true") { Exit(); return; }
        if (panel.Restarting && !panel.Running) { panel.Restarting = false; Request(StartCommand); }
        Draw();
    }

    string StartCommand => panel.Resume ? "start_remote" : "start";

    void OnKey(object sender, Window.KeyEventArgs e)
    {
        if (e.Key.State != Key.StateType.Down) return;
        panel.Resuming = false;
        switch (panel.Press(e.Key.KeyPressedName))
        {
            case Command.Exit: Exit(); return;
            case Command.Save: Save(); break;
            case Command.Start: Save(); panel.Error = ""; Request(StartCommand); break;
            case Command.Stop: panel.Stopping = true; busyAt = clock.Elapsed; Request("stop"); break;
            case Command.Restart: Save(); panel.Restarting = true; busyAt = clock.Elapsed; Request("stop"); break;
            case Command.SetResume:
                Preference.Set(ResumeKey, panel.Resume);
                if (panel.Running) Request(panel.Resume ? "resume_on" : "resume_off");
                break;
        }
        Draw();
    }

    void Save() => Preference.Set(SettingsKey, panel.Spec);

    protected override void OnTerminate()
    {
        timer?.Stop();
        timer?.Dispose();
        base.OnTerminate();
    }

    static void Main(string[] args) => new UiApp().Run(args);
}
