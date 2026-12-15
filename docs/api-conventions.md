# API conventions

Conventions for the Harv.Edc HTTP API. New endpoints should follow these rules
so the surface stays predictable for clients.

## Versioning

- The current API is **v1 without a version segment** (`/api/...`). This is the
  contract the Blazor client and integrations rely on.
- Breaking changes (removed fields, changed types, new required request
  members, changed status codes) require a `/api/v2/...` route alongside the
  v1 route — never silently break v1. Prefer additive evolution: new optional
  fields and new endpoints are always allowed without a version bump.
- When v2 routes exist, v1 stays live for at least one release cycle and is
  marked deprecated in the OpenAPI description before removal.

## Requests and responses

- Request bodies are JSON records mapped per endpoint (one `*Request` record
  per feature), validated with data annotations (`[NonBlank]`, `[Required]`)
  at the endpoint and FluentValidation in the handler.
- `PATCH` uses **sparse semantics** (ADR-021): only supplied fields change;
  `null` means "leave unchanged". Nullable fields cannot be cleared through
  patch — use a dedicated endpoint when clearing must be possible.
- Results are shared contract records (`Harv.Edc.Contracts`); handlers return
  `Result<T>` and endpoints map failures through `Error.ToHttpResult()`.

## Errors

Failures map to RFC 7807 problem details:

| Error | HTTP |
|---|---|
| `validation_failed` | 400 with `errors` dictionary |
| `invalid_credentials` | 401 |
| `not_found` | 404 |
| `conflict` | 409 |
| `domain_rule_violation` | 409 |
| `not_supported` | 422 |

Rate-limited endpoints return 429. Unhandled failures stay generic — never
leak stack traces, secrets, or token material.

## Paging, sorting, and search

Administration list endpoints accept `?page=&pageSize=&search=&sortBy=&descending=`
with `PagingDefaults` (`pageSize` default 25, max 100). Non-admin list
endpoints (documents, revisions) currently return full lists filtered by
query parameters (e.g. `?projectId=`, `?ownerId=`); add the same
page/sort/search parameters there when data volume requires it — paging is
additive and therefore backwards compatible.

## Concurrency

- Login-link token exchange uses a serializable transaction so a link can only
  be consumed once (covered by the SQL Server integration tests).
- Uniqueness is enforced by database unique indexes; violations surface as
  `conflict` (409) via `UnitOfWork` translation.
- There is no optimistic-concurrency (ETag/`If-Match`) mechanism yet. If
  last-writer-wins updates become a problem, introduce a `rowversion`
  concurrency token and return 412/409 — treat that as a v2-visible change.

## Correlation and caching

- Every response carries `X-Correlation-Id`; send it back in bug reports and
  log it client-side on failures.
- Sensitive responses (`/api/settings`, branding, audit) are `no-store`.
  Authenticated data is never cached publicly.
