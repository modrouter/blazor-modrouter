using Microsoft.AspNetCore.Components;
using ModRouter.Core.Compilation;
using ModRouter.Core.Definitions;
using ModRouter.Core.Guards;
using ModRouter.Core.Loading;
using ModRouter.DevTools;

namespace ModRouter.Test;

/// <summary>The tree of the compiled route table that the inspector and the text export read.</summary>
[TestFixture]
public sealed class RouteTreeTests
{
    public sealed class Home : ComponentBase;

    public sealed class CustomersPage : ComponentBase;

    public sealed class CustomerList : ComponentBase;

    public sealed class CustomerDetails : ComponentBase;

    public sealed class GuardA : IRouteGuard
    {
        public ValueTask<RouteGuardResult> CanActivateAsync(RouteGuardContext context) => ValueTask.FromResult(RouteGuardResult.Allow());
    }

    public sealed class GuardB : IRouteGuard
    {
        public ValueTask<RouteGuardResult> CanActivateAsync(RouteGuardContext context) => ValueTask.FromResult(RouteGuardResult.Allow());
    }

    public sealed class LoaderA : IRouteLoader
    {
        public ValueTask<RouteLoadResult> LoadAsync(RouteLoadContext context) => ValueTask.FromResult(RouteLoadResult.Create(null));
    }

    /// <summary>The map the tree and export tests share; <paramref name="withRedirect"/> adds a redirect rule at the root.</summary>
    internal static CompiledRouteTable Table(bool withRedirect = true)
    {
        var map = RouteMap.Create()
            .Route("/", typeof(Home), name: "home", title: "Home")
            .Route("/customers", typeof(CustomersPage), name: "customers", children: customers => customers
                .Index(typeof(CustomerList), name: "customer-list")
                .Route("{id:int}", typeof(CustomerDetails), _ => "C", name: "customer-details", aliases: ["{id:int}/view"]).Loader<LoaderA>())
            .Guard<GuardA>().Guard<GuardB>();

        if (withRedirect)
        {
            map.Redirect("/clients/{id}", "customer-details");
        }

        return RouteCompiler.Compile(map.Build());
    }

    [Test]
    public void The_tree_follows_declaration_order()
    {
        var roots = RouteTree.From(Table());

        Assert.That(roots.Select(n => n.FullTemplate), Is.EqualTo(new[] { "/", "/customers", "/clients/{id}" }));
        Assert.That(roots[1].Children.Select(n => n.FullTemplate), Is.EqualTo(new[] { "/customers", "/customers/{id:int}" }));
    }

    [Test]
    public void A_node_describes_its_route()
    {
        var roots = RouteTree.From(Table());
        var home = roots[0];
        var customers = roots[1];
        var list = customers.Children[0];
        var details = customers.Children[1];

        Assert.Multiple(() =>
        {
            Assert.That(customers.Name, Is.EqualTo("customers"));
            Assert.That(customers.ComponentName, Is.EqualTo("CustomersPage"));
            Assert.That(customers.Component, Is.EqualTo(typeof(CustomersPage).FullName));
            Assert.That(customers.Guards, Is.EqualTo(new[] { "GuardA", "GuardB" }));
            Assert.That(customers.Children, Has.Count.EqualTo(2));
            Assert.That(details.Title, Is.EqualTo("(computed)"));
            Assert.That(details.Loader, Is.EqualTo("LoaderA"));
            Assert.That(details.Aliases, Is.EqualTo(new[] { "{id:int}/view" }));
            Assert.That(details.Template, Is.EqualTo("{id:int}"));
            Assert.That(details.IsIndex, Is.False);
            Assert.That(list.IsIndex, Is.True);
            Assert.That(home.Title, Is.EqualTo("Home"));
            Assert.That(home.Source, Does.StartWith("fluent: "));
            Assert.That(details.Definition.Component, Is.EqualTo(typeof(CustomerDetails)));
        });
    }

    [Test]
    public void A_redirect_rule_names_its_target()
    {
        var redirect = RouteTree.From(Table())[2];

        Assert.That(redirect.RedirectTo, Is.EqualTo("customer-details"));
    }

    [Test]
    public void The_tree_serializes_with_default_json_options()
    {
        var roots = RouteTree.From(Table());

        Assert.That(() => System.Text.Json.JsonSerializer.Serialize(roots), Throws.Nothing);
    }

    [Test]
    public void An_empty_table_has_no_nodes()
    {
        Assert.That(RouteTree.From(RouteCompiler.Compile([])), Is.Empty);
    }
}
