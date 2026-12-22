// Writes one HTML page per panel state, from the scene the TV draws.
// Usage: dotnet run --project tools/preview -- <tv/ui/res> <output directory>
using System;
using System.IO;
using System.Linq;
using System.Net;
using Panel;

string res = "file://" + Path.GetFullPath(args[0]), output = args[1];
Directory.CreateDirectory(output);
const string spec = "192.168.1.10 19400 150 96 10 640";

PanelModel Make(string state, bool running, string saved = spec)
{
    var p = new PanelModel { Reached = true, Running = running, State = state, Active = running ? spec : "", Resume = running };
    p.Load(saved);
    return p;
}
void Keys(PanelModel p, params string[] keys) { foreach (string key in keys) p.Press(key); }
void Write(string name, PanelModel p)
{
    string body = string.Concat(PanelScene.Create(p).Select(e =>
    {
        string box = $"position:absolute;left:{e.X}px;top:{e.Y}px;width:{e.W}px;height:{e.H}px;opacity:{e.Opacity.ToString(System.Globalization.CultureInfo.InvariantCulture)};";
        if (e.Kind == Kind.Rect) return $"<div style='{box}background:#{e.Colour}'></div>";
        if (e.Kind == Kind.Image) return $"<img style='{box}' src='{res}/panel/{e.Text}'>";
        string align = e.Align == Align.Right ? "flex-end" : e.Align == Align.Center ? "center" : "flex-start";
        return $"<div style='{box}display:flex;overflow:hidden;align-items:{(e.Wrap ? "flex-start" : "center")};justify-content:{align};color:#{e.Colour};"
            + $"font-size:{e.Size}px;font-weight:{(e.Bold ? 600 : 500)};line-height:1.2;white-space:{(e.Wrap ? "normal" : "nowrap")}'><span>{WebUtility.HtmlEncode(e.Text)}</span></div>";
    }));
    File.WriteAllText(Path.Combine(output, name + ".html"), "<!DOCTYPE html><meta charset='utf-8'><style>"
        + $"@font-face{{font-family:P;font-weight:500;src:url('{res}/fonts/InstrumentSans-Medium.ttf')}}"
        + $"@font-face{{font-family:P;font-weight:600;src:url('{res}/fonts/InstrumentSans-SemiBold.ttf')}}"
        + "body{margin:0;background:#000;width:1920px;height:1080px;position:relative;overflow:hidden;font-family:P}</style>" + body);
}

Write("streaming", Make("Full image", true));
Write("stopped", Make("Stopped", false));
var first = Make("Stopped", false, null); Write("first-run", first);
var address = Make("Stopped", false); Keys(address, "Right", "Return", "Right", "Right", "Right"); Write("edit-address", address);
var dirty = Make("Edge colours", true); Keys(dirty, "Right", "Down", "Down", "Return", "Up", "Return", "Left"); Write("changed", dirty);
Write("unreachable", Make("Connection timed out", true));
var failed = Make("", false); failed.Failed = true; Write("no-service", failed);
