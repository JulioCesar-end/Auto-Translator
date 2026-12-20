namespace AutoTranslator.Core;

public sealed record HistoryEntry(DateTimeOffset At, string Original, string Translation, string ProviderId);
