using ModRouter.Core.Compilation;
using ModRouter.Core.Definitions;

namespace ModRouter.DevTools;

/// <summary>Turns a compiled route table into the tree of <see cref="RouteNode"/>s that the inspector and the export read.</summary>
public static class RouteTree
{
    /// <summary>The root routes of <paramref name="table"/> in declaration order, each with its child routes.</summary>
    public static IReadOnlyList<RouteNode> From(CompiledRouteTable table)
    {
        ArgumentNullException.ThrowIfNull(table);

        var canonical = new Dictionary<RouteDefinition, string>(ReferenceEqualityComparer.Instance);
        var roots = new List<RouteDefinition>();

        foreach (var entry in table.Routes)
        {
            if (entry.IsAlias)
            {
                continue;
            }

            canonical.TryAdd(entry.Definition, entry.CanonicalTemplate);

            if (!roots.Any(root => ReferenceEquals(root, entry.Chain[0])))
            {
                roots.Add(entry.Chain[0]);
            }
        }

        return [.. roots.Select(root => Node(root, canonical))];
    }

    static RouteNode Node(RouteDefinition definition, IReadOnlyDictionary<RouteDefinition, string> canonical)
        => new()
        {
            Template = definition.Template,
            FullTemplate = canonical.TryGetValue(definition, out var full) ? full : definition.Template,
            Name = definition.Name,
            Title = definition.StaticTitle ?? (definition.Title is null ? null : "(computed)"),
            Component = definition.Component.FullName ?? definition.Component.Name,
            ComponentName = definition.Component.Name,
            IsIndex = definition.IsIndex,
            IsGroup = definition.IsGroup,
            Aliases = [.. definition.Aliases],
            Guards = [.. definition.Metadata.GetAll<RouteGuardMetadata>().Select(m => m.GuardType.Name)],
            LeaveGuards = [.. definition.Metadata.GetAll<RouteLeaveGuardMetadata>().Select(m => m.GuardType.Name)],
            Loader = definition.Metadata.Get<RouteLoaderMetadata>()?.LoaderType.Name,
            RedirectTo = definition.Metadata.Get<RouteRedirectMetadata>()?.ToRoute,
            Source = definition.Source,
            Children = [.. definition.Children.Select(child => Node(child, canonical))],
            Definition = definition,
        };
}
