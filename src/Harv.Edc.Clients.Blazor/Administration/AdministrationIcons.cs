using MudBlazor;

namespace Harv.Edc.Clients.Blazor.Administration;

public static class AdministrationIcons
{
    public static string ForSection(string section) => section switch
    {
        "users" => Icons.Material.Filled.People,
        "roles" => Icons.Material.Filled.Security,
        "permissions" => Icons.Material.Filled.Key,
        "user-roles" => Icons.Material.Filled.PersonAdd,
        "role-permissions" => Icons.Material.Filled.AdminPanelSettings,
        _ => string.Empty
    };
}
