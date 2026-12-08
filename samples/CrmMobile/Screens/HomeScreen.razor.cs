using Microsoft.AspNetCore.Components;
using ModRouter.Components;
using ModRouter.Crm.Crm.Routing;
using ModRouter.Crm.Data;
using ModRouter.Navigation;

namespace ModRouter.CrmMobile.Screens;

/// <summary>The dashboard. The loader returns at once; three figures are deferred and the activity is a stream.</summary>
public partial class HomeScreen : IDisposable, IKeepAliveRoute
{
    [CascadingParameter]
    ModRouteData Data { get; set; } = default!;

    [Inject]
    Session Session { get; set; } = default!;

    [Inject]
    INavigationService Navigation { get; set; } = default!;

    DashboardView? View => Data.Get<DashboardView>();

    /// <inheritdoc />
    protected override void OnInitialized() => Session.Changed += Changed;

    /// <inheritdoc />
    public void Dispose() => Session.Changed -= Changed;

    /// <inheritdoc />
    public ValueTask OnActivatedAsync() => new(InvokeAsync(StateHasChanged));

    /// <inheritdoc />
    public ValueTask OnDeactivatedAsync() => ValueTask.CompletedTask;

    void Changed() => _ = InvokeAsync(StateHasChanged);

    Task Refresh() => Navigation.ReloadAsync();
}
