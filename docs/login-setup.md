# Local passwordless login setup

The API sends links using SendGrid and the Blazor client exchanges them for an API token. This setup uses the HTTPS launch profiles: the client is `https://localhost:7105` and the API is `https://localhost:7265`. Trust the local development HTTPS certificate if necessary (`dotnet dev-certs https --trust`).

## Configure the API

1. In SendGrid, verify a sender address or domain and create an API key with Mail Send permission. Use the verified address as the sender.
2. In Visual Studio, right-click `Harv.Edc.Api` and select **Manage User Secrets**. Add the values below to the secrets file; replace the placeholders locally and never commit or share the API key, database credentials, or JWT signing key:

   ```json
   {
	 "Email:SendGrid:ApiKey": "<your-sendgrid-api-key>",
	 "Email:SendGrid:SenderAddress": "<your-verified-sender-address>",
	 "ConnectionStrings:Edc": "<your-sql-server-connection-string>",
	 "Jwt:Key": "<your-secret-signing-key-at-least-32-bytes>",
	 "Security:MasterKey": "<base64-encoded-32-byte-key>"
   }
   ```

   User Secrets are local to the current Windows user, are not encrypted, and are loaded for the API in the Development environment. They are not deployed with the application. Use a secure server-side secret store for production. The JWT key must be at least 32 UTF-8 bytes and must be generated securely for each environment; changing it invalidates existing tokens. `Security:MasterKey` encrypts TOTP secrets and hashes recovery codes; generate it once per environment (e.g. `[Convert]::ToBase64String((1..32 | ForEach-Object { Get-Random -Max 256 } -AsByte))`) — changing it makes existing 2FA enrollments unusable.

   The development configuration sets `Email:LoginUrl` to `https://localhost:7105/login`. The Blazor configuration points `ApiBaseUrl` at `https://localhost:7265/`. Update both and the API's allowed CORS origins if using different addresses. Configure matching `Jwt:Issuer` and `Jwt:Audience` settings for your environment.
3. Apply the Infrastructure EF Core migrations to the intended SQL Server database using the team's reviewed database deployment procedure. Confirm the `Users`, `LoginLinkTokens`, and `Settings` tables exist. Do not apply a migration to a shared database without approval and a backup. The EF design-time factory requires the `ConnectionStrings__Edc` environment variable explicitly; it does not read API User Secrets. For a local database, set that variable securely in the current PowerShell session to the intended connection string, then run from the repository root:

   ```powershell
   dotnet ef database update --project src\Harv.Edc.Infrastructure --startup-project src\Harv.Edc.Api --context EdcDbContext
   ```

   Install a compatible `dotnet-ef` tool if necessary. Remove the environment variable from the session when finished.
4. Provision an initial active administrator and its `admin` role assignment using an approved database/user-provisioning process. Creating a SendGrid account does not create an application user. Once an administrator can sign in, the administration screens and administrator-only API can create users and assign roles. A first-administrator provisioning workflow is not yet provided. User deactivation is supported. Administrators can also permanently delete a user from the user detail page: deletion requires typing the user's e-mail address to confirm, is refused while the user is linked to an employee (unlink the employee first) or while the user is the last active administrator, and removes the account, its role assignments, and all sign-in artifacts (tokens, recovery codes, challenges). Deleting or deactivating a user invalidates their existing access tokens immediately — the API rejects tokens whose subject no longer resolves to an active user.
5. Start both projects with their HTTPS profiles. Open `https://localhost:7105`, enter the registered email, and request a link. Open the link in the same browser and click **Sign in**. The website response is deliberately identical for known and unknown addresses. An address without an active account receives an informational email instead of a link; it does not create an account or token.

The callback removes the one-time token from the visible URL after the application starts and requires an explicit confirmation before exchanging it. Links expire after 15 minutes and can be used once. The issued JWT is valid for 60 minutes (`Jwt:ExpiryMinutes`), is sent only to the configured API origin, and lives only in memory. A rotating refresh token in an `HttpOnly; Secure` cookie (`edc_refresh`, scoped to `/api/auth`) keeps the session alive for 24 hours (`Jwt:RefreshExpiryMinutes`); the client refreshes transparently on 401 responses and on startup. Signing out revokes the refresh token and clears the cookie. Reusing a rotated refresh token revokes the whole session family (theft detection).

Both sign-in and no-account emails have a plain-text alternative and remain readable when images are blocked.

## Additional sign-in methods

Besides the e-mail link, administrators can enable **username + password** and **username + password + two-factor** sign-in under **Settings → Sign-in methods** (ADR-046). The toggles are cumulative: enabling passwords keeps the e-mail link enabled, and enabling two-factor enables all three. Passwords are stored as PBKDF2-SHA256 hashes, must be at least 12 characters with upper/lowercase letters and a digit, and accounts lock for 15 minutes after 5 failed attempts.

Two-factor uses TOTP (RFC 6238) and works with any authenticator app (Bitwarden, Google/Microsoft Authenticator, etc.). Users enroll under **My account**, where they also change their password; enrollment returns 10 single-use recovery codes.

Users who only signed in by e-mail link have no password. They can set one via **Forgot your password?** on the sign-in page, which mails a one-time reset link to `/reset-password`. The link target is `Email:PasswordResetUrl`, or `{Email:LoginUrl}/reset-password` when unset — ensure `Email:LoginUrl` points at the client origin (`https://localhost:7105` in development) so the derived reset URL is correct.

## Account activation

When password sign-in is enabled, creating a user under **Administration → Users** automatically sends an activation email. The email contains a one-time link (valid 7 days) to `/reset-password?...&purpose=setup` where the new user sets their password. When two-factor sign-in is enabled, the same page immediately offers authenticator enrollment — the password entered serves as re-authentication, so nothing is typed twice. After setup completes, the user is signed in directly and the application opens.

An account without a password is sealed: it cannot sign in by any method. Requesting an e-mail sign-in link for such an account sends the activation email instead, and exchanging a previously issued sign-in token is rejected. Once the user sets a password, e-mail-link sign-in works again.

The user detail page shows the activation state and offers **Send activation email** (`POST /api/users/{id}/activation`, admin only, rate-limited) for lost or expired links. It returns 404 for unknown users and 409 when the account is already activated or password sign-in is disabled. When password sign-in is disabled, creating a user sends no email — e-mail-link sign-in is the normal method in that configuration.

A successful password reset returns a sign-in token so the flow can continue without re-entering credentials — except for accounts that already have two-factor enrolled: for them the e-mail link alone may not create a session, and they sign in normally with password and authenticator code.

## Company branding and sender

Apply the `AddSettings` database migration, then sign in as an administrator and configure **Settings**. The company name is stored in the general `Settings` table, must be a non-empty single line of at most 100 characters, and is used by the website, emails and sender display name. Until saved, the existing API `Branding:CompanyName` configuration remains the fallback (default `Harv EDC`), so upgrades retain their current name. Once saved, the database value takes precedence; configuration no longer changes it. Administrators may also specify public absolute HTTPS URLs (without credentials, at most 2048 characters) for the favicon and sign-in background, and choose English, Dutch, or browser language as the default. Empty image URLs retain the theme assets. These URLs must be reachable by visitors and must not contain secrets; image hosting may receive visitor requests. The anonymous, non-cacheable `GET /api/branding` endpoint exposes these public settings. An unavailable database or API produces an error rather than silently reverting to another name.

Each site's public `wwwroot/theme` folder contains `theme.css`, the login background image, `logo.svg`, and `favicon.svg`. Replace these files and customize the CSS variables and `.login-page` background for the company. Settings image URLs override the theme's favicon and login background after branding loads; clearing a URL restores the corresponding theme asset. Image URLs in `theme.css` are relative to the stylesheet. The stylesheet is loaded for the initial loading screen and the application. The authenticated shell uses the configured text color for page labels and administration grid text, and selection background for the active menu item; `--app-sidebar-active` is its fallback when `--theme-selection-background` is absent. Primary buttons use the configured button background and text colors, and administration icons use the accent color. Destructive actions retain their error color. Check text, buttons, validation messages, and keyboard-focus contrast, including the active menu item. Clear browser or proxy caches after updating assets.

The main workspace has a soft shadow and a blue-gray background; customize its color using `--app-background` in `theme.css`. The saved Settings theme is applied when the website opens and to both login emails. Page text, administration grid text, page icons, and active navigation text use a contrasting fallback when their configured colors are not readable against their respective backgrounds; the saved colors remain unchanged. Grid text uses a 3:1 fallback threshold, so choose a color with at least 4.5:1 contrast for accessible normal-sized text. The dashboard card uses the panel, text, and accent colors. Email panel, border, text, company name, button background and text, button border, and link colors use the corresponding panel, input border, text, company name, button background and text, and accent settings. Set the email's outer background separately with **Email background** in Settings. **Reset theme colors** reads the original colors from `theme.css`, including `--theme-email-background`, and immediately saves and applies them along with any other edits in the form. The form must be valid for the reset to be saved. If a site color has not been saved, its `Branding:Email` value is used instead. The optional email logo remains configured under `Branding:Email` in the API. Colors may be six-digit hexadecimal values or RGB/RGBA values; hexadecimal colors are recommended for email client compatibility. Optional `LogoUrl` must be an absolute HTTPS URL without embedded credentials; omit it for text-only branding. The logo must be reachable by recipients' email clients and should not require authentication. Email fallback defaults are:

| Setting | Default |
| --- | --- |
| `Background` | `#001735` |
| `Panel` | `#002547` |
| `Border` | `#176a95` |
| `Text` | `#ffffff` |
| `Accent` | `#70dcff` |
| `ButtonBackground` | `#075c92` |
| `ButtonBorder` | `#5cccf2` |
| `ButtonText` | `#ffffff` |
| `Link` | `#a7eaff` |
| `LogoUrl` | Not configured |

For example, set `Branding__Email__Background` and `Branding__Email__LogoUrl` as API environment variables. Invalid name or email theme configuration prevents API startup. Test custom colors for contrast and check both email types with images blocked; the company name is also rendered as text.

Set `Email:SendGrid:SenderAddress` to the company's authorized sender address and configure the corresponding SendGrid API key securely on the server. The address or domain must be verified in the SendGrid account used for that installation. A display name alone does not make the company the sender, create a mailbox, or guarantee delivery. Follow SendGrid's domain authentication and DNS instructions and confirm with the domain owner before sending.

## IIS deployment per company

1. Publish the API and Blazor client to separate release directories. Configure each company's IIS websites, HTTPS bindings and certificates, application pool identities, and separate API/database/document storage. Install supported, patched .NET runtimes and the ASP.NET Core Hosting Bundle appropriate for the deployed version. Do not use the development launch profiles in production. Review the shipped `Kestrel:Endpoints` localhost settings for the chosen IIS hosting model and override or remove them as appropriate; configure the public IIS bindings separately.
2. In protected server-side configuration, set the company's database connection, JWT key/issuer/audience, SendGrid key and verified sender, and `Email:LoginUrl` to the public HTTPS client URL ending in `/login`. Apply the reviewed migrations and set the company name from the administrator settings page. `Branding:CompanyName` remains an optional fallback before the first save. Supply secrets through a secure server-side store or appropriately protected IIS configuration. Environment variables use double underscores in place of `:`.
3. Set `Cors:AllowedOrigins` to the exact public client origins when the browser accesses a different API origin, for example `Cors__AllowedOrigins__0=https://company.example`. Include a non-default port if used; omit paths, query strings, and trailing slashes. Use HTTPS in production, and list only trusted origins. An empty list permits no cross-origin browser access; same-origin requests do not need CORS. Invalid origins prevent startup. The API does not require CORS for server-to-server callers.
4. Store the company's public client configuration outside the release directory and copy it to the published client's `wwwroot\appsettings.json` before switching IIS to that release. It must contain the HTTPS API base URL with a trailing slash, for example `{ "ApiBaseUrl": "https://api.company.example/" }`. Ensure it points to this company's API, not localhost or another company's API. Client configuration and all theme assets are public: never put credentials, connection strings, or signing keys there.
5. Keep a versioned copy of each company's complete `theme` directory outside publish destinations. Either map the site's `/theme` as an IIS virtual directory to that folder, or copy its contents into the new release's `wwwroot\theme` after publishing and before switching traffic. Grant the application pool read access, restrict write access to authorized deployment staff, and verify that the URL serves the intended logo, favicon, stylesheet, and background. Do not publish over the only copy of a customized theme. Use separate company folders and ensure the IIS virtual-directory mapping remains configured when changing releases.
6. Smoke-test the public branding endpoint, website, logo/favicon, login and no-account emails, CORS, and login callback against the correct company API and database. Test an unapproved origin is not allowed. Verify HTTPS, contrast and blocked-image behavior. Cache invalidation may be necessary for changed assets. Keep the prior release, client configuration and theme version for rollback; restore matching versions together.

This is installation-level branding, not multi-company isolation: it does not select a company by recipient or isolate customer data. Database, document storage, and secrets require separate configuration and isolation.

Choose English or Nederlands on the sign-in page. The selected language is used for both login emails and API requests. If the administrator sets English or Nederlands as the default language in Settings, that default is used for the sign-in page and login emails for every visitor who has not chosen a different language in this browser. A choice that differs from the default is stored in this browser's local storage when available and is used on later visits; selecting the default again removes it. If the default is browser language (the initial setting), a stored choice is used first, otherwise the browser language determines the initial choice; unsupported languages fall back to English. Other API clients can request a language with `Accept-Language: en` or `Accept-Language: nl`. Requests without an `Accept-Language` header use the default language saved in Settings (English when the default is browser language), and a request header always takes precedence over that default.

## Troubleshooting

- If no email arrives, verify that the account is active, the SendGrid sender is verified, the key has Mail Send permission, and check SendGrid activity, spam, and API logs. SendGrid accepting a message does not guarantee delivery.
- If the link cannot be used, check that it points to the client URL and is neither expired nor previously exchanged; request a new link. A second exchange is rejected.
- If the client cannot reach the API, verify both HTTPS profiles, the development certificates, `ApiBaseUrl`, and allowed CORS origins.
- If the API reports a database error, verify the SQL connection and that the migration was applied to that database. No user is automatically created.
- Before exposing this flow publicly, add and verify abuse controls (including rate limiting), secure production secret storage, production HTTPS and origin configuration, and monitoring. Do not use the development settings in production.
