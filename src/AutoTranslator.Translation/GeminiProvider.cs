using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AutoTranslator.Core;

namespace AutoTranslator.Translation;

public sealed class GeminiProvider : ITranslationProvider, IImageTranslationProvider
{
    public const string DefaultModel = "gemini-3.5-flash-lite";

    private readonly HttpClient _http;
    private readonly string _apiKey;
    private readonly string _model;

    public GeminiProvider(HttpClient http, string apiKey, string model = DefaultModel)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(model);
        _apiKey = apiKey;
        _model = model;
    }

    public string Id => "gemini";

    public async Task<TranslationResult> TranslateAsync(
        TranslationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var parts = new JsonArray { new JsonObject { ["text"] = BuildTextPrompt(request) } };
        return await SendAsync(parts, cancellationToken);
    }

    public async Task<TranslationResult> TranslateImageAsync(
        ImageTranslationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var parts = new JsonArray
        {
            new JsonObject
            {
                ["inline_data"] = new JsonObject
                {
                    ["mime_type"] = request.MimeType,
                    ["data"] = Convert.ToBase64String(request.Data),
                },
            },
            new JsonObject { ["text"] = BuildImagePrompt(request) },
        };
        return await SendAsync(parts, cancellationToken);
    }

    private async Task<TranslationResult> SendAsync(JsonArray parts, CancellationToken cancellationToken)
    {
        var body = new JsonObject
        {
            ["contents"] = new JsonArray
            {
                new JsonObject
                {
                    ["role"] = "user",
                    ["parts"] = parts,
                },
            },
            ["generationConfig"] = new JsonObject
            {
                ["responseMimeType"] = "application/json",
                ["responseSchema"] = CreateResponseSchema(),
                ["maxOutputTokens"] = 4096,
            },
        };

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent";
        using var message = new HttpRequestMessage(HttpMethod.Post, url);
        message.Headers.Add("x-goog-api-key", _apiKey);
        message.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");

        using var response = await _http.SendAsync(message, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(DescribeFailure(response));
        }

        using var payload = await ReadPayload(response, cancellationToken);
        if (!payload.RootElement.TryGetProperty("translation", out var translation))
        {
            throw new InvalidOperationException("Gemini response has no translation.");
        }

        var sourceCode = payload.RootElement.TryGetProperty("source_language", out var source)
            ? source.GetString() ?? "und"
            : "und";

        return new TranslationResult(translation.GetString() ?? string.Empty, new Language(sourceCode), Id);
    }

    private static string BuildTextPrompt(TranslationRequest request) =>
        (request.SourceLanguage is null
            ? $"Detect the source language of the text and translate it into {request.TargetLanguage.Code}. "
            : $"Translate the text from {request.SourceLanguage.Code} into {request.TargetLanguage.Code}. ") +
        "Return JSON only with keys \"source_language\" (BCP-47 code) and \"translation\". " +
        "Translate the complete input as one passage, using the surrounding context. Preserve meaning, tone and paragraph breaks. " +
        "Do not add commentary.\n\nText:\n\"\"\"\n" + request.Text + "\n\"\"\"";

    private static string BuildImagePrompt(ImageTranslationRequest request) =>
        $"Extract all visible text from the image and translate it into {request.TargetLanguage.Code}. " +
        (request.SourceLanguage is null
            ? "Detect the source language of the image text. "
            : $"The source language is {request.SourceLanguage.Code}. ") +
        "Return JSON only with keys \"source_language\" (BCP-47 code of the extracted text) and \"translation\". " +
        "Transcribe only what is visible; mark unreadable text as [unclear] instead of guessing.";

    private static JsonObject CreateResponseSchema() => new()
    {
        ["type"] = "OBJECT",
        ["properties"] = new JsonObject
        {
            ["source_language"] = new JsonObject { ["type"] = "STRING" },
            ["translation"] = new JsonObject { ["type"] = "STRING" },
        },
        ["required"] = new JsonArray("source_language", "translation"),
    };

    private static string DescribeFailure(HttpResponseMessage response)
    {
        var status = (int)response.StatusCode;
        if (status == 429)
        {
            return "Gemini daily quota exhausted; it resets at midnight Pacific.";
        }

        if (status is 400 or 401 or 403)
        {
            return $"Gemini rejected the request (HTTP {status}); check the API key.";
        }

        return $"Gemini returned HTTP {status}.";
    }

    private static async Task<JsonDocument> ReadPayload(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            using var envelope = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);
            var candidate = envelope.RootElement.GetProperty("candidates")[0];
            if (candidate.TryGetProperty("finishReason", out var finishReason) && finishReason.GetString() == "MAX_TOKENS")
            {
                throw new TranslationException("Gemini reached its output limit. Try a shorter passage.");
            }

            var text = candidate.GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
            return JsonDocument.Parse(text ?? string.Empty);
        }
        catch (Exception exception) when (exception is KeyNotFoundException
            or JsonException
            or InvalidOperationException
            or IndexOutOfRangeException
            or ArgumentOutOfRangeException)
        {
            throw new InvalidOperationException("Gemini returned an unexpected response.", exception);
        }
    }
}
