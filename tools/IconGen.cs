// Draws the app icon in the logo style: near-black tile, thin grey ring with a dot grid,
// heavy white "K" with a rectangular full stop. Writes a multi-size .ico (and a 512 px PNG if asked).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;

static class IconGen {
    static string Heavy() {
        using (var fonts = new InstalledFontCollection()) {
            var have = new HashSet<string>(fonts.Families.Select(f => f.Name), StringComparer.OrdinalIgnoreCase);
            return new[] { "Gotham Black", "Montserrat Black", "Segoe UI Black", "Arial Black" }.FirstOrDefault(have.Contains) ?? "Arial";
        }
    }

    static Bitmap Draw(int n) {
        var bmp = new Bitmap(n, n, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp)) {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.Clear(Color.Transparent);
            float k = n / 256f;
            bool small = n <= 32;
            // tile
            using (var path = new GraphicsPath()) {
                float r = (small ? 40 : 52) * k, d = 2 * r, s = n;
                path.AddArc(0, 0, d, d, 180, 90); path.AddArc(s - d, 0, d, d, 270, 90);
                path.AddArc(s - d, s - d, d, d, 0, 90); path.AddArc(0, s - d, d, d, 90, 90); path.CloseFigure();
                using (var b = new SolidBrush(Color.FromArgb(11, 11, 13))) g.FillPath(b, path);
            }
            // ring + dot grid fading to the rim (only where it is visible)
            float cx = 128 * k, cy = 128 * k, R = 100 * k;
            if (!small) {
                float step = 13 * k;
                for (float y = cy - R + step / 2; y < cy + R; y += step)
                    for (float x = cx - R + step / 2; x < cx + R; x += step) {
                        double dd = Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / R;
                        if (dd > 0.92) continue;
                        using (var b = new SolidBrush(Color.FromArgb((int)(60 * (1 - dd * dd)), 255, 255, 255)))
                            g.FillEllipse(b, x - 1.3f * k, y - 1.3f * k, 2.6f * k, 2.6f * k);
                    }
            }
            using (var p = new Pen(Color.FromArgb(small ? 70 : 58, small ? 70 : 58, small ? 78 : 66), Math.Max(1f, 3.2f * k)))
                g.DrawEllipse(p, cx - R, cy - R, 2 * R, 2 * R);

            // "K" + rectangular full stop, centred as a pair
            float px = (small ? 168 : 118) * k;
            using (var f = new Font(Heavy(), px, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var path = new GraphicsPath()) {
                path.AddString("K", f.FontFamily, (int)f.Style, px, new PointF(0, 0), StringFormat.GenericTypographic);
                var b = path.GetBounds();
                float dotW = 0.27f * px, dotH = 0.155f * px, gap = 0.07f * px;
                float total = b.Width + gap + dotW;
                float dx = cx - total / 2 - b.X, dy = cy - b.Height / 2 - b.Y;
                using (var m = new Matrix()) { m.Translate(dx, dy); path.Transform(m); }
                g.FillPath(Brushes.White, path);
                var nb = path.GetBounds();
                g.FillRectangle(Brushes.White, nb.Right + gap, nb.Bottom - dotH, dotW, dotH);
            }
        }
        return bmp;
    }

    static byte[] Png(int n) {
        using (var bmp = Draw(n)) using (var ms = new MemoryStream()) { bmp.Save(ms, ImageFormat.Png); return ms.ToArray(); }
    }

    static int Main(string[] args) {
        int[] sizes = { 256, 64, 48, 32, 24, 16 };
        var images = sizes.Select(Png).ToList();
        using (var w = new BinaryWriter(File.Create(args[0]))) {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++) {
                w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i])); w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                w.Write((byte)0); w.Write((byte)0); w.Write((short)1); w.Write((short)32);
                w.Write(images[i].Length); w.Write(offset); offset += images[i].Length;
            }
            foreach (var img in images) w.Write(img);
        }
        if (args.Length > 1) File.WriteAllBytes(args[1], Png(512));
        return 0;
    }
}
