# Organizing routes

How to lay out the routes of a large application: what goes on the page, what goes in the fluent map, and the conventions that keep a big route table safe to change. Back to the [README](../README.md).

## The recommendation

Let each page declare its own route with attributes, and keep one small fluent map, split by feature area, for the structure the pages share. The page's route then lives next to its code and gets typed helpers, and the fluent map remains the one place that shows how the application is organized.

## Pages declare their own routes

```razor
@page "/customers/{Id:int}"
@attribute [RouteName("customer")]
@attribute [RouteParent(typeof(CustomersSection))]
@attribute [RouteLoader<CustomerLoader>]
@attribute [RouteTitle("Customer")]
```

- **The route travels with the page.** Moving, renaming or deleting the page moves, renames or deletes its route; there is no second file to forget.
- **Typed navigation.** The source generator reads only attribute routes, so every page gets `Navigation.NavigateToCustomerAsync(42)`, `GetCustomerUrl(42)` and `RouteNames.Customer`. Renaming a route parameter breaks the build instead of breaking links at run time. See [Typed routes](typed-routes.md).

Every routing feature of a page has an attribute (name, nesting, title, breadcrumb, guards, leave guards, loaders and their cache, slots, keep-alive, focus); the table is in [Route sources](route-sources.md).

## A small fluent map for the structure

One extension method per feature area keeps `Program.cs` short and each area's structure in one file:

```csharp
// Program.cs
services.AddModRouter(map => map
    .Route("/", typeof(Shell), children: app => app
        .MapCustomers()
        .MapBilling())
    .AddPages(typeof(App).Assembly));

// Customers/CustomerRoutes.cs
public static class CustomerRoutes
{
    public static RouteMap MapCustomers(this RouteMap map) => map
        .Route("customers", typeof(CustomersSection), name: "customers", title: "Customers")
            .Guard<SignedInGuard>()
        .Redirect("clients/{id}", "customer");
}
```

The fluent map holds what is shared, or what an attribute cannot express:

- layouts and pathless groups (`.Group(...)`),
- the section parents that carry shared guards and authorization,
- redirects from old addresses (`.Redirect(...)`),
- titles computed from route values, and component reuse policies.

Pages attach to those sections with `[RouteParent]`. The fluent map is read before `AddPages`, so a section it declares can be the parent of discovered pages.

## Conventions

- **Name every route,** in kebab-case and grouped by feature (`customer`, `customer-orders`), and navigate only by name or typed helper. A literal URL in a link or a `NavigateTo` call is a URL you cannot change later.
- **Keep the names of fluent routes in one constants class.** They get no generated helpers, so the class is where a typo would otherwise hide.
- **Guard the section, not each page.** Guards and authorization run parent first, so a page added to a guarded section is protected without anyone remembering to.
- **Register pages per feature or assembly** with `AddPages(assembly, filter)` when features live in their own projects.
- **Let startup and the build catch mistakes.** Routes that cannot be told apart (RT0012), a bad `[RouteParent]` (RT0019 to RT0024) and two routes that generate the same helper name (MRG001) all stop the app or the build, so a test that only compiles the table catches them in CI.

## Test the route table

A few assertions pin down the addresses that matter and check the fluent names:

```csharp
[Test]
public void The_route_table_compiles_and_the_important_addresses_resolve()
{
    var map = RouteMap.Create()
        .Route("/", typeof(Shell), children: app => app.MapCustomers().MapBilling())
        .AddPages(typeof(App).Assembly);

    var table = RouteCompiler.Compile(map.Build());   // throws on any RT error

    Assert.That(table.Match("/customers/new").Chain!.Leaf.RouteName, Is.EqualTo("customer-new"));

    var names = table.Routes.Select(route => route.Definition.Name).ToHashSet();

    foreach (var name in new[] { AppRoutes.Customers, AppRoutes.Billing })   // the constants class of the fluent names
    {
        Assert.That(names, Does.Contain(name));
    }
}
```

When an assertion fails, `table.Explain("/customers/new")` says which routes were candidates and why each lost. To see every change to the URL space in code review, compare `RouteTableExport.ToMarkdown(table)` from the [DevTools](devtools.md) package with a checked-in snapshot.

## When to choose differently

- **A small application, or a team that wants every URL in one file:** a fully fluent map is easier to review. The sample CRM does this in `ModRouter.Crm/Crm/CrmRoutes.cs`. Keep the route names in a hand-written constants class, since the fluent map gets no typed helpers.
- **Moving from the built-in router:** start with `AddPages` and the `@page` directives you already have (or the [compatibility layer](compatibility.md)), then add `[RouteName]` and `[RouteParent]` page by page.

The source generator stays attribute-only on purpose: a fluent map is code that runs at startup, and reading it at compile time would cover only the routes written with literal values, leaving the rest without helpers for reasons a developer cannot see.
