using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Politanism.Core;

namespace Politanism.Controls
{
    /// <summary>The centred Home / Editor / Console / Settings pill from the title bar.</summary>
    public sealed class NavTabs : ThemedControl
    {
        private sealed class Item
        {
            public IconKind Icon;
            public string Caption;
            public Rectangle Bounds;
        }

        private readonly List<Item> _items = new List<Item>();
        private int _selected;
        private int _hover = -1;

        public NavTabs()
        {
            _items.Add(new Item { Icon = IconKind.Home, Caption = "Home" });
            _items.Add(new Item { Icon = IconKind.Code, Caption = "Editor" });
            _items.Add(new Item { Icon = IconKind.Terminal, Caption = "Console" });
            _items.Add(new Item { Icon = IconKind.Sliders, Caption = "Settings" });
            Size = new Size(260, 40);
            Cursor = Cursors.Hand;
        }

        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return _selected; }
            set
            {
                int index = value;
                if (index < 0) index = 0;
                if (index >= _items.Count) index = _items.Count - 1;
                if (_selected == index) return;
                _selected = index;
                Invalidate();
                EventHandler handler = SelectedIndexChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        private void LayoutItems()
        {
            const int itemWidth = 46;
            const int itemHeight = 28;
            const int gap = 4;

            int total = itemWidth * _items.Count + gap * (_items.Count - 1);
            int startX = (Width - total) / 2;
            int top = (Height - itemHeight) / 2;

            for (int i = 0; i < _items.Count; i++)
            {
                _items[i].Bounds = new Rectangle(startX + i * (itemWidth + gap), top, itemWidth, itemHeight);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutItems();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme t = T;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Draw.Fill(g, ClientRectangle, Backdrop());
            LayoutItems();

            int total = 0;
            for (int i = 0; i < _items.Count; i++) total += 46;
            total += 4 * (_items.Count - 1);

            Rectangle pill = new Rectangle((Width - total) / 2 - 6, (Height - 34) / 2, total + 12, 34);
            Draw.FillRounded(g, pill, 10, Theme.Blend(t.PanelBg, t.WindowBg, 0.35));
            Draw.StrokeRounded(g, pill, 10, t.Border);

            for (int i = 0; i < _items.Count; i++)
            {
                Item item = _items[i];
                bool selected = i == _selected;
                bool hover = i == _hover && !selected;

                if (selected)
                {
                    Draw.FillRounded(g, item.Bounds, 8, t.AccentSoft);
                    Draw.StrokeRounded(g, item.Bounds, 8, Theme.WithAlpha(t.Accent, 110));
                }
                else if (hover)
                {
                    Draw.FillRounded(g, item.Bounds, 8, t.Hover);
                }

                Color iconColor = selected ? t.Accent : hover ? t.Text : t.Muted;
                Rectangle iconRect = new Rectangle(
                    item.Bounds.X + (item.Bounds.Width - 16) / 2,
                    item.Bounds.Y + (item.Bounds.Height - 16) / 2,
                    16, 16);
                Icons.Draw(g, item.Icon, iconRect, iconColor, 1.7f);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = HitTest(e.Location);
            if (hit != _hover)
            {
                _hover = hit;
                Cursor = hit >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover != -1)
            {
                _hover = -1;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int hit = HitTest(e.Location);
            if (hit >= 0) SelectedIndex = hit;
        }

        private int HitTest(Point point)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Bounds.Contains(point)) return i;
            }
            return -1;
        }
    }
}
