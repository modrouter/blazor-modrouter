using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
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
/// layout: it stays a small launcher in the bottom-right corner, and opens as a drawer from the right that covers part of the
/// page without moving its layout. Its styles are scoped to it.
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

    /// <summary>CSS classes added to the drawer's root element.</summary>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>
    /// Whether the drawer starts open. Default: false, so only the small launcher in the bottom-right corner shows until it is
    /// clicked. Escape or the close button closes it.
    /// </summary>
    [Parameter]
    public bool Open { get; set; }

    bool _open;
    ElementReference _launcher;
    ElementReference _closeButton;
    ElementReference? _focusNext;

    void Toggle() => SetOpen(!_open);

    void Close() => SetOpen(false);

    void OnKey(KeyboardEventArgs args)
    {
        if (_open && args.Key == "Escape")
        {
            Close();
        }
    }

    // Focus follows the drawer: into it when it opens, back to the launcher when it closes, after the render that shows them.
    void SetOpen(bool open)
    {
        _open = open;
        _focusNext = open ? _closeButton : _launcher;
    }

    /// <summary>Moves focus after the drawer opened or closed.</summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusNext is not { } target)
        {
            return;
        }

        _focusNext = null;

        try
        {
            await target.FocusAsync();
        }
        catch (Exception exception) when (exception is InvalidOperationException or Microsoft.JSInterop.JSException)
        {
            // A prerender has no JavaScript, and an element can leave the page before the call lands: focus is a convenience.
        }
    }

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
        _open = Open;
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

    // ---- presentation -------------------------------------------------------------------------------------------------

    /// <summary>
    /// Every route in pre-order with its depth, for one flat grouped list indented by depth, and whether it is on the branch of
    /// the page on screen (one of its levels or below one), where the values on screen belong to it.
    /// </summary>
    IEnumerable<(RouteNode Node, int Depth, bool OnBranch)> Rows => Flatten(_nodes, 0, false);

    IEnumerable<(RouteNode Node, int Depth, bool OnBranch)> Flatten(IReadOnlyList<RouteNode> nodes, int depth, bool underCurrent)
        => nodes.SelectMany(node =>
        {
            var onBranch = underCurrent || IsCurrent(node);

            return Flatten(node.Children, depth + 1, onBranch).Prepend((node, depth, onBranch));
        });

    string RouteCountText => Rows.Count() switch
    {
        0 => "No routes",
        1 => "1 route",
        var count => $"{count} routes",
    };

    static string VerdictText(RouteCandidateVerdict verdict) => verdict switch
    {
        RouteCandidateVerdict.Matched => "Matched",
        RouteCandidateVerdict.LostOnPrecedence => "Outranked",
        RouteCandidateVerdict.SegmentMismatch => "No match",
        _ => "Constraint failed",
    };

    static string VerdictClass(RouteCandidateVerdict verdict) => verdict switch
    {
        RouteCandidateVerdict.Matched => "mod-badge--loader",
        RouteCandidateVerdict.LostOnPrecedence => "mod-badge--guard",
        RouteCandidateVerdict.ConstraintFailed => "mod-badge--leave",
        _ => string.Empty,
    };

    static string OutcomeClass(NavigationRecordOutcome outcome) => outcome switch
    {
        NavigationRecordOutcome.Committed => "mod-badge--loader",
        NavigationRecordOutcome.Redirected => "mod-badge--redirect",
        NavigationRecordOutcome.Failed => "mod-badge--leave",
        _ => string.Empty,
    };

    /// <summary>
    /// A source with only the file name of its path. A fluent route records its file through <c>Path.GetFileName</c>, which in the
    /// browser does not split a Windows path, so the whole path of the build machine would show.
    /// </summary>
    internal static string DisplaySource(string source)
    {
        const string Fluent = "fluent: ";

        if (!source.StartsWith(Fluent, StringComparison.Ordinal))
        {
            return source;
        }

        var cut = source.LastIndexOfAny(['/', '\\']);

        return cut < Fluent.Length ? source : Fluent + source[(cut + 1)..];
    }

    /// <summary>
    /// Where a click on <paramref name="node"/> goes, or null when no address can be built. A route without parameters always
    /// has one. A route with parameters has one only on the branch of the page on screen (<paramref name="onBranch"/>), filled
    /// from its values: elsewhere an <c>{id}</c> of the page would be borrowed by an unrelated route.
    /// </summary>
    string? RouteHref(RouteNode node, bool onBranch)
    {
        var hasParameters = node.FullTemplate.Contains('{', StringComparison.Ordinal);

        if (hasParameters && !onBranch)
        {
            return null;
        }

        if (node.Name is not null)
        {
            return Navigation.TryGetRouteUrl(node.Name, null, out var url, out _, useAmbientValues: true) ? url : null;
        }

        if (hasParameters)
        {
            return null;
        }

        return new Uri(Navigation.BaseUri).AbsolutePath + node.FullTemplate.TrimStart('/');
    }

    static string Milliseconds(TimeSpan duration)
        => duration.TotalMilliseconds.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + " ms";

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
