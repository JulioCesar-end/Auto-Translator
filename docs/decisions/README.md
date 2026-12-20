# Architecture Decision Records (ADRs)

ADRs capture significant design choices: what was decided, why, and what it costs.

## When to write one

Any **architecture change** requires an ADR (see [CONTRIBUTING.md](../../CONTRIBUTING.md) → Documentation updates):

- Introducing or removing a layer or project
- Choosing a translation engine design, cache strategy, or storage format
- Adopting or dropping a major dependency
- Changing how credentials or provider configuration are handled

Bug fixes and small refactors do **not** need an ADR.

## How to write one

1. Copy [TEMPLATE.md](TEMPLATE.md).
2. Name the file `NNNN-<short-title>.md`, numbering sequentially from `0001`.
3. Open the ADR as part of the PR that implements the decision (or a PR that only proposes it, with status `Proposed`).
4. Never rewrite history: to overturn a decision, write a new ADR and mark the old one `Superseded by NNNN`.

## Index

| ADR | Title | Status |
|---|---|---|
| _None yet_ | | |

## Format reference

```markdown
# ADR-NNNN: Title

**Date**: YYYY-MM-DD
**Status**: Proposed | Accepted | Deprecated | Superseded by NNNN

## Context
## Decision
## Rationale
## Consequences
```
