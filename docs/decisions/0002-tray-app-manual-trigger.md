# ADR-0002: Tray application on WPF with manual translation trigger

**Date**: 2026-12-20
**Status**: Accepted

The trigger and clipboard behavior were updated by [ADR-0005](0005-automatic-editor-translation.md).

## Context

The product must detect copied text and screenshots while running in the background. Shape candidates: CLI-only (no automatic detection), tray app with automatic translation on every copy, tray app with detection but manual translation. UI candidates for .NET 8: WinForms (least code, built-in `NotifyIcon`), WPF (richer visuals), WinUI 3 (packaging friction), Avalonia (no benefit for a Windows-only app). Display candidates: main window, floating overlay, notification only.

## Decision

- Tray application on WPF (.NET 8); tray icon via H.NotifyIcon pinned to 2.3.x, the last line targeting `net8.0`.
- The clipboard is monitored automatically for text and images (`AddClipboardFormatListener`), with a tray balloon on each detection.
- Translation is triggered manually by a button; a global hotkey is deferred. The target is always the app default language (pt-BR, configurable).
- Results appear in side-by-side columns (original | translation); history is persisted locally with a clear button.
- The CLI keeps its current behavior on the same engine.

## Rationale

- WPF was chosen over WinForms' least-code advantage for polished visuals; both are proven for tray tools.
- The manual trigger gives control over what is sent to the AI and avoids an API call for every copy (file names, secrets).
- Clipboard watching covers every Windows capture path (Win+Shift+S, PrtSc) without building a snipping tool.
- The balloon keeps detection visible without stealing focus.

## Consequences

- No surprise API calls; detection is silent apart from the balloon; no capture UI needed.
- Side-by-side history makes review trivial.
- One extra click per translation; the hotkey is deferred to a later iteration.
- A balloon on every copy may become noisy (it becomes a setting); Windows 11 may render it as a system notification.
- WPF needs interop for clipboard messages (`HwndSource`) and the H.NotifyIcon version pin.
