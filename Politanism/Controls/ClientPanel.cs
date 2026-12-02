using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Politanism.Core;

namespace Politanism.Controls
{
    public sealed class Client
    {
        public string Name;
        public int Pid;
        public bool Selected = true;
        public bool Attached;

        public string Initial
        {
            get
            {
                if (string.IsNullOrEmpty(Name)) return "?";
                return Name.Substring(0, 1).ToUpperInvariant();
            }
        }
    }

    /// <summary>Right-hand client list: which Roblox windows are open, and what is attached.</summary>
    public sealed class ClientPanel : ThemedPanel
    {
        private readonly List<Client> _clients = new List<Client>();
        private readonly TableLayoutPanel _grid;
        private readonly FlowLayoutPanel _rows;
        private readonly ThemedLabel _counter;
        private readonly UiButton _attachAll;
        private readonly UiButton _killSelected;
        private readonly UiButton _killAll;

        public ClientPanel()
        {
            Surface = Politanism.Controls.Surface.Panel;
            DrawBorder = false;
            Padding = new Padding(0);
            Width = 272;

            _grid = new TableLayoutPanel();
            _grid.Dock = DockStyle.Fill;
            _grid.ColumnCount = 1;
            _grid.RowCount = 6;
            _grid.Padding = new Padding(12, 10, 12, 12);
            _grid.BackColor = ThemeManager.Current.PanelBg;
            _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            _grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 22f));
            _grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 20f));
            _grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            _grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));
            _grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));
            _grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));
            Controls.Add(_grid);

            ThemedLabel title = new ThemedLabel();
            title.Text = "Clients";
            title.Font = Fonts.UiBold(9.5f);
            title.Dock = DockStyle.Fill;
            title.AutoSize = false;
            title.Margin = new Padding(0);
            title.TextAlign = ContentAlignment.MiddleLeft;
            _grid.Controls.Add(title, 0, 0);

            _counter = new ThemedLabel();
            _counter.Text = "0 selected";
            _counter.Muted = true;
            _counter.Font = Fonts.Ui(8.25f);
            _counter.Dock = DockStyle.Fill;
            _counter.AutoSize = false;
            _counter.Margin = new Padding(0);
            _counter.TextAlign = ContentAlignment.MiddleLeft;
            _grid.Controls.Add(_counter, 0, 1);

            _rows = new FlowLayoutPanel();
            _rows.Dock = DockStyle.Fill;
            _rows.FlowDirection = FlowDirection.TopDown;
            _rows.WrapContents = false;
            _rows.AutoScroll = true;
            _rows.Margin = new Padding(0, 4, 0, 4);
            _rows.BackColor = ThemeManager.Current.PanelBg;
            _rows.Padding = new Padding(0, 0, 4, 0);
            _rows.Resize += delegate { ResizeRows(); };
            _grid.Controls.Add(_rows, 0, 2);

            _attachAll = new UiButton();
            _attachAll.Text = "All Selected Attached";
            _attachAll.Style = ButtonStyle.Primary;
            _attachAll.Dock = DockStyle.Top;
            _attachAll.Height = 32;
            _attachAll.Margin = new Padding(0, 4, 0, 0);
            _attachAll.Click += AttachSelected;
            _grid.Controls.Add(_attachAll, 0, 3);

            _killSelected = new UiButton();
            _killSelected.Text = "Kill Selected";
            _killSelected.Icon = IconKind.Close;
            _killSelected.Style = ButtonStyle.Danger;
            _killSelected.Compact = true;
            _killSelected.Dock = DockStyle.Top;
            _killSelected.Height = 30;
            _killSelected.Margin = new Padding(0, 2, 0, 0);
            _killSelected.Click += KillSelected;
            _grid.Controls.Add(_killSelected, 0, 4);

            _killAll = new UiButton();
            _killAll.Text = "Kill All";
            _killAll.Icon = IconKind.Trash;
            _killAll.Style = ButtonStyle.Ghost;
            _killAll.Compact = true;
            _killAll.Dock = DockStyle.Top;
            _killAll.Height = 30;
            _killAll.Margin = new Padding(0, 4, 0, 0);
            _killAll.Click += KillAll;
            _grid.Controls.Add(_killAll, 0, 5);

            ThemeManager.Changed += HandleThemeChanged;
            RefreshClients();
        }

        public void RefreshClients()
        {
            _clients.Clear();
            try
            {
                Process[] processes = Process.GetProcessesByName("RobloxPlayerBeta");
                foreach (Process process in processes)
                {
                    Client client = new Client();
                    client.Name = "RobloxPlayerBeta";
                    client.Pid = process.Id;
                    _clients.Add(client);
                }
            }
            catch (InvalidOperationException)
            {
            }
            catch (System.ComponentModel.Win32Exception)
            {
            }

            if (_clients.Count == 0)
            {
                // Nothing running: show one placeholder so the panel still shows how it works.
                Client demo = new Client();
                demo.Name = "RobloxPlayerBeta";
                demo.Pid = 21452;
                demo.Selected = true;
                _clients.Add(demo);
            }

            RebuildRows();
        }

        private void RebuildRows()
        {
            _rows.SuspendLayout();
            List<Control> stale = new List<Control>();
            foreach (Control control in _rows.Controls) stale.Add(control);
            _rows.Controls.Clear();
            foreach (Control control in stale) control.Dispose();

            foreach (Client client in _clients)
            {
                ClientRow row = new ClientRow(client);
                row.Width = Math.Max(120, _rows.ClientSize.Width - 8);
                row.Height = 48;
                row.Margin = new Padding(0, 0, 0, 6);
                row.Toggled += delegate { UpdateCounter(); };
                _rows.Controls.Add(row);
            }

            _rows.ResumeLayout(true);
            UpdateCounter();
        }

        private void ResizeRows()
        {
            foreach (Control control in _rows.Controls)
            {
                control.Width = Math.Max(120, _rows.ClientSize.Width - 8);
            }
        }

        private void UpdateCounter()
        {
            int selected = 0;
            int attached = 0;
            foreach (Client client in _clients)
            {
                if (client.Selected) selected++;
                if (client.Attached) attached++;
            }

            _counter.Text = selected + " / " + _clients.Count + " selected";
            _killSelected.Text = "Kill Selected (" + selected + ")";
            _attachAll.Enabled = selected > 0;

            foreach (Control control in _rows.Controls)
            {
                ClientRow row = control as ClientRow;
                if (row != null) row.Invalidate();
            }

            if (attached > 0) _attachAll.Text = "All Selected Attached (" + attached + ")";
            else _attachAll.Text = "All Selected Attached";
        }

        public string AttachedSummary
        {
            get
            {
                foreach (Client client in _clients)
                {
                    if (client.Attached) return "Attached";
                }
                return "Not attached";
            }
        }

        private void AttachSelected(object sender, EventArgs e)
        {
            int count = 0;
            foreach (Client client in _clients)
            {
                if (!client.Selected) continue;
                client.Attached = true;
                count++;
            }

            Log.Success(count + " client(s) shown as attached.");
            Log.Warn("This build is the interface only: wire your own injector into EditorPage.Execute().");
            UpdateCounter();
        }

        private void KillSelected(object sender, EventArgs e)
        {
            int removed = 0;
            for (int i = _clients.Count - 1; i >= 0; i--)
            {
                if (!_clients[i].Selected) continue;
                _clients.RemoveAt(i);
                removed++;
            }
            Log.Info("Cleared " + removed + " selected client(s) from the list.");
            RebuildRows();
        }

        private void KillAll(object sender, EventArgs e)
        {
            Log.Info("Client list cleared.");
            _clients.Clear();
            RebuildRows();
        }

        private void HandleThemeChanged(object sender, EventArgs e)
        {
            _rows.BackColor = ThemeManager.Current.PanelBg;
            _grid.BackColor = ThemeManager.Current.PanelBg;
            ResizeRows();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ThemeManager.Changed -= HandleThemeChanged;
            base.Dispose(disposing);
        }
    }

    internal sealed class ClientRow : ThemedControl
    {
        private readonly Client _client;
        private bool _hover;

        public event EventHandler Toggled;

        public ClientRow(Client client)
        {
            _client = client;
            Cursor = Cursors.Hand;
            Font = Fonts.Ui(9f);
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
            _client.Selected = !_client.Selected;
            Invalidate();
            EventHandler handler = Toggled;
            if (handler != null) handler(this, EventArgs.Empty);
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme t = T;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Draw.Fill(g, ClientRectangle, Backdrop());

            RectangleF card = new RectangleF(0, 0, Width - 1, Height - 1);
            Draw.FillRounded(g, card, 8, _hover ? t.PanelAlt : Theme.Blend(t.PanelBg, t.PanelAlt, 0.5));
            Draw.StrokeRounded(g, card, 8, _client.Selected ? Theme.WithAlpha(t.Accent, 120) : t.Border);

            Rectangle check = new Rectangle(10, (Height - 16) / 2, 16, 16);
            Draw.FillRounded(g, check, 5, _client.Selected ? t.Accent : Color.Empty);
            if (!_client.Selected)
            {
                Draw.StrokeRounded(g, check, 5, t.Border);
            }
            else
            {
                Icons.Draw(g, IconKind.Check, new Rectangle(check.X + 3, check.Y + 3, 10, 10), t.AccentText, 1.6f);
            }

            Rectangle avatar = new Rectangle(check.Right + 8, (Height - 26) / 2, 26, 26);
            using (SolidBrush brush = new SolidBrush(Theme.Blend(t.Accent, t.PanelBg, 0.72)))
            {
                g.FillEllipse(brush, avatar);
            }
            TextRenderer.DrawText(g, _client.Initial, Fonts.UiBold(9f), avatar, t.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            int textX = avatar.Right + 8;
            TextRenderer.DrawText(g, _client.Name, Fonts.UiBold(8.75f),
                new Rectangle(textX, 8, Width - textX - 76, 16), t.Text,
                TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, "PID " + _client.Pid, Fonts.Ui(8f),
                new Rectangle(textX, 24, Width - textX - 76, 16), t.Muted,
                TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

            string badge = _client.Attached ? "Attached" : "Cold";
            Color badgeColor = _client.Attached ? t.Success : t.Muted;
            int badgeWidth = TextRenderer.MeasureText(badge, Fonts.Ui(7.75f)).Width + 14;
            Rectangle badgeRect = new Rectangle(Width - badgeWidth - 8, (Height - 18) / 2, badgeWidth, 18);
            Draw.FillRounded(g, badgeRect, 9, Theme.Blend(t.PanelBg, badgeColor, 0.18));
            Draw.StrokeRounded(g, badgeRect, 9, Theme.WithAlpha(badgeColor, 110));
            TextRenderer.DrawText(g, badge, Fonts.Ui(7.75f), badgeRect, badgeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

}
