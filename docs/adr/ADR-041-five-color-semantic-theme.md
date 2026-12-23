# ADR-041: Five-Color Semantic Theme

## Status

Accepted and implemented. Supersedes the color-palette portion of [ADR-027](ADR-027-company-level-theming.md); the deployment model, settings storage, `/api/branding`, and reset mechanics described there remain in force.

## Context

ADR-027 made theme colors administrator-editable and grew to roughly thirty settings: thirteen general colors plus seventeen relations-menu colors. The settings page became unusable, and individual knobs produced illegible combinations — most visibly text that shared a color with its background. A further complication is structural: the application renders **dark surfaces** (login panel, sidebar, email) and **light surfaces** (content area, cards, grids) at the same time, so a single "text color" can never be correct on both.

## Decision

The configurable theme is reduced to five semantic colors:

| Key | Meaning |
|---|---|
| `ThemeText` | Text and icons on dark themed panels |
| `ThemePanel` | Dark surfaces: sidebar, login panel, email body/panel |
| `ThemeAccent` | Links, buttons, badges, focus rings, highlights |
| `ThemeSurface` | Light surfaces: content cards, settings panels, grids, relations menu |
| `ThemePage` | Page background: the shell frame and main content area |

Everything else is **derived, not configured**. `language.js` `applyThemeColors` resolves the effective colors against the real page/surface backgrounds and computes WCAG-contrast-aware CSS variables:

- `--theme-surface-text` / `--theme-page-text` / `--theme-grid-text` — readable text derived from the single configured text color on surfaces, on the page and in grids;
- `--theme-page-accent` — the accent adjusted to remain visible on the light page;
- `--theme-on-accent` / `--theme-selection-text` — text on accent-colored buttons and active items.

Derivation prefers the configured text color, then a preferred fallback, then whichever of dark/light wins on computed luminance. One text color therefore drives all text while remaining readable on every background. This removes the failure mode where a stored color combination renders content invisible.

The login-email theme is derived from the same keys instead of separate settings: `ThemePanel` supplies email background/panel/button text, `ThemeAccent` supplies borders/links/button background, `ThemeText` supplies body text. The `ThemeEmailBackground` setting and all removed keys are dropped by the `CleanupUnusedThemeColors` migration, which seeds the two new keys; the `Branding:Email` options remain fallback defaults only.

Saving settings preserves stored values for omitted color keys, so partial updates from older clients do not reset colors. The reset action still reads the five values from the site's `theme.css` stylesheet and saves them immediately.

## Consequences

- The settings page offers five color pickers; installations keep full control over both surface types without managing internal details. The same five keys exist per mode in a `Theme*`/`ThemeDark*` pair.
- A single text color drives all text; contrast failures degrade to fallback colors rather than invisible content.
- The palette is fixed: separate colors for inputs, selection, or the relations menu are no longer independently configurable. Installations needing that granularity must adapt `theme.css`.
- Email styling follows the website theme automatically; an email-only background override is no longer possible.
- Derived variables are computed in the browser at branding-load time, so the stylesheet's luminance logic is part of the theme contract and is covered by the JS contrast tests.

## Related decisions

- [ADR-027: Company-Level Theming](ADR-027-company-level-theming.md)
- [ADR-026: English and Dutch Localization](ADR-026-english-and-dutch-localization.md)
