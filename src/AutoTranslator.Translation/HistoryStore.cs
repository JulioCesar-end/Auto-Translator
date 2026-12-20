using System.Text.Json;
using AutoTranslator.Core;

namespace AutoTranslator.Translation;

public sealed class HistoryStore
{
    private const int MaxEntries = 200;
    private static readonly TimeSpan Retention = TimeSpan.FromHours(2);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly string _path;
    private readonly SemaphoreSlim _access = new(1, 1);

    public HistoryStore(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _path = path;
    }

    public async Task<IReadOnlyList<HistoryEntry>> LoadAsync(CancellationToken cancellationToken = default)
    {
        await _access.WaitAsync(cancellationToken);
        try
        {
            return await ReadEntriesAsync(cancellationToken);
        }
        finally
        {
            _access.Release();
        }
    }

    private async Task<IReadOnlyList<HistoryEntry>> ReadEntriesAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_path))
        {
            return Array.Empty<HistoryEntry>();
        }

        try
        {
            await using var stream = File.OpenRead(_path);
            var entries = await JsonSerializer.DeserializeAsync<List<HistoryEntry>>(stream, JsonOptions, cancellationToken);
            if (entries is null)
            {
                return Array.Empty<HistoryEntry>();
            }

            var cutoff = DateTimeOffset.UtcNow - Retention;
            var recent = entries.Where(entry => entry.At >= cutoff).ToList();
            if (recent.Count != entries.Count)
            {
                await stream.DisposeAsync();
                await SaveAsync(recent, cancellationToken);
            }

            return recent;
        }
        catch (JsonException)
        {
            return Array.Empty<HistoryEntry>();
        }
    }

    public async Task AddAsync(HistoryEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (entry.At < DateTimeOffset.UtcNow - Retention)
        {
            return;
        }

        await _access.WaitAsync(cancellationToken);
        try
        {
            var entries = (await ReadEntriesAsync(cancellationToken)).Take(MaxEntries - 1).ToList();
            entries.Insert(0, entry);
            await SaveAsync(entries, cancellationToken);
        }
        finally
        {
            _access.Release();
        }
    }

    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        await _access.WaitAsync(cancellationToken);
        try
        {
            await SaveAsync(new List<HistoryEntry>(), cancellationToken);
        }
        finally
        {
            _access.Release();
        }
    }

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
