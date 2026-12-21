using System;
using System.Linq;
using Panel;
using Service;

static class PanelTests
{
    static void Check(bool ok, string what) { if (!ok) throw new Exception("Test failed: " + what); }
    static Command Keys(PanelModel p, params string[] keys) { Command last = Command.None; foreach (string k in keys) last = p.Press(k); return last; }
    static PanelModel Ready()
    {
        var p = new PanelModel { Reached = true, State = "Stopped" };
        p.Load("192.168.1.10 19400 150 96 10 640");
        return p;
    }
    // Tizen's ExtraData.Add refuses empty values; a stopped service has several.
    static void Replies()
    {
        var sent = new System.Collections.Generic.Dictionary<string, string>();
        Action<string, string> tizen = (key, value) =>
        {
            if (string.IsNullOrEmpty(value)) throw new ArgumentNullException("value");
            sent.Add(key, value);
        };
        HueSyncProbe.StatusReply.Write(tizen, "Stopped", false, true, "", false, "");
        Check(sent["running"] == "false" && sent["stopping"] == "false" && !sent.ContainsKey("active"), "a stopped service can answer");
        sent.Clear();
        HueSyncProbe.StatusReply.Write(tizen, "Full image", true, false, "spec", true, "capture");
        Check(sent["active"] == "spec" && sent["resume"] == "true" && sent["forced_stop"] == "capture", "a running service answers in full");
    }

    static string Title(PanelModel p) => PanelScene.Create(p).Single(e => e.Id == "title").Text;
    static float Edges(PanelModel p) => PanelScene.Create(p).Single(e => e.Id == "edges").Opacity;

    public static void Run()
    {
        Replies();
        var p = new PanelModel(); p.Load(null);
        Check(p.Focus == Row.Address, "a first run starts on the address");

        p = Ready();
        Check(p.Focus == Row.Action && Keys(p, "Return") == Command.Start, "start");
        Check(Keys(p, "XF86Back") == Command.Exit, "back leaves");
        Check(Keys(p, "Down", "Return") == Command.SetResume && p.Resume, "resume switch");

        // Digits, then OK through the four numbers.
        p = Ready();
        Check(Keys(p, "Right", "1", "0", "Return", "0", "Return", "KP_0", "Return", "7", "Return") == Command.Save, "typed address");
        Check(p.Host == "10.0.0.7" && !p.Editing, "address value");
        Keys(p, "Return", "9", "9", "9");
        Check(p.Shown(0) == "9", "a number over 255 starts again");
        Keys(p, "Back");
        Check(p.Host == "10.0.0.7" && !p.Editing, "back cancels an edit without leaving");

        // Limits hold, and every result is accepted by the service.
        p = Ready();
        Keys(p, "Right", "Down", "Down", "Return", "3", "Return");
        Check(p.Values[5] == 50, "priority is raised to its minimum");
        Keys(p, "Down", "Return", "Up", "Up", "Up", "Up", "Return");
        Check(p.Values[6] == 320, "image size stops at the largest");
        Keys(p, "Down", "Return", "9", "9", "Return", "Down", "Return", "Down", "Down", "Return");
        Check(p.Values[7] == 9 && p.Values[8] == 320, "rate and capture size");
        Check(new Settings(p.Spec).Spec == p.Spec, "the service accepts the panel's settings");
        Keys(p, "Left"); Check(p.Focus == Row.Action, "left returns to the action");
        Keys(p, "Right"); Check(p.Focus == Row.Capture, "right returns to the last setting");

        p = Ready(); p.Running = true; p.Active = p.Spec; p.State = "Full image";
        Check(p.Streaming && Edges(p) == 1 && Keys(p, "Return") == Command.Stop, "streaming");
        Keys(p, "Right", "Down", "Return", "Up", "Return", "Left");
        Check(p.Dirty && Keys(p, "Return") == Command.Restart, "changed settings restart the session");
        p.Stopping = true;
        Check(Edges(p) == 0 && Keys(p, "Return") == Command.None, "no second command while stopping");
        p.NoReply(5);
        Check(p.Stopping && !p.Failed, "a slow stop is given time");
        p.NoReply(21);
        Check(!p.Busy && p.Failed && Keys(p, "Return") != Command.None, "a stop never blocks the panel for good");
        p = Ready(); p.Running = true; p.State = "Connection refused";
        Check(Title(p) == "HyperHDR is not reachable" && Edges(p) < .5f, "an unknown connection error is explained");

        foreach (var scene in new[] { Ready(), p }.Select(PanelScene.Create))
            Check(scene.Select(e => e.Id).Distinct().Count() == scene.Count
                && scene.All(e => e.X >= 0 && e.Y >= 0 && e.X + e.W <= 1920 && e.Y + e.H <= 1080), "scene fits the screen");
    }
}
