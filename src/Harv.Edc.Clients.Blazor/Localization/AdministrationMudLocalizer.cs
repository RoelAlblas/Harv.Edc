using Microsoft.Extensions.Localization;
using MudBlazor;

namespace Harv.Edc.Clients.Blazor.Localization;

public sealed class AdministrationMudLocalizer(SiteLanguage language) : MudLocalizer
{
    private static readonly IReadOnlyDictionary<string, (string English, string Dutch)> Messages =
        new Dictionary<string, (string, string)>
        {
            ["MudDataGrid_Sort"] = ("Sort", "Sorteren"),
            ["MudDataGrid_Loading"] = ("Loading", "Laden"),
            ["MudDataGridPager_FirstPage"] = ("First page", "Eerste pagina"),
            ["MudDataGridPager_PreviousPage"] = ("Previous page", "Vorige pagina"),
            ["MudDataGridPager_NextPage"] = ("Next page", "Volgende pagina"),
            ["MudDataGridPager_LastPage"] = ("Last page", "Laatste pagina"),
            ["MudFormComponent_Required"] = ("Required", "Verplicht"),
        };

    public override LocalizedString this[string key] => Messages.TryGetValue(key, out var message)
        ? new LocalizedString(key, language.Current == "nl" ? message.Dutch : message.English)
        : new LocalizedString(key, key, resourceNotFound: true);
}
