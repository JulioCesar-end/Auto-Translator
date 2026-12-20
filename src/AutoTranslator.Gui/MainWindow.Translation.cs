using System.Windows;
using System.Windows.Media.Imaging;
using AutoTranslator.Core;
using AutoTranslator.Translation;

namespace AutoTranslator.Gui;

public partial class MainWindow
{
    private bool TryReadLanguages(out Language? source, out Language target, bool focusInvalid = true)
    {
        source = null;
        target = null!;
        if (!TryReadSourceLanguage(out source, focusInvalid))
        {
            return false;
        }

        if (!LanguageChoices.TryGetCode(TargetPicker, allowAuto: false, out var targetCode))
        {
            StatusText.Text = "Selecione o idioma de destino ou digite um código válido, como pt-BR.";
            if (focusInvalid)
            {
                TargetPicker.Focus();
            }
            return false;
        }

        target = new Language(targetCode!);
        return true;
    }

    private bool TryReadSourceLanguage(out Language? source, bool focusInvalid = true)
    {
        source = null;
        if (_syncedSourceCode is not null)
        {
            return true;
        }

        if (!LanguageChoices.TryGetCode(SourcePicker, allowAuto: true, out var sourceCode))
        {
            StatusText.Text = "Selecione o idioma de origem ou digite um código válido, como en.";
            if (focusInvalid)
            {
                SourcePicker.Focus();
            }
            return false;
        }

        source = sourceCode is null ? null : new Language(sourceCode);
        return true;
    }

    private void OnRetryTranslationClick(object sender, RoutedEventArgs e) => QueueTextTranslation();

    private void QueueTextTranslation()
    {
        _pendingTextTranslation?.Cancel();
        _pendingTextTranslation = null;
        if (_engine is not { } engine || _image is not null || string.IsNullOrWhiteSpace(OriginalBox.Text))
        {
            return;
        }

        RetryButton.Visibility = Visibility.Collapsed;
        StatusText.Text = "Aguardando uma pausa na digitação…";
        var pending = new CancellationTokenSource();
        _pendingTextTranslation = pending;
        _ = TranslateAfterPauseAsync(engine, OriginalBox.Text, _revision, pending);
    }

    private async Task TranslateAfterPauseAsync(
        TranslationEngine engine, string text, int revision, CancellationTokenSource pending)
    {
        var cancellationToken = pending.Token;
        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(650), cancellationToken);
            if (!TryReadLanguages(out var source, out var target, focusInvalid: false))
            {
                return;
            }

            if (string.Equals(source?.Code, target.Code, StringComparison.OrdinalIgnoreCase))
            {
                TranslationBox.Text = text;
                StatusText.Text = "Os idiomas de origem e destino são iguais.";
                return;
            }

            StatusText.Text = "Traduzindo o texto completo…";
            var result = await engine.TranslateAsync(new TranslationRequest(text, source, target), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            await PresentResultAsync(text, result, revision);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            if (!cancellationToken.IsCancellationRequested && _revision == revision)
            {
                ShowTranslationError(exception);
                RetryButton.Visibility = Visibility.Visible;
            }
        }
        finally
        {
            if (ReferenceEquals(_pendingTextTranslation, pending))
            {
                _pendingTextTranslation = null;
            }

            pending.Dispose();
        }
    }

    private void ShowTranslationError(Exception exception)
    {
        if (exception.InnerException is not AggregateException aggregate)
        {
            StatusText.Text = exception.Message;
            return;
        }

        var failures = aggregate.Flatten().InnerExceptions;
        var unavailable = failures.OfType<LibreTranslateUnavailableException>().FirstOrDefault();
        if (unavailable is not null)
        {
            StatusText.Text = $"LibreTranslate indisponível em {unavailable.Address}. Inicie o serviço ou revise a URL em Configurações.";
            var fallback = failures.FirstOrDefault(failure => failure is not LibreTranslateUnavailableException);
            if (fallback is not null)
            {
                StatusText.Text += $" Gemini também falhou. {fallback.Message}";
            }

            return;
        }

        StatusText.Text = string.Join(" / ", failures.Select(failure => failure.Message));
    }

    private async void OnExtractTextClick(object sender, RoutedEventArgs e)
    {
        if (_image is not { } image || !TryReadSourceLanguage(out var source))
        {
            return;
        }

        await RunOperationAsync("Extraindo texto com OCR local…", async revision =>
        {
            var text = await ExtractTextAsync(image, source);
            if (_revision == revision)
            {
                SetTextInput(text);
                OriginalBox.Focus();
                StatusText.Text = "Texto extraído. A tradução é automática e você pode revisar o original.";
            }
        });
    }

    private async Task<string> ExtractTextAsync(BitmapSource image, Language? source)
    {
        var text = await _ocr.RecognizeAsync(image, source?.Code);
        return string.IsNullOrWhiteSpace(text)
            ? throw new InvalidOperationException("O OCR não encontrou texto. Confira a imagem e o idioma de origem.")
            : text;
    }

    private async void OnTranslateImageWithGeminiClick(object sender, RoutedEventArgs e)
    {
        if (_image is not { } image || _imageTranslator is not { } translator ||
            !TryReadLanguages(out var source, out var target))
        {
            return;
        }

        await RunOperationAsync("Enviando imagem ao Gemini…", async revision =>
        {
            var bytes = await Task.Run(() => LocalOcr.EncodePng(image));
            if (_revision != revision)
            {
                return;
            }

            var request = new ImageTranslationRequest(bytes, "image/png", target) { SourceLanguage = source };
            var result = await translator.TranslateImageAsync(request);
            await PresentResultAsync("Imagem", result, revision);
        });
    }

    private async Task RunOperationAsync(string status, Func<int, Task> operation)
    {
        if (_busy)
        {
            return;
        }

        var revision = _revision;
        _busy = true;
        UpdateControls();
        StatusText.Text = status;
        try
        {
            await operation(revision);
        }
        catch (Exception exception)
        {
            if (_revision == revision)
            {
                ShowTranslationError(exception);
            }
        }
        finally
        {
            _busy = false;
            UpdateControls();
        }
    }

    private async Task PresentResultAsync(string original, TranslationResult result, int revision)
    {
        if (_revision != revision)
        {
            return;
        }

        _detectedSource = result.SourceLanguage.Code;
        SyncSourceLanguage(result.SourceLanguage);
        if (LanguageChoices.TryGetCode(SourcePicker, allowAuto: true, out var source))
        {
            OriginalBox.FlowDirection = LanguageChoices.DirectionFor(source ?? _detectedSource);
        }

        TranslationBox.Text = result.TranslatedText;
        StatusText.Text = string.Empty;
        await RecordHistoryAsync(original, result, revision);
    }

    private void SyncSourceLanguage(Language detected)
    {
        var code = LanguageChoices.NormalizeDetected(detected.Code);
        if (!LanguageChoices.IsSupported(code) ||
            !LanguageChoices.TryGetCode(SourcePicker, allowAuto: true, out var current))
        {
            return;
        }

        var currentCode = current ?? "auto";
        var following = current is null ||
            string.Equals(currentCode, _syncedSourceCode, StringComparison.OrdinalIgnoreCase);
        if (!following)
        {
            return;
        }

        _syncedSourceCode = code;
        if (!string.Equals(currentCode, code, StringComparison.OrdinalIgnoreCase))
        {
            _syncingSource = true;
            try
            {
                LanguageChoices.SetCode(SourcePicker, code);
            }
            finally
            {
                _syncingSource = false;
            }
        }
    }
}
