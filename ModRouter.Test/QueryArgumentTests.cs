using Bunit;
using Microsoft.Extensions.DependencyInjection;
using ModRouter.Core.Definitions;
using ModRouter.Navigation;

namespace ModRouter.Test;

/// <summary>The query argument of the URL and navigation methods is an anonymous object or a dictionary, like the route values.</summary>
[TestFixture]
public sealed class QueryArgumentTests
{
    static void Routes(RouteMap map) => map
        .Route("/", typeof(ShowProbe), name: "home")
        .Route("/orders/{orderId:int}", typeof(ShowProbe), name: "order");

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
    public async Task An_anonymous_object_is_a_query_and_null_values_are_omitted()
    {
        var result = await Navigation.NavigateToRouteAsync("order", new { OrderId = 5 }, new { inactive = true, page = (int?)null });

        Assert.That(result.Succeeded, Is.True);
        Assert.That(Navigation.Current!.Path, Is.EqualTo("/orders/5"));
        Assert.That(Navigation.Current.Query, Is.EqualTo("?inactive=true"));
    }

    [Test]
    public void A_dictionary_still_works_and_so_does_the_url_builder()
    {
        var fromDictionary = Navigation.GetRouteUrl("order", new Dictionary<string, object?> { ["orderId"] = 5 }, new Dictionary<string, object?> { ["q"] = "a b" });
        var fromObject = Navigation.GetRouteUrl("order", new Dictionary<string, object?> { ["orderId"] = 5 }, new { q = "a b" });

        Assert.That(fromDictionary, Is.EqualTo("/orders/5?q=a%20b"));
        Assert.That(fromObject, Is.EqualTo(fromDictionary));
        Assert.That(Navigation.TryGetRouteUrl("order", new { OrderId = 5 }, out var url, out _, new { tab = "notes" }), Is.True);
        Assert.That(url, Is.EqualTo("/orders/5?tab=notes"));
    }
}
