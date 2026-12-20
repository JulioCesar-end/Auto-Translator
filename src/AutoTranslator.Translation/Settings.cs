using System.Text.Json;

namespace AutoTranslator.Translation;

public sealed class Settings
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public string Provider { get; set; } = "libretranslate";

    public string LibreTranslateEndpoint { get; set; } = "http://127.0.0.1:5000";

    public string GeminiApiKey { get; set; } = string.Empty;

    public string GeminiModel { get; set; } = GeminiProvider.DefaultModel;

    public string TargetLanguage { get; set; } = "pt-BR";

    public string Theme { get; set; } = "light";

    public bool ShowNotifications { get; set; } = true;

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
        Theme = loaded.Theme;
        ShowNotifications = loaded.ShowNotifications;
    }

    public async Task SaveAsync(string path, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, this, JsonOptions, cancellationToken);
    }

    public Settings CopyWithGeminiKey(string key) => new()
    {
        Provider = Provider,
        LibreTranslateEndpoint = LibreTranslateEndpoint,
        GeminiApiKey = key,
        GeminiModel = GeminiModel,
        TargetLanguage = TargetLanguage,
        Theme = Theme,
        ShowNotifications = ShowNotifications,
    };
}
