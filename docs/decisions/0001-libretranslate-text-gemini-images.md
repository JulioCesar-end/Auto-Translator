# ADR-0001: LibreTranslate for text, Gemini for images and fallback

**Date**: 2026-12-20
**Status**: Accepted

The image workflow was updated by [ADR-0004](0004-local-ocr.md).

## Context

The product translates two kinds of input: text copied to the clipboard and text inside screenshots. The original roadmap assumed a single classic machine-translation provider. Constraints from the design interview: no paid services and no credit cards, text should keep working without internet, and screenshots must be read without a local OCR pipeline. Candidates researched on 2026-12-20:

- **Single paid LLM** (OpenAI): best quality everywhere, but requires a card and a per-call budget — rejected.
- **Single free LLM** (Gemini): covers both inputs, but the free tier is rate-limited (≈ 20–500 requests/day) and its terms allow content review; using it for every copy would burn quota on trivial copies.
- **Cloud classic MT** (DeepL, Google Translate): free tiers require a card or are too limited.
- **Local MT (LibreTranslate)**: free, offline, private, no key; output is literal and the service must be running (Docker).
- **Gemini vision for images**: the only free path that reads screenshots well. Local OCR was rejected: Windows.Media.Ocr needs per-language packs and is weak on small/stylized UI text; Tesseract's .NET package is in maintenance mode and needs preprocessing.

## Decision

- Text copied to the clipboard goes to **LibreTranslate running locally** (Docker, port 5000) as the primary provider, with `source:"auto"` for language detection.
- If LibreTranslate is unreachable, the engine falls back to **Gemini** and the result is labeled as cloud.
- Screenshots go to **Gemini vision** in one call (extract + translate); there is no local OCR component.
- The Gemini model is a setting; default `gemini-3.5-flash-lite`. The Gemini key lives in Windows Credential Manager (ADR-0003).
- Everything stays on free tiers: no credit card anywhere.

## Rationale

- Text — the frequent path — is free, offline and private; the free-tier quota and privacy terms only apply when a cloud call is deliberately triggered.
- Gemini is the only free candidate with acceptable screenshot quality, and one call replaces an entire OCR pipeline.
- The engine already falls back between providers, so availability costs nothing extra.
- Keeping the model configurable defends against Google's frequent model churn.

## Consequences

- Text quality is literal (LibreTranslate) — accepted as the trade for free and offline translation.
- LibreTranslate must be running: the app health-checks it and shows setup instructions; Docker is the documented path.
- Images and the fallback need internet; Gemini free-tier content may be reviewed under Google's terms — the manual trigger keeps sends deliberate.
- HTTP 429 responses need a friendly daily-quota message (resets midnight Pacific).
- Two provider integrations to maintain instead of one; both sit behind `ITranslationProvider`, so either can be replaced later.
