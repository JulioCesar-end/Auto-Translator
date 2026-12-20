# ADR-0003: API keys stored in Windows Credential Manager

**Date**: 2026-12-20
**Status**: Accepted

## Context

The Gemini provider needs an API key; LibreTranslate, being self-hosted, needs none. Candidates: Windows Credential Manager, a plaintext config file (`.env`/JSON), prompting on every launch, a DPAPI-encrypted file.

## Decision

Provider keys are stored in Windows Credential Manager under a per-provider entry for this application. The first run prompts for the key. Nothing secret is written to the repository or to plaintext config, and the key is attached to requests only when a translation is triggered.

## Rationale

- The OS protects the entry; other tools cannot simply read it as a plain file.
- No per-launch prompting once the key exists.
- The Windows-only scope (ADR-0002) makes the Windows API acceptable without an abstraction layer.

## Consequences

- Secrets stay out of files and out of the repository; read/write from .NET is a small amount of code.
- Windows-only: a future cross-platform port needs an abstraction over the store.
- Key entry and recovery are manual and documented in the first-run flow.
