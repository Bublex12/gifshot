using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace GifShot;

public static class FfmpegLocator
{
    public static string? Find()
    {
        foreach (var candidate in Candidates())
            if (File.Exists(candidate)) return Path.GetFullPath(candidate);
        return null;
    }

    private static IEnumerable<string> Candidates()
    {
        yield return Path.Combine(AppContext.BaseDirectory, "ffmpeg.exe");
        yield return Path.Combine(AppContext.BaseDirectory, "tools", "ffmpeg.exe");
        foreach (var folder in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            yield return Path.Combine(folder.Trim('"'), "ffmpeg.exe");
    }
}

public static class GifEncoder
{
    public static async Task EncodeAsync(string ffmpeg, string input, string output, CaptureOptions options, CancellationToken cancellation = default)
    {
        options.Validate();
        var palette = input + ".palette.png";
        var partial = output + ".partial.gif";
        try
        {
            await RunAsync(ffmpeg, new[] { "-hide_banner", "-loglevel", "error", "-y", "-i", input,
                "-vf", FfmpegCommands.Scale(options) + ",palettegen=stats_mode=diff", "-frames:v", "1", "-update", "1", palette }, cancellation);
            await RunAsync(ffmpeg, FfmpegCommands.Encode(input, partial, options), cancellation);
            if (!File.Exists(partial) || new FileInfo(partial).Length < 20)
                throw new IOException("Не удалось создать GIF. Попробуйте записать ещё раз.");
            File.Move(partial, output);
        }
        finally
        {
            TryDelete(palette);
            TryDelete(partial);
        }
    }

    private static async Task RunAsync(string ffmpeg, IReadOnlyList<string> arguments, CancellationToken cancellation)
    {
        using var process = Process.Start(CreateStart(ffmpeg, arguments)) ?? throw new IOException("Не удалось запустить FFmpeg.");
        var error = process.StandardError.ReadToEndAsync(cancellation);
        try
        {
            await process.WaitForExitAsync(cancellation);
            if (process.ExitCode != 0) throw new IOException("FFmpeg: " + await error);
        }
        finally
        {
            if (!process.HasExited) { process.Kill(true); await process.WaitForExitAsync(); }
        }
    }

    internal static ProcessStartInfo CreateStart(string ffmpeg, IReadOnlyList<string> arguments)
    {
        var start = new ProcessStartInfo(ffmpeg) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        return start;
    }

    internal static void TryDelete(string path)
    {
        try { File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}

public sealed class ScreenRecorder : IDisposable
{
    private Process? process;
    private Task<string>? errors;
    private Task? progress;
    public bool HasExited => process?.HasExited ?? true;

    public async Task StartAsync(string ffmpeg, CaptureRegion region, CaptureOptions options, string output)
    {
        var start = GifEncoder.CreateStart(ffmpeg, FfmpegCommands.Record(region, options, output));
        start.RedirectStandardInput = true;
        start.RedirectStandardOutput = true;
        process = Process.Start(start) ?? throw new IOException("Не удалось начать запись.");
        errors = process.StandardError.ReadToEndAsync();
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        progress = ReadProgressAsync(process, ready);
        await ready.Task.WaitAsync(TimeSpan.FromSeconds(10));
        if (process.HasExited) throw new IOException("Запись не началась: " + await errors);
    }

    private static async Task ReadProgressAsync(Process process, TaskCompletionSource ready)
    {
        while (await process.StandardOutput.ReadLineAsync() is { } line)
            if (line.StartsWith("frame=", StringComparison.Ordinal) && int.TryParse(line.AsSpan(6), out var frames) && frames > 0)
                ready.TrySetResult();
        ready.TrySetException(new IOException("FFmpeg завершился до начала записи."));
    }

    public async Task StopAsync()
    {
        if (process is null) return;
        if (!process.HasExited)
        {
            try { await process.StandardInput.WriteLineAsync("q"); await process.StandardInput.FlushAsync(); }
            catch (IOException) { }
        }
        try { await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(15)); }
        catch (TimeoutException) { process.Kill(true); await process.WaitForExitAsync(); throw new IOException("Запись не удалось завершить вовремя."); }
        if (progress is not null) await progress;
        if (process.ExitCode != 0) throw new IOException("Ошибка записи: " + (errors is null ? "" : await errors));
    }

    public void Dispose()
    {
        if (process is null) return;
        if (!process.HasExited) process.Kill(true);
        process.Dispose();
        process = null;
    }
}
