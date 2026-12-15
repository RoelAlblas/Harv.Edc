using Microsoft.JSInterop;

namespace Harv.Edc.Clients.Blazor.Localization;

public sealed class SiteLanguage(IJSRuntime js)
{
    private static readonly IReadOnlyDictionary<string, (string English, string Dutch)> Messages =
        new Dictionary<string, (string, string)>
        {
            ["Language"] = ("Language", "Taal"),
            ["Loading"] = ("Loading...", "Laden..."),
            ["BrandingLoadFailed"] = ("Company information could not be loaded. Please try again.", "De bedrijfsinformatie kon niet worden geladen. Probeer het opnieuw."),
            ["Retry"] = ("Retry", "Opnieuw proberen"),
            ["Home"] = ("Home", "Startpagina"),
            ["SignedIn"] = ("Signed in", "Aangemeld"),
            ["SessionDescription"] = ("You are signed in for this browser tab. Reloading the page ends this session.", "Je bent aangemeld voor dit browsertabblad. Als je de pagina vernieuwt, eindigt deze sessie."),
            ["SignOut"] = ("Sign out", "Afmelden"),
            ["SignIn"] = ("Sign in", "Aanmelden"),
            ["SignInDescription"] = ("Enter your e-mail address and we’ll send you a sign-in link.", "Vul je e-mailadres in. We sturen je een aanmeldlink."),
            ["Email"] = ("E-mail address", "E-mailadres"),
            ["EmailRequired"] = ("An e-mail address is required.", "Een e-mailadres is verplicht."),
            ["EmailInvalid"] = ("Enter a valid e-mail address.", "Vul een geldig e-mailadres in."),
            ["Sending"] = ("Sending...", "Verzenden..."),
            ["SendLink"] = ("Send sign-in link", "Aanmeldlink verzenden"),
            ["CheckEmail"] = ("Check your e-mail for a message about your sign-in request.", "Controleer je e-mail voor een bericht over je aanmeldverzoek."),
            ["SendFailed"] = ("We couldn’t send the sign-in email. Please try again later.", "De aanmeldmail kon niet worden verzonden. Probeer het later opnieuw."),
            ["ConnectionFailed"] = ("We couldn’t connect to the sign-in service. Please try again later.", "Er kon geen verbinding worden gemaakt met de aanmeldservice. Probeer het later opnieuw."),
            ["Timeout"] = ("The request timed out. Please try again later.", "Het verzoek duurde te lang. Probeer het later opnieuw."),
            ["CompleteSignIn"] = ("Complete sign in", "Aanmelden voltooien"),
            ["MissingToken"] = ("This sign-in link is missing a token. Please request a new link.", "Deze aanmeldlink bevat geen token. Vraag een nieuwe link aan."),
            ["RequestLink"] = ("Request a sign-in link", "Een aanmeldlink aanvragen"),
            ["ConfirmSignIn"] = ("Confirm that you want to sign in with this link.", "Bevestig dat je je met deze link wilt aanmelden."),
            ["SigningIn"] = ("Signing in...", "Aanmelden..."),
            ["RequestNewLink"] = ("Request a new sign-in link", "Een nieuwe aanmeldlink aanvragen"),
            ["InvalidToken"] = ("This sign-in link is invalid, expired, or has already been used.", "Deze aanmeldlink is ongeldig, verlopen of al gebruikt."),
            ["ExchangeConnectionFailed"] = ("We couldn't connect to the sign-in service. Please request a new link if this one no longer works.", "Er kon geen verbinding worden gemaakt met de aanmeldservice. Vraag een nieuwe link aan als deze niet meer werkt."),
            ["ExchangeTimeout"] = ("The sign-in request timed out. Please request a new link if this one no longer works.", "Het aanmeldverzoek duurde te lang. Vraag een nieuwe link aan als deze niet meer werkt."),
            ["InvalidResponse"] = ("The sign-in service returned an invalid response. Please request a new link.", "De aanmeldservice gaf een ongeldig antwoord. Vraag een nieuwe link aan."),
            ["NotFound"] = ("Not found", "Niet gevonden"),
            ["NotFoundDescription"] = ("Sorry, the content you are looking for does not exist.", "De inhoud die je zoekt bestaat helaas niet."),
            ["Administration"] = ("Administration", "Toegangsbeheer"),
            ["AccessManagement"] = ("Access management", "Toegangsbeheer"),
            ["Settings"] = ("Settings", "Instellingen"),
            ["GeneralSettings"] = ("General settings", "Algemene instellingen"),
            ["CompanyName"] = ("Company name", "Bedrijfsnaam"),
            ["CompanyNameInvalid"] = ("Enter a company name of at most 100 characters on one line.", "Vul een bedrijfsnaam van maximaal 100 tekens op één regel in."),
            ["FaviconUrl"] = ("Favicon URL", "Favicon-URL"),
            ["LoginBackgroundUrl"] = ("Login background image URL", "URL achtergrondafbeelding aanmelden"),
            ["FieldHelpLabel"] = ("More information about {0}", "Meer informatie over {0}"),
            ["ImageUrlHint"] = ("Optional absolute HTTPS URL; leave empty to use the theme image.", "Optionele absolute HTTPS-URL; laat leeg voor de thema-afbeelding."),
            ["ImageUrlInvalid"] = ("Enter an absolute HTTPS URL without credentials (maximum 2048 characters).", "Vul een absolute HTTPS-URL zonder inloggegevens in (maximaal 2048 tekens)."),
            ["DefaultLanguage"] = ("Default language", "Standaardtaal"),
            ["BrowserLanguage"] = ("Browser language", "Browsertaal"),
            ["SettingsSaved"] = ("Settings saved.", "Instellingen opgeslagen."),
            ["Overview"] = ("Overview", "Overzicht"),
            ["DashboardDescription"] = ("Key figures of your application.", "Kerncijfers van uw applicatie."),
            ["UsersMetricHint"] = ("Registered users", "Geregistreerde gebruikers"),
            ["ViewUsers"] = ("View users", "Bekijk gebruikers"),
            ["EmployeesMetricHint"] = ("Registered employees", "Geregistreerde medewerkers"),
            ["ViewEmployees"] = ("View employees", "Bekijk medewerkers"),
            ["ProjectsMetricHint"] = ("Registered projects", "Geregistreerde projecten"),
            ["ViewProjects"] = ("View projects", "Bekijk projecten"),
            ["DocumentsMetricHint"] = ("Registered documents", "Geregistreerde documenten"),
            ["ViewDocuments"] = ("View documents", "Bekijk documenten"),
            ["RevisionsMetricHint"] = ("Registered revisions", "Geregistreerde revisies"),
            ["ViewRevisions"] = ("View revisions", "Bekijk revisies"),
            ["AuditMetricHint"] = ("Recorded audit events", "Geregistreerde auditgebeurtenissen"),
            ["ViewAudit"] = ("View audit trail", "Bekijk audittrail"),
            ["Users"] = ("Users", "Gebruikers"),
            ["Roles"] = ("Roles", "Rollen"),
            ["Permissions"] = ("Permissions", "Rechten"),
            ["UserRoles"] = ("User roles", "Gebruikersrollen"),
            ["RolePermissions"] = ("Role permissions", "Rolrechten"),
            ["Projects"] = ("Projects", "Projecten"),
            ["Documents"] = ("Documents", "Documenten"),
            ["ProjectDetails"] = ("Project details", "Projectdetails"),
            ["Relations"] = ("Relations", "Relaties"),
            ["BackToProjects"] = ("Back to projects", "Terug naar projecten"),
            ["BackToUsers"] = ("Back to users", "Terug naar gebruikers"),
            ["BackToEmployees"] = ("Back to employees", "Terug naar medewerkers"),
            ["UserDetails"] = ("User details", "Gebruikersdetails"),
            ["UserLoadFailed"] = ("The user could not be loaded.", "De gebruiker kon niet worden geladen."),
            ["EmployeeDetails"] = ("Employee details", "Medewerkersdetails"),
            ["EmployeeLoadFailed"] = ("The employee could not be loaded.", "De medewerker kon niet worden geladen."),
            ["NoLinkedUser"] = ("No linked user", "Geen gekoppelde gebruiker"),
            ["CreatedAt"] = ("Created", "Aangemaakt op"),
            ["Owner"] = ("Owner", "Eigenaar"),
            ["NoOwner"] = ("No owner", "Geen eigenaar"),
            ["Employees"] = ("Employees", "Medewerkers"),
            ["Employee"] = ("Employee", "Medewerker"),
            ["EmployeeNumber"] = ("Employee number", "Personeelsnummer"),
            ["EmployeesDescription"] = ("Employees registered for this installation.", "Medewerkers die voor deze installatie zijn geregistreerd."),
            ["ProjectLoadFailed"] = ("The project could not be loaded.", "Het project kon niet worden geladen."),
            ["ProjectUsersNotLinked"] = ("Users are not linked to projects yet.", "Gebruikers zijn nog niet aan projecten gekoppeld."),
            ["NoRelatedDocuments"] = ("This project has no documents.", "Dit project heeft geen documenten."),
            ["OpenProject"] = ("Open project", "Project openen"),
            ["User"] = ("User", "Gebruiker"),
            ["Role"] = ("Role", "Rol"),
            ["Permission"] = ("Permission", "Recht"),
            ["AdminDescription"] = ("Manage access for this installation.", "Beheer de toegang voor deze installatie."),
            ["ProjectsDescription"] = ("Manage projects for this installation.", "Beheer de projecten voor deze installatie."),
            ["DocumentsDescription"] = ("Manage controlled documents for this installation.", "Beheer de gecontroleerde documenten voor deze installatie."),
            ["DocumentNumber"] = ("Document number", "Documentnummer"),
            ["Title"] = ("Title", "Titel"),
            ["Classification"] = ("Classification", "Classificatie"),
            ["Project"] = ("Project", "Project"),
            ["RevisionCount"] = ("Revision Count", "Revisie Aantal"),
            ["DocumentDetails"] = ("Document details", "Documentdetails"),
            ["BackToDocuments"] = ("Back to documents", "Terug naar documenten"),
            ["DocumentLoadFailed"] = ("The document could not be loaded.", "Het document kon niet worden geladen."),
            ["NoProjectsForDocument"] = ("No projects are available. Create a project before adding a document.", "Er zijn geen projecten beschikbaar. Maak een project aan voordat je een document toevoegt."),
            ["ProjectChangeRequiresView"] = ("You need permission to view projects to change the project.", "Je hebt rechten nodig om projecten te bekijken om het project te wijzigen."),
            ["Revisions"] = ("Revisions", "Revisies"),
            ["Revision"] = ("Revision", "Revisie"),
            ["RevisionsDescription"] = ("Manage the revisions of your controlled documents.", "Beheer de revisies van je beheerde documenten."),
            ["RevisionNumber"] = ("Revision number", "Revisienummer"),
            ["Document"] = ("Document", "Document"),
            ["FileReference"] = ("File reference", "Bestandsreferentie"),
            ["Metadata"] = ("Metadata", "Metadata"),
            ["NoDocumentsForRevision"] = ("No documents are available. Create a document before adding a revision.", "Er zijn geen documenten beschikbaar. Maak een document aan voordat je een revisie toevoegt."),
            ["Audit"] = ("Audit", "Audit"),
            ["AuditDescription"] = ("Read-only audit trail of all recorded events.", "Alleen-lezen audittrail van alle geregistreerde gebeurtenissen."),
            ["InitiatedBy"] = ("Initiated by", "Geïnitieerd door"),
            ["OccurredAt"] = ("Occurred at", "Opgetreden op"),
            ["EventType"] = ("Event", "Gebeurtenis"),
            ["SubjectId"] = ("Subject", "Onderwerp"),
            ["SubjectType"] = ("Type", "Type"),
            ["Payload"] = ("Details", "Details"),
            ["NoRevisions"] = ("No revisions yet.", "Nog geen revisies."),
            ["ReleasedAt"] = ("Released", "Vrijgegeven op"),
            ["ShowReviews"] = ("Reviews", "Reviews"),
            ["Reviews"] = ("Reviews", "Reviews"),
            ["RevisionDetails"] = ("Revision details", "Revisiedetails"),
            ["BackToRevisions"] = ("Back to revisions", "Terug naar revisies"),
            ["RevisionLoadFailed"] = ("The revision could not be loaded.", "De revisie kon niet worden geladen."),
            ["HideReviews"] = ("Hide reviews", "Reviews verbergen"),
            ["Review"] = ("Review", "Review"),
            ["NoReviews"] = ("No reviews yet.", "Nog geen reviews."),
            ["StartReview"] = ("Start review", "Review starten"),
            ["Reviewers"] = ("Reviewers", "Beoordelaars"),
            ["ReviewersRequired"] = ("Select at least one reviewer.", "Selecteer minimaal één beoordelaar."),
            ["ReviewLoadFailed"] = ("The reviews could not be loaded.", "De reviews konden niet worden geladen."),
            ["ReviewActionFailed"] = ("The review action failed. Please try again.", "De reviewactie is mislukt. Probeer het opnieuw."),
            ["StartedBy"] = ("Started by", "Gestart door"),
            ["CompletedAt"] = ("Completed", "Afgerond op"),
            ["Decision"] = ("Decision", "Beslissing"),
            ["DecidedAt"] = ("Decided", "Besloten op"),
            ["Accept"] = ("Accept", "Accepteren"),
            ["Reject"] = ("Reject", "Afwijzen"),
            ["Comment"] = ("Comment", "Opmerking"),
            ["Comments"] = ("Comments", "Opmerkingen"),
            ["NoComments"] = ("No comments yet.", "Nog geen opmerkingen."),
            ["AddComment"] = ("Add comment", "Opmerking toevoegen"),
            ["CloseComment"] = ("Close comment", "Opmerking sluiten"),
            ["CloseAs"] = ("Close as", "Sluiten als"),
            ["ClosedBy"] = ("Closed by", "Gesloten door"),
            ["Release"] = ("Release", "Vrijgeven"),
            ["Obsolete"] = ("Mark obsolete", "Vervallen markeren"),
            ["Archive"] = ("Archive", "Archiveren"),
            ["CancelRevision"] = ("Cancel revision", "Revisie annuleren"),
            ["RevisionActionFailed"] = ("The revision action failed. Please try again.", "De revisieactie is mislukt. Probeer het opnieuw."),
            ["TransitionReason"] = ("Reason for this change", "Reden voor deze wijziging"),
            ["ChangeReason"] = ("Change reason", "Reden van wijziging"),
            ["CancelledReason"] = ("Cancellation reason", "Reden van annulering"),
            ["EffectiveDate"] = ("Effective date", "Ingangsdatum"),
            ["Origin"] = ("Origin", "Oorsprong"),
            ["OriginInternal"] = ("Internal (default)", "Intern (standaard)"),
            ["ConfirmTransition"] = ("Confirm", "Bevestigen"),
            ["Distributions"] = ("Distributions", "Distributies"),
            ["Distribute"] = ("Distribute", "Distribueren"),
            ["NoDistributions"] = ("No distributions yet.", "Nog geen distributies."),
            ["Recipients"] = ("Recipients", "Ontvangers"),
            ["Recipient"] = ("Recipient", "Ontvanger"),
            ["RecipientsRequired"] = ("Select at least one recipient.", "Selecteer minimaal één ontvanger."),
            ["DistributionNote"] = ("Note", "Notitie"),
            ["DistributedBy"] = ("Distributed by", "Gedistribueerd door"),
            ["ReceiptConfirmed"] = ("Receipt confirmed", "Ontvangst bevestigd"),
            ["ConfirmReceipt"] = ("Confirm receipt", "Ontvangst bevestigen"),
            ["PendingConfirmation"] = ("Pending", "In afwachting"),
            ["SignRelease"] = ("I digitally sign the release of this revision.", "Ik onderteken de vrijgave van deze revisie digitaal."),
            ["SignDecision"] = ("I digitally sign my review decision.", "Ik onderteken mijn reviewbeslissing digitaal."),
            ["SignReceipt"] = ("I digitally confirm receipt of this revision.", "Ik bevestig de ontvangst van deze revisie digitaal."),
            ["DistributionLoadFailed"] = ("The distributions could not be loaded.", "De distributies konden niet worden geladen."),
            ["DistributionActionFailed"] = ("The distribution action failed. Please try again.", "De distributieactie is mislukt. Probeer het opnieuw."),
            ["RevisionStatus_Draft"] = ("Draft", "Concept"),
            ["RevisionStatus_InReview"] = ("In review", "In review"),
            ["RevisionStatus_Approved"] = ("Approved", "Goedgekeurd"),
            ["RevisionStatus_Released"] = ("Released", "Vrijgegeven"),
            ["RevisionStatus_Obsolete"] = ("Obsolete", "Vervallen"),
            ["RevisionStatus_Archived"] = ("Archived", "Gearchiveerd"),
            ["RevisionStatus_Cancelled"] = ("Cancelled", "Geannuleerd"),
            ["DocumentStatus_Active"] = ("Active", "Actief"),
            ["DocumentStatus_Withdrawn"] = ("Withdrawn", "Ingetrokken"),
            ["Withdraw"] = ("Withdraw", "Intrekken"),
            ["Reactivate"] = ("Reactivate", "Heractiveren"),
            ["NextReviewDate"] = ("Next review date", "Datum volgende beoordeling"),
            ["RetentionDays"] = ("Retention (days)", "Bewaartermijn (dagen)"),
            ["ReviewDueDate"] = ("Review due date", "Uiterste beoordelingsdatum"),
            ["CommentAnchor"] = ("Anchor (e.g. page or section)", "Anker (bijv. pagina of paragraaf)"),
            ["InReplyTo"] = ("In reply to", "Antwoord op"),
            ["ReplyToComment"] = ("Reply", "Beantwoorden"),
            ["DocumentTransitionFailed"] = ("The document status could not be changed.", "De documentstatus kon niet worden gewijzigd."),
            ["ObsoletedAt"] = ("Obsoleted at", "Vervallen op"),
            ["ReplacesRevision"] = ("Replaces revision", "Vervangt revisie"),
            ["ReviewStatus_InProgress"] = ("In progress", "Lopend"),
            ["ReviewStatus_Completed"] = ("Completed", "Afgerond"),
            ["ReviewStatus_Rejected"] = ("Rejected", "Afgewezen"),
            ["ReviewerDecision_Pending"] = ("Pending", "In afwachting"),
            ["ReviewerDecision_Accepted"] = ("Accepted", "Geaccepteerd"),
            ["ReviewerDecision_Rejected"] = ("Rejected", "Afgewezen"),
            ["CommentStatus_Open"] = ("Open", "Open"),
            ["CommentStatus_Accepted"] = ("Accepted", "Geaccepteerd"),
            ["CommentStatus_Rejected"] = ("Rejected", "Afgewezen"),
            ["CommentStatus_Closed"] = ("Closed", "Gesloten"),
            ["Add"] = ("Add", "Toevoegen"),
            ["Edit"] = ("Edit", "Wijzigen"),
            ["Delete"] = ("Delete", "Verwijderen"),
            ["Save"] = ("Save", "Opslaan"),
            ["Cancel"] = ("Cancel", "Annuleren"),
            ["Select"] = ("Select", "Selecteren"),
            ["DisplayName"] = ("Display name", "Weergavenaam"),
            ["Name"] = ("Name", "Naam"),
            ["Username"] = ("Username", "Gebruikersnaam"),
            ["RoleName"] = ("Role name", "Rolnaam"),
            ["PermissionKey"] = ("Permission key", "Rechtcode"),
            ["Description"] = ("Description", "Beschrijving"),
            ["ProjectNumber"] = ("Project number", "Projectnummer"),
            ["Status"] = ("Status", "Status"),
            ["Active"] = ("Active", "Actief"),
            ["Inactive"] = ("Inactive", "Inactief"),
            ["SystemRole"] = ("System role", "Systeemrol"),
            ["Yes"] = ("Yes", "Ja"),
            ["No"] = ("No", "Nee"),
            ["Actions"] = ("Actions", "Acties"),
            ["NoRecords"] = ("No records found.", "Geen gegevens gevonden."),
            ["Search"] = ("Search", "Zoeken"),
            ["ClearSearch"] = ("Clear search", "Zoekopdracht wissen"),
            ["RowsPerPage"] = ("Rows per page:", "Rijen per pagina:"),
            ["PageInfo"] = ("{first_item}-{last_item} of {all_items}", "{first_item}-{last_item} van {all_items}"),
            ["RequiredFields"] = ("Complete all required fields.", "Vul alle verplichte velden in."),
            ["ViewDetails"] = ("View details", "Details bekijken"),
            ["View"] = ("View", "Bekijken"),
            ["Close"] = ("Close", "Sluiten"),
            ["ProjectsLoading"] = ("Projects are loading. Please wait.", "Projecten worden geladen. Even geduld."),
            ["NoProjectsAvailable"] = ("No projects available. Please create a project first.", "Geen projecten beschikbaar. Maak eerst een project aan."),
            ["AccessDenied"] = ("Access denied", "Toegang geweigerd"),
            ["Forbidden"] = ("You are not authorized to manage these records.", "Je hebt geen toegang om deze gegevens te beheren."),
            ["SessionExpired"] = ("Your session has ended. Please sign in again.", "Je sessie is verlopen. Meld je opnieuw aan."),
            ["AdministrationError"] = ("The request failed. Check the data and try again; contact an administrator if the problem persists.", "Het verzoek is mislukt. Controleer de gegevens en probeer opnieuw; neem contact op met een beheerder als het probleem blijft bestaan."),
            ["ConfirmDelete"] = ("Confirm deletion", "Verwijderen bevestigen"),
            ["ConfirmDeleteText"] = ("Are you sure you want to delete {0} - {1}?", "Weet je zeker dat je {0} - {1} wilt verwijderen?"),
            ["ThemeSettings"] = ("Theme colors", "Themakleuren"),
            ["ResetTheme"] = ("Reset theme colors", "Themakleuren herstellen"),
            ["ResetThemeFailed"] = ("The original theme colors could not be loaded.", "De oorspronkelijke themakleuren konden niet worden geladen."),
            ["ThemeText"] = ("Text color", "Tekstkleur"),
            ["ThemePanel"] = ("Panel background", "Paneelachtergrond"),
            ["ThemeAccent"] = ("Accent color", "Accentkleur"),
            ["ThemeSurface"] = ("Card background", "Kaartachtergrond"),
            ["ThemeSurfaceText"] = ("Card text color", "Kaarttekstkleur"),
        };

    public string Current { get; private set; } = "en";
    public string this[string key] => Current == "nl" ? Messages[key].Dutch : Messages[key].English;

    public event Action? Changed;

    public async Task InitializeAsync()
    {
        try
        {
            Current = await js.InvokeAsync<string>("harvLanguage.get");
        }
        catch (Exception exception) when (IsInteropFailure(exception))
        {
        }
    }

    public Task ApplyDefaultAsync(string defaultLanguage) => ApplyAsync("harvLanguage.applyDefault", defaultLanguage);

    public Task SetDefaultAsync(string defaultLanguage) => ApplyAsync("harvLanguage.setDefault", defaultLanguage);

    private async Task ApplyAsync(string function, string defaultLanguage)
    {
        if (defaultLanguage is not ("" or "en" or "nl"))
            throw new ArgumentOutOfRangeException(nameof(defaultLanguage));
        string language;
        try
        {
            language = await js.InvokeAsync<string>(function, defaultLanguage);
        }
        catch (Exception exception) when (IsInteropFailure(exception))
        {
            return;
        }
        if (language is not ("en" or "nl"))
            throw new InvalidOperationException("The browser returned an unsupported language.");
        Current = language;
        Changed?.Invoke();
    }

    public async Task SetAsync(string language)
    {
        if (language is not ("en" or "nl"))
            throw new ArgumentOutOfRangeException(nameof(language));
        Current = language;
        try
        {
            await js.InvokeVoidAsync("harvLanguage.set", language);
        }
        catch (Exception exception) when (IsInteropFailure(exception))
        {
        }
        Changed?.Invoke();
    }

    private static bool IsInteropFailure(Exception exception) =>
        exception is JSException or JSDisconnectedException or InvalidOperationException or TaskCanceledException;
}
