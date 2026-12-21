using System;

namespace HueSyncProbe
{
    /// <summary>The status the panel reads. Tizen's ExtraData throws on an empty value, so those are left out; the panel reads a missing key as empty.</summary>
    static class StatusReply
    {
        public static void Write(Action<string, string> add, string state, bool running, bool stopping, string active,
            bool resume, string forcedStop)
        {
            Put(add, "state", state);
            Put(add, "running", running ? "true" : "false");
            Put(add, "stopping", running && stopping ? "true" : "false");
            Put(add, "active", running ? active : null);
            Put(add, "resume", resume ? "true" : "false");
            Put(add, "forced_stop", forcedStop);
        }

        public static void Put(Action<string, string> add, string key, string value)
        {
            if (!string.IsNullOrEmpty(value)) add(key, value);
        }
    }
}
