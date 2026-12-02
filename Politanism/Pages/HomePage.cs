using System;
using System.Drawing;
using System.Windows.Forms;
using Politanism.Controls;
using Politanism.Core;

namespace Politanism.Pages
{
    /// <summary>Landing page: a few numbers, the quick actions and the scripts you touched last.</summary>
    public sealed class HomePage : UserControl
    {
        private readonly Workspace _workspace;
        private readonly ThemedLabel _heading;
        private readonly ThemedLabel _tagline;
        private readonly ThemedLabel _version;
        private readonly ThemedLabel _quickLabel;
        private readonly ThemedLabel _recentLabel;
        private readonly ThemedLabel _hint;
        private readonly ThemedPanel _statScripts;
        private readonly ThemedPanel _statClients;
        private readonly ThemedPanel _statTheme;
        private ThemedLabel _scriptsValue;
        private ThemedLabel _clientsValue;
        private ThemedLabel _themeValue;
        private readonly UiButton _newButton;
        private readonly UiButton _openButton;
        private readonly UiButton _customButton;
        private readonly FlowLayoutPanel _recent;

        public event Action NewScriptRequested;
        public event Action OpenFileRequested;
        public event Action CustomizeRequested;
        public event Action<ScriptDocument> DocumentRequested;

        public HomePage(Workspace workspace)
        {
            _workspace = workspace;

            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = ThemeManager.Current.WindowBg;

            _heading = new ThemedLabel();
            _heading.Text = AppInfo.Name;
            _heading.Font = Fonts.UiBold(22f);
            _heading.AutoSize = false;
            _heading.Size = new Size(420, 40);
            _heading.Location = new Point(32, 24);
            _heading.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(_heading);

            _tagline = new ThemedLabel();
            _tagline.Text = AppInfo.Tagline;
            _tagline.Muted = true;
            _tagline.Font = Fonts.Ui(9.5f);
            _tagline.AutoSize = false;
            _tagline.Size = new Size(460, 22);
            _tagline.Location = new Point(34, 66);
            _tagline.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(_tagline);

            _version = new ThemedLabel();
            _version.Text = AppInfo.Tag;
            _version.Muted = true;
            _version.Font = Fonts.Ui(8.5f);
            _version.AutoSize = false;
            _version.Size = new Size(120, 22);
            _version.TextAlign = ContentAlignment.MiddleRight;
            _version.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            Controls.Add(_version);

            _statScripts = MakeCard(out _scriptsValue, "Scripts", "in your workspace");
            _statClients = MakeCard(out _clientsValue, "Clients", "Roblox windows seen");
            _statTheme = MakeCard(out _themeValue, "Theme", "current look");
            Controls.Add(_statScripts);
            Controls.Add(_statClients);
            Controls.Add(_statTheme);

            _quickLabel = new ThemedLabel();
            _quickLabel.Text = "QUICK ACTIONS";
            _quickLabel.Muted = true;
            _quickLabel.Font = Fonts.UiBold(8.25f);
            _quickLabel.AutoSize = false;
            _quickLabel.Size = new Size(240, 18);
            Controls.Add(_quickLabel);

            _newButton = new UiButton();
            _newButton.Text = "New script";
            _newButton.Icon = IconKind.Plus;
            _newButton.Style = ButtonStyle.Primary;
            _newButton.Size = new Size(132, 32);
            _newButton.Click += delegate { Raise(NewScriptRequested); };
            Controls.Add(_newButton);

            _openButton = new UiButton();
            _openButton.Text = "Open file";
            _openButton.Icon = IconKind.Folder;
            _openButton.Style = ButtonStyle.Outline;
            _openButton.Size = new Size(122, 32);
            _openButton.Click += delegate { Raise(OpenFileRequested); };
            Controls.Add(_openButton);

            _customButton = new UiButton();
            _customButton.Text = "Customize";
            _customButton.Icon = IconKind.Sliders;
            _customButton.Style = ButtonStyle.Ghost;
            _customButton.Size = new Size(122, 32);
            _customButton.Click += delegate { Raise(CustomizeRequested); };
            Controls.Add(_customButton);

            _recentLabel = new ThemedLabel();
            _recentLabel.Text = "RECENT SCRIPTS";
            _recentLabel.Muted = true;
            _recentLabel.Font = Fonts.UiBold(8.25f);
            _recentLabel.AutoSize = false;
            _recentLabel.Size = new Size(240, 18);
            Controls.Add(_recentLabel);

            _recent = new FlowLayoutPanel();
            _recent.FlowDirection = FlowDirection.TopDown;
            _recent.WrapContents = false;
            _recent.AutoScroll = true;
            _recent.BackColor = Color.Transparent;
            Controls.Add(_recent);

            _hint = new ThemedLabel();
            _hint.Text = "Ctrl+N new   ·   Ctrl+O open   ·   Ctrl+S save   ·   Ctrl+Enter run   ·   Ctrl+1-4 switch page";
            _hint.Muted = true;
            _hint.Font = Fonts.Ui(8.25f);
            _hint.AutoSize = false;
            _hint.Size = new Size(620, 20);
            _hint.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            Controls.Add(_hint);

            ThemeManager.Changed += HandleThemeChanged;
            RefreshData();
        }

        private ThemedPanel MakeCard(out ThemedLabel valueLabel, string caption, string sub)
        {
            ThemedPanel card = new ThemedPanel();
            card.Surface = Surface.Panel;
            card.DrawBorder = true;
            card.Size = new Size(220, 92);

            ThemedLabel captionLabel = new ThemedLabel();
            captionLabel.Text = caption.ToUpperInvariant();
            captionLabel.Muted = true;
            captionLabel.Font = Fonts.UiBold(8.25f);
            captionLabel.AutoSize = false;
            captionLabel.Size = new Size(180, 16);
            captionLabel.Location = new Point(16, 14);
            card.Controls.Add(captionLabel);

            valueLabel = new ThemedLabel();
            valueLabel.Font = Fonts.UiBold(17f);
            valueLabel.AutoSize = false;
            valueLabel.Size = new Size(180, 30);
            valueLabel.Location = new Point(16, 32);
            valueLabel.TextAlign = ContentAlignment.MiddleLeft;
            card.Controls.Add(valueLabel);

            ThemedLabel subLabel = new ThemedLabel();
            subLabel.Text = sub;
            subLabel.Muted = true;
            subLabel.Font = Fonts.Ui(8.25f);
            subLabel.AutoSize = false;
            subLabel.Size = new Size(180, 16);
            subLabel.Location = new Point(16, 64);
            card.Controls.Add(subLabel);

            return card;
        }

        private static void Raise(Action action)
        {
            if (action != null) action();
        }

        public void RefreshData()
        {
            _scriptsValue.Text = _workspace == null ? "0" : _workspace.Documents.Count.ToString();
            _themeValue.Text = ThemeManager.Current.Name;
            _clientsValue.Text = ClientCount();

            if (_recent == null) return;

            int width = Math.Max(240, Width - 70);
            _recent.SuspendLayout();
            ClearRecent();
            int shown = 0;
            if (_workspace != null)
            {
                foreach (ScriptDocument doc in _workspace.Documents)
                {
                    if (shown >= 6) break;
                    UiButton button = new UiButton();
                    button.Text = doc.Title + (doc.Dirty ? "  •" : string.Empty);
                    button.Icon = IconKind.File;
                    button.Style = ButtonStyle.Outline;
                    button.Compact = true;
                    button.Size = new Size(Math.Min(420, width), 30);
                    button.Margin = new Padding(0, 0, 0, 6);
                    ScriptDocument captured = doc;
                    button.Click += delegate { Raise(DocumentRequested, captured); };
                    _recent.Controls.Add(button);
                    shown++;
                }
            }
            _recent.ResumeLayout(true);
        }

        private void Raise(Action<ScriptDocument> action, ScriptDocument document)
        {
            if (action != null) action(document);
        }

        private void ClearRecent()
        {
            System.Collections.Generic.List<Control> stale = new System.Collections.Generic.List<Control>();
            foreach (Control control in _recent.Controls) stale.Add(control);
            _recent.Controls.Clear();
            foreach (Control control in stale) control.Dispose();
        }

        private static string ClientCount()
        {
            try
            {
                return System.Diagnostics.Process.GetProcessesByName("RobloxPlayerBeta").Length.ToString();
            }
            catch (InvalidOperationException)
            {
                return "0";
            }
            catch (System.ComponentModel.Win32Exception)
            {
                return "0";
            }
        }

        private void Relayout()
        {
            if (Width <= 0) return;
            if (_version == null || _statScripts == null || _recent == null || _hint == null) return;

            _version.Location = new Point(Width - 152, 34);

            int available = Math.Max(540, Width - 64);
            int gap = 16;
            int cardWidth = Math.Max(170, (available - gap * 2) / 3);

            _statScripts.Size = new Size(cardWidth, 92);
            _statClients.Size = new Size(cardWidth, 92);
            _statTheme.Size = new Size(cardWidth, 92);

            _statScripts.Location = new Point(32, 108);
            _statClients.Location = new Point(32 + cardWidth + gap, 108);
            _statTheme.Location = new Point(32 + (cardWidth + gap) * 2, 108);

            _quickLabel.Location = new Point(34, 222);
            _newButton.Location = new Point(32, 246);
            _openButton.Location = new Point(32 + _newButton.Width + 10, 246);
            _customButton.Location = new Point(32 + _newButton.Width + _openButton.Width + 20, 246);

            _recentLabel.Location = new Point(34, 302);
            _recent.Location = new Point(32, 326);
            _recent.Size = new Size(available, Math.Max(120, Height - 326 - 64));

            _hint.Location = new Point(34, Height - 40);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Relayout();
            if (_recent != null)
            {
                int width = Math.Max(240, Width - 70);
                foreach (Control control in _recent.Controls)
                {
                    control.Width = Math.Min(420, width);
                }
            }
        }

        private void HandleThemeChanged(object sender, EventArgs e)
        {
            BackColor = ThemeManager.Current.WindowBg;
            RefreshData();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ThemeManager.Changed -= HandleThemeChanged;
            base.Dispose(disposing);
        }
    }
}
