# ADR-039: Client-Side Paging and Sorting for List Endpoints

## Context

The Blazor grids (projects, employees, documents, users) need search, sorting, and paging. The API list endpoints currently return complete collections and expose no paging parameters. Building server-side paging now would add request/contract churn before data volumes justify it.

## Decision

List clients fetch the full collection once and perform search, sorting, and paging in memory: `EmployeesClient.LoadPageAsync`, `ProjectsClient.LoadPageAsync`, and `DocumentsClient.LoadPageAsync` each expose `*Query`/`*Page` records and implement the client-side slice. The `MudDataGrid` `ServerData` callback maps grid state to these queries.

## Consequences

- The API contract stays thin; list endpoints remain a simple collection GET.
- Every grid interaction refetches or reorders an already-loaded page only — the whole collection travels over the wire once per load.
- This is deliberate technical debt bounded by expected (small) data volumes; when volumes grow, server-side paging can be introduced behind the existing `*Query`/`*Page` shapes without changing page markup.
- Sorting uses `StringComparer.CurrentCultureIgnoreCase` followed by `Id` as a stable tie-breaker; unsupported sort fields throw `ArgumentOutOfRangeException`, keeping client sort keys aligned with the grid columns.

## Current implementation

`EmployeesClient.LoadPageAsync` is the reference implementation: filter by search term, project to `EmployeeRow`, order by the mapped `SortBy` key, then `Skip`/`Take` for the requested page and return `EmployeePage(items, totalCount)`. The same pattern is used for projects and documents.
