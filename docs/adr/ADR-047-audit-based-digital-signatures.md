# ADR-047: Audit-Based Digital Signatures

## Context

Document sign-off (release, review decisions, receipt confirmations) needed a
recorded "digital signature". Three options were considered:

1. **Audit-based sign-off**: a `RevisionSigned` domain event recorded through
   the existing `IAuditedActorEvent` → `AuditRecord` pipeline, including the
   signer, a `SignatureMeaning`, and a SHA-256 content hash of the revision.
2. **Re-authentication at signing** (21 CFR Part 11-style): the user proves
   their identity again at the moment of signing.
3. **External qualified signature** (eIDAS) via DocuSign/Signhost.

ADR-043 already scoped the application to ISO environment fit, not
certification, so option 3 is unnecessary and option 2 exceeds current needs
(though it becomes feasible now that password/TOTP authentication exists —
ADR-046).

## Decision

Option 1: signatures are **audit records**, not a separate aggregate.

- `Revision.Sign(signedById, meaning)` raises `RevisionSigned` with a
  `ContentHash` over `Id | DocumentId | RevisionNumber | FileReference |
  Metadata`, binding the signature to that exact revision content.
- `Revision.Release()` signs automatically; `SubmitReviewDecisionHandler`
  signs each accept/reject decision; `ConfirmReceiptHandler` signs
  distributions with `ReceiptConfirmation`.
- The UI requires an explicit "I digitally sign" checkbox before the release,
  review-decision or receipt action can be submitted.

## Consequences

- Signatures are attributable, timestamped, immutable (append-only audit
  trail) and verifiable against tampered content via `ContentHash`.
- This is evidence-grade for ISO 9001 processes but **not** 21 CFR Part 11:
  there is no re-authentication at signing and no manifestation of the
  signature on the document itself. If certification becomes a goal, add
  re-authentication at signing (the password/TOTP infrastructure from ADR-046
  provides the mechanism) and reconsider this ADR together with ADR-043.
- The e-signature item in `docs/TODO.md` should be updated to reflect that
  audit-based signing is implemented.
