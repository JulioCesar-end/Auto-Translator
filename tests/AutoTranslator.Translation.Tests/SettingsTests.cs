namespace AutoTranslator.Translation.Tests;

public sealed class SettingsTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        $"autotranslator-tests-{Guid.NewGuid():N}");

    private string PathFor(string name) => Path.Combine(_directory, name);

    [Fact]
    public async Task SaveAndLoad_RoundTripsAllValues()
    {
        var settings = new Settings
        {
            TargetLanguage = "en",
            LibreTranslateEndpoint = "http://127.0.0.1:6000",
            GeminiModel = "gemini-4-hydrogen",
            ShowNotifications = false,
        };

        await settings.SaveAsync(PathFor("settings.json"), CancellationToken.None);
        var loaded = new Settings();
        await loaded.LoadAsync(PathFor("settings.json"), CancellationToken.None);

        Assert.Equal("en", loaded.TargetLanguage);
        Assert.Equal("http://127.0.0.1:6000", loaded.LibreTranslateEndpoint);
        Assert.Equal("gemini-4-hydrogen", loaded.GeminiModel);
        Assert.False(loaded.ShowNotifications);
    }

    [Fact]
    public async Task LoadAsync_ThrowsWhenFileIsMissing()
    {
        Directory.CreateDirectory(_directory);
        var settings = new Settings();

        await Assert.ThrowsAsync<FileNotFoundException>(
            () => settings.LoadAsync(PathFor("missing.json"), CancellationToken.None));
    }

    [Fact]
    public void CopyWithGeminiKey_KeepsOtherValuesAndSetsKey()
    {
        var settings = new Settings { TargetLanguage = "en", ShowNotifications = false };

        var copy = settings.CopyWithGeminiKey("secret");

        Assert.Equal("secret", copy.GeminiApiKey);
        Assert.Equal("en", copy.TargetLanguage);
        Assert.False(copy.ShowNotifications);
        Assert.Equal(string.Empty, settings.GeminiApiKey);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
