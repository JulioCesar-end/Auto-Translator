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

        if (!string.IsNullOrWhiteSpace(settings.GeminiApiKey))
        {
            providers.Add(new GeminiProvider(new HttpClient(), settings.GeminiApiKey, settings.GeminiModel));
        }

        return new TranslationEngine(providers);
    }
}
