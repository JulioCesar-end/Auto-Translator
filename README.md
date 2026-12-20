# Auto-Translator

**Auto-Translator** translates text automatically — from the command line or a GUI — using pluggable translation providers behind a single engine.

> **Status**: in development. Product design, ADRs and the first two providers are in place; the tray app comes next (see [Roadmap](#roadmap)).

## Features

- Multiple translation providers behind one engine, with fallback between them
- Automatic language detection
- Clipboard monitoring: copied text and screenshots are detected in the background, translation on demand
- Screenshot translation through model vision — no local OCR
- Text runs on a local engine by default, with a free cloud fallback
- Local translation history with a clear button
- Options for target language, LibreTranslate URL, Gemini model and notifications
- Batch translation of text and files
- Caching of previous results (faster runs, fewer API calls)
- CLI for scripting and a GUI for interactive use
- Preflight checks before starting a translation run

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

```bash
dotnet run --project src/AutoTranslator.Cli -- --to pt-BR "Hello, world"
dotnet run --project src/AutoTranslator.Cli -- --to en --from pt arquivo.txt
dotnet run --project src/AutoTranslator.Cli -- --settings config.json --to pt-BR "Hello"
```

The CLI translates text (inline or from a file) into the target language, using LibreTranslate first and falling back to Gemini when a key is configured. Exit code `2` means the fallback was used.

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
- [ ] Global hotkey, automatic-translation toggle, caching, batch translation

## Contributing

Read [CONTRIBUTING.md](CONTRIBUTING.md) first — it defines the scope, branch/PR workflow, and code standards (400-line files, no comments, no AI attribution).

Bug reports: open an issue with the [bug report template](.github/ISSUE_TEMPLATE/bug_report.md).
