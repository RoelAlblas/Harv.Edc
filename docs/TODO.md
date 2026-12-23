# Harv.Edc TODO

Openstaand werk voor de EDC-applicatie. Items zijn pas klaar als implementatie, documentatie en relevante tests rond zijn.

**Scope:** de applicatie hoeft zelf niet ISO-certificeerbaar te zijn, maar moet passen in een organisatie die ISO-gestuurd werkt (ISO 9001 §7.5 "documented information"). Keuze vastgelegd in ADR-043.

**Prioriteit:** `P1` = nodig voor ISO-fit of eerste release · `P2` = belangrijk, niet blokkerend · `P3` = nice-to-have. Items onder "Buiten scope" krijgen geen prioriteit.

## ISO-documentbeheer (ISO 9001 §7.5 / document-lifecycle.md)

Kern om in een ISO-omgeving te passen:

- [ ] **P1** Bestandsopslag implementeren: upload/download per revisie, opslag buiten de database (ADR-005), checksum/integriteit. `Revision.FileReference` is nu alleen een string zonder echte bestandskoppeling; introduceer een `StoredFile`-entiteit of value object (bestandsnaam, grootte, checksum, contenttype, opslagpad).
- [ ] **P1** Instelling voor het opslagpad van documenten: configureerbaar pad (settings/configuratie) waar opgeslagen bestanden landen, met fallback en validatie bij opstarten.
- [ ] **P1** Bestandsbeheer geschikt maken voor Azure Files (Azure File Storage): opslagabstractie (`IFileStorage` o.i.d.) zodat naast lokaal opslagpad ook een Azure Files-share als backend gekozen kan worden via configuratie.
- [x] **P1** `Release()` verplichten dat er een echte file aan de revisie hangt (zoals `StartReview` al op FileReference controleert).
- [x] **P1** Change reason verplichten bij lifecycle-transities; de audit-payload kent nu geen reden voor statuswijziging.
- [x] **P1** Before/after-waarden in audit-payload; `RevisionUpdated` bevat nu alleen de nieuwe staat.
- [x] **P1** Distributie + read receipt implementeren (BR-010): registreren welke medewerkers welke released revisie hebben ontvangen/gelezen.
- [x] **P1** API-tests voor de lifecycle-endpoints (release/obsolete/archive/cancel), BR-004-gedrag en de 409-foutpaden.
- [x] **P2** `ChangeReason` (reden van wijziging) als veld op `Revision`: de "waarom bestaat deze revisie", los van de reden bij statusovergangen.
- [x] **P2** `CancelledReason` vastleggen bij `Revision.Cancel()`; de annuleringsreden verdwijnt nu terwijl die bij een terminal status juist audit-relevant is.
- [x] **P2** `EffectiveDate` (geldig-vanaf) op `Revision`; die kan later liggen dan `ReleasedDate`.
- [x] **P2** Ondersteuning voor documenten van externe oorsprong (ISO 9001 §7.5.3.2); kan met een `Origin`-veld op `ControlledDocument`, geen aparte entiteit nodig.
- [x] **P2** ADR schrijven voor de lifecycle-transitie-endpoints en de BR-004-aanpak (auto-obsolete in `ControlledDocument.ReleaseRevision`).

Nice-to-have (organisatie kan dit ook procedureel afdekken):

- [x] **P3** Retention policy: `RetentionDays` per document en `RetentionSweepService` archiveert obsolete revisies na verlopen retentie (`Retention:Enabled`/`Retention:SweepIntervalHours`). Watermark en reminder-notificaties zijn nog open.
- [ ] **P3** "Uncontrolled copy"-watermark op downloads/prints van controlled documents. (Afhankelijk van de fysieke bestandsopslag.)
- [x] **P3** Periodieke review-datum op documenten (herbeoordelingscyclus) via `NextReviewDate`.
- [x] **P2** Besluiten over Approval Workflow (BR-005/BR-007): losse approval-stappen na de review implementeren, óf documentatie bijwerken naar "review = approval".
- [x] **P2** Approval Routes + Workflows implementeren (ADR-055): `ApprovalRoute`-templates per project (meerdere toegestaan), toewijzing op `ControlledDocument`, sequentiële `ApprovalWorkflow` per revisie die stappen als `Review` materialiseert, quorum per stap (All/Any), reject-acties (ReturnForRevision/RestartWorkflow/ReturnToStep/Terminate via `Revision.Cancel` vanuit InReview), routebeheer-UI in het rechtermenu van het project + algemeen `/approval-routes`-overzicht.
- [ ] **P3** Approval Route ook per groep documenten kunnen toewijzen (nu: per document).
- [ ] **P3** Visueel overzicht (SVG): project → documenten → toegewezen route → workflow-voortgang, als "wat moet er nog gebeuren"-weergave.
- [x] **P3** `ReplacesRevisionId` op `Revision` voor een expliciete supersedes-relatie; `ReleaseRevision` koppelt de nieuwe revisie aan de vorige released revisie (met `ObsoletedDate` op de vervallen revisie).
- [x] **P3** `Classification` omgezet naar een gecontroleerde lijst (`DocumentClassifications`, endpoint `/api/documents/classifications`, dropdown in de UI).
- [x] **P3** Due date op `Review` (`DueDate` bij aanmaken); reminders/escalatie koppelen later aan de Notifications-context.
- [x] **P3** Status op documentniveau: `DocumentStatus` (Active/Withdrawn) met withdraw- en reactivate-endpoints; withdrawn blokkeert nieuwe revisies.
- [x] **P3** Anker (pagina/locatie in het document) en threading (`ParentCommentId`) op `ReviewComment`.

Buiten scope (alleen relevant bij certificering, ISO 13485 / 21 CFR Part 11):

- [ ] E-handtekening met re-authenticatie bij goedkeuring. Audit-gebaseerde handtekeningen (ADR-047) zijn geïmplementeerd; re-authenticatie bij tekenen kan nu op de wachtwoord/TOTP-infrastructuur (ADR-046) gebouwd worden.

## User and access management

- [x] Define administrator and self-service authorization rules and test allowed and denied access. See `docs/authorization.md` for the read-only self-service boundary and remaining policy decisions.
- [x] Complete user, permission, and user-role API behavior, including duplicate and missing-reference errors. User deletion remains unexposed; see `docs/administration-api.md` for deactivation and retention requirements.
- [x] Complete and accessibility-test the administrator UI. Initial users, roles, permissions, and assignment grids and forms are available with English/Dutch labels and API error states; component-provided grid controls still need localization review.
- [x] Add server-side paging, sorting, and search for administration lists. Follow-up: dropdown lookups for assignments still load all records; consider an autocomplete.
- [x] Enforce stored permissions: the API uses named permission policies (`{area}.{operation}`) with `permission` claims in the JWT. See ADR-053.
- [x] **P1** Establish a secure first-administrator provisioning and recovery procedure, and guard against accidental loss of administrative access.
- [ ] **P1** Test CRUD, validation, authorization, duplicate and missing records, and relationship constraints against SQL Server.
- [x] **P2** Define user deactivation, role-change and session-revocation behavior; JWT role claims remain valid until expiry.
- [x] **P2** Meerdere inlogmogelijkheden naast de e-maillink: inloggen met wachtwoord en met 2FA, aan/uit te zetten via settings (drie methodes totaal). Behandel wachtwoord-hashing, lockout en 2FA-secret-opslag; houd de e-maillink als standaard (ADR-025). Geïmplementeerd in ADR-046: PBKDF2-hashing, 15-minuten lockout na 5 pogingen, TOTP (RFC 6238) met recovery codes, en cumulatieve settings-toggles.

## Before public deployment

- [x] **P1** Add login-link abuse controls, rate limiting, monitoring and incident response; verify behavior behind the IIS proxy.
- [x] **P1** Add CI for restore, build, tests, dependency auditing and publish verification; document repeatable IIS deployment and rollback.
- [x] **P1** Add SQL Server integration tests for migrations, constraints, transactions, and concurrent token exchange; document and exercise backup and restore.
- [x] **P1** Add health/readiness checks, structured logging, request correlation, monitoring and alerts without logging secrets or login tokens.
- [x] **P1** Document and verify production HTTPS, proxy configuration, secret storage and rotation, security headers, and dependency updates.

## Code review restpunten (security)

Uit de code review; alle security-restpunten zijn doorgevoerd.

- [x] **P1** TOTP-secret versleuteld opslaan in de database. `User.TwoFactorSecret` wordt nu AES-256-GCM-versleuteld opgeslagen via `ISecretProtector`/`AesSecretProtector` (HKDF-subkey uit `Security:MasterKey`); legacy plaintext-waarden blijven leesbaar tot rotatie. NB: bestaande plaintext-secrets in productie-DB's worden pas versleuteld bij de eerstvolgende rotatie van die gebruiker.
- [x] **P1** Recovery codes sterker maken: nu 64 bits entropy (`xxxx-xxxx-xxxx-xxxx`) en HMAC-SHA256 met een HKDF-afgeleide sleutel — niet brute-forcebaar zonder `Security:MasterKey`. NB: recovery codes die vóór deze wijziging zijn uitgegeven werken niet meer; gebruikers moeten ze opnieuw genereren via 2FA-disable + setup.
- [x] **P1** Re-authenticatie vereisen bij 2FA-setup/rotatie en disable: `BeginTwoFactorSetupAsync` en `DisableTwoFactorAsync` vereisen nu het huidige wachtwoord (met failed-access-telling). Een gestolen JWT alleen kan 2FA niet meer omzeilen.
- [x] **P2** 2FA-challenge atomisch consumeren: `CompleteTwoFactorAsync` draait nu in een serializable transactie (zelfde patroon als `ResetPasswordAsync`).
- [x] **P2** Timing-lek in login gedicht: onbekende/niet-password users doorlopen een dummy-PBKDF2-verify; lockout meldt nu generieke `InvalidCredentials` (401) zodat responscode geen accountbestaan verraadt.
- [x] **P2** JWT-revocation: `POST /api/auth/logout` registreert het `jti` in `RevokedTokens`; `OnTokenValidated` weigert ingetrokken tokens; `RetentionSweepService` purge verlopen entries. Client roept logout best-effort aan bij SignOut.
- [x] **P3** `GET /api/employees/lookup` vereist nu `reviews.manage`, `distributions.create`, `documents.create` of `documents.update` (was: elke ingelogde user). `EmployeeNumber` blijft in het result — wordt getoond in de reviewer/owner-dropdowns.

## Code review restpunten (kwaliteit)

- [x] **P2** Publiek muteerbare child-collecties afgeschermd: `ControlledDocument.Revisions`, `Review.Reviewers`/`Comments`, `Distribution.Recipients`, `ApprovalRoute.Steps`, `ApprovalWorkflow.Steps`, `ApprovalRouteStep.Assignees` en `ApprovalWorkflowStep.Assignees` zijn nu `IReadOnlyCollection<T>`/`IReadOnlyList<T>` met private backing lists (`UsePropertyAccessMode(Field)` op de navigaties).
- [x] **P2** Cross-aggregate invarianten naar het domein verplaatst: "owner mag niet reviewen" zit in de `Review`-ctor (`restrictedReviewerId`), comment-rechten in `ReviewPolicy` (domain-service), distributeerbaarheid in `DistributionPolicy`, en `CloseReviewCommentHandler` routeert review-completion via de `IReviewSubject`-adapter in plaats van `graph.Revision.Approve()` rechtstreeks.
- [x] **P2** Review-flow generaliseren naar polymorf subject: `Review.RevisionId` → `(SubjectType, SubjectId)` met een `IReviewSubject`-adapter per type (`LoadAsync`/`ResolveAssignee`/`OnReviewStarted`/`OnDecisionSigned`/`OnReviewCompleted`/`OnReviewRejected`/`OnWorkflowTerminated`), zodat dezelfde flow voor andere entiteiten bruikbaar is. Geïmplementeerd (ADR-054); tweede subject (bv. `PasswordResetRequest`) blijft nieuw werk — kost nu één aggregate + één adapter.
- [x] **P2** Withdraw-cascade: expliciete check gekozen — `DistributionPolicy.EnsureDistributable` weigert distributie van een released revisie zodra het document `Withdrawn` is (revisies behouden hun status voor traceerbaarheid); de UI verbergt de distribute-knop en toont de API-detail bij een mislukte poging.
- [x] **P2** Server-side paging/search voor `DocumentsClient`: `GET /api/documents` accepteert `page`/`pageSize`/`search`/`sortBy`/`descending` via `IPagedReader` + `PagedInputValidator`; `ListDocumentsResult` krijgt `TotalCount`/`Page`/`PageSize`. Projects/employees blijven client-side (ADR-039 bijgewerkt).
- [x] **P2** `RevisionDetails.razor` gesplitst in markup (`.razor`) + code-behind (`.razor.cs`, `.Reviews.cs`, `.Distributions.cs`); de `_busy`/try-catch-blokken lopen via één `RunBusyAsync`. De `ErrorKey`/`IsRequestFailure`-duplicatie is vervangen door gedeelde `ApiErrors` (incl. 404 → `NotFound`).
- [x] **P3** `StateMachine<T>`/`StateTransition` + tests verwijderd (dead code); ADR-004 bijgewerkt naar de werkelijke aanpak (expliciete guarded methods op `Revision`).
- [x] **P3** Dode event types `RevisionReleased`/`RevisionArchived` verwijderd — `RevisionStatusChanged` dekt alle transities met reden/actor; `domain-events.md`, `bounded-contexts.md` en ADR-032 bijgewerkt.
- [x] **P3** `Revision` blijft aggregate root (ADR-002 vastgelegd): `Revisions` op `ControlledDocument` is een read-only lidmaatschaps-navigatie, lifecycle-mutaties lopen via `Revision` zelf en `GenericRepository.UpdateAsync` markeert alleen de root (geen cascade naar detached children meer).
- [x] **P3** `GenericRepository.UpdateAsync` markeert nu expliciet alleen de root-entiteit `Modified` (`DbSet.Update` cascadede ook bereikbare detached children).
- [x] **P3** Hernoemingen doorgevoerd: `AdministrationException` → `ApiException` (eigen bestand), `ComputeContentHash` → `ComputeMetadataHash`.
- [x] **P3** `EdcDbContext` faalt nu direct bij registratie als `ConnectionStrings:Edc` ontbreekt; SendGrid-options hebben `ValidateOnStart`; `ConfirmTwoFactorSetupAsync` controleert nu ook `AuthMethodTwoFactor`.
- [x] **P3** `JsonException`-afhandeling loopt via `ApiErrors.IsRequestFailure` (gedeeld, met `InvalidOperationException`/`JSException` waar lokaal nodig); 404 vs andere fouten gedifferentieerd via `ApiErrors.ErrorKey` (`NotFound`-key) op de detail-pagina's.

## Structuur en documentatie

- [x] **P2** Add a root README with prerequisites, setup, first run, and deployment links.
- [x] **P2** Establish API versioning and compatibility conventions; add pagination, sorting and optimistic concurrency examples where appropriate.
- [x] **P2** ADRs nalopen tegen implementatie: ADR-007 bevat een verouderde migratiebeschrijving en ADR-027 beschrijft nog het oude ~30-kleurenschema (ADR-041 beschrijft het huidige 5-kleurenmodel).
- [x] **P3** Durable event delivery: `UnitOfWork` schrijft `OutboxMessage`-rijen mee in dezelfde transactie; synchrone dispatch markeert ze processed en `OutboxProcessor` verwerkt onverwerkte/mislukte berichten met retries (`Outbox:Enabled`/`IntervalSeconds`/`BatchSize`/`MaxAttempts`).
