# ADR-0006 Runtime theme system

## Context

The desktop app had a single light palette hardcoded through static resources in `App.xaml`, so switching appearance meant editing colors across several windows. Users asked for a dark mode with an emerald-on-graphite palette and for a cleaner look in light mode, including the language pickers that previously showed the default Windows highlight.

## Decision

The GUI resolves every color through `DynamicResource` keys defined by a swappable `ResourceDictionary` (`Themes/Light.xaml`, `Themes/Dark.xaml`). `ThemeManager` replaces the theme dictionary in `Application.Resources.MergedDictionaries` at startup and on demand, so windows repaint without restarting. The chosen theme persists in `settings.json` (`Theme`: `light` or `dark`) and is toggled from a header button.

## Consequences

New colors must be added to both theme files under the same key or references fall back silently. Static references to theme brushes break runtime switching and should fail review. `ThemeManager` parses `settings.json` directly, so the GUI depends on the serialized settings shape staying stable.
