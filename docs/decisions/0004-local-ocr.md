# ADR-0004 Local OCR for screenshots and image files

**Date** 2026-12-20

**Status** Accepted

## Context

The image workflow sent screenshots to Gemini. The desktop app also needs to recognize text locally and let users review the recognized text before translation.

## Decision

The WPF app runs Tesseract on clipboard images and opened image files. The extracted text goes into the editor or directly into the existing text engine. English and Portuguese models ship with the app. Additional models can be installed locally. Gemini vision remains available via an explicit image action.

## Consequences

Text extraction runs without an internet connection or API key. Translation uses the existing provider order. Local recognition depends on the selected language model, so the app reports missing model data and keeps the image available. The OCR component adds native libraries and trained data to the desktop build.

This decision updates the image path in [ADR-0001](0001-libretranslate-text-gemini-images.md).
