using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using AutoTranslator.Core;
using AutoTranslator.Translation;
using H.NotifyIcon.Core;
using Microsoft.Win32;

namespace AutoTranslator.Gui;

public partial class MainWindow : Window
{
    private readonly Settings _settings = new();
    private readonly string _settingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "AutoTranslator",
        "settings.json");
    private ClipboardWatcher? _watcher;
    private TranslationEngine? _engine;
    private IImageTranslationProvider? _imageTranslator;
    private byte[]? _imageBytes;
    private string _imageMimeType = "image/png";
    private string? _lastText;
    private bool _exiting;

    public MainWindow()
    {
        InitializeComponent();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            await _settings.LoadAsync(_settingsPath, CancellationToken.None);
        }
        catch (FileNotFoundException)
        {
        }
        catch (Exception exception)
        {
            StatusText.Text = $"Settings: {exception.Message}";
        }

        _engine = EngineFactory.Create(_settings);
        _imageTranslator = EngineFactory.CreateImageTranslator(_settings);
        _watcher = new ClipboardWatcher(this);
        _watcher.TextCopied += OnTextCopied;
        _watcher.ImageCopied += OnImageCopied;
    }

    private void OnTextCopied(string text)
    {
        if (string.Equals(text, _lastText, StringComparison.Ordinal))
        {
            return;
        }

        _lastText = text;
        _imageBytes = null;
        ImageBox.Visibility = Visibility.Collapsed;
        OriginalBox.Visibility = Visibility.Visible;
        OriginalBox.Text = text;
        TranslationBox.Text = string.Empty;
        StatusText.Text = "Text detected — press Translate";
        TrayIcon.ShowNotification("Auto-Translator", Preview(text), NotificationIcon.Info);
    }

    private void OnImageCopied(byte[] png)
    {
        _lastText = null;
        ShowImage(png, "image/png");
        TranslationBox.Text = string.Empty;
        StatusText.Text = "Screenshot detected — press Translate";
        TrayIcon.ShowNotification("Auto-Translator", "Screenshot detected", NotificationIcon.Info);
    }

    private void ShowImage(byte[] bytes, string mimeType)
    {
        _imageBytes = bytes;
        _imageMimeType = mimeType;
        using var stream = new MemoryStream(bytes);
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = stream;
        bitmap.EndInit();
        bitmap.Freeze();
        PreviewImage.Source = bitmap;
        OriginalBox.Visibility = Visibility.Collapsed;
        ImageBox.Visibility = Visibility.Visible;
    }

    private void OnOpenImageClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All files|*.*",
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            var bytes = File.ReadAllBytes(dialog.FileName);
            ShowImage(bytes, MimeTypeFor(dialog.FileName));
            TranslationBox.Text = string.Empty;
            StatusText.Text = $"Image loaded — press Translate ({Path.GetFileName(dialog.FileName)})";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            StatusText.Text = $"Could not read image: {exception.Message}";
        }
    }

    private static string MimeTypeFor(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".bmp" => "image/bmp",
        ".gif" => "image/gif",
        _ => "image/png",
    };

    private static string Preview(string text)
    {
        var singleLine = text.Replace('\r', ' ').Replace('\n', ' ');
        return singleLine.Length <= 80 ? singleLine : singleLine[..80] + "…";
    }

    private async void OnTranslateClick(object sender, RoutedEventArgs e)
    {
        if (_engine is null)
        {
            return;
        }

        if (_imageBytes is not null)
        {
            await TranslateImageAsync();
            return;
        }

        var text = OriginalBox.Text;
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        TranslateButton.IsEnabled = false;
        StatusText.Text = "Translating...";
        try
        {
            var request = new TranslationRequest(text, null, new Language(_settings.TargetLanguage));
            var result = await _engine.TranslateAsync(request);
            TranslationBox.Text = result.TranslatedText;
            StatusText.Text = result.ProviderId == _settings.Provider
                ? "Done"
                : $"Done via {result.ProviderId} ({_settings.Provider} unavailable)";
        }
        catch (Exception exception)
        {
            TranslationBox.Text = exception.InnerException?.Message ?? exception.Message;
            StatusText.Text = "Translation failed — press Translate to retry";
        }
        finally
        {
            TranslateButton.IsEnabled = true;
        }
    }

    private async Task TranslateImageAsync()
    {
        if (_imageTranslator is null)
        {
            TranslationBox.Text = "Screenshot translation needs a Gemini API key.";
            StatusText.Text = "Gemini key not configured";
            return;
        }

        TranslateButton.IsEnabled = false;
        StatusText.Text = "Reading screenshot...";
        try
        {
            var request = new ImageTranslationRequest(
                _imageBytes!,
                _imageMimeType,
                new Language(_settings.TargetLanguage));
            var result = await _imageTranslator.TranslateImageAsync(request);
            TranslationBox.Text = result.TranslatedText;
            StatusText.Text = "Done";
        }
        catch (Exception exception)
        {
            TranslationBox.Text = exception.Message;
            StatusText.Text = "Translation failed — press Translate to retry";
        }
        finally
        {
            TranslateButton.IsEnabled = true;
        }
    }

    private void OnTrayDoubleClick(object sender, RoutedEventArgs e) => ShowAndActivate();

    private void OnMenuOpen(object sender, RoutedEventArgs e) => ShowAndActivate();

    private void OnMenuExit(object sender, RoutedEventArgs e)
    {
        _exiting = true;
        Application.Current.Shutdown();
    }

    private void ShowAndActivate()
    {
        Show();
        Activate();
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_exiting)
        {
            _watcher?.Dispose();
            TrayIcon.Dispose();
            return;
        }

        e.Cancel = true;
        Hide();
    }
}
