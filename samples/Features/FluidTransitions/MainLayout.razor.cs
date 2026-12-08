using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using ModRouter.Navigation;

namespace ModRouter.Samples.FluidTransitions;

/// <summary>The phone, with a bar that stays still, and the playground beside it.</summary>
public partial class MainLayout
{
    bool _rtl;

    [Inject]
    INavigationService Navigation { get; set; } = default!;

    [Inject]
    IJSRuntime Js { get; set; } = default!;

    bool CanGoBack => Navigation.Current?.Chain?.Leaf.RouteName is { } name && name != "people";

    // Back in history when there is something behind; opened straight on a screen, up, played as a way back.
    async Task BackAsync()
    {
        var wentBack = false;

        try
        {
            await using var module = await Js.InvokeAsync<IJSObjectReference>("import", "./demo.js");
            wentBack = await module.InvokeAsync<bool>("goBack");
        }
        catch (JSException)
        {
            // The script did not load: the list is the next best thing.
        }

        if (!wentBack)
        {
            await Navigation.NavigateToAsync("", new ModNavigationOptions
            {
                ReplaceHistory = true,
                Transition = NavigationTransitionNames.IOS,
                TransitionDirection = NavigationTransitionDirection.Backward,
            });
        }
    }
}
