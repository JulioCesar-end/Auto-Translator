# Architecture

> Living document. Update it whenever a module, file, or layer changes (see [CONTRIBUTING.md](../CONTRIBUTING.md) → Documentation updates).

## Layers

```
Presentation (CLI / GUI)
        ↓
    Application          ← use cases, orchestration of a translation run
        ↓
       Domain            ← language models, translation contracts
        ↓
      Shared             ← utilities used across layers

Infrastructure (providers, cache, file system) implements Domain interfaces
```

Rules:

- Do not skip layers.
- Do not create upward dependencies (`Domain` must never reference `Application`, and so on).
- Infrastructure depends on Domain, never the other way around.

## Namespaces

| Namespace | Module |
|---|---|
| `AutoTranslator.Core` | Domain models, language definitions |
| `AutoTranslator.Translation` | Engine, providers, batching |
| `AutoTranslator.Cli` | Command-line entry point |
| `AutoTranslator.Gui` | GUI entry point |
| `AutoTranslator.Caching` | Translation cache |
| `AutoTranslator.Shared` | Cross-layer utilities |

Namespaces mirror the folder structure.

## Module inventory

| Path | Namespace | Purpose |
|---|---|---|
| `src/AutoTranslator.Core/Language.cs` | `AutoTranslator.Core` | Language value object (BCP-47 code) |
| `src/AutoTranslator.Core/TranslationRequest.cs` | `AutoTranslator.Core` | Translation input: text, source language, target language |
| `src/AutoTranslator.Core/TranslationResult.cs` | `AutoTranslator.Core` | Translation output: text, source language, provider id |
| `src/AutoTranslator.Core/ITranslationProvider.cs` | `AutoTranslator.Core` | Provider contract implemented by infrastructure |
| `src/AutoTranslator.Core/IImageTranslationProvider.cs` | `AutoTranslator.Core` | Vision contract: image bytes in, translation out |
| `src/AutoTranslator.Core/TranslationException.cs` | `AutoTranslator.Core` | Raised when no provider can produce a translation |
| `src/AutoTranslator.Core/ImageTranslationRequest.cs` | `AutoTranslator.Core` | Vision input: image bytes, MIME type, target language |
| `src/AutoTranslator.Core/HistoryEntry.cs` | `AutoTranslator.Core` | One persisted translation: timestamp, texts, provider |
| `src/AutoTranslator.Translation/TranslationEngine.cs` | `AutoTranslator.Translation` | Runs providers in order with fallback on failure |
| `src/AutoTranslator.Translation/LibreTranslateProvider.cs` | `AutoTranslator.Translation` | Local LibreTranslate client (primary text provider) |
| `src/AutoTranslator.Translation/GeminiProvider.cs` | `AutoTranslator.Translation` | Gemini REST client with structured JSON output for text fallback and vision |
| `src/AutoTranslator.Translation/Settings.cs` | `AutoTranslator.Translation` | Provider and app settings loaded from and saved to a JSON file |
| `src/AutoTranslator.Translation/EngineFactory.cs` | `AutoTranslator.Translation` | Builds the engine (LibreTranslate first, Gemini when keyed) and the Gemini vision translator |
| `src/AutoTranslator.Translation/HistoryStore.cs` | `AutoTranslator.Translation` | Persists recent translations as JSON, capped at 200 entries |
| `src/AutoTranslator.Translation/CommandArguments.cs` | `AutoTranslator.Translation` | CLI argument and input parsing shared by the entry point |
| `src/AutoTranslator.Cli/Program.cs` | `AutoTranslator.Cli` | Command-line entry point |
| `src/AutoTranslator.Gui/App.xaml.cs` | `AutoTranslator.Gui` | WPF application entry point |
| `src/AutoTranslator.Gui/MainWindow.xaml.cs` | `AutoTranslator.Gui` | Tray window, language selectors, side-by-side editors and image preview |
| `src/AutoTranslator.Gui/MainWindow.Translation.cs` | `AutoTranslator.Gui` | Debounced text translation, local OCR and the explicit Gemini image action |
| `src/AutoTranslator.Gui/LanguageChoices.cs` | `AutoTranslator.Gui` | Language and locale catalog, manual language tags and text direction |
| `src/AutoTranslator.Gui/LocalOcr.cs` | `AutoTranslator.Gui` | Local image recognition through Tesseract |
| `src/AutoTranslator.Translation/LibreTranslateUnavailableException.cs` | `AutoTranslator.Translation` | Distinguishes an unavailable endpoint from a rejected request |
| `src/AutoTranslator.Gui/CredentialStore.cs` | `AutoTranslator.Gui` | Windows Credential Manager read/write for the Gemini key (ADR-0003) |
| `src/AutoTranslator.Gui/OptionsWindow.xaml.cs` | `AutoTranslator.Gui` | Options dialog: language, endpoint, model, key, notifications |
| `src/AutoTranslator.Gui/HistoryWindow.xaml.cs` | `AutoTranslator.Gui` | History list with a clear button |
| `tests/AutoTranslator.Translation.Tests/TranslationEngineTests.cs` | `AutoTranslator.Translation.Tests` | Engine fallback, failure, and constructor tests |
| `tests/AutoTranslator.Translation.Tests/LibreTranslateProviderTests.cs` | `AutoTranslator.Translation.Tests` | LibreTranslate request, response, and error tests |
| `tests/AutoTranslator.Translation.Tests/GeminiProviderTests.cs` | `AutoTranslator.Translation.Tests` | Gemini request, response, quota, and key tests |
| `tests/AutoTranslator.Translation.Tests/StubHandler.cs` | `AutoTranslator.Translation.Tests` | HTTP handler double used by provider tests |
| `tests/AutoTranslator.Translation.Tests/EngineFactoryTests.cs` | `AutoTranslator.Translation.Tests` | Factory tests for provider wiring and the vision path |
| `tests/AutoTranslator.Translation.Tests/HistoryStoreTests.cs` | `AutoTranslator.Translation.Tests` | History persistence, cap, clear, and corrupt-file tests |
| `tests/AutoTranslator.Translation.Tests/SettingsTests.cs` | `AutoTranslator.Translation.Tests` | Settings round-trip and key-copy tests |

## Code standards that shape this architecture

- Maximum 400 lines per `.cs` file — split modules before reaching the limit.
- Zero comments in code — naming carries the meaning.
- Full rules: [CONTRIBUTING.md](../CONTRIBUTING.md).

## Related docs

- [Supported languages](languages.md)
- [Translation providers](providers/README.md)
- [Architecture decisions](decisions/README.md)
- [Learnings](learnings/README.md)
