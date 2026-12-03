using Bunit;
using Microsoft.Extensions.DependencyInjection;
using ModRouter.Core.Definitions;
using ModRouter.Core.Guards;
using ModRouter.Navigation;
using static ModRouter.Test.ComponentTestKit;

namespace ModRouter.Test;

/// <summary><c>ModRouter.DeniedLayout</c> replaces the layout when a guard denies the root level, so a denied page shows without the shell.</summary>
[TestFixture]
public sealed class DeniedLayoutTests
{
    BunitContext _ctx = default!;
    FakeNavigationAdapter _adapter = default!;
    GuardScript _guards = default!;

    [SetUp]
    public void SetUp()
    {
        Probes.Reset();
        _ctx = new BunitContext();
        _guards = new GuardScript();
        _ctx.Services.AddSingleton(_guards);
        _ctx.Services.AddSingleton(new LoaderScript());
    }

    [TearDown]
    public async Task TearDown()
    {
        Assert.That(_ctx.Renderer.UnhandledException.IsCompleted, Is.False, () => "a render exception was swallowed: " + _ctx.Renderer.UnhandledException.Result);

        await _ctx.DisposeAsync();
    }

    static void Routes(RouteMap map) => map
        .Route("/", typeof(HomeProbe), name: "home")
        .Route("/admin", typeof(ShowProbe), name: "admin").Guard<AdminGuard>()
        .Route("/customers", typeof(CustomersProbe), name: "customers", children: c => c
            .Route("{id:int}", typeof(DetailsProbe), name: "customer").Guard<AdminGuard>());

    IRenderedComponent<Components.ModRouter> Mount(Type? deniedLayout)
    {
        _ctx.Services.AddModRouter(Routes);
        _adapter = new FakeNavigationAdapter("http://localhost/", "http://localhost/") { ExecuteNavigateTo = true };
        _ctx.Services.AddSingleton<INavigationPlatformAdapter>(_adapter);

        return _ctx.Render<Components.ModRouter>(p =>
        {
            p.Add(r => r.DefaultLayout, typeof(MainLayoutProbe));
            p.Add(r => r.DeniedLayout, deniedLayout);
        });
    }

    async Task GoAsync(string uri)
    {
        await _adapter.NavigateAsync(uri, intercepted: true);
        await _adapter.SettledAsync();
    }

    [Test]
    public async Task A_denied_root_level_renders_in_the_denied_layout_and_leaving_it_restores_the_shell()
    {
        var cut = Mount(typeof(AltLayoutProbe));
        _guards.Set("admin", RouteGuardResult.NotAuthorized("Admins only"));

        await GoAsync("admin");

        Assert.That(One(cut, "#alt [role=alert]").TextContent, Is.EqualTo("Admins only"));
        Assert.That(cut.FindAll("#layout"), Is.Empty);

        await GoAsync("");

        Assert.That(One(cut, "#layout #home"), Is.Not.Null);
        Assert.That(cut.FindAll("#alt"), Is.Empty);
    }

    [Test]
    public async Task A_denial_below_the_root_keeps_the_pages_own_layout()
    {
        var cut = Mount(typeof(AltLayoutProbe));
        _guards.Set("admin", RouteGuardResult.NotAuthorized("Admins only"));

        await GoAsync("customers/5");

        Assert.That(One(cut, "#layout #customers [role=alert]").TextContent, Is.EqualTo("Admins only"));
        Assert.That(cut.FindAll("#alt"), Is.Empty);
    }

    [Test]
    public async Task Without_a_denied_layout_the_default_layout_is_used()
    {
        var cut = Mount(null);
        _guards.Set("admin", RouteGuardResult.NotAuthorized("Admins only"));

        await GoAsync("admin");

        Assert.That(One(cut, "#layout [role=alert]").TextContent, Is.EqualTo("Admins only"));
    }
}
