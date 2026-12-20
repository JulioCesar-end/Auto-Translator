# Auto-Translator

**Auto-Translator** translates text automatically — from the command line or a GUI — using pluggable translation providers behind a single engine.

> **Status**: the Windows tray app and CLI are in development. See the [roadmap](#roadmap).

## Features

- Multiple translation providers behind one engine, with fallback between them
- Automatic language detection
- Automatic translation of text entered in the editor after a short pause, with explicit paste for clipboard content
- Searchable source and target language selectors with automatic source detection
- Local OCR for screenshots and image files, with English and Portuguese models included
- Image translation through Gemini vision when configured and explicitly selected
- Text runs on a local engine by default, with a cloud fallback when configured
- Local translation history with a clear button
- Options for target language, LibreTranslate URL and Gemini model
- CLI for scripting and a GUI for interactive use

## Tech stack

- C# / .NET 8 (LTS)
- `dotnet test` for the test suite

## Getting started

### Prerequisites

- .NET SDK 8.0 or later (LTS recommended)

### Build

```bash
dotnet restore
dotnet build
```

### Test

```bash
dotnet test
```

### Run

```bash
dotnet run --project src/AutoTranslator.Cli -- <arguments>
```

```bash
dotnet run --project src/AutoTranslator.Gui
```

In the GUI, choose **Origem** and **Destino**. Type or paste into the source editor. After a 650 ms pause, the app sends the complete text to the translation engine and updates the result. Use **Adicionar imagem** or **Colar imagem**, then **Extrair texto (OCR)** to put the recognized text into the same automatic flow. Copying elsewhere leaves the editor untouched.

The [local LibreTranslate service](docs/providers/libretranslate.md) must be available for local translation. When a Gemini key is configured, the engine can send text entered in the editor to Gemini if LibreTranslate fails. See [languages and OCR models](docs/languages.md).

```bash
dotnet run --project src/AutoTranslator.Cli -- --to pt-BR "Hello, world"
dotnet run --project src/AutoTranslator.Cli -- --to en --from pt arquivo.txt
dotnet run --project src/AutoTranslator.Cli -- --settings config.json --to pt-BR "Hello"
```

The CLI translates text (inline or from a file) into the target language, using LibreTranslate first and falling back to Gemini when a key is configured. Exit code `2` means the fallback was used.

### Your own Gemini API key (optional)

The repository ships without any API key — each user configures their own:

1. Create a free key at [Google AI Studio](https://aistudio.google.com/apikey) (no credit card required).
2. **GUI**: open **Configurações**, paste the key into **Chave do Gemini** and press **Salvar**. It is stored in the Windows Credential Manager (see [ADR-0003](docs/decisions/0003-credential-manager-key-storage.md)) and never written to the repository.
3. **CLI**: set `geminiApiKey` in your own settings file (passed with `--settings`), which must also stay out of the repository.

Without a key the app still runs: text goes to the local LibreTranslate service only. Details: [Gemini provider](docs/providers/gemini.md).

## Project structure

```
Auto-Translator/
├── .github/                 # PR and issue templates
├── .opencode/skills/        # OpenCode skills (grill-me, grilling)
├── docs/
│   ├── design.md            # product design: decisions, flows, delivery plan
│   ├── architecture.md      # layers, namespaces, file inventory
│   ├── languages.md         # supported languages
│   ├── providers/           # one doc per translation provider
│   ├── decisions/           # Architecture Decision Records (ADRs)
│   └── learnings/           # what didn't work, and what did
├── src/                     # source projects (Core, Translation, Cli, Gui)
├── tests/                   # test projects
├── AutoTranslator.sln       # solution file
├── CONTRIBUTING.md          # scope, workflow, code standards
└── README.md
```

## Documentation

- [Product design](docs/design.md)
- [Architecture](docs/architecture.md)
- [Supported languages](docs/languages.md)
- [Translation providers](docs/providers/README.md)
- [Architecture decisions (ADR)](docs/decisions/README.md)
- [Learnings](docs/learnings/README.md)
- [Contributing](CONTRIBUTING.md)

## Roadmap

- [x] Solution skeleton (`Core` / `Translation` / `Cli`)
- [x] Product design and ADRs
- [x] LibreTranslate + Gemini providers, CLI end-to-end (PR 1)
- [x] Tray app: clipboard detection, side-by-side window (PR 2)
- [x] Screenshot translation via model vision (PR 3)
- [x] Options, persisted history (PR 4)
- [x] CI workflow on every PR
- [x] Source and target language selectors and local image OCR
- [x] Automatic editor translation and explicit clipboard paste
- [ ] Global hotkey, caching, batch translation

## Contributing

Read [CONTRIBUTING.md](CONTRIBUTING.md) first — it defines the scope, branch/PR workflow, and code standards (400-line files, no comments, no AI attribution).

Bug reports: open an issue with the [bug report template](.github/ISSUE_TEMPLATE/bug_report.md).
