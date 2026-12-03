using Bunit;
using Microsoft.Extensions.DependencyInjection;
using ModRouter.Components;
using ModRouter.Core.Definitions;
using ModRouter.Core.Loading;
using ModRouter.Navigation;

namespace ModRouter.Test;

/// <summary>
/// <c>RevalidateAsync(routeName)</c> reruns the loaders of the named levels of the page on screen; every other level keeps its
/// data instance, so an open child is not reloaded when its parent list refreshes.
/// </summary>
[TestFixture]
public sealed class ScopedRevalidationTests
{
    public sealed record Row(int Call);

    public sealed class ListLoader : IRouteLoader
    {
        public static int Calls;

        public ValueTask<RouteLoadResult> LoadAsync(RouteLoadContext context)
            => ValueTask.FromResult(RouteLoadResult.Create(new Row(Interlocked.Increment(ref Calls))));
    }

    public sealed class DetailLoader : IRouteLoader
    {
        public static int Calls;

        public ValueTask<RouteLoadResult> LoadAsync(RouteLoadContext context)
            => ValueTask.FromResult(RouteLoadResult.Create(new Row(Interlocked.Increment(ref Calls))));
    }

    static void Routes(RouteMap map) => map
        .Route("/", typeof(ShowProbe), name: "home")
        .Route("/orders", typeof(ShowProbe), name: "orders", children: orders => orders
            .Route("{orderId:int}", typeof(ShowProbe), name: "order").Loader<DetailLoader>(RouteReloadPolicy.EveryNavigation))
        .Loader<ListLoader>();

    BunitContext _ctx = default!;
    FakeNavigationAdapter _adapter = default!;
    IDisposable _lease = default!;

    INavigationService Navigation => _ctx.Services.GetRequiredService<INavigationService>();

    RouteLevelData?[] Levels => [.. Navigation.Current!.LevelData];

    [SetUp]
    public async Task SetUp()
    {
        ListLoader.Calls = 0;
        DetailLoader.Calls = 0;
        _ctx = new BunitContext();
        _ctx.Services.AddModRouter(Routes);
        _adapter = new FakeNavigationAdapter("http://localhost/", "http://localhost/") { ExecuteNavigateTo = true };
        _ctx.Services.AddSingleton<INavigationPlatformAdapter>(_adapter);

        var coordinator = _ctx.Services.GetRequiredService<NavigationCoordinator>();
        _lease = coordinator.Attach();
        await coordinator.NavigateInitialAsync();
    }

    [TearDown]
    public async Task TearDown()
    {
        _lease?.Dispose();
        await _ctx.DisposeAsync();
    }

    [Test]
    public async Task Revalidating_the_parent_leaves_the_open_child_data_untouched()
    {
        await Navigation.NavigateToAsync("orders/5");
        var before = Levels;

        var result = await Navigation.RevalidateAsync("orders");

        var after = Levels;
        Assert.That(result.Succeeded, Is.True);
        Assert.That(ListLoader.Calls, Is.EqualTo(2));
        Assert.That(DetailLoader.Calls, Is.EqualTo(1), "the child loader did not run, whatever its reload policy");
        Assert.That(after[0], Is.Not.SameAs(before[0]), "the named level has new data");
        Assert.That(after[1], Is.SameAs(before[1]), "the child keeps the same data instance");
        Assert.That(Navigation.Current!.Path, Is.EqualTo("/orders/5"));
    }

    [Test]
    public async Task Revalidating_the_child_leaves_the_parent_untouched()
    {
        await Navigation.NavigateToAsync("orders/5");
        var before = Levels;

        await Navigation.RevalidateAsync("order");

        Assert.That(ListLoader.Calls, Is.EqualTo(1));
        Assert.That(DetailLoader.Calls, Is.EqualTo(2));
        Assert.That(Levels[0], Is.SameAs(before[0]));
        Assert.That(Levels[1], Is.Not.SameAs(before[1]));
    }

    [Test]
    public async Task A_route_name_that_is_not_on_screen_does_nothing()
    {
        await Navigation.NavigateToAsync("orders/5");

        var result = await Navigation.RevalidateAsync("home");

        Assert.That(result.Status, Is.EqualTo(NavigationStatus.Cancelled));
        Assert.That(ListLoader.Calls, Is.EqualTo(1));
        Assert.That(DetailLoader.Calls, Is.EqualTo(1));
    }

    [Test]
    public async Task The_parameterless_revalidation_still_reruns_every_level()
    {
        await Navigation.NavigateToAsync("orders/5");

        await Navigation.RevalidateAsync();

        Assert.That(ListLoader.Calls, Is.EqualTo(2));
        Assert.That(DetailLoader.Calls, Is.EqualTo(2));
    }

    [Test]
    public async Task The_cause_tells_a_navigation_from_a_revalidation_and_a_reused_level_keeps_its_own()
    {
        await Navigation.NavigateToAsync("orders/5");
        var data = Navigation.Current!.LevelData;
        Assert.That(data[0]!.Accessor.Cause, Is.EqualTo(RouteDataCause.Navigation));
        Assert.That(data[1]!.Accessor.Cause, Is.EqualTo(RouteDataCause.Navigation));

        await Navigation.RevalidateAsync("orders");

        Assert.That(Navigation.Current!.LevelData[0]!.Accessor.Cause, Is.EqualTo(RouteDataCause.Revalidation));
        Assert.That(Navigation.Current.LevelData[1]!.Accessor.Cause, Is.EqualTo(RouteDataCause.Navigation), "the child was not reloaded");
        Assert.That(ModRouteData.Empty.Cause, Is.EqualTo(RouteDataCause.Navigation));
    }
}
