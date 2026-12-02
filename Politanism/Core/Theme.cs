using System;
using System.Drawing;
using System.Globalization;

namespace Politanism.Core
{
    /// <summary>Every colour the shell draws with. Presets live in <see cref="ThemePresets"/>.</summary>
    public sealed class Theme
    {
        public string Name = "Midnight";

        public Color WindowBg;
        public Color TitleBg;
        public Color PanelBg;
        public Color PanelAlt;
        public Color Hover;
        public Color Border;
        public Color Text;
        public Color Muted;
        public Color Accent;
        public Color AccentText;
        public Color AccentSoft;
        public Color Danger;
        public Color Success;
        public Color Warning;
        public Color EditorBg;
        public Color ConsoleBg;
        public Color Gutter;
        public Color Selection;

        public Theme Clone()
        {
            return (Theme)MemberwiseClone();
        }

        /// <summary>True when the theme is a dark one (used to pick syntax colours).</summary>
        public bool IsDark
        {
            get { return Luminance(WindowBg) < 0.55; }
        }

        public static double Luminance(Color c)
        {
            return (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
        }

        /// <summary>"#7c5cff" or "7c5cff" to an opaque colour.</summary>
        public static Color Hex(string hex)
        {
            if (string.IsNullOrEmpty(hex)) throw new ArgumentException("hex is empty", "hex");
            string clean = hex.Trim().TrimStart('#');
            if (clean.Length == 3)
            {
                clean = new string(new[]
                {
                    clean[0], clean[0], clean[1], clean[1], clean[2], clean[2]
                });
            }
            if (clean.Length != 6)
            {
                throw new ArgumentException("expected 6 hex digits", "hex");
            }
            int rgb = int.Parse(clean, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return Color.FromArgb(unchecked((int)0xFF000000) | rgb);
        }

        public static string ToHex(Color c)
        {
            return "#" + c.R.ToString("x2", CultureInfo.InvariantCulture)
                       + c.G.ToString("x2", CultureInfo.InvariantCulture)
                       + c.B.ToString("x2", CultureInfo.InvariantCulture);
        }

        public static Color Blend(Color a, Color b, double t)
        {
            if (t < 0) t = 0;
            if (t > 1) t = 1;
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * t),
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        public static Color WithAlpha(Color c, int alpha)
        {
            if (alpha < 0) alpha = 0;
            if (alpha > 255) alpha = 255;
            return Color.FromArgb(alpha, c.R, c.G, c.B);
        }
    }

    public static class ThemePresets
    {
        public static readonly string[] Names = { "Midnight", "Obsidian", "Futanium", "Sakura", "Daylight" };

        public static readonly string[] AccentSwatches =
        {
            "#7c5cff", "#4d8dff", "#3ddc97", "#ffb454", "#ff5c7a", "#e8e8e8"
        };

        public static Theme Create(string name)
        {
            string key = (name ?? string.Empty).Trim().ToLowerInvariant();
            switch (key)
            {
                case "obsidian": return Obsidian();
                case "futanium": return Futanium();
                case "sakura": return Sakura();
                case "daylight": return Daylight();
                default: return Midnight();
            }
        }

        private static Theme Midnight()
        {
            Theme t = new Theme();
            t.Name = "Midnight";
            t.WindowBg = Theme.Hex("#0b0d12");
            t.TitleBg = Theme.Hex("#0b0d12");
            t.PanelBg = Theme.Hex("#101319");
            t.PanelAlt = Theme.Hex("#171b23");
            t.Hover = Theme.Hex("#1d2331");
            t.Border = Theme.Hex("#1f2531");
            t.Text = Theme.Hex("#e7eaf1");
            t.Muted = Theme.Hex("#7d879b");
            t.Accent = Theme.Hex("#7c5cff");
            t.AccentText = Theme.Hex("#ffffff");
            t.AccentSoft = Theme.Hex("#241f45");
            t.Danger = Theme.Hex("#ff5c7a");
            t.Success = Theme.Hex("#3ddc97");
            t.Warning = Theme.Hex("#ffb454");
            t.EditorBg = Theme.Hex("#0d1016");
            t.ConsoleBg = Theme.Hex("#090b10");
            t.Gutter = Theme.Hex("#4b5568");
            t.Selection = Theme.Hex("#22304d");
            return t;
        }

        private static Theme Obsidian()
        {
            Theme t = Midnight();
            t.Name = "Obsidian";
            t.WindowBg = Theme.Hex("#000000");
            t.TitleBg = Theme.Hex("#000000");
            t.PanelBg = Theme.Hex("#0a0a0c");
            t.PanelAlt = Theme.Hex("#141418");
            t.Hover = Theme.Hex("#1c1c22");
            t.Border = Theme.Hex("#1b1b21");
            t.Text = Theme.Hex("#efefef");
            t.Muted = Theme.Hex("#767676");
            t.Accent = Theme.Hex("#c9c9c9");
            t.AccentText = Theme.Hex("#0b0b0b");
            t.AccentSoft = Theme.Hex("#232326");
            t.EditorBg = Theme.Hex("#050506");
            t.ConsoleBg = Theme.Hex("#000000");
            t.Gutter = Theme.Hex("#454549");
            t.Selection = Theme.Hex("#2a2a30");
            return t;
        }

        private static Theme Futanium()
        {
            Theme t = Midnight();
            t.Name = "Futanium";
            t.WindowBg = Theme.Hex("#0e1116");
            t.TitleBg = Theme.Hex("#0e1116");
            t.PanelBg = Theme.Hex("#12161d");
            t.PanelAlt = Theme.Hex("#1a2029");
            t.Hover = Theme.Hex("#212936");
            t.Border = Theme.Hex("#232b38");
            t.Text = Theme.Hex("#e8eef6");
            t.Muted = Theme.Hex("#93a2b8");
            t.Accent = Theme.Hex("#4d8dff");
            t.AccentText = Theme.Hex("#ffffff");
            t.AccentSoft = Theme.Hex("#152744");
            t.Danger = Theme.Hex("#ff6b81");
            t.Success = Theme.Hex("#2ee6a8");
            t.Warning = Theme.Hex("#ffc457");
            t.EditorBg = Theme.Hex("#0f131a");
            t.ConsoleBg = Theme.Hex("#0b0e13");
            t.Gutter = Theme.Hex("#55647a");
            t.Selection = Theme.Hex("#1b3557");
            return t;
        }

        private static Theme Sakura()
        {
            Theme t = Midnight();
            t.Name = "Sakura";
            t.WindowBg = Theme.Hex("#120e14");
            t.TitleBg = Theme.Hex("#120e14");
            t.PanelBg = Theme.Hex("#17121b");
            t.PanelAlt = Theme.Hex("#211a26");
            t.Hover = Theme.Hex("#2a2131");
            t.Border = Theme.Hex("#2c2333");
            t.Text = Theme.Hex("#f3ecf5");
            t.Muted = Theme.Hex("#9c8ea6");
            t.Accent = Theme.Hex("#ff8fb1");
            t.AccentText = Theme.Hex("#1a0e14");
            t.AccentSoft = Theme.Hex("#3a2130");
            t.Danger = Theme.Hex("#ff6b81");
            t.Success = Theme.Hex("#7ddfa8");
            t.Warning = Theme.Hex("#ffc86b");
            t.EditorBg = Theme.Hex("#140f17");
            t.ConsoleBg = Theme.Hex("#0f0b12");
            t.Gutter = Theme.Hex("#5e5068");
            t.Selection = Theme.Hex("#3a2740");
            return t;
        }

        private static Theme Daylight()
        {
            Theme t = new Theme();
            t.Name = "Daylight";
            t.WindowBg = Theme.Hex("#f4f5f8");
            t.TitleBg = Theme.Hex("#f8f9fc");
            t.PanelBg = Theme.Hex("#ffffff");
            t.PanelAlt = Theme.Hex("#eef0f6");
            t.Hover = Theme.Hex("#e5e8f1");
            t.Border = Theme.Hex("#d8dce7");
            t.Text = Theme.Hex("#171a21");
            t.Muted = Theme.Hex("#6c7488");
            t.Accent = Theme.Hex("#5b4bff");
            t.AccentText = Theme.Hex("#ffffff");
            t.AccentSoft = Theme.Hex("#e5e2ff");
            t.Danger = Theme.Hex("#d92b4a");
            t.Success = Theme.Hex("#12855a");
            t.Warning = Theme.Hex("#b26b00");
            t.EditorBg = Theme.Hex("#fbfcfe");
            t.ConsoleBg = Theme.Hex("#ffffff");
            t.Gutter = Theme.Hex("#a6adbd");
            t.Selection = Theme.Hex("#d5e2ff");
            return t;
        }

        /// <summary>Puts the user's accent onto a preset, keeping contrast readable.</summary>
        public static void ApplyAccent(Theme theme, Color accent)
        {
            if (theme == null) return;
            theme.Accent = accent;
            theme.AccentText = Theme.Luminance(accent) > 0.62 ? Theme.Hex("#0b0d12") : Color.White;
            theme.AccentSoft = Theme.Blend(theme.PanelBg, accent, theme.IsDark ? 0.28 : 0.16);
        }
    }

    /// <summary>Holds the theme in use and tells every painted control to redraw when it changes.</summary>
    public static class ThemeManager
    {
        public static Theme Current { get; private set; }

        public static event EventHandler Changed;

        static ThemeManager()
        {
            Current = ThemePresets.Create("Midnight");
        }

        public static void Apply(Theme theme)
        {
            if (theme == null) return;
            Current = theme;
            EventHandler handler = Changed;
            if (handler != null) handler(null, EventArgs.Empty);
        }

        public static void Apply(string themeName, string accentHex)
        {
            Theme theme = ThemePresets.Create(themeName);
            if (!string.IsNullOrEmpty(accentHex))
            {
                try
                {
                    ThemePresets.ApplyAccent(theme, Theme.Hex(accentHex));
                }
                catch (ArgumentException)
                {
                    // A malformed accent in settings.ini just falls back to the preset colour.
                }
                catch (FormatException)
                {
                }
            }
            Apply(theme);
        }
    }
}
