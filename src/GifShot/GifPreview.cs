using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace GifShot;

internal sealed class GifPreview : Control
{
    private Image? image;
    private MemoryStream? stream;

    internal GifPreview()
    {
        DoubleBuffered = true;
        BackColor = Color.FromArgb(23, 46, 43);
        AccessibleName = "Предпросмотр готовой GIF";
    }

    internal void LoadGif(string path)
    {
        Clear();
        stream = new MemoryStream(File.ReadAllBytes(path));
        image = Image.FromStream(stream);
        ImageAnimator.Animate(image, FrameChanged);
        Invalidate();
    }

    private void FrameChanged(object? sender, EventArgs e)
    {
        if (IsDisposed || !IsHandleCreated) return;
        try { BeginInvoke((Action)Invalidate); } catch (InvalidOperationException) { }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (image is null) return;
        ImageAnimator.UpdateFrames(image);
        var ratio = Math.Min((float)Width / image.Width, (float)Height / image.Height);
        var width = (int)(image.Width * ratio);
        var height = (int)(image.Height * ratio);
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        e.Graphics.DrawImage(image, (Width - width) / 2, (Height - height) / 2, width, height);
    }

    private void Clear()
    {
        if (image is not null) ImageAnimator.StopAnimate(image, FrameChanged);
        image?.Dispose();
        stream?.Dispose();
        image = null;
        stream = null;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) Clear();
        base.Dispose(disposing);
    }
}
