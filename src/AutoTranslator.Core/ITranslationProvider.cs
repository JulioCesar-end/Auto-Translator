namespace AutoTranslator.Core;

public interface ITranslationProvider
{
    string Id { get; }

    Task<TranslationResult> TranslateAsync(TranslationRequest request, CancellationToken cancellationToken = default);
}
