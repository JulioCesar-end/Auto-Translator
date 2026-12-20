using System.Text.Json;
using AutoTranslator.Core;

namespace AutoTranslator.Translation;

public sealed class HistoryStore
{
    private const int MaxEntries = 200;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly string _path;

    public HistoryStore(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _path = path;
    }

    public async Task<IReadOnlyList<HistoryEntry>> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_path))
        {
            return Array.Empty<HistoryEntry>();
        }

        try
        {
            await using var stream = File.OpenRead(_path);
            var entries = await JsonSerializer.DeserializeAsync<List<HistoryEntry>>(stream, JsonOptions, cancellationToken);
            return entries ?? new List<HistoryEntry>();
        }
        catch (JsonException)
        {
            return Array.Empty<HistoryEntry>();
        }
    }

    public async Task AddAsync(HistoryEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var entries = (await LoadAsync(cancellationToken)).ToList();
        entries.Insert(0, entry);
        if (entries.Count > MaxEntries)
        {
            entries = entries.Take(MaxEntries).ToList();
        }

        await SaveAsync(entries, cancellationToken);
    }

    public Task ClearAsync(CancellationToken cancellationToken = default) =>
        SaveAsync(new List<HistoryEntry>(), cancellationToken);

    private async Task SaveAsync(List<HistoryEntry> entries, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var stream = File.Create(_path);
        await JsonSerializer.SerializeAsync(stream, entries, JsonOptions, cancellationToken);
    }
}
