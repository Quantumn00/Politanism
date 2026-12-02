using System;
using System.Drawing;
using System.Windows.Forms;
using Politanism.Controls;
using Politanism.Core;
using Politanism.Pages;

namespace Politanism
{
    /// <summary>Borderless shell window: title bar, page host, status bar.</summary>
    public sealed class MainForm : Form
    {
        private readonly Settings _settings;
        private readonly Workspace _workspace;

        private ThemedPanel _titleBar;
        private Panel _titleLine;
        private NavTabs _nav;
        private UiButton _minButton;
        private UiButton _maxButton;
        private UiButton _closeButton;
        private UiButton _userButton;

        private ThemedPanel _statusBar;
        private ThemedLabel _statusLeft;
        private ThemedLabel _statusRight;

        private Panel _pageHost;
        private HomePage _home;
        private EditorPage _editor;
        private ConsolePage _consolePage;
        private SettingsPage _settingsPage;

        private Control _current;
        private bool _navigating;
        private readonly StartupOptions _startup;

        public MainForm() : this(null)
        {
        }

        public MainForm(StartupOptions startup)
        {
            _startup = startup ?? new StartupOptions();

            _settings = Settings.Load();
            if (!string.IsNullOrEmpty(_startup.Theme)) _settings.ThemeName = _startup.Theme;
            Settings.Current = _settings;
            ThemeManager.Apply(_settings.ThemeName, _settings.AccentHex);

            _workspace = new Workspace();

            SuspendLayout();

            AutoScaleMode = AutoScaleMode.None;
            Font = Fonts.Ui(9f);
            Text = AppInfo.Name;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1000, 640);
            Size = new Size(
                Math.Max(1000, _settings.WindowWidth),
                Math.Max(640, _settings.WindowHeight));
            BackColor = ThemeManager.Current.WindowBg;
            KeyPreview = true;
            DoubleBuffered = true;

            BuildPages();
            BuildStatusBar();
            BuildTitleBar();

            Controls.Add(_pageHost);
            Controls.Add(_statusBar);
            Controls.Add(_titleBar);

            _workspace.LoadFolder();
            _editor.RefreshDocuments();

            ThemeManager.Changed += HandleThemeChanged;

            Navigate(_startup.Page);
            ApplyChrome();
            TopMost = _settings.AlwaysOnTop;

            ResumeLayout(true);
        }

        private void BuildPages()
        {
            _pageHost = new Panel();
            _pageHost.Dock = DockStyle.Fill;
            _pageHost.BackColor = ThemeManager.Current.WindowBg;

            _home = new HomePage(_workspace);
            _home.Dock = DockStyle.Fill;
            _home.Visible = false;
            _home.NewScriptRequested += delegate
            {
                Navigate(1);
                _editor.NewDocument();
            };
            _home.OpenFileRequested += delegate
            {
                Navigate(1);
                _editor.OpenFile();
            };
            _home.CustomizeRequested += delegate { Navigate(3); };
            _home.DocumentRequested += delegate(ScriptDocument document)
            {
                Navigate(1);
                _editor.SelectDocument(document);
            };

            _editor = new EditorPage(_workspace, _settings);
            _editor.Dock = DockStyle.Fill;
            _editor.Visible = false;
            _editor.StatusChanged += UpdateStatus;

            _consolePage = new ConsolePage();
            _consolePage.Dock = DockStyle.Fill;
            _consolePage.Visible = false;
            _consolePage.View.CommandSubmitted += HandleCommand;

            _settingsPage = new SettingsPage(_settings);
            _settingsPage.Dock = DockStyle.Fill;
            _settingsPage.Visible = false;
            _settingsPage.Changed += HandleSettingsChanged;

            _pageHost.Controls.Add(_home);
            _pageHost.Controls.Add(_editor);
            _pageHost.Controls.Add(_consolePage);
            _pageHost.Controls.Add(_settingsPage);
        }

        private void BuildStatusBar()
        {
            _statusBar = new ThemedPanel();
            _statusBar.Surface = Surface.Panel;
            _statusBar.Dock = DockStyle.Bottom;
            _statusBar.Height = 28;

            _statusLeft = new ThemedLabel();
            _statusLeft.AutoSize = false;
            _statusLeft.Dock = DockStyle.Fill;
            _statusLeft.Muted = true;
            _statusLeft.Font = Fonts.Ui(8.5f);
            _statusLeft.Padding = new Padding(16, 0, 0, 0);
            _statusLeft.TextAlign = ContentAlignment.MiddleLeft;
            _statusLeft.Text = "Ready";
            _statusBar.Controls.Add(_statusLeft);

            _statusRight = new ThemedLabel();
            _statusRight.AutoSize = false;
            _statusRight.Dock = DockStyle.Right;
            _statusRight.Width = 400;
            _statusRight.Muted = true;
            _statusRight.Font = Fonts.Ui(8.5f);
            _statusRight.Padding = new Padding(0, 0, 16, 0);
            _statusRight.TextAlign = ContentAlignment.MiddleRight;
            _statusRight.Text = "UTF-8   ·   Lua   ·   Spaces: 4";
            _statusBar.Controls.Add(_statusRight);
        }

        private void BuildTitleBar()
        {
            _titleBar = new ThemedPanel();
            _titleBar.Surface = Surface.Title;
            _titleBar.Dock = DockStyle.Top;
            _titleBar.Height = 52;

            _titleLine = new Panel();
            _titleLine.Dock = DockStyle.Bottom;
            _titleLine.Height = 1;
            _titleLine.BackColor = ThemeManager.Current.Border;
            _titleBar.Controls.Add(_titleLine);

            ThemedLabel name = new ThemedLabel();
            name.Text = AppInfo.Name;
            name.Font = Fonts.UiBold(11.5f);
            name.AutoSize = false;
            name.Size = new Size(124, 22);
            name.Location = new Point(20, 14);
            name.TextAlign = ContentAlignment.MiddleLeft;
            name.MouseDown += TitleBarMouseDown;
            _titleBar.Controls.Add(name);

            ThemedLabel version = new ThemedLabel();
            version.Text = AppInfo.Tag;
            version.Muted = true;
            version.Font = Fonts.Ui(8f);
            version.AutoSize = false;
            version.Size = new Size(56, 18);
            version.Location = new Point(146, 18);
            version.TextAlign = ContentAlignment.MiddleLeft;
            version.MouseDown += TitleBarMouseDown;
            _titleBar.Controls.Add(version);

            _nav = new NavTabs();
            _nav.Size = new Size(280, 40);
            _nav.Location = new Point(24, 6);
            _nav.SelectedIndexChanged += delegate { Navigate(_nav.SelectedIndex); };
            _titleBar.Controls.Add(_nav);

            _userButton = new UiButton();
            _userButton.Text = AppInfo.Author;
            _userButton.Icon = IconKind.User;
            _userButton.Style = ButtonStyle.Outline;
            _userButton.Compact = true;
            _userButton.Size = new Size(148, 28);
            _userButton.Click += delegate { Navigate(0); };
            _titleBar.Controls.Add(_userButton);

            _minButton = NewWindowButton(IconKind.Minus, "Minimize");
            _minButton.Click += delegate { WindowState = FormWindowState.Minimized; };

            _maxButton = NewWindowButton(IconKind.Square, "Maximize");
            _maxButton.Click += delegate { ToggleMaximize(); };

            _closeButton = NewWindowButton(IconKind.Close, "Close");
            _closeButton.Click += delegate { Close(); };

            _titleBar.MouseDown += TitleBarMouseDown;
            _titleBar.Resize += delegate { LayoutTitleBar(); };
            LayoutTitleBar();
        }

        private UiButton NewWindowButton(IconKind icon, string tooltip)
        {
            UiButton button = new UiButton();
            button.Icon = icon;
            button.Style = ButtonStyle.Ghost;
            button.Size = new Size(34, 28);
            button.Radius = 6;
            _titleBar.Controls.Add(button);

            ToolTip tip = new ToolTip();
            tip.SetToolTip(button, tooltip);
            return button;
        }

        private void LayoutTitleBar()
        {
            if (_titleBar == null || _nav == null) return;

            int right = _titleBar.ClientSize.Width - 10;

            _closeButton.Location = new Point(right - _closeButton.Width, 12);
            _maxButton.Location = new Point(_closeButton.Left - _maxButton.Width - 2, 12);
            _minButton.Location = new Point(_maxButton.Left - _minButton.Width - 2, 12);
            _userButton.Location = new Point(_minButton.Left - _userButton.Width - 14, 12);

            _nav.Location = new Point((_titleBar.ClientSize.Width - _nav.Width) / 2, 6);
        }

        private void TitleBarMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (e.Clicks >= 2)
            {
                ToggleMaximize();
                return;
            }
            Native.DragWindow(Handle);
        }

        private void ToggleMaximize()
        {
            WindowState = WindowState == FormWindowState.Maximized
                ? FormWindowState.Normal
                : FormWindowState.Maximized;
        }

        private Control PageAt(int index)
        {
            switch (index)
            {
                case 0: return _home;
                case 1: return _editor;
                case 2: return _consolePage;
                case 3: return _settingsPage;
                default: return _home;
            }
        }

        public void Navigate(int index)
        {
            if (_navigating) return;
            if (index < 0 || index > 3) index = 0;

            _navigating = true;
            try
            {
                _nav.SelectedIndex = index;

                Control page = PageAt(index);
                if (page != null && page != _current)
                {
                    if (_current != null) _current.Visible = false;
                    _current = page;
                    _current.Visible = true;
                    _current.BringToFront();
                }

                if (index == 0) _home.RefreshData();
                if (index == 1) _editor.FocusEditor();
            }
            finally
            {
                _navigating = false;
            }
        }

        private void ExecuteActive()
        {
            Navigate(1);
            _editor.ExecuteActive();
        }

        private void UpdateStatus()
        {
            if (_editor == null || _statusLeft == null) return;
            if (_current != _editor)
            {
                _statusLeft.Text = AppInfo.Name + " " + AppInfo.Tag;
                _statusRight.Text = "Ctrl+1-4 switch page   ·   Ctrl+Enter run";
                return;
            }
            _statusLeft.Text = _editor.StatusText;
            _statusRight.Text = _editor.StatusRightText;
        }

        private void HandleSettingsChanged()
        {
            TopMost = _settings.AlwaysOnTop;
            _editor.ApplyEditorSettings();
            ThemeApplier.Apply(this);
            UpdateStatus();
        }

        private void HandleCommand(string command)
        {
            string text = (command ?? string.Empty).Trim();
            if (text.StartsWith("/")) text = text.Substring(1);
            string[] parts = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return;

            string verb = parts[0].ToLowerInvariant();

            switch (verb)
            {
                case "help":
                    Log.Info("Commands: /help /clear /theme <name> /accent #hex /run /save /new /editor /console /settings /clients");
                    Log.Info("Themes: " + string.Join(", ", ThemePresets.Names));
                    break;

                case "clear":
                    _editor.Console.Clear();
                    _consolePage.View.Clear();
                    break;

                case "theme":
                    if (parts.Length < 2)
                    {
                        Log.Warn("Usage: /theme <" + string.Join("|", ThemePresets.Names) + ">");
                        break;
                    }
                    _settings.ThemeName = parts[1];
                    _settings.AccentHex = string.Empty;
                    _settings.Save();
                    ThemeManager.Apply(_settings.ThemeName, string.Empty);
                    Log.Success("Theme set to " + ThemeManager.Current.Name);
                    break;

                case "accent":
                    if (parts.Length < 2)
                    {
                        Log.Warn("Usage: /accent #7c5cff");
                        break;
                    }
                    _settings.AccentHex = parts[1];
                    _settings.Save();
                    ThemeManager.Apply(_settings.ThemeName, _settings.AccentHex);
                    Log.Success("Accent set to " + _settings.AccentHex);
                    break;

                case "run":
                    ExecuteActive();
                    break;

                case "save":
                    _editor.SaveActive(false);
                    break;

                case "new":
                    Navigate(1);
                    _editor.NewDocument();
                    break;

                case "editor":
                    Navigate(1);
                    break;

                case "console":
                    Navigate(2);
                    break;

                case "settings":
                    Navigate(3);
                    break;

                case "clients":
                    _settings.ShowClients = !_settings.ShowClients;
                    _settings.Save();
                    _editor.SetClientsVisible(_settings.ShowClients);
                    Log.Info(_settings.ShowClients ? "Client panel shown." : "Client panel hidden.");
                    break;

                case "version":
                    Log.Info(AppInfo.Name + " " + AppInfo.Tag + " by " + AppInfo.Author);
                    break;

                default:
                    Log.Warn("Unknown command: " + verb + " — try /help");
                    break;
            }
        }

        private void ApplyChrome()
        {
            BackColor = ThemeManager.Current.WindowBg;
            if (_pageHost != null) _pageHost.BackColor = ThemeManager.Current.WindowBg;
            if (_titleLine != null) _titleLine.BackColor = ThemeManager.Current.Border;
        }

        private void HandleThemeChanged(object sender, EventArgs e)
        {
            ApplyChrome();
            ThemeApplier.Apply(this);
            if (_maxButton != null)
            {
                _maxButton.Icon = WindowState == FormWindowState.Maximized ? IconKind.Restore : IconKind.Square;
                _maxButton.Invalidate();
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.F5:
                    ExecuteActive();
                    return true;
                case Keys.Control | Keys.Enter:
                    ExecuteActive();
                    return true;
                case Keys.Control | Keys.S:
                    _editor.SaveActive(false);
                    return true;
                case Keys.Control | Keys.Shift | Keys.S:
                    _editor.SaveActive(true);
                    return true;
                case Keys.Control | Keys.N:
                    Navigate(1);
                    _editor.NewDocument();
                    return true;
                case Keys.Control | Keys.O:
                    Navigate(1);
                    _editor.OpenFile();
                    return true;
                case Keys.Control | Keys.W:
                    _editor.CloseActive();
                    return true;
                case Keys.Control | Keys.Tab:
                    _editor.NextDocument();
                    return true;
                case Keys.Control | Keys.D1:
                    Navigate(0);
                    return true;
                case Keys.Control | Keys.D2:
                    Navigate(1);
                    return true;
                case Keys.Control | Keys.D3:
                    Navigate(2);
                    return true;
                case Keys.Control | Keys.D4:
                    Navigate(3);
                    return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            UpdateMaximizedBounds();
            _editor.FocusEditor();
        }

        private void UpdateMaximizedBounds()
        {
            Screen screen = Screen.FromControl(this);
            if (screen != null) MaximizedBounds = screen.WorkingArea;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_maxButton != null)
            {
                _maxButton.Icon = WindowState == FormWindowState.Maximized ? IconKind.Restore : IconKind.Square;
                _maxButton.Invalidate();
            }
            if (WindowState == FormWindowState.Normal) UpdateMaximizedBounds();
            UpdateStatus();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_NCHITTEST && WindowState == FormWindowState.Normal)
            {
                base.WndProc(ref m);
                if ((int)m.Result == 1)
                {
                    int packed = m.LParam.ToInt32();
                    Point screenPoint = new Point((short)(packed & 0xFFFF), (short)((packed >> 16) & 0xFFFF));
                    Point point = PointToClient(screenPoint);
                    int grip = 6;

                    bool left = point.X <= grip;
                    bool right = point.X >= ClientSize.Width - grip;
                    bool top = point.Y <= grip;
                    bool bottom = point.Y >= ClientSize.Height - grip;

                    if (top && left) m.Result = (IntPtr)13;
                    else if (top && right) m.Result = (IntPtr)14;
                    else if (bottom && left) m.Result = (IntPtr)16;
                    else if (bottom && right) m.Result = (IntPtr)17;
                    else if (left) m.Result = (IntPtr)10;
                    else if (right) m.Result = (IntPtr)11;
                    else if (top) m.Result = (IntPtr)12;
                    else if (bottom) m.Result = (IntPtr)15;
                }
                return;
            }

            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_settings.ConfirmExit && e.CloseReason == CloseReason.UserClosing)
            {
                int dirty = 0;
                foreach (ScriptDocument document in _workspace.Documents)
                {
                    if (document.Dirty) dirty++;
                }

                if (dirty > 0)
                {
                    DialogResult result = MessageBox.Show(
                        this,
                        dirty + " script(s) have unsaved changes. Exit " + AppInfo.Name + " anyway?",
                        AppInfo.Name,
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning);
                    if (result != DialogResult.Yes)
                    {
                        e.Cancel = true;
                        return;
                    }
                }
            }

            if (WindowState == FormWindowState.Normal)
            {
                _settings.WindowWidth = Width;
                _settings.WindowHeight = Height;
            }
            _settings.Save();

            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ThemeManager.Changed -= HandleThemeChanged;
            base.Dispose(disposing);
        }
    }
}
