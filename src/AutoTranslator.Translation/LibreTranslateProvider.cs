using System.Net.Http.Json;
using System.Text.Json;
using AutoTranslator.Core;

namespace AutoTranslator.Translation;

public sealed class LibreTranslateProvider : ITranslationProvider
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly Uri _endpoint;

    public LibreTranslateProvider(HttpClient http, string endpoint = "http://127.0.0.1:5000")
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        ArgumentException.ThrowIfNullOrWhiteSpace(endpoint);
        _endpoint = new Uri(endpoint.TrimEnd('/') + "/translate");
    }

    public string Id => "libretranslate";

    public async Task<TranslationResult> TranslateAsync(
        TranslationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var payload = new
        {
            q = request.Text,
            source = request.SourceLanguage is null ? "auto" : ToServiceCode(request.SourceLanguage.Code),
            target = ToServiceCode(request.TargetLanguage.Code),
            format = "text",
        };

        using var response = await PostAsync(payload, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"LibreTranslate returned HTTP {(int)response.StatusCode}.");
        }

        using var document = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken),
            cancellationToken: cancellationToken);
        var root = document.RootElement;

        if (!root.TryGetProperty("translatedText", out var translated) ||
            translated.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(translated.GetString()))
        {
            throw new InvalidOperationException("LibreTranslate response has no translatedText.");
        }

        var sourceCode = request.SourceLanguage?.Code;
        if (root.TryGetProperty("detectedLanguage", out var detected) &&
            detected.TryGetProperty("language", out var detectedCode))
        {
            sourceCode = detectedCode.GetString();
        }

        return new TranslationResult(
            translated.GetString()!,
            new Language(sourceCode ?? "und"),
            Id);
    }

    private async Task<HttpResponseMessage> PostAsync<T>(T payload, CancellationToken cancellationToken)
    {
        try
        {
            return await _http.PostAsJsonAsync(_endpoint, payload, JsonOptions, cancellationToken);
        }
        catch (HttpRequestException exception) when (exception.HttpRequestError is
            HttpRequestError.ConnectionError or HttpRequestError.NameResolutionError)
        {
            throw new LibreTranslateUnavailableException(_endpoint, exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new LibreTranslateUnavailableException(_endpoint, exception);
        }
    }

    private static string ToServiceCode(string code)
    {
        var normalized = code.ToLowerInvariant();
        if (normalized == "pt-br")
        {
            return "pb";
        }

        if (normalized is "zh-tw" or "zh-hk" or "zh-mo" ||
            normalized == "zh-hant" || normalized.StartsWith("zh-hant-", StringComparison.Ordinal))
        {
            return "zt";
        }

        return normalized.Split('-')[0];
    }
}
