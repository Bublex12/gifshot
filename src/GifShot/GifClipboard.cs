using System;
using System.Collections.Specialized;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GifShot;

public static class GifClipboard
{
    // FileDrop is used by Explorer and messengers; image/gif is available to consumers that understand it.
    // Deliberately omit Bitmap: many applications prefer it and silently lose the animation.
    public static async Task CopyAsync(string path)
    {
        var bytes = await File.ReadAllBytesAsync(path);
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                using var stream = new MemoryStream(bytes, false);
                var data = new DataObject();
                data.SetFileDropList(new StringCollection { Path.GetFullPath(path) });
                data.SetData("image/gif", false, stream);
                Clipboard.SetDataObject(data, true);
                return;
            }
            catch (ExternalException) when (attempt < 7) { await Task.Delay(100); }
        }
    }
}
