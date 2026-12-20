namespace AutoTranslator.Core;

public interface IImageTranslationProvider
{
    string Id { get; }

    Task<TranslationResult> TranslateImageAsync(
        ImageTranslationRequest request,
        CancellationToken cancellationToken = default);
}
