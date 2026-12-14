using System.Globalization;

namespace Harv.Edc.Api.Localization;

public static class ApiMessages
{
    private static readonly IReadOnlyDictionary<string, string> Dutch = new Dictionary<string, string>
    {
        ["Project number is required."] = "Projectnummer is verplicht.",
        ["Name is required."] = "Naam is verplicht.",
        ["Description is required."] = "Beschrijving is verplicht.",
        ["Project name is required."] = "Projectnaam is verplicht.",
        ["Project description is required."] = "Projectbeschrijving is verplicht.",
        ["Project ID must not be empty."] = "Project-ID mag niet leeg zijn.",
        ["Username is required."] = "Gebruikersnaam is verplicht.",
        ["Display name is required."] = "Weergavenaam is verplicht.",
        ["Email is required."] = "E-mailadres is verplicht.",
        ["Role name is required."] = "Rolnaam is verplicht.",
        ["Role description is required."] = "Rolbeschrijving is verplicht.",
        ["Permission key is required."] = "Permissiesleutel is verplicht.",
        ["Permission description is required."] = "Permissiebeschrijving is verplicht.",
        ["User is required."] = "Gebruiker is verplicht.",
        ["Role is required."] = "Rol is verplicht.",
        ["Permission is required."] = "Permissie is verplicht.",
        ["Username is already in use."] = "Gebruikersnaam is al in gebruik.",
        ["Email is already in use."] = "E-mailadres is al in gebruik.",
        ["Permission key is already in use."] = "Permissiesleutel is al in gebruik.",
        ["User already has this role."] = "Gebruiker heeft deze rol al.",
        ["Permission is assigned to a role."] = "Permissie is aan een rol toegewezen.",
        ["Company name is required."] = "Bedrijfsnaam is verplicht.",
        ["Company name must be a single line of at most 100 characters."] = "Bedrijfsnaam moet uit één regel van maximaal 100 tekens bestaan.",
        ["Image URL must be an absolute HTTPS URL without credentials and at most 2048 characters."] = "Afbeeldings-URL moet een absolute HTTPS-URL zonder inloggegevens van maximaal 2048 tekens zijn.",
        ["Default language must be English, Dutch, or browser language."] = "Standaardtaal moet Engels, Nederlands of browsertaal zijn.",
        ["The operation conflicts with a related record."] = "De bewerking is in strijd met een gerelateerd record.",
        ["Username must be at most 100 characters."] = "Gebruikersnaam mag maximaal 100 tekens bevatten.",
        ["Email must be at most 320 characters."] = "E-mailadres mag maximaal 320 tekens bevatten.",
        ["Display name must be at most 200 characters."] = "Weergavenaam mag maximaal 200 tekens bevatten.",
        ["Permission key must be at most 200 characters."] = "Permissiesleutel mag maximaal 200 tekens bevatten.",
        ["Permission description must be at most 500 characters."] = "Permissiebeschrijving mag maximaal 500 tekens bevatten.",
        ["Token hash is required."] = "Tokenhash is verplicht.",
        ["Login link has already been used."] = "De aanmeldlink is al gebruikt.",
        ["Provide at least one field to update."] = "Geef minstens een veld op om te wijzigen.",
        ["Provide a JSON body with a login token."] = "Geef een JSON-body met een aanmeldtoken op.",
        ["Token is required."] = "Token is verplicht.",
        ["Request validation failed."] = "De validatie van het verzoek is mislukt.",
        ["Request validation failed"] = "De validatie van het verzoek is mislukt",
        ["Not found."] = "Niet gevonden.",
        ["The requested resource was not found."] = "De gevraagde bron is niet gevonden.",
        ["Resource not found"] = "Bron niet gevonden",
        ["Conflict"] = "Conflict",
        ["Domain rule violation"] = "Overtreding van een domeinregel",
        ["One or more validation errors occurred."] = "Er zijn een of meer validatiefouten opgetreden.",
        ["Bad Request"] = "Ongeldig verzoek",
        ["Not Found"] = "Niet gevonden",
        ["Unprocessable Entity"] = "Verzoek kan niet worden verwerkt",
        ["An error occurred while processing your request."] = "Er is een fout opgetreden bij het verwerken van je verzoek.",
    };

    public static bool IsDutch => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "nl";
    public static string Translate(string message) => IsDutch && Dutch.TryGetValue(message, out var translation) ? translation : message;
    public static string EmailRequired => IsDutch ? "E-mailadres is verplicht." : "The Email field is required.";
    public static string EmailInvalid => IsDutch ? "Vul een geldig e-mailadres in." : "The Email field is not a valid e-mail address.";
}
