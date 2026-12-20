# Product design — clipboard and screenshot translation

> Result of the design interview held on 2026-12-20. Living document: update it when a decision below changes; significant changes require a new ADR (see [decisions/](decisions/README.md)).

## Vision

Detect text copied to the clipboard or present in screenshots automatically, recognize it, and translate it into the app's default language on demand.

## Decisions

| # | Question | Decision |
|---|---|---|
| 1 | Platform | Windows 10 and 11 only |
| 2 | Product shape | Tray application running in the background; the CLI stays on the same engine |
| 3 | Translation backend | LLM first (OpenAI), behind `ITranslationProvider` |
| 4 | Connectivity | Internet required for translation |
| 5 | Repository scope | Scope expanded to clipboard monitoring, screenshots and AI vision; recorded here and in ADRs |
| 6 | Target language | Always the app default (pt-BR, configurable in options) |
| 7 | Source language | Auto-detected, with manual override |
| 8 | Trigger | Detection automatic; translation manual (button; global hotkey deferred) |
| 9 | Image pipeline | Model vision reads and translates in one call; no local OCR component |
| 10 | AI provider | OpenAI |
| 11 | Image input | Clipboard images (Win+Shift+S, PrtSc) plus an "open file" button |
| 12 | Result display | Side-by-side columns: original \| translation |
| 13 | UI framework | WPF on .NET 8, tray icon via H.NotifyIcon pinned to 2.3.x |
| 14 | Key storage | Windows Credential Manager |
| 15 | Detection feedback | Tray balloon on each detected copy |
| 16 | History | Persisted locally, with a "clear history" button |
| 17 | Delivery | Four feature PRs, plus a standalone CI PR |
| 18 | CI | GitHub Actions: `dotnet build` + `dotnet test` on every PR |

Recorded in ADRs: image pipeline and provider ([ADR-0001](decisions/0001-llm-first-translation-with-vision.md)), app shape and trigger ([ADR-0002](decisions/0002-tray-app-manual-trigger.md)), key storage ([ADR-0003](decisions/0003-credential-manager-key-storage.md)).

## Flows

### Text

1. Copy anything.
2. The tray balloon notifies; the window shows the text in the left column.
3. Press **Translate** — the right column fills with the translation in the default language.
4. Both columns are kept in history.

### Screenshot

1. Capture with Win+Shift+S / PrtSc, or open an image file.
2. The tray balloon notifies; the image is ready in the left column.
3. Press **Translate** — the model reads and translates the image in one call.
4. The text appears in the right column and in history.

## Delivery plan

| PR | Scope |
|---|---|
| 1 | ADRs and design docs (this change) + OpenAI provider behind `ITranslationProvider` + CLI end-to-end + source detection via prompt |
| 2 | WPF tray shell, clipboard text detection, side-by-side window, Translate button, balloon |
| 3 | Screenshot path: clipboard image + open file → model vision |
| 4 | Options (default language), persisted history, notifications |
| — | CI workflow (GitHub Actions) as a small standalone PR |
| later | Global hotkey, automatic-translation toggle, caching, batch translation |

## Assumptions

1. The model name is a setting; the default is `gpt-6-luna` (current, vision-capable, ≈ US$ 0.03–0.05 per month at personal volume).
2. The first run prompts for the API key with guided setup.
3. The balloon fires on every detected copy; if it becomes noisy it turns into a setting.
4. API errors (quota, network, rate limit) appear in the right column with a retry button.
5. The OpenAI account (card required) must exist before PR 1 manual verification.
6. The CLI does not gain image commands in v1.

## Open items

- [ ] OpenAI account and API key (card required) — pending
- [ ] CI workflow — pending its own PR
- [ ] Global hotkey — deferred after PR 4
- [ ] Automatic-translation toggle — deferred

## Research notes (2026-12-20)

- **Windows.Media.Ocr**: free and local, requires per-language OCR packs (this machine has pt-BR and en-US), weak on small/stylized UI text, two-step pipeline.
- **Tesseract**: .NET package effectively in maintenance mode, needs preprocessing on screenshots, weakest of the candidates for UI captures.
- **Model vision**: one call for extract + translate, ≈ US$ 0.0003–0.004 per screenshot depending on model; best quality on stylized and small text.
- **Clipboard monitoring**: use `AddClipboardFormatListener` + `WM_CLIPBOARDUPDATE`, read on an STA thread with retry, prefer PNG → CF_DIBV5 → CF_DIB for images.
- **Tray/WPF on .NET 8**: pin H.NotifyIcon 2.3.x (2.4 targets net10 only); global hotkeys need `RegisterHotKey` plus a message loop (deferred).
