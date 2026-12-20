using System.IO;
using System.Text.Json;
using System.Windows;
using AutoTranslator.Translation;

namespace AutoTranslator.Gui;

public static class ThemeManager
{
    private const string LightTheme = "Themes/Light.xaml";
    private const string DarkTheme = "Themes/Dark.xaml";

    public static string Current { get; private set; } = "light";

    public static void ApplyFromSettings(string path)
    {
        var theme = "light";
        if (File.Exists(path))
        {
            try
            {
                var settings = JsonSerializer.Deserialize<Settings>(
                    File.ReadAllText(path), new JsonSerializerOptions(JsonSerializerDefaults.Web));
                if (settings is not null)
                {
                    theme = settings.Theme;
                }
            }
            catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
            {
            }
        }

        Apply(theme);
    }

    public static void Apply(string theme)
    {
        var target = theme == "dark" ? DarkTheme : LightTheme;
        var dictionaries = Application.Current.Resources.MergedDictionaries;
        var existing = FindTheme(dictionaries);
        if (existing is not null && existing.Source is not null &&
            existing.Source.OriginalString.EndsWith(target, StringComparison.OrdinalIgnoreCase))
        {
            Current = theme == "dark" ? "dark" : "light";
            return;
        }

        var replacement = new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/BMTranslator;component/{target}", UriKind.Absolute),
        };

        if (existing is null)
        {
            dictionaries.Insert(0, replacement);
        }
        else
        {
            dictionaries[dictionaries.IndexOf(existing)] = replacement;
        }

        Current = theme == "dark" ? "dark" : "light";
    }

    private static ResourceDictionary? FindTheme(IEnumerable<ResourceDictionary> dictionaries) =>
        dictionaries.FirstOrDefault(dictionary =>
            dictionary.Source is not null &&
            dictionary.Source.OriginalString.Contains("Themes/", StringComparison.OrdinalIgnoreCase) &&
            (dictionary.Source.OriginalString.Contains("Light.xaml", StringComparison.OrdinalIgnoreCase) ||
             dictionary.Source.OriginalString.Contains("Dark.xaml", StringComparison.OrdinalIgnoreCase)));
}
