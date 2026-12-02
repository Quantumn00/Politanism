using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Politanism.Core
{
    /// <summary>User preferences, stored as a plain key=value file you can edit by hand.</summary>
    public sealed class Settings
    {
        public string ThemeName = "Midnight";
        public string AccentHex = "";
        public string FontFamily = "Consolas";
        public float FontSize = 10.5f;
        public bool LineNumbers = true;
        public bool WordWrap = false;
        public bool AutoBrackets = true;
        public bool ShowClients = true;
        public bool ShowConsole = true;
        public bool AlwaysOnTop = false;
        public bool ConfirmExit = true;
        public int ConsoleHeight = 190;
        public int WindowWidth = 1180;
        public int WindowHeight = 720;

        /// <summary>The instance the UI reads. Set once at startup.</summary>
        public static Settings Current;

        public static string Folder
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    AppInfo.Name);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string ScriptsFolder
        {
            get
            {
                string dir = Path.Combine(Folder, "scripts");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string ConfigPath
        {
            get { return Path.Combine(Folder, "settings.ini"); }
        }

        public static Settings Load()
        {
            Settings s = new Settings();
            try
            {
                if (!File.Exists(ConfigPath)) return s;
                foreach (string raw in File.ReadAllLines(ConfigPath))
                {
                    string line = raw.Trim();
                    if (line.Length == 0) continue;
                    if (line.StartsWith("#") || line.StartsWith(";") || line.StartsWith("//")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string value = line.Substring(eq + 1).Trim();
                    s.Set(key, value);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
            return s;
        }

        private void Set(string key, string value)
        {
            switch (key)
            {
                case "theme": ThemeName = value; break;
                case "accent": AccentHex = value; break;
                case "font": FontFamily = value; break;
                case "fontsize": FontSize = ParseFloat(value, FontSize); break;
                case "linenumbers": LineNumbers = ParseBool(value, LineNumbers); break;
                case "wordwrap": WordWrap = ParseBool(value, WordWrap); break;
                case "autobrackets": AutoBrackets = ParseBool(value, AutoBrackets); break;
                case "showclients": ShowClients = ParseBool(value, ShowClients); break;
                case "showconsole": ShowConsole = ParseBool(value, ShowConsole); break;
                case "alwaysontop": AlwaysOnTop = ParseBool(value, AlwaysOnTop); break;
                case "confirmexit": ConfirmExit = ParseBool(value, ConfirmExit); break;
                case "consoleheight": ConsoleHeight = ParseInt(value, ConsoleHeight); break;
                case "windowwidth": WindowWidth = ParseInt(value, WindowWidth); break;
                case "windowheight": WindowHeight = ParseInt(value, WindowHeight); break;
            }
        }

        public void Save()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# Politanism settings. Edit freely, or use the Settings tab.");
                sb.AppendLine("theme=" + ThemeName);
                sb.AppendLine("accent=" + AccentHex);
                sb.AppendLine("font=" + FontFamily);
                sb.AppendLine("fontsize=" + FontSize.ToString("0.##", CultureInfo.InvariantCulture));
                sb.AppendLine("linenumbers=" + Bool(LineNumbers));
                sb.AppendLine("wordwrap=" + Bool(WordWrap));
                sb.AppendLine("autobrackets=" + Bool(AutoBrackets));
                sb.AppendLine("showclients=" + Bool(ShowClients));
                sb.AppendLine("showconsole=" + Bool(ShowConsole));
                sb.AppendLine("alwaysontop=" + Bool(AlwaysOnTop));
                sb.AppendLine("confirmexit=" + Bool(ConfirmExit));
                sb.AppendLine("consoleheight=" + ConsoleHeight.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("windowwidth=" + WindowWidth.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("windowheight=" + WindowHeight.ToString(CultureInfo.InvariantCulture));
                File.WriteAllText(ConfigPath, sb.ToString());
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        public void ResetToDefaults()
        {
            Settings d = new Settings();
            ThemeName = d.ThemeName;
            AccentHex = d.AccentHex;
            FontFamily = d.FontFamily;
            FontSize = d.FontSize;
            LineNumbers = d.LineNumbers;
            WordWrap = d.WordWrap;
            AutoBrackets = d.AutoBrackets;
            ShowClients = d.ShowClients;
            ShowConsole = d.ShowConsole;
            AlwaysOnTop = d.AlwaysOnTop;
            ConfirmExit = d.ConfirmExit;
            ConsoleHeight = d.ConsoleHeight;
            WindowWidth = d.WindowWidth;
            WindowHeight = d.WindowHeight;
        }

        private static string Bool(bool value)
        {
            return value ? "true" : "false";
        }

        private static bool ParseBool(string value, bool fallback)
        {
            if (string.IsNullOrEmpty(value)) return fallback;
            string v = value.Trim().ToLowerInvariant();
            if (v == "1" || v == "true" || v == "yes" || v == "on") return true;
            if (v == "0" || v == "false" || v == "no" || v == "off") return false;
            return fallback;
        }

        private static float ParseFloat(string value, float fallback)
        {
            float parsed;
            if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) && parsed > 4f && parsed < 48f)
            {
                return parsed;
            }
            return fallback;
        }

        private static int ParseInt(string value, int fallback)
        {
            int parsed;
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
            {
                return parsed;
            }
            return fallback;
        }
    }
}
