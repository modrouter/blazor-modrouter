# ModRouter

An alternative to the built-in Blazor `Router`: nested routes, named routes, reverse URL generation and a deterministic matcher.

- The route table is compiled once. Precedence never depends on declaration order.
- A table with ambiguous or invalid routes fails at startup with a code and a message.
- A compatibility layer (a drop-in `Router`, `RouteView` and `AuthorizeRouteView`) lets an app adopt it without rewriting `App.razor` or its `@page` components.
- It is for Blazor WebAssembly apps, and Blazor Web Apps with server rendering, that need nested layouts, guards and loaders, named routes or readable diagnostics.
- It needs nothing but Blazor.

## Why use it instead of the built-in router

Blazor's built-in `Router` finds the `@page` component for an address and shows it. Everything around a navigation is left to each app:
who may enter, what data the page needs, whether to ask before leaving, how to build a link without typing its URL. ModRouter makes
those parts of the route itself, so one declaration says everything about a page:

- **Nested pages.** A child route renders inside its parent's `<ModRouterOutlet />`, and the parent stays on screen, with its state,
  when only the child changes. The built-in router has flat pages and shares a frame only through layouts.
- **Links built from names, checked by the compiler.** `RouteLink`, `GetRouteUrl` and generated helpers such as `NavigateToCustomerAsync(42)`
  build every URL from a route name and its values, so changing an address never means hunting for strings.
- **A route table that cannot be ambiguous.** Precedence is decided by the table, never by declaration order, and routes that cannot be
  told apart stop the app at startup with a code and a message, instead of surprising a visitor later. `Explain` says why an address matched.
- **Checks and data before the page appears.** Guards allow, cancel, redirect or deny per route level (`[Authorize]` included, decided exactly
  like `AuthorizeRouteView`); loaders fetch the data while the old page stays, with deferred values, streams and a cache. Leave guards ask
  before unsaved work is lost.
- **Safe by default.** A redirect from a guard stays inside the application unless it asks to leave, so a `returnUrl` cannot become an open redirect.
- **Visible behavior.** A history of navigations with each stage's time, structured log events and tracing show what the router did and why.

ModRouter replaces only the `Router`: `@page` components, `@layout`, `NavLink`, `NavigationManager` and `NavigationLock` keep working, and the
compatibility layer lets an existing app switch by renaming four tags. For a small app with no nested pages, guards or shared loading, the
built-in router is enough. [Why ModRouter](docs/why-modrouter.md) compares the two in full, with the costs.

**New here?** Try the **[sample CRM](https://modrouter.github.io/blazor-modrouter/crm/)**, a guided tour of the router you can click through (there is also an [iPhone version](https://modrouter.github.io/blazor-modrouter/crm-mobile/)), then
follow them in code in the [guided lessons](docs/lessons.md). Start with [Getting started](docs/getting-started.md) to put ModRouter in an app,
read [Concepts](docs/concepts.md) for the picture, or see [Why ModRouter](docs/why-modrouter.md) for how it differs from the built-in router.

## Install and register

Install one package per project, chosen by where the project runs, and register the router in `Program.cs`. ModRouter is a preview, so ask for the
pre-release:

| Your project | Install |
|---|---|
| Blazor WebAssembly app, or the `.Client` project of a Blazor Web App | [`ModRouter`](https://www.nuget.org/packages/ModRouter): `dotnet add package ModRouter --prerelease` |
| The server project of a Blazor Web App (Server, WebAssembly or Auto rendering, with or without prerendering) | [`ModRouter.Server`](https://www.nuget.org/packages/ModRouter.Server): `dotnet add package ModRouter.Server --prerelease` (includes `ModRouter`) |

Or pin the version in the project file: `<PackageReference Include="ModRouter" Version="0.1.0-preview.11" />`. See [Hosting](docs/hosting.md#which-package) for why the
server project has its own package. To build from source instead, clone the repository and reference `ModRouter/ModRouter.csproj`.

```csharp
// Program.cs
builder.Services.AddModRouter(routes => routes
    .Route("/", typeof(Home), name: "home")
    .Route("/customers", typeof(CustomersPage), name: "customers", children: customers => customers
        .Index(typeof(CustomerList), name: "customer-list")
        .Route("{id:int}", typeof(CustomerDetails), name: "customer-details")));
```

## Quick start

```razor
@* App.razor: replaces <Router> *@
<ModRouter DefaultLayout="typeof(MainLayout)">
    <NotFound><p>Not found.</p></NotFound>
</ModRouter>
```

- A route component places `<ModRouterOutlet />` where its child route renders.
- Navigate with `INavigationService` (`NavigateTo`, `NavigateToRoute("customer-details", new { id = 42 })`, `GetRouteUrl`), or with plain links and `NavigationManager`. All of them pass through the same pipeline.
- Routes can also come from `@page` components (`AddPages`, with the `Route*` attributes) or from markup (`<ModRouter><Routes>`).
- To keep an app that already uses the built-in `Router`, swap its tag for the compatibility `Router`.

## Documentation

The full documentation, with a searchable API reference, is at **[https://modrouter.github.io/blazor-modrouter/](https://modrouter.github.io/blazor-modrouter/)**. The pages below are the same guide.

### Learn

| Page | What it covers |
|---|---|
| [Getting started](docs/getting-started.md) | Put ModRouter in a new Blazor WebAssembly app, with a nested page and a named link, in about ten minutes |
| [Concepts](docs/concepts.md) | What a route is, how an address becomes a page and what happens during a navigation, with diagrams |
| [Why ModRouter](docs/why-modrouter.md) | What it adds to the built-in `Router`, what it costs, and when to keep the built-in one |
| [Guided lessons](docs/lessons.md) | Ten lessons that follow the sample CRM, from a route table to the route log, each with the code and an exercise |
| [Samples](docs/samples.md) | Which sample app shows what, and how to run it |
| [Glossary](docs/glossary.md) | The words ModRouter uses, in plain language |

### Reference

| Page | What it covers |
|---|---|
| [Routing](docs/routing.md) | Templates, constraints, precedence, the compiled table, matching, URL generation, `Explain` and how the router renders a chain |
| [Navigation](docs/navigation.md) | Guards, loaders (and when to use one instead of loading in the page), redirects and error states; route links, breadcrumbs, the document title, focus, scroll and announcements |
| [Live transitions](docs/transitions.md) | Pages that move as in a phone app: presets, springs, swipe-back, interruption and what they cost |
| [Organizing routes](docs/organizing-routes.md) | Best practices for a large app: routes on the pages, a small fluent map per feature area for the structure, naming, and testing the table |
| [Route sources](docs/route-sources.md) | `@page` discovery and the `Route*` attributes, the `<Routes>` markup facade, the route table holder, canonical templates and trimming |
| [Typed routes](docs/typed-routes.md) | The source generator that turns `[Route]` and `[RouteName]` into route-name constants and typed `Get...Url` and `NavigateTo...Async` helpers |
| [Authorization](docs/authorization.md) | `[Authorize]` and `[AllowAnonymous]` as a route guard, re-checked when the user signs in or out |
| [Compatibility](docs/compatibility.md) | Using the built-in `Router`, `RouteView` and `AuthorizeRouteView` shapes, and the compatibility matrix with the test behind every row |
| [Migrating a page that parses its own sub-URL](docs/migrating-segment-parsing-pages.md) | Hosting a legacy segment-parsing tree behind a catch-all, closing and refreshing it with `NavigateToParentAsync` and `RevalidateAsync`, then splitting it into routes |
| [Hosting](docs/hosting.md) | Render modes, prerendering, the HTTP status of a server-rendered page, carrying loader data to the interactive pass, the endpoint requirement |
| [Observability](docs/observability.md) | Log events, tracing, the navigation history and the outlet warning |
| [DevTools](docs/devtools.md) | The development-only route inspector (the compiled tree, Explain, the history) and the Markdown, Mermaid and JSON export of the route table |
| [Styling](docs/styling.md) | The optional default stylesheet, its CSS variables and the class hooks of the components |
| [Configuration](docs/configuration.md) | `ModRouterOptions`, the options `AddModRouter` takes (the router reads no `appsettings` keys) |
| [Development](docs/development.md) | Running the tests, the browser checks and the benchmarks |
| [Performance](docs/performance.md) | What matching, generation, `Explain` and compilation cost, measured over 10 to 10,000 routes |
| [Versioning](docs/versioning.md) | Semantic versioning, what counts as public API, deprecation, supported frameworks and how a release is cut |
| [Known limitations](docs/known-limitations.md) | Behavior that can surprise you, known gaps, each marked accepted or open, and the public API surface |

## Requirements

- .NET 8, 9, 10 or 11: `ModRouter` and `ModRouter.Server` target all four (`net8.0;net9.0;net10.0;net11.0`) and the test suite runs on each.
  - On .NET 8 a failed navigation's exception is recorded as an `exception` event on its activity rather than with `Activity.AddException`.
  - `[ExcludeFromInteractiveRouting]` is only honored from .NET 9 (the attribute does not exist before).
- Blazor WebAssembly is the main target. A Blazor Web App (interactive Server, WebAssembly or Auto, with or without prerendering) works too, see [Hosting](docs/hosting.md). Blazor Hybrid is not handled.
- Nothing else: `RouteLink` and `RouteBreadcrumb` are plain markup.
- Trimming: the default WebAssembly publish needs nothing, but an assembly that opts into trimming and holds pages found only by
  reflection must be rooted in the app project (see [Trimming](docs/route-sources.md#trimming)).

## Status

Preview (`0.1.0-preview.11`). The core engine, the navigation pipeline and root components, guards, loaders and redirects, links,
breadcrumbs, title, focus and scroll, route sources, authorization, the compatibility layer and observability are built. What is still
open, and what was decided not to change, is on the [known limitations](docs/known-limitations.md) page.

## Develop

```bash
dotnet test ModRouter.Test
dotnet run --project ModRouter.BrowserTests --urls http://localhost:5199
dotnet run -c Release --project ModRouter.Benchmarks -- --filter "*MatchBenchmarks*" --job short
```

The suite, the browser checks and the benchmarks are described in [Development](docs/development.md); the figures are on
the [performance](docs/performance.md) page.

## Author

Paul Van Gundy

## License

Apache-2.0, see [LICENSE](https://github.com/modrouter/blazor-modrouter/blob/main/LICENSE).
