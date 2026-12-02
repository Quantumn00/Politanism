using System.Drawing;
using System.Drawing.Drawing2D;

namespace Politanism.Controls
{
    public enum IconKind
    {
        None,
        Home,
        Code,
        Terminal,
        Sliders,
        Plus,
        Close,
        Save,
        Folder,
        Play,
        Trash,
        Bolt,
        Search,
        Refresh,
        Check,
        Minus,
        Square,
        Restore,
        Dot,
        User,
        Plug,
        File,
        ChevronDown
    }

    /// <summary>Hand-drawn vector icons, so the shell needs no image files or icon fonts.</summary>
    public static class Icons
    {
        public static void Draw(Graphics g, IconKind kind, Rectangle bounds, Color color, float stroke = 1.6f)
        {
            if (kind == IconKind.None || bounds.Width <= 1 || bounds.Height <= 1) return;

            SmoothingMode previous = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (Pen pen = new Pen(color, stroke))
            using (SolidBrush brush = new SolidBrush(color))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;

                float x = bounds.X;
                float y = bounds.Y;
                float w = bounds.Width;
                float h = bounds.Height;

                switch (kind)
                {
                    case IconKind.Home:
                        g.DrawLines(pen, new[]
                        {
                            new PointF(x + w * 0.06f, y + h * 0.46f),
                            new PointF(x + w * 0.50f, y + h * 0.12f),
                            new PointF(x + w * 0.94f, y + h * 0.46f)
                        });
                        g.DrawLines(pen, new[]
                        {
                            new PointF(x + w * 0.19f, y + h * 0.42f),
                            new PointF(x + w * 0.19f, y + h * 0.90f),
                            new PointF(x + w * 0.81f, y + h * 0.90f),
                            new PointF(x + w * 0.81f, y + h * 0.42f)
                        });
                        break;

                    case IconKind.Code:
                        g.DrawLines(pen, new[]
                        {
                            new PointF(x + w * 0.42f, y + h * 0.20f),
                            new PointF(x + w * 0.12f, y + h * 0.50f),
                            new PointF(x + w * 0.42f, y + h * 0.80f)
                        });
                        g.DrawLines(pen, new[]
                        {
                            new PointF(x + w * 0.58f, y + h * 0.20f),
                            new PointF(x + w * 0.88f, y + h * 0.50f),
                            new PointF(x + w * 0.58f, y + h * 0.80f)
                        });
                        break;

                    case IconKind.Terminal:
                        g.DrawLines(pen, new[]
                        {
                            new PointF(x + w * 0.18f, y + h * 0.30f),
                            new PointF(x + w * 0.42f, y + h * 0.50f),
                            new PointF(x + w * 0.18f, y + h * 0.70f)
                        });
                        g.DrawLine(pen, x + w * 0.56f, y + h * 0.70f, x + w * 0.84f, y + h * 0.70f);
                        break;

                    case IconKind.Sliders:
                        for (int i = 0; i < 3; i++)
                        {
                            float lineY = y + h * (0.20f + 0.30f * i);
                            g.DrawLine(pen, x + w * 0.10f, lineY, x + w * 0.90f, lineY);
                            float knobX = x + w * (i == 1 ? 0.34f : 0.66f);
                            float knobD = w * 0.22f;
                            g.FillEllipse(brush, knobX - knobD / 2f, lineY - knobD / 2f, knobD, knobD);
                        }
                        break;

                    case IconKind.Plus:
                        g.DrawLine(pen, x + w * 0.5f, y + h * 0.18f, x + w * 0.5f, y + h * 0.82f);
                        g.DrawLine(pen, x + w * 0.18f, y + h * 0.5f, x + w * 0.82f, y + h * 0.5f);
                        break;

                    case IconKind.Close:
                        g.DrawLine(pen, x + w * 0.27f, y + h * 0.27f, x + w * 0.73f, y + h * 0.73f);
                        g.DrawLine(pen, x + w * 0.73f, y + h * 0.27f, x + w * 0.27f, y + h * 0.73f);
                        break;

                    case IconKind.Save:
                        g.DrawLines(pen, new[]
                        {
                            new PointF(x + w * 0.16f, y + h * 0.16f),
                            new PointF(x + w * 0.68f, y + h * 0.16f),
                            new PointF(x + w * 0.84f, y + h * 0.32f),
                            new PointF(x + w * 0.84f, y + h * 0.84f),
                            new PointF(x + w * 0.16f, y + h * 0.84f),
                            new PointF(x + w * 0.16f, y + h * 0.16f)
                        });
                        g.DrawRectangle(pen, x + w * 0.32f, y + h * 0.50f, w * 0.36f, h * 0.34f);
                        break;

                    case IconKind.Folder:
                        g.DrawLines(pen, new[]
                        {
                            new PointF(x + w * 0.10f, y + h * 0.78f),
                            new PointF(x + w * 0.10f, y + h * 0.24f),
                            new PointF(x + w * 0.42f, y + h * 0.24f),
                            new PointF(x + w * 0.52f, y + h * 0.40f),
                            new PointF(x + w * 0.90f, y + h * 0.40f),
                            new PointF(x + w * 0.90f, y + h * 0.78f),
                            new PointF(x + w * 0.10f, y + h * 0.78f)
                        });
                        break;

                    case IconKind.Play:
                        g.FillPolygon(brush, new[]
                        {
                            new PointF(x + w * 0.30f, y + h * 0.15f),
                            new PointF(x + w * 0.84f, y + h * 0.50f),
                            new PointF(x + w * 0.30f, y + h * 0.85f)
                        });
                        break;

                    case IconKind.Trash:
                        g.DrawLine(pen, x + w * 0.14f, y + h * 0.26f, x + w * 0.86f, y + h * 0.26f);
                        g.DrawLines(pen, new[]
                        {
                            new PointF(x + w * 0.24f, y + h * 0.26f),
                            new PointF(x + w * 0.30f, y + h * 0.88f),
                            new PointF(x + w * 0.70f, y + h * 0.88f),
                            new PointF(x + w * 0.76f, y + h * 0.26f)
                        });
                        g.DrawLine(pen, x + w * 0.40f, y + h * 0.16f, x + w * 0.60f, y + h * 0.16f);
                        break;

                    case IconKind.Bolt:
                        g.FillPolygon(brush, new[]
                        {
                            new PointF(x + w * 0.56f, y + h * 0.10f),
                            new PointF(x + w * 0.26f, y + h * 0.56f),
                            new PointF(x + w * 0.48f, y + h * 0.56f),
                            new PointF(x + w * 0.42f, y + h * 0.90f),
                            new PointF(x + w * 0.76f, y + h * 0.42f),
                            new PointF(x + w * 0.54f, y + h * 0.42f)
                        });
                        break;

                    case IconKind.Search:
                        g.DrawEllipse(pen, x + w * 0.14f, y + h * 0.14f, w * 0.52f, h * 0.52f);
                        g.DrawLine(pen, x + w * 0.62f, y + h * 0.62f, x + w * 0.88f, y + h * 0.88f);
                        break;

                    case IconKind.Refresh:
                        g.DrawArc(pen, x + w * 0.16f, y + h * 0.16f, w * 0.68f, h * 0.68f, 40, 290);
                        g.FillPolygon(brush, new[]
                        {
                            new PointF(x + w * 0.72f, y + h * 0.10f),
                            new PointF(x + w * 0.94f, y + h * 0.26f),
                            new PointF(x + w * 0.68f, y + h * 0.34f)
                        });
                        break;

                    case IconKind.Check:
                        g.DrawLines(pen, new[]
                        {
                            new PointF(x + w * 0.20f, y + h * 0.52f),
                            new PointF(x + w * 0.42f, y + h * 0.74f),
                            new PointF(x + w * 0.82f, y + h * 0.26f)
                        });
                        break;

                    case IconKind.Minus:
                        g.DrawLine(pen, x + w * 0.22f, y + h * 0.5f, x + w * 0.78f, y + h * 0.5f);
                        break;

                    case IconKind.Square:
                        g.DrawRectangle(pen, x + w * 0.24f, y + h * 0.24f, w * 0.52f, h * 0.52f);
                        break;

                    case IconKind.Restore:
                        g.DrawRectangle(pen, x + w * 0.16f, y + h * 0.34f, w * 0.50f, h * 0.48f);
                        g.DrawLines(pen, new[]
                        {
                            new PointF(x + w * 0.38f, y + h * 0.34f),
                            new PointF(x + w * 0.38f, y + h * 0.16f),
                            new PointF(x + w * 0.84f, y + h * 0.16f),
                            new PointF(x + w * 0.84f, y + h * 0.62f),
                            new PointF(x + w * 0.66f, y + h * 0.62f)
                        });
                        break;

                    case IconKind.Dot:
                        g.FillEllipse(brush, x + w * 0.32f, y + h * 0.32f, w * 0.36f, h * 0.36f);
                        break;

                    case IconKind.User:
                        g.DrawEllipse(pen, x + w * 0.34f, y + h * 0.12f, w * 0.32f, h * 0.32f);
                        g.DrawArc(pen, x + w * 0.16f, y + h * 0.52f, w * 0.68f, h * 0.60f, 180, 180);
                        break;

                    case IconKind.Plug:
                        g.DrawRectangle(pen, x + w * 0.26f, y + h * 0.42f, w * 0.48f, h * 0.34f);
                        g.DrawLine(pen, x + w * 0.40f, y + h * 0.16f, x + w * 0.40f, y + h * 0.42f);
                        g.DrawLine(pen, x + w * 0.60f, y + h * 0.16f, x + w * 0.60f, y + h * 0.42f);
                        break;

                    case IconKind.File:
                        g.DrawLines(pen, new[]
                        {
                            new PointF(x + w * 0.24f, y + h * 0.12f),
                            new PointF(x + w * 0.62f, y + h * 0.12f),
                            new PointF(x + w * 0.78f, y + h * 0.30f),
                            new PointF(x + w * 0.78f, y + h * 0.88f),
                            new PointF(x + w * 0.24f, y + h * 0.88f),
                            new PointF(x + w * 0.24f, y + h * 0.12f)
                        });
                        break;

                    case IconKind.ChevronDown:
                        g.DrawLines(pen, new[]
                        {
                            new PointF(x + w * 0.24f, y + h * 0.40f),
                            new PointF(x + w * 0.50f, y + h * 0.66f),
                            new PointF(x + w * 0.76f, y + h * 0.40f)
                        });
                        break;
                }
            }

            g.SmoothingMode = previous;
        }
    }
}
