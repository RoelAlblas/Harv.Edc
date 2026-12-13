# ADR-010: Frontend In Same Repository

## Context

The EDC system requires a user-facing frontend alongside its API and backend. Keeping these components in separate repositories would make cross-component changes and compatibility review harder to coordinate.

## Decision

Keep the frontend source in the same Git repository and solution as the EDC API and backend. The frontend remains a distinct application project with its own UI responsibilities; sharing a repository does not make it part of the Domain or Application layers. The frontend communicates with backend capabilities through the API defined by [ADR-013](ADR-013-api-first-architecture.md).

## Consequences

- Changes spanning the frontend, API, and backend can be reviewed and versioned together.
- The repository and solution will include a dedicated frontend project.
- Repository co-location does not require the frontend and API to share a deployment unit or release cadence.
- The frontend technology is selected separately in [ADR-012](ADR-012-blazor-chosen-as-primary-frontend.md).

## Current implementation

The solution contains the standalone `Harv.Edc.Clients.Blazor` WebAssembly frontend alongside the API and backend projects. The client calls the API and can be deployed separately.
