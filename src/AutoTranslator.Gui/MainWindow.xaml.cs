using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Imaging;
using AutoTranslator.Core;
using AutoTranslator.Translation;
using H.NotifyIcon.Core;
using Microsoft.Win32;

namespace AutoTranslator.Gui;

public partial class MainWindow : Window
{
    private const string ChangedDuringOperation = "Entrada alterada. Aguarde a operação atual terminar.";
    private readonly Settings _settings = new();
    private readonly string _dataDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AutoTranslator");
    private readonly LocalOcr _ocr;
    private ClipboardWatcher? _watcher;
    private TranslationEngine? _engine;
    private IImageTranslationProvider? _imageTranslator;
    private HistoryStore? _history;
    private BitmapSource? _image;
    private string? _detectedSource;
    private string? _copiedText;
    private int _revision;
    private bool _busy;
    private bool _exiting;

    public MainWindow()
    {
        _ocr = new LocalOcr(_dataDirectory);
        InitializeComponent();
        LanguageChoices.Initialize(SourcePicker, allowAuto: true);
        LanguageChoices.Initialize(TargetPicker);
        LanguageChoices.SetCode(SourcePicker, "auto");
        LanguageChoices.SetCode(TargetPicker, _settings.TargetLanguage);
        SourcePicker.AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler(OnLanguagesChanged));
        TargetPicker.AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler(OnLanguagesChanged));
        UpdateControls();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        var settingsPath = Path.Combine(_dataDirectory, "settings.json");
        try
        {
            if (File.Exists(settingsPath))
            {
                await _settings.LoadAsync(settingsPath, CancellationToken.None);
                LanguageChoices.SetCode(TargetPicker, _settings.TargetLanguage);
            }

            ApplySettings();
        }
        catch (Exception exception)
        {
            _engine = EngineFactory.Create(new Settings());
            StatusText.Text = $"Não foi possível aplicar as configurações. {exception.Message}";
        }

        _history = new HistoryStore(Path.Combine(_dataDirectory, "history.json"));
        try
        {
            _watcher = new ClipboardWatcher(this);
            _watcher.TextCopied += OnTextCopied;
            _watcher.ImageCopied += OnImageCopied;
        }
        catch (InvalidOperationException)
        {
            StatusText.Text = "Área de transferência indisponível. Você ainda pode digitar texto ou abrir imagens.";
        }

        UpdateControls();
    }

    private void ApplySettings()
    {
        var storedKey = CredentialStore.Read();
        var effective = _settings.CopyWithGeminiKey(string.IsNullOrWhiteSpace(storedKey) ? _settings.GeminiApiKey : storedKey);
        var engine = EngineFactory.Create(effective);
        var imageTranslator = EngineFactory.CreateImageTranslator(effective);
        _engine = engine;
        _imageTranslator = imageTranslator;
    }

    private void OnTextCopied(string text)
    {
        var ignored = _copiedText;
        _copiedText = null;
        if (text == ignored || (_image is null && OriginalBox.Text == text))
        {
            return;
        }

        SetTextInput(text);
        StatusText.Text = "Texto da área de transferência pronto para traduzir.";
        Notify(text);
    }

    private void OnImageCopied(byte[] png)
    {
        _copiedText = null;
        ShowImage(DecodeImage(png));
        StatusText.Text = "Captura pronta para OCR ou tradução.";
        Notify("Captura de tela detectada");
    }

    private void Notify(string message)
    {
        if (_settings.ShowNotifications)
        {
            var preview = message.Replace('\r', ' ').Replace('\n', ' ');
            TrayIcon.ShowNotification("Auto-Translator", preview.Length <= 80 ? preview : preview[..80] + "…", NotificationIcon.Info);
        }
    }

    private void ShowImage(BitmapSource image)
    {
        _image = image;
        PreviewImage.Source = image;
        RefreshInput();
        InvalidateResult();
    }

    private void SetTextInput(string text)
    {
        _image = null;
        PreviewImage.Source = null;
        OriginalBox.Text = text;
        RefreshInput();
        InvalidateResult();
    }

    private void RefreshInput()
    {
        ImageBox.Visibility = _image is null ? Visibility.Collapsed : Visibility.Visible;
        OcrButton.Visibility = ImageBox.Visibility;
        RemoveImageButton.Visibility = ImageBox.Visibility;
        OpenImageButton.Content = _image is null ? "_Adicionar imagem" : "_Trocar imagem";
        OriginalBox.Visibility = _image is null ? Visibility.Visible : Visibility.Collapsed;
        OriginalHint.Visibility = _image is null && OriginalBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        UpdateControls();
    }

    private void OnOriginalChanged(object sender, TextChangedEventArgs e)
    {
        if (OriginalHint is null)
        {
            return;
        }

        OriginalHint.Visibility = _image is null && OriginalBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        InvalidateResult();
    }

    private void OnLanguagesChanged(object sender, TextChangedEventArgs e)
    {
        if (LanguageChoices.TryGetCode(SourcePicker, allowAuto: true, out var source))
        {
            OriginalBox.FlowDirection = LanguageChoices.DirectionFor(source);
        }

        if (LanguageChoices.TryGetCode(TargetPicker, allowAuto: false, out var target))
        {
            TranslationBox.FlowDirection = LanguageChoices.DirectionFor(target);
        }

        InvalidateResult();
    }

    private void InvalidateResult()
    {
        _revision++;
        _detectedSource = null;
        TranslationBox.Text = string.Empty;
        StatusText.Text = _busy ? ChangedDuringOperation : "Pronto para traduzir.";

        UpdateControls();
    }

    private void OnTranslationChanged(object sender, TextChangedEventArgs e)
    {
        if (TranslationHint is not null)
        {
            TranslationHint.Visibility = TranslationBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            UpdateControls();
        }
    }

    private void UpdateControls()
    {
        TranslateButton.IsEnabled = !_busy && _engine is not null &&
            (_image is not null || !string.IsNullOrWhiteSpace(OriginalBox.Text));
        OcrButton.IsEnabled = !_busy && _image is not null;
        GeminiImageButton.Visibility = _image is null || _imageTranslator is null ? Visibility.Collapsed : Visibility.Visible;
        GeminiImageButton.IsEnabled = !_busy && _image is not null && _imageTranslator is not null;
        OptionsButton.IsEnabled = !_busy;
        CopyButton.IsEnabled = TranslationBox.Text.Length > 0;
        CopyOriginalButton.IsEnabled = _image is null && !string.IsNullOrWhiteSpace(OriginalBox.Text);
    }

    private void OnOpenImageClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Imagens|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|Todos os arquivos|*.*",
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            ShowImage(DecodeImage(File.ReadAllBytes(dialog.FileName)));
            StatusText.Text = $"Imagem aberta. {Path.GetFileName(dialog.FileName)}";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or NotSupportedException or FormatException or ArgumentException)
        {
            StatusText.Text = $"Não foi possível abrir a imagem. {exception.Message}";
        }
    }

    private static BitmapImage DecodeImage(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = stream;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    private void OnRemoveImageClick(object sender, RoutedEventArgs e)
    {
        SetTextInput(OriginalBox.Text);
        StatusText.Text = "Imagem removida.";
    }

    private void OnSwapClick(object sender, RoutedEventArgs e)
    {
        if (!TryReadLanguages(out var source, out var target))
        {
            return;
        }

        var sourceCode = source?.Code ?? _detectedSource;
        if (sourceCode is null or "und")
        {
            StatusText.Text = "Escolha o idioma de origem ou traduza um texto antes de trocar os idiomas.";
            return;
        }

        LanguageChoices.SetCode(SourcePicker, target.Code);
        LanguageChoices.SetCode(TargetPicker, sourceCode);
        StatusText.Text = "Idiomas trocados.";
    }

    private void OnCopyOriginalClick(object sender, RoutedEventArgs e) =>
        CopyText(OriginalBox.Text, "Texto de origem copiado.");

    private void OnCopyResultClick(object sender, RoutedEventArgs e) =>
        CopyText(TranslationBox.Text, "Tradução copiada.");

    private void CopyText(string text, string status)
    {
        try
        {
            Clipboard.SetText(text);
            _copiedText = text;
            StatusText.Text = status;
        }
        catch (ExternalException)
        {
            StatusText.Text = "A área de transferência está ocupada. Tente copiar novamente.";
        }
    }

    private async Task RecordHistoryAsync(string original, TranslationResult result, int revision)
    {
        if (_history is null)
        {
            return;
        }

        try
        {
            await _history.AddAsync(new HistoryEntry(DateTimeOffset.Now, original, result.TranslatedText, result.ProviderId));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            if (_revision == revision)
            {
                StatusText.Text = $"Tradução concluída. O histórico não pôde ser salvo. {exception.Message}";
            }
        }
    }

    private async void OnOptionsClick(object sender, RoutedEventArgs e)
    {
        var previousTarget = _settings.TargetLanguage;
        var dialog = new OptionsWindow(_settings) { Owner = this };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            ApplySettings();
            if (_settings.TargetLanguage != previousTarget)
            {
                LanguageChoices.SetCode(TargetPicker, _settings.TargetLanguage);
            }

            UpdateControls();
            await _settings.SaveAsync(Path.Combine(_dataDirectory, "settings.json"), CancellationToken.None);
            StatusText.Text = "Configurações salvas.";
        }
        catch (Exception exception)
        {
            StatusText.Text = $"Não foi possível salvar as configurações. {exception.Message}";
        }
    }

    private void OnHistoryClick(object sender, RoutedEventArgs e)
    {
        if (_history is not null)
        {
            new HistoryWindow(_history) { Owner = this }.ShowDialog();
        }
    }

    private void OnTrayDoubleClick(object sender, RoutedEventArgs e) => ShowAndActivate();

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximizeClick(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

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
