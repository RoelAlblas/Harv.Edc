# ADR-023: Application Results and API Mapping

## Context

Application handlers need to communicate both successful use-case outcomes and expected failures to their callers. Throwing expected failures makes the handler contract incomplete and couples callers to exception handling, while returning HTTP types would couple Application to the API. The API must remain responsible for translating application outcomes into HTTP responses without owning use-case error decisions.

## Decision

Application request handlers return `Result<T>` containing the feature-specific result DTO on success or a typed `Error` on expected failure. Use the non-generic `Result` for operations whose success has no response value. Keep `Result`, `Error`, and handler contracts in BuildingBlocks/Application layers, never in Contracts or API-specific types.

Handlers return `Result<T>` directly, validate locally, and return validation and not-found errors without throwing. The BuildingBlocks `ValidateErrorAsync` validator extension converts FluentValidation failures to `Error.Validation`; handlers explicitly check and return that error before proceeding. BuildingBlocks therefore depends on FluentValidation, while the exception-based validation helper remains in Application. A shared Application result boundary converts established expected validation, not-found, conflict, and domain-rule exceptions from downstream operations into their corresponding `Error` variants. Handlers do not return HTTP types. Unexpected exceptions and cancellation are not converted to failure results and continue to propagate.

API endpoints consume handler results and map success to typed HTTP results and failure to Problem Details. Preserve operation-specific success statuses: creates return 201 Created, reads and updates return 200 OK, and deletes return 204 No Content. Map validation to 400, not-found to 404, unsupported operations to 422, and conflicts/domain-rule violations to 409. Unrecognized errors use a server-error status; unexpected exceptions continue through the API exception-handling middleware. Application must not reference ASP.NET Core, API projects, or HTTP response types.

This decision supersedes the earlier direct-DTO/exception-boundary approach for expected application outcomes.

## Consequences

- Handler contracts explicitly describe both success and expected failure without exposing exceptions as normal control flow.
- Application callers can inspect `Result<T>` without depending on HTTP or exception translation.
- HTTP status codes and Problem Details formatting remain centralized in API.
- Expected failure variants must be mapped and covered by tests at both the handler and API boundaries.
- Unexpected failures are not hidden by broad catches or success-shaped fallback results.

## Current implementation

`Harv.Edc.BuildingBlocks.Results` defines `Result`, `Result<T>`, and typed `Error` records. Application request inputs declare `Result<TDto>` response contracts, and handlers return results directly. Project, User, and Authorization handlers use the shared result boundary for expected downstream exceptions. Unexpected exceptions and cancellation propagate. Project, User, and Authorization endpoints map results to typed success/problem HTTP responses. The API retains its exception handler for failures outside the expected Result outcomes.
