# ADR-0005 Automatic translation of editor input

## Context

Background clipboard monitoring replaced the editor when the user copied content in another app. The desktop app also required an extra click for every translation.

## Decision

The desktop app translates the full contents of the source editor after 650 milliseconds without edits. A new edit cancels the older request, and a result can only update the editor that requested it. Clipboard content enters the editor only through an explicit paste. Local OCR puts extracted text into the same editor. The LibreTranslate service remains the primary provider, with Gemini as a fallback when a key is configured.

## Consequences

Typing or pasting inside the editor can initiate a request to the configured providers. Copying from another app leaves the editors untouched. Connection failures report the local endpoint and allow retrying the unchanged text.
