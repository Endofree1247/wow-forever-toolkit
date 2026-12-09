using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace WowAddonCleanerSuite
{
    public enum WowButtonStyle
    {
        HordeCrimson,
        Teal,
        Emerald,
        Arcane,
        DarkIron,
        Danger,
        AmberGold,
        Copper
    }

    public enum WowIconKind
    {
        AddonsShield,
        CyrillicRune,
        HdCrystal,
        ClickerKey,
        MacroScroll,
        TweaksGear
    }

    public static class WowPalette
    {
        public static readonly Color BgDeep = Color.FromArgb(16, 14, 13);
        public static readonly Color BgHeaderTop = Color.FromArgb(29, 23, 20);
        public static readonly Color BgHeaderBot = Color.FromArgb(15, 12, 11);
        public static readonly Color CardTop = Color.FromArgb(34, 29, 25);
        public static readonly Color CardBot = Color.FromArgb(22, 19, 17);
        public static readonly Color CardHoverTop = Color.FromArgb(44, 36, 30);
        public static readonly Color CardHoverBot = Color.FromArgb(28, 23, 19);
        public static readonly Color CardMarkedTop = Color.FromArgb(56, 26, 28);
        public static readonly Color CardMarkedBot = Color.FromArgb(36, 18, 20);
        public static readonly Color InputBg = Color.FromArgb(13, 11, 10);

        public static readonly Color BorderOuter = Color.FromArgb(9, 8, 7);
        public static readonly Color BorderBronze = Color.FromArgb(104, 80, 44);
        public static readonly Color BorderGold = Color.FromArgb(218, 173, 78);
        public static readonly Color BorderDanger = Color.FromArgb(196, 68, 74);

        public static readonly Color GoldBright = Color.FromArgb(244, 206, 108);
        public static readonly Color GoldMuted = Color.FromArgb(172, 144, 92);

        public static readonly Color TextIvory = Color.FromArgb(238, 231, 215);
        public static readonly Color TextMuted = Color.FromArgb(168, 158, 142);

        public static readonly Color HordeCrimson = Color.FromArgb(148, 34, 38);
        public static readonly Color ArcaneViolet = Color.FromArgb(134, 92, 198);
        public static readonly Color SapphireTeal = Color.FromArgb(34, 142, 158);
        public static readonly Color FelEmerald = Color.FromArgb(46, 150, 92);
        public static readonly Color AmberGold = Color.FromArgb(208, 146, 48);
        public static readonly Color CopperFlame = Color.FromArgb(198, 108, 44);

        public static readonly Color StatusGood = Color.FromArgb(102, 214, 138);
        public static readonly Color StatusWarn = Color.FromArgb(244, 206, 108);
        public static readonly Color StatusErr = Color.FromArgb(238, 104, 100);
    }

    public class WowPanel : Panel
    {
        public bool UseCardFrame { get; set; }
        public bool DrawCornerOrnaments { get; set; }
        public bool DrawAccentBar { get; set; }
        public bool IsHovered { get; set; }
        public bool IsMarkedDanger { get; set; }
        public Color AccentColor { get; set; }
        public Color TopColor { get; set; }
        public Color BottomColor { get; set; }
        public float DpiScale { get; set; }

        public WowPanel()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            UpdateStyles();
            AccentColor = WowPalette.BorderGold;
            TopColor = WowPalette.CardTop;
            BottomColor = WowPalette.CardBot;
            DpiScale = 1.0f;
            BackColor = WowPalette.BgDeep;
        }

        private int S(int px)
        {
            return Math.Max(1, (int)Math.Ceiling(px * DpiScale));
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Rectangle r = this.ClientRectangle;
            if (r.Width <= 0 || r.Height <= 0) return;

            if (!UseCardFrame)
            {
                if (TopColor != BottomColor)
                {
                    using (var br = new LinearGradientBrush(r, TopColor, BottomColor, LinearGradientMode.Vertical))
                    {
                        e.Graphics.FillRectangle(br, r);
                    }
                }
                else
                {
                    using (var br = new SolidBrush(this.BackColor))
                    {
                        e.Graphics.FillRectangle(br, r);
                    }
                }
                return;
            }

            Color cTop = IsMarkedDanger
                ? WowPalette.CardMarkedTop
                : (IsHovered ? WowPalette.CardHoverTop : TopColor);
            Color cBot = IsMarkedDanger
                ? WowPalette.CardMarkedBot
                : (IsHovered ? WowPalette.CardHoverBot : BottomColor);

            using (var br = new LinearGradientBrush(r, cTop, cBot, LinearGradientMode.Vertical))
            {
                e.Graphics.FillRectangle(br, r);
            }

            if (DrawAccentBar && AccentColor.A > 0)
            {
                int barH = S(3);
                using (var accentBr = new LinearGradientBrush(
                    new Rectangle(1, 1, Math.Max(2, r.Width - 2), barH),
                    ControlPaint.Light(AccentColor, 0.2f),
                    AccentColor,
                    LinearGradientMode.Horizontal))
                {
                    e.Graphics.FillRectangle(accentBr, 1, 1, r.Width - 2, barH);
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!UseCardFrame) return;

            Rectangle r = this.ClientRectangle;
            if (r.Width < 4 || r.Height < 4) return;

            // Outer dark rim
            using (var outerPen = new Pen(WowPalette.BorderOuter, 1))
            {
                e.Graphics.DrawRectangle(outerPen, 0, 0, r.Width - 1, r.Height - 1);
            }

            // Inner metallic bronze / gold rim
            Color rimColor = IsMarkedDanger
                ? WowPalette.BorderDanger
                : (IsHovered ? AccentColor : WowPalette.BorderBronze);
            int rimW = IsMarkedDanger ? 2 : 1;
            using (var rimPen = new Pen(rimColor, rimW))
            {
                e.Graphics.DrawRectangle(rimPen, 1, 1, r.Width - 3, r.Height - 3);
            }

            // Subtle inner top bevel highlight
            using (var bevelPen = new Pen(Color.FromArgb(46, 255, 232, 178), 1))
            {
                e.Graphics.DrawLine(bevelPen, 2, 2, r.Width - 3, 2);
            }

            if (DrawCornerOrnaments)
            {
                Color cornerCol = IsMarkedDanger
                    ? WowPalette.BorderDanger
                    : (IsHovered ? WowPalette.GoldBright : WowPalette.BorderGold);
                int arm = S(10);
                int dot = Math.Max(2, S(2));

                using (var cPen = new Pen(cornerCol, Math.Max(1, S(1))))
                using (var rivetBr = new SolidBrush(WowPalette.GoldBright))
                {
                    // Top-left
                    e.Graphics.DrawLine(cPen, 1, 1, 1 + arm, 1);
                    e.Graphics.DrawLine(cPen, 1, 1, 1, 1 + arm);
                    e.Graphics.FillRectangle(rivetBr, 2, 2, dot, dot);

                    // Top-right
                    e.Graphics.DrawLine(cPen, r.Width - 2 - arm, 1, r.Width - 2, 1);
                    e.Graphics.DrawLine(cPen, r.Width - 2, 1, r.Width - 2, 1 + arm);
                    e.Graphics.FillRectangle(rivetBr, r.Width - 2 - dot, 2, dot, dot);

                    // Bottom-left
                    e.Graphics.DrawLine(cPen, 1, r.Height - 2, 1 + arm, r.Height - 2);
                    e.Graphics.DrawLine(cPen, 1, r.Height - 2 - arm, 1, r.Height - 2);
                    e.Graphics.FillRectangle(rivetBr, 2, r.Height - 2 - dot, dot, dot);

                    // Bottom-right
                    e.Graphics.DrawLine(cPen, r.Width - 2 - arm, r.Height - 2, r.Width - 2, r.Height - 2);
                    e.Graphics.DrawLine(cPen, r.Width - 2, r.Height - 2 - arm, r.Width - 2, r.Height - 2);
                    e.Graphics.FillRectangle(rivetBr, r.Width - 2 - dot, r.Height - 2 - dot, dot, dot);
                }
            }
        }
    }

    public class WowButton : Button
    {
        private WowButtonStyle buttonStyle = WowButtonStyle.DarkIron;
        private bool isHovered;
        private bool isPressed;

        public WowButtonStyle ButtonStyle
        {
            get { return buttonStyle; }
            set { buttonStyle = value; Invalidate(); }
        }

        public WowButton()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            UpdateStyles();
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            ForeColor = WowPalette.GoldBright;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            isHovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            isHovered = false;
            isPressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            base.OnMouseDown(mevent);
            if (mevent.Button == MouseButtons.Left)
            {
                isPressed = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            base.OnMouseUp(mevent);
            isPressed = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle r = this.ClientRectangle;
            if (r.Width < 4 || r.Height < 4) return;

            Color topCol;
            Color botCol;
            Color borderCol;
            Color txtCol;

            if (!this.Enabled)
            {
                topCol = Color.FromArgb(34, 31, 29);
                botCol = Color.FromArgb(24, 22, 20);
                borderCol = Color.FromArgb(62, 54, 42);
                txtCol = Color.FromArgb(118, 110, 98);
            }
            else
            {
                GetStyleColors(out topCol, out botCol, out borderCol, out txtCol);
                if (isPressed)
                {
                    topCol = ControlPaint.Dark(topCol, 0.14f);
                    botCol = ControlPaint.Dark(botCol, 0.14f);
                }
                else if (isHovered)
                {
                    topCol = ControlPaint.Light(topCol, 0.14f);
                    botCol = ControlPaint.Light(botCol, 0.08f);
                    borderCol = WowPalette.GoldBright;
                }
            }

            using (var bg = new LinearGradientBrush(r, topCol, botCol, LinearGradientMode.Vertical))
            {
                e.Graphics.FillRectangle(bg, r);
            }

            // Outer dark outline
            using (var outerPen = new Pen(WowPalette.BorderOuter, 1))
            {
                e.Graphics.DrawRectangle(outerPen, 0, 0, r.Width - 1, r.Height - 1);
            }

            // Inner metallic rim
            using (var rimPen = new Pen(borderCol, 1))
            {
                e.Graphics.DrawRectangle(rimPen, 1, 1, r.Width - 3, r.Height - 3);
            }

            // Subtle upper highlight bar
            if (this.Enabled)
            {
                using (var hiPen = new Pen(Color.FromArgb(isHovered ? 85 : 52, 255, 236, 185), 1))
                {
                    e.Graphics.DrawLine(hiPen, 2, 2, r.Width - 3, 2);
                }
            }

            Rectangle textRect = new Rectangle(4, isPressed ? 2 : 0, Math.Max(1, r.Width - 8), Math.Max(1, r.Height - 2));
            Rectangle shadowRect = new Rectangle(textRect.X + 1, textRect.Y + 1, textRect.Width, textRect.Height);
            TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;

            TextRenderer.DrawText(e.Graphics, this.Text, this.Font, shadowRect, Color.FromArgb(190, 0, 0, 0), flags);
            TextRenderer.DrawText(e.Graphics, this.Text, this.Font, textRect, txtCol, flags);
        }

        private void GetStyleColors(out Color topCol, out Color botCol, out Color borderCol, out Color txtCol)
        {
            switch (buttonStyle)
            {
                case WowButtonStyle.HordeCrimson:
                    topCol = Color.FromArgb(156, 36, 40);
                    botCol = Color.FromArgb(92, 18, 22);
                    borderCol = Color.FromArgb(204, 152, 68);
                    txtCol = Color.FromArgb(255, 228, 146);
                    break;

                case WowButtonStyle.Danger:
                    topCol = Color.FromArgb(164, 42, 46);
                    botCol = Color.FromArgb(104, 24, 28);
                    borderCol = Color.FromArgb(198, 124, 72);
                    txtCol = WowPalette.TextIvory;
                    break;

                case WowButtonStyle.Teal:
                    topCol = Color.FromArgb(34, 134, 148);
                    botCol = Color.FromArgb(20, 82, 94);
                    borderCol = Color.FromArgb(148, 178, 148);
                    txtCol = WowPalette.TextIvory;
                    break;

                case WowButtonStyle.Emerald:
                    topCol = Color.FromArgb(44, 146, 88);
                    botCol = Color.FromArgb(26, 88, 52);
                    borderCol = Color.FromArgb(156, 176, 98);
                    txtCol = WowPalette.TextIvory;
                    break;

                case WowButtonStyle.Arcane:
                    topCol = Color.FromArgb(116, 78, 174);
                    botCol = Color.FromArgb(72, 46, 114);
                    borderCol = Color.FromArgb(174, 146, 198);
                    txtCol = WowPalette.TextIvory;
                    break;

                case WowButtonStyle.AmberGold:
                    topCol = Color.FromArgb(174, 118, 36);
                    botCol = Color.FromArgb(108, 70, 18);
                    borderCol = Color.FromArgb(228, 184, 86);
                    txtCol = Color.FromArgb(255, 240, 186);
                    break;

                case WowButtonStyle.Copper:
                    topCol = Color.FromArgb(164, 84, 34);
                    botCol = Color.FromArgb(98, 46, 18);
                    borderCol = Color.FromArgb(214, 148, 86);
                    txtCol = Color.FromArgb(255, 232, 198);
                    break;

                default: // DarkIron
                    topCol = Color.FromArgb(52, 44, 38);
                    botCol = Color.FromArgb(32, 27, 24);
                    borderCol = WowPalette.BorderBronze;
                    txtCol = WowPalette.TextIvory;
                    break;
            }
        }
    }

    public class WowProgressBar : Control
    {
        private int minimum;
        private int maximum = 1000;
        private int currentValue;

        public int Minimum
        {
            get { return minimum; }
            set { minimum = value; Invalidate(); }
        }

        public int Maximum
        {
            get { return maximum; }
            set { maximum = Math.Max(1, value); Invalidate(); }
        }

        public int Value
        {
            get { return currentValue; }
            set
            {
                int clamped = Math.Max(minimum, Math.Min(maximum, value));
                if (clamped != currentValue)
                {
                    currentValue = clamped;
                    Invalidate();
                }
            }
        }

        public WowProgressBar()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            UpdateStyles();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle r = this.ClientRectangle;
            if (r.Width < 6 || r.Height < 6) return;

            using (var bg = new SolidBrush(WowPalette.InputBg))
            {
                e.Graphics.FillRectangle(bg, r);
            }

            double frac = (maximum > minimum)
                ? (double)(currentValue - minimum) / (double)(maximum - minimum)
                : 0.0;
            frac = Math.Max(0.0, Math.Min(1.0, frac));

            int fillW = (int)Math.Round((r.Width - 4) * frac);
            if (fillW > 0)
            {
                var fillRect = new Rectangle(2, 2, fillW, r.Height - 4);
                using (var fillBr = new LinearGradientBrush(
                    fillRect,
                    Color.FromArgb(58, 174, 186),
                    Color.FromArgb(24, 96, 114),
                    LinearGradientMode.Vertical))
                {
                    e.Graphics.FillRectangle(fillBr, fillRect);
                }
                using (var hiPen = new Pen(Color.FromArgb(95, 255, 255, 255), 1))
                {
                    e.Graphics.DrawLine(hiPen, 2, 2, 2 + fillW - 1, 2);
                }
            }

            using (var outerPen = new Pen(WowPalette.BorderOuter, 1))
            using (var bronzePen = new Pen(WowPalette.BorderBronze, 1))
            {
                e.Graphics.DrawRectangle(outerPen, 0, 0, r.Width - 1, r.Height - 1);
                e.Graphics.DrawRectangle(bronzePen, 1, 1, r.Width - 3, r.Height - 3);
            }
        }
    }

    public static class WowGraphics
    {
        public static void DrawHeroBackdrop(Graphics g, Rectangle bounds, float dpi)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Warm Horde-crimson and gold ambient aura behind the hero crest
            int auraW = (int)(560 * dpi);
            int auraH = (int)(120 * dpi);
            int auraX = (bounds.Width - auraW) / 2;
            int auraY = (int)(-12 * dpi);
            var auraRect = new Rectangle(auraX, auraY, Math.Max(10, auraW), Math.Max(10, auraH));

            using (var path = new GraphicsPath())
            {
                path.AddEllipse(auraRect);
                using (var pgb = new PathGradientBrush(path))
                {
                    pgb.CenterColor = Color.FromArgb(54, 176, 46, 36);
                    pgb.SurroundColors = new Color[] { Color.FromArgb(0, 16, 14, 13) };
                    g.FillPath(pgb, path);
                }
            }

            // Ornamental bronze-gold horizontal rules flanking the guild subtitle area
            int lineY = (int)(44 * dpi);
            int gapHalf = (int)(172 * dpi);
            int margin = (int)(44 * dpi);
            int cx = bounds.Width / 2;

            if (cx - gapHalf > margin + 20)
            {
                DrawOrnamentalRule(g, margin, cx - gapHalf, lineY, false, dpi);
                DrawOrnamentalRule(g, cx + gapHalf, bounds.Width - margin, lineY, true, dpi);
            }
        }

        private static void DrawOrnamentalRule(Graphics g, int x1, int x2, int y, bool leftToRightFadeOut, float dpi)
        {
            var lineRect = new Rectangle(x1, y - 1, Math.Max(4, x2 - x1), 3);
            Color cStart = leftToRightFadeOut ? WowPalette.BorderGold : Color.FromArgb(12, 218, 173, 78);
            Color cEnd = leftToRightFadeOut ? Color.FromArgb(12, 218, 173, 78) : WowPalette.BorderGold;

            using (var penBr = new LinearGradientBrush(lineRect, cStart, cEnd, LinearGradientMode.Horizontal))
            using (var pen = new Pen(penBr, Math.Max(1f, 1.4f * dpi)))
            {
                g.DrawLine(pen, x1, y, x2, y);
            }

            int diamondX = leftToRightFadeOut ? x1 : x2;
            int d = Math.Max(3, (int)(4 * dpi));
            Point[] diamond = new Point[]
            {
                new Point(diamondX, y - d),
                new Point(diamondX + d, y),
                new Point(diamondX, y + d),
                new Point(diamondX - d, y)
            };
            using (var br = new SolidBrush(WowPalette.GoldBright))
            {
                g.FillPolygon(br, diamond);
            }
        }

        public static void DrawMedallion(Graphics g, Rectangle rect, WowIconKind kind, Color accent, bool hovered, float dpi)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            // Inner glowing slot background (classic WoW action bar slot)
            using (var slotBg = new LinearGradientBrush(
                rect,
                Color.FromArgb(42, 34, 28),
                Color.FromArgb(18, 15, 13),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(slotBg, rect);
            }

            using (var glowPath = new GraphicsPath())
            {
                glowPath.AddEllipse(rect);
                using (var glowBr = new PathGradientBrush(glowPath))
                {
                    glowBr.CenterColor = Color.FromArgb(hovered ? 85 : 52, accent.R, accent.G, accent.B);
                    glowBr.SurroundColors = new Color[] { Color.FromArgb(0, accent.R, accent.G, accent.B) };
                    g.FillRectangle(glowBr, rect);
                }
            }

            float cx = rect.X + rect.Width / 2.0f;
            float cy = rect.Y + rect.Height / 2.0f;
            float u = rect.Width / 52.0f;

            if (kind == WowIconKind.AddonsShield)
            {
                PointF[] shield = new PointF[]
                {
                    new PointF(cx - 12 * u, cy - 13 * u),
                    new PointF(cx, cy - 16 * u),
                    new PointF(cx + 12 * u, cy - 13 * u),
                    new PointF(cx + 11 * u, cy + 2 * u),
                    new PointF(cx, cy + 16 * u),
                    new PointF(cx - 11 * u, cy + 2 * u)
                };
                using (var sFill = new LinearGradientBrush(rect, WowPalette.HordeCrimson, Color.FromArgb(74, 16, 20), LinearGradientMode.Vertical))
                using (var sPen = new Pen(WowPalette.GoldBright, 1.8f * u))
                using (var crossPen = new Pen(WowPalette.GoldBright, 2.0f * u))
                {
                    g.FillPolygon(sFill, shield);
                    g.DrawPolygon(sPen, shield);
                    g.DrawLine(crossPen, cx, cy - 9 * u, cx, cy + 9 * u);
                    g.DrawLine(crossPen, cx - 6 * u, cy - 2 * u, cx + 6 * u, cy - 2 * u);
                }
            }
            else if (kind == WowIconKind.CyrillicRune)
            {
                using (var pen = new Pen(WowPalette.ArcaneViolet, 1.8f * u))
                using (var fnt = new Font("Georgia", Math.Max(9f, 12.5f * u), FontStyle.Bold, GraphicsUnit.Point))
                using (var txtBr = new SolidBrush(WowPalette.GoldBright))
                using (var shBr = new SolidBrush(Color.FromArgb(190, 0, 0, 0)))
                {
                    g.DrawEllipse(pen, cx - 16 * u, cy - 16 * u, 32 * u, 32 * u);
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString("Ая", fnt, shBr, cx + u, cy + u, sf);
                    g.DrawString("Ая", fnt, txtBr, cx, cy, sf);
                }
            }
            else if (kind == WowIconKind.HdCrystal)
            {
                PointF[] gem = new PointF[]
                {
                    new PointF(cx, cy - 16 * u),
                    new PointF(cx + 13 * u, cy - 5 * u),
                    new PointF(cx + 9 * u, cy + 14 * u),
                    new PointF(cx - 9 * u, cy + 14 * u),
                    new PointF(cx - 13 * u, cy - 5 * u)
                };
                using (var gFill = new LinearGradientBrush(rect, Color.FromArgb(72, 206, 224), Color.FromArgb(20, 88, 108), LinearGradientMode.Vertical))
                using (var gPen = new Pen(Color.FromArgb(196, 244, 252), 1.6f * u))
                using (var facetPen = new Pen(Color.FromArgb(150, 220, 248, 255), 1.2f * u))
                {
                    g.FillPolygon(gFill, gem);
                    g.DrawPolygon(gPen, gem);
                    g.DrawLine(facetPen, cx, cy - 16 * u, cx, cy + 14 * u);
                    g.DrawLine(facetPen, cx - 13 * u, cy - 5 * u, cx + 13 * u, cy - 5 * u);
                }
            }
            else if (kind == WowIconKind.MacroScroll)
            {
                var scrollBody = new RectangleF(cx - 12 * u, cy - 13 * u, 24 * u, 26 * u);
                using (var sFill = new LinearGradientBrush(scrollBody, Color.FromArgb(164, 126, 66), Color.FromArgb(88, 62, 28), LinearGradientMode.Vertical))
                using (var sPen = new Pen(WowPalette.GoldBright, 1.6f * u))
                using (var inkPen = new Pen(Color.FromArgb(255, 232, 168), 1.8f * u))
                {
                    g.FillRectangle(sFill, scrollBody);
                    g.DrawRectangle(sPen, scrollBody.X, scrollBody.Y, scrollBody.Width, scrollBody.Height);
                    // Script lines representing /cast macro text
                    g.DrawLine(inkPen, cx - 7 * u, cy - 6 * u, cx + 6 * u, cy - 6 * u);
                    g.DrawLine(inkPen, cx - 7 * u, cy, cx + 8 * u, cy);
                    g.DrawLine(inkPen, cx - 7 * u, cy + 6 * u, cx + 3 * u, cy + 6 * u);
                }
            }
            else if (kind == WowIconKind.TweaksGear)
            {
                using (var gearFill = new SolidBrush(Color.FromArgb(182, 112, 46)))
                using (var rimPen = new Pen(WowPalette.GoldBright, 2.2f * u))
                using (var toothPen = new Pen(WowPalette.GoldBright, 3.2f * u))
                using (var holeBr = new SolidBrush(Color.FromArgb(26, 20, 16)))
                {
                    for (int t = 0; t < 8; t++)
                    {
                        double ang = t * Math.PI / 4.0;
                        float x1 = cx + (float)Math.Cos(ang) * 10f * u;
                        float y1 = cy + (float)Math.Sin(ang) * 10f * u;
                        float x2 = cx + (float)Math.Cos(ang) * 15f * u;
                        float y2 = cy + (float)Math.Sin(ang) * 15f * u;
                        g.DrawLine(toothPen, x1, y1, x2, y2);
                    }
                    g.FillEllipse(gearFill, cx - 11 * u, cy - 11 * u, 22 * u, 22 * u);
                    g.DrawEllipse(rimPen, cx - 11 * u, cy - 11 * u, 22 * u, 22 * u);
                    g.FillEllipse(holeBr, cx - 4.5f * u, cy - 4.5f * u, 9 * u, 9 * u);
                    g.DrawEllipse(rimPen, cx - 4.5f * u, cy - 4.5f * u, 9 * u, 9 * u);
                }
            }
            else // ClickerKey
            {
                var keyCap = new RectangleF(cx - 15 * u, cy - 13 * u, 30 * u, 26 * u);
                using (var kFill = new LinearGradientBrush(keyCap, Color.FromArgb(44, 118, 76), Color.FromArgb(22, 58, 38), LinearGradientMode.Vertical))
                using (var kPen = new Pen(WowPalette.StatusGood, 1.8f * u))
                using (var arrowPen = new Pen(WowPalette.GoldBright, 2.4f * u))
                {
                    g.FillRectangle(kFill, keyCap);
                    g.DrawRectangle(kPen, keyCap.X, keyCap.Y, keyCap.Width, keyCap.Height);
                    // Enter return symbol: down from top-right, left, plus arrowhead
                    float xRight = cx + 8 * u;
                    float xLeft = cx - 8 * u;
                    float yTop = cy - 5 * u;
                    float yBot = cy + 4 * u;
                    g.DrawLine(arrowPen, xRight, yTop, xRight, yBot);
                    g.DrawLine(arrowPen, xRight, yBot, xLeft, yBot);
                    g.DrawLine(arrowPen, xLeft, yBot, xLeft + 5 * u, yBot - 4 * u);
                    g.DrawLine(arrowPen, xLeft, yBot, xLeft + 5 * u, yBot + 4 * u);
                }
            }

            // Double metallic slot border
            using (var outerPen = new Pen(WowPalette.BorderOuter, 1))
            using (var goldPen = new Pen(hovered ? WowPalette.GoldBright : WowPalette.BorderGold, Math.Max(1.4f, 1.8f * u)))
            {
                g.DrawRectangle(outerPen, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
                g.DrawRectangle(goldPen, rect.X + 1, rect.Y + 1, rect.Width - 3, rect.Height - 3);
            }
        }
    }
}
