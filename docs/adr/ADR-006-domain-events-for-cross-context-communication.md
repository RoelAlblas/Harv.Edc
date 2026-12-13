# ADR-006: Domain Events For Cross Context Communication

## Context

The EDC domain is split into bounded contexts that own separate responsibilities and models. The [bounded-context overview](../bounded-contexts.md) describes flows such as `RevisionCreated` to Review, `ReviewCompleted` to Approval, and `RevisionReleased` to Distribution. The [event catalog](../domain-events.md) lists domain facts that need to be recorded or consumed.

## Decision

Use domain events to communicate facts across bounded-context boundaries. The context that owns a fact publishes its event; consuming contexts react using the event and relevant entity IDs, without directly changing another context's model or accessing its database tables. Events describe something that has happened, such as `ReviewCompleted`, `ApprovalGranted`, or `RevisionReleased`. Compliance consumes relevant events to create audit records.

The template uses immediate in-process delivery within one running application after `IUnitOfWork.SaveChangesAsync` successfully saves changes. It does not use a broker or transactional outbox. Reliable cross-process event delivery requires a separate design.

## Consequences

- Bounded contexts remain independently responsible for their data and business rules.
- In-process handlers run sequentially after the database save. If a handler fails, the exception propagates, but the saved changes are not rolled back; later handlers might not run. Events are not persisted or automatically retried. A restart can lose pending notifications, and an external transaction may not yet be committed when handlers run.
- Event names and payloads are contracts; changes require compatibility review.
- Reliable publication and consumption, including duplicate handling and transactional consistency, require a separate implementation design.

## Current implementation

`AggregateRoot` collects events, `Project` raises `ProjectCreated`, and `UnitOfWork` dispatches tracked aggregate events through `IDomainEventDispatcher` after a successful save. Register an `IDomainEventHandler` implementation with dependency injection to react; `DomainEventHandler<TEvent>` provides typed handling. No production listener is registered by default. Direct `DbContext.SaveChangesAsync` calls do not dispatch these events. This example does not implement the future Revision events or cross-process delivery.
