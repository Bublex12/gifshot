using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GifShot;

internal sealed class SelectionOverlay : Form
{
    private readonly Rectangle desktop = SystemInformation.VirtualScreen;
    private readonly Bitmap snapshot;
    private Point anchor;
    private Rectangle selection;
    private bool dragging;
    internal CaptureRegion? Selected { get; private set; }

    internal SelectionOverlay()
    {
        Text = "GifShot — выделение области";
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = desktop;
        TopMost = true;
        ShowInTaskbar = false;
        DoubleBuffered = true;
        KeyPreview = true;
        Cursor = Cursors.Cross;
        snapshot = new Bitmap(desktop.Width, desktop.Height);
        using var graphics = Graphics.FromImage(snapshot);
        graphics.CopyFromScreen(desktop.Location, Point.Empty, desktop.Size);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Native.SetWindowPos(Handle, new IntPtr(-1), desktop.X, desktop.Y, desktop.Width, desktop.Height, 0x0040);
        Activate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        graphics.DrawImageUnscaled(snapshot, 0, 0);
        using var shade = new SolidBrush(Color.FromArgb(155, 10, 21, 24));
        graphics.FillRectangle(shade, ClientRectangle);
        if (selection.Width > 0 && selection.Height > 0)
        {
            graphics.DrawImage(snapshot, selection, selection, GraphicsUnit.Pixel);
            using var pen = new Pen(Color.FromArgb(69, 224, 166), 2);
            graphics.DrawRectangle(pen, selection);
            var label = $"{selection.Width} × {selection.Height} px";
            var labelRect = new Rectangle(selection.Left, Math.Max(0, selection.Top - 32), 170, 28);
            graphics.FillRectangle(Brushes.Black, labelRect);
            TextRenderer.DrawText(graphics, label, Font, labelRect, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        var monitor = Screen.FromPoint(System.Windows.Forms.Cursor.Position).Bounds;
        var hint = new Rectangle(monitor.Left - desktop.Left + 30, monitor.Top - desktop.Top + 28, monitor.Width - 60, 76);
        using var hintBrush = new SolidBrush(Color.FromArgb(240, 19, 31, 34));
        graphics.FillRectangle(hintBrush, hint);
        using var titleFont = new Font("Segoe UI", 14, FontStyle.Bold);
        TextRenderer.DrawText(graphics, "Выделите область для GIF", titleFont, new Rectangle(hint.X, hint.Y + 10, hint.Width, 28), Color.White, TextFormatFlags.HorizontalCenter);
        TextRenderer.DrawText(graphics, "Отпустите мышь, чтобы начать  ·  Enter — весь монитор  ·  Esc — отмена", Font,
            new Rectangle(hint.X, hint.Y + 43, hint.Width, 24), Color.FromArgb(190, 210, 210), TextFormatFlags.HorizontalCenter);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right) { Close(); return; }
        if (e.Button != MouseButtons.Left) return;
        anchor = e.Location;
        dragging = true;
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!dragging) return;
        var x = Math.Clamp(e.X, 0, desktop.Width);
        var y = Math.Clamp(e.Y, 0, desktop.Height);
        selection = Rectangle.FromLTRB(Math.Min(anchor.X, x), Math.Min(anchor.Y, y), Math.Max(anchor.X, x), Math.Max(anchor.Y, y));
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || !dragging) return;
        dragging = false;
        Capture = false;
        if (selection.Width < 16 || selection.Height < 16) { Invalidate(); return; }
        Selected = new CaptureRegion(selection.X + desktop.X, selection.Y + desktop.Y, selection.Width, selection.Height);
        Close();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) Close();
        if (e.KeyCode != Keys.Enter) return;
        var screen = Screen.FromPoint(System.Windows.Forms.Cursor.Position).Bounds;
        Selected = new CaptureRegion(screen.X, screen.Y, screen.Width, screen.Height);
        Close();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) snapshot.Dispose();
        base.Dispose(disposing);
    }
}
