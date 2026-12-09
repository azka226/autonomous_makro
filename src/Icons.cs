// Button icons, drawn in code with simple shapes: no image files, so the exe stays tiny and icons stay sharp at any DPI.
// Every icon is designed on a 32x32 grid and scaled to the requested size.
using System.Drawing;
using System.Drawing.Drawing2D;

static class Icons
{
    public static Bitmap Make(string name, int size)
    {
        Bitmap b = new Bitmap(size, size);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(size / 32f, size / 32f);
            Draw(g, name);
        }
        return b;
    }

    static void Draw(Graphics g, string name)
    {
        switch (name)
        {
            case "open":   // folder
                Fill(g, Color.FromArgb(214, 150, 30), P(3, 7, 12, 7, 15, 10, 28, 10, 28, 26, 3, 26));
                Fill(g, Color.FromArgb(248, 196, 64), P(3, 26, 7, 14, 31, 14, 27, 26));
                break;
            case "save":   // floppy disk
                Fill(g, Color.FromArgb(52, 101, 164), P(4, 4, 25, 4, 28, 7, 28, 28, 4, 28));
                Fill(g, Color.White, P(9, 4, 23, 4, 23, 12, 9, 12));
                Fill(g, Color.FromArgb(52, 101, 164), P(18, 5, 21, 5, 21, 11, 18, 11));
                Fill(g, Color.FromArgb(230, 236, 245), P(8, 17, 24, 17, 24, 28, 8, 28));
                break;
            case "rec":    // red dot
                using (Brush br = new SolidBrush(Color.FromArgb(220, 40, 40))) g.FillEllipse(br, 5, 5, 22, 22);
                using (Brush br = new SolidBrush(Color.FromArgb(110, 255, 255, 255))) g.FillEllipse(br, 10, 9, 8, 6);
                break;
            case "stop":   // square
                Fill(g, Color.FromArgb(200, 40, 40), P(7, 7, 25, 7, 25, 25, 7, 25));
                break;
            case "play":   // triangle
                Fill(g, Color.FromArgb(40, 160, 70), P(9, 5, 27, 16, 9, 27));
                break;
            case "edit":   // pencil
                GraphicsState st = g.Save();
                g.TranslateTransform(16, 16);
                g.RotateTransform(45);
                Fill(g, Color.FromArgb(240, 160, 40), P(-4, -10, 4, -10, 4, 8, -4, 8));
                Fill(g, Color.FromArgb(235, 205, 160), P(-4, 8, 4, 8, 0, 15));
                Fill(g, Color.FromArgb(60, 60, 60), P(-1.3f, 13, 1.3f, 13, 0, 15));
                Fill(g, Color.FromArgb(230, 120, 140), P(-4, -15, 4, -15, 4, -10, -4, -10));
                g.Restore(st);
                break;
            case "speed":  // gauge
                using (Pen p = new Pen(Color.FromArgb(90, 90, 90), 3)) g.DrawArc(p, 4, 8, 24, 24, 180, 180);
                using (Pen p = new Pen(Color.FromArgb(220, 40, 40), 2.5f)) g.DrawLine(p, 16, 20, 24, 11);
                using (Brush br = new SolidBrush(Color.FromArgb(60, 60, 60))) g.FillEllipse(br, 13, 17, 6, 6);
                break;
            case "loop":   // circular arrow
                using (Pen p = new Pen(Color.FromArgb(52, 101, 164), 3))
                {
                    p.CustomEndCap = new AdjustableArrowCap(3, 3);
                    g.DrawArc(p, 6, 6, 20, 20, 40, 290);
                }
                break;
            case "prefs":  // gear
                using (Pen p = new Pen(Color.FromArgb(100, 100, 100), 4))
                    for (int i = 0; i < 8; i++)
                    {
                        double a = i * System.Math.PI / 4;
                        g.DrawLine(p, 16, 16, 16 + 13 * (float)System.Math.Cos(a), 16 + 13 * (float)System.Math.Sin(a));
                    }
                using (Brush br = new SolidBrush(Color.FromArgb(100, 100, 100))) g.FillEllipse(br, 6, 6, 20, 20);
                g.CompositingMode = CompositingMode.SourceCopy;
                using (Brush br = new SolidBrush(Color.Transparent)) g.FillEllipse(br, 12, 12, 8, 8);
                g.CompositingMode = CompositingMode.SourceOver;
                break;
        }
    }

    static void Fill(Graphics g, Color c, PointF[] pts)
    {
        using (Brush br = new SolidBrush(c)) g.FillPolygon(br, pts);
    }

    static PointF[] P(params float[] xy)
    {
        PointF[] pts = new PointF[xy.Length / 2];
        for (int i = 0; i < pts.Length; i++) pts[i] = new PointF(xy[2 * i], xy[2 * i + 1]);
        return pts;
    }
}
