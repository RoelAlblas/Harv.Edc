# ADR-027: Company-Level Theming

## Context

Each company has its own IIS website and database. Companies need their websites to reflect their own branding, while keeping theme files together and retaining the existing default appearance. A shared multi-tenant website or a central theme service is not required for this deployment model.

## Decision

Configure visual themes per installation, rather than selecting a theme dynamically by user or request. Each published Blazor site's `wwwroot/theme` folder contains its own `theme.css` and theme assets, including the login background image. The site loads the theme stylesheet after the application's base stylesheet so that company-specific CSS variables and styles can override the defaults. It is loaded for the initial loading screen as well as the current application pages.

The default theme preserves the existing appearance. Companies can customize colors, the background, `logo.svg`, and `favicon.svg` within their site's theme folder. Theme assets are public browser content and must not contain secrets. Text, controls, validation messages, and keyboard focus indicators must remain legible and accessible when customizing the theme.

The general `Settings` database table stores installation-level settings by key. Administrators manage the company name, optional favicon and login-background HTTPS URLs, default language, and theme colors through the settings page and administrator-only API. Empty image URLs use the theme assets. The saved name is used for the website, login emails, and sender display name. Until an administrator saves a name, existing installations retain `Branding:CompanyName` as their initial fallback (default `Harv EDC`); changing that configuration no longer changes a saved database value. The anonymous `/api/branding` endpoint exposes public settings without caching; the website displays a retry screen if it cannot load them. Image URLs are public and must not contain secrets. Each API allows cross-origin browser requests only from its configured `Cors:AllowedOrigins`.

The stylesheet provides the initial website appearance. After branding loads, saved theme colors override the stylesheet for the website and are also used for corresponding login-email colors; the email outer background has its own setting. If a setting is absent, the API uses application defaults, and email colors fall back to `Branding:Email` options. The application and client contain hard-coded fallbacks, and a migration seeds theme values where missing; `theme.css` is not the sole source of defaults. The optional email logo remains configured under `Branding:Email`, and the sender address must be verified with the configured email provider.

**Reset theme colors** temporarily removes browser-applied color overrides, reads the effective stylesheet variables (normally from `theme.css`), and immediately saves and applies the resulting colors, including email background and any other edits in the form. Reset requires valid, opaque stylesheet colors and a valid form. Editing `theme.css` does not automatically replace colors already saved in the database; use reset to save the stylesheet values. Saved colors take precedence on subsequent loads.

## Consequences

- Companies can maintain separate themes without changing application code or choosing a theme per user.
- Theme changes are made per site, not once in a shared folder across all IIS sites. Deployments must preserve or restore each site's customized theme folder and client configuration, and browser caching can delay visible updates.
- The website depends on the corresponding API to obtain its public settings. Changing website CSS alone does not change saved settings or email styling; resetting and saving the theme updates both website and corresponding email colors.
- Page and grid text and navigation colors can use contrast fallbacks. Grid text uses a 3:1 fallback threshold, which does not guarantee the 4.5:1 contrast recommended for normal-sized text; each installation must check accessibility.
- Branding is not a security or data-isolation mechanism. Each installation's database, document storage, and secrets require separate configuration and isolation.
- Theme files, client configuration, and public branding settings are visible to website users. Secrets remain server-side.

## Related decisions

- [ADR-012: Blazor Chosen As Primary Frontend](ADR-012-blazor-chosen-as-primary-frontend.md)
- [ADR-025: Passwordless Email-Link Authentication](ADR-025-passwordless-email-link-authentication.md)
- [ADR-026: English and Dutch Localization](ADR-026-english-and-dutch-localization.md)

See [login setup](../login-setup.md) for configuration and deployment guidance.
