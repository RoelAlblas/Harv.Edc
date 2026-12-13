# ADR-012: Blazor Chosen As Primary Frontend

## Context

The EDC system needs a maintainable web frontend that integrates with the .NET backend and can use the shared API contracts. At the time of this decision, the repository had no frontend implementation.

## Decision

Use Blazor as the primary frontend framework for the EDC web application. Keep the frontend as a separate application project in the same repository, as specified by [ADR-010](ADR-010-frontend-in-same-repository.md). The frontend consumes backend capabilities through the API and uses the public contracts defined in [ADR-011](ADR-011-shared-contracts-project.md); it does not access persistence or Domain internals directly.

This decision selects Blazor but does not choose a Blazor hosting or render mode, deployment model, or authentication flow. Those choices require a separate implementation decision based on operational and product requirements.

## Consequences

- The team can build the UI using the .NET ecosystem and C#.
- The frontend remains decoupled from backend internals through the API boundary.
- Hosting, render mode, client-side state, and frontend-specific security details must be evaluated for each deployment.

## Current implementation

`Harv.Edc.Clients.Blazor` is a standalone Blazor WebAssembly client in the solution. It calls the API and keeps its login session in memory. See [ADR-025](ADR-025-passwordless-email-link-authentication.md) and [login setup](../login-setup.md) for the current authentication and deployment configuration.
