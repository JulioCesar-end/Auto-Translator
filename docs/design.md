# Product design — clipboard and screenshot translation

> Result of the design interview held on 2026-12-20. Living document: update it when a decision below changes; significant changes require a new ADR (see [decisions/](decisions/README.md)).

## Vision

Detect text copied to the clipboard or present in screenshots automatically, recognize it, and translate it into the app's default language on demand.

## Decisions

| # | Question | Decision |
|---|---|---|
| 1 | Platform | Windows 10 and 11 only |
| 2 | Product shape | Tray application running in the background; the CLI stays on the same engine |
| 3 | Text translation | LibreTranslate running locally (Docker) as primary; Gemini free tier as automatic fallback with a notice |
| 4 | Image translation | Local Tesseract recognition feeds the text engine. Gemini vision is available as an explicit action when configured |
| 5 | Connectivity | OCR and LibreTranslate can run locally. Gemini translation requires internet |
| 6 | Repository scope | Scope expanded to clipboard monitoring, screenshots and AI vision; recorded here and in ADRs |
| 7 | Target language | Selectable for each translation, with pt-BR as the default in settings |
| 8 | Source language | Selectable for each translation. Text supports detection, and local OCR uses the selected or system language model |
| 9 | Trigger | Detection automatic; translation manual (button; global hotkey deferred) |
| 10 | Image input | Clipboard images (Win+Shift+S, PrtSc) plus an "open file" button |
| 11 | Result display | Side-by-side columns: original \| translation |
| 12 | UI framework | WPF on .NET 8, tray icon via H.NotifyIcon pinned to 2.3.x |
| 13 | Key storage | Windows Credential Manager (Gemini key only; LibreTranslate needs none) |
| 14 | Detection feedback | Tray balloon on each detected copy |
| 15 | History | Persisted locally, with a "clear history" button |
| 16 | LibreTranslate hosting | Docker Desktop (official path); the app health-checks `localhost:5000` and shows setup instructions |
| 17 | Delivery | Four feature PRs, plus a standalone CI PR |
| 18 | CI | GitHub Actions: `dotnet build` + `dotnet test` on every PR |

Recorded in ADRs: providers and image pipeline ([ADR-0001](decisions/0001-libretranslate-text-gemini-images.md)), app shape and trigger ([ADR-0002](decisions/0002-tray-app-manual-trigger.md)), key storage ([ADR-0003](decisions/0003-credential-manager-key-storage.md)).

## Flows

### Text

1. Copy anything.
2. The tray balloon notifies; the window shows the text in the left column.
3. Press **Translate** — LibreTranslate answers locally; if it is unreachable, the app falls back to Gemini and labels the result "via cloud".
4. Both columns are kept in history.

### Screenshot

1. Capture with Win+Shift+S / PrtSc, or open an image file.
2. The tray balloon notifies; the image is ready in the left column.
3. Press **Translate** — Gemini reads and translates the image in one call.
4. The text appears in the right column and in history.

## Delivery plan

| PR | Scope |
|---|---|
| 1 | Design docs (this change) + LibreTranslate provider (primary) + Gemini provider (fallback) + CLI end-to-end + source detection via LibreTranslate + provider docs |
| 2 | WPF tray shell, clipboard text detection, side-by-side window, Translate button, balloon |
| 3 | Screenshot path: clipboard image + open file → Gemini vision |
| 4 | Options (default language), persisted history, notifications |
| — | CI workflow (GitHub Actions) as a small standalone PR |
| later | Global hotkey, automatic-translation toggle, LibreTranslate auto-start, caching, batch translation |

## Assumptions

1. The Gemini model is a setting; the default is `gemini-3.5-flash-lite` (≈ 500 requests/day on the free tier; `gemini-3.8-flash` allows only 20/day).
2. The first run prompts for the Gemini key with guided setup (no credit card anywhere in the project).
3. The balloon fires on every detected copy; if it becomes noisy it turns into a setting.
4. API errors (quota, network, rate limit) appear in the right column with a retry button and a friendly daily-quota message.
5. Before PR 1 manual verification: Docker Desktop + LibreTranslate container (`--load-only en,pt`, port 5000) + Gemini key — all free.
6. The CLI does not gain image commands in v1.
7. LibreTranslate output is literal; this is the accepted trade for free and offline text translation.
8. On the Gemini free tier Google may review content (its terms); the manual trigger keeps sends deliberate.

## Open items

- [ ] Docker Desktop + LibreTranslate container setup (before PR 1 verification)
- [ ] Gemini API key in AI Studio (no card)
- [x] CI workflow — opened as its own PR (`ci/github-actions`)
- [ ] Global hotkey — deferred after PR 4
- [ ] LibreTranslate auto-start — deferred
- [ ] Automatic-translation toggle — deferred

## Research notes (2026-12-20)

- **LibreTranslate**: active project (v1.11.0, Dec 2026); official Windows path is Docker; API `POST localhost:5000/translate` with `source:"auto"` returns the detected language; no key when self-hosted; en↔pt models ≈ 135 MB with `--load-only en,pt`; free public instances are effectively gone (the official one is paid); quality is understandable but literal — weaker than commercial MT and LLMs on idioms and register.
- **Gemini free tier**: no credit card, Brazil supported; `gemini-3.5-flash-lite` ≈ 500 req/day, `gemini-3.8-flash` ≈ 20/day; vision included; official .NET SDK `Google.GenAI` (v2.6.0, net8.0); structured JSON output supported; model names churn often — keep the model configurable; exhausted limits return HTTP 429 (daily quota resets midnight Pacific).
- **Tesseract**: local OCR returns editable text and uses models installed per language. Gemini vision remains available for images that are difficult to recognize locally. See [ADR-0004](decisions/0004-local-ocr.md).
- **Clipboard monitoring**: use `AddClipboardFormatListener` + `WM_CLIPBOARDUPDATE`, read on an STA thread with retry, prefer PNG → CF_DIBV5 → CF_DIB for images.
- **Tray/WPF on .NET 8**: pin H.NotifyIcon 2.3.x (2.4 targets net10 only); global hotkeys need `RegisterHotKey` plus a message loop (deferred).
