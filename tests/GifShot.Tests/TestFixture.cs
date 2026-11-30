using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal sealed class TestFixture : Form
{
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 40 };
    private int frame;

    private TestFixture()
    {
        Text = "GifShot — тестовая анимация";
        Size = new Size(1000, 700);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(23, 46, 43);
        DoubleBuffered = true;
        timer.Tick += (_, _) => { if (frame == 0) { Hide(); Show(); Activate(); } frame++; Invalidate(); };
        timer.Start();
    }

    internal static void Run()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.Run(new TestFixture());
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var title = new Font("Segoe UI", 32, FontStyle.Bold);
        using var caption = new Font("Segoe UI", 18);
        using var mint = new SolidBrush(Color.FromArgb(196, 238, 201));
        e.Graphics.DrawString("GIFSHOT / В ДВИЖЕНИИ", title, mint, 55, 60);
        e.Graphics.DrawString("Выдели прямоугольник ниже и запиши анимацию", caption, Brushes.White, 55, 125);
        using var line = new Pen(Color.FromArgb(90, 140, 115), 2);
        e.Graphics.DrawRectangle(line, 55, 200, 860, 350);
        var x = 95 + (int)((Math.Sin(frame * 0.05) + 1) * 325);
        e.Graphics.FillEllipse(mint, x, 310, 110, 110);
        e.Graphics.DrawString($"Кадр {frame:00000}", caption, Brushes.White, 75, 475);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) timer.Dispose();
        base.Dispose(disposing);
    }
}
