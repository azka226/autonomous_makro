// A red crosshair that flashes at a screen point for a moment ("Show" in the step editor).
// It never takes focus and mouse clicks pass straight through it.
using System;
using System.Drawing;
using System.Windows.Forms;

class Crosshair : Form
{
    const int Size_ = 80;   // window size in pixels (the cross is drawn in the middle)

    public static void Flash(int x, int y, int milliseconds)
    {
        Crosshair c = new Crosshair();
        c.Location = new Point(x - Size_ / 2, y - Size_ / 2);
        c.Show();
        Timer t = new Timer();
        t.Interval = milliseconds;
        t.Tick += (s, e) => { t.Stop(); t.Dispose(); c.Close(); };
        t.Start();
    }

    Crosshair()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        Size = new Size(Size_, Size_);
        BackColor = Color.Magenta;
        TransparencyKey = Color.Magenta;   // everything magenta is see-through
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= 0x08000000   // WS_EX_NOACTIVATE: never takes focus
                        | 0x00000080   // WS_EX_TOOLWINDOW: not in Alt+Tab
                        | 0x00000020   // WS_EX_TRANSPARENT: clicks go through
                        | 0x00080000;  // WS_EX_LAYERED
            return cp;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        int c = Size_ / 2;
        using (Pen white = new Pen(Color.White, 5))
        using (Pen red = new Pen(Color.Red, 2))
        {
            foreach (Pen p in new Pen[] { white, red })   // white outline so it shows on dark and light backgrounds
            {
                g.DrawEllipse(p, c - 14, c - 14, 28, 28);
                g.DrawLine(p, c, 2, c, c - 5);
                g.DrawLine(p, c, c + 5, c, Size_ - 3);
                g.DrawLine(p, 2, c, c - 5, c);
                g.DrawLine(p, c + 5, c, Size_ - 3, c);
            }
        }
    }
}
