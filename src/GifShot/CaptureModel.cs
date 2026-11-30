using System;
using System.Collections.Generic;
using System.Globalization;

namespace GifShot;

public readonly record struct CaptureRegion(int X, int Y, int Width, int Height)
{
    public static CaptureRegion FromPoints(int x1, int y1, int x2, int y2) =>
        new(Math.Min(x1, x2), Math.Min(y1, y2), Math.Abs(x2 - x1), Math.Abs(y2 - y1));

    public void Validate()
    {
        if (Width < 16 || Height < 16 || Width > 32768 || Height > 32768)
            throw new ArgumentException("Выделите область не меньше 16 × 16 пикселей.");
    }
}

public sealed record CaptureOptions(int Fps, int MaxWidth, bool IncludeCursor)
{
    public const int MaxSeconds = 60;
    public void Validate()
    {
        if (Fps < 5 || Fps > 30) throw new ArgumentException("Частота должна быть от 5 до 30 кадров/с.");
        if (MaxWidth < 16 || MaxWidth > 3840) throw new ArgumentException("Ширина должна быть от 16 до 3840 пикселей.");
    }
}

public static class FfmpegCommands
{
    public static IReadOnlyList<string> Record(CaptureRegion region, CaptureOptions options, string output)
    {
        region.Validate();
        options.Validate();
        return new[] { "-hide_banner", "-loglevel", "error", "-y", "-f", "gdigrab",
            "-framerate", Number(options.Fps), "-draw_mouse", options.IncludeCursor ? "1" : "0",
            "-offset_x", Number(region.X), "-offset_y", Number(region.Y),
            "-video_size", $"{region.Width}x{region.Height}", "-i", "desktop",
            "-t", Number(CaptureOptions.MaxSeconds), "-an", "-c:v", "ffv1", "-level", "3",
            "-progress", "pipe:1", "-stats_period", "0.2", output };
    }

    public static IReadOnlyList<string> Encode(string input, string output, CaptureOptions options)
    {
        options.Validate();
        // A separate palette pass avoids buffering the entire recording in a split filter.
        return new[] { "-hide_banner", "-loglevel", "error", "-y", "-i", input,
            "-i", input + ".palette.png", "-lavfi", Scale(options) + "[v];[v][1:v]paletteuse=dither=bayer:bayer_scale=3",
            "-loop", "0", output };
    }

    public static string Scale(CaptureOptions options) =>
        $"fps={Number(options.Fps)},scale=w='min(iw,{Number(options.MaxWidth)})':h=-1:flags=lanczos";

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
