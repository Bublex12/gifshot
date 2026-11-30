using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GifShot;

internal static class Native
{
    internal const int HotkeyId = 0x4747;
    internal const int EscapeId = 0x4748;
    internal const int WmHotkey = 0x0312;
    [DllImport("user32.dll", SetLastError = true)] internal static extern bool RegisterHotKey(IntPtr handle, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr handle, int id);
    [DllImport("user32.dll")] internal static extern bool SetWindowDisplayAffinity(IntPtr handle, uint affinity);
    [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr handle, IntPtr after, int x, int y, int width, int height, uint flags);

    internal static void ExcludeFromCapture(Form form) => SetWindowDisplayAffinity(form.Handle, 0x11);
}

internal sealed class HotkeyWindow : NativeWindow, IDisposable
{
    internal event Action? Toggle;
    internal event Action? Cancel;
    internal bool IsRegistered { get; }
    private bool escapeRegistered;

    internal HotkeyWindow()
    {
        CreateHandle(new CreateParams { Caption = "GifShot Hotkeys" });
        IsRegistered = Native.RegisterHotKey(Handle, Native.HotkeyId, 0x4006, (uint)Keys.G);
    }

    internal void EnableEscape(bool enabled)
    {
        if (enabled && !escapeRegistered)
            escapeRegistered = Native.RegisterHotKey(Handle, Native.EscapeId, 0x4000, (uint)Keys.Escape);
        else if (!enabled && escapeRegistered)
        {
            Native.UnregisterHotKey(Handle, Native.EscapeId);
            escapeRegistered = false;
        }
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == Native.WmHotkey)
        {
            if (message.WParam.ToInt32() == Native.HotkeyId) Toggle?.Invoke();
            if (message.WParam.ToInt32() == Native.EscapeId) Cancel?.Invoke();
        }
        base.WndProc(ref message);
    }

    public void Dispose()
    {
        EnableEscape(false);
        if (IsRegistered) Native.UnregisterHotKey(Handle, Native.HotkeyId);
        DestroyHandle();
    }
}
