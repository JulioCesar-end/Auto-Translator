# Gemini

**Provider ID**: `gemini`

Google's Gemini API provides the fallback for text and the optional **Usar Gemini** image action in the desktop app.

## Supported languages and limits

- Requests include the target language tag and the selected source language tag when provided. In automatic mode, the model detects the source and returns it as `source_language`.
- Free-tier rate limits (per project, as of Dec 2026): `gemini-3.5-flash-lite` ≈ 10–15 requests/min and ≈ 500/day; `gemini-3.8-flash` ≈ 5/day and 20/day — the reason Flash-Lite is the default.
- Exceeding the limit returns HTTP 429; the provider reports it as a daily-quota message (resets midnight Pacific).
- Vision (image input) is included on the free tier.

## Core implementation

- Layer: infrastructure, `AutoTranslator.Translation`.
- `src/AutoTranslator.Translation/GeminiProvider.cs` implements `ITranslationProvider` and `IImageTranslationProvider` (`AutoTranslator.Core`).
- Text and image calls share one request path: structured JSON output (`responseMimeType` + `responseSchema`), images sent as `inline_data` with base64 content.
- Registered by `EngineFactory.Create` only when a key is configured, after LibreTranslate; `EngineFactory.CreateImageTranslator` exposes the vision path to the GUI.
- Plain REST (`POST .../v1beta/models/{model}:generateContent`) with structured JSON output — no SDK dependency.

## Configuration and credentials

- `GeminiApiKey` — the key from AI Studio (`aistudio.google.com` → Get API key). No credit card required.
- `GeminiModel` — default `gemini-3.5-flash-lite`; configurable because Google retires model names frequently.
- The GUI accepts the key in **Configurações** and stores it in Windows Credential Manager (ADR-0003). The CLI reads it from settings, which must stay out of the repository.

## Caching and retry behavior

- No retries inside the provider; the engine falls back to the next provider on failure.
- No caching in v1.

## Persistence behavior

- Nothing stored between runs; only the key persists (Credential Manager in the GUI).

## Known gotchas

- Model names churn: dozens retired since 2024; always keep the model setting overridable and check Google's deprecation page.
- Free-tier terms: Google may use content to improve its products and human reviewers may read it — the manual trigger keeps sends deliberate (ADR-0001).
- Rate limits are per project, not per key; extra keys do not raise them.
- Structured output uses `responseMimeType: "application/json"` (lowercase) plus `responseSchema`.

## Verification checklist

- [ ] Translates a short sample from source to target (valid key, JSON `translation` parsed)
- [ ] Handles the provider's error responses gracefully (429 → quota message, 401/403 → key message)
- [ ] Falls back to the next provider on failure (unplug LibreTranslate, translate, expect the Gemini notice)
- [ ] Reads and translates a screenshot (clipboard capture and open file)
