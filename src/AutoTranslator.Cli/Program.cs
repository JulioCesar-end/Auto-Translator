using AutoTranslator.Core;
using AutoTranslator.Translation;

if (args.Length == 0 || args[0] is "-h" or "--help")
{
    Console.WriteLine("Usage: autotranslator [--settings <file>] [--from <language>] [--to <language>] <text or file>");
    return args.Length == 0 ? 1 : 0;
}

var settings = new Settings();
var settingsError = await CommandArguments.LoadSettingsAsync(args, settings);
if (settingsError is not null)
{
    Console.Error.WriteLine(settingsError);
    return 1;
}

try
{
    var (text, sourceCode, targetCode) = await CommandArguments.ReadInputAsync(args, CancellationToken.None);
    var request = new TranslationRequest(
        text,
        sourceCode is null ? null : new Language(sourceCode),
        new Language(targetCode));

    var engine = EngineFactory.Create(settings);
    var result = await engine.TranslateAsync(request);
    Console.WriteLine(result.TranslatedText);

    if (result.ProviderId != settings.Provider)
    {
        Console.Error.WriteLine($"Translated via {result.ProviderId}; {settings.Provider} was unavailable.");
        return 2;
    }

    return 0;
}
catch (Exception exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}
