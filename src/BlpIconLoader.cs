using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WowAddonCleanerSuite
{
    public static class BlpDecoder
    {
        public static Bitmap DecodeBlpFile(string path, int targetSize)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            try
            {
                byte[] data = File.ReadAllBytes(path);
                return DecodeBlpBytes(data, targetSize);
            }
            catch
            {
                return null;
            }
        }

        public static Bitmap DecodeBlpBytes(byte[] data, int targetSize)
        {
            if (data == null || data.Length < 148) return null;
            if (data[0] != (byte)'B' || data[1] != (byte)'L' || data[2] != (byte)'P' || data[3] != (byte)'2')
            {
                return null;
            }

            uint version = ReadU32(data, 4);
            if (version != 1) return null;

            byte compression = data[8];
            byte alphaDepth = data[9];
            byte alphaEncoding = data[10];
            int baseW = unchecked((int)ReadU32(data, 12));
            int baseH = unchecked((int)ReadU32(data, 16));
            if (baseW <= 0 || baseH <= 0 || baseW > 2048 || baseH > 2048) return null;

            // Choose smallest mip >= targetSize (faster decode on 256x256 HD icons)
            int chosenMip = 0;
            int chosenW = baseW;
            int chosenH = baseH;
            int desired = Math.Max(16, targetSize);

            for (int m = 0; m < 16; m++)
            {
                uint off = ReadU32(data, 20 + m * 4);
                uint sz = ReadU32(data, 84 + m * 4);
                if (off == 0 || sz == 0 || (long)off + (long)sz > data.Length) break;

                int mw = Math.Max(1, baseW >> m);
                int mh = Math.Max(1, baseH >> m);
                chosenMip = m;
                chosenW = mw;
                chosenH = mh;
                if (mw <= desired && mh <= desired) break;
            }

            int mipOffset = unchecked((int)ReadU32(data, 20 + chosenMip * 4));
            int mipSize = unchecked((int)ReadU32(data, 84 + chosenMip * 4));
            if (mipOffset <= 0 || mipSize <= 0 || mipOffset + mipSize > data.Length) return null;

            byte[] bgra = new byte[chosenW * chosenH * 4];

            if (compression == 2)
            {
                if (alphaEncoding == 0)
                {
                    DecodeDxt1(data, mipOffset, mipSize, chosenW, chosenH, alphaDepth > 0, bgra);
                }
                else if (alphaEncoding == 1)
                {
                    DecodeDxt3(data, mipOffset, mipSize, chosenW, chosenH, bgra);
                }
                else if (alphaEncoding == 7)
                {
                    DecodeDxt5(data, mipOffset, mipSize, chosenW, chosenH, bgra);
                }
                else
                {
                    return null;
                }
            }
            else if (compression == 1)
            {
                DecodePaletted(data, mipOffset, mipSize, chosenW, chosenH, alphaDepth, bgra);
            }
            else if (compression == 3)
            {
                int needed = chosenW * chosenH * 4;
                if (mipSize < needed) return null;
                Buffer.BlockCopy(data, mipOffset, bgra, 0, needed);
            }
            else
            {
                return null;
            }

            var bmp = new Bitmap(chosenW, chosenH, PixelFormat.Format32bppArgb);
            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, chosenW, chosenH), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                Marshal.Copy(bgra, 0, bd.Scan0, bgra.Length);
            }
            finally
            {
                bmp.UnlockBits(bd);
            }

            if (targetSize > 0 && (chosenW != targetSize || chosenH != targetSize))
            {
                var scaled = new Bitmap(targetSize, targetSize, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(scaled))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(bmp, new Rectangle(0, 0, targetSize, targetSize));
                }
                bmp.Dispose();
                return scaled;
            }

            return bmp;
        }

        private static void DecodeDxt1(byte[] src, int off, int len, int w, int h, bool hasAlpha, byte[] dst)
        {
            int bxCount = Math.Max(1, (w + 3) / 4);
            int byCount = Math.Max(1, (h + 3) / 4);
            int pos = off;
            byte[] pr = new byte[4];
            byte[] pg = new byte[4];
            byte[] pb = new byte[4];
            byte[] pa = new byte[4];

            for (int by = 0; by < byCount; by++)
            {
                for (int bx = 0; bx < bxCount; bx++)
                {
                    if (pos + 8 > off + len) return;
                    ushort c0 = (ushort)(src[pos] | (src[pos + 1] << 8));
                    ushort c1 = (ushort)(src[pos + 2] | (src[pos + 3] << 8));
                    uint bits = ReadU32(src, pos + 4);
                    pos += 8;

                    UnpackRgb565(c0, out pr[0], out pg[0], out pb[0]);
                    UnpackRgb565(c1, out pr[1], out pg[1], out pb[1]);
                    pa[0] = 255; pa[1] = 255; pa[2] = 255;

                    if (c0 > c1)
                    {
                        pr[2] = (byte)((2 * pr[0] + pr[1] + 1) / 3);
                        pg[2] = (byte)((2 * pg[0] + pg[1] + 1) / 3);
                        pb[2] = (byte)((2 * pb[0] + pb[1] + 1) / 3);
                        pr[3] = (byte)((pr[0] + 2 * pr[1] + 1) / 3);
                        pg[3] = (byte)((pg[0] + 2 * pg[1] + 1) / 3);
                        pb[3] = (byte)((pb[0] + 2 * pb[1] + 1) / 3);
                        pa[3] = 255;
                    }
                    else
                    {
                        pr[2] = (byte)((pr[0] + pr[1]) >> 1);
                        pg[2] = (byte)((pg[0] + pg[1]) >> 1);
                        pb[2] = (byte)((pb[0] + pb[1]) >> 1);
                        pr[3] = 0; pg[3] = 0; pb[3] = 0;
                        pa[3] = (byte)(hasAlpha ? 0 : 255);
                    }

                    for (int py = 0; py < 4; py++)
                    {
                        int iy = by * 4 + py;
                        if (iy >= h) continue;
                        for (int px = 0; px < 4; px++)
                        {
                            int ix = bx * 4 + px;
                            if (ix >= w) continue;
                            int code = (int)((bits >> (2 * (py * 4 + px))) & 3u);
                            int d = (iy * w + ix) * 4;
                            dst[d] = pb[code];
                            dst[d + 1] = pg[code];
                            dst[d + 2] = pr[code];
                            dst[d + 3] = pa[code];
                        }
                    }
                }
            }
        }

        private static void DecodeDxt3(byte[] src, int off, int len, int w, int h, byte[] dst)
        {
            int bxCount = Math.Max(1, (w + 3) / 4);
            int byCount = Math.Max(1, (h + 3) / 4);
            int pos = off;
            byte[] pr = new byte[4];
            byte[] pg = new byte[4];
            byte[] pb = new byte[4];

            for (int by = 0; by < byCount; by++)
            {
                for (int bx = 0; bx < bxCount; bx++)
                {
                    if (pos + 16 > off + len) return;
                    int alphaPos = pos;
                    int colorPos = pos + 8;
                    pos += 16;

                    ushort c0 = (ushort)(src[colorPos] | (src[colorPos + 1] << 8));
                    ushort c1 = (ushort)(src[colorPos + 2] | (src[colorPos + 3] << 8));
                    uint bits = ReadU32(src, colorPos + 4);

                    UnpackRgb565(c0, out pr[0], out pg[0], out pb[0]);
                    UnpackRgb565(c1, out pr[1], out pg[1], out pb[1]);
                    pr[2] = (byte)((2 * pr[0] + pr[1] + 1) / 3);
                    pg[2] = (byte)((2 * pg[0] + pg[1] + 1) / 3);
                    pb[2] = (byte)((2 * pb[0] + pb[1] + 1) / 3);
                    pr[3] = (byte)((pr[0] + 2 * pr[1] + 1) / 3);
                    pg[3] = (byte)((pg[0] + 2 * pg[1] + 1) / 3);
                    pb[3] = (byte)((pb[0] + 2 * pb[1] + 1) / 3);

                    for (int py = 0; py < 4; py++)
                    {
                        int iy = by * 4 + py;
                        if (iy >= h) continue;
                        ushort aRow = (ushort)(src[alphaPos + py * 2] | (src[alphaPos + py * 2 + 1] << 8));
                        for (int px = 0; px < 4; px++)
                        {
                            int ix = bx * 4 + px;
                            if (ix >= w) continue;
                            int code = (int)((bits >> (2 * (py * 4 + px))) & 3u);
                            int aNibble = (aRow >> (px * 4)) & 0xF;
                            int d = (iy * w + ix) * 4;
                            dst[d] = pb[code];
                            dst[d + 1] = pg[code];
                            dst[d + 2] = pr[code];
                            dst[d + 3] = (byte)(aNibble * 17);
                        }
                    }
                }
            }
        }

        private static void DecodeDxt5(byte[] src, int off, int len, int w, int h, byte[] dst)
        {
            int bxCount = Math.Max(1, (w + 3) / 4);
            int byCount = Math.Max(1, (h + 3) / 4);
            int pos = off;
            byte[] pr = new byte[4];
            byte[] pg = new byte[4];
            byte[] pb = new byte[4];
            byte[] pa = new byte[8];

            for (int by = 0; by < byCount; by++)
            {
                for (int bx = 0; bx < bxCount; bx++)
                {
                    if (pos + 16 > off + len) return;
                    byte a0 = src[pos];
                    byte a1 = src[pos + 1];
                    ulong aBits = 0UL;
                    for (int k = 0; k < 6; k++)
                    {
                        aBits |= ((ulong)src[pos + 2 + k]) << (8 * k);
                    }
                    pa[0] = a0; pa[1] = a1;
                    if (a0 > a1)
                    {
                        for (int i = 1; i <= 6; i++) pa[1 + i] = (byte)(((7 - i) * a0 + i * a1) / 7);
                    }
                    else
                    {
                        for (int i = 1; i <= 4; i++) pa[1 + i] = (byte)(((5 - i) * a0 + i * a1) / 5);
                        pa[6] = 0; pa[7] = 255;
                    }

                    int colorPos = pos + 8;
                    pos += 16;

                    ushort c0 = (ushort)(src[colorPos] | (src[colorPos + 1] << 8));
                    ushort c1 = (ushort)(src[colorPos + 2] | (src[colorPos + 3] << 8));
                    uint bits = ReadU32(src, colorPos + 4);

                    UnpackRgb565(c0, out pr[0], out pg[0], out pb[0]);
                    UnpackRgb565(c1, out pr[1], out pg[1], out pb[1]);
                    pr[2] = (byte)((2 * pr[0] + pr[1] + 1) / 3);
                    pg[2] = (byte)((2 * pg[0] + pg[1] + 1) / 3);
                    pb[2] = (byte)((2 * pb[0] + pb[1] + 1) / 3);
                    pr[3] = (byte)((pr[0] + 2 * pr[1] + 1) / 3);
                    pg[3] = (byte)((pg[0] + 2 * pg[1] + 1) / 3);
                    pb[3] = (byte)((pb[0] + 2 * pb[1] + 1) / 3);

                    for (int py = 0; py < 4; py++)
                    {
                        int iy = by * 4 + py;
                        if (iy >= h) continue;
                        for (int px = 0; px < 4; px++)
                        {
                            int ix = bx * 4 + px;
                            if (ix >= w) continue;
                            int pixIdx = py * 4 + px;
                            int cCode = (int)((bits >> (2 * pixIdx)) & 3u);
                            int aCode = (int)((aBits >> (3 * pixIdx)) & 7UL);
                            int d = (iy * w + ix) * 4;
                            dst[d] = pb[cCode];
                            dst[d + 1] = pg[cCode];
                            dst[d + 2] = pr[cCode];
                            dst[d + 3] = pa[aCode];
                        }
                    }
                }
            }
        }

        private static void DecodePaletted(byte[] src, int off, int len, int w, int h, byte alphaDepth, byte[] dst)
        {
            if (src.Length < 148 + 1024) return;
            int pixCount = w * h;
            if (off + pixCount > src.Length) return;

            int alphaOff = off + pixCount;
            for (int i = 0; i < pixCount; i++)
            {
                int palIdx = src[off + i];
                int pOff = 148 + palIdx * 4;
                byte b = src[pOff];
                byte g = src[pOff + 1];
                byte r = src[pOff + 2];
                byte a = 255;

                if (alphaDepth == 8 && alphaOff + i < off + len)
                {
                    a = src[alphaOff + i];
                }
                else if (alphaDepth == 4 && alphaOff + (i / 2) < off + len)
                {
                    byte ab = src[alphaOff + (i / 2)];
                    a = (byte)(((i % 2 == 0) ? (ab & 0xF) : ((ab >> 4) & 0xF)) * 17);
                }
                else if (alphaDepth == 1 && alphaOff + (i / 8) < off + len)
                {
                    byte ab = src[alphaOff + (i / 8)];
                    a = (byte)(((ab & (1 << (i % 8))) != 0) ? 255 : 0);
                }

                int d = i * 4;
                dst[d] = b; dst[d + 1] = g; dst[d + 2] = r; dst[d + 3] = a;
            }
        }

        private static void UnpackRgb565(ushort c, out byte r, out byte g, out byte b)
        {
            int r5 = (c >> 11) & 0x1F;
            int g6 = (c >> 5) & 0x3F;
            int b5 = c & 0x1F;
            r = (byte)((r5 << 3) | (r5 >> 2));
            g = (byte)((g6 << 2) | (g6 >> 4));
            b = (byte)((b5 << 3) | (b5 >> 2));
        }

        private static uint ReadU32(byte[] d, int off)
        {
            return (uint)d[off] | ((uint)d[off + 1] << 8) | ((uint)d[off + 2] << 16) | ((uint)d[off + 3] << 24);
        }
    }

    public static class WowIconCache
    {
        private static readonly Dictionary<string, Bitmap> Cache = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        private static readonly object Sync = new object();

        public static Bitmap GetIcon(string wowDir, string iconName, Color fallbackColor, string fallbackLabel, int size)
        {
            string key = string.Format("{0}|{1}|{2}", (iconName ?? string.Empty).ToLowerInvariant(), fallbackColor.ToArgb(), size);
            lock (Sync)
            {
                Bitmap cached;
                if (Cache.TryGetValue(key, out cached))
                {
                    return cached;
                }
            }

            Bitmap bmp = null;
            if (!string.IsNullOrEmpty(wowDir) && !string.IsNullOrEmpty(iconName))
            {
                string blpPath = Path.Combine(Path.Combine(Path.Combine(wowDir, "Interface"), "Icons"), iconName + ".blp");
                if (File.Exists(blpPath))
                {
                    bmp = BlpDecoder.DecodeBlpFile(blpPath, size);
                }
            }

            if (bmp == null)
            {
                bmp = CreateFallbackIcon(fallbackColor, fallbackLabel, size);
            }

            lock (Sync)
            {
                Bitmap existing;
                if (Cache.TryGetValue(key, out existing))
                {
                    bmp.Dispose();
                    return existing;
                }
                Cache[key] = bmp;
                return bmp;
            }
        }

        private static Bitmap CreateFallbackIcon(Color baseCol, string label, int size)
        {
            int sz = Math.Max(16, size);
            var bmp = new Bitmap(sz, sz, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                var rect = new Rectangle(0, 0, sz, sz);
                using (var br = new LinearGradientBrush(rect, ControlPaint.Light(baseCol, 0.25f), ControlPaint.Dark(baseCol, 0.35f), LinearGradientMode.ForwardDiagonal))
                {
                    g.FillRectangle(br, rect);
                }
                string glyph = string.IsNullOrEmpty(label) ? "?" : (label.Length > 2 ? label.Substring(0, 2) : label);
                using (var f = new Font("Georgia", Math.Max(8f, sz * 0.34f), FontStyle.Bold))
                using (var shBr = new SolidBrush(Color.FromArgb(180, 0, 0, 0)))
                using (var fgBr = new SolidBrush(Color.White))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString(glyph, f, shBr, new RectangleF(1, 1, sz, sz), sf);
                    g.DrawString(glyph, f, fgBr, new RectangleF(0, 0, sz, sz), sf);
                }
            }
            return bmp;
        }

        public static void ClearAndDispose()
        {
            lock (Sync)
            {
                foreach (Bitmap bmp in Cache.Values)
                {
                    try { if (bmp != null) bmp.Dispose(); } catch { }
                }
                Cache.Clear();
            }
        }
    }

    public static class SpellbookRenderer
    {
        public static void DrawSpellbookTile(
            Graphics g,
            Rectangle bounds,
            Image icon,
            string spellName,
            bool hovered,
            bool selected,
            float dpi)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            // Warm WoW spellbook parchment surface
            Color pTop = selected ? Color.FromArgb(228, 198, 146) : (hovered ? Color.FromArgb(216, 184, 134) : Color.FromArgb(196, 162, 114));
            Color pBot = selected ? Color.FromArgb(204, 170, 116) : (hovered ? Color.FromArgb(192, 156, 108) : Color.FromArgb(172, 136, 90));
            using (var pBr = new LinearGradientBrush(bounds, pTop, pBot, LinearGradientMode.Vertical))
            {
                g.FillRectangle(pBr, bounds);
            }

            // Subtle parchment border divider
            using (var divPen = new Pen(selected ? Color.FromArgb(214, 152, 54) : Color.FromArgb(128, 94, 54), selected ? 2 : 1))
            {
                g.DrawLine(divPen, bounds.Left, bounds.Bottom - 1, bounds.Right, bounds.Bottom - 1);
                if (selected)
                {
                    g.DrawRectangle(divPen, bounds.X + 1, bounds.Y + 1, bounds.Width - 3, bounds.Height - 3);
                }
            }

            int iconSz = Math.Max(28, (int)Math.Round(38 * dpi));
            int padLeft = (int)Math.Round(16 * dpi);
            int iconX = bounds.X + padLeft;
            int iconY = bounds.Y + (bounds.Height - iconSz) / 2;
            var iconRect = new Rectangle(iconX, iconY, iconSz, iconSz);

            DrawOctagonalSpellSlot(g, iconRect, icon, hovered || selected, dpi);

            int textX = iconRect.Right + (int)Math.Round(14 * dpi);
            int textW = Math.Max(40, bounds.Right - textX - (int)Math.Round(10 * dpi));
            var textRect = new RectangleF(textX, bounds.Y + 2, textW, bounds.Height - 4);

            // Strictly spell title ONLY (no "Уровень N" line per user request!)
            Color inkColor = selected ? Color.FromArgb(30, 14, 4) : Color.FromArgb(46, 26, 12);
            using (var font = new Font("Georgia", 9.6f, FontStyle.Bold))
            using (var inkBr = new SolidBrush(inkColor))
            {
                var sf = new StringFormat
                {
                    Alignment = StringAlignment.Near,
                    LineAlignment = StringAlignment.Center,
                    Trimming = StringTrimming.EllipsisWord
                };
                g.DrawString(spellName ?? string.Empty, font, inkBr, textRect, sf);
            }
        }

        public static void DrawOctagonalSpellSlot(Graphics g, Rectangle iconRect, Image icon, bool highlight, float dpi)
        {
            int cham = Math.Max(3, (int)Math.Round(5 * dpi));
            int x = iconRect.X;
            int y = iconRect.Y;
            int r = iconRect.Right;
            int b = iconRect.Bottom;

            Point[] octagon = new Point[]
            {
                new Point(x + cham, y),
                new Point(r - cham, y),
                new Point(r, y + cham),
                new Point(r, b - cham),
                new Point(r - cham, b),
                new Point(x + cham, b),
                new Point(x, b - cham),
                new Point(x, y + cham)
            };

            // Bronze filigree leaf/curl accents (top-left curl & bottom-left leaves like WoW Dragonflight/Forever spellbook frame)
            int leaf = Math.Max(4, (int)Math.Round(7 * dpi));
            using (var leafFill = new SolidBrush(Color.FromArgb(146, 108, 70)))
            using (var leafRim = new Pen(Color.FromArgb(62, 40, 22), Math.Max(1f, 1.2f * dpi)))
            {
                // Top-left curl
                var curlRect = new Rectangle(x - (int)(4 * dpi), y - (int)(2 * dpi), leaf, leaf);
                g.FillEllipse(leafFill, curlRect);
                g.DrawEllipse(leafRim, curlRect);

                // Bottom-left leaf pair
                Point[] l1 = new Point[]
                {
                    new Point(x - (int)(6 * dpi), b - (int)(11 * dpi)),
                    new Point(x + (int)(1 * dpi), b - (int)(4 * dpi)),
                    new Point(x + (int)(2 * dpi), b + (int)(1 * dpi)),
                    new Point(x - (int)(5 * dpi), b - (int)(2 * dpi))
                };
                Point[] l2 = new Point[]
                {
                    new Point(x - (int)(1 * dpi), b + (int)(3 * dpi)),
                    new Point(x + (int)(9 * dpi), b - (int)(1 * dpi)),
                    new Point(x + (int)(6 * dpi), b + (int)(4 * dpi))
                };
                g.FillPolygon(leafFill, l1);
                g.DrawPolygon(leafRim, l1);
                g.FillPolygon(leafFill, l2);
                g.DrawPolygon(leafRim, l2);
            }

            // Dark backing & clipped icon
            using (var path = new GraphicsPath())
            {
                path.AddPolygon(octagon);
                using (var darkBr = new SolidBrush(Color.FromArgb(18, 14, 10)))
                {
                    g.FillPath(darkBr, path);
                }

                if (icon != null)
                {
                    GraphicsState state = g.Save();
                    g.SetClip(path);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(icon, iconRect);
                    g.Restore(state);
                }

                // Inner dark bevel + outer metallic bronze/gold octagonal bezel
                using (var innerPen = new Pen(Color.FromArgb(24, 16, 10), Math.Max(1.6f, 2.2f * dpi)))
                using (var outerPen = new Pen(highlight ? WowPalette.GoldBright : Color.FromArgb(128, 92, 56), Math.Max(1.4f, 1.8f * dpi)))
                {
                    g.DrawPolygon(innerPen, octagon);
                    g.DrawPolygon(outerPen, octagon);
                }
            }
        }
    }
}
