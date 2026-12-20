using System.Text.Json;

namespace AutoTranslator.Translation;

public sealed class Settings
{
    public string Provider { get; set; } = "libretranslate";

    public string LibreTranslateEndpoint { get; set; } = "http://127.0.0.1:5000";

    public string GeminiApiKey { get; set; } = string.Empty;

    public string GeminiModel { get; set; } = GeminiProvider.DefaultModel;

    public string TargetLanguage { get; set; } = "pt-BR";

    public async Task LoadAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        var loaded = await JsonSerializer.DeserializeAsync<Settings>(stream, JsonOptions, cancellationToken);
        if (loaded is null)
        {
            throw new JsonException("Settings file is empty.");
        }

        Provider = loaded.Provider;
        LibreTranslateEndpoint = loaded.LibreTranslateEndpoint;
        GeminiApiKey = loaded.GeminiApiKey;
        GeminiModel = loaded.GeminiModel;
        TargetLanguage = loaded.TargetLanguage;
    }

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
}
