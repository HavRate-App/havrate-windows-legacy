using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace HavRate.WinXP.Luna.Controls
{
    /// <summary>
    /// Authentic Windows XP Luna color palette, typography, and owner-drawn controls
    /// (Explorer blue Task Pane, glossy Luna buttons with warm #F9B119 orange hover highlight,
    /// and classic #ECE9D8 Luna beige dialog canvas).
    /// </summary>
    public static class LunaTheme
    {
        public static readonly Color CanvasBeige = Color.FromArgb(0xEC, 0xE9, 0xD8);
        public static readonly Color CardSurface = Color.FromArgb(0xF8, 0xF7, 0xF1);
        public static readonly Color BorderWarm = Color.FromArgb(0xC5, 0xC1, 0xB0);

        public static readonly Color LunaBlueDark = Color.FromArgb(0x00, 0x46, 0xD5);
        public static readonly Color LunaBlueHeaderTop = Color.FromArgb(0x2B, 0x77, 0xE8);
        public static readonly Color LunaBlueHeaderMid = Color.FromArgb(0x00, 0x54, 0xE3);
        public static readonly Color LunaBlueHeaderBot = Color.FromArgb(0x00, 0x3D, 0xB3);
        public static readonly Color LunaLinkBlue = Color.FromArgb(0x21, 0x5D, 0xC6);
        public static readonly Color LunaLinkHover = Color.FromArgb(0x42, 0x8E, 0xFF);

        public static readonly Color TaskPaneTop = Color.FromArgb(0x7B, 0xA2, 0xE7);
        public static readonly Color TaskPaneBottom = Color.FromArgb(0x63, 0x75, 0xD6);
        public static readonly Color TaskCardBody = Color.FromArgb(0xD6, 0xDF, 0xF7);
        public static readonly Color TaskCardHeaderLeft = Color.FromArgb(0xFF, 0xFF, 0xFF);
        public static readonly Color TaskCardHeaderRight = Color.FromArgb(0xC6, 0xD3, 0xF7);

        public static readonly Color OrangeGlow = Color.FromArgb(0xF9, 0xB1, 0x19);
        public static readonly Color OrangeGlowSoft = Color.FromArgb(0xFD, 0xD8, 0x89);
        public static readonly Color BlueGlow = Color.FromArgb(0x69, 0xA2, 0xE9);

        public static readonly Color TextPrimary = Color.FromArgb(0x1B, 0x1B, 0x1B);
        public static readonly Color TextSecondary = Color.FromArgb(0x5A, 0x5A, 0x5A);
        public static readonly Color DangerRed = Color.FromArgb(0xC6, 0x20, 0x20);
        public static readonly Color SuccessGreen = Color.FromArgb(0x18, 0x7A, 0x28);

        public static Font UiFont(float size, FontStyle style = FontStyle.Regular)
        {
            return new Font("Tahoma", size, style);
        }

        public static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            if (radius <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void DrawHavocEmblem(Graphics g, RectangleF rect, Brush brush)
        {
            float scale = Math.Min(rect.Width / 243f, rect.Height / 268f);
            float ox = rect.X + (rect.Width - 243f * scale) / 2f;
            float oy = rect.Y + (rect.Height - 268f * scale) / 2f;

            PointF[] p1 = MapPoints(new[]
            {
                21.0f,152.0f, 87.0f,104.5f, 147.0f,5.0f, 218.0f,61.0f,
                132.0f,136.0f, 105.0f,109.5f, 151.0f,55.5f, 139.0f,45.5f,
                76.0f,130.0f, 95.0f,156.5f, 91.0f,174.0f, 34.0f,174.0f
            }, scale, ox, oy);

            PointF[] p2 = MapPoints(new[]
            {
                223.0f,115.0f, 156.0f,164.0f, 97.0f,263.0f, 25.0f,206.5f,
                111.0f,132.0f, 138.0f,158.0f, 92.0f,213.0f, 104.0f,222.5f,
                167.0f,137.0f, 148.0f,111.0f, 152.0f,94.0f, 209.0f,94.0f
            }, scale, ox, oy);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.FillPolygon(brush, p1);
            g.FillPolygon(brush, p2);
        }

        private static PointF[] MapPoints(float[] coords, float scale, float ox, float oy)
        {
            var pts = new PointF[coords.Length / 2];
            for (int i = 0; i < pts.Length; i++)
            {
                pts[i] = new PointF(ox + coords[i * 2] * scale, oy + coords[i * 2 + 1] * scale);
            }
            return pts;
        }
    }

    public sealed class LunaButton : Button
    {
        private bool _hover;
        private bool _pressed;

        public bool IsPrimary { get; set; }
        public bool IsToggled { get; set; }

        public LunaButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Font = LunaTheme.UiFont(9f);
            Height = 28;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : LunaTheme.CanvasBeige);

            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = LunaTheme.RoundedRect(rect, 3))
            {
                Color top, bot, border;
                Color textCol = Enabled ? LunaTheme.TextPrimary : Color.Gray;

                if (!Enabled)
                {
                    top = Color.FromArgb(0xF5, 0xF4, 0xEA);
                    bot = Color.FromArgb(0xE8, 0xE6, 0xDA);
                    border = Color.FromArgb(0xC9, 0xC7, 0xBA);
                }
                else if (IsToggled)
                {
                    top = Color.FromArgb(0x36, 0x82, 0xEC);
                    bot = Color.FromArgb(0x16, 0x5A, 0xC8);
                    border = Color.FromArgb(0x0A, 0x3D, 0x91);
                    textCol = Color.White;
                }
                else if (_pressed)
                {
                    top = Color.FromArgb(0xDF, 0xDC, 0xD0);
                    bot = Color.FromArgb(0xF3, 0xF2, 0xEC);
                    border = Color.FromArgb(0x00, 0x3C, 0x74);
                }
                else
                {
                    top = Color.FromArgb(0xFF, 0xFF, 0xFF);
                    bot = Color.FromArgb(0xE1, 0xDF, 0xD4);
                    border = Color.FromArgb(0x00, 0x3C, 0x74);
                }

                using (var bg = new LinearGradientBrush(rect, top, bot, LinearGradientMode.Vertical))
                {
                    g.FillPath(bg, path);
                }

                // Iconic Windows XP Luna inner glow border (Orange on hover, Blue on primary default!)
                if (Enabled && !IsToggled)
                {
                    var innerRect = new Rectangle(1, 1, Width - 3, Height - 3);
                    if (_hover)
                    {
                        using (var glowPen = new Pen(LunaTheme.OrangeGlow, 2f))
                        using (GraphicsPath innerPath = LunaTheme.RoundedRect(innerRect, 2))
                        {
                            g.DrawPath(glowPen, innerPath);
                        }
                    }
                    else if (IsPrimary)
                    {
                        using (var bluePen = new Pen(LunaTheme.BlueGlow, 2f))
                        using (GraphicsPath innerPath = LunaTheme.RoundedRect(innerRect, 2))
                        {
                            g.DrawPath(bluePen, innerPath);
                        }
                    }
                }

                using (var pen = new Pen(border, 1f))
                {
                    g.DrawPath(pen, path);
                }

                Font drawFont = Font;
                Font tempBold = null;
                if (IsToggled || IsPrimary)
                {
                    tempBold = new Font(Font, FontStyle.Bold);
                    drawFont = tempBold;
                }
                try
                {
                    TextRenderer.DrawText(
                        g,
                        Text,
                        drawFont,
                        rect,
                        textCol,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }
                finally
                {
                    if (tempBold != null) tempBold.Dispose();
                }
            }
        }
    }

    public sealed class LunaHeaderBanner : Panel
    {
        public LunaHeaderBanner()
        {
            DoubleBuffered = true;
            Height = 46;
            Dock = DockStyle.Top;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            var rect = new Rectangle(0, 0, Width, Height);
            using (var bg = new LinearGradientBrush(rect, LunaTheme.LunaBlueHeaderTop, LunaTheme.LunaBlueHeaderBot, LinearGradientMode.Vertical))
            {
                var blend = new ColorBlend(3)
                {
                    Colors = new[] { LunaTheme.LunaBlueHeaderTop, LunaTheme.LunaBlueHeaderMid, LunaTheme.LunaBlueHeaderBot },
                    Positions = new[] { 0f, 0.55f, 1f }
                };
                bg.InterpolationColors = blend;
                g.FillRectangle(bg, rect);
            }

            // Classic XP glossy top sheen
            using (var sheen = new LinearGradientBrush(new Rectangle(0, 0, Width, 16), Color.FromArgb(72, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
            {
                g.FillRectangle(sheen, 0, 0, Width, 16);
            }

            // Signature XP Luna warm orange bottom accent rule
            using (var orangePen = new Pen(LunaTheme.OrangeGlow, 2f))
            {
                g.DrawLine(orangePen, 0, Height - 1, Width, Height - 1);
            }

            LunaTheme.DrawHavocEmblem(g, new RectangleF(14, 9, 24, 26), Brushes.White);

            using (var titleFont = LunaTheme.UiFont(12f, FontStyle.Bold))
            using (var subFont = LunaTheme.UiFont(8.5f))
            {
                TextRenderer.DrawText(g, "哈夫币折算器", titleFont, new Point(44, 11), Color.White);
                TextRenderer.DrawText(g, "Windows XP · Luna", subFont, new Point(164, 15), Color.FromArgb(225, 238, 255));
            }
        }
    }

    public sealed class LunaTaskPane : Panel
    {
        public LunaTaskPane()
        {
            DoubleBuffered = true;
            Width = 192;
            Dock = DockStyle.Left;
            Padding = new Padding(10, 12, 10, 12);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var rect = new Rectangle(0, 0, Width, Height);
            using (var bg = new LinearGradientBrush(rect, LunaTheme.TaskPaneTop, LunaTheme.TaskPaneBottom, LinearGradientMode.Vertical))
            {
                e.Graphics.FillRectangle(bg, rect);
            }
        }
    }

    public sealed class LunaTaskCard : Panel
    {
        public string HeaderTitle { get; set; }
        public FlowLayoutPanel Body { get; private set; }

        public LunaTaskCard(string title)
        {
            DoubleBuffered = true;
            HeaderTitle = title;
            BackColor = LunaTheme.TaskCardBody;
            Margin = new Padding(0, 0, 0, 12);
            Padding = new Padding(1, 26, 1, 8);
            Width = 170;

            Body = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = LunaTheme.TaskCardBody,
                Padding = new Padding(8, 6, 8, 4),
                AutoSize = true
            };
            Controls.Add(Body);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var headerRect = new Rectangle(0, 0, Width - 1, 25);
            using (var bg = new LinearGradientBrush(headerRect, LunaTheme.TaskCardHeaderLeft, LunaTheme.TaskCardHeaderRight, LinearGradientMode.Horizontal))
            {
                g.FillRectangle(bg, headerRect);
            }

            using (var borderPen = new Pen(Color.White, 1f))
            {
                g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
            }

            using (var font = LunaTheme.UiFont(9f, FontStyle.Bold))
            {
                TextRenderer.DrawText(g, HeaderTitle, font, new Rectangle(10, 3, Width - 20, 20), LunaTheme.LunaLinkBlue, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            }
        }
    }

    public sealed class LunaTaskLink : Label
    {
        private bool _hover;
        private bool _active;

        public bool IsActive
        {
            get { return _active; }
            set { _active = value; UpdateVisual(); }
        }

        public LunaTaskLink(string text)
        {
            Text = text;
            AutoSize = false;
            Width = 152;
            Height = 25;
            TextAlign = ContentAlignment.MiddleLeft;
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
            UpdateVisual();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; UpdateVisual(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; UpdateVisual(); base.OnMouseLeave(e); }

        private void UpdateVisual()
        {
            FontStyle style = FontStyle.Regular;
            if (_active) style |= FontStyle.Bold;
            if (_hover) style |= FontStyle.Underline;
            Font = LunaTheme.UiFont(9f, style);
            ForeColor = _active ? Color.FromArgb(0x00, 0x33, 0x99) : (_hover ? LunaTheme.LunaLinkHover : LunaTheme.LunaLinkBlue);
            BackColor = _active ? Color.FromArgb(0xF0, 0xF4, 0xFF) : Color.Transparent;
        }
    }
}
