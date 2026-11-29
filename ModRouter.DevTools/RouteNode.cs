using System.Text.Json.Serialization;
using ModRouter.Core.Definitions;

namespace ModRouter.DevTools;

/// <summary>
/// One route of the compiled table as the inspector and the text export show it: what it matches, what it is called, what it
/// shows and what runs before it, with its child routes. Build the tree with <see cref="RouteTree.From"/>.
/// </summary>
public sealed record RouteNode
{
    /// <summary>The level's own template, relative to its parent (empty for an index or a group).</summary>
    public required string Template { get; init; }

    /// <summary>The canonical template from the root, such as <c>/customers/{id:int}</c>.</summary>
    public required string FullTemplate { get; init; }

    /// <summary>The route name, or null for an unnamed route.</summary>
    public string? Name { get; init; }

    /// <summary>The static title, <c>(computed)</c> for a title computed from the route values, or null when the route has none.</summary>
    public string? Title { get; init; }

    /// <summary>The full type name of the component the route shows.</summary>
    public required string Component { get; init; }

    /// <summary>The short type name of the component the route shows.</summary>
    public required string ComponentName { get; init; }

    /// <summary>True for an index route, shown at its parent's address.</summary>
    public bool IsIndex { get; init; }

    /// <summary>True for a pathless group, which wraps its children without adding to their addresses.</summary>
    public bool IsGroup { get; init; }

    /// <summary>The route's alias templates, in declaration order.</summary>
    public IReadOnlyList<string> Aliases { get; init; } = [];

    /// <summary>The short type names of the route's guards, in the order they run.</summary>
    public IReadOnlyList<string> Guards { get; init; } = [];

    /// <summary>The short type names of the route's leave guards, in the order they run.</summary>
    public IReadOnlyList<string> LeaveGuards { get; init; } = [];

    /// <summary>The short type name of the route's loader, or null.</summary>
    public string? Loader { get; init; }

    /// <summary>For a redirect rule, the name of the route it forwards to; otherwise null.</summary>
    public string? RedirectTo { get; init; }

    /// <summary>Where the route was declared (for example <c>fluent: AppRoutes.cs:12</c> or <c>page: App.Pages.Home (App)</c>), or null.</summary>
    public string? Source { get; init; }

    /// <summary>The child routes, in declaration order.</summary>
    public IReadOnlyList<RouteNode> Children { get; init; } = [];

    /// <summary>The definition this node describes, for comparing with the levels of a matched chain.</summary>
    [JsonIgnore]
    public required RouteDefinition Definition { get; init; }
}
