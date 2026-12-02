using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Politanism.Core;

namespace Politanism.Controls
{
    /// <summary>Shared paint helpers.</summary>
    public static class Draw
    {
        public static GraphicsPath Rounded(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (radius <= 0.5f || rect.Width <= 0 || rect.Height <= 0)
            {
                path.AddRectangle(rect);
                return path;
            }

            float d = radius * 2f;
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;

            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRounded(Graphics g, RectangleF rect, float radius, Color color)
        {
            if (color.A == 0) return;
            using (GraphicsPath path = Rounded(rect, radius))
            using (SolidBrush brush = new SolidBrush(color))
            {
                g.FillPath(brush, path);
            }
        }

        public static void StrokeRounded(Graphics g, RectangleF rect, float radius, Color color, float width = 1f)
        {
            RectangleF inner = RectangleF.Inflate(rect, -width / 2f, -width / 2f);
            using (GraphicsPath path = Rounded(inner, radius))
            using (Pen pen = new Pen(color, width))
            {
                g.DrawPath(pen, path);
            }
        }

        public static void Fill(Graphics g, Rectangle rect, Color color)
        {
            if (color.A == 0 || rect.Width <= 0 || rect.Height <= 0) return;
            using (SolidBrush brush = new SolidBrush(color))
            {
                g.FillRectangle(brush, rect);
            }
        }

        public const TextFormatFlags ButtonText =
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;

        public const TextFormatFlags RowText =
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
    }

    /// <summary>Cached fonts so the theme can change sizes without leaking handles.</summary>
    public static class Fonts
    {
        private static readonly Dictionary<string, Font> Cache = new Dictionary<string, Font>(StringComparer.Ordinal);

        public static Font Get(string family, float size, FontStyle style)
        {
            if (string.IsNullOrEmpty(family)) family = "Segoe UI";
            string key = family + "|" + size.ToString("0.##") + "|" + (int)style;
            Font font;
            if (Cache.TryGetValue(key, out font)) return font;

            try
            {
                font = new Font(family, size, style);
            }
            catch (ArgumentException)
            {
                font = new Font("Segoe UI", size, style);
            }
            Cache[key] = font;
            return font;
        }

        public static Font Ui(float size)
        {
            return Get("Segoe UI", size, FontStyle.Regular);
        }

        public static Font UiBold(float size)
        {
            return Get("Segoe UI", size, FontStyle.Bold);
        }

        public static Font Mono(string family, float size)
        {
            return Get(string.IsNullOrEmpty(family) ? "Consolas" : family, size, FontStyle.Regular);
        }
    }

    public sealed class ItemEventArgs : EventArgs
    {
        public int Index { get; private set; }

        public ItemEventArgs(int index)
        {
            Index = index;
        }
    }

    /// <summary>Base for everything this app paints itself.</summary>
    public abstract class ThemedControl : Control
    {
        protected ThemedControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = ThemeManager.Current.WindowBg;
            ForeColor = ThemeManager.Current.Text;
            Font = Fonts.Ui(9f);
            ThemeManager.Changed += HandleThemeChanged;
        }

        protected Theme T
        {
            get { return ThemeManager.Current; }
        }

        /// <summary>The colour this control sits on, so rounded edges blend in.</summary>
        protected Color Backdrop()
        {
            if (Parent != null && Parent.BackColor.A == 255) return Parent.BackColor;
            return T.WindowBg;
        }

        private void HandleThemeChanged(object sender, EventArgs e)
        {
            ForeColor = T.Text;
            OnThemeChanged();
            Invalidate();
        }

        protected virtual void OnThemeChanged()
        {
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ThemeManager.Changed -= HandleThemeChanged;
            base.Dispose(disposing);
        }
    }

    public enum Surface
    {
        Window,
        Title,
        Panel,
        PanelAlt,
        Editor,
        Console
    }

    public class ThemedPanel : Panel
    {
        public Surface Surface { get; set; }

        public bool DrawBorder { get; set; }

        public bool TransparentBack { get; set; }

        public ThemedPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            Surface = Surface.Panel;
            BackColor = ThemeManager.Current.PanelBg;
            ForeColor = ThemeManager.Current.Text;
            Font = Fonts.Ui(9f);
            ThemeManager.Changed += HandleThemeChanged;
        }

        protected Color Resolve(Surface surface)
        {
            Theme t = ThemeManager.Current;
            switch (surface)
            {
                case Surface.Window: return t.WindowBg;
                case Surface.Title: return t.TitleBg;
                case Surface.PanelAlt: return t.PanelAlt;
                case Surface.Editor: return t.EditorBg;
                case Surface.Console: return t.ConsoleBg;
                default: return t.PanelBg;
            }
        }

        private void HandleThemeChanged(object sender, EventArgs e)
        {
            BackColor = Resolve(Surface);
            ForeColor = ThemeManager.Current.Text;
            OnThemeChanged();
            Invalidate(true);
        }

        protected virtual void OnThemeChanged()
        {
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color color = Resolve(Surface);
            using (SolidBrush brush = new SolidBrush(color))
            {
                e.Graphics.FillRectangle(brush, ClientRectangle);
            }

            if (DrawBorder)
            {
                Color border = ThemeManager.Current.Border;
                using (Pen pen = new Pen(border))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, Math.Max(0, Width - 1), Math.Max(0, Height - 1));
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ThemeManager.Changed -= HandleThemeChanged;
            base.Dispose(disposing);
        }
    }

    public class ThemedLabel : Label
    {
        private bool _muted;

        public bool Muted
        {
            get { return _muted; }
            set
            {
                _muted = value;
                ForeColor = value ? ThemeManager.Current.Muted : ThemeManager.Current.Text;
            }
        }

        public ThemedLabel()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            AutoSize = true;
            ForeColor = ThemeManager.Current.Text;
            Font = Fonts.Ui(9f);
            ThemeManager.Changed += HandleThemeChanged;
        }

        private void HandleThemeChanged(object sender, EventArgs e)
        {
            ForeColor = Muted ? ThemeManager.Current.Muted : ThemeManager.Current.Text;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ForeColor = Muted ? ThemeManager.Current.Muted : ThemeManager.Current.Text;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ThemeManager.Changed -= HandleThemeChanged;
            base.Dispose(disposing);
        }
    }

    public enum ButtonStyle
    {
        Primary,
        Ghost,
        Outline,
        Danger,
        Subtle
    }

    public class UiButton : ThemedControl
    {
        private bool _hover;
        private bool _down;

        public ButtonStyle Style { get; set; }
        public IconKind Icon { get; set; }
        public int Radius { get; set; }
        public bool Compact { get; set; }

        public UiButton()
        {
            Style = ButtonStyle.Ghost;
            Icon = IconKind.None;
            Radius = 6;
            Size = new Size(92, 30);
            Cursor = Cursors.Hand;
            Font = Fonts.Ui(9f);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            base.OnMouseEnter(e);
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _down = false;
            base.OnMouseLeave(e);
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) _down = true;
            base.OnMouseDown(e);
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _down = false;
            base.OnMouseUp(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme t = T;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color fill;
            Color text;
            Color border = Color.Empty;

            switch (Style)
            {
                case ButtonStyle.Primary:
                    fill = _down ? Theme.Blend(t.Accent, Color.Black, 0.18)
                         : _hover ? Theme.Blend(t.Accent, Color.White, 0.1)
                         : t.Accent;
                    text = t.AccentText;
                    break;

                case ButtonStyle.Outline:
                    fill = _hover ? t.Hover : t.PanelBg;
                    text = Enabled ? t.Text : t.Muted;
                    border = _hover ? Theme.Blend(t.Border, t.Accent, 0.4) : t.Border;
                    break;

                case ButtonStyle.Danger:
                    fill = _hover ? Theme.Blend(t.PanelBg, t.Danger, 0.18) : Theme.Blend(t.PanelBg, t.Danger, 0.08);
                    text = t.Danger;
                    border = Theme.WithAlpha(t.Danger, _hover ? 140 : 70);
                    break;

                case ButtonStyle.Subtle:
                    fill = _hover ? t.Hover : Color.Empty;
                    text = _hover ? t.Text : t.Muted;
                    break;

                default:
                    fill = _down ? t.Hover : _hover ? t.Hover : Color.Empty;
                    text = Enabled ? t.Text : t.Muted;
                    break;
            }

            if (!Enabled)
            {
                fill = Color.Empty;
                text = t.Muted;
            }

            Draw.Fill(g, ClientRectangle, Backdrop());
            RectangleF body = new RectangleF(0, 0, Width - 1, Height - 1);
            if (fill.A != 0) Draw.FillRounded(g, body, Radius, fill);
            if (border != Color.Empty) Draw.StrokeRounded(g, body, Radius, border);

            int pad = Compact ? 8 : 12;
            int iconSize = Compact ? 12 : 14;
            int textWidth = TextRenderer.MeasureText(Text ?? string.Empty, Font).Width;
            bool hasIcon = Icon != IconKind.None;
            int contentWidth = (hasIcon ? iconSize + 7 : 0) + textWidth;
            int startX = Math.Max(pad, (Width - contentWidth) / 2);

            if (hasIcon)
            {
                Rectangle iconRect = new Rectangle(startX, (Height - iconSize) / 2, iconSize, iconSize);
                Icons.Draw(g, Icon, iconRect, text, 1.6f);
                startX += iconSize + 7;
            }

            Rectangle textRect = new Rectangle(startX, 0, Math.Max(0, Width - startX - pad / 2), Height);
            TextRenderer.DrawText(g, Text ?? string.Empty, Font, textRect, text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding |
                TextFormatFlags.EndEllipsis);
        }
    }

    public class ToggleSwitch : ThemedControl
    {
        private bool _checked;

        public event EventHandler CheckedChanged;

        public ToggleSwitch()
        {
            Size = new Size(38, 20);
            Cursor = Cursors.Hand;
        }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                EventHandler handler = CheckedChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme t = T;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Draw.Fill(g, ClientRectangle, Backdrop());

            RectangleF track = new RectangleF(0, 0, Width - 1, Height - 1);
            float radius = track.Height / 2f;
            Draw.FillRounded(g, track, radius, _checked ? t.Accent : Theme.Blend(t.PanelAlt, t.Border, 0.5));
            Draw.StrokeRounded(g, track, radius, _checked ? Theme.Blend(t.Accent, Color.White, 0.15) : t.Border);

            float knob = track.Height - 6f;
            float knobX = _checked ? track.Right - knob - 3f : track.X + 3f;
            using (SolidBrush brush = new SolidBrush(_checked ? t.AccentText : t.Muted))
            {
                g.FillEllipse(brush, knobX, track.Y + 3f, knob, knob);
            }
        }
    }

    public class SwatchButton : ThemedControl
    {
        private bool _selected;

        public Color Swatch { get; set; }

        public bool Selected
        {
            get { return _selected; }
            set
            {
                if (_selected == value) return;
                _selected = value;
                Invalidate();
            }
        }

        public SwatchButton()
        {
            Swatch = ThemeManager.Current.Accent;
            Size = new Size(26, 26);
            Cursor = Cursors.Hand;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme t = T;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Draw.Fill(g, ClientRectangle, Backdrop());

            RectangleF body = new RectangleF(3, 3, Width - 7, Height - 7);
            Draw.FillRounded(g, body, 7, Swatch);
            if (_selected)
            {
                Draw.StrokeRounded(g, new RectangleF(0, 0, Width - 1, Height - 1), 9, Theme.Blend(t.Text, t.Accent, 0.5), 1.6f);
            }
            else
            {
                Draw.StrokeRounded(g, new RectangleF(0, 0, Width - 1, Height - 1), 9, Theme.WithAlpha(t.Border, 200));
            }
        }
    }

    /// <summary>Re-colours the stock WinForms controls (text boxes, combo boxes) after a theme change.</summary>
    public static class ThemeApplier
    {
        public static void Apply(Control root)
        {
            if (root == null) return;
            Theme t = ThemeManager.Current;

            TextBox textBox = root as TextBox;
            if (textBox != null)
            {
                textBox.BackColor = t.PanelAlt;
                textBox.ForeColor = t.Text;
                textBox.BorderStyle = BorderStyle.None;
            }
            else
            {
                RichTextBox richText = root as RichTextBox;
                if (richText != null)
                {
                    richText.BackColor = t.EditorBg;
                    richText.ForeColor = t.Text;
                    richText.BorderStyle = BorderStyle.None;
                }
                else
                {
                    ComboBox combo = root as ComboBox;
                    if (combo != null)
                    {
                        combo.BackColor = t.PanelAlt;
                        combo.ForeColor = t.Text;
                        combo.FlatStyle = FlatStyle.Flat;
                    }
                    else
                    {
                        Label label = root as Label;
                        if (label != null && !(label is ThemedLabel) && label.BackColor.A == 255)
                        {
                            label.BackColor = Color.Transparent;
                            label.ForeColor = t.Text;
                        }
                    }
                }
            }

            foreach (Control child in root.Controls)
            {
                Apply(child);
            }
        }
    }
}
