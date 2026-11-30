using System;
using System.Drawing;
using System.Windows.Forms;

namespace GifShot;

internal sealed class RecordingFrame : Form
{
    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams
    {
        get { var parameters = base.CreateParams; parameters.ExStyle |= 0xA0; return parameters; }
    }

    internal RecordingFrame(CaptureRegion area)
    {
        Text = "GifShot — граница записи";
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        BackColor = Color.FromArgb(69, 224, 166);
        Bounds = new Rectangle(area.X - 2, area.Y - 2, area.Width + 4, area.Height + 4);
        var border = new Region(ClientRectangle);
        border.Exclude(new Rectangle(2, 2, area.Width, area.Height));
        Region = border;
        Shown += (_, _) => Native.ExcludeFromCapture(this);
    }
}
