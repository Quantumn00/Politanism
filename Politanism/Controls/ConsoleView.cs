using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Politanism.Core;

namespace Politanism.Controls
{
    /// <summary>Output view with a filter, a clear button and (optionally) a command line.</summary>
    public sealed class ConsoleView : UserControl
    {
        private sealed class Entry
        {
            public string Text;
            public LogKind Kind;
            public DateTime At;
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private readonly RichTextBox _output;
        private readonly TextBox _filter;
        private readonly TextBox _input;
        private readonly ThemedLabel _counter;
        private readonly ThemedPanel _promptRow;
        private bool _prompt;

        public ConsoleView()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = ThemeManager.Current.ConsoleBg;

            _output = new RichTextBox();
            _output.BorderStyle = BorderStyle.None;
            _output.Dock = DockStyle.Fill;
            _output.ReadOnly = true;
            _output.DetectUrls = false;
            _output.BackColor = ThemeManager.Current.ConsoleBg;
            _output.ForeColor = ThemeManager.Current.Text;
            _output.Font = Fonts.Mono("Consolas", 9.5f);
            _output.WordWrap = true;
            _output.ScrollBars = RichTextBoxScrollBars.Vertical;

            ThemedPanel header = new ThemedPanel();
            header.Dock = DockStyle.Top;
            header.Height = 30;
            header.Surface = Surface.Console;
            header.Padding = new Padding(12, 0, 10, 0);

            ThemedLabel title = new ThemedLabel();
            title.Text = "CONSOLE";
            title.Font = Fonts.UiBold(8.25f);
            title.Muted = true;
            title.Dock = DockStyle.Left;
            title.TextAlign = ContentAlignment.MiddleLeft;
            title.AutoSize = false;
            title.Width = 78;
            header.Controls.Add(title);

            UiButton clear = new UiButton();
            clear.Text = "Clear";
            clear.Icon = IconKind.Trash;
            clear.Style = ButtonStyle.Subtle;
            clear.Compact = true;
            clear.Size = new Size(72, 24);
            clear.Dock = DockStyle.Right;
            clear.Margin = new Padding(0, 3, 0, 3);
            clear.Click += delegate { Clear(); };
            header.Controls.Add(clear);

            _counter = new ThemedLabel();
            _counter.Text = "0 lines";
            _counter.Muted = true;
            _counter.Font = Fonts.Ui(8.25f);
            _counter.AutoSize = false;
            _counter.Width = 62;
            _counter.Dock = DockStyle.Right;
            _counter.TextAlign = ContentAlignment.MiddleRight;
            header.Controls.Add(_counter);

            ThemedPanel filterHost = new ThemedPanel();
            filterHost.Surface = Surface.PanelAlt;
            filterHost.Dock = DockStyle.Right;
            filterHost.Width = 170;
            filterHost.Padding = new Padding(8, 6, 10, 6);

            _filter = new TextBox();
            _filter.BorderStyle = BorderStyle.None;
            _filter.Dock = DockStyle.Fill;
            _filter.BackColor = ThemeManager.Current.PanelAlt;
            _filter.ForeColor = ThemeManager.Current.Text;
            _filter.Font = Fonts.Ui(8.75f);
            _filter.TextChanged += delegate { Render(); };
            filterHost.Controls.Add(_filter);
            header.Controls.Add(filterHost);
            _filter.Dock = DockStyle.Fill;

            _input = new TextBox();
            _input.BorderStyle = BorderStyle.None;
            _input.BackColor = ThemeManager.Current.PanelAlt;
            _input.ForeColor = ThemeManager.Current.Text;
            _input.Font = Fonts.Mono("Consolas", 9.5f);
            _input.Dock = DockStyle.Fill;
            _input.KeyDown += InputKeyDown;

            _promptRow = new ThemedPanel();
            _promptRow.Dock = DockStyle.Bottom;
            _promptRow.Height = 28;
            _promptRow.Surface = Surface.Console;
            _promptRow.Padding = new Padding(12, 5, 12, 5);

            ThemedLabel caret = new ThemedLabel();
            caret.Text = "\u203A";
            caret.Font = Fonts.UiBold(10f);
            caret.Dock = DockStyle.Left;
            caret.AutoSize = false;
            caret.Width = 14;
            caret.TextAlign = ContentAlignment.MiddleLeft;
            _promptRow.Controls.Add(caret);
            _promptRow.Controls.Add(_input);
            _input.Dock = DockStyle.Fill;
            _input.BringToFront();

            Controls.Add(_output);
            Controls.Add(_promptRow);
            Controls.Add(header);

            _promptRow.Visible = false;
            _prompt = false;

            Log.Written += OnLogEntry;
            ThemeManager.Changed += HandleThemeChanged;

            Add(new Entry { Text = "Politanism " + AppInfo.Tag + " ready. Ctrl+Enter runs the active script.", Kind = LogKind.Info, At = DateTime.Now });
        }

        public event Action<string> CommandSubmitted;

        public bool ShowPrompt
        {
            get { return _prompt; }
            set
            {
                _prompt = value;
                _promptRow.Visible = value;
            }
        }

        public void Clear()
        {
            _entries.Clear();
            _output.Clear();
            UpdateCounter();
        }

        public void Write(string message, LogKind kind)
        {
            Add(new Entry { Text = message ?? string.Empty, Kind = kind, At = DateTime.Now });
        }

        private void Add(Entry entry)
        {
            _entries.Add(entry);
            if (_entries.Count > 4000) _entries.RemoveAt(0);
            if (Matches(entry)) AppendEntry(entry);
            UpdateCounter();
        }

        private bool Matches(Entry entry)
        {
            string filter = _filter == null ? string.Empty : _filter.Text.Trim();
            if (filter.Length == 0) return true;
            return entry.Text.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void Render()
        {
            if (_output.IsDisposed) return;
            Native.Suspend(_output);
            try
            {
                _output.Clear();
                foreach (Entry entry in _entries)
                {
                    if (Matches(entry)) AppendEntry(entry);
                }
            }
            finally
            {
                Native.Resume(_output);
            }
            _output.SelectionStart = _output.TextLength;
            _output.ScrollToCaret();
            UpdateCounter();
        }

        private void AppendEntry(Entry entry)
        {
            Theme t = ThemeManager.Current;
            _output.SelectionStart = _output.TextLength;
            _output.SelectionLength = 0;

            _output.SelectionColor = Theme.WithAlpha(t.Muted, 200);
            _output.AppendText(entry.At.ToString("HH:mm:ss") + "   ");

            _output.SelectionColor = ColorFor(entry.Kind, t);
            _output.AppendText(entry.Text + Environment.NewLine);

            _output.SelectionStart = _output.TextLength;
            _output.ScrollToCaret();
        }

        private static Color ColorFor(LogKind kind, Theme t)
        {
            switch (kind)
            {
                case LogKind.Success: return t.Success;
                case LogKind.Warn: return t.Warning;
                case LogKind.Error: return t.Danger;
                case LogKind.Command: return Theme.Blend(t.Accent, Color.White, 0.25);
                default: return t.Text;
            }
        }

        private void UpdateCounter()
        {
            if (_counter == null || _counter.IsDisposed) return;
            _counter.Text = _entries.Count + (_entries.Count == 1 ? " line" : " lines");
        }

        private void OnLogEntry(string message, LogKind kind)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(new Action<string, LogKind>(OnLogEntry), message, kind);
                }
                catch (InvalidOperationException)
                {
                }
                return;
            }
            Add(new Entry { Text = message, Kind = kind, At = DateTime.Now });
        }

        private void InputKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            e.Handled = true;

            string command = _input.Text.Trim();
            _input.Clear();
            if (command.Length == 0) return;

            Log.Command(command);
            Action<string> handler = CommandSubmitted;
            if (handler != null) handler(command);
        }

        private void HandleThemeChanged(object sender, EventArgs e)
        {
            Theme t = ThemeManager.Current;
            BackColor = t.ConsoleBg;
            _output.BackColor = t.ConsoleBg;
            _output.ForeColor = t.Text;
            _filter.BackColor = t.PanelAlt;
            _filter.ForeColor = t.Text;
            _input.BackColor = t.PanelAlt;
            _input.ForeColor = t.Text;
            Render();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Log.Written -= OnLogEntry;
                ThemeManager.Changed -= HandleThemeChanged;
            }
            base.Dispose(disposing);
        }
    }
}
