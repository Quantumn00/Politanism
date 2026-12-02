using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using Politanism.Controls;
using Politanism.Core;

namespace Politanism.Pages
{
    /// <summary>Everything you can change: palette, accent, editor, window behaviour, files.</summary>
    public sealed class SettingsPage : UserControl
    {
        private readonly Settings _settings;
        private readonly FlowLayoutPanel _stack;
        private readonly List<CardBuilder> _cards = new List<CardBuilder>();
        private readonly List<UiButton> _themeButtons = new List<UiButton>();
        private readonly List<SwatchButton> _swatches = new List<SwatchButton>();
        private readonly ComboBox _fontCombo;
        private readonly ThemedLabel _sizeLabel;
        private readonly ToggleSwitch _lineNumbers;
        private readonly ToggleSwitch _wordWrap;
        private readonly ToggleSwitch _autoBrackets;
        private readonly ToggleSwitch _alwaysOnTop;
        private readonly ToggleSwitch _confirmExit;
        private readonly ToggleSwitch _showClients;
        private readonly ToggleSwitch _showConsole;
        private bool _syncing;

        public event Action Changed;

        public SettingsPage(Settings settings)
        {
            _settings = settings;
            SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = ThemeManager.Current.WindowBg;

            _stack = new FlowLayoutPanel();
            _stack.Dock = DockStyle.Fill;
            _stack.FlowDirection = FlowDirection.TopDown;
            _stack.WrapContents = false;
            _stack.AutoScroll = true;
            _stack.Padding = new Padding(24, 20, 24, 24);
            _stack.BackColor = ThemeManager.Current.WindowBg;
            _stack.Resize += delegate { LayoutCards(); };
            Controls.Add(_stack);

            // ---------------------------------------------------------------- theme
            CardBuilder appearance = AddCard("Appearance");

            FlowLayoutPanel themeRow = NewFlow(474, 30);
            foreach (string name in ThemePresets.Names)
            {
                UiButton button = new UiButton();
                button.Text = name;
                button.Style = ButtonStyle.Outline;
                button.Size = new Size(88, 28);
                button.Margin = new Padding(0, 0, 6, 0);
                string captured = name;
                button.Click += delegate
                {
                    _settings.ThemeName = captured;
                    _settings.AccentHex = string.Empty;
                    ApplyAll();
                };
                themeRow.Controls.Add(button);
                _themeButtons.Add(button);
            }
            appearance.AddRow("Theme", "Palettes you can switch without restarting", themeRow);

            FlowLayoutPanel accentRow = NewFlow(330, 30);
            foreach (string hex in ThemePresets.AccentSwatches)
            {
                SwatchButton swatch = new SwatchButton();
                swatch.Swatch = Theme.Hex(hex);
                swatch.Size = new Size(26, 26);
                swatch.Margin = new Padding(0, 2, 8, 0);
                string captured = hex;
                swatch.Click += delegate
                {
                    _settings.AccentHex = captured;
                    ApplyAll();
                };
                accentRow.Controls.Add(swatch);
                _swatches.Add(swatch);
            }

            UiButton custom = new UiButton();
            custom.Text = "Custom…";
            custom.Icon = IconKind.Sliders;
            custom.Style = ButtonStyle.Ghost;
            custom.Compact = true;
            custom.Size = new Size(96, 28);
            custom.Margin = new Padding(4, 0, 0, 0);
            custom.Click += PickCustomAccent;
            accentRow.Controls.Add(custom);
            appearance.AddRow("Accent", "Used for selection, buttons and the caret line", accentRow);
            appearance.Seal();

            // ---------------------------------------------------------------- editor
            CardBuilder editor = AddCard("Editor");

            _fontCombo = new ComboBox();
            _fontCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _fontCombo.FlatStyle = FlatStyle.Flat;
            _fontCombo.Width = 220;
            _fontCombo.Font = Fonts.Ui(9f);
            _fontCombo.BackColor = ThemeManager.Current.PanelAlt;
            _fontCombo.ForeColor = ThemeManager.Current.Text;
            foreach (string family in MonospaceCandidates())
            {
                _fontCombo.Items.Add(family);
            }
            _fontCombo.SelectedIndexChanged += delegate
            {
                if (_syncing) return;
                if (_fontCombo.SelectedItem == null) return;
                _settings.FontFamily = _fontCombo.SelectedItem.ToString();
                ApplyAll();
            };
            editor.AddRow("Font", "Any monospaced family installed on this PC", _fontCombo);

            Panel sizeRow = new Panel();
            sizeRow.BackColor = Color.Transparent;
            sizeRow.Size = new Size(122, 28);

            UiButton smaller = new UiButton();
            smaller.Icon = IconKind.Minus;
            smaller.Style = ButtonStyle.Outline;
            smaller.Size = new Size(30, 26);
            smaller.Location = new Point(0, 1);
            smaller.Click += delegate
            {
                _settings.FontSize = Math.Max(7f, _settings.FontSize - 0.5f);
                ApplyAll();
            };
            sizeRow.Controls.Add(smaller);

            _sizeLabel = new ThemedLabel();
            _sizeLabel.AutoSize = false;
            _sizeLabel.Size = new Size(56, 26);
            _sizeLabel.Location = new Point(33, 1);
            _sizeLabel.TextAlign = ContentAlignment.MiddleCenter;
            _sizeLabel.Font = Fonts.Ui(9f);
            sizeRow.Controls.Add(_sizeLabel);

            UiButton bigger = new UiButton();
            bigger.Icon = IconKind.Plus;
            bigger.Style = ButtonStyle.Outline;
            bigger.Size = new Size(30, 26);
            bigger.Location = new Point(91, 1);
            bigger.Click += delegate
            {
                _settings.FontSize = Math.Min(24f, _settings.FontSize + 0.5f);
                ApplyAll();
            };
            sizeRow.Controls.Add(bigger);

            editor.AddRow("Font size", null, sizeRow);

            _lineNumbers = AddToggle(editor, "Line numbers", "Show the gutter down the left of the editor",
                _settings.LineNumbers, delegate(bool value) { _settings.LineNumbers = value; });
            _wordWrap = AddToggle(editor, "Word wrap", "Wrap long lines instead of scrolling",
                _settings.WordWrap, delegate(bool value) { _settings.WordWrap = value; });
            _autoBrackets = AddToggle(editor, "Auto brackets", "Type ( [ { or a quote and get the pair",
                _settings.AutoBrackets, delegate(bool value) { _settings.AutoBrackets = value; });
            editor.Seal();

            // ---------------------------------------------------------------- window
            CardBuilder window = AddCard("Window");

            _showClients = AddToggle(window, "Client panel", "Show the right-hand client list",
                _settings.ShowClients, delegate(bool value) { _settings.ShowClients = value; });
            _showConsole = AddToggle(window, "Bottom console", "Keep the console under the editor",
                _settings.ShowConsole, delegate(bool value) { _settings.ShowConsole = value; });
            _alwaysOnTop = AddToggle(window, "Always on top", "Keep Politanism above other windows",
                _settings.AlwaysOnTop, delegate(bool value) { _settings.AlwaysOnTop = value; });
            _confirmExit = AddToggle(window, "Confirm on exit", "Warn when a script has unsaved changes",
                _settings.ConfirmExit, delegate(bool value) { _settings.ConfirmExit = value; });
            window.Seal();

            // ---------------------------------------------------------------- files
            CardBuilder files = AddCard("Files");

            FlowLayoutPanel fileRow = NewFlow(360, 30);
            UiButton openSettings = new UiButton();
            openSettings.Text = "Settings folder";
            openSettings.Icon = IconKind.Folder;
            openSettings.Style = ButtonStyle.Outline;
            openSettings.Compact = true;
            openSettings.Size = new Size(140, 28);
            openSettings.Margin = new Padding(0, 0, 6, 0);
            openSettings.Click += delegate { OpenFolder(Settings.Folder); };
            fileRow.Controls.Add(openSettings);

            UiButton openScripts = new UiButton();
            openScripts.Text = "Scripts folder";
            openScripts.Icon = IconKind.Folder;
            openScripts.Style = ButtonStyle.Outline;
            openScripts.Compact = true;
            openScripts.Size = new Size(132, 28);
            openScripts.Margin = new Padding(0, 0, 6, 0);
            openScripts.Click += delegate { OpenFolder(Settings.ScriptsFolder); };
            fileRow.Controls.Add(openScripts);

            UiButton reset = new UiButton();
            reset.Text = "Reset";
            reset.Icon = IconKind.Refresh;
            reset.Style = ButtonStyle.Danger;
            reset.Compact = true;
            reset.Size = new Size(86, 28);
            reset.Margin = new Padding(0);
            reset.Click += delegate
            {
                _settings.ResetToDefaults();
                ApplyAll();
                Log.Info("Settings reset to defaults.");
            };
            fileRow.Controls.Add(reset);

            files.AddRow("Locations", Settings.ConfigPath, fileRow);
            files.Seal();

            // ---------------------------------------------------------------- about
            CardBuilder about = AddCard("About");

            ThemedLabel block = new ThemedLabel();
            block.AutoSize = false;
            block.Muted = false;
            block.Font = Fonts.Mono("Consolas", 8.75f);
            block.Text = AppInfo.Name + " " + AppInfo.Tag + "  ·  " + AppInfo.Author + "\r\n" +
                         "\r\n" +
                         "Keys\r\n" +
                         "  Ctrl+N          new script          Ctrl+O          open file\r\n" +
                         "  Ctrl+S          save                Ctrl+Shift+S    save as\r\n" +
                         "  Ctrl+Enter/F5   run active script   Ctrl+W          close tab\r\n" +
                         "  Ctrl+Tab        next tab            Ctrl+1..4       switch page\r\n" +
                         "\r\n" +
                         "Console commands\r\n" +
                         "  /help  /clear  /theme <name>  /accent #hex  /run  /save  /new\r\n" +
                         "\r\n" +
                         "This binary is the interface only. No injector, no DLL, no hooking is included.";
            about.AddBlock(block, 168);
            about.Seal();

            LayoutCards();
            SyncControls();

            ThemeManager.Changed += HandleThemeChanged;
        }

        private FlowLayoutPanel NewFlow(int width, int height)
        {
            FlowLayoutPanel flow = new FlowLayoutPanel();
            flow.Size = new Size(width, height);
            flow.WrapContents = false;
            flow.FlowDirection = FlowDirection.LeftToRight;
            flow.BackColor = Color.Transparent;
            return flow;
        }

        private CardBuilder AddCard(string title)
        {
            CardBuilder card = new CardBuilder(title);
            card.Width = Math.Max(520, _stack.ClientSize.Width - 30);
            _cards.Add(card);
            _stack.Controls.Add(card);
            return card;
        }

        private ToggleSwitch AddToggle(CardBuilder card, string title, string subtitle, bool value, Action<bool> setter)
        {
            ToggleSwitch toggle = new ToggleSwitch();
            toggle.Checked = value;
            toggle.Size = new Size(38, 20);
            toggle.CheckedChanged += delegate
            {
                if (_syncing) return;
                setter(toggle.Checked);
                ApplyAll();
            };
            card.AddRow(title, subtitle, toggle);
            return toggle;
        }

        private void LayoutCards()
        {
            int width = Math.Max(520, _stack.ClientSize.Width - 30);
            foreach (CardBuilder card in _cards)
            {
                card.Width = width;
            }
        }

        private void PickCustomAccent(object sender, EventArgs e)
        {
            using (ColorDialog dialog = new ColorDialog())
            {
                dialog.FullOpen = true;
                dialog.AnyColor = true;
                try
                {
                    dialog.Color = ThemeManager.Current.Accent;
                }
                catch (ArgumentException)
                {
                }

                if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
                _settings.AccentHex = Theme.ToHex(dialog.Color);
                ApplyAll();
            }
        }

        private void OpenFolder(string path)
        {
            try
            {
                Process.Start("explorer.exe", "\"" + path + "\"");
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                Log.Error("Could not open folder: " + ex.Message);
            }
        }

        private void ApplyAll()
        {
            _settings.Save();
            ThemeManager.Apply(_settings.ThemeName, _settings.AccentHex);
            SyncControls();

            Action handler = Changed;
            if (handler != null) handler();
        }

        private void SyncControls()
        {
            _syncing = true;
            try
            {
                for (int i = 0; i < _themeButtons.Count; i++)
                {
                    bool selected = string.Equals(ThemePresets.Names[i], _settings.ThemeName, StringComparison.OrdinalIgnoreCase);
                    _themeButtons[i].Style = selected ? ButtonStyle.Primary : ButtonStyle.Outline;
                    _themeButtons[i].Invalidate();
                }

                string accent = (_settings.AccentHex ?? string.Empty).ToLowerInvariant();
                foreach (SwatchButton swatch in _swatches)
                {
                    swatch.Selected = accent.Length > 0 &&
                        string.Equals(Theme.ToHex(swatch.Swatch), accent, StringComparison.OrdinalIgnoreCase);
                }

                int fontIndex = _fontCombo.Items.IndexOf(_settings.FontFamily);
                if (fontIndex >= 0 && _fontCombo.SelectedIndex != fontIndex)
                {
                    _fontCombo.SelectedIndex = fontIndex;
                }

                _sizeLabel.Text = _settings.FontSize.ToString("0.#") + " pt";
                _lineNumbers.Checked = _settings.LineNumbers;
                _wordWrap.Checked = _settings.WordWrap;
                _autoBrackets.Checked = _settings.AutoBrackets;
                _alwaysOnTop.Checked = _settings.AlwaysOnTop;
                _confirmExit.Checked = _settings.ConfirmExit;
                _showClients.Checked = _settings.ShowClients;
                _showConsole.Checked = _settings.ShowConsole;
            }
            finally
            {
                _syncing = false;
            }
        }

        private static IEnumerable<string> MonospaceCandidates()
        {
            List<string> names = new List<string>();
            string[] preferred = { "Consolas", "Cascadia Mono", "Cascadia Code", "JetBrains Mono", "Fira Code", "Lucida Console", "Courier New" };
            foreach (string name in preferred)
            {
                if (IsInstalled(name) && !names.Contains(name)) names.Add(name);
            }

            try
            {
                foreach (FontFamily family in FontFamily.Families)
                {
                    if (!names.Contains(family.Name) && family.Name.Length > 0)
                    {
                        names.Add(family.Name);
                    }
                }
            }
            catch (ArgumentException)
            {
            }

            return names;
        }

        private static bool IsInstalled(string name)
        {
            try
            {
                using (Font font = new Font(name, 9f))
                {
                    return string.Equals(font.Name, name, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        private void HandleThemeChanged(object sender, EventArgs e)
        {
            Theme t = ThemeManager.Current;
            BackColor = t.WindowBg;
            _stack.BackColor = t.WindowBg;
            _fontCombo.BackColor = t.PanelAlt;
            _fontCombo.ForeColor = t.Text;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ThemeManager.Changed -= HandleThemeChanged;
            base.Dispose(disposing);
        }

        /// <summary>Builds one bordered card: a title plus a vertical run of rows.</summary>
        private sealed class CardBuilder : ThemedPanel
        {
            private const int PadX = 16;
            private int _cursor;

            public CardBuilder(string title)
            {
                Surface = Politanism.Controls.Surface.Panel;
                DrawBorder = true;
                Width = 780;
                _cursor = 46;

                ThemedLabel header = new ThemedLabel();
                header.Text = title;
                header.Font = Fonts.UiBold(10f);
                header.AutoSize = false;
                header.Size = new Size(400, 22);
                header.Location = new Point(PadX, 14);
                header.TextAlign = ContentAlignment.MiddleLeft;
                Controls.Add(header);
            }

            public void AddRow(string title, string subtitle, Control right)
            {
                int height = string.IsNullOrEmpty(subtitle) ? 40 : 52;

                Panel row = new Panel();
                row.BackColor = Color.Transparent;
                row.Location = new Point(PadX, _cursor);
                row.Size = new Size(Math.Max(120, Width - PadX * 2), height);
                row.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;

                ThemedLabel label = new ThemedLabel();
                label.Text = title;
                label.Font = Fonts.Ui(9.25f);
                label.AutoSize = false;
                label.Size = new Size(Math.Max(120, row.Width - (right == null ? 8 : right.Width + 20)), 18);
                label.Location = new Point(0, string.IsNullOrEmpty(subtitle) ? 11 : 4);
                label.TextAlign = ContentAlignment.MiddleLeft;
                row.Controls.Add(label);

                if (!string.IsNullOrEmpty(subtitle))
                {
                    ThemedLabel sub = new ThemedLabel();
                    sub.Text = subtitle;
                    sub.Muted = true;
                    sub.Font = Fonts.Ui(8.25f);
                    sub.AutoSize = false;
                    sub.Size = new Size(label.Width, 16);
                    sub.Location = new Point(0, 24);
                    sub.TextAlign = ContentAlignment.MiddleLeft;
                    row.Controls.Add(sub);
                }

                if (right != null)
                {
                    right.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                    right.Location = new Point(
                        Math.Max(0, row.Width - right.Width - 2),
                        Math.Max(0, (row.Height - right.Height) / 2));
                    row.Controls.Add(right);
                }

                Controls.Add(row);
                _cursor += height + 6;
            }

            public void AddBlock(Control block, int height)
            {
                block.Location = new Point(PadX, _cursor);
                block.Size = new Size(Math.Max(120, Width - PadX * 2), height);
                block.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
                Controls.Add(block);
                _cursor += height + 8;
            }

            public void Seal()
            {
                Height = _cursor + 8;
            }
        }
    }
}
