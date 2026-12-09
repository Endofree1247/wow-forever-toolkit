using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace WowAddonCleanerSuite
{
    public class UserSettings
    {
        public string LastWowDir { get; set; }
        public string LastAddOnsDir { get; set; }

        public int ClickerIntervalMs { get; set; }
        public int ClickerJitterMs { get; set; }
        public int ClickerHoldMs { get; set; }
        public string ClickerHotkey { get; set; }
        public bool ClickerSendChar { get; set; }
        public bool ClickerTopMost { get; set; }
        public bool ClickerMinimizeToTray { get; set; }

        public int MacroRankLocaleIndex { get; set; }
        public int MacroClassIndex { get; set; }

        public UserSettings()
        {
            LastWowDir = string.Empty;
            LastAddOnsDir = string.Empty;
            ClickerIntervalMs = 500;
            ClickerJitterMs = 50;
            ClickerHoldMs = 40;
            ClickerHotkey = "F8";
            ClickerSendChar = false;
            ClickerTopMost = false;
            ClickerMinimizeToTray = true;
            MacroRankLocaleIndex = 0;
            MacroClassIndex = 0;
        }
    }

    public static class SettingsStore
    {
        public static string DefaultPath
        {
            get
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                return Path.Combine(Path.Combine(appData, "BlizkieTralla"), "settings.json");
            }
        }

        public static UserSettings Load(string customPath)
        {
            string path = string.IsNullOrEmpty(customPath) ? DefaultPath : customPath;
            try
            {
                if (!File.Exists(path)) return new UserSettings();
                string json = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json)) return new UserSettings();
                var ser = new JavaScriptSerializer();
                UserSettings loaded = ser.Deserialize<UserSettings>(json);
                if (loaded == null) return new UserSettings();

                if (loaded.ClickerIntervalMs < 50 || loaded.ClickerIntervalMs > 60000) loaded.ClickerIntervalMs = 500;
                if (loaded.ClickerJitterMs < 0 || loaded.ClickerJitterMs > 10000) loaded.ClickerJitterMs = 50;
                if (loaded.ClickerHoldMs < 10 || loaded.ClickerHoldMs > 500) loaded.ClickerHoldMs = 40;
                if (string.IsNullOrEmpty(loaded.ClickerHotkey)) loaded.ClickerHotkey = "F8";
                if (loaded.MacroRankLocaleIndex < 0 || loaded.MacroRankLocaleIndex > 1) loaded.MacroRankLocaleIndex = 0;
                if (loaded.MacroClassIndex < 0) loaded.MacroClassIndex = 0;
                return loaded;
            }
            catch
            {
                return new UserSettings();
            }
        }

        public static void Save(UserSettings settings, string customPath)
        {
            if (settings == null) return;
            string path = string.IsNullOrEmpty(customPath) ? DefaultPath : customPath;
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                var ser = new JavaScriptSerializer();
                string json = ser.Serialize(settings);
                File.WriteAllText(path, json, new UTF8Encoding(false));
            }
            catch { }
        }
    }
}
