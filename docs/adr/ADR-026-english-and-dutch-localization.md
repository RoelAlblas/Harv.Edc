# ADR-026: English and Dutch Localization

## Context

Users need to use the website and receive login messages in English or Dutch. API clients also need understandable error messages without relying on localized text for program logic.

## Decision

Support English (`en`) and Dutch (`nl`), defaulting to English for unsupported languages. Administrators can set the default language to English, Dutch, or browser language (the default for existing installations). An explicit English or Dutch default applies to the website language, sign-in page, and login emails of every visitor who has no stored choice. A visitor's choice that differs from the default is stored in browser local storage (`harv-language`) when available and takes precedence on later visits; selecting the default again removes it. With browser language, a stored choice takes precedence over the browser's language. The Blazor client lets users change the language without reloading. It is not a user-account preference and needs no cookie.

For requests to the configured API origin, the client sends the selected language in `Accept-Language`. The API negotiates English or Dutch using this header, returns `Content-Language`, and varies responses by `Accept-Language`. Requests without this header use the default language saved in Settings; a browser-language default, or an unsupported request language, falls back to English. Login emails use the request language in the subject, plain-text and HTML content. Their sign-in links carry that language to the confirmation page, including in another browser or device; it becomes the local browser preference and can be changed on that page. Links without a supported language retain the browser's current preference. API error codes and validation field names remain language-independent.

The current website strings are maintained in `SiteLanguage`; startup-only strings are in `language.js`. API translations for existing validation and domain messages are maintained in `ApiMessages`. Login email translations are maintained in the email service and template. When introducing a user-visible message, add and test both translations. The API preserves the original message when no translation is present, so new error messages require a catalog entry rather than assuming they are automatically translated. Operational logs, documentation, OpenAPI descriptions and technical configuration errors remain in English.

## Consequences

- Switching language does not discard an in-progress login token or in-memory session.
- Saving an explicit default in Settings applies it immediately in the administrator's browser and removes that browser's stored choice. Other visitors who have no stored choice pick it up on their next page load; visitors with a stored choice keep it.
- Email language reflects the requester's chosen language, not an account-level preference; anyone requesting a link can select it.
- Translation catalogs and both email formats must be maintained together. Automated tests should cover each new message and supported language.
- Machine clients must use error codes and field names, not translated message text, for decisions.
