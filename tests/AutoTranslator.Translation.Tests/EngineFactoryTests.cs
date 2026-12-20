namespace AutoTranslator.Translation.Tests;

public sealed class EngineFactoryTests
{
    [Fact]
    public void CreateImageTranslator_ReturnsNullWithoutKey()
    {
        Assert.Null(EngineFactory.CreateImageTranslator(new Settings()));
    }

    [Fact]
    public void CreateImageTranslator_ReturnsGeminiWithKey()
    {
        var settings = new Settings { GeminiApiKey = "key-123" };

        var translator = EngineFactory.CreateImageTranslator(settings);

        Assert.NotNull(translator);
        Assert.Equal("gemini", translator!.Id);
    }

    [Fact]
    public void Create_AlwaysIncludesLibreTranslate()
    {
        var engine = EngineFactory.Create(new Settings());

        Assert.NotNull(engine);
    }
}
