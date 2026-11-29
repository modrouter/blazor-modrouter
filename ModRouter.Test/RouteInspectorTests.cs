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
}
