using System.Text.Json;
using AutoTranslator.Core;

namespace AutoTranslator.Translation;

public static class CommandArguments
{
    public static async Task<string?> LoadSettingsAsync(string[] args, Settings settings)
    {
        foreach (var argument in args)
        {
            if (!argument.StartsWith("--settings=", StringComparison.Ordinal))
            {
                continue;
            }

            var path = argument["--settings=".Length..];
            try
            {
                await settings.LoadAsync(path, CancellationToken.None);
            }
            catch (Exception exception) when (exception is IOException
                or UnauthorizedAccessException
                or JsonException
                or NotSupportedException)
            {
                return $"Could not read settings: {exception.Message}";
            }
        }

        return null;
    }

    public static async Task<(string Text, string? Source, string Target)> ReadInputAsync(
        string[] args,
        CancellationToken cancellationToken)
    {
        string? source = null;
        var target = "pt-BR";
        var positional = new List<string>();

        for (var index = 0; index < args.Length; index++)
        {
            var argument = args[index];
            if (argument == "--to" && index + 1 < args.Length)
            {
                target = args[++index];
            }
            else if (argument == "--from" && index + 1 < args.Length)
            {
                source = args[++index];
            }
            else if (argument.StartsWith("--settings=", StringComparison.Ordinal))
            {
            }
            else if (argument.StartsWith("--", StringComparison.Ordinal))
            {
                throw new ArgumentException($"Unknown option: {argument}");
            }
            else
            {
                positional.Add(argument);
            }
        }

        if (positional.Count == 0)
        {
            throw new ArgumentException("Provide a file path or text to translate.");
        }

        return (await ReadTextAsync(positional, cancellationToken), source, target);
    }

    private static async Task<string> ReadTextAsync(IReadOnlyList<string> positional, CancellationToken cancellationToken)
    {
        if (positional.Count == 1)
        {
            var input = positional[0];
            if (File.Exists(input))
            {
                return await File.ReadAllTextAsync(input, cancellationToken);
            }

            if (LooksLikePath(input))
            {
                throw new FileNotFoundException($"Input file not found: {input}");
            }

            return input;
        }

        return string.Join(' ', positional);
    }

    private static bool LooksLikePath(string input) =>
        input.Contains(Path.DirectorySeparatorChar) ||
        input.Contains(Path.AltDirectorySeparatorChar) ||
        (!input.Any(char.IsWhiteSpace) && Path.HasExtension(input));
}
