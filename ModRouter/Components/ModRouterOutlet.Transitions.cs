using ModRouter.Authorization;
using ModRouter.Core.Definitions;
using ModRouter.Core.Matching;
using ModRouter.Navigation;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;

namespace ModRouter.Components;

/// <summary>
/// The outlet with live transitions on: its pages sit in keyed wrappers inside one host element, so the page being left
/// keeps its component instance while it moves away, and (with swipe-back) while it waits hidden to be returned to. An
/// outlet animates only when the page at its own depth changes; a parent that changes brings a new child outlet with it,
/// so one navigation never animates twice.
/// </summary>
public sealed partial class ModRouterOutlet
{
    /// <summary>
    /// This outlet's preset, over <c>ModRouterOptions.Transitions.Name</c> and under a route's <c>.Transition(name)</c>.
    /// <c>"none"</c>, set when the outlet is first rendered, leaves it without the transition wrapper.
    /// </summary>
    [Parameter]
    public string? Transition { get; set; }

    /// <summary>Overrides <c>ModRouterOptions.Transitions.EnableSwipeBack</c> for this outlet.</summary>
    [Parameter]
    public bool? EnableSwipeBack { get; set; }

    [Inject]
    ModRouterOptions Options { get; set; } = default!;

    [Inject]
    IServiceProvider Services { get; set; } = default!;

    [Inject]
    TimeProvider Time { get; set; } = default!;

    enum Role
    {
        Active,
        Leaving,
        Hidden,
    }

    /// <summary>One page of a transition host: frozen as it was last shown, unless it is the active one.</summary>
    sealed class Page(int id)
    {
        public int Id { get; } = id;

        public Role Role { get; set; }

        /// <summary>Who the page was last shown to (<c>RouteStateStore.PrincipalVersion</c>).</summary>
        public int Principal { get; set; }

        public RouteOutletContext Context { get; set; } = default!;

        public RouteContext? Level { get; set; }

        /// <summary>The component and reuse key: equal means Blazor would have kept the instance.</summary>
        public (Type? Component, object? Reuse, bool Failed, string? Values) Identity { get; set; }

        /// <summary>The route values: a hidden page is returned to only for the same ones.</summary>
        public string Values { get; set; } = string.Empty;

        public IReadOnlyList<KeyValuePair<string, object?>> Supplied { get; set; } = [];

        public IReadOnlyList<KeyValuePair<string, object?>> Resets { get; set; } = [];

        /// <summary>The history entry this page was on when it was left; -1 when unknown.</summary>
        public int HistoryIndex { get; set; } = -1;

        public long LastShown { get; set; }

        public object? Instance { get; set; }
    }

    readonly List<Page> _pages = [];
    bool? _hosted;
    Page? _current;
    Page? _leaving;
    TransitionPlan? _plan;
    RouteState? _processed;
    TransitionRuntime? _runtime;
    DotNetObjectReference<TransitionCallback>? _callback;
    ITimer? _watchdog;
    IDisposable? _authentication;
    ElementReference _host;
    string? _hostId;
    int _pageIds;
    int _historyIndex;
    long _clock;
    long _token;
    string? _synced;

    bool SwipeBack => EnableSwipeBack ?? Options.Transitions.EnableSwipeBack;

    /// <summary>Decided once: changing the shape of the render tree later would throw every page away.</summary>
    bool IsHosted => _hosted ??= Name is null && Options.Transitions.Enabled && Transition != NavigationTransitionNames.None;

    TransitionRuntime Runtime => _runtime ??= (TransitionRuntime)Services.GetService(typeof(TransitionRuntime))!;

    void RenderHost(RenderTreeBuilder builder, RouteOutletContext context)
    {
        if (!ReferenceEquals(context.State, _processed))
        {
            Process(context);
        }

        _hostId ??= "mr-" + Guid.NewGuid().ToString("N");

        builder.OpenElement(10, "div");
        builder.AddAttribute(11, "id", _hostId);
        builder.AddAttribute(12, "class", "mr-transition-host");
        builder.AddAttribute(13, "data-mr-outlet", context.Depth);
        builder.AddAttribute(14, "style", "position:relative;isolation:isolate");
        builder.AddElementReferenceCapture(15, element => _host = element);

        foreach (var page in _pages)
        {
            RenderPage(builder, page);
        }

        // The darkening over the page underneath. It is the host's, so no page's own styles reach it.
        builder.OpenElement(30, "div");
        builder.SetKey("dim");
        builder.AddAttribute(31, "class", "mr-dim");
        builder.AddAttribute(32, "data-mr-dim", string.Empty);
        builder.AddAttribute(33, "aria-hidden", "true");
        builder.AddAttribute(34, "style", "position:absolute;inset:0;z-index:1;pointer-events:none;opacity:0");
        builder.CloseElement();

        builder.CloseElement();
    }

    void RenderPage(RenderTreeBuilder builder, Page page)
    {
        var active = page.Role == Role.Active;
        var previous = ReferenceEquals(page, SwipeTarget());

        // The page on top of the pair: the one coming in going forward, the one leaving going back.
        var layer = _plan is { } plan && page.Role != Role.Hidden ? (active != plan.Backward ? 2 : 0) : 0;
        // flow-root: a margin inside the page stays inside it in flow too, so the page does not jump when it is taken out.
        var style = page.Role switch
        {
            // Hidden until the browser takes it over, so it is never painted in its final place first.
            Role.Active => _plan is null ? "display:flow-root;position:relative" : $"display:flow-root;position:relative;z-index:{layer};opacity:0",
            Role.Leaving => $"position:absolute;inset:0 0 auto 0;z-index:{layer};pointer-events:none",
            _ => "position:absolute;inset:0;overflow:hidden;visibility:hidden",
        };

        builder.OpenElement(20, "div");
        builder.SetKey(page.Id);
        builder.AddAttribute(21, "class", "mr-page");
        builder.AddAttribute(22, "data-mr-page", active ? "active" : page.Role == Role.Leaving ? "leaving" : previous ? "previous" : "retained");
        builder.AddAttribute(23, "data-mr-id", page.Id);

        // The focus effect of the router skips what carries this.
        builder.AddAttribute(24, "data-mod-keep-alive", active ? "active" : "inactive");
        builder.AddAttribute(25, "style", style);
        builder.AddAttribute(26, "inert", !active);
        builder.OpenRegion(27);
        RenderPageContent(builder, page);
        builder.CloseRegion();
        builder.CloseElement();
    }

    void RenderPageContent(RenderTreeBuilder builder, Page page)
    {
        var context = page.Context;

        if (page.Level is not { } level)
        {
            builder.AddContent(0, EmptyContent);

            return;
        }

        builder.OpenComponent<CascadingValue<RouteOutletContext>>(1);
        builder.AddComponentParameter(2, nameof(CascadingValue<RouteOutletContext>.Value), context.Next());
        builder.AddComponentParameter(3, nameof(CascadingValue<RouteOutletContext>.ChildContent), (RenderFragment)(levelled =>
        {
            levelled.OpenComponent<CascadingValue<RouteLevel>>(0);
            levelled.AddComponentParameter(1, nameof(CascadingValue<RouteLevel>.Value), context.Level);
            levelled.AddComponentParameter(2, nameof(CascadingValue<RouteLevel>.ChildContent), (RenderFragment)(withData =>
            {
                withData.OpenComponent<CascadingValue<ModRouteData>>(0);
                withData.AddComponentParameter(1, nameof(CascadingValue<ModRouteData>.Value), context.Data);
                withData.AddComponentParameter(2, nameof(CascadingValue<ModRouteData>.ChildContent), (RenderFragment)(content =>
                {
                    if (page.Identity.Failed)
                    {
                        RouteErrorContent.Render(content, context.State.Error!, NotAuthorized, Error, context.Fragments);

                        return;
                    }

                    content.OpenComponent(0, level.Route.Component);

                    foreach (var parameter in page.Supplied)
                    {
                        content.AddComponentParameter(1, parameter.Key, parameter.Value);
                    }

                    foreach (var reset in page.Resets)
                    {
                        content.AddComponentParameter(1, reset.Key, reset.Value);
                    }

                    content.AddComponentReferenceCapture(2, instance =>
                    {
                        page.Instance = instance;

                        if (page.Role == Role.Active)
                        {
                            Registry.Set(page.Context.Depth, this, instance);
                        }
                    });
                    content.CloseComponent();
                }));
                withData.CloseComponent();
            }));
            levelled.CloseComponent();
        }));
        builder.CloseComponent();
    }

    /// <summary>Applies a newly committed state: update the page on screen, or make another one the active page.</summary>
    void Process(RouteOutletContext context)
    {
        var previousState = _processed;
        _processed = context.State;

        var navigation = Runtime.Navigation is { } latest && latest.NavigationId == context.State.NavigationId ? latest : null;

        if (navigation is not null)
        {
            _historyIndex = navigation.Index;
        }

        var level = context.Current;
        var failed = context.IsFailedLevel;
        var supplied = level is null || failed ? [] : Binder.Bind(level);
        var values = level is null ? string.Empty : $"{level.Route.Template}?{KeptKey(level)}";
        var separate = level is not null && (Options.Transitions.AnimateParameterChanges || level.Route.Metadata.Get<RouteKeepAliveMetadata>() is not null);
        // Another principal never gets the instance of the previous one.
        var identity = (level?.Route.Component, level is null ? null : ReuseKey(level, context.State, supplied), failed, $"{context.State.PrincipalVersion}|{(separate ? values : null)}");

        if (_current is { } shown && shown.Identity.Equals(identity))
        {
            Show(shown, context, level, supplied, identity, values);
            Prune();

            return;
        }

        // Going back to the page that is still leaving turns the running transition around; anything else ends it.
        var next = _leaving is { } leaving && leaving.Identity.Equals(identity) && leaving.Values == values ? leaving : null;

        if (next is not null)
        {
            _leaving = null;
        }
        else
        {
            // Not pruned yet: the page being returned to is behind the history position by now.
            EndTransition();
            next = _pages.FirstOrDefault(p => p.Role == Role.Hidden && p.Identity.Equals(identity) && p.Values == values);
        }

        var old = _current;

        // A page of the previous principal is removed at once rather than animated away.
        if (old is not null && old.Principal != Store.PrincipalVersion)
        {
            _pages.Remove(old);
            old = null;
        }

        if (next is null)
        {
            next = new Page(++_pageIds);
            _pages.Add(next);
        }

        _current = next;
        var returning = next.Instance is not null;
        Show(next, context, level, supplied, identity, values);

        if (returning)
        {
            Registry.Set(context.Depth, this, next.Instance!);
            _ = NotifyPageAsync(next, activated: true);
        }

        Prune();

        if (old is null)
        {
            _plan = null;

            return;
        }

        old.Role = Role.Leaving;
        old.HistoryIndex = navigation?.PreviousIndex ?? -1;
        _leaving = old;

        if (old.Instance is { } instance)
        {
            if (next.Instance is null)
            {
                Registry.Clear(context.Depth, this);
            }

            _ = NotifyPageAsync(old, activated: false);
        }

        _plan = navigation is null || previousState is null
            ? null
            : TransitionPlanner.Plan(Options.Transitions, Transition, previousState, context.State, navigation);
        _token++;

        if (_plan is null)
        {
            Settle();

            return;
        }

        StartWatchdog(_token);
    }

    void Show(Page page, RouteOutletContext context, RouteContext? level, IReadOnlyList<KeyValuePair<string, object?>> supplied,
        (Type? Component, object? Reuse, bool Failed, string? Values) identity, string values)
    {
        // Only what the instance really received can be stale, as in an outlet without transitions.
        page.Resets = level is not null && !identity.Failed && page.Supplied.Count > 0
            ? Binder.Resets(level.Route.Component, supplied, [.. page.Supplied.Select(p => p.Key)])
            : [];
        page.Role = Role.Active;
        page.Principal = context.State.PrincipalVersion;
        page.Context = context;
        page.Level = level;
        page.Supplied = supplied;
        page.Identity = identity;
        page.Values = values;
        page.LastShown = ++_clock;
    }

    /// <summary>The transition is over (or there is none): the page left is kept, hidden, or removed, which disposes it.</summary>
    void Settle()
    {
        EndTransition();
        Prune();
    }

    void EndTransition()
    {
        _watchdog?.Dispose();
        _watchdog = null;
        _plan = null;

        if (_leaving is { } left)
        {
            _leaving = null;
            left.Role = Role.Hidden;
        }
    }

    /// <summary>Keeps the hidden pages that can still be swiped back to and the ones their routes keep alive.</summary>
    void Prune()
    {
        var hidden = _pages.Where(p => p.Role == Role.Hidden).ToList();

        if (hidden.Count == 0)
        {
            return;
        }

        var keep = new HashSet<Page>();

        if (SwipeBack)
        {
            keep.UnionWith(hidden
                .Where(p => p.Principal == Store.PrincipalVersion && p.HistoryIndex >= 0 && p.HistoryIndex < _historyIndex && p.Level is not null && !p.Identity.Failed)
                .OrderByDescending(p => p.HistoryIndex)
                .ThenByDescending(p => p.LastShown)
                .Take(Options.Transitions.RetainedPages));
        }

        foreach (var route in hidden.Where(p => p.Principal == Store.PrincipalVersion && p.Level?.Route.Metadata.Get<RouteKeepAliveMetadata>() is not null).GroupBy(p => p.Level!.Route))
        {
            keep.UnionWith(route.OrderByDescending(p => p.LastShown).Take(route.Key.Metadata.Get<RouteKeepAliveMetadata>()!.Max));
        }

        _pages.RemoveAll(p => p.Role == Role.Hidden && !keep.Contains(p));
    }

    /// <summary>The hidden page of the history entry just behind this one: what a swipe back would show.</summary>
    Page? SwipeTarget()
        => SwipeBack && _historyIndex > 0
            ? _pages.Where(p => p.Role == Role.Hidden && p.HistoryIndex == _historyIndex - 1).MaxBy(p => p.LastShown)
            : null;

    // Whatever happens in the browser, the outlet does not stay in a transition.
    void StartWatchdog(long token)
    {
        var options = Options.Transitions;
        var longest = options.Engine == NavigationAnimationEngine.Spring ? options.Spring.MaximumDuration : options.Duration ?? TimeSpan.FromSeconds(1);
        _watchdog = Time.CreateTimer(_ => _ = InvokeAsync(() => Finish(token)), null, longest + TimeSpan.FromSeconds(2), Timeout.InfiniteTimeSpan);
    }

    void Finish(long token)
    {
        // A report of a transition that was replaced meanwhile says nothing about the running one.
        if (token != _token || _plan is null)
        {
            return;
        }

        Settle();
        StateHasChanged();
    }

    /// <summary>With live transitions on, gives the browser the wrapper element, its settings and the transition to run.</summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_hosted != true || _current is null)
        {
            return;
        }

        var options = Options.Transitions;
        var swipeBack = SwipeBack;
        var target = SwipeTarget();

        if (swipeBack)
        {
            // A page kept for a swipe was rendered for the user as they were then: drop it when that changes.
            _authentication ??= AuthenticationChangeSubscription.Subscribe(Services, identity => _ = InvokeAsync(DropHidden));
        }

        object? run = null;

        if (_plan is { } plan && _leaving is { } leaving)
        {
            run = new
            {
                token = _token,
                over = plan.Backward ? leaving.Id : _current.Id,
                under = plan.Backward ? _current.Id : leaving.Id,
                leaving = leaving.Id,
                from = plan.Backward ? 0 : 1,
                to = plan.Backward ? 1 : 0,
            };
        }

        var name = _plan?.Name ?? Transition ?? options.Name;
        var signature = $"{(run is null ? 0 : _token)}|{_current.Id}|{target?.Id}|{name}|{swipeBack}";

        if (signature == _synced)
        {
            return;
        }

        _synced = signature;
        _callback ??= DotNetObjectReference.Create(new TransitionCallback(this));

        var spec = new
        {
            id = _hostId,
            current = _current.Id,
            previous = target?.Id,
            run,
            config = new
            {
                name,
                duration = options.Duration?.TotalMilliseconds,
                easing = options.Easing,
                parallax = options.Parallax,
                dimming = options.BackgroundDimming,
                spring = options.Engine == NavigationAnimationEngine.Spring,
                physics = new
                {
                    mass = options.Spring.Mass,
                    stiffness = options.Spring.Stiffness,
                    damping = options.Spring.Damping,
                    positionTolerance = options.Spring.PositionTolerance,
                    velocityTolerance = options.Spring.VelocityTolerance,
                    maximumDuration = options.Spring.MaximumDuration.TotalMilliseconds,
                },
                respectReducedMotion = options.RespectReducedMotion,
                reducedMotionFade = options.ReducedMotionFade,
                debug = options.Debug,
                swipe = swipeBack
                    ? new
                    {
                        edge = options.Swipe.EdgeActivationWidth,
                        slop = options.Swipe.GestureSlop,
                        dominance = options.Swipe.HorizontalDominanceRatio,
                        threshold = options.Swipe.CompletionThreshold,
                        projection = options.Swipe.ProjectionTimeMs,
                        minimumFlick = options.Swipe.MinimumFlickDistance,
                        rubberBand = options.Swipe.EnableRubberBanding,
                        mouse = options.Swipe.EnableMouseGestures,
                        exclude = options.Swipe.Exclude,
                        commitTimeout = options.Swipe.CommitTimeout.TotalMilliseconds,
                    }
                    : null,
            },
        };

        var token = _token;

        // Without the browser half nothing will report the end, and the new page must not stay hidden.
        if (!await Runtime.SyncAsync(_host, spec, _callback) && run is not null)
        {
            await InvokeAsync(() => Finish(token));
        }
    }

    void DropHidden()
    {
        _pages.RemoveAll(p => p.Role == Role.Hidden);
        StateHasChanged();
    }

    async Task NotifyPageAsync(Page page, bool activated)
    {
        if (page.Instance is not IKeepAliveRoute route)
        {
            return;
        }

        try
        {
            await (activated ? route.OnActivatedAsync() : route.OnDeactivatedAsync());
        }
        catch (Exception exception)
        {
            await DispatchExceptionAsync(exception);
        }
    }

    void DisposeTransitions()
    {
        _watchdog?.Dispose();
        _authentication?.Dispose();
        _token++;

        if (_callback is not null)
        {
            _ = Runtime.DetachAsync(_hostId!);
            _callback.Dispose();
        }
    }

    /// <summary>What the browser calls when an animation has ended.</summary>
    internal sealed class TransitionCallback(ModRouterOutlet outlet)
    {
        [JSInvokable]
        public Task Finished(long token) => outlet.InvokeAsync(() => outlet.Finish(token));
    }
}
