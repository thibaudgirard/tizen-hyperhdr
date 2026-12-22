using System;
using System.Linq;
using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace Service
{
    public sealed class Settings
    {
        public const string Default = "192.168.1.10 19400 150 96 10 640";
        public readonly string Spec;
        public readonly IPAddress Host;
        public readonly int Port, Priority, Width, Height, Fps, CaptureWidth;
        public Settings(string spec)
        {
            Spec = spec;
            var a = spec.Split(new[]{(char)32}, StringSplitOptions.RemoveEmptyEntries);
            if (a.Length != 6 || a[0].Split((char)46).Length != 4 ||
                !IPAddress.TryParse(a[0], out Host) || Host.AddressFamily != AddressFamily.InterNetwork ||
                Host.ToString() != a[0]) throw new FormatException("Invalid IPv4 address");
            Port=Number(a[1],1,65535); Priority=Number(a[2],50,250); Width=Number(a[3],64,320);
            if (!new[]{64,96,160,320}.Contains(Width)) throw new FormatException("Invalid width");
            Height=Width*9/16; Fps=Number(a[4],1,30); CaptureWidth=Number(a[5],320,640);
            if(CaptureWidth!=320 && CaptureWidth!=640) throw new FormatException("Invalid capture width");
        }
        static int Number(string s,int min,int max)
        {
            if (!int.TryParse(s,NumberStyles.None,CultureInfo.InvariantCulture,out int v) || v<min || v>max)
                throw new FormatException("Value out of range");
            return v;
        }
    }
}
