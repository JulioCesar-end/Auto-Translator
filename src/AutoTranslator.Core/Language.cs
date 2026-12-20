namespace AutoTranslator.Core;

public sealed record Language
{
    public Language(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        Code = code;
    }

    public string Code { get; }
}
