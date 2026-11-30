using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace GifShot;

internal sealed class RecordingToolbar : Form
{
    private readonly Label time;
    private readonly Stopwatch elapsed = new();
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 200 };
    internal event Action? StopRequested;
    internal event Action? CancelRequested;

    internal RecordingToolbar(CaptureRegion region)
    {
        Text = "GifShot — запись";
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Size = new Size(404, 50);
        BackColor = Color.FromArgb(20, 34, 36);
        ShowInTaskbar = false;
        TopMost = true;
        Font = new Font("Segoe UI", 10);
        var screen = Screen.FromRectangle(new Rectangle(region.X, region.Y, region.Width, region.Height)).WorkingArea;
        var y = region.Y + region.Height + 8;
        if (y + Height > screen.Bottom) y = Math.Max(screen.Top, region.Y - Height - 8);
        Location = new Point(Math.Clamp(region.X, screen.Left, Math.Max(screen.Left, screen.Right - Width)), y);
        time = new Label { Text = "Подготовка…", ForeColor = Color.White, Location = new Point(16, 15), AutoSize = true };
        var stop = MakeButton("Остановить", 164, 126);
        var cancel = MakeButton("Отмена", 298, 94);
        stop.BackColor = Color.FromArgb(193, 246, 221);
        stop.ForeColor = Color.FromArgb(20, 34, 36);
        stop.Click += (_, _) => StopRequested?.Invoke();
        cancel.Click += (_, _) => CancelRequested?.Invoke();
        Controls.AddRange(new Control[] { time, stop, cancel });
        timer.Tick += (_, _) => time.Text = "● REC  " + elapsed.Elapsed.ToString(@"mm\:ss") + " / 01:00";
        Shown += (_, _) => Native.ExcludeFromCapture(this);
        KeyPreview = true;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) CancelRequested?.Invoke(); };
    }

    internal void BeginTiming() { elapsed.Start(); timer.Start(); }

    private static Button MakeButton(string text, int x, int width) => new()
    {
        Text = text, Location = new Point(x, 8), Size = new Size(width, 34),
        FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(36, 53, 56), ForeColor = Color.White,
        Cursor = Cursors.Hand, TabStop = true
    };

    protected override void Dispose(bool disposing)
    {
        if (disposing) timer.Dispose();
        base.Dispose(disposing);
    }
}
