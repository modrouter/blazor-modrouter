using Bunit;
using Microsoft.Extensions.DependencyInjection;
using ModRouter.DevTools;
using ModRouter.Navigation;
using static ModRouter.Test.ComponentTestKit;

namespace ModRouter.Test;

/// <summary>The development-only route inspector: opt-in, the route tree, Explain and the navigation history.</summary>
[TestFixture]
public sealed class RouteInspectorTests
{
    BunitContext _ctx = default!;

    [SetUp]
    public void SetUp() => _ctx = new BunitContext();

    [TearDown]
    public async Task TearDown()
    {
        Assert.That(_ctx.Renderer.UnhandledException.IsCompleted, Is.False, () => "a render exception was swallowed: " + _ctx.Renderer.UnhandledException.Result);
        await _ctx.DisposeAsync();
    }

    IRenderedComponent<ModRouteInspector> Render(InspectorTab tab = InspectorTab.Routes)
        => _ctx.Render<ModRouteInspector>(p => p.Add(c => c.Tab, tab));

    // ---- opt-in and the routes tab ----------------------------------------------------------------------------------

    [Test]
    public async Task Without_AddModRouterDevTools_the_inspector_renders_nothing()
    {
        await using var router = await RouterHarness.StartAsync(_ctx);

        Assert.That(Render().Markup.Trim(), Is.Empty);
    }

    [Test]
    public async Task The_routes_tab_shows_every_route_with_its_source()
    {
        _ctx.Services.AddModRouterDevTools();
        await using var router = await RouterHarness.StartAsync(_ctx);

        var cut = Render();

        Assert.That(All(cut, "li[data-route-template]"), Has.Count.EqualTo(6));
        Assert.That(All(cut, ".mod-inspector-source").Select(s => s.TextContent), Has.Some.StartsWith("fluent: "));
    }

    [Test]
    public async Task The_levels_of_the_route_on_screen_are_highlighted_and_follow_navigation()
    {
        _ctx.Services.AddModRouterDevTools();
        await using var router = await RouterHarness.StartAsync(_ctx, uri: "http://localhost/customers/42");
        var cut = Render();

        Assert.That(All(cut, "li.is-current").Select(li => li.GetAttribute("data-route-template")),
            Is.EqualTo(new[] { "/customers", "/customers/{id:int}" }));

        await router.GoAsync("http://localhost/");

        await EventuallyAsync(() => All(cut, "li.is-current").Select(li => li.GetAttribute("data-route-template")).ToArray(), Is.EqualTo(new[] { "/" }));
    }

    [Test]
    public async Task The_tree_follows_a_table_the_router_replaces_after_the_inspector_rendered()
    {
        _ctx.Services.AddModRouterDevTools();
        await using var router = await RouterHarness.StartAsync(_ctx);
        var cut = Render();
        var holder = _ctx.Services.GetRequiredService<Core.Compilation.RouteTableHolder>();
        var map = Core.Definitions.RouteMap.Create();
        RouterHarness.Routes(map);
        var replaced = Core.Compilation.RouteCompiler.Compile(map.Route("/added", typeof(ShowProbe), name: "added").Build());

        holder.Freeze(replaced);
        await router.GoAsync("http://localhost/about");

        await EventuallyAsync(() => All(cut, "li[data-route-template='/added']").Count, Is.EqualTo(1));
    }

    [Test]
    public void Before_the_first_navigation_nothing_is_highlighted_and_nothing_throws()
    {
        _ctx.Services.AddModRouterDevTools();
        _ctx.Services.AddModRouter(RouterHarness.Routes);
        _ctx.Services.AddSingleton<INavigationPlatformAdapter>(new FakeNavigationAdapter());

        var cut = Render();

        Assert.That(All(cut, "li[data-route-template]"), Has.Count.EqualTo(6));
        Assert.That(All(cut, ".is-current"), Is.Empty);
    }

    [Test]
    public void An_app_without_routes_shows_no_routes()
    {
        _ctx.Services.AddModRouterDevTools();
        _ctx.Services.AddModRouter(_ => { });
        _ctx.Services.AddSingleton<INavigationPlatformAdapter>(new FakeNavigationAdapter());

        Assert.That(Render().Markup, Does.Contain("No routes."));
    }

    // ---- explain ----------------------------------------------------------------------------------------------------

    static void ExplainRoutes(Core.Definitions.RouteMap map) => map
        .Route("/", typeof(HomeProbe), name: "home")
        .Route("/customers/new", typeof(ShowProbe), name: "customer-new")
        .Route("/customers/{id:int}", typeof(DetailsProbe), name: "customer");

    async Task<(RouterHarness Router, IRenderedComponent<ModRouteInspector> Cut)> ExplainAsync(string uri = "http://localhost/")
    {
        _ctx.Services.AddModRouterDevTools();
        var router = await RouterHarness.StartAsync(_ctx, ExplainRoutes, uri);

        return (router, Render(InspectorTab.Explain));
    }

    [Test]
    public async Task Explain_shows_every_candidate_and_marks_the_winner()
    {
        var (router, cut) = await ExplainAsync();
        await using var _ = router;

        cut.Find("#mod-inspector-address").Input("/customers/new");

        Assert.Multiple(() =>
        {
            var winner = One(cut, "li[data-candidate='/customers/new']");
            Assert.That(winner.GetAttribute("data-verdict"), Is.EqualTo("Matched"));
            Assert.That(winner.ClassList, Does.Contain("is-selected"));
            Assert.That(One(cut, "li[data-candidate='/customers/{id:int}']").GetAttribute("data-verdict"), Is.EqualTo("ConstraintFailed"));
        });
    }

    [Test]
    public async Task Explain_drops_the_query_and_fragment()
    {
        var (router, cut) = await ExplainAsync();
        await using var _ = router;

        cut.Find("#mod-inspector-address").Input("/customers/5?tab=a#x");

        Assert.That(One(cut, "li[data-candidate='/customers/{id:int}']").ClassList, Does.Contain("is-selected"));
    }

    [Test]
    public async Task A_malformed_address_says_so()
    {
        var (router, cut) = await ExplainAsync();
        await using var _ = router;

        cut.Find("#mod-inspector-address").Input("/a%E0%A4");

        Assert.That(cut.Markup, Does.Contain("The address has an invalid percent-escape."));
    }

    [Test]
    public async Task The_address_box_starts_with_the_page_on_screen()
    {
        var (router, cut) = await ExplainAsync("http://localhost/customers/42");
        await using var _ = router;

        Assert.That(One(cut, "#mod-inspector-address").GetAttribute("value"), Is.EqualTo("/customers/42"));
    }

    // ---- history ----------------------------------------------------------------------------------------------------

    [Test]
    public async Task With_history_off_the_tab_explains_how_to_turn_it_on()
    {
        _ctx.Services.AddModRouterDevTools();
        // Explicitly off: the history telemetry mode of the suite turns the history on by default.
        await using var router = await RouterHarness.StartAsync(_ctx, configure: o => o.Diagnostics.HistorySize = 0);

        Assert.That(Render(InspectorTab.History).Markup, Does.Contain("options.Diagnostics.HistorySize"));
    }

    [Test]
    public async Task Each_navigation_is_a_row_with_its_outcome_and_stage_times()
    {
        _ctx.Services.AddModRouterDevTools();
        await using var router = await RouterHarness.StartAsync(_ctx, configure: o => o.Diagnostics.HistorySize = 20);
        await router.GoAsync("http://localhost/about");
        await router.GoAsync("http://localhost/customers/7");

        var cut = Render(InspectorTab.History);
        var rows = All(cut, "tr[data-navigation-id]");

        Assert.Multiple(() =>
        {
            Assert.That(rows, Has.Count.EqualTo(3));
            Assert.That(rows[0].TextContent, Does.Contain("/customers/7"), "newest first");
            Assert.That(rows[0].TextContent, Does.Contain("Committed"));
            Assert.That(rows[0].TextContent, Does.Contain("loader"));
        });
    }

    [Test]
    public async Task A_new_navigation_adds_a_row_while_the_tab_is_open()
    {
        _ctx.Services.AddModRouterDevTools();
        await using var router = await RouterHarness.StartAsync(_ctx, configure: o => o.Diagnostics.HistorySize = 20);
        var cut = Render(InspectorTab.History);
        var before = All(cut, "tr[data-navigation-id]").Count;

        await router.GoAsync("http://localhost/about");

        await EventuallyAsync(() => All(cut, "tr[data-navigation-id]").Count, Is.EqualTo(before + 1));
    }
}
