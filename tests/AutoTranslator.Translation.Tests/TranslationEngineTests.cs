using AutoTranslator.Core;

namespace AutoTranslator.Translation.Tests;

public class TranslationEngineTests
{
    [Fact]
    public async Task TranslateAsync_ReturnsResultFromFirstProvider()
    {
        var request = new TranslationRequest("Hello", null, new Language("pt-BR"));
        var expected = new TranslationResult("Olá", new Language("en"), "first");
        var engine = new TranslationEngine(new[] { new StubProvider("first", _ => expected) });

        var result = await engine.TranslateAsync(request);

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task TranslateAsync_FallsBackWhenProviderFails()
    {
        var request = new TranslationRequest("Hello", null, new Language("pt-BR"));
        var expected = new TranslationResult("Olá", new Language("en"), "second");
        var providers = new ITranslationProvider[]
        {
            new StubProvider("first", _ => throw new InvalidOperationException("first failed")),
            new StubProvider("second", _ => expected),
        };
        var engine = new TranslationEngine(providers);

        var result = await engine.TranslateAsync(request);

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task TranslateAsync_ThrowsWhenAllProvidersFail()
    {
        var request = new TranslationRequest("Hello", null, new Language("pt-BR"));
        var providers = new ITranslationProvider[]
        {
            new StubProvider("first", _ => throw new InvalidOperationException("first failed")),
            new StubProvider("second", _ => throw new InvalidOperationException("second failed")),
        };
        var engine = new TranslationEngine(providers);

        var exception = await Assert.ThrowsAsync<TranslationException>(
            () => engine.TranslateAsync(request));

        Assert.IsType<AggregateException>(exception.InnerException);
    }

    [Fact]
    public async Task TranslateAsync_FallsBackWhenProviderReturnsNull()
    {
        var request = new TranslationRequest("Hello", null, new Language("pt-BR"));
        var expected = new TranslationResult("Olá", new Language("en"), "second");
        var providers = new ITranslationProvider[]
        {
            new StubProvider("first", _ => null!),
            new StubProvider("second", _ => expected),
        };
        var engine = new TranslationEngine(providers);

        var result = await engine.TranslateAsync(request);

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task TranslateAsync_FallsBackWhenProviderTimesOut()
    {
        var request = new TranslationRequest("Hello", null, new Language("pt-BR"));
        var expected = new TranslationResult("Olá", new Language("en"), "second");
        var providers = new ITranslationProvider[]
        {
            new StubProvider("first", _ => throw new TaskCanceledException()),
            new StubProvider("second", _ => expected),
        };
        var engine = new TranslationEngine(providers);

        var result = await engine.TranslateAsync(request);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void Constructor_ThrowsWhenNoProvidersGiven()
    {
        Assert.Throws<ArgumentException>(
            () => new TranslationEngine(Array.Empty<ITranslationProvider>()));
    }

    private sealed class StubProvider(string id, Func<TranslationRequest, TranslationResult> translate)
        : ITranslationProvider
    {
        public string Id { get; } = id;

        public Task<TranslationResult> TranslateAsync(
            TranslationRequest request,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(translate(request));
        }
    }
}
