using Microsoft.AspNetCore.Components;
using ModRouter.Components;
using ModRouter.Crm.Crm.Routing;
using ModRouter.Crm.Data;
using ModRouter.Navigation;

namespace ModRouter.Crm.Crm.Pages;

/// <summary>The home page of the CRM: the index route of the CRM layout, at the address "/".</summary>
public partial class DashboardPage : IDisposable
{
    /// <summary>What the dashboard loader returned, including the deferred figures and the live stream the cards read by name.</summary>
    [CascadingParameter]
    ModRouteData Data { get; set; } = default!;

    [Inject]
    Session Session { get; set; } = default!;

    [Inject]
    INavigationService Navigation { get; set; } = default!;

    DashboardView View => Data.GetRequired<DashboardView>();

    protected override void OnInitialized() => Session.Changed += OnChanged;

    public void Dispose() => Session.Changed -= OnChanged;

    void OnChanged() => _ = InvokeAsync(StateHasChanged);

    // Runs the loader again: the figures show their skeletons, the feed starts over. The page itself stays.
    Task Replay() => Navigation.ReloadAsync();
}
