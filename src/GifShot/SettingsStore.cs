using System;
using System.IO;
using System.Text.Json;

namespace GifShot;

public sealed class UserSettings
{
    public int Fps { get; set; } = 15;
    public int MaxWidth { get; set; } = 960;
    public bool IncludeCursor { get; set; } = true;
    public string OutputDirectory { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "GifShot");
    public CaptureOptions ToOptions() => new(Fps, MaxWidth, IncludeCursor);
}

public static class SettingsStore
{
    private static string DefaultPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GifShot", "settings.json");

    public static UserSettings Load(string? path = null)
    {
        try
        {
            var settings = JsonSerializer.Deserialize<UserSettings>(File.ReadAllText(path ?? DefaultPath));
            if (settings is null || settings.Fps is not (10 or 15 or 20) || settings.MaxWidth is not (640 or 960 or 1280 or 1920)
                || string.IsNullOrWhiteSpace(settings.OutputDirectory) || !Path.IsPathFullyQualified(settings.OutputDirectory))
                return new UserSettings();
            return settings;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return new UserSettings();
        }
    }

    public static void Save(UserSettings settings, string? path = null)
    {
        path ??= DefaultPath;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(path + ".tmp", path, true);
    }
}
