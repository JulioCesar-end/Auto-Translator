using AutoTranslator.Core;

namespace AutoTranslator.Translation;

public sealed class TranslationEngine
{
    private readonly IReadOnlyList<ITranslationProvider> _providers;

    public TranslationEngine(IEnumerable<ITranslationProvider> providers)
    {
        ArgumentNullException.ThrowIfNull(providers);
        _providers = providers.ToList();
        if (_providers.Count == 0)
        {
            throw new ArgumentException("At least one provider is required.", nameof(providers));
        }
    }

    public async Task<TranslationResult> TranslateAsync(
        TranslationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var failures = new List<Exception>();

        foreach (var provider in _providers)
        {
            try
            {
                var result = await provider.TranslateAsync(request, cancellationToken);
                if (result is null)
                {
                    throw new TranslationException($"Provider '{provider.Id}' returned no result.");
                }

                return result;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                failures.Add(exception);
            }
        }

        throw new TranslationException(
            $"All {_providers.Count} provider(s) failed.",
            new AggregateException(failures));
    }
}
