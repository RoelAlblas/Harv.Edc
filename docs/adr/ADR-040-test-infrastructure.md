# ADR-040: Test Infrastructure — In-Memory Provider for API Tests, Fake Repositories for Application Tests

## Context

Handlers and endpoints need fast, deterministic verification without a real SQL Server. Two different seams need test doubles: HTTP endpoints and Blazor pages need a running API surface; application handlers need `IRepository<T>` and `IUnitOfWork` collaborators.

## Decision

- API and bUnit tests run against `ProjectApiFactory`, a `WebApplicationFactory` that swaps `EdcDbContext` for the EF Core InMemory provider and seeds an administrator principal. bUnit fixtures register the Blazor clients their page under test needs (`EmployeesClient`, `DocumentsClient`, `UsersClient`, `ProjectsClient`, and so on) on a mock `HttpMessageHandler` so pages render the same way production does.
- Application tests instantiate handlers directly with hand-written `IRepository<T>` fakes (`FakeEmployeeRepository`, `UnusedEmployees`, `MissingRepository<T>`) and `UnusedUnitOfWork`. Fakes either hold the data a test needs or throw, proving unused dependencies are never touched.
- Repository registration is open-generic (`IRepository<>` → `GenericRepository<>`), so wiring a new aggregate requires no DI or factory changes — only a new fake where tests exercise it.

## Consequences

- The full suite runs in seconds and needs no database, container, or network.
- InMemory does not enforce foreign keys or unique indexes, so uniqueness and `Restrict` delete rules are verified at handler level (`AdministrationChecks`, `DeleteEmployeeHandler`) rather than through the provider.
- Handlers must not rely on `AutoInclude` behavior when a value is needed for output, because fakes do not join navigations; handlers resolve display names through the repository.
- Every new handler dependency (`IRepository<X>`) needs a corresponding fake or `Missing*` stub in the affected test fixtures; the architecture tests' handler-completeness check catches handlers left without registrations.

## Current implementation

`tests/Harv.Edc.Api.Tests/ProjectApiFactory.cs` hosts the API under EF InMemory and exposes seeded JWT clients; bUnit tests build the Blazor services on top of it plus a request-inspecting mock handler. `tests/Harv.Edc.Application.Tests` contains the fake repositories used by handler tests such as `ProjectUseCaseTests`, `ProjectValidationTests`, and `DirectHandlerValidationTests`.
