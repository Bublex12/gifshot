using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GifShot;

internal static class Program
{
    private static int passed;
    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Contains("--fixture")) { TestFixture.Run(); return; }
        if (args.Contains("--clipboard")) { InspectClipboard(); return; }
        RunTestsAsync().GetAwaiter().GetResult();
    }

    private static void InspectClipboard()
    {
        var clipboard = System.Windows.Forms.Clipboard.GetDataObject() ?? throw new Exception("Clipboard empty");
        Check("Clipboard contains GIF file", clipboard.GetDataPresent(System.Windows.Forms.DataFormats.FileDrop));
        var files = (string[]?)clipboard.GetData(System.Windows.Forms.DataFormats.FileDrop) ?? throw new Exception("No file list");
        Check("Clipboard file exists and is GIF", files.Length == 1 && files[0].EndsWith(".gif") && File.Exists(files[0]));
        Check("Clipboard offers original animated bytes", clipboard.GetDataPresent("image/gif"));
        using var image = Image.FromFile(files[0]);
        Check("Clipboard GIF contains multiple frames", image.GetFrameCount(FrameDimension.Time) > 1);
        Console.WriteLine($"GIF: {files[0]} ({image.Width}x{image.Height}, {image.GetFrameCount(FrameDimension.Time)} frames)");
    }

    private static async Task RunTestsAsync()
    {
        Check("Reverse drag preserves negative monitor coordinates",
            CaptureRegion.FromPoints(50, 80, -300, -100) == new CaptureRegion(-300, -100, 350, 180));
        Throws("Tiny selections are rejected", () => new CaptureRegion(0, 0, 2, 100).Validate());
        Throws("Invalid frame rates are rejected", () => new CaptureOptions(0, 960, true).Validate());
        Throws("Invalid output width is rejected", () => new CaptureOptions(15, -10, true).Validate());
        var options = new CaptureOptions(15, 640, true);
        var command = FfmpegCommands.Record(new CaptureRegion(-300, 10, 320, 180), options, "C:/тест с пробелами/input.mkv");
        Check("Coordinates and Unicode paths are separate arguments", command.Contains("-300") && command.Last() == "C:/тест с пробелами/input.mkv");

        var root = Path.Combine(Path.GetTempPath(), "GifShot-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var settingsPath = Path.Combine(root, "settings.json");
            File.WriteAllText(settingsPath, "{ broken");
            Check("Broken settings recover to defaults", SettingsStore.Load(settingsPath).Fps == 15);
            SettingsStore.Save(new UserSettings { Fps = 20, MaxWidth = 640, IncludeCursor = false }, settingsPath);
            var saved = SettingsStore.Load(settingsPath);
            Check("Settings survive a restart", saved.Fps == 20 && saved.MaxWidth == 640 && !saved.IncludeCursor);

            var ffmpeg = FfmpegLocator.Find() ?? throw new Exception("FFmpeg is required for integration tests");
            var input = Path.Combine(root, "движение с пробелами.mkv");
            await Run(ffmpeg, "-hide_banner", "-loglevel", "error", "-f", "lavfi", "-i", "testsrc2=size=320x180:rate=15:duration=1", "-c:v", "ffv1", input);
            var output = Path.Combine(root, "результат.gif");
            await GifEncoder.EncodeAsync(ffmpeg, input, output, options);
            using (var image = Image.FromFile(output))
            {
                Check("GIF preserves small source dimensions", image.Width == 320 && image.Height == 180);
                Check("Output is animated", image.GetFrameCount(FrameDimension.Time) >= 14);
                var delays = image.GetPropertyItem(0x5100)?.Value ?? throw new Exception("No GIF frame timings");
                var duration = Enumerable.Range(0, delays.Length / 4).Sum(i => BitConverter.ToInt32(delays, i * 4));
                Check("GIF duration matches the recording", duration >= 90 && duration <= 115);
            }
            var bytes = File.ReadAllBytes(output);
            Check("GIF loops indefinitely", Contains(bytes, System.Text.Encoding.ASCII.GetBytes("NETSCAPE2.0")));
            var small = Path.Combine(root, "small.gif");
            await GifEncoder.EncodeAsync(ffmpeg, input, small, new CaptureOptions(15, 160, false));
            using var scaled = Image.FromFile(small);
            Check("Width cap preserves aspect ratio", scaled.Width == 160 && scaled.Height == 90);
        }
        finally { Directory.Delete(root, true); }
        Console.WriteLine($"PASS: {passed} behavioral checks");
    }

    private static bool Contains(byte[] haystack, byte[] needle) => haystack.AsSpan().IndexOf(needle) >= 0;
    private static void Check(string name, bool success)
    {
        if (!success) throw new Exception("FAIL: " + name);
        passed++;
        Console.WriteLine("PASS: " + name);
    }
    private static void Throws(string name, Action action)
    {
        try { action(); } catch (ArgumentException) { Check(name, true); return; }
        throw new Exception("FAIL: " + name);
    }
    private static async Task Run(string file, params string[] arguments)
    {
        var start = new ProcessStartInfo(file) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new Exception("Cannot start FFmpeg");
        var error = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        if (process.ExitCode != 0) throw new Exception(await error);
    }
}
