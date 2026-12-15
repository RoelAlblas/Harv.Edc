# Harv.Edc TODO

Openstaand werk voor de EDC-applicatie. Items zijn pas klaar als implementatie, documentatie en relevante tests rond zijn.

**Scope:** de applicatie hoeft zelf niet ISO-certificeerbaar te zijn, maar moet passen in een organisatie die ISO-gestuurd werkt (ISO 9001 §7.5 "documented information"). Keuze vastgelegd in ADR-043.

**Prioriteit:** `P1` = nodig voor ISO-fit of eerste release · `P2` = belangrijk, niet blokkerend · `P3` = nice-to-have. Items onder "Buiten scope" krijgen geen prioriteit.

## ISO-documentbeheer (ISO 9001 §7.5 / document-lifecycle.md)

Kern om in een ISO-omgeving te passen:

- [ ] **P1** Bestandsopslag implementeren: upload/download per revisie, opslag buiten de database (ADR-005), checksum/integriteit. `Revision.FileReference` is nu alleen een string zonder echte bestandskoppeling; introduceer een `StoredFile`-entiteit of value object (bestandsnaam, grootte, checksum, contenttype, opslagpad).
- [x] **P1** `Release()` verplichten dat er een echte file aan de revisie hangt (zoals `StartReview` al op FileReference controleert).
- [x] **P1** Change reason verplichten bij lifecycle-transities; de audit-payload kent nu geen reden voor statuswijziging.
- [x] **P1** Before/after-waarden in audit-payload; `RevisionUpdated` bevat nu alleen de nieuwe staat.
- [x] **P1** Distributie + read receipt implementeren (BR-010): registreren welke medewerkers welke released revisie hebben ontvangen/gelezen.
- [x] **P1** API-tests voor de lifecycle-endpoints (release/obsolete/archive/cancel), BR-004-gedrag en de 409-foutpaden.
- [ ] **P2** `ChangeReason` (reden van wijziging) als veld op `Revision`: de "waarom bestaat deze revisie", los van de reden bij statusovergangen.
- [ ] **P2** `CancelledReason` vastleggen bij `Revision.Cancel()`; de annuleringsreden verdwijnt nu terwijl die bij een terminal status juist audit-relevant is.
- [ ] **P2** `EffectiveDate` (geldig-vanaf) op `Revision`; die kan later liggen dan `ReleasedDate`.
- [ ] **P2** Ondersteuning voor documenten van externe oorsprong (ISO 9001 §7.5.3.2); kan met een `Origin`-veld op `ControlledDocument`, geen aparte entiteit nodig.
- [ ] **P2** ADR schrijven voor de lifecycle-transitie-endpoints en de BR-004-aanpak (auto-obsolete in `ControlledDocument.ReleaseRevision`).

Nice-to-have (organisatie kan dit ook procedureel afdekken):

- [ ] **P3** Retention policy: retentie-instelling per document/revisie en automatische Obsolete → Archived na verlopen retentie (nu handmatige archive-actie).
- [ ] **P3** "Uncontrolled copy"-watermark op downloads/prints van controlled documents.
- [ ] **P3** Periodieke review-datum op documenten (herbeoordelingscyclus).
- [ ] **P2** Besluiten over Approval Workflow (BR-005/BR-007): losse approval-stappen na de review implementeren, óf documentatie bijwerken naar "review = approval".
- [ ] **P3** `ReplacesRevisionId` op `Revision` voor een expliciete supersedes-relatie; nu is de vervangingsketen alleen impliciet via volgorde/status.
- [ ] **P3** `Classification` omzetten naar een gecontroleerde lijst (`DocumentType`-lookup of enum) in plaats van een vrije string.
- [ ] **P3** Due date op `Review`/`Reviewer` als basis voor reminders en escalatie (koppelt later aan de Notifications-context).
- [ ] **P3** Status op documentniveau (bijv. Withdrawn/Inactive) los van de revisie-statussen; nu kan alleen een revisie eindigen, niet het document zelf.
- [ ] **P3** Anker (pagina/locatie in het document) en eventueel threading op `ReviewComment`.

Buiten scope (alleen relevant bij certificering, ISO 13485 / 21 CFR Part 11):

- [ ] E-handtekening met re-authenticatie bij goedkeuring.

## User and access management

- [x] Define administrator and self-service authorization rules and test allowed and denied access. See `docs/authorization.md` for the read-only self-service boundary and remaining policy decisions.
- [x] Complete user, permission, and user-role API behavior, including duplicate and missing-reference errors. User deletion remains unexposed; see `docs/administration-api.md` for deactivation and retention requirements.
- [x] Complete and accessibility-test the administrator UI. Initial users, roles, permissions, and assignment grids and forms are available with English/Dutch labels and API error states; component-provided grid controls still need localization review.
- [x] Add server-side paging, sorting, and search for administration lists. Follow-up: dropdown lookups for assignments still load all records; consider an autocomplete.
- [x] Enforce stored permissions: the API uses named permission policies (`{area}.{operation}`) with `permission` claims in the JWT. See ADR-040.
- [x] **P1** Establish a secure first-administrator provisioning and recovery procedure, and guard against accidental loss of administrative access.
- [ ] **P1** Test CRUD, validation, authorization, duplicate and missing records, and relationship constraints against SQL Server.
- [ ] **P2** Define user deactivation, role-change and session-revocation behavior; JWT role claims remain valid until expiry.

## Before public deployment

- [x] **P1** Add login-link abuse controls, rate limiting, monitoring and incident response; verify behavior behind the IIS proxy.
- [x] **P1** Add CI for restore, build, tests, dependency auditing and publish verification; document repeatable IIS deployment and rollback.
- [x] **P1** Add SQL Server integration tests for migrations, constraints, transactions, and concurrent token exchange; document and exercise backup and restore.
- [x] **P1** Add health/readiness checks, structured logging, request correlation, monitoring and alerts without logging secrets or login tokens.
- [x] **P1** Document and verify production HTTPS, proxy configuration, secret storage and rotation, security headers, and dependency updates.

## Structuur en documentatie

- [ ] **P2** Add a root README with prerequisites, setup, first run, and deployment links.
- [ ] **P2** Establish API versioning and compatibility conventions; add pagination, sorting and optimistic concurrency examples where appropriate.
- [ ] **P2** ADRs nalopen tegen implementatie: ADR-007 bevat een verouderde migratiebeschrijving en ADR-027 beschrijft nog het oude ~30-kleurenschema (ADR-041 beschrijft het huidige 5-kleurenmodel).
- [ ] **P3** Consider durable event delivery with an outbox and retries only where required. (Het audit-trail-deel van dit item is gerealiseerd; zie ADR-034/037.)
