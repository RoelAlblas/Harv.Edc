# ADR-049: Revision Owner

## Context

A ControlledDocument has an Owner (an `Employee`) accountable for the document as a whole. In practice different revisions are often prepared by different people — for example a specialist drafts revision B while the document owner remains accountable for the document. Review permissions and notifications need a per-revision responsible person distinct from the document owner.

## Decision

`Revision` gains an optional `OwnerId` reference to `Employee` (navigation `Owner`). The owner can be assigned at creation (`AddRevision`) and changed via `Patch` or `AssignOwner`. Unlike other revision fields, owner assignment is allowed in any status — accountability can be transferred without editing the (possibly immutable) revision content.

- The foreign key uses `Restrict` delete behaviour and is indexed (`IX_Revisions_OwnerId`); an employee who owns revisions cannot be removed.
- Owner changes raise `RevisionUpdated` with old/new owner IDs and `ActorEmployeeId`, keeping transfers attributable in the audit trail.
- The revision owner is separate from the document owner: review comment rights and the four-eyes reviewer exclusion remain tied to the **document** owner (`DocumentOwnerId` is exposed on `RevisionResult` so clients can apply those rules).

## Consequences

- Responsibility can be delegated per revision while accountability at document level stays with the document owner.
- Clients can display "who prepared this revision" without loading the document graph.
- Future notification/distribution rules can target the revision owner without schema changes.
