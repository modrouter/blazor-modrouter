using Bunit;
using Microsoft.Extensions.DependencyInjection;
using ModRouter.Core.Definitions;
using ModRouter.Navigation;

namespace ModRouter.Test;

/// <summary><c>NavigateToParentAsync</c> goes up one level of the current chain and keeps the query unless told not to.</summary>
[TestFixture]
public sealed class NavigateToParentTests
{
    static void Routes(RouteMap map) => map
        .Route("/", typeof(ShowProbe), name: "home")
        .Route("/orders", typeof(ShowProbe), name: "orders", children: orders => orders
            .Index(typeof(ShowProbe))
            .Route("{orderId:int}", typeof(ShowProbe), name: "order", children: order => order
                .Route("items/{itemId:int}", typeof(ShowProbe), name: "item")));

    BunitContext _ctx = default!;
    IDisposable _lease = default!;

    INavigationService Navigation => _ctx.Services.GetRequiredService<INavigationService>();

    [SetUp]
    public async Task SetUp()
    {
        _ctx = new BunitContext();
        _ctx.Services.AddModRouter(Routes);
        _ctx.Services.AddSingleton<INavigationPlatformAdapter>(new FakeNavigationAdapter("http://localhost/", "http://localhost/") { ExecuteNavigateTo = true });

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
    public async Task Closing_a_child_returns_to_the_parent_with_the_query_and_no_ancestor_values()
    {
        await Navigation.NavigateToAsync("orders/5?inactive=true");

        var result = await Navigation.NavigateToParentAsync();

        Assert.That(result.Succeeded, Is.True);
        Assert.That(Navigation.Current!.Path, Is.EqualTo("/orders"));
        Assert.That(Navigation.Current.Query, Is.EqualTo("?inactive=true"));
    }

    [Test]
    public async Task The_query_can_be_dropped()
    {
        await Navigation.NavigateToAsync("orders/5?inactive=true");

        await Navigation.NavigateToParentAsync(preserveQuery: false);

        Assert.That(Navigation.Current!.Path, Is.EqualTo("/orders"));
        Assert.That(Navigation.Current.Query, Is.Empty);
    }

    [Test]
    public async Task A_grandchild_goes_up_one_level_with_the_ancestors_values()
    {
        await Navigation.NavigateToAsync("orders/5/items/7");

        await Navigation.NavigateToParentAsync();

        Assert.That(Navigation.Current!.Path, Is.EqualTo("/orders/5"));
    }

    [Test]
    public async Task An_index_leaf_skips_its_parent_that_has_the_same_path()
    {
        await Navigation.NavigateToAsync("orders");

        var result = await Navigation.NavigateToParentAsync();

        Assert.That(result.Status, Is.EqualTo(NavigationStatus.Cancelled), "orders is a top-level route: nothing is above it");
        Assert.That(Navigation.Current!.Path, Is.EqualTo("/orders"));
    }
}
