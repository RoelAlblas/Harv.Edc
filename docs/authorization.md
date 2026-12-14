# API authorization

The API validates bearer JWTs before applying these rules. Unauthenticated requests to protected endpoints receive 401; authenticated requests that do not meet a policy receive 403.

- **Administration:** All operations under `/api/users` (except `GET /api/users/me`), `/api/roles`, `/api/permissions`, `/api/role-permissions`, and `/api/user-roles` require the `admin` role. Role matching is case-insensitive. Knowing a user's ID does not grant access to their administration record.
- **Self-service:** `GET /api/users/me` requires an authenticated token with exactly one non-empty GUID subject. It returns only the account identified by that subject; callers cannot select another account. A valid subject without an account receives 404. This endpoint is read-only: changing usernames, email addresses, activation, roles, or permissions remains an administrative operation. No self-service profile update is currently offered.
- **Projects:** Reads require `projects.view`; create, update, and delete require `projects.create`, `projects.update`, and `projects.delete`, respectively. These policies do not enforce project ownership or per-project access.
- **Documents:** Reads require `documents.view`; create, update, and delete require `documents.create`, `documents.update`, and `documents.delete`, respectively. These policies do not enforce project ownership or per-project access. Document deletion is currently rejected by the application. Creating a document or changing its project in the UI also requires `projects.view` to select a project. Other document edits remain available without that permission.
- **Employees:** All operations under `/api/employees` require the `admin` role, except `GET /api/employees/lookup`, which any authenticated user may call. The lookup returns only employee IDs, numbers, and names for people pickers such as reviewer selection.
- **Reviews:** Review endpoints live under `/api/documents/{documentId}/revisions/{revisionId}/reviews`. Listing reviews requires `reviews.view`; starting a review, adding or closing comments, and submitting decisions require `reviews.manage`. Mutations also require the caller's user account to be linked to an Employee: the caller must be an assigned reviewer to submit a decision, and must be an assigned reviewer or the document owner to comment or close comments. The document owner cannot be assigned as a reviewer.
- **Public endpoints:** Branding and login-link/token endpoints allow anonymous access.

Permission comparisons are case-insensitive. The Blazor client uses the current token's role and permission claims to control navigation, direct-route access, and dashboard cards. This is presentation only: the browser does not validate the token, and the API remains responsible for authorization. See [ADR-030](adr/ADR-030-jwt-role-based-navigation.md) for the earlier role-based design.

Roles and permissions in JWTs are snapshots of assignments at sign-in. Deactivation and assignment changes do not revoke issued tokens; they remain usable until expiry. First-administrator provisioning, session revocation, project-specific authorization, and any self-service edits require separate design before production use. See [user and access administration](administration-api.md) for API errors and retention.

## Project details page

Clicking a project number in the projects grid opens `/projects/{id}` (requires `projects.view`). The right-hand Relations menu lists the project's documents (requires `documents.view`, loaded via `GET /api/documents?projectId=`) and a Users entry. The domain has no user-to-project link yet, so the Users relation only shows an explanatory message until that link is modelled.
