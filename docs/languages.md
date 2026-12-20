# Supported languages

Every language and locale the translator handles is tracked here.

| Language | Code (BCP-47) | Direction | Status | Notes |
|---|---|---|---|---|
| _No languages registered yet_ | | | | |

## Status values

| Status | Meaning |
|---|---|
| `planned` | Accepted as a goal, not implemented |
| `in progress` | Being implemented now |
| `supported` | Works end-to-end, covered by tests |
| `partial` | Works with known limitations (listed in Notes) |

## Adding a language

1. Add a row to the table above.
2. Add or extend tests for detection and output (encoding, direction, pluralization).
3. If a new module or file was introduced, update the inventory in [architecture.md](architecture.md).
4. If the approach changed in a non-obvious way, record it in [learnings/](learnings/README.md).
