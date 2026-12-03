# Migrating a page that parses its own sub-URL

Some apps have a component tree that reads the rest of the URL itself: a page at `/orders` that splits `orders/5/case/7` into segments and
shows an order, a case or a form depending on what is there. This page shows how to host such a tree under a ModRouter route first and
split it into real routes later. Nothing here needs a new router feature; it uses a catch-all, [scoped revalidation and
`NavigateToParentAsync`](navigation.md).

The recipe is run as written by `SegmentHostMigrationTests`.

## Phase 1: host the tree behind a catch-all

Give the list a route with a loader, and let a catch-all child absorb everything below it:

```csharp
map.Route("/orders", typeof(OrdersPage), name: "orders", children: orders => orders
        .Index(typeof(OrdersIndex), name: "orders-index")
        .Route("{*ChildRoute}", typeof(OrdersHost), name: "orders-host", title: "Orders"))
   .Loader<OrdersLoader>();
```

- `/orders` matches the index; `/orders/5/case/7` matches the host with `ChildRoute = "5/case/7"` (a catch-all is never null).
- `OrdersPage` places `<ModRouterOutlet />` where the hosted tree should appear, so the list stays on screen around it.
- The title is a route-level `title:`, so it does not depend on the hosted tree rendering first.

## The adapter

The legacy tree wanted its segments, a way to close itself and a way to say that it changed something. The host component supplies all three:

```csharp
public sealed partial class OrdersHost
{
    [Parameter] public string? ChildRoute { get; set; }
    [Inject] INavigationService Navigation { get; set; } = default!;

    public string[] Segments => (ChildRoute ?? "").Split('/', StringSplitOptions.RemoveEmptyEntries);

    public Task CloseAsync() => Navigation.NavigateToParentAsync();      // back to /orders, query kept
    public Task ChildUpdatedAsync() => Navigation.RevalidateAsync("orders");  // reload the list only
}
```

- **Close.** `NavigateToParentAsync()` goes to the nearest level with a different path and keeps the query (`?inactive=true` survives).
  Pass `preserveQuery: false` to drop it.
- **Updated.** `RevalidateAsync("orders")` reruns the loader of the named level and leaves every other level alone, so the open child keeps
  its data and its state. The list refreshes behind it.
- **Deep links.** Build them from the name: `GetRouteUrl("orders-host", new { ChildRoute = "5/case/7" })` gives `/orders/5/case/7`
  (slashes are kept, other characters escaped per segment); `NavigateToRouteAsync` takes the same values, and its `query` argument takes an
  anonymous object.

## What the host does not give you

- **Guards.** `[Authorize]` on a component inside the hosted tree is not enforced, because the router never matched it. Put the guard on
  the host route (or the `/orders` parent) until the tree is split.
- **Per-segment loaders, titles and breadcrumbs.** The router sees one route. These come back when the tree is split.

## Phase 2: split it into routes

Move one segment shape at a time out of the catch-all into a real child, ahead of it (a literal or constrained segment beats a catch-all):

```csharp
.Route("{orderId:int}", typeof(OrderPage), name: "order", children: order => order
    .Route("case/{caseId:int}", typeof(CasePage), name: "order-case"))
.Route("{*ChildRoute}", typeof(OrdersHost), name: "orders-host")   // what is left
```

Each moved shape gets its own loader, guard, title and breadcrumb, and `RevalidateAsync("order")` then refreshes just that level. When the
catch-all matches nothing any more, delete the host.

An optional parameter before a catch-all (`{id}/{tab?}/{*rest}`) is rejected as ambiguous (RT0006); use separate routes, as above, instead.
