using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using ModRouter.Core.Compilation;
using ModRouter.Core.Definitions;
using ModRouter.Core.Matching;
using ModRouter.Diagnostics;
using ModRouter.Navigation;

namespace ModRouter.DevTools;

/// <summary>
/// A development-only panel over the router: the compiled route table as a tree (with the route on screen highlighted and
/// where each route was declared), an address box that explains how any address matches, and the recent navigations. It
/// renders nothing unless the app called <see cref="DevToolsServiceCollectionExtensions.AddModRouterDevTools"/>. Place it on a
/// development page or in the layout; its styles are scoped to it.
/// </summary>
public sealed partial class ModRouteInspector : ComponentBase, IDisposable
{
    InspectorTab _tab;
    CompiledRouteTable? _table;
    IReadOnlyList<RouteNode> _nodes = [];
    HashSet<RouteDefinition> _current = new(ReferenceEqualityComparer.Instance);

    [Inject]
    IServiceProvider Services { get; set; } = default!;

    [Inject]
    INavigationService Navigation { get; set; } = default!;

    [Inject]
    RouteTableHolder Routes { get; set; } = default!;

    [Inject]
    RouterDiagnostics Diagnostics { get; set; } = default!;

    /// <summary>The tab shown first. Default: <see cref="InspectorTab.Routes"/>.</summary>
    [Parameter]
    public InspectorTab Tab { get; set; } = InspectorTab.Routes;

    /// <summary>CSS classes added to the panel's root element.</summary>
    [Parameter]
    public string? Class { get; set; }

    bool Enabled { get; set; }

    /// <summary>Checks the opt-in, reads the route table and follows each committed navigation.</summary>
    protected override void OnInitialized()
    {
        Enabled = Services.GetService<DevToolsMarker>() is not null;

        if (!Enabled)
        {
            return;
        }

        _tab = Tab;
        RefreshTree();
        ReadCurrent();
        _address = Navigation.Current?.Path is { Length: > 0 } path ? path : "/";
        Explain();
        Navigation.RouteStateChanged += OnRouteStateChanged;
        Diagnostics.Changed += OnHistoryChanged;
    }

    /// <summary>Stops following navigations and the history.</summary>
    public void Dispose()
    {
        if (Enabled)
        {
            Navigation.RouteStateChanged -= OnRouteStateChanged;
            Diagnostics.Changed -= OnHistoryChanged;
        }
    }

    void OnHistoryChanged() => _ = InvokeAsync(StateHasChanged);

    /// <summary>The recorded navigations, newest first.</summary>
    IEnumerable<NavigationRecord> History => Diagnostics.History.Reverse();

    void OnRouteStateChanged(RouteState state)
        => _ = InvokeAsync(() =>
        {
            RefreshTree();
            ReadCurrent();
            StateHasChanged();
        });

    // The router may replace the table after the inspector first rendered (markup <Routes> entries compile at its first render).
    void RefreshTree()
    {
        var table = Routes.Table;

        if (!ReferenceEquals(table, _table))
        {
            _table = table;
            _nodes = RouteTree.From(table);
        }
    }

    void ReadCurrent()
        => _current = new HashSet<RouteDefinition>(Navigation.Current?.Chain?.Matches.Select(level => level.Route) ?? [], ReferenceEqualityComparer.Instance);

    void Select(InspectorTab tab) => _tab = tab;

    // ---- explain ------------------------------------------------------------------------------------------------------

    string _address = "/";
    RouteExplanation? _explanation;

    void OnAddress(ChangeEventArgs args)
    {
        _address = args.Value as string ?? string.Empty;
        Explain();
    }

    // Explain takes an application-relative path: the query and the fragment are not part of matching.
    void Explain()
    {
        var end = _address.IndexOfAny(['?', '#']);
        var path = end < 0 ? _address : _address[..end];
        _explanation = Routes.Table.Explain(path.Length == 0 ? "/" : path);
    }

    bool IsCurrent(RouteNode node) => _current.Contains(node.Definition);
}
