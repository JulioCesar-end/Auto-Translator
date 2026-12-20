using System.Globalization;
using System.IO;
using System.Windows.Media.Imaging;
using Tesseract;

namespace AutoTranslator.Gui;

internal sealed class LocalOcr(string dataDirectory)
{
    public Task<string> RecognizeAsync(BitmapSource image, string? sourceLanguage) => Task.Run(() =>
    {
        var (directory, model) = ResolveModel(sourceLanguage);
        using var engine = new TesseractEngine(directory, model, EngineMode.LstmOnly);
        using var pixels = Pix.LoadFromMemory(EncodePng(image));
        using var page = engine.Process(pixels, PageSegMode.Auto);
        return page.GetText().Trim();
    });

    public static byte[] EncodePng(BitmapSource image)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var output = new MemoryStream();
        encoder.Save(output);
        return output.ToArray();
    }

    private (string Directory, string Model) ResolveModel(string? sourceLanguage)
    {
        var local = Path.Combine(dataDirectory, "tessdata");
        var bundled = Path.Combine(AppContext.BaseDirectory, "tessdata");
        var candidates = sourceLanguage is null
            ? ModelNames(CultureInfo.CurrentUICulture.Name).Append("eng")
            : ModelNames(sourceLanguage);

        foreach (var model in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (File.Exists(Path.Combine(local, model + ".traineddata")))
            {
                return (local, model);
            }

            if (File.Exists(Path.Combine(bundled, model + ".traineddata")))
            {
                return (bundled, model);
            }
        }

        throw new InvalidOperationException(
            $"Modelo de OCR indisponível para {sourceLanguage ?? "o idioma do sistema"}. " +
            $"Adicione o arquivo .traineddata em {local} ou selecione outro idioma de origem.");
    }

    private static IEnumerable<string> ModelNames(string code)
    {
        if (string.IsNullOrEmpty(code))
        {
            yield break;
        }

        var normalized = code.ToLowerInvariant();
        yield return normalized.Replace('-', '_');
        yield return normalized switch
        {
            "zh-hant" or "zh-tw" or "zh-hk" or "zh-mo" => "chi_tra",
            "zh" or "zh-hans" or "zh-cn" or "zh-sg" => "chi_sim",
            "sr-latn" or "sr-latn-rs" or "sr-latn-ba" or "sr-latn-me" => "srp_latn",
            "es-419" => "spa",
            _ => CultureInfo.GetCultureInfo(code).ThreeLetterISOLanguageName,
        };
    }
}
