using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Politanism.Core;

namespace Politanism.Controls
{
    /// <summary>Horizontal strip of open scripts with close dots and a "+" button.</summary>
    public sealed class TabStrip : ThemedControl
    {
        private IList<ScriptDocument> _documents = new List<ScriptDocument>();
        private ScriptDocument _active;
        private readonly List<Rectangle> _tabBounds = new List<Rectangle>();
        private readonly List<Rectangle> _closeBounds = new List<Rectangle>();
        private Rectangle _plusBounds;
        private int _hoverTab = -1;
        private bool _hoverClose;
        private bool _hoverPlus;

        public TabStrip()
        {
            Size = new Size(400, 34);
            Cursor = Cursors.Hand;
        }

        public event EventHandler SelectionChanged;
        public event EventHandler<ItemEventArgs> CloseRequested;
        public event EventHandler NewRequested;

        public ScriptDocument ActiveDocument
        {
            get { return _active; }
        }

        public void SetDocuments(IList<ScriptDocument> documents, ScriptDocument active)
        {
            _documents = documents ?? new List<ScriptDocument>();
            _active = active;
            LayoutTabs();
            Invalidate();
        }

        public void RefreshTabs()
        {
            LayoutTabs();
            Invalidate();
        }

        private void LayoutTabs()
        {
            _tabBounds.Clear();
            _closeBounds.Clear();

            int x = 6;
            for (int i = 0; i < _documents.Count; i++)
            {
                string title = _documents[i].Title;
                int width = TextRenderer.MeasureText(title, Font).Width + 46;
                if (width < 108) width = 108;
                Rectangle tab = new Rectangle(x, 4, width, Height - 8);
                _tabBounds.Add(tab);
                _closeBounds.Add(new Rectangle(tab.Right - 22, tab.Y + (tab.Height - 14) / 2, 14, 14));
                x += width + 2;
            }

            _plusBounds = new Rectangle(x + 4, (Height - 22) / 2, 22, 22);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutTabs();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme t = T;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Draw.Fill(g, ClientRectangle, Backdrop());
            LayoutTabs();

            for (int i = 0; i < _documents.Count; i++)
            {
                ScriptDocument doc = _documents[i];
                Rectangle tab = _tabBounds[i];
                if (tab.Right > Width) break;
                bool active = doc == _active;

                if (active)
                {
                    Draw.FillRounded(g, tab, 7, t.PanelAlt);
                    Rectangle underline = new Rectangle(tab.X + 8, tab.Bottom - 2, tab.Width - 16, 2);
                    Draw.FillRounded(g, underline, 1, t.Accent);
                }
                else if (i == _hoverTab)
                {
                    Draw.FillRounded(g, tab, 7, Theme.WithAlpha(t.Hover, 180));
                }

                Rectangle iconRect = new Rectangle(tab.X + 10, tab.Y + (tab.Height - 12) / 2, 12, 12);
                Icons.Draw(g, IconKind.File, iconRect, active ? t.Accent : t.Muted, 1.3f);

                Rectangle textRect = new Rectangle(tab.X + 27, tab.Y, tab.Width - 52, tab.Height);
                TextRenderer.DrawText(g, doc.Title, Font, textRect, active ? t.Text : t.Muted, Draw.RowText);

                bool closing = i == _hoverTab && _hoverClose;
                if (closing)
                {
                    Icons.Draw(g, IconKind.Close, _closeBounds[i], active ? t.Text : t.Muted, 1.4f);
                }
                else if (doc.Dirty)
                {
                    using (SolidBrush brush = new SolidBrush(active ? t.Accent : t.Muted))
                    {
                        RectangleF dot = new RectangleF(_closeBounds[i].X + 4, _closeBounds[i].Y + 4, 6, 6);
                        g.FillEllipse(brush, dot);
                    }
                }
                else
                {
                    Icons.Draw(g, IconKind.Close, _closeBounds[i], Theme.WithAlpha(t.Muted, 110), 1.2f);
                }
            }

            if (_plusBounds.Right < Width)
            {
                if (_hoverPlus) Draw.FillRounded(g, _plusBounds, 6, t.Hover);
                Icons.Draw(g, IconKind.Plus, new Rectangle(_plusBounds.X + 4, _plusBounds.Y + 4, 14, 14),
                    _hoverPlus ? t.Text : t.Muted, 1.5f);
            }

            using (Pen pen = new Pen(t.Border))
            {
                g.DrawLine(pen, 0, Height - 1, Width, Height - 1);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hoverTab = -1;
            bool hoverClose = false;
            for (int i = 0; i < _tabBounds.Count; i++)
            {
                if (_tabBounds[i].Contains(e.Location))
                {
                    hoverTab = i;
                    hoverClose = _closeBounds[i].Contains(e.Location);
                    break;
                }
            }
            bool hoverPlus = _plusBounds.Contains(e.Location);

            if (hoverTab != _hoverTab || hoverClose != _hoverClose || hoverPlus != _hoverPlus)
            {
                _hoverTab = hoverTab;
                _hoverClose = hoverClose;
                _hoverPlus = hoverPlus;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverTab = -1;
            _hoverClose = false;
            _hoverPlus = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            if (_plusBounds.Contains(e.Location))
            {
                EventHandler plus = NewRequested;
                if (plus != null) plus(this, EventArgs.Empty);
                return;
            }

            for (int i = 0; i < _tabBounds.Count; i++)
            {
                if (!_tabBounds[i].Contains(e.Location)) continue;

                if (_closeBounds[i].Contains(e.Location))
                {
                    EventHandler<ItemEventArgs> close = CloseRequested;
                    if (close != null) close(this, new ItemEventArgs(i));
                    return;
                }

                if (_documents[i] != _active)
                {
                    _active = _documents[i];
                    Invalidate();
                    EventHandler handler = SelectionChanged;
                    if (handler != null) handler(this, EventArgs.Empty);
                }
                return;
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            for (int i = 0; i < _tabBounds.Count; i++)
            {
                if (_tabBounds[i].Contains(e.Location) && _documents.Count > i)
                {
                    ScriptDocument doc = _documents[i];
                    if (string.IsNullOrEmpty(doc.FilePath))
                    {
                        Log.Info("Double-click a tab to switch; use Save to give it a name.");
                    }
                    return;
                }
            }
        }
    }
}
