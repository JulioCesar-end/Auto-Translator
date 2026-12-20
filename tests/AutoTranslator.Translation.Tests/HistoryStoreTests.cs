using AutoTranslator.Core;

namespace AutoTranslator.Translation.Tests;

public sealed class HistoryStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        $"autotranslator-tests-{Guid.NewGuid():N}");

    private string PathFor(string name) => Path.Combine(_directory, name);

    [Fact]
    public async Task AddAsync_PersistsAndReturnsNewestFirst()
    {
        var store = new HistoryStore(PathFor("history.json"));

        await store.AddAsync(new HistoryEntry(new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero), "Hello", "Olá", "libretranslate"));
        await store.AddAsync(new HistoryEntry(new DateTimeOffset(2026, 1, 2, 10, 0, 0, TimeSpan.Zero), "World", "Mundo", "gemini"));

        var entries = await store.LoadAsync();
        Assert.Equal(2, entries.Count);
        Assert.Equal("World", entries[0].Original);
        Assert.Equal("gemini", entries[0].ProviderId);
    }

    [Fact]
    public async Task ClearAsync_RemovesAllEntries()
    {
        var store = new HistoryStore(PathFor("history.json"));
        await store.AddAsync(new HistoryEntry(DateTimeOffset.Now, "Hello", "Olá", "libretranslate"));

        await store.ClearAsync();

        Assert.Empty(await store.LoadAsync());
    }

    [Fact]
    public async Task LoadAsync_ReturnsEmptyWhenFileIsMissing()
    {
        var store = new HistoryStore(PathFor("missing.json"));

        Assert.Empty(await store.LoadAsync());
    }

    [Fact]
    public async Task LoadAsync_ReturnsEmptyOnCorruptFile()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(PathFor("history.json"), "{not json");

        var store = new HistoryStore(PathFor("history.json"));

        Assert.Empty(await store.LoadAsync());
    }

    [Fact]
    public async Task AddAsync_KeepsOnlyTheMostRecentEntries()
    {
        var store = new HistoryStore(PathFor("history.json"));
        for (var index = 0; index < 205; index++)
        {
            await store.AddAsync(new HistoryEntry(DateTimeOffset.Now, $"t{index}", "x", "libretranslate"));
        }

        var entries = await store.LoadAsync();

        Assert.Equal(200, entries.Count);
        Assert.Equal("t204", entries[0].Original);
        Assert.Equal("t5", entries[^1].Original);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
