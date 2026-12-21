using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using HueSyncProbe;
using Tizen.Applications;

// The shipped sampler driven by a stand-in for the TV's color sampler.
// Scenarios adapted from Overscan's ProtectedFallbackTests and SamplerGuardTests.
static class SamplerTests
{
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;
    const int Hc = 16, Vc = 9, Width = 3840, Height = 2160, Block = 16;
    static readonly int[] Black = { 0, 0, 0 }, White = { 1023, 1023, 1023 };

    static void Check(bool ok, string what) { if (!ok) throw new Exception("Test failed: " + what); }

    sealed class FakeTv
    {
        readonly int[] x = new int[8], y = new int[8];
        public readonly List<(int x, int y)> Reads = new List<(int x, int y)>();
        public Func<int, int, int[]> Picture = (a, b) => Black;
        public int Position(int slot, int px, int py) { x[slot] = px; y[slot] = py; Reads.Add((px, py)); return 0; }
        public int Pixel(int slot, IntPtr rgb)
        {
            int[] shown = Picture(x[slot], y[slot]);
            for (int c = 0; c < 3; c++) Marshal.WriteInt32(rgb, c * 4, shown[c]);
            Marshal.WriteInt32(rgb, 12, 0);
            return 0;
        }
    }

    static void Field(string name, object value) => typeof(Sampler).GetField(name, Any).SetValue(null, value);

    static List<byte[]> Follow(FakeTv tv, int frames)
    {
        Type type = typeof(ColourSampler);
        Field("_colourSampler", type.GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance).Single().Invoke(new object[]
        {
            "cs_ve",
            Delegate.CreateDelegate(type.GetNestedType("PositionFunc", Any), tv, nameof(FakeTv.Position)),
            Delegate.CreateDelegate(type.GetNestedType("PixelFunc", Any), tv, nameof(FakeTv.Pixel)),
            2, Block, Block, 1, Width, Height, "stand-in"
        }));
        Field("_colourSamplerTried", true);
        Field("_protectedActive", false);
        Field("_roundFailures", 0);
        Field("_restUntil", 0L);
        Field("_pointX", null);
        var seen = new List<byte[]>();
        Action<int, int, byte[]> publish = (h, v, raw) => seen.Add((byte[])raw.Clone());
        Action<string, string> log = (kind, message) => { };
        Func<bool> more = () => seen.Count < frames;
        var follow = typeof(Sampler).GetMethod("FollowProtectedPicture", Any);
        for (int i = 0; i < 20 && more(); i++)
            Check((bool)follow.Invoke(null, new object[] { publish, log, CancellationToken.None, more, Hc, Vc, new byte[(Hc + Vc) * 6] }),
                "sampler refused to follow");
        Check(seen.Count == frames, "frame count");
        return seen;
    }

    static void Sampling()
    {
        var tv = new FakeTv();
        Follow(tv, 9);
        Check(tv.Reads.Take(64).Distinct().Count() == 64, "four spots for each of 16 points");
        Check(tv.Reads[0] == tv.Reads[64], "spots repeat in turn");
        Check(tv.Reads.All(r => r.x >= 0 && r.x <= Width - Block && r.y >= Height * 0.128 && r.y <= Height * 0.872 - Block),
            "spots stay inside a widescreen picture");

        // Second round, first slot: one spot of point 1, on top zone 4.
        var badge = tv.Reads[2];
        tv = new FakeTv { Picture = (x, y) => (x, y) == badge ? new[] { 1023, 800, 0 } : Black };
        var frames = Follow(tv, 12);
        Check(frames[0][4 * 3] > 200, "the badge is seen first");
        Check(frames.Skip(4).All(f => f.All(v => v == 0)), "the median drops a small bright detail");

        tv = new FakeTv();
        int changeAt = 16 + 10 * 8;
        FakeTv changing = tv;
        tv.Picture = (x, y) => changing.Reads.Count > changeAt ? White : Black;
        frames = Follow(tv, 14);
        Check(frames.Take(11).All(f => f.All(v => v == 0)), "black before the change");
        Check(frames.Skip(12).All(f => f.All(v => v == 255)), "a changed picture is followed at once");
    }

    static void Guard()
    {
        const string step = "cs_ve_get_rgb_measure_pixel";
        Preference.Remove(SamplerGuard.Key); Preference.Remove(SamplerGuard.ClearedBootKey);
        Check(SamplerGuard.ResetOncePerBoot("a", out _) == SamplerGuard.Outcome.NothingToClear, "no marker");
        SamplerGuard.Mark(step);
        Check(SamplerGuard.Blocking() == step, "an interrupted call blocks the sampler");
        Check(SamplerGuard.ResetOncePerBoot(null, out _) == SamplerGuard.Outcome.BootUnknown && SamplerGuard.Blocking() == step, "unknown boot");
        Check(SamplerGuard.ResetOncePerBoot("a", out _) == SamplerGuard.Outcome.Cleared && SamplerGuard.Blocking() == null, "one retry");
        SamplerGuard.Mark(step);
        Check(SamplerGuard.ResetOncePerBoot("a", out _) == SamplerGuard.Outcome.AlreadyRetriedThisBoot && SamplerGuard.Blocking() == step, "no crash loop");
        Check(SamplerGuard.ResetOncePerBoot("b", out _) == SamplerGuard.Outcome.Cleared, "retry on the next boot");
        SamplerGuard.Mark(step); SamplerGuard.MarkDone();
        Check(SamplerGuard.Blocking() == null, "a finished pass does not block");
    }

    static void BackOff()
    {
        var gate = new CaptureResultGate();
        Check(gate.DelayMs(100, 30) == 70 && gate.DelayMs(100, 130) == 0, "normal pacing");
        for (int i = 1; i <= 8; i++)
        {
            gate.Process(-1, 2, 2, 0, 2, 2, 0, 1, () => true);
            Check(gate.DelayMs(100, 30) == (i < 6 ? 70 : 250), "back off after six failures");
        }
        Check(gate.DelayMs(1000, 30) == 1000, "never faster than the configured rate");
        gate.Process(0, 2, 2, 0, 2, 2, 0, 1, () => true);
        Check(gate.DelayMs(100, 30) == 70, "a good capture restores pacing");
    }

    public static void Run() { Sampling(); Guard(); BackOff(); }
}
