# Routing

The routing core: templates, constraints, precedence, the compiled table and how the router renders it. Back to the [README](../README.md).

**See it running:** nested routes, an alias, a group and a redirect rule in the [fluent routes sample](https://github.com/modrouter/blazor-modrouter/tree/main/samples/Routes/Fluent) ([all samples](samples.md)).

## The routing core (`Core/`)

| Area | Types |
|---|---|
| Syntax | `TemplateParser`, `TemplateSegment` |
| Constraints | `IRouteConstraint`, `IConstraintRegistry`, `ConstraintRegistry` (int, long, bool, decimal, double, float, guid, datetime, alpha, alphanum, min(n), max(n), range(n,m), length(n[,m]), minlength(n), maxlength(n), file, nonfile, regex(p): every constraint of the built-in router plus alphanum; `BuiltInConstraintParityTests` checks the list and the values against the framework) |
| Definitions | `RouteDefinition`, `RouteMap` (fluent), `RouteMetadataCollection`, `RouteComponentReuse` |
| Compilation | `RouteCompiler`, `CompiledRouteTable`, `CompiledRoute`, `RouteCompilationException` |
| Matching | `CompiledRouteTable.Match`, `RouteMatchChain`, `RouteContext`, `RouteParameters`, `Explain` |
| Generation | `INamedRouteRegistry` (implemented by the table and, in DI, by `RouteTableHolder`), `RouteValues` |

## Usage

```csharp
var routes = RouteMap.Create()
    .Route("/", typeof(Home), name: "home", title: "Home")
    .Route("/customers", typeof(CustomersPage), name: "customers", title: "Customers", children: customers => customers
        .Index(typeof(CustomerList), name: "customer-list")
        .Route("{id:int}", typeof(CustomerDetails), p => $"Customer {p["id"]}", name: "customer-details", children: customer => customer
            .Route("orders/{orderId:guid}", typeof(OrderDetails), name: "customer-order-details")));

CompiledRouteTable table = RouteCompiler.Compile(routes.Build());

RouteMatchResult result = table.Match("/customers/42");           // chain: customers -> customer-details (id = 42)
string url = table.GenerateUrl("customer-details", RouteValues.From(new { id = 42 }));   // "/customers/42"
Console.WriteLine(table.Explain("/customers/new"));               // why a URL matched what it did
```

## Rules worth knowing

- Child templates are relative; a leading `/` on a child is a compile error. Root templates start with `/`.
- Precedence is decided by the table, not by declaration order: literal, then constrained parameter (more constraints
  first, ties by constraint key), then unconstrained parameter, then the omitted form of an optional parameter, then
  catch-all. A catch-all matches zero or more segments (`{*p}` and `{**p}` are the same).
- Path segments are percent-decoded once as strict UTF-8; a malformed or non-UTF-8 escape is `MalformedPath`.
- `RouteCompiler.Compile` reports every problem at once (`RouteCompilationException.Errors`, codes `RT0001`–`RT0018`, plus `RT0027` for groups, `RT0028` for slots, `RT0029` for keep-alive and `RT0030` for page transitions (declared twice, blank, or on a redirect));
  the same exception carries `RT0019`–`RT0022` and `RT0024` from page discovery and `RT0023` from the markup entry collector (see
  [Route sources](route-sources.md)).
- `Match` never throws; `RouteMatchResult.Failure` is `NotFound` or `MalformedPath`.
- `GenerateUrl` generates from the canonical template, validates values against constraints, percent-encodes as
  UTF-8, sorts query keys ordinally, and can fall back to caller-supplied ambient values. When the canonical template
  cannot be built from the values, the route's own aliases are tried in declaration order and the first they satisfy is
  used (see [Canonical template and generation across templates](route-sources.md#canonical-template-and-generation-across-templates)); a `CanonicalAlias()` route never falls back.
- Under the router-wide `AliasBehavior.RedirectToCanonical`, an alias redirects to the canonical URL only when its values
  can build that URL. Otherwise (the alias has parameters the canonical template lacks or omits, or a constraint rejects a
  value) it renders in place, and a Debug event (1102) says so. A route that declares `CanonicalAlias()` is not relaxed: RT0015
  checks at compile time that its aliases name the canonical template's parameters, and a value its canonical template
  rejects fails the navigation instead of rendering the alias.
- **`Explain` output.**
    - An index route's `RouteCandidate.Template` is its parent's template, because the index shares its parent's path. The route name tells the two apart.
    - Besides the English verdicts, each candidate carries its `CompiledRoute` (`Route`), `IsAlias` and a `RouteCandidateVerdict`: `Matched`, `LostOnPrecedence`, `SegmentMismatch` or `ConstraintFailed`.
    - For a matching candidate that was not selected, `PrecedenceReason` gives the first path position where the selected route ranks before it.
    - Only routes whose first segment matches are candidates (`/nope` has none).
    - `Explain` takes an app-relative path. Strip the base path, query and fragment first.
    - `Matched` is the enum's value 0, so a `RouteCandidate` built by hand with the positional constructor reads as `Matched` even when `IsMatch` is false. Read the candidates `Explain` returns (whose `Verdict`, `Route` and `PrecedenceReason` are always set) rather than building them.
- **Catch-all URLs.** A catch-all value keeps its slashes in a generated URL, and every other character is escaped per segment.
    - `ChildRoute = "5/case/7"` for `orders/{*ChildRoute}` gives `/orders/5/case/7`.
    - `"a/b c"` gives `/orders/a/b%20c`.
    - Empty segments and a null or empty value are dropped.
    - `NavigateToRouteAsync` uses the same generator.
    - A catch-all parameter is never null on a match: `/x/y` and `/x/y/` both bind `""` for `{*ChildRoute}`, so no guard is needed.
- A value cannot follow an optional parameter that is followed by a catch-all (RT0006, for example `{id}/{tab?}/{*rest}`): `/5/x/y` could be the
  tab `x` and the tail `y`, or only a tail. Declare each alternative as a literal child route (`{id}/shipping`, `{id}/roles`) with the default
  body as the index route.
- A failed constraint falls through to the next candidate, so `/orders/all/item/abc` against `item/{ItemId:int}` reaches a sibling
  `orders/{*ChildRoute}` instead of a not-found. Pin the cases you rely on in a route-table test.
- `Core/` must not reference Blazor or JS interop types; `ArchitectureTests` enforces it.

## Testing a route table

A route table is plain data, so a unit test needs no browser: compile it, match the URLs you care about and check the binding.

```csharp
var table = RouteCompiler.Compile(definitions);
var leaf = table.Match("/orders/5/case/7").Chain!.Leaf;     // RouteName, InheritedParameters, MatchedPath, Template

Assert.That(leaf.RouteName, Is.EqualTo("order-case"));
Assert.That(leaf.InheritedParameters.Get<int>("OrderId"), Is.EqualTo(5));
Assert.That(table.Match("/nope").IsMatch, Is.False);
Assert.That(table.Explain("/orders/all/item/abc").SelectedRouteName, Is.EqualTo("orders"));  // the fall-through, spelled out

Assert.That(RouteBindingValidator.Validate(table), Is.Empty);     // what AddModRouter checks at startup
Assert.That(RouteBindingValidator.FindUnbound(table), Is.Empty);  // {CustomerId} against an unfed Id parameter
```

`Match` gives the chain or why nothing matched.

- The chain has one `RouteContext` per level: route name, parameters, matched path.
- A redirect route is the one whose `Route.Metadata` holds `RouteRedirectMetadata`.
- A leaf whose `Template` ends in a catch-all absorbed the URL.
- `Explain` lists every candidate and why the others lost.

Two binding checks, in `RouteBindingValidator`:

- `Validate` is the check `AddModRouter` runs. It reports a template parameter that can never be converted to its `[Parameter]`, and a non-nullable parameter behind an optional one.
- `FindUnbound` is advice. It reports a route parameter that matches no `[Parameter]` while the component has an unfed one with a similar name. A route parameter that binds nothing is legal, since a loader or a guard may read it.

A redirect template that does not reuse the target's parameter names already fails the compile (RT0017).

## Pathless groups and named outlets

**A group** shares a layout, a guard or a loader between routes that have no common path prefix, without adding a segment to their URLs:

```csharp
routes
    .Route("/", typeof(Home), name: "home")
    .Group(typeof(AccountLayout), account => account          // AccountLayout contains a <ModRouterOutlet />
        .Route("overview", typeof(AccountOverview), name: "account")   // /overview
        .Route("profile", typeof(Profile), name: "profile")            // /profile
        .Route("billing", typeof(Billing), name: "billing"))           // /billing
    .Guard<SignedInGuard>();                                  // runs for every route in the group
```

In markup, `<ModRouteEntry Group Component="typeof(AccountLayout)">` with nested entries. A group is a level of the chain (its layout component
renders, and the chain has one more level, so it holds one `ModRouterOutlet`), but it is never matched by itself, has no name, aliases or title
(RT0027), and breadcrumbs and titles pass over it. The children's templates are relative (no leading `/`), like any child's. An index route inside a
group is the default page of the group's parent path.

**A named outlet** shows a different component per route beside the page, such as a contextual sidebar or toolbar:

```razor
<aside><ModRouterOutlet Name="side"><EmptyContent>Nothing selected</EmptyContent></ModRouterOutlet></aside>
<main>@Body</main>
```

```csharp
.Route("/customers/{id:int}", typeof(CustomerPage), name: "customer").Slot("side", typeof(CustomerSidebar))
```

You can also write `[RouteSlot("side", typeof(CustomerSidebar))]` on a discovered page, or `Slots` on a `<ModRouteEntry>`.

How the outlet renders a slot:

- It renders the slot of the deepest matched level that declares that name (case-insensitive), inside that level's loaded data, with its route parameters bound like the page's.
- It renders `EmptyContent` when no level declares one, or when the state is an error or a not-authorized page.
- It takes no depth of the chain, so it can sit next to the page's own outlet. It works in the router's layout.
- Declaring a name twice on one level, or a component that is not an `IComponent`, is RT0028.

A slot is not part of the URL. A link cannot address "this sidebar with that page" independently, and two slots do not navigate separately. URL-addressable parallel or intercepting routes (Angular's auxiliary routes, Next.js's `@slot` folders) are not supported.

## Using the router

```csharp
// Program.cs
builder.Services.AddModRouter(routes => routes
    .Route("/", typeof(Home), name: "home")
    .Route("/customers", typeof(CustomersPage), name: "customers", children: customers => customers
        .Index(typeof(CustomerList), name: "customer-list")
        .Route("{id:int}", typeof(CustomerDetails), name: "customer-details")));
```

```razor
@* App.razor: replaces <Router> *@
<ModRouter DefaultLayout="typeof(MainLayout)">
    <NotFound><p>Not found.</p></NotFound>
</ModRouter>
```

A route component places `<ModRouterOutlet />` where its child route should render (`EmptyContent` is shown when the
chain has no level at that depth). Navigate with `INavigationService` (`NavigateTo`, `NavigateToRoute("customer-details",
new { id = 42 })`, `GetRouteUrl`, or `TryGetRouteUrl`, which returns the generation error instead of throwing) or plain
links and `NavigationManager`; all of them pass through the same pipeline,
including a root-relative `NavigateTo("/customers/42")` (or a `GetRouteUrl` result such as `/myapp/customers/42`),
which is resolved against the base and prepared before it commits like any other navigation.

- **Mounting:** one root `ModRouter` per app scope; a second throws. It enables Blazor's link interception itself.
- **Scope:** `RouteStateStore` and `INavigationService` are registered per DI scope (the same scope as `ModRouter`).
  Code that runs in a different scope, for example `OwningComponentBase.ScopedServices` or an `IHttpClientFactory`
  message handler, resolves its own, empty store and never sees a committed state; resolve them from the component's
  own scope (`[Inject]`) instead.
- **Layouts:** `DefaultLayout`, or `@layout`/`[Layout]` on the depth-0 route component. `NotFound` renders inside the same
  layout.
- **Lifetime:** a parent route component is not recreated when only its child changes. A component whose route
  parameters change is updated in place (`SetParametersAsync`, `OnParametersSet`); `RouteDefinition.ReusePolicy` can
  recreate it per route, per parameter set, or always. Query-only navigation touches only components that declare query
  parameters. Blazor skips `SetParametersAsync` only for parameter types it knows to be immutable (numbers, strings,
  `Guid`, `DateTime`, enums): array-typed query values, and route parameters of type `DateTimeOffset` or of a custom
  constraint's value type, are treated as changed on every render, so a retained component bound to one receives
  `SetParametersAsync` on every navigation that re-renders its outlet.
- **Parameters.** A route component receives the route values of itself and its ancestors for the `[Parameter]`s it declares.
    - Matching is case-insensitive and type-converted. Numeric conversions widen only, so `2.5` never binds to an `int`.
    - A parameter **the previous URL supplied and this one omits** returns to its type default on the reused instance, so it never keeps a stale value. Examples: `/list/3` then `/list` with `{page:int?}`, or `/a/5` then a second route `/b` to the same component without `{id}`.
    - A parameter no URL supplied is never touched. A property initializer (`[Parameter] public bool? DeleteFile { get; set; } = true;`) stays `true` at `/download/abc`, through a query-only navigation, and when a child route opens in the parent's outlet.
    - The caveat: a reset goes to the type default (`null` here), not back to the initializer.
    - An optional parameter must bind to a nullable property.
    - `[SupplyParameterFromQuery]` properties are query-only. Blazor's built-in provider supplies them, and the router never binds them from the path.
    - Impossible conversions (a `{id:int}` bound to a `Guid` property, a `{x:double}` bound to an `int`) fail at startup in `AddModRouter`. Values that fail at runtime (a string that is not a number) render `NotFound` and log a warning.
- **Base path:** the core matches base-relative paths; `<base href="/myapp/">` just works, and `GetRouteUrl` returns a
  base-prefixed path for `href`s.
- **Navigation stages:** `INavigationStage` (registered in DI) runs after the built-in normalize, recognize, bind,
  leave-guard, redirect, guard and loader stages, in registration order. A stage is skipped when the navigation already failed (not
  found, binding failure) or recorded an error, unless it returns `true` from `RunsOnFailure`. A stage returns
  `StageResult.Continue`, `StageResult.Cancel` or `StageResult.Redirect(url)`. Note for stage authors: `StageResult` is a class, not an enum (returning `default` is a null reference, not
  `Continue`), `RouteNavigationContext.From` is nullable (null before the first commit) and `RouteNavigationContext.Services` is
  required. The context is named `RouteNavigationContext` (it was `NavigationContext`, which is
  CS0104-ambiguous with `Microsoft.AspNetCore.Components.Routing.NavigationContext` in a file that imports both namespaces).
- **Verification:** `ModRouter.BrowserTests` plus `tools/verify.mjs` check all of this in a real browser;
  bUnit alone cannot reproduce Blazor's navigation hooks.

