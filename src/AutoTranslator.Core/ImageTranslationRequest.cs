namespace AutoTranslator.Core;

public sealed record ImageTranslationRequest(byte[] Data, string MimeType, Language TargetLanguage);
