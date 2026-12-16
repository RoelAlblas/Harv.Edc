# Deployment and operations

Target environment: Windows Server + IIS + SQL Server. The API is a self-
contained ASP.NET Core application hosted behind the ASP.NET Core Module
(ANCM); the Blazor WebAssembly client is published as static files.

## Configuration and secrets

Never commit secrets to `appsettings.json`. In production, provide them through
environment variables or another non-committed configuration source
(Azure Key Vault, IIS environment variables on the app pool, or a secrets
manager). Required values:

| Setting | Purpose |
|---|---|
| `ConnectionStrings__Edc` | SQL Server connection string. Without it the app runs on the in-memory provider — unsuitable for production. |
| `Jwt__Key` | JWT signing key, at least 32 UTF-8 bytes. Generate once per environment (`[Convert]::ToBase64String((1..32 | ForEach-Object { Get-Random -Max 256 } -AsByte))` or similar) and store it in the secret store. Rotating it invalidates all issued tokens. |
| `Security__MasterKey` | Base64-encoded 32-byte master key for TOTP-secret encryption and recovery-code hashing (separate subkeys are derived via HKDF). Generate once per environment and store it in the secret store. Rotating it makes stored TOTP secrets and recovery codes unreadable — re-enroll all users afterwards. |
| `Email__SendGrid__ApiKey` | SendGrid API key for login-link e-mail. |
| `Email__SendGrid__SenderAddress` | Verified sender address. |
| `Email__LoginUrl` | Public base URL of the login page (HTTPS). |
| `Cors__AllowedOrigins__0` … | Allowed browser origins. |
| `Proxy__KnownProxies__0` … | IPs of trusted reverse proxies whose `X-Forwarded-*` headers are honored. |
| `RateLimiting__*` | Optional overrides for the built-in rate limits. |
| `Outbox__Enabled` / `Outbox__IntervalSeconds` / `Outbox__BatchSize` / `Outbox__MaxAttempts` | Domain-event outbox sweeper; defaults on, 15 s, 50, 5 attempts. |
| `Retention__Enabled` / `Retention__SweepIntervalHours` / `Retention__InitialDelaySeconds` | Automatic Obsolete → Archived sweep based on per-document `RetentionDays`; defaults on, every 24 h after a 60 s startup delay. |

Secret rotation: rotate `Jwt:Key` (forces re-login for everyone), the SendGrid
key, and the SQL credentials on a regular cadence and immediately after any
suspected leak. Rotate `Security:MasterKey` only with a re-enrollment plan —
it invalidates all stored TOTP secrets and recovery codes. After rotation,
restart the app pool.

## HTTPS and proxying

- Terminate TLS in IIS with a valid certificate; bind the site to HTTPS only.
- The application trusts forwarded headers only from proxies listed in
  `Proxy:KnownProxies`. Configure this when running behind ARR, a reverse
  proxy, or a load balancer, otherwise client IPs and scheme detection are
  wrong (which also breaks rate limiting per IP).
- The API sets security headers itself (`Content-Security-Policy`,
  `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`). Do not strip
  them in the proxy; add `Strict-Transport-Security` at the IIS/proxy level.

## Database

### Migrate

The API applies pending migrations automatically at startup when a relational
connection string is configured. For controlled rollouts you can also apply
them ahead of time:

```powershell
dotnet ef database update --project src/Harv.Edc.Infrastructure --startup-project src/Harv.Edc.Api --connection "<prod connection string>"
```

### Backup and restore

- Schedule regular full + differential backups with SQL Server Agent or your
  backup tool; keep at least one backup per deployed schema version.
- Before every deployment that contains a new migration: take a backup first.
- Restore procedure: restore the backup to a new name, verify it, then swap —
  or restore in place after stopping the app pool. Test the restore path
  regularly; an untested backup is not a backup.
- First admin recovery after restore or access loss: see
  `docs/first-admin-provisioning.md`.

## Deploy to IIS

1. Install the .NET Hosting Bundle on the server (matches the runtime version).
2. Build and publish:

   ```powershell
   dotnet publish src/Harv.Edc.Api -c Release -o publish/api
   dotnet publish src/Harv.Edc.Clients.Blazor -c Release -o publish/client
   ```

   (CI produces the same output as a `publish-<sha>` artifact.)
3. Take a database backup.
4. Stop the app pool (or use an app_offline.htm file for zero-downtime drain).
5. Replace the site contents with the new `publish` output. Keep
   `appsettings.Production.json`/environment variables outside the deployed
   folder or re-apply them after copying.
6. Apply migrations (see above).
7. Remove `app_offline.htm` / start the app pool.
8. Verify `GET /health/live` and `GET /health/ready` return healthy; the
   readiness check includes the database.

## Rollback

1. Take a backup of the current (broken) state for forensics.
2. Restore the pre-deployment backup **if the new deployment applied schema
   changes that broke the release** — note that data written since the backup
   is lost; prefer forward-fixing when possible.
3. Redeploy the previous publish output (keep the last known-good artifact —
  CI retains them for 14 days; archive release artifacts longer).
4. Start the app pool and verify the health endpoints.

## Dependency updates

- CI runs `dotnet list package --vulnerable --include-transitive` and
  `--deprecated`; review the output on every build and update promptly.
- Run `dotnet list package --outdated` monthly and prefer updates that are at
  least a week old. Re-run the full test suite, including the SQL Server
  integration tests below, before deploying an update.

## SQL Server integration tests

Most tests run against the in-memory provider. The tests under
`tests/Harv.Edc.Api.Tests/SqlServer` exercise real migrations, unique
constraints, and concurrent token exchange against a real SQL Server. They are
skipped unless the `EDC_TEST_SQLSERVER` environment variable points to a server
where the runner may create and drop databases:

```powershell
$env:EDC_TEST_SQLSERVER = "Server=(localdb)\MSSQLLocalDB;Integrated Security=true"
dotnet test tests/Harv.Edc.Api.Tests --filter "FullyQualifiedName~SqlServer"
```

Run them at least before every release and after every migration change.

## Logging and health

- Logs are emitted as single-line JSON to stdout/console; collect them with
  your log shipper. Responses carry an `X-Correlation-Id` response header —
  capture it in proxy logs for trace correlation.
- `/health/live` — process liveness.
- `/health/ready` — liveness plus SQL Server connectivity.
- Authentication endpoints are rate-limited; tune via `RateLimiting` config.
