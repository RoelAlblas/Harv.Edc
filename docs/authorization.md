# API authorization

The API validates bearer JWTs before applying these rules. Unauthenticated requests to protected endpoints receive 401; authenticated requests that do not meet a policy receive 403.

- **Administration:** All operations under `/api/users` (except `GET /api/users/me`), `/api/roles`, `/api/permissions`, `/api/role-permissions`, and `/api/user-roles` require the `admin` role. Role matching is case-insensitive. Knowing a user's ID does not grant access to their administration record.
- **Self-service:** `GET /api/users/me` requires an authenticated token with exactly one non-empty GUID subject. It returns only the account identified by that subject; callers cannot select another account. A valid subject without an account receives 404. This endpoint is read-only: changing usernames, email addresses, activation, roles, or permissions remains an administrative operation. No self-service profile update is currently offered.
- **Projects:** Project endpoints currently require authentication only, for both reads and writes. They do not enforce ownership, role, or stored permissions. Do not treat them as isolated per-user resources; define appropriate policies before exposing sensitive data.
- **Public endpoints:** Branding and login-link/token endpoints allow anonymous access.

The Blazor client uses the current token's role claims to show administration navigation and the users dashboard card only to administrators. Direct administration routes show access denied to other signed-in users and do not load their grids. This is presentation only: the browser does not validate the token, and the API remains responsible for authorization. See [ADR-030](adr/ADR-030-jwt-role-based-navigation.md).

Roles in JWTs are snapshots. Deactivation and role changes do not revoke issued tokens; they remain usable until expiry. Stored permission records are not enforced. First-administrator provisioning, session revocation, project-specific authorization, and any self-service edits require separate design before production use. See [user and access administration](administration-api.md) for API errors and retention.
