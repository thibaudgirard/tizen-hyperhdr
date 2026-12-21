using System.Collections.Generic;

namespace Panel
{
    public enum Kind { Rect, Text, Image }
    public enum Align { Left, Right, Center }

    public sealed class Element
    {
        public string Id, Text = "", Colour;
        public Kind Kind;
        public int X, Y, W, H, Size;
        public bool Bold, Wrap;
        public Align Align;
        public float Opacity = 1;

        public bool SameAs(Element o) => o != null && Kind == o.Kind && Text == o.Text && Colour == o.Colour && X == o.X && Y == o.Y
            && W == o.W && H == o.H && Size == o.Size && Bold == o.Bold && Wrap == o.Wrap && Align == o.Align;
    }

    /// <summary>
    /// The panel on a 1920 x 1080 canvas. The TV captures this screen too, so its
    /// edges light the wall: one colour per side shows that the strip works and is
    /// the right way round. The edges are the only decoration; keep the rest quiet.
    /// </summary>
    public static class PanelScene
    {
        public const string Text = "F5F2EA", Soft = "AAA69C", Line = "302E2A", Raised = "2A2824", Mark = "FFAA28", Black = "000000";
        const int LeftX = 240, LeftW = 600, RightX = 940, RightW = 740, RowTop = 202, RowH = 96;

        public static List<Element> Create(PanelModel p)
        {
            var scene = new List<Element>();
            scene.Add(new Element { Id = "edges", Kind = Kind.Image, Text = "edges.png", W = 1920, H = 1080,
                Opacity = p.Streaming ? 1 : p.Running && !p.Busy ? .22f : 0 });

            Describe(p, out string title, out string detail);
            Label(scene, "name", "Overscan-HyperHDR", LeftX, 202, LeftW, 40, 28, Soft);
            Label(scene, "title", title, LeftX, 250, LeftW, 152, 60, Text, true, wrap: true);
            Label(scene, "detail", detail, LeftX, 412, LeftW, 150, 30, Soft, wrap: true);

            bool on = p.Focus == Row.Action;
            Box(scene, "action", LeftX, 586, LeftW, 92, on ? Text : Raised);
            Label(scene, "action-text", p.Restarting ? "Restarting…" : p.Stopping ? "Stopping…" : p.Dirty ? "Restart with new settings"
                : p.Running ? "Stop" : "Start", LeftX + 28, 586, LeftW - 56, 92, 34, on ? Black : Text, true);
            on = p.Focus == Row.Resume;
            Box(scene, "resume", LeftX, 686, LeftW, 92, on ? Text : Black);
            Label(scene, "resume-text", "Resume when the TV turns on", LeftX + 28, 686, 450, 92, 30, on ? Black : Text);
            Label(scene, "resume-value", p.Resume ? "On" : "Off", LeftX + 480, 686, LeftW - 508, 92, 30, on ? Black : p.Resume ? Text : Soft, true, Align.Right);

            Setting(scene, p, Row.Address, "HyperHDR address", p.Host);
            Setting(scene, p, Row.Port, "Port", p.Shown(4));
            Setting(scene, p, Row.Priority, "Priority", p.Shown(5));
            Setting(scene, p, Row.Width, "Image sent", p.Values[6] + " × " + p.Values[6] * 9 / 16);
            Setting(scene, p, Row.Fps, "Max images per second", p.Shown(7));
            Setting(scene, p, Row.Capture, "Capture size", p.Values[8] + " × " + p.Values[8] * 9 / 16);

            Label(scene, "hint", Hint(p), LeftX, 822, 1440, 44, 28, Soft);
            return scene;
        }

        static string Hint(PanelModel p)
        {
            if (p.Busy) return "This can take up to 20 seconds if the TV is slow to answer.";
            if (p.Resuming) return "Closing when the lights are back. Press an arrow key to stay here.";
            if (p.Editing)
                return p.Focus == Row.Address ? "Up and down change the number. Left and right pick another. OK confirms, Back cancels."
                    : "Up and down change the value. OK confirms, Back cancels.";
            switch (p.Focus)
            {
                case Row.Action: return p.ForcedStop.Length > 0 ? "The last stop had to be forced (" + p.ForcedStop + "). Please report it if it happens again." : p.Dirty ? "OK applies the new settings. The lights stop for a moment." : p.Running ? "Back returns to TV and keeps the lights running." : "OK starts the lights. Right opens the settings.";
                case Row.Resume: return "OK switches this on or off. It needs an app signed at the Partner level.";
                case Row.Priority: return "HyperHDR shows the source with the lowest number.";
                case Row.Width: return "A larger image gives finer colours and more network traffic.";
                case Row.Capture: return "Use the smaller size if the picture stutters.";
                default: return "OK changes this setting. Left returns to " + (p.Running ? "Stop." : "Start.");
            }
        }

        static void Describe(PanelModel p, out string title, out string detail)
        {
            string to = p.Host + ", port " + p.Values[4];
            if (p.Failed) { title = "The app’s service is not answering"; detail = "Close the app and open it again. If this continues, unplug the TV for 30 seconds."; }
            else if (!p.Reached) { title = "Checking the lights"; detail = ""; }
            else if (p.Restarting) { title = "Applying the new settings"; detail = "Reconnecting to " + to + "."; }
            else if (p.Stopping) { title = "Stopping"; detail = ""; }
            else if (p.Error.Length > 0) { title = "That did not work"; detail = p.Error + "."; }
            else if (!p.Running)
            {
                title = p.Configured ? "Lights are not following the TV" : "Where is HyperHDR?";
                detail = p.Configured ? "Start to send the picture’s colours to " + to + "."
                    : "Enter the address of the computer that runs HyperHDR, then choose Start.";
            }
            else if (p.Streaming)
            {
                title = "Lights are following the TV";
                detail = (p.State == "Full image" ? "Using the full image. " : "Using the colours along the screen’s edges. ")
                    + "Your wall should match this screen: amber above, blue right, green below, pink left.";
            }
            else switch (p.State)
            {
                case "Starting": case "Connecting": title = "Connecting to HyperHDR"; detail = to; break;
                case "Connected, waiting for capture": title = "Waiting for a picture"; detail = "HyperHDR is connected. Play something on the TV."; break;
                case "Capture unavailable": title = "This TV does not share its picture"; detail = "Its software has none of the capture functions this app needs."; break;
                case "Priority refused": title = "HyperHDR refused priority " + p.Values[5]; detail = "Choose another priority between 50 and 250."; break;
                default:
                    title = "HyperHDR is not reachable";
                    detail = "Trying again. Check the address and that the Flatbuffers Server is on. (" + p.State + ")"; break;
            }
        }

        static void Setting(List<Element> scene, PanelModel p, Row row, string label, string value)
        {
            string id = row.ToString().ToLowerInvariant();
            bool on = p.Focus == row, editing = on && p.Editing;
            int y = RowTop + (row - Row.Address) * RowH;
            Box(scene, id, RightX, y, RightW, RowH - 4, on ? Text : Black);
            Box(scene, id + "-line", RightX, y + RowH - 3, RightW, 2, row == Row.Capture ? Black : Line);
            Label(scene, id + "-text", label, RightX + 28, y, 370, RowH - 4, 30, on ? Black : Text);
            if (!(row == Row.Address && editing))
            {
                Box(scene, id + "-edit", RightX + RightW - 338, y + 14, 324, RowH - 32, editing ? Mark : on ? Text : Black);
                Label(scene, id + "-value", value, RightX + RightW - 328, y, 300, RowH - 4, 32, on ? Black : Text, true, Align.Right);
                return;
            }
            const int cell = 84;
            int x = RightX + RightW - 14 - 4 * cell;
            for (int i = 0; i < 4; i++, x += cell)
            {
                bool here = editing && i == p.Octet;
                Box(scene, id + "-edit" + i, x + 4, y + 14, cell - 12, RowH - 32, here ? Mark : on ? Text : Black);
                Label(scene, id + "-value" + i, p.Shown(i), x + 4, y, cell - 12, RowH - 4, 32, on ? Black : Text, true, Align.Center);
                if (i < 3) Label(scene, id + "-dot" + i, ".", x + cell - 10, y, 12, RowH - 4, 32, on ? Black : Soft, true, Align.Center);
            }
        }

        static void Box(List<Element> s, string id, int x, int y, int w, int h, string colour) =>
            s.Add(new Element { Id = id, Kind = Kind.Rect, X = x, Y = y, W = w, H = h, Colour = colour });

        static void Label(List<Element> s, string id, string text, int x, int y, int w, int h, int size, string colour,
            bool bold = false, Align align = Align.Left, bool wrap = false) =>
            s.Add(new Element { Id = id, Kind = Kind.Text, Text = text, X = x, Y = y, W = w, H = h, Size = size, Colour = colour,
                Bold = bold, Align = align, Wrap = wrap });
    }
}
