using ModRouter.Core.Matching;

namespace ModRouter.Components;

/// <summary>
/// Which level of the matched chain a route component is rendered at, cascaded by <see cref="ModRouterOutlet"/> to the component
/// it renders. A component reads it to act only when it is the deepest page on screen (a key handler that closes the pane) or to
/// find the level above it, without naming a route. A new instance is cascaded with every committed state, so a component that
/// declares it re-renders when a deeper level opens or closes.
/// </summary>
public sealed class RouteLevel
{
    internal RouteLevel(RouteContext route, int depth, bool isLeaf)
    {
        Route = route;
        Depth = depth;
        IsLeaf = isLeaf;
    }

    /// <summary>The zero-based position of this level in the chain, root first.</summary>
    public int Depth { get; }

    /// <summary>True when no level is rendered below this one: this is the deepest page on screen.</summary>
    public bool IsLeaf { get; }

    /// <summary>The matched level itself: its route name, inherited parameters and matched path.</summary>
    public RouteContext Route { get; }

    /// <summary>The level above this one, or null for the root level.</summary>
    public RouteContext? Parent => Route.Parent;
}
