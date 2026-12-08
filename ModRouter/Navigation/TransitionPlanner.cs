using ModRouter.Core.Definitions;

namespace ModRouter.Navigation;

/// <summary>Where one navigation moved in the browser history: its entry's number and the number of the entry left.</summary>
internal sealed record TransitionNavigation(long NavigationId, int Index, int PreviousIndex);

/// <summary>How one navigation is animated; <see cref="Backward"/> says which page is on top.</summary>
internal sealed record TransitionPlan(string Name, bool Backward);

/// <summary>Chooses the transition of a navigation. Pure, so the precedence is testable on its own.</summary>
internal static class TransitionPlanner
{
    /// <summary>
    /// Null when nothing should move. The name comes from the most specific source: the navigation's options, the replace
    /// policy, the route (the page opened going forward, the page left going back), the outlet, the app.
    /// </summary>
    public static TransitionPlan? Plan(NavigationTransitionOptions options, string? outletName, RouteState previous, RouteState next, TransitionNavigation navigation)
    {
        // A query or fragment change, and anything to or from an error, is not a page change.
        if (previous is not { Chain: not null, Error: null }
            || next is not { Chain: not null, Error: null }
            || string.Equals(previous.Path, next.Path, StringComparison.Ordinal))
        {
            return null;
        }

        var direction = Direction(next, navigation);
        var name = next.Options?.Transition
            ?? (direction == NavigationTransitionDirection.Replace ? options.ReplaceName : null)
            ?? RouteName(direction == NavigationTransitionDirection.Backward ? previous : next)
            ?? outletName
            ?? options.Name;

        return name == NavigationTransitionNames.None ? null : new TransitionPlan(name, direction == NavigationTransitionDirection.Backward);
    }

    public static NavigationTransitionDirection Direction(RouteState next, TransitionNavigation navigation)
        => next.Options?.TransitionDirection is { } chosen and not NavigationTransitionDirection.Auto
            ? chosen
            : navigation.Index.CompareTo(navigation.PreviousIndex) switch
            {
                < 0 => NavigationTransitionDirection.Backward,
                > 0 => NavigationTransitionDirection.Forward,
                _ => NavigationTransitionDirection.Replace,
            };

    static string? RouteName(RouteState state)
    {
        var matches = state.Chain!.Matches;

        for (var depth = matches.Count - 1; depth >= 0; depth--)
        {
            if (matches[depth].Metadata.Get<RouteTransitionMetadata>() is { } transition)
            {
                return transition.Name;
            }
        }

        return null;
    }
}
