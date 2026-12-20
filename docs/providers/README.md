# Translation providers

Each provider gets its own document in this folder: `<provider-name>.md`.

Create the doc **in the same PR** that adds or changes the provider (see [CONTRIBUTING.md](../../CONTRIBUTING.md) → Documentation updates).

## Provider checklist

Every provider doc must cover:

- **Provider ID(s)** — the identifier used in configuration and code
- **Supported languages and limits** — character/word limits, rate limits, pricing notes
- **Core implementation** — which layer and files implement it
- **Configuration and credentials** — which settings exist, where secrets come from (never commit secrets)
- **Caching and retry behavior** — timeouts, retries, fallback to another provider
- **Persistence behavior** — what, if anything, is stored between runs
- **Known gotchas**
- **Verification checklist** — how to confirm the provider works manually

## Doc template

```markdown
# <Provider name>

**Provider ID**: `<id>`

## Supported languages and limits

## Core implementation

## Configuration and credentials

## Caching and retry behavior

## Persistence behavior

## Known gotchas

## Verification checklist

- [ ] Translates a short sample from source to target
- [ ] Handles the provider's error responses gracefully
- [ ] Falls back to the next provider on failure
```

## Existing providers

| Provider | Doc | Status |
|---|---|---|
| LibreTranslate | [libretranslate.md](libretranslate.md) | Implemented (primary text) |
| Gemini | [gemini.md](gemini.md) | Implemented (text fallback + screenshot vision) |
