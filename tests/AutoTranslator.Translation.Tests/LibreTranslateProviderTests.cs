using System.Net;
using System.Text;
using AutoTranslator.Core;

namespace AutoTranslator.Translation.Tests;

public sealed class LibreTranslateProviderTests
{
    [Fact]
    public async Task TranslateAsync_PostsPayloadAndReturnsResult()
    {
        HttpRequestMessage? captured = null;
        string? body = null;
        var handler = new StubHandler(async request =>
        {
            captured = request;
            body = await request.Content!.ReadAsStringAsync();
            return JsonResponse("""{"translatedText":"Olá","detectedLanguage":{"language":"en","confidence":90}}""");
        });
        var provider = new LibreTranslateProvider(new HttpClient(handler));
        var request = new TranslationRequest("Hello", null, new Language("pt-BR"));

        var result = await provider.TranslateAsync(request);

        Assert.Equal("Olá", result.TranslatedText);
        Assert.Equal("en", result.SourceLanguage.Code);
        Assert.Equal("libretranslate", result.ProviderId);
        Assert.Equal(HttpMethod.Post, captured!.Method);
        Assert.Contains("\"q\":\"Hello\"", body);
        Assert.Contains("\"source\":\"auto\"", body);
        Assert.Contains("\"target\":\"pb\"", body);
    }

    [Fact]
    public async Task TranslateAsync_PreservesTraditionalChineseOnBothSides()
    {
        string? body = null;
        var handler = new StubHandler(async request =>
        {
            body = await request.Content!.ReadAsStringAsync();
            return JsonResponse("""{"translatedText":"你好"}""");
        });
        var provider = new LibreTranslateProvider(new HttpClient(handler));

        await provider.TranslateAsync(new TranslationRequest("你好", new Language("zh-Hant-HK"), new Language("zh-TW")));

        Assert.Contains("\"source\":\"zt\"", body);
        Assert.Contains("\"target\":\"zt\"", body);
    }

    [Fact]
    public async Task TranslateAsync_ReportsUnavailableEndpointOnConnectionError()
    {
        var connectionError = new HttpRequestException(HttpRequestError.ConnectionError);
        var handler = new StubHandler(_ => Task.FromException<HttpResponseMessage>(connectionError));
        var provider = new LibreTranslateProvider(new HttpClient(handler));
        var request = new TranslationRequest("Hello", null, new Language("pt-BR"));

        var error = await Assert.ThrowsAsync<LibreTranslateUnavailableException>(() => provider.TranslateAsync(request));

        Assert.Equal("http://127.0.0.1:5000", error.Address);
        Assert.Same(connectionError, error.InnerException);
    }

    [Fact]
    public async Task TranslateAsync_ThrowsOnHttpError()
    {
        var handler = new StubHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)));
        var provider = new LibreTranslateProvider(new HttpClient(handler));
        var request = new TranslationRequest("Hello", null, new Language("pt-BR"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => provider.TranslateAsync(request));
    }

    [Fact]
    public async Task TranslateAsync_ThrowsWhenTranslatedTextMissing()
    {
        var handler = new StubHandler(_ => Task.FromResult(JsonResponse("""{"foo":"bar"}""")));
        var provider = new LibreTranslateProvider(new HttpClient(handler));
        var request = new TranslationRequest("Hello", null, new Language("pt-BR"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => provider.TranslateAsync(request));
    }

    private static HttpResponseMessage JsonResponse(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}
