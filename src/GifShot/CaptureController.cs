using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Threading;

namespace GifShot;

internal enum CaptureState { Idle, Selecting, Starting, Recording, Encoding }

internal sealed class CaptureController : IDisposable
{
    private readonly MainWindow window;
    private readonly HotkeyWindow hotkeys = new();
    private readonly NotifyIcon tray;
    private readonly DispatcherTimer monitor = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private readonly CancellationTokenSource encodingCancellation = new();
    private CaptureState state;
    private SelectionOverlay? selection;
    private RecordingToolbar? toolbar;
    private RecordingFrame? frame;
    private ScreenRecorder? recorder;
    private CaptureOptions? options;
    private string? input;
    private string? output;
    private string? ffmpeg;
    private bool cancelWhenReady;
    private bool stopWhenReady;
    private bool exiting;
    private bool restoreMainWindow;
    private System.Drawing.Icon? trayIcon;

    internal CaptureController(MainWindow window)
    {
        this.window = window;
        trayIcon = CreateTrayIcon();
        tray = new NotifyIcon { Icon = trayIcon, Text = "GifShot · Ctrl + Shift + G", Visible = true };
        var menu = new ContextMenuStrip();
        menu.Items.Add("Новая запись / остановить", null, (_, _) => Dispatch(ToggleAsync));
        menu.Items.Add("Открыть GifShot", null, (_, _) => window.Dispatcher.BeginInvoke(window.ShowMain));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Выйти", null, (_, _) => Dispatch(ExitAsync));
        tray.ContextMenuStrip = menu;
        tray.DoubleClick += (_, _) => window.Dispatcher.BeginInvoke(window.ShowMain);
        hotkeys.Toggle += () => Dispatch(ToggleAsync);
        hotkeys.Cancel += () => Dispatch(CancelAsync);
        window.CaptureRequested += () => Dispatch(ToggleAsync);
        if (!hotkeys.IsRegistered) window.WarnHotkey();
        monitor.Tick += (_, _) => { if (state == CaptureState.Recording && recorder?.HasExited == true) Dispatch(() => FinishAsync(false)); };
    }

    private void Dispatch(Func<Task> action) => window.Dispatcher.BeginInvoke(() => Run(action));

    private async void Run(Func<Task> action)
    {
        try { await action(); }
        catch (Exception error)
        {
            Reset();
            if (exiting) return;
            window.SetStatus("Не удалось записать GIF: " + error.Message, true);
            if (restoreMainWindow) window.ShowMain();
            else tray.ShowBalloonTip(5000, "Не удалось записать GIF", error.Message, ToolTipIcon.Warning);
        }
    }

    private async Task ToggleAsync()
    {
        switch (state)
        {
            case CaptureState.Idle: if (!exiting) await StartAsync(); break;
            case CaptureState.Selecting: selection?.Close(); break;
            case CaptureState.Starting: stopWhenReady = true; break;
            case CaptureState.Recording: await FinishAsync(false); break;
        }
    }

    private async Task StartAsync()
    {
        restoreMainWindow = window.IsVisible;
        ffmpeg = FfmpegLocator.Find() ?? throw new IOException("FFmpeg не найден. Поместите ffmpeg.exe рядом с GifShot.exe.");
        options = window.Settings.ToOptions();
        options.Validate();
        Directory.CreateDirectory(window.Settings.OutputDirectory);
        state = CaptureState.Selecting;
        window.SetBusy(true);
        window.Hide();
        hotkeys.EnableEscape(true);
        await Task.Delay(180);
        if (exiting) { Reset(); return; }
        CaptureRegion? region;
        using (selection = new SelectionOverlay())
        {
            var selected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            selection.FormClosed += (_, _) => selected.TrySetResult();
            selection.Show();
            await selected.Task;
            region = selection.Selected;
        }
        selection = null;
        if (region is null || exiting) { Reset(); if (!exiting && restoreMainWindow) window.ShowMain(); return; }
        state = CaptureState.Starting;
        cancelWhenReady = false;
        stopWhenReady = false;
        var id = Guid.NewGuid().ToString("N");
        input = Path.Combine(Path.GetTempPath(), "GifShot-" + id + ".mkv");
        output = Path.Combine(window.Settings.OutputDirectory, $"GifShot-{DateTime.Now:yyyy-MM-dd-HHmmss}-{id[..6]}.gif");
        await Task.Delay(180);
        recorder = new ScreenRecorder();
        await recorder.StartAsync(ffmpeg, region.Value, options, input);
        state = CaptureState.Recording;
        frame = new RecordingFrame(region.Value);
        frame.Show();
        toolbar = new RecordingToolbar(region.Value);
        toolbar.StopRequested += () => Dispatch(() => FinishAsync(false));
        toolbar.CancelRequested += () => Dispatch(CancelAsync);
        toolbar.Show();
        toolbar.BeginTiming();
        tray.Text = "GifShot · запись · Ctrl + Shift + G — стоп";
        monitor.Start();
        if (cancelWhenReady || exiting) await FinishAsync(true);
        else if (stopWhenReady) await FinishAsync(false);
    }


    private async Task CancelAsync()
    {
        if (state == CaptureState.Selecting) selection?.Close();
        if (state == CaptureState.Starting) cancelWhenReady = true;
        if (state == CaptureState.Recording) await FinishAsync(true);
    }

    private async Task FinishAsync(bool cancel)
    {
        if (state != CaptureState.Recording || recorder is null || input is null || output is null || options is null || ffmpeg is null) return;
        state = CaptureState.Encoding;
        monitor.Stop();
        hotkeys.EnableEscape(false);
        toolbar?.Close();
        toolbar?.Dispose();
        toolbar = null;
        frame?.Close();
        frame?.Dispose();
        frame = null;
        await recorder.StopAsync();
        recorder.Dispose();
        recorder = null;
        if (cancel) { Reset(); window.SetStatus("Запись отменена"); if (!exiting && restoreMainWindow) window.ShowMain(); return; }
        window.SetBusy(true, true);
        window.SetStatus("Создаём GIF…");
        if (restoreMainWindow) window.ShowMain();
        tray.Text = "GifShot · создаём GIF…";
        await GifEncoder.EncodeAsync(ffmpeg, input, output, options, encodingCancellation.Token);
        var result = output;
        var copied = true;
        try { await GifClipboard.CopyAsync(result); }
        catch (ExternalException) { copied = false; }
        Reset();
        if (!exiting)
        {
            window.ShowResult(result, copied, restoreMainWindow);
            if (!restoreMainWindow)
                tray.ShowBalloonTip(4000, copied ? "GIF скопирована" : "GIF сохранена",
                    copied ? "Вставьте её через Ctrl + V." : "Не удалось скопировать. Откройте GifShot через значок в трее и повторите копирование.",
                    copied ? ToolTipIcon.Info : ToolTipIcon.Warning);
        }
    }

    private void Reset()
    {
        monitor.Stop();
        hotkeys.EnableEscape(false);
        toolbar?.Close();
        toolbar?.Dispose();
        toolbar = null;
        frame?.Close();
        frame?.Dispose();
        frame = null;
        recorder?.Dispose();
        recorder = null;
        if (input is not null) GifEncoder.TryDelete(input);
        input = null;
        state = CaptureState.Idle;
        window.SetBusy(false);
        tray.Text = "GifShot · Ctrl + Shift + G";
    }

    private async Task ExitAsync()
    {
        if (exiting) return;
        exiting = true;
        selection?.Close();
        cancelWhenReady = true;
        encodingCancellation.Cancel();
        if (state == CaptureState.Recording) await FinishAsync(true);
        while (state != CaptureState.Idle) await Task.Delay(100);
        Shutdown();
    }

    private void Shutdown()
    {
        window.AllowClose = true;
        window.Close();
        System.Windows.Application.Current.Shutdown();
    }

    private static System.Drawing.Icon CreateTrayIcon()
    {
        // A typographic application mark, rather than a second UI icon library.
        using var bitmap = new System.Drawing.Bitmap(32, 32);
        using var graphics = System.Drawing.Graphics.FromImage(bitmap);
        graphics.Clear(System.Drawing.Color.FromArgb(23, 61, 50));
        using var font = new System.Drawing.Font("Segoe UI", 20, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Pixel);
        using var brush = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(196, 238, 201));
        graphics.DrawString("g", font, brush, 6, 1);
        var handle = bitmap.GetHicon();
        try { return (System.Drawing.Icon)System.Drawing.Icon.FromHandle(handle).Clone(); }
        finally { DestroyIcon(handle); }
    }

    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr icon);

    public void Dispose()
    {
        monitor.Stop();
        hotkeys.Dispose();
        recorder?.Dispose();
        toolbar?.Dispose();
        frame?.Dispose();
        tray.Visible = false;
        tray.ContextMenuStrip?.Dispose();
        tray.Dispose();
        trayIcon?.Dispose();
        encodingCancellation.Dispose();
    }
}
