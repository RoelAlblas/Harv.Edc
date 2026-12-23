# ADR-025: Passwordless Email-Link Authentication

## Context

The previous JWT issuance flow authenticated username/password records loaded from a JSON file. The current `User` entity has no password field and is persisted in the application database, so the file-backed credential model no longer matches the identity model. Users should sign in by receiving and following a link sent to their registered email address.

## Decision

Use passwordless email-link authentication for issuing JWTs:

1. An unauthenticated client submits an email address to request a sign-in link.
2. The application looks up an active user by email. The request response does not disclose whether the address is registered. If no active account matches, send an informational email to the submitted address without creating a login token.
3. For an eligible user, generate a cryptographically random, short-lived, single-use token. Persist only its SHA-256 hash, along with user association, expiry, creation, and consumption state.
4. Send the raw token only in a link to the configured application login URL. The link token expires after 15 minutes.
5. The client exchanges the link token for a JWT. Reject invalid, expired, consumed, and inactive-user tokens. Consume a valid token before issuing the JWT, using a transaction where the database provider supports it.
6. Issue the JWT from the persisted user identity and role assignments. Include the user ID as subject, username and email identity claims, and one role claim for each assigned role.

Keep email delivery behind the Application-owned `IEmailService` abstraction. Use the SendGrid Infrastructure adapter with a Mail Send API key and a verified sender address. Configure the API key as a secret and the frontend login URL separately; do not bind Application to the provider SDK.

The JSON user store and username/password login are retired. Do not silently fall back to JSON credentials or create demo users. Database schema changes for login-link tokens must be applied through the repository's database deployment process before enabling this flow against a persistent SQL database.

## Consequences

- Authentication uses the same persisted user and role model as the rest of the application.
- Login tokens are not recoverable from the database if its contents are exposed, and successful tokens cannot be reused.
- The user must have access to their registered email inbox to sign in.
- Email delivery and login-link URL configuration are runtime requirements for requesting links.
- Unknown and inactive addresses receive an email, so unauthenticated requests can incur delivery costs or be abused to send unwanted messages. Rate limiting and monitoring are required before public deployment.
- The database must persist login-link token records; SQL configuration and schema deployment are separate operational prerequisites.
- JWT role claims reflect roles assigned when the token is issued; role changes do not alter already-issued JWTs.
- The SendGrid adapter can be replaced without changing use cases or API contracts.
- The Blazor client keeps its access JWT in memory only. Sessions persist through a rotating refresh token in an `HttpOnly; Secure; SameSite=None` cookie scoped to `/api/auth` (`edc_refresh`, 24h absolute lifetime via `Jwt:RefreshExpiryMinutes`): JS can never read it. `POST /api/auth/refresh` rotates the token per use with family-revocation on reuse (theft detection); `POST /api/auth/logout` revokes it and clears the cookie. The access JWT stays short-lived (`Jwt:ExpiryMinutes`, 60m) and the client handler transparently refreshes on 401. Server-side revocation (token denylist, deactivated users) still applies on every request.
- Login emails use the language negotiated for the request, as described in [ADR-026](ADR-026-english-and-dutch-localization.md).
- The company name and verified SendGrid sender are configured per installation. This branding does not provide multi-company data isolation.

## Current implementation

`POST /api/auth/login-link` accepts an email address and returns the same success response whether or not an active account was found. If there is no active account, it sends an informational email and creates no token. `POST /api/auth/token` exchanges a login-link token for a JWT. Infrastructure stores SHA-256 token hashes in `LoginLinkTokens`, sets a 15-minute expiry, and resolves JWT identity and roles from `Users`, `UserRoles`, and `Roles`. `IEmailService` uses SendGrid; configuration supplies its API key, verified sender address, and the frontend login URL. The Blazor `/login` page asks for confirmation before exchanging the token and removes the token from the visible browser URL. Its in-memory session supplies the JWT on requests to the configured API origin. The `Edc` SQL connection string is optional at API startup, but database-backed login cannot run without a configured database and the corresponding schema. See [local login setup](../login-setup.md).

## Related decisions

- [ADR-008: Clean Architecture Structure](ADR-008-clean-architecture-structure.md)
- [ADR-011: Shared Contracts Project](ADR-011-shared-contracts-project.md)
- [ADR-013: API First Architecture](ADR-013-api-first-architecture.md)
- [ADR-016: Vertical Slice Architecture](ADR-016-vertical-slice-architecture.md)
