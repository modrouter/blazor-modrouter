using Microsoft.AspNetCore.Components;
using ModRouter.Components;
using ModRouter.Crm.Crm.Routing;
using ModRouter.Navigation;

namespace ModRouter.CrmMobile.Screens;

/// <summary>One account. The loader has run before this renders, and the segments are child routes.</summary>
public partial class AccountScreen
{
    static readonly (string Route, string Label)[] Segments = [("account-overview", "Overview"), ("account-contacts", "Contacts"), ("account-activity", "Activity")];

    string _segment = "account-overview";

    [CascadingParameter]
    ModRouteData Data { get; set; } = default!;

    [Inject]
    INavigationService Navigation { get; set; } = default!;

    AccountView View => Data.GetRequired<AccountView>();

    // The segment on screen, from the route. A screen that is leaving keeps what it showed.
    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (Navigation.Current?.Chain?.Leaf.RouteName is { } name && Segments.Any(segment => segment.Route == name))
        {
            _segment = name;
        }
    }

    // A segment is another view of the same screen: it replaces the history entry, so Back leaves the account.
    void Show(string route)
    {
        _segment = route;

        var url = Navigation.GetRouteUrl(route, new Dictionary<string, object?> { ["id"] = View.Account.Id });
        var basePath = new Uri(Navigation.BaseUri).AbsolutePath;

        Navigation.NavigateTo(url[basePath.Length..], new ModNavigationOptions { ReplaceHistory = true, Focus = false, Scroll = false });
    }
}
