using System;
using System.Linq;

namespace Panel
{
    public enum Row { Action, Resume, Address, Port, Priority, Width, Fps, Capture }
    public enum Command { None, Exit, Start, Stop, Restart, SetResume, Save }

    /// <summary>What the panel shows and how the remote moves through it. No Tizen types, so it runs in tests and previews.</summary>
    public sealed class PanelModel
    {
        static readonly int[] Widths = { 64, 96, 160, 320 }, Captures = { 320, 640 };

        /// <summary>Address bytes, port, priority, RGB24 width, images per second, capture width.</summary>
        public int[] Values { get; private set; } = { 192, 168, 1, 10, 19400, 150, 96, 10, 640 };
        public bool Configured, Resume;
        public Row Focus { get; private set; }
        public bool Editing { get; private set; }
        public int Octet { get; private set; }

        // Last service reply.
        public bool Reached, Failed, Running, Stopping, Restarting, Resuming;
        public string State = "", Error = "", Active = "", ForcedStop = "";

        Row lastSetting = Row.Address;
        int[] before;
        string digits = "";

        public string Host => string.Join(".", Values.Take(4));
        public string Spec => Host + " " + string.Join(" ", Values.Skip(4));
        public bool Busy => Stopping || Restarting;
        public bool Dirty => Running && !Busy && Active.Length > 0 && Active != Spec;
        public bool Streaming => Running && !Busy && (State == "Full image" || State == "Edge colours");

        /// <summary>No answer. While stopping, the service may be restarting itself, so keep trying for a while.</summary>
        public void NoReply(double busySeconds)
        {
            if (Busy && busySeconds < 20) return;
            Failed = true;
            Stopping = Restarting = false;
        }

        public void Load(string spec)
        {
            if (string.IsNullOrEmpty(spec)) { Focus = Row.Address; return; }
            Values = spec.Replace('.', ' ').Split(' ').Select(int.Parse).ToArray();
            Configured = true;
        }

        /// <summary>The digits being typed, or the current value.</summary>
        public string Shown(int index) =>
            Editing && digits.Length > 0 && index == Index ? digits : Values[index].ToString();

        int Index => Focus == Row.Address ? Octet : (int)Focus - (int)Row.Port + 4;

        public Command Press(string key)
        {
            if (key.StartsWith("KP_", StringComparison.Ordinal)) key = key.Substring(3);
            bool ok = key == "Return" || key == "Enter" || key == "Select";
            bool back = key == "XF86Back" || key == "Escape" || key == "Back" || key == "BackSpace";
            bool digit = key.Length == 1 && key[0] >= '0' && key[0] <= '9';
            bool typed = Focus >= Row.Address && Focus != Row.Width && Focus != Row.Capture;

            if (Editing) return Edit(key, ok, back, digit && typed);
            if (back) return Command.Exit;
            if (digit && typed) { Begin(); Type(key); return Command.None; }
            if (ok)
            {
                if (Focus == Row.Action)
                    return Busy ? Command.None : Dirty ? Command.Restart : Running ? Command.Stop : Command.Start;
                if (Focus == Row.Resume) { Resume = !Resume; return Command.SetResume; }
                Begin();
                return Command.None;
            }
            if (Focus >= Row.Address)
            {
                if (key == "Down" && Focus < Row.Capture) Focus++;
                if (key == "Up" && Focus > Row.Address) Focus--;
                lastSetting = Focus;
                if (key == "Left") Focus = Row.Action;
            }
            else
            {
                if (key == "Down") Focus = Row.Resume;
                if (key == "Up") Focus = Row.Action;
                if (key == "Right") Focus = lastSetting;
            }
            return Command.None;
        }

        void Begin() { Editing = true; Octet = 0; digits = ""; before = (int[])Values.Clone(); }

        Command Edit(string key, bool ok, bool back, bool digit)
        {
            if (back) { Values = before; digits = ""; Editing = false; return Command.None; }
            if (digit) { Type(key); return Command.None; }
            Settle();
            if (ok)
            {
                // OK walks through the address, then leaves it.
                if (Focus == Row.Address && Octet < 3) { Octet++; return Command.None; }
                Editing = false;
                Configured = true;
                return Command.Save;
            }
            if (Focus == Row.Address)
            {
                if (key == "Left" && Octet > 0) Octet--;
                if (key == "Right" && Octet < 3) Octet++;
            }
            if (key == "Up") Step(1);
            if (key == "Down") Step(-1);
            return Command.None;
        }

        void Type(string key)
        {
            digits = (digits + key).TrimStart('0');
            if (digits.Length == 0) digits = "0";
            if (int.Parse(digits) > Max) digits = key;
        }

        void Settle()
        {
            if (digits.Length > 0) Values[Index] = Math.Max(Min, Math.Min(Max, int.Parse(digits)));
            digits = "";
        }

        void Step(int by)
        {
            int[] options = Focus == Row.Width ? Widths : Focus == Row.Capture ? Captures : null;
            if (options == null) Values[Index] = Math.Max(Min, Math.Min(Max, Values[Index] + by));
            else Values[Index] = options[Math.Max(0, Math.Min(options.Length - 1, Array.IndexOf(options, Values[Index]) + by))];
        }

        int Min => Focus == Row.Address ? 0 : Focus == Row.Priority ? 50 : 1;
        int Max => Focus == Row.Address ? 255 : Focus == Row.Port ? 65535 : Focus == Row.Priority ? 250 : 30;
    }
}
