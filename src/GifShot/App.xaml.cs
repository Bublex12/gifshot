using System;
using System.Threading;
using System.Windows;

namespace GifShot;

public partial class App : System.Windows.Application
{
    private Mutex? mutex;
    private CaptureController? controller;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // WPF owns the message loop; WinForms tray/overlays must not replace its async context.
        System.Windows.Forms.WindowsFormsSynchronizationContext.AutoInstall = false;
        var showWindow = Array.Exists(e.Args, argument => argument.Equals("--show", StringComparison.OrdinalIgnoreCase));
        mutex = new Mutex(true, "Local\\GifShot.ScreenRecorder", out var first);
        if (!first)
        {
            if (showWindow)
                MessageBox.Show("GifShot уже запущен. Откройте его через значок в трее или нажмите Ctrl + Shift + G.", "GifShot");
            Shutdown();
            return;
        }
        var window = new MainWindow();
        MainWindow = window;
        controller = new CaptureController(window);
        if (showWindow) window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        controller?.Dispose();
        mutex?.Dispose();
        base.OnExit(e);
    }
}
