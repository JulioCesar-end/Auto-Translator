# ADR-0001: LLM-first translation with model vision instead of local OCR

**Date**: 2026-12-20
**Status**: Accepted

## Context

The roadmap called for a "first translation provider" (classic machine-translation APIs) and a separate language-detection step. The product direction expanded: translate copied text **and** text inside screenshots. That raises two questions: which translation backend, and how to read screenshots. Candidates researched on 2026-12-20:

- **Classic MT APIs** (DeepL, Google Translate): mature and cheap, but no image path and a second integration for AI-style quality.
- **Windows.Media.Ocr**: free and offline, requires per-language OCR packs, weak on small/stylized UI text, forces a two-step pipeline (OCR → translate) with extra code.
- **Tesseract**: free and offline, .NET package effectively in maintenance mode, needs preprocessing on screenshots, weakest of the candidates for UI captures.
- **Model vision**: one call reads and translates the image; internet required; per-call cost.

## Decision

- OpenAI is the first provider, behind the existing `ITranslationProvider` contract.
- Screenshots go directly to the model (extract + translate in one call); there is no local OCR component.
- The model name is a setting; the default is `gpt-6-luna`.
- Internet is required for translation; source-language detection happens in the prompt (no separate detection step in v1).

## Rationale

- One integration covers text and images: no OCR language packs, native interop, or preprocessing.
- Model vision has the best quality of the candidates on UI screenshots and stylized text.
- Cost at personal volume is ≈ US$ 0.03–0.05 per month.
- The provider contract keeps classic MT (DeepL/Google) addable later as a fallback.

## Consequences

- Minimal code, best image quality, single key and SDK.
- The manual trigger from ADR-0002 means data leaves the machine only on demand.
- Internet is mandatory; text and screenshots are sent to OpenAI when a translation is triggered.
- Per-call cost and non-deterministic output (structured output plus a retry UI mitigate this).
- Model deprecations move fast (for example, `gpt-4o-mini` shuts down 2027-01-14): the model name must stay configurable.
