using System.ComponentModel;
using System.IO;
using System.Windows;
using AutoTranslator.Core;
using AutoTranslator.Translation;
using H.NotifyIcon.Core;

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
        _watcher = new ClipboardWatcher(this);
        _watcher.TextCopied += OnTextCopied;
    }

    private void OnTextCopied(string text)
    {
        if (string.Equals(text, _lastText, StringComparison.Ordinal))
        {
            return;
        }

        _lastText = text;
        OriginalBox.Text = text;
        TranslationBox.Text = string.Empty;
        StatusText.Text = "Text detected — press Translate";
        TrayIcon.ShowNotification("Auto-Translator", Preview(text), NotificationIcon.Info);
    }

    private static string Preview(string text)
    {
        var singleLine = text.Replace('\r', ' ').Replace('\n', ' ');
        return singleLine.Length <= 80 ? singleLine : singleLine[..80] + "…";
    }

    private async void OnTranslateClick(object sender, RoutedEventArgs e)
    {
        var text = OriginalBox.Text;
        if (_engine is null || string.IsNullOrWhiteSpace(text))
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
