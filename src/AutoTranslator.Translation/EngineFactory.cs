using AutoTranslator.Core;

namespace AutoTranslator.Translation;

public static class EngineFactory
{
    public static TranslationEngine Create(Settings settings)
    {
        var providers = new List<ITranslationProvider>
        {
            new LibreTranslateProvider(new HttpClient(), settings.LibreTranslateEndpoint),
        };

        var gemini = CreateGemini(settings);
        if (gemini is not null)
        {
            providers.Add(gemini);
        }

        return new TranslationEngine(providers);
    }

    public static IImageTranslationProvider? CreateImageTranslator(Settings settings) =>
        CreateGemini(settings);

    private static GeminiProvider? CreateGemini(Settings settings) =>
        string.IsNullOrWhiteSpace(settings.GeminiApiKey)
            ? null
            : new GeminiProvider(new HttpClient(), settings.GeminiApiKey, settings.GeminiModel);
}
