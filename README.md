# Auto-Translator

**Auto-Translator** translates text automatically — from the command line or a GUI — using pluggable translation providers behind a single engine.

> **Status**: in development. The solution skeleton is in place; the first translation provider comes next (see [Roadmap](#roadmap)).

## Features

- Multiple translation providers behind one engine, with fallback between them
- Automatic language detection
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

## Project structure

```
Auto-Translator/
├── .github/                 # PR and issue templates
├── .opencode/skills/        # OpenCode skills (grill-me, grilling)
├── docs/
│   ├── architecture.md      # layers, namespaces, file inventory
│   ├── languages.md         # supported languages
│   ├── providers/           # one doc per translation provider
│   ├── decisions/           # Architecture Decision Records (ADRs)
│   └── learnings/           # what didn't work, and what did
├── src/                     # source projects (Core, Translation, Cli)
├── tests/                   # test projects
├── AutoTranslator.sln       # solution file
├── CONTRIBUTING.md          # scope, workflow, code standards
└── README.md
```

## Documentation

- [Architecture](docs/architecture.md)
- [Supported languages](docs/languages.md)
- [Translation providers](docs/providers/README.md)
- [Architecture decisions (ADR)](docs/decisions/README.md)
- [Learnings](docs/learnings/README.md)
- [Contributing](CONTRIBUTING.md)

## Roadmap

- [x] Solution skeleton (`Core` / `Translation` / `Cli`)
- [ ] First translation provider
- [ ] Language detection
- [ ] Caching layer
- [ ] Batch translation of files
- [ ] GUI

## Contributing

Read [CONTRIBUTING.md](CONTRIBUTING.md) first — it defines the scope, branch/PR workflow, and code standards (400-line files, no comments, no AI attribution).

Bug reports: open an issue with the [bug report template](.github/ISSUE_TEMPLATE/bug_report.md).
