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
| _No source modules yet — add a row when the first project is created_ | | |

## Code standards that shape this architecture

- Maximum 400 lines per `.cs` file — split modules before reaching the limit.
- Zero comments in code — naming carries the meaning.
- Full rules: [CONTRIBUTING.md](../CONTRIBUTING.md).

## Related docs

- [Supported languages](languages.md)
- [Translation providers](providers/README.md)
- [Architecture decisions](decisions/README.md)
- [Learnings](learnings/README.md)
