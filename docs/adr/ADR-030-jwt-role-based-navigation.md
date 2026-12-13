# ADR-030: JWT Role-Based Navigation

## Status

Accepted and implemented. Automated client and API tests cover the behavior; the manual browser and assistive-technology checks below remain outstanding.

## Context

The API issues a JWT after passwordless sign-in with one role claim for each assigned role. The API validates the token and requires the `admin` role, compared case-insensitively, for the user, role, permission, and assignment administration endpoints. Roles are a snapshot at token issuance; stored permissions do not currently control API authorization.

Previously, the Blazor client stored the token in memory but showed Access management to every signed-in user. The dashboard also showed a users card and requested an administrator-only user count for every signed-in user, exposing links and errors for operations unavailable to non-admin users.

## Decision

Use the roles in the current in-memory JWT to determine client-side visibility. This is a presentation decision, not an authorization boundary: decoding a JWT in the browser does **not** validate its signature, issuer, audience, or lifetime. The API remains authoritative and must continue to validate every protected request and apply its existing policies. A hidden link or client-side route check must never replace API authorization.

- A signed-in user whose JWT contains `admin`, matched using ordinal case-insensitive comparison like the API, sees Access management and its Users, Roles, Permissions, User roles, and Role permissions links. A signed-in user without that role sees none of those links or the empty group.
- Apply the same role check to the dashboard's users card, its administration link, and its user-count request. Keep the overview available to other signed-in users without producing an administrative 403 merely by opening it.
- A direct `/admin/{section}` navigation by an authenticated non-admin shows a localized access-denied state without loading administration data. An unauthenticated or expired session follows the existing sign-in/session-expired flow. Unknown sections retain the existing not-found behavior.
- Centralize role extraction and evaluation in the client authentication/session layer; menus, dashboard, and direct-route checks must use the same result. Derive roles only from the current token rather than maintaining a separately editable list or adding a new permissions API. Parse the actual wire claim emitted by `JwtAuthenticator`; support both the single-string and array representations produced when there are one or multiple role claims. Do not infer access from usernames, display names, permission records, or similarly named claims.
- Missing roles mean no administrative visibility. A malformed or structurally invalid token must not grant access: reject the invalid sign-in response with the existing localized error path, clear any previous session and derived roles, and log only a non-sensitive diagnostic. Never log the token or its payload. The implementation must distinguish an absent role claim from an invalid token and must not silently treat parse failures as successful sign-in.
- Make sign-in, replacement, sign-out, and expiration update visible navigation and dashboard state, including while a page remains open. Do not retain roles after expiry or sign-out. Use the existing response expiry as the client session lifetime; do not extend it based on decoded claims. Preserve API 401/403 handling for expired, revoked, rejected, or otherwise unauthorized requests.
- Claims remain a snapshot. Role changes take effect after a new sign-in; this decision does not add token refresh, revocation, live role synchronization, or enforcement of stored permissions. Client-side decoding does not guarantee that a token is valid: an invalid or altered token may influence the display, but the API must reject it.

## Consequences

- Non-admin users get a navigation and dashboard consistent with the currently implemented API policy; administrators retain the existing management experience.
- Displayed navigation can be stale until sign-in again and can differ from API decisions. Server denials must still be handled explicitly.
- The client becomes coupled to the issuer's serialized role-claim contract. Changes to token serialization or role policy require coordinated updates and tests.
- Future granular permissions or role-specific menus need an explicit API authorization design and corresponding visibility mapping. This ADR does not grant capabilities to other roles.

## Implementation and verification

The client reads the issuer's `http://schemas.microsoft.com/ws/2008/06/identity/claims/role` payload property as either a string or an array. Session changes and expiration notify the shell and active pages. Automated tests cover the issuer contract, session lifecycle, navigation, dashboard, direct routes, and the API's authorization policies. The manual real-browser checks in step 5 remain outstanding and are required before claiming accessibility sign-off.

1. **Establish the token contract.** Generate real tokens through `JwtAuthenticator` with no roles, one role, and multiple roles. Assert the serialized claim name and string/array shapes, including `admin` casing. Use these tokens as fixtures rather than assuming a claim mapping or relying only on synthetic strings.
2. **Implement session role state.** Add a focused role reader and a single session capability such as `IsAdministrator`, using the actual token format and case-insensitive matching. Reject malformed payloads and invalid role shapes through the existing login error handling; clear previous token and roles on failed replacement. Preserve in-memory storage and API-origin-only bearer forwarding. Arrange expiry notifications/rerendering and cleanup without keeping disposed components alive.
3. **Apply the capability consistently.** Gate the entire Access management group in `MainLayout.razor`. Gate the users card and its network request in `Dashboard.razor`. In `Administration.razor`, distinguish expired, unknown-section, and authenticated-but-non-admin states; do not start grid or option requests for denied access. Preserve administrator CRUD, pagination, localization, and server-error behavior.
4. **Test lifecycle and authorization.** Add unit tests for actual issuer tokens, role casing, multiple/no roles, malformed or wrongly typed claims, replacement, sign-out, and expiry. Add component tests for admin and non-admin navigation, dashboard requests, direct URLs, unknown sections, localized denied messages, and rerendering on session changes. Update existing tests that use placeholder tokens. Retain API tests proving unauthenticated requests are 401 and non-admin requests are 403, including requests made directly rather than through navigation.
5. **Verify and document.** Run the targeted client/session, component, and authorization tests and a solution build. In a real browser, verify both roles, direct URLs, language switching, keyboard access, and expiration while the page is open; test 401/403 and new sign-in after a role change. Update the administration and authorization documentation to describe the implemented behavior and its snapshot/security limitations. Record any unverified manual checks rather than claiming accessibility sign-off.

## Related decisions

- [ADR-025: Passwordless Email-Link Authentication](ADR-025-passwordless-email-link-authentication.md)
- [ADR-029: MudBlazor for the Administration UI](ADR-029-mudblazor-administration-ui.md)
- [API authorization](../authorization.md)
