# ADR-029: MudBlazor for the Administration UI

## Context

The Blazor WebAssembly client needs a reusable application shell and administrative grids, forms, selectors, and dialogs. Each installation retains its own branding and API. Administrative access must remain enforced by the API, independent of the client interface.

## Decision

Use MudBlazor for the administration interface. After sign-in, show a responsive left navigation and management pages for users, roles, permissions, user-role assignments, and role-permission assignments. Keep the existing passwordless sign-in and callback. Use existing API response contracts and the authorized HTTP client, with explicit loading and failure states. The API remains responsible for authorization and validation; an administrator role is currently required for these management endpoints.

Use the per-installation CSS theme and saved settings for the shell, grid text, and primary colors, as described in [ADR-027](ADR-027-company-level-theming.md). Contrast fallbacks can change displayed text or icon colors without changing the saved values. Validate accessibility and contrast for every theme. User accounts are deactivated through update rather than deleted by the UI.

Text buttons use shared sizing and sentence-case labels across native and MudBlazor controls, including dialogs. Primary and secondary actions retain filled and outlined variants; icon-only and language controls retain their distinct accessible presentation. Native text buttons use the shared `app-button` styles and a context-appropriate color variant. Text actions generally include a decorative icon matching the action; the settings reset button currently has text only. Icon-only controls, such as row edit and delete actions and field help, stay icon-only with an accessible name.

## Consequences

- MudBlazor adds a client dependency and its static assets must be deployed with the application. Check compatibility and dependency advisories when upgrading.
- User, role, and permission list endpoints page, search, and sort in SQL Server through `page`, `pageSize` (default 25, maximum 100), `search`, `sortBy`, and `descending`. Search uses `Contains`, so case sensitivity follows the database collation. Assignment APIs support paging but not search or sorting. To sort displayed assignment labels, the client loads all assignment pages and candidate labels, sorts locally, then paginates; this increases requests and memory use for large lists.
- Failed requests are shown to the user; the interface does not grant access or replace API authorization.
- Role and permission assignments currently do not translate into granular API authorization policies. JWT role changes take effect after a new sign-in.
- Administration labels, enabled grid pagination and sort controls, and required-field messages support English and Dutch. bUnit regression tests cover table names, pagination labels, required fields, validation alerts, row-action names, and load errors across the five sections. Run them with `dotnet test tests\Harv.Edc.Api.Tests\Harv.Edc.Api.Tests.csproj --filter FullyQualifiedName~AdministrationAccessibilityTests`.
- Component tests do not establish accessibility conformance. Before production, test every section with keyboard-only navigation and a screen reader in both languages: open and cancel forms, submit invalid and valid values, sort, search and clear, navigate pages, use assignment selectors, confirm and cancel deletion, and retry failed requests. Verify focus, announcements, reflow at 200% zoom and narrow widths, and contrast for every installation theme. The grid's built-in sort buttons have a generic localized name; confirm that the screen reader announces the associated column header and sort direction.

## Related decisions

- [ADR-012: Blazor Chosen As Primary Frontend](ADR-012-blazor-chosen-as-primary-frontend.md)
- [ADR-025: Passwordless Email-Link Authentication](ADR-025-passwordless-email-link-authentication.md)
- [ADR-027: Company-Level Theming](ADR-027-company-level-theming.md)
