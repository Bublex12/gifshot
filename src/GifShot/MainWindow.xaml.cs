using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace GifShot;

public partial class MainWindow : Window
{
    internal event Action? CaptureRequested;
    internal UserSettings Settings { get; } = SettingsStore.Load();
    private readonly GifPreview preview = new();
    private string? lastGif;
    private bool initialized;
    internal bool AllowClose { get; set; }

    public MainWindow()
    {
        InitializeComponent();
        PreviewHost.Child = preview;
        SelectTag(FpsBox, Settings.Fps);
        SelectTag(WidthBox, Settings.MaxWidth);
        CursorBox.IsChecked = Settings.IncludeCursor;
        FolderText.Text = Settings.OutputDirectory;
        initialized = true;
    }

    private static void SelectTag(ComboBox box, int value)
    {
        foreach (ComboBoxItem item in box.Items)
            if (item.Tag?.ToString() == value.ToString()) box.SelectedItem = item;
    }

    private void SettingsChanged(object sender, RoutedEventArgs e)
    {
        if (!initialized) return;
        Settings.Fps = int.Parse(((ComboBoxItem)FpsBox.SelectedItem).Tag.ToString()!);
        Settings.MaxWidth = int.Parse(((ComboBoxItem)WidthBox.SelectedItem).Tag.ToString()!);
        Settings.IncludeCursor = CursorBox.IsChecked == true;
        SaveSettings();
    }

    private void SaveSettings()
    {
        try { SettingsStore.Save(Settings); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { SetStatus("Не удалось сохранить настройки: " + e.Message, true); }
    }

    internal void SetBusy(bool busy, bool encoding = false)
    {
        CaptureButton.IsEnabled = !busy;
        SettingsPanel.IsEnabled = !busy;
        CursorBox.IsEnabled = !busy;
        CopyButton.IsEnabled = !busy && lastGif is not null;
        EncodingProgress.Visibility = encoding ? Visibility.Visible : Visibility.Collapsed;
    }

    internal void SetStatus(string text, bool error = false)
    {
        StatusText.Text = text;
        StatusText.Foreground = new System.Windows.Media.SolidColorBrush(error ? System.Windows.Media.Color.FromRgb(145, 69, 36) : System.Windows.Media.Color.FromRgb(23, 45, 44));
    }

    internal void ShowResult(string path, bool copied, bool showWindow = true)
    {
        lastGif = path;
        preview.LoadGif(path);
        PreviewHost.Visibility = Visibility.Visible;
        EmptyPreview.Visibility = Visibility.Collapsed;
        var megabytes = new FileInfo(path).Length / 1048576d;
        SetStatus(copied ? $"GIF в буфере · {megabytes:0.0} МБ · вставь Ctrl + V" : "GIF сохранена. Нажми «Копировать GIF» ещё раз.", !copied);
        CopyButton.IsEnabled = true;
        if (showWindow) ShowMain();
    }

    internal void WarnHotkey()
    {
        HotkeyWarning.Text = "Ctrl + Shift + G занято другим приложением. Запускай запись кнопкой здесь или через трей.";
        HotkeyWarning.Visibility = Visibility.Visible;
    }

    internal void ShowMain() { Show(); WindowState = WindowState.Normal; Activate(); }
    private void CaptureClick(object sender, RoutedEventArgs e) => CaptureRequested?.Invoke();

    private async void CopyClick(object sender, RoutedEventArgs e)
    {
        if (lastGif is null) return;
        try { await GifClipboard.CopyAsync(lastGif); SetStatus("GIF снова в буфере · вставь Ctrl + V"); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.ExternalException)
        { SetStatus("Не удалось скопировать GIF: " + error.Message, true); }
    }

    private void OpenFolderClick(object sender, RoutedEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(Settings.OutputDirectory);
            Process.Start(new ProcessStartInfo(Settings.OutputDirectory) { UseShellExecute = true });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or Win32Exception)
        { SetStatus("Не удалось открыть папку: " + error.Message, true); }
    }

    private void ChangeFolderClick(object sender, RoutedEventArgs e)
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog { Description = "Куда сохранять GIF", UseDescriptionForTitle = true, InitialDirectory = Settings.OutputDirectory };
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
        Settings.OutputDirectory = dialog.SelectedPath;
        FolderText.Text = Settings.OutputDirectory;
        SaveSettings();
    }

    private void WindowClosing(object? sender, CancelEventArgs e)
    {
        if (AllowClose) { preview.Dispose(); return; }
        e.Cancel = true;
        Hide();
    }
}
