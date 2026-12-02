using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Politanism.Controls;
using Politanism.Core;

namespace Politanism.Pages
{
    /// <summary>Scripts on the left, tabs and editor in the middle, console underneath, clients on the right.</summary>
    public sealed class EditorPage : UserControl
    {
        private static readonly Regex PrintCall = new Regex(
            @"print\s*\(\s*(""(?:\\.|[^""\\])*""|'(?:\\.|[^'\\])*')\s*\)",
            RegexOptions.Compiled);

        private readonly Settings _settings;
        private readonly Workspace _workspace;
        private readonly TabStrip _tabs;
        private readonly CodeEditor _editor;
        private readonly ConsoleView _console;
        private readonly ClientPanel _clients;
        private TextBox _search;
        private FlowLayoutPanel _scriptList;
        private readonly TableLayoutPanel _grid;
        private readonly TableLayoutPanel _center;
        private readonly RowStyle _consoleRow;
        private readonly List<ScriptRow> _rows = new List<ScriptRow>();
        private bool _syncing;

        public event Action StatusChanged;

        public EditorPage(Workspace workspace, Settings settings)
        {
            _workspace = workspace;
            _settings = settings;

            SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = ThemeManager.Current.WindowBg;

            _grid = new TableLayoutPanel();
            _grid.Dock = DockStyle.Fill;
            _grid.BackColor = Color.Transparent;
            _grid.ColumnCount = 3;
            _grid.RowCount = 1;
            _grid.Padding = new Padding(0);
            _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 238f));
            _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 272f));
            _grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            Controls.Add(_grid);

            // --- centre column -------------------------------------------------
            _center = new TableLayoutPanel();
            _center.Dock = DockStyle.Fill;
            _center.BackColor = Color.Transparent;
            _center.ColumnCount = 1;
            _center.RowCount = 4;
            _center.Margin = new Padding(0);
            _center.Padding = new Padding(0);
            _center.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            _center.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            _center.RowStyles.Add(new RowStyle(SizeType.Absolute, 46f));
            _center.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            _consoleRow = new RowStyle(SizeType.Absolute, Math.Max(90, settings.ConsoleHeight));
            _center.RowStyles.Add(_consoleRow);

            _tabs = new TabStrip();
            _tabs.Dock = DockStyle.Fill;
            _tabs.Margin = new Padding(0);

            _editor = new CodeEditor();
            _editor.Dock = DockStyle.Fill;
            _editor.Margin = new Padding(0);

            _console = new ConsoleView();
            _console.Dock = DockStyle.Fill;
            _console.Margin = new Padding(0);

            _center.Controls.Add(_tabs, 0, 0);
            _center.Controls.Add(BuildToolbar(), 0, 1);
            _center.Controls.Add(_editor, 0, 2);
            _center.Controls.Add(_console, 0, 3);

            _grid.Controls.Add(BuildSidebar(), 0, 0);
            _grid.Controls.Add(_center, 1, 0);

            _clients = new ClientPanel();
            _clients.Dock = DockStyle.Fill;
            _clients.Margin = new Padding(0);
            _grid.Controls.Add(_clients, 2, 0);

            // --- wiring --------------------------------------------------------
            _tabs.SelectionChanged += delegate { SelectDocument(_tabs.ActiveDocument); };
            _tabs.CloseRequested += delegate(object sender, ItemEventArgs e) { CloseAt(e.Index); };
            _tabs.NewRequested += delegate { NewDocument(); };
            _editor.TextEdited += EditorTextEdited;
            _editor.CaretMoved += delegate { RaiseStatus(); };
            _editor.ExecuteRequested += delegate { ExecuteActive(); };
            _workspace.Changed += WorkspaceChanged;

            AllowDrop = true;
            DragEnter += PageDragEnter;
            DragDrop += PageDragDrop;

            ThemeManager.Changed += HandleThemeChanged;

            RefreshDocuments();
            ApplyEditorSettings();
        }

        public TabStrip Tabs
        {
            get { return _tabs; }
        }

        public CodeEditor Editor
        {
            get { return _editor; }
        }

        public ConsoleView Console
        {
            get { return _console; }
        }

        public string StatusText
        {
            get
            {
                ScriptDocument doc = _workspace.Active;
                if (doc == null) return "No file";
                return doc.Title + "     Ln " + _editor.CaretLine + ", Col " + _editor.CaretColumn;
            }
        }

        public string StatusRightText
        {
            get
            {
                return "UTF-8   ·   Lua   ·   Spaces: 4   ·   " + _clients.AttachedSummary;
            }
        }

        private ThemedPanel BuildSidebar()
        {
            ThemedPanel side = new ThemedPanel();
            side.Surface = Surface.Panel;
            side.Dock = DockStyle.Fill;
            side.Margin = new Padding(0);

            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.BackColor = Color.Transparent;
            grid.ColumnCount = 1;
            grid.RowCount = 4;
            grid.Padding = new Padding(12, 12, 12, 12);
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 40f));
            side.Controls.Add(grid);

            Panel header = new Panel();
            header.Dock = DockStyle.Fill;
            header.Margin = new Padding(0);
            header.BackColor = Color.Transparent;

            ThemedLabel caption = new ThemedLabel();
            caption.Text = "SCRIPTS";
            caption.Muted = true;
            caption.Font = Fonts.UiBold(8.25f);
            caption.AutoSize = false;
            caption.Size = new Size(140, 20);
            caption.Location = new Point(2, 4);
            caption.TextAlign = ContentAlignment.MiddleLeft;
            header.Controls.Add(caption);

            UiButton add = new UiButton();
            add.Icon = IconKind.Plus;
            add.Style = ButtonStyle.Subtle;
            add.Compact = true;
            add.Size = new Size(26, 22);
            add.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            add.Location = new Point(160, 2);
            add.Click += delegate { NewDocument(); };
            header.Controls.Add(add);
            header.Resize += delegate { add.Left = Math.Max(0, header.Width - add.Width - 2); };

            grid.Controls.Add(header, 0, 0);

            ThemedPanel searchHost = new ThemedPanel();
            searchHost.Surface = Surface.PanelAlt;
            searchHost.Dock = DockStyle.Fill;
            searchHost.Margin = new Padding(0, 0, 0, 8);
            searchHost.Padding = new Padding(8, 7, 8, 0);

            _search = new TextBox();
            _search.BorderStyle = BorderStyle.None;
            _search.Dock = DockStyle.Fill;
            _search.Font = Fonts.Ui(8.75f);
            _search.BackColor = ThemeManager.Current.PanelAlt;
            _search.ForeColor = ThemeManager.Current.Text;
            _search.TextChanged += delegate { ApplySearch(); };
            searchHost.Controls.Add(_search);
            grid.Controls.Add(searchHost, 0, 1);

            _scriptList = new FlowLayoutPanel();
            _scriptList.Dock = DockStyle.Fill;
            _scriptList.FlowDirection = FlowDirection.TopDown;
            _scriptList.WrapContents = false;
            _scriptList.AutoScroll = true;
            _scriptList.Margin = new Padding(0);
            _scriptList.BackColor = Color.Transparent;
            _scriptList.Resize += delegate { ResizeScriptRows(); };
            grid.Controls.Add(_scriptList, 0, 2);

            FlowLayoutPanel footer = new FlowLayoutPanel();
            footer.Dock = DockStyle.Fill;
            footer.Margin = new Padding(0, 4, 0, 0);
            footer.BackColor = Color.Transparent;
            footer.WrapContents = false;
            footer.FlowDirection = FlowDirection.LeftToRight;

            UiButton newButton = new UiButton();
            newButton.Text = "New";
            newButton.Icon = IconKind.Plus;
            newButton.Style = ButtonStyle.Ghost;
            newButton.Compact = true;
            newButton.Size = new Size(66, 28);
            newButton.Margin = new Padding(0, 0, 4, 0);
            newButton.Click += delegate { NewDocument(); };
            footer.Controls.Add(newButton);

            UiButton openButton = new UiButton();
            openButton.Text = "Open";
            openButton.Icon = IconKind.Folder;
            openButton.Style = ButtonStyle.Ghost;
            openButton.Compact = true;
            openButton.Size = new Size(72, 28);
            openButton.Margin = new Padding(0, 0, 4, 0);
            openButton.Click += delegate { OpenFile(); };
            footer.Controls.Add(openButton);

            UiButton saveButton = new UiButton();
            saveButton.Text = "Save";
            saveButton.Icon = IconKind.Save;
            saveButton.Style = ButtonStyle.Ghost;
            saveButton.Compact = true;
            saveButton.Size = new Size(72, 28);
            saveButton.Margin = new Padding(0);
            saveButton.Click += delegate { SaveActive(false); };
            footer.Controls.Add(saveButton);

            grid.Controls.Add(footer, 0, 3);
            return side;
        }

        private ThemedPanel BuildToolbar()
        {
            ThemedPanel bar = new ThemedPanel();
            bar.Surface = Surface.Panel;
            bar.Dock = DockStyle.Fill;
            bar.Margin = new Padding(0);
            bar.Padding = new Padding(0);
            bar.DrawBorder = false;

            FlowLayoutPanel left = new FlowLayoutPanel();
            left.Dock = DockStyle.Left;
            left.Width = 392;
            left.Padding = new Padding(10, 8, 0, 0);
            left.WrapContents = false;
            left.BackColor = Color.Transparent;

            UiButton run = new UiButton();
            run.Text = "Run";
            run.Icon = IconKind.Play;
            run.Style = ButtonStyle.Primary;
            run.Compact = true;
            run.Size = new Size(74, 30);
            run.Margin = new Padding(0, 0, 4, 0);
            run.Click += delegate { ExecuteActive(); };
            left.Controls.Add(run);

            UiButton clear = new UiButton();
            clear.Text = "Clear";
            clear.Icon = IconKind.Trash;
            clear.Style = ButtonStyle.Ghost;
            clear.Compact = true;
            clear.Size = new Size(72, 30);
            clear.Margin = new Padding(0, 0, 4, 0);
            clear.Click += delegate { _editor.Code = string.Empty; };
            left.Controls.Add(clear);

            UiButton open = new UiButton();
            open.Text = "Open";
            open.Icon = IconKind.Folder;
            open.Style = ButtonStyle.Ghost;
            open.Compact = true;
            open.Size = new Size(70, 30);
            open.Margin = new Padding(0, 0, 4, 0);
            open.Click += delegate { OpenFile(); };
            left.Controls.Add(open);

            UiButton save = new UiButton();
            save.Text = "Save";
            save.Icon = IconKind.Save;
            save.Style = ButtonStyle.Ghost;
            save.Compact = true;
            save.Size = new Size(70, 30);
            save.Margin = new Padding(0, 0, 4, 0);
            save.Click += delegate { SaveActive(false); };
            left.Controls.Add(save);

            UiButton inject = new UiButton();
            inject.Text = "Inject";
            inject.Icon = IconKind.Bolt;
            inject.Style = ButtonStyle.Outline;
            inject.Compact = true;
            inject.Size = new Size(78, 30);
            inject.Margin = new Padding(0);
            inject.Click += delegate
            {
                Log.Warn("Inject is a placeholder here: this shell ships without an injector.");
                Log.Info("Hook your own backend into EditorPage.ExecuteActive() to run scripts for real.");
            };
            left.Controls.Add(inject);

            FlowLayoutPanel right = new FlowLayoutPanel();
            right.Dock = DockStyle.Right;
            right.Width = 84;
            right.Padding = new Padding(0, 8, 10, 0);
            right.WrapContents = false;
            right.FlowDirection = FlowDirection.RightToLeft;
            right.BackColor = Color.Transparent;

            ToolTip tips = new ToolTip();

            UiButton clientsToggle = new UiButton();
            clientsToggle.Icon = IconKind.User;
            clientsToggle.Style = ButtonStyle.Ghost;
            clientsToggle.Size = new Size(32, 30);
            clientsToggle.Margin = new Padding(4, 0, 0, 0);
            clientsToggle.Click += delegate
            {
                _settings.ShowClients = !_settings.ShowClients;
                _settings.Save();
                SetClientsVisible(_settings.ShowClients);
            };
            tips.SetToolTip(clientsToggle, "Show or hide the client panel");
            right.Controls.Add(clientsToggle);

            UiButton consoleToggle = new UiButton();
            consoleToggle.Icon = IconKind.Terminal;
            consoleToggle.Style = ButtonStyle.Ghost;
            consoleToggle.Size = new Size(32, 30);
            consoleToggle.Margin = new Padding(0);
            consoleToggle.Click += delegate
            {
                _settings.ShowConsole = !_settings.ShowConsole;
                _settings.Save();
                SetConsoleVisible(_settings.ShowConsole);
            };
            tips.SetToolTip(consoleToggle, "Show or hide the console");

            right.Controls.Add(consoleToggle);

            bar.Controls.Add(right);
            bar.Controls.Add(left);
            return bar;
        }

        private void WorkspaceChanged(object sender, EventArgs e)
        {
            RefreshDocuments();
        }

        public void RefreshDocuments()
        {
            if (_tabs == null) return;

            _tabs.SetDocuments(_workspace.Documents, _workspace.Active);
            RebuildScriptList();

            if (_workspace.Active != null && _editor.Code != _workspace.Active.Text)
            {
                _syncing = true;
                _editor.Code = _workspace.Active.Text;
                _syncing = false;
            }

            RaiseStatus();
        }

        public void SelectDocument(ScriptDocument document)
        {
            if (document == null) return;

            if (_workspace.Active != null && !ReferenceEquals(_workspace.Active, document))
            {
                _workspace.Active.Text = _editor.Code;
            }

            _workspace.Active = document;
            _syncing = true;
            _editor.Code = document.Text;
            _syncing = false;

            _tabs.SetDocuments(_workspace.Documents, document);
            foreach (ScriptRow row in _rows)
            {
                row.Selected = ReferenceEquals(row.Document, document);
            }
            RaiseStatus();
            _editor.FocusEditor();
        }

        public void NewDocument()
        {
            _workspace.New();
            RefreshDocuments();
            _editor.FocusEditor();
        }

        public void OpenFile()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Open script";
                dialog.Filter = "Lua scripts (*.lua)|*.lua|All files (*.*)|*.*";
                dialog.InitialDirectory = Settings.ScriptsFolder;
                if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
                _workspace.OpenFile(dialog.FileName);
                RefreshDocuments();
            }
        }

        public void SaveActive(bool saveAs)
        {
            ScriptDocument document = _workspace.Active;
            if (document == null) return;

            document.Text = _editor.Code;

            if (saveAs || string.IsNullOrEmpty(document.FilePath))
            {
                using (SaveFileDialog dialog = new SaveFileDialog())
                {
                    dialog.Title = "Save script";
                    dialog.Filter = "Lua scripts (*.lua)|*.lua|All files (*.*)|*.*";
                    dialog.FileName = document.Title;
                    dialog.InitialDirectory = Settings.ScriptsFolder;
                    if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
                    _workspace.Save(document, dialog.FileName);
                }
            }
            else
            {
                _workspace.Save(document);
            }

            _tabs.RefreshTabs();
            RaiseStatus();
        }

        public void CloseActive()
        {
            ScriptDocument document = _workspace.Active;
            if (document == null) return;
            CloseAt(_workspace.Documents.IndexOf(document));
        }

        public void NextDocument()
        {
            if (_workspace.Documents.Count < 2) return;
            int index = _workspace.Documents.IndexOf(_workspace.Active);
            index = (index + 1) % _workspace.Documents.Count;
            SelectDocument(_workspace.Documents[index]);
        }

        private void CloseAt(int index)
        {
            if (index < 0 || index >= _workspace.Documents.Count) return;
            ScriptDocument document = _workspace.Documents[index];

            if (document.Dirty && !string.IsNullOrEmpty(document.FilePath))
            {
                DialogResult result = MessageBox.Show(
                    FindForm(),
                    "'" + document.Title + "' has unsaved changes. Close it anyway?",
                    AppInfo.Name,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (result != DialogResult.Yes) return;
            }

            _workspace.Close(document);
            RefreshDocuments();
        }

        public void ExecuteActive()
        {
            ScriptDocument document = _workspace.Active;
            if (document == null) return;

            document.Text = _editor.Code;
            string code = _editor.Code;

            Log.Command("Run " + document.Title + "  (" + CountLines(code) + " lines)");

            int printed = 0;
            foreach (Match match in PrintCall.Matches(code))
            {
                Log.Info(Unquote(match.Groups[1].Value));
                printed++;
            }
            if (printed == 0)
            {
                Log.Info("(no print() calls found in the active script)");
            }

            Log.Success("Finished — UI only: connect your own executor backend to make this run in Roblox.");
            _tabs.RefreshTabs();
            RaiseStatus();
        }

        private static int CountLines(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int lines = 1;
            foreach (char c in text)
            {
                if (c == '\n') lines++;
            }
            return lines;
        }

        private static string Unquote(string literal)
        {
            if (string.IsNullOrEmpty(literal) || literal.Length < 2) return literal ?? string.Empty;
            string body = literal.Substring(1, literal.Length - 2);
            return body.Replace("\\n", "\n").Replace("\\t", "\t").Replace("\\\"", "\"").Replace("\\'", "'").Replace("\\\\", "\\");
        }

        public void ApplyEditorSettings()
        {
            if (_settings == null) return;
            _editor.ApplySettings(_settings);
            SetConsoleVisible(_settings.ShowConsole);
            SetClientsVisible(_settings.ShowClients);
            RaiseStatus();
        }

        public void SetConsoleVisible(bool visible)
        {
            if (_center == null) return;
            int height = Math.Max(90, _settings.ConsoleHeight);
            _consoleRow.Height = visible ? height : 0f;
            _console.Visible = visible;
        }

        public void SetClientsVisible(bool visible)
        {
            if (_grid == null) return;
            _grid.ColumnStyles[2].Width = visible ? 272f : 0f;
            _clients.Visible = visible;
        }

        public void FocusEditor()
        {
            _editor.FocusEditor();
        }

        private void EditorTextEdited(object sender, EventArgs e)
        {
            if (_syncing) return;

            if (_workspace.Active != null) _workspace.Active.Text = _editor.Code;
            _tabs.RefreshTabs();
            foreach (ScriptRow row in _rows) row.Invalidate();
            RaiseStatus();
        }

        private void RaiseStatus()
        {
            Action handler = StatusChanged;
            if (handler != null) handler();
        }

        private void RebuildScriptList()
        {
            if (_scriptList == null) return;

            _scriptList.SuspendLayout();
            List<Control> stale = new List<Control>();
            foreach (Control control in _scriptList.Controls) stale.Add(control);
            _scriptList.Controls.Clear();
            foreach (Control control in stale) control.Dispose();
            _rows.Clear();

            foreach (ScriptDocument document in _workspace.Documents)
            {
                ScriptRow row = new ScriptRow(document);
                row.Width = Math.Max(120, _scriptList.ClientSize.Width - 6);
                row.Height = 32;
                row.Margin = new Padding(0, 0, 0, 2);
                row.Selected = ReferenceEquals(document, _workspace.Active);
                row.OpenRequested += SelectDocument;
                _scriptList.Controls.Add(row);
                _rows.Add(row);
            }

            _scriptList.ResumeLayout(true);
            ApplySearch();
        }

        private void ResizeScriptRows()
        {
            foreach (ScriptRow row in _rows)
            {
                row.Width = Math.Max(120, _scriptList.ClientSize.Width - 6);
            }
        }

        private void ApplySearch()
        {
            string text = _search == null ? string.Empty : _search.Text.Trim();
            foreach (ScriptRow row in _rows)
            {
                row.Visible = text.Length == 0 ||
                    row.Document.Title.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }

        private void PageDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
        }

        private void PageDragDrop(object sender, DragEventArgs e)
        {
            if (e.Data == null || !e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files == null || files.Length == 0) return;

            foreach (string file in files)
            {
                _workspace.OpenFile(file);
            }
            RefreshDocuments();
        }

        private void HandleThemeChanged(object sender, EventArgs e)
        {
            BackColor = ThemeManager.Current.WindowBg;
            if (_search != null)
            {
                _search.BackColor = ThemeManager.Current.PanelAlt;
                _search.ForeColor = ThemeManager.Current.Text;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ThemeManager.Changed -= HandleThemeChanged;
                if (_workspace != null) _workspace.Changed -= WorkspaceChanged;
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>One row in the sidebar script list.</summary>
    internal sealed class ScriptRow : ThemedControl
    {
        private bool _selected;
        private bool _hover;

        public ScriptRow(ScriptDocument document)
        {
            Document = document;
            Cursor = Cursors.Hand;
            Font = Fonts.Ui(9f);
        }

        public ScriptDocument Document { get; private set; }

        public event Action<ScriptDocument> OpenRequested;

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

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            Action<ScriptDocument> handler = OpenRequested;
            if (handler != null) handler(Document);
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme t = T;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Draw.Fill(g, ClientRectangle, Backdrop());

            RectangleF body = new RectangleF(0, 0, Width - 1, Height - 1);
            if (_selected) Draw.FillRounded(g, body, 6, t.AccentSoft);
            else if (_hover) Draw.FillRounded(g, body, 6, t.Hover);

            Icons.Draw(g, IconKind.File, new Rectangle(9, (Height - 12) / 2, 12, 12),
                _selected ? t.Accent : t.Muted, 1.3f);

            Rectangle textRect = new Rectangle(28, 0, Math.Max(10, Width - 46), Height);
            TextRenderer.DrawText(g, Document.Title, _selected ? Fonts.UiBold(9f) : Font,
                textRect, _selected ? t.Text : Theme.Blend(t.Text, t.Muted, 0.45), Draw.RowText);

            if (Document.Dirty)
            {
                using (SolidBrush brush = new SolidBrush(t.Accent))
                {
                    g.FillEllipse(brush, Width - 18, (Height - 6) / 2f, 6, 6);
                }
            }
        }
    }
}
