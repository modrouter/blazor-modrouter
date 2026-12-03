using ModRouter.Core.Loading;
using ModRouter.Core.Matching;
using ModRouter.Navigation;

namespace ModRouter.Components;

/// <summary>
/// The loaded data of a route level, cascaded by <see cref="ModRouterOutlet"/> to the component it renders. The
/// instance stays the same while the level's data is reused. A level without a loader sees its nearest ancestor's
/// data as its own; <see cref="Empty"/> is cascaded when no level above has a loader either.
/// </summary>
public sealed class ModRouteData
{
    readonly RouteLevelData? _level;

    internal ModRouteData(RouteLevelData? level, ModRouteData? parent)
    {
        _level = level;
        Parent = parent;
    }

    /// <summary>The nearest ancestor level with data. Set by the coordinator each time a state holding this level commits.</summary>
    internal ModRouteData? Parent { get; set; }

    /// <summary>
    /// The shared instance cascaded when neither the level nor any level above it has a loader: <see cref="Get{T}"/>
    /// and <see cref="GetFromAncestor{T}"/> return default, while <see cref="GetRequired{T}"/>,
    /// <see cref="Deferred{T}"/> and <see cref="Stream{T}"/> throw.
    /// </summary>
    public static ModRouteData Empty { get; } = new(null, null);

    /// <summary>
    /// The route values this data was loaded for (the level's inherited parameters when its loader ran), or an empty set when no level
    /// has data. A component whose route value and data can arrive in separate passes compares them: <c>Data.Parameters.TryGet("id", out id)</c>
    /// against its own <c>Id</c> says whether the data is the record on screen.
    /// </summary>
    public RouteParameters Parameters => _level?.Parameters ?? RouteParameters.Empty;

    /// <summary>The raw query string (with '?', or empty) this data was loaded for.</summary>
    public string Query => _level?.Query ?? string.Empty;

    /// <summary>
    /// Why the loader ran for this data: a navigation, a <c>RevalidateAsync</c>, or the router's own refresh of stale cached data.
    /// A component reads it where it decides what to keep: reset the filters on <see cref="RouteDataCause.Navigation"/>, keep them
    /// on the others. Levels a later navigation reuses keep the cause they were loaded with.
    /// </summary>
    public RouteDataCause Cause => _level?.Cause ?? RouteDataCause.Navigation;

    /// <summary>The critical data when it is a <typeparamref name="T"/>, else default.</summary>
    public T? Get<T>() => _level?.Data is T data ? data : default;

    /// <summary>The critical data as a <typeparamref name="T"/>; throws when this level has none of that type.</summary>
    public T GetRequired<T>()
        => _level?.Data is T data
            ? data
            : throw new InvalidOperationException($"The route data does not contain {typeof(T).Name}. Check that the route has a loader returning it (RouteMap.Loader<T>()).");

    /// <summary>The nearest ancestor level's critical data that is a <typeparamref name="T"/>, else default.</summary>
    public T? GetFromAncestor<T>()
    {
        for (var ancestor = Parent; ancestor is not null; ancestor = ancestor.Parent)
        {
            if (ancestor._level?.Data is T data)
            {
                return data;
            }
        }

        return default;
    }

    /// <summary>The deferred value the loader registered under <paramref name="name"/>.</summary>
    public DeferredValue<T> Deferred<T>(string name) => Level().Deferred<T>(name);

    /// <summary>The stream the loader registered under <paramref name="name"/>.</summary>
    public RouteStream<T> Stream<T>(string name) => Level().Stream<T>(name);

    /// <summary>
    /// For components that look slots up by name while a navigation is replacing them: a cascading value can reach a
    /// component that is about to be removed (its route changed) before it is removed, and that component must not
    /// throw. A slot that is not there renders the component's fallback.
    /// </summary>
    internal DeferredValue<T>? FindDeferred<T>(string name) => _level?.TryDeferred<T>(name);

    /// <inheritdoc cref="FindDeferred{T}"/>
    internal RouteStream<T>? FindStream<T>(string name) => _level?.TryStream<T>(name);

    RouteLevelData Level()
        => _level ?? throw new InvalidOperationException("This route level has no loader, so it has no deferred values or streams.");
}
