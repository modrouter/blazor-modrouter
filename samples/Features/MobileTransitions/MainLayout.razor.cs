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
        bool wentBack;

        try
        {
            _module ??= await Js.InvokeAsync<IJSObjectReference>("import", "./back.js");
            wentBack = await _module.InvokeAsync<bool>("goBack");
        }
        catch (JSException)
        {
            // The script did not load: the screen above is the next best thing.
            wentBack = false;
        }

        // Opened straight on this screen, as from a shared link: go up. Replacing keeps this the first entry, so the next
        // Back goes up again instead of returning here.
        if (!wentBack)
        {
            await Navigation.NavigateToParentAsync(options: new ModNavigationOptions { ReplaceHistory = true });
        }
    }
}
