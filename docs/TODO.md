# Harv.Edc TODO

Openstaand werk voor de EDC-applicatie. Items zijn pas klaar als implementatie, documentatie en relevante tests rond zijn.

**Scope:** de applicatie hoeft zelf niet ISO-certificeerbaar te zijn, maar moet passen in een organisatie die ISO-gestuurd werkt (ISO 9001 §7.5 "documented information"). Keuze vastgelegd in ADR-043.

## ISO-documentbeheer (ISO 9001 §7.5 / document-lifecycle.md)

Kern om in een ISO-omgeving te passen:

- [ ] Bestandsopslag implementeren: upload/download per revisie, opslag buiten de database (ADR-005), checksum/integriteit. `Revision.FileReference` is nu alleen een string zonder echte bestandskoppeling.
- [ ] `Release()` verplichten dat er een echte file aan de revisie hangt (zoals `StartReview` al op FileReference controleert).
- [ ] Change reason verplichten bij lifecycle-transities; de audit-payload kent nu geen reden voor statuswijziging.
- [ ] Before/after-waarden in audit-payload; `RevisionUpdated` bevat nu alleen de nieuwe staat.
- [ ] Distributie + read receipt implementeren (BR-010): registreren welke medewerkers welke released revisie hebben ontvangen/gelezen.
- [ ] Ondersteuning voor documenten van externe oorsprong (ISO 9001 §7.5.3.2).
- [ ] API-tests voor de lifecycle-endpoints (release/obsolete/archive/cancel), BR-004-gedrag en de 409-foutpaden.
- [ ] ADR schrijven voor de lifecycle-transitie-endpoints en de BR-004-aanpak (auto-obsolete in `ControlledDocument.ReleaseRevision`).

Nice-to-have (organisatie kan dit ook procedureel afdekken):

- [ ] Retention policy: retentie-instelling per document/revisie en automatische Obsolete → Archived na verlopen retentie (nu handmatige archive-actie).
- [ ] "Uncontrolled copy"-watermark op downloads/prints van controlled documents.
- [ ] Periodieke review-datum op documenten (herbeoordelingscyclus).
- [ ] Besluiten over Approval Workflow (BR-005/BR-007): losse approval-stappen na de review implementeren, óf documentatie bijwerken naar "review = approval".

Buiten scope (alleen relevant bij certificering, ISO 13485 / 21 CFR Part 11):

- [ ] E-handtekening met re-authenticatie bij goedkeuring.

## User and access management

- [x] Define administrator and self-service authorization rules and test allowed and denied access. See `docs/authorization.md` for the read-only self-service boundary and remaining policy decisions.
- [x] Complete user, permission, and user-role API behavior, including duplicate and missing-reference errors. User deletion remains unexposed; see `docs/administration-api.md` for deactivation and retention requirements.
- [x] Complete and accessibility-test the administrator UI. Initial users, roles, permissions, and assignment grids and forms are available with English/Dutch labels and API error states; component-provided grid controls still need localization review.
- [x] Add server-side paging, sorting, and search for administration lists. Follow-up: dropdown lookups for assignments still load all records; consider an autocomplete.
- [x] Enforce stored permissions: the API uses named permission policies (`{area}.{operation}`) with `permission` claims in the JWT. See ADR-040.
- [ ] Establish a secure first-administrator provisioning and recovery procedure, and guard against accidental loss of administrative access.
- [ ] Define user deactivation, role-change and session-revocation behavior; JWT role claims remain valid until expiry.
- [ ] Test CRUD, validation, authorization, duplicate and missing records, and relationship constraints against SQL Server.

## Before public deployment

- [ ] Add login-link abuse controls, rate limiting, monitoring and incident response; verify behavior behind the IIS proxy.
- [ ] Add CI for restore, build, tests, dependency auditing and publish verification; document repeatable IIS deployment and rollback.
- [ ] Add SQL Server integration tests for migrations, constraints, transactions, and concurrent token exchange; document and exercise backup and restore.
- [ ] Add health/readiness checks, structured logging, request correlation, monitoring and alerts without logging secrets or login tokens.
- [ ] Document and verify production HTTPS, proxy configuration, secret storage and rotation, security headers, and dependency updates.

## Structuur en documentatie

- [ ] Add a root README with prerequisites, setup, first run, and deployment links.
- [ ] Establish API versioning and compatibility conventions; add pagination, sorting and optimistic concurrency examples where appropriate.
- [ ] Consider durable event delivery with an outbox and retries only where required. (Het audit-trail-deel van dit item is gerealiseerd; zie ADR-034/037.)
- [ ] ADRs nalopen tegen implementatie: ADR-007 bevat een verouderde migratiebeschrijving en ADR-027 beschrijft nog het oude ~30-kleurenschema (ADR-041 beschrijft het huidige 5-kleurenmodel).
