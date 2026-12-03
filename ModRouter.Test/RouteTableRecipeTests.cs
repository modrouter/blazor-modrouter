using ModRouter.Components;
using ModRouter.Core.Definitions;
using ModRouter.Core.Matching;

namespace ModRouter.Test;

/// <summary>The "Testing a route table" recipe of the routing page, run as written.</summary>
[TestFixture]
public sealed class RouteTableRecipeTests
{
    static readonly Core.Compilation.CompiledRouteTable Table = RouteTestKit.Compile(map => map
        .Route("/orders/all", typeof(HomePage), name: "orders-all")
        .Route("/orders/all/item/{ItemId:int}", typeof(HomePage), name: "order-item")
        .Route("/orders/{*ChildRoute}", typeof(HomePage), name: "orders")
        .Redirect("/old/{ItemId:int}", "order-item"));

    [Test]
    public void A_failed_constraint_falls_through_to_the_catch_all_and_explain_says_so()
    {
        var leaf = Table.Match("/orders/all/item/abc").Chain!.Leaf;

        Assert.That(leaf.RouteName, Is.EqualTo("orders"));
        Assert.That(leaf.InheritedParameters.Get<string>("ChildRoute"), Is.EqualTo("all/item/abc"));
        Assert.That(Table.Match("/orders/all/item/7").Chain!.Leaf.RouteName, Is.EqualTo("order-item"));
        Assert.That(Table.Match("/orders/").Chain!.Leaf.InheritedParameters.Get<string>("ChildRoute"), Is.Empty);
        Assert.That(Table.Explain("/orders/all/item/abc").SelectedRouteName, Is.EqualTo("orders"));
        Assert.That(Table.Explain("/orders/all/item/abc").SelectedTemplate, Does.Contain("{*ChildRoute}"));
    }

    [Test]
    public void A_catch_all_url_round_trips_with_its_slashes()
    {
        var url = Table.GenerateUrl("orders", new Dictionary<string, object?> { ["ChildRoute"] = "5/case/7" });

        Assert.That(url, Is.EqualTo("/orders/5/case/7"));
        Assert.That(Table.Match(url).Chain!.Leaf.InheritedParameters.Get<string>("ChildRoute"), Is.EqualTo("5/case/7"));
        Assert.That(Table.GenerateUrl("orders", new Dictionary<string, object?> { ["ChildRoute"] = "a/b c" }), Is.EqualTo("/orders/a/b%20c"));
    }

    [Test]
    public void A_redirect_leaf_carries_its_metadata()
    {
        Assert.That(Table.Match("/old/3").Chain!.Leaf.Route.Metadata.Get<RouteRedirectMetadata>()!.ToRoute, Is.EqualTo("order-item"));
    }
}
