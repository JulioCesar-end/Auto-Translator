namespace AutoTranslator.Core;

public sealed record TranslationRequest(string Text, Language? SourceLanguage, Language TargetLanguage);
