using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using ModRouter.Navigation;

namespace ModRouter.Samples.MobileTransitions;

/// <summary>The phone: a bar that stays still and the screen under it, which is the part that moves.</summary>
public partial class MainLayout
{
    IJSObjectReference? _module;

    [Inject]
    INavigationService Navigation { get; set; } = default!;

    [Inject]
    IJSRuntime Js { get; set; } = default!;

    // Read while rendering, which the router causes on every page change. The layout must not listen for route changes and
    // render by itself: that would show the new screen before the browser has pictured the old one, and nothing would move.
    bool CanGoBack => Navigation.Current?.Chain?.Leaf.RouteName is { } name && name != "shelves";

    // Back in history, not a link to the screen above: that is how the router knows to run the transition backwards.
    async Task Back()
    {
        try
        {
            _module ??= await Js.InvokeAsync<IJSObjectReference>("import", "./back.js");
            await _module.InvokeVoidAsync("goBack");
        }
        catch (JSException)
        {
            // The script did not load: the screen above is the next best thing.
            await Navigation.NavigateToParentAsync();
        }
    }
}
