using System.Net;
using System.Text;
using AutoTranslator.Core;

namespace AutoTranslator.Translation.Tests;

public sealed class GeminiProviderTests
{
    [Fact]
    public async Task TranslateAsync_SendsKeyAndReturnsParsedResult()
    {
        HttpRequestMessage? captured = null;
        string? body = null;
        var handler = new StubHandler(async request =>
        {
            captured = request;
            body = await request.Content!.ReadAsStringAsync();
            var envelope = """
                {"candidates":[{"content":{"parts":[{"text":"{\"source_language\":\"en\",\"translation\":\"Olá\"}"}]}}]}
                """;
            return JsonResponse(envelope);
        });
        var provider = new GeminiProvider(new HttpClient(handler), "key-123");
        var request = new TranslationRequest("Hello", null, new Language("pt-BR"));

        var result = await provider.TranslateAsync(request);

        Assert.Equal("Olá", result.TranslatedText);
        Assert.Equal("en", result.SourceLanguage.Code);
        Assert.Equal("gemini", result.ProviderId);
        Assert.Equal("key-123", captured!.Headers.GetValues("x-goog-api-key").Single());
        Assert.Contains("generateContent", captured.RequestUri!.ToString());
        Assert.Contains("\"source_language\"", body);
        Assert.Contains("Hello", body);
    }

    [Fact]
    public async Task TranslateImageAsync_SendsInlineImageAndReturnsResult()
    {
        HttpRequestMessage? captured = null;
        string? body = null;
        var handler = new StubHandler(async request =>
        {
            captured = request;
            body = await request.Content!.ReadAsStringAsync();
            var envelope = """
                {"candidates":[{"content":{"parts":[{"text":"{\"source_language\":\"en\",\"translation\":\"Olá\"}"}]}}]}
                """;
            return JsonResponse(envelope);
        });
        var provider = new GeminiProvider(new HttpClient(handler), "key-123");
        var data = new byte[] { 1, 2, 3 };
        var request = new ImageTranslationRequest(data, "image/png", new Language("pt-BR"))
        {
            SourceLanguage = new Language("en"),
        };

        var result = await provider.TranslateImageAsync(request);

        Assert.Equal("Olá", result.TranslatedText);
        Assert.Equal("gemini", result.ProviderId);
        Assert.Contains("\"mime_type\":\"image/png\"", body);
        Assert.Contains(Convert.ToBase64String(data), body);
        Assert.Contains("Extract all visible text", body);
        Assert.Contains("The source language is en", body);
        Assert.Contains("pt-BR", body);
        Assert.Equal("key-123", captured!.Headers.GetValues("x-goog-api-key").Single());
    }

    [Fact]
    public async Task TranslateAsync_UsesExplicitSourceLanguage()
    {
        string? body = null;
        var handler = new StubHandler(async request =>
        {
            body = await request.Content!.ReadAsStringAsync();
            return JsonResponse("""
                {"candidates":[{"content":{"parts":[{"text":"{\"source_language\":\"ja\",\"translation\":\"Bonjour\"}"}]}}]}
                """);
        });
        var provider = new GeminiProvider(new HttpClient(handler), "key-123");

        await provider.TranslateAsync(new TranslationRequest("こんにちは", new Language("ja"), new Language("fr")));

        Assert.Contains("Translate the text from ja into fr", body);
    }

    [Fact]
    public async Task TranslateAsync_DescribesQuotaError()
    {
        var handler = new StubHandler(_ => Task.FromResult(new HttpResponseMessage((HttpStatusCode)429)));
        var provider = new GeminiProvider(new HttpClient(handler), "key-123");
        var request = new TranslationRequest("Hello", null, new Language("pt-BR"));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => provider.TranslateAsync(request));

        Assert.Contains("quota", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task TranslateAsync_RejectsTruncatedTranslation()
    {
        var handler = new StubHandler(_ => Task.FromResult(JsonResponse("""
            {"candidates":[{"finishReason":"MAX_TOKENS"}]}
            """)));
        var provider = new GeminiProvider(new HttpClient(handler), "key-123");

        var error = await Assert.ThrowsAsync<TranslationException>(() =>
            provider.TranslateAsync(new TranslationRequest("Hello", null, new Language("pt-BR"))));

        Assert.Contains("output limit", error.Message);
    }

    [Fact]
    public async Task TranslateAsync_ThrowsOnMalformedEnvelope()
    {
        var handler = new StubHandler(_ => Task.FromResult(JsonResponse("""{"unexpected":true}""")));
        var provider = new GeminiProvider(new HttpClient(handler), "key-123");
        var request = new TranslationRequest("Hello", null, new Language("pt-BR"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => provider.TranslateAsync(request));
    }

    [Fact]
    public void Constructor_RejectsEmptyKey()
    {
        Assert.Throws<ArgumentException>(() => new GeminiProvider(new HttpClient(), " "));
    }

    private static HttpResponseMessage JsonResponse(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}
