namespace AutoTranslator.Translation;

public sealed class LibreTranslateUnavailableException(Uri endpoint, Exception innerException)
    : Exception($"Could not reach LibreTranslate at {endpoint.GetLeftPart(UriPartial.Authority)}.", innerException)
{
    public string Address { get; } = endpoint.GetLeftPart(UriPartial.Authority);
}
