using System.Windows;
using System.Windows.Media.Imaging;
using AutoTranslator.Core;

namespace AutoTranslator.Gui;

public partial class MainWindow
{
    private bool TryReadLanguages(out Language? source, out Language target)
    {
        source = null;
        target = null!;
        if (!TryReadSourceLanguage(out source))
        {
            return false;
        }

        if (!LanguageChoices.TryGetCode(TargetPicker, allowAuto: false, out var targetCode))
        {
            StatusText.Text = "Selecione o idioma de destino ou digite um código válido, como pt-BR.";
            TargetPicker.Focus();
            return false;
        }

        target = new Language(targetCode!);
        return true;
    }

    private bool TryReadSourceLanguage(out Language? source)
    {
        source = null;
        if (!LanguageChoices.TryGetCode(SourcePicker, allowAuto: true, out var sourceCode))
        {
            StatusText.Text = "Selecione o idioma de origem ou digite um código válido, como en.";
            SourcePicker.Focus();
            return false;
        }

        source = sourceCode is null ? null : new Language(sourceCode);
        return true;
    }

    private async void OnTranslateClick(object sender, RoutedEventArgs e)
    {
        var engine = _engine;
        if (engine is null || !TryReadLanguages(out var source, out var target))
        {
            return;
        }

        var image = _image;
        var text = OriginalBox.Text;
        await RunOperationAsync(image is null ? "Traduzindo…" : "Lendo a imagem com OCR local…", async revision =>
        {
            if (image is not null)
            {
                text = await ExtractTextAsync(image, source);
                if (_revision != revision)
                {
                    return;
                }

                StatusText.Text = "Traduzindo o texto reconhecido…";
            }

            var result = await engine.TranslateAsync(new TranslationRequest(text, source, target));
            await PresentResultAsync(text, result, revision);
        });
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
                StatusText.Text = "Texto extraído. Revise o conteúdo e selecione Traduzir.";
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
                var cause = exception.InnerException is AggregateException aggregate
                    ? string.Join(" / ", aggregate.InnerExceptions.Select(failure => failure.Message))
                    : exception.Message;
                StatusText.Text = cause;
            }
        }
        finally
        {
            _busy = false;
            if (StatusText.Text == ChangedDuringOperation)
            {
                StatusText.Text = "Pronto para traduzir.";
            }

            UpdateControls();
        }
    }

    private async Task PresentResultAsync(string original, TranslationResult result, int revision)
    {
        if (_revision == revision)
        {
            _detectedSource = result.SourceLanguage.Code;
            if (LanguageChoices.TryGetCode(SourcePicker, allowAuto: true, out var source))
            {
                OriginalBox.FlowDirection = LanguageChoices.DirectionFor(source ?? _detectedSource);
            }

            TranslationBox.Text = result.TranslatedText;
            var provider = result.ProviderId == "gemini" ? "Gemini" : "LibreTranslate";
            StatusText.Text = $"Tradução concluída com {provider}.";
        }

        await RecordHistoryAsync(original, result, revision);
    }
}
