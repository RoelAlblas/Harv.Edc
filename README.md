# Harv.Edc

Electronic Document Control (EDC) for ISO 9001-oriented environments:
controlled documents with revision lifecycles, reviews, distributions with
read receipts, and a full audit trail. Clean Architecture in .NET with a
Blazor WebAssembly client.

## Prerequisites

- .NET SDK 11 (see `global.json` / installed SDK 11.0.1xx)
- `dotnet ef` tool (`dotnet tool install -g dotnet-ef`) for migrations
- SQL Server or LocalDB for database-backed runs — without a connection string
  the API falls back to an in-memory store
- No other infrastructure required (no Docker)

## Solution layout

| Project | Role |
|---|---|
| `src/Harv.Edc.Domain` | Aggregates, domain events, business rules (BR-001…BR-011) |
| `src/Harv.Edc.Application` | Use-case handlers (vertical slices), validators, abstractions |
| `src/Harv.Edc.Infrastructure` | EF Core persistence, repositories, e-mail, JWT |
| `src/Harv.Edc.Api` | Minimal API endpoints, auth, health checks, rate limiting |
| `src/Harv.Edc.Contracts` | Shared request/result records |
| `src/Harv.Edc.Clients.Blazor` | Blazor WebAssembly client (EN/NL) |
| `src/Harv.Edc.BuildingBlocks` | Result/Error types, request-handler plumbing |
| `tests/` | Domain, Application, BuildingBlocks and API (bUnit + WebApplicationFactory) tests |

## First run

```powershell
dotnet restore Harv.Edc.slnx
dotnet build Harv.Edc.slnx
dotnet run --project src/Harv.Edc.Api        # API on https://localhost:7265
dotnet run --project src/Harv.Edc.Clients.Blazor
```

Configure `ConnectionStrings:Edc`, `Jwt:Key` (≥32 bytes), `Security:MasterKey`
(base64 32 bytes) and the SendGrid
e-mail settings via user-secrets or environment variables; see
`docs/deployment.md` for the full configuration table. The API applies pending
migrations at startup against the configured database.

Create the first administrator with `docs/sql/bootstrap-first-admin.sql` —
procedure and recovery in `docs/first-admin-provisioning.md`.

## Tests

```powershell
dotnet test Harv.Edc.slnx
```

SQL Server integration tests are env-gated and skip without a connection
string:

```powershell
$env:EDC_TEST_SQLSERVER = "Server=(localdb)\MSSQLLocalDB;Integrated Security=true"
dotnet test tests/Harv.Edc.Api.Tests --filter "FullyQualifiedName~SqlServer"
```

## Documentation

- `docs/TODO.md` — prioritized backlog (P1/P2/P3)
- `docs/document-lifecycle.md` — lifecycle states and business rules
- `docs/bounded-contexts.md` — context map (incl. not-yet-built contexts)
- `docs/authorization.md` — roles, permissions, session behavior
- `docs/deployment.md` — IIS deployment, rollback, backup/restore, secrets
- `docs/first-admin-provisioning.md` — admin bootstrap and recovery
- `docs/api-conventions.md` — versioning, paging, sorting, error format
- `docs/adr/` — architecture decision records
