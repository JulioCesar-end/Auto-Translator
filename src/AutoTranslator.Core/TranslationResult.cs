namespace AutoTranslator.Core;

public sealed record TranslationResult(string TranslatedText, Language SourceLanguage, string ProviderId);
