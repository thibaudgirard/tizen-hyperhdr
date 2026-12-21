using System;
using System.Globalization;
using System.IO;

namespace HueSyncProbe
{
    /// <summary>Tells one TV boot from another. Taken from Overscan's LaunchRecord.</summary>
    static class BootIdentity
    {
        /// <summary>The kernel's boot ID, or else the boot time; null when neither can be read.</summary>
        public static string Current() { return GetBootId() ?? GetBootTime(); }

        private static string GetBootId()
        {
            try
            {
                string id = File.ReadAllText("/proc/sys/kernel/random/boot_id").Trim();
                return id.Length == 0 ? null : id;
            }
            catch (Exception) { return null; }
        }

        /// <summary>
        /// The clock minus the uptime, in whole seconds since 1970. If the TV sets
        /// its clock between two starts in one boot, the second counts as a new boot.
        /// </summary>
        private static string GetBootTime()
        {
            try
            {
                string text = File.ReadAllText("/proc/uptime").Trim();
                int space = text.IndexOf(' ');
                if (space > 0) text = text.Substring(0, space);
                if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double uptime)) return null;
                double booted = (DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds - uptime;
                return "boot-time:" + Math.Round(booted).ToString("0", CultureInfo.InvariantCulture);
            }
            catch (Exception) { return null; }
        }
    }
}
