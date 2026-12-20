# LibreTranslate

**Provider ID**: `libretranslate`

Local machine-translation engine. Primary provider for text copied to the clipboard: free, offline, private.

## Supported languages and limits

- All language pairs published by Argos Translate; this project targets `en` ↔ `pt`.
- No character limit, no rate limit, no key on self-hosted instances.
- Auto source detection via `source: "auto"` (LibreTranslate ≥ 1.9).
- Quality: literal sentence-by-sentence output — acceptable for gist-level personal use, weaker than commercial MT and LLMs on idioms and register.

## Core implementation

- Layer: infrastructure, `AutoTranslator.Translation`.
- `src/AutoTranslator.Translation/LibreTranslateProvider.cs` implements `ITranslationProvider` (`AutoTranslator.Core`).
- Registered first by `EngineFactory.Create`, so the engine tries it before any fallback.

## Configuration and credentials

- `LibreTranslateEndpoint` in settings — default `http://127.0.0.1:5000`.
- No credentials. Self-hosted instances do not require an API key.
- Setup (official path, Docker):

```
docker run -d --name lt -p 5000:5000 -v lt-local:/home/libretranslate/.local libretranslate/libretranslate --load-only en,pt
```

  `--load-only en,pt` keeps the model download at ≈ 135 MB instead of ≈ 4.3 GB.

## Caching and retry behavior

- No retries inside the provider; the engine falls back to the next provider on any failure (including timeouts and connection refused).
- No caching in v1.

## Persistence behavior

- Nothing stored between runs; models live in the Docker volume `lt-local`.
- The server binds `127.0.0.1` by default — traffic never leaves the machine.

## Known gotchas

- The service must be running before a translation is requested. The desktop app identifies a refused connection or timeout, displays the endpoint and provides a retry action.
- Windows path is Docker (Docker Desktop needs WSL2 and a one-time admin/reboot); the pip path works but has known install failures on some Python versions.
- No free public instances remain (the official one is paid) — self-hosting is the only option.
- Output is literal; sentences are translated without cross-sentence context.

## Verification checklist

- [ ] Translates a short sample from source to target (`POST /translate` returns `translatedText`)
- [ ] Handles the provider's error responses gracefully (non-2xx → engine falls back)
- [ ] Falls back to the next provider on failure (stop the container, translate, expect the fallback notice)
