using Microsoft.AspNetCore.Components;
using ModRouter.Navigation;

namespace ModRouter.CrmMobile.Shell;

/// <summary>The phone: the screens, the tab bar under them and the action sheet over them.</summary>
public partial class PhoneLayout : IDisposable
{
    static readonly AppTab[] Tabs = Enum.GetValues<AppTab>();

    bool _asking;

    [Inject]
    AppStack Stack { get; set; } = default!;

    [Inject]
    INavigationService Navigation { get; set; } = default!;

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        Navigation.RouteStateChanged += OnRoute;
        Stack.Changed += Refresh;
        Stack.Sync();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Navigation.RouteStateChanged -= OnRoute;
        Stack.Changed -= Refresh;
    }

    void OnRoute(RouteState state) => _ = InvokeAsync(() =>
    {
        Stack.Sync();
        StateHasChanged();
    });

    void Refresh() => _ = InvokeAsync(StateHasChanged);
}
