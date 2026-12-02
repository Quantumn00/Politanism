using System;
using System.Drawing;
using System.Windows.Forms;
using Politanism.Core;

namespace Politanism.Controls
{
    /// <summary>Lua editor: syntax colouring, line numbers, tab-to-spaces and Ctrl+Enter to run.</summary>
    public sealed class CodeEditor : UserControl
    {
        private readonly RichTextBox _box;
        private readonly Gutter _gutter;
        private readonly Timer _highlightTimer;
        private readonly Timer _watchTimer;
        private bool _suppress;
        private int _lastFirstLine = -1;
        private int _lastCaretLine = -1;

        public CodeEditor()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = ThemeManager.Current.EditorBg;

            _box = new RichTextBox();
            _box.BorderStyle = BorderStyle.None;
            _box.Dock = DockStyle.Fill;
            _box.DetectUrls = false;
            _box.AcceptsTab = true;
            _box.WordWrap = false;
            _box.ScrollBars = RichTextBoxScrollBars.Both;
            _box.HideSelection = false;
            _box.AutoWordSelection = false;
            _box.Font = Fonts.Mono("Consolas", 10.5f);
            _box.BackColor = ThemeManager.Current.EditorBg;
            _box.ForeColor = ThemeManager.Current.Text;
            _box.ShortcutsEnabled = true;

            _gutter = new Gutter(_box);
            _gutter.Dock = DockStyle.Left;

            // Fill first, then Left, so the gutter keeps its column and the box takes the rest.
            Controls.Add(_box);
            Controls.Add(_gutter);

            _box.TextChanged += BoxTextChanged;
            _box.SelectionChanged += BoxSelectionChanged;
            _box.KeyDown += BoxKeyDown;
            _box.MouseWheel += BoxMouseWheel;

            _highlightTimer = new Timer();
            _highlightTimer.Interval = 130;
            _highlightTimer.Tick += HighlightTick;

            _watchTimer = new Timer();
            _watchTimer.Interval = 90;
            _watchTimer.Tick += WatchTick;
            _watchTimer.Start();

            ThemeManager.Changed += HandleThemeChanged;
        }

        public event EventHandler TextEdited;
        public event EventHandler CaretMoved;
        public event EventHandler ExecuteRequested;

        public RichTextBox Inner
        {
            get { return _box; }
        }

        public string Code
        {
            get { return _box.Text; }
            set
            {
                _suppress = true;
                _box.Text = value ?? string.Empty;
                _suppress = false;
                UpdateGutterWidth();
                ApplyHighlight();
                UpdateGutter();
            }
        }

        public int CaretLine
        {
            get { return _box.GetLineFromCharIndex(_box.SelectionStart) + 1; }
        }

        public int CaretColumn
        {
            get { return _box.SelectionStart - _box.GetFirstCharIndexOfCurrentLine() + 1; }
        }

        public void FocusEditor()
        {
            _box.Focus();
        }

        public void ApplySettings(Settings settings)
        {
            if (settings == null) return;
            _box.Font = Fonts.Mono(settings.FontFamily, settings.FontSize);
            _box.WordWrap = settings.WordWrap;
            _box.ScrollBars = settings.WordWrap ? RichTextBoxScrollBars.Vertical : RichTextBoxScrollBars.Both;
            _gutter.Visible = settings.LineNumbers;
            _gutter.Font = _box.Font;
            UpdateGutterWidth();
            ApplyHighlight();
            _gutter.Invalidate();
        }

        private void HandleThemeChanged(object sender, EventArgs e)
        {
            Theme t = ThemeManager.Current;
            BackColor = t.EditorBg;
            _box.BackColor = t.EditorBg;
            _box.ForeColor = t.Text;
            _box.SelectionBackColor = t.Selection;
            ApplyHighlight();
            _gutter.Invalidate();
        }

        private void BoxTextChanged(object sender, EventArgs e)
        {
            if (_suppress) return;
            UpdateGutterWidth();
            ApplyHighlight();
            _gutter.Invalidate();

            EventHandler handler = TextEdited;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        private void BoxSelectionChanged(object sender, EventArgs e)
        {
            UpdateGutter();
            EventHandler handler = CaretMoved;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        private void BoxMouseWheel(object sender, MouseEventArgs e)
        {
            UpdateGutter();
        }

        private void BoxKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                EventHandler handler = ExecuteRequested;
                if (handler != null) handler(this, EventArgs.Empty);
                return;
            }

            if (e.KeyCode == Keys.Tab && !e.Control && !e.Alt)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                _box.SelectedText = "    ";
                return;
            }

            Settings settings = Settings.Current;
            if (settings == null || !settings.AutoBrackets) return;
            if (e.Control || e.Alt) return;

            string open = null;
            string close = null;

            switch (e.KeyCode)
            {
                case Keys.D9:
                    if (e.Shift) { open = "("; close = ")"; }
                    break;
                case Keys.OemOpenBrackets:
                    if (e.Shift) { open = "{"; close = "}"; }
                    else { open = "["; close = "]"; }
                    break;
                case Keys.Oem7:
                    if (e.Shift) { open = "\""; close = "\""; }
                    else { open = "'"; close = "'"; }
                    break;
            }

            if (open == null) return;

            e.SuppressKeyPress = true;
            e.Handled = true;
            _box.SelectedText = open + close;
            _box.SelectionStart = _box.SelectionStart - 1;
        }

        private void HighlightTick(object sender, EventArgs e)
        {
            _highlightTimer.Stop();
            ApplyHighlight();
        }

        private void WatchTick(object sender, EventArgs e)
        {
            if (_box.IsDisposed) return;
            int firstLine = Native.FirstVisibleLine(_box);
            int caretLine = _box.GetLineFromCharIndex(_box.SelectionStart);
            if (firstLine != _lastFirstLine || caretLine != _lastCaretLine)
            {
                _lastFirstLine = firstLine;
                _lastCaretLine = caretLine;
                _gutter.Invalidate();
            }
        }

        private void ApplyHighlight()
        {
            _highlightTimer.Stop();
            LuaHighlighter.Apply(_box, ThemeManager.Current);
        }

        private void UpdateGutter()
        {
            _gutter.Invalidate();
        }

        private void UpdateGutterWidth()
        {
            if (!_gutter.Visible) return;
            int lines = Math.Max(1, _box.Lines.Length);
            int digits = Math.Max(2, lines.ToString().Length);
            int charWidth;
            using (Graphics g = _gutter.CreateGraphics())
            {
                charWidth = (int)Math.Ceiling(g.MeasureString("9", _box.Font).Width);
            }
            int width = 16 + digits * charWidth;
            if (_gutter.Width != width) _gutter.Width = width;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ThemeManager.Changed -= HandleThemeChanged;
                if (_highlightTimer != null) _highlightTimer.Dispose();
                if (_watchTimer != null) _watchTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        /// <summary>Line-number column painted straight from the RichTextBox's own line metrics.</summary>
        private sealed class Gutter : Control
        {
            private readonly RichTextBox _box;

            public Gutter(RichTextBox box)
            {
                _box = box;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
                Width = 44;
                Font = box.Font;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Theme t = ThemeManager.Current;
                Graphics g = e.Graphics;

                using (SolidBrush brush = new SolidBrush(Theme.Blend(t.EditorBg, t.WindowBg, 0.55)))
                {
                    g.FillRectangle(brush, ClientRectangle);
                }
                using (Pen pen = new Pen(t.Border))
                {
                    g.DrawLine(pen, Width - 1, 0, Width - 1, Height);
                }

                if (_box == null || _box.IsDisposed) return;

                int first = Native.FirstVisibleLine(_box);
                int caret = _box.GetLineFromCharIndex(_box.SelectionStart);

                for (int i = 0; i < 400; i++)
                {
                    int line = first + i;
                    int index = _box.GetFirstCharIndexFromLine(line);
                    if (index < 0) break;

                    Point position = _box.GetPositionFromCharIndex(index);
                    if (position.Y > Height) break;

                    string label = (line + 1).ToString();
                    Color color = line == caret ? t.Accent : Theme.WithAlpha(t.Gutter, 230);
                    Rectangle rect = new Rectangle(0, position.Y, Width - 9, _box.Font.Height);
                    TextRenderer.DrawText(g, label, Font, rect, color, TextFormatFlags.Right | TextFormatFlags.NoPadding);
                }
            }
        }
    }
}
