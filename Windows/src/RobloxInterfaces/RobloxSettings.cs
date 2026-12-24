using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Claudestrap
{
    public static class RobloxSettings
    {
        private static readonly string SettingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Roblox",
            "GlobalBasicSettings_13.xml"
        );

        public static bool IsUncapped() => int.TryParse(Get("FramerateCap"), out int fps) && fps > 240;

        public static void SetUncapped(bool uncap) => Set("int", "FramerateCap", uncap ? "9999" : "-1");

        public static bool IsDarkMode() => "Dark".Equals(Get("InterfaceStyle"), StringComparison.OrdinalIgnoreCase);

        public static void SetDarkMode(bool dark) => Set("string", "InterfaceStyle", dark ? "Dark" : "Light");

        private static string? Get(string name)
        {
            try
            {
                return File.Exists(SettingsPath) ? RobloxSettingsXml.Find(XDocument.Load(SettingsPath), name)?.Value : null;
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("RobloxSettings::Get", ex);
                return null;
            }
        }

        private static void Set(string type, string name, string value)
        {
            if (!File.Exists(SettingsPath))
            {
                Frontend.ShowMessageBox("Start Roblox once before changing this setting.");
                return;
            }

            try
            {
                var doc = XDocument.Load(SettingsPath);
                RobloxSettingsXml.Set(doc, type, name, value);

                var attr = File.GetAttributes(SettingsPath);
                File.SetAttributes(SettingsPath, attr & ~FileAttributes.ReadOnly);
                doc.Save(SettingsPath);
                File.SetAttributes(SettingsPath, attr);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("RobloxSettings::Set", ex);
                Frontend.ShowMessageBox($"Could not change the Roblox setting:\n{ex.Message}");
            }
        }
    }
}
