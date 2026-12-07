# DevTools

The development-only route inspector and the text export of the route table, in the `ModRouter.DevTools` package. Back to the [README](../README.md).

## DevTools

The route table an app ends up with is assembled at startup from several places: the fluent map, `@page` discovery with `[RouteParent]`, `<Routes>` markup. `ModRouter.DevTools` shows the table the router actually compiled, inside the running app, and turns it into text for tests and docs. It is a separate package so that nothing of it has to reach production.

```bash
dotnet add package ModRouter.DevTools --prerelease
```

Install it in the project that calls `AddModRouter` (the WebAssembly app, or the `.Client` project of a Web App, or the server project for Server rendering). It brings `ModRouter` with it.

### The route inspector

Opt in at startup, only in development. Without this call the inspector renders nothing, so a page that forgets to check the environment still shows nothing in production:

```csharp
// Blazor WebAssembly (Program.cs of the app or of the .Client project)
if (builder.HostEnvironment.IsDevelopment())
{
    builder.Services.AddModRouterDevTools();
}

// Server rendering (Program.cs of the server project)
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddModRouterDevTools();
}
```

A Blazor Web App that prerenders a WebAssembly or Auto page registers it in both projects, like `AddModRouter` itself. The prerendered pass runs on the server and the interactive pass in the browser, so a panel opted in on one side only is empty on the other.

Then place the component once, in the layout (or in `App.razor`):

```razor
@using ModRouter.DevTools

<ModRouteInspector />
```

It stays out of the way:

- A small, half-transparent launcher sits in the bottom-right corner of the window.
- Clicking it slides a panel in from the right, docked like the browser's own devtools.
- The panel is fixed to the window with no backdrop, so it covers part of the page without changing its layout and the page stays usable beside it.
- Escape or the close button closes it. Focus moves into the drawer and back to the launcher.
- `Open="true"` starts it open.

The drawer has three tabs:

- **Routes:** the compiled table as a tree, in declaration order.
  - Each route shows its full template, name and component, and badges for index, group, guards, leave guards, loader and redirect rules.
  - Under each route is the place it was declared (`fluent: AppRoutes.cs:12`, `page: App.Pages.Customers (App)`, `markup: ...`).
  - The levels of the page on screen are highlighted and follow every navigation.
  - Click a route to go there. A route with parameters is a link only on the branch of the page on screen, because its values come from that page (on `/customers/42`, `/customers/{id:int}/orders` uses 42). Elsewhere it stays plain text.
- **Explain:** an address box (without the base path), filled with the page on screen.
  - It lists every candidate route with its verdict (`Matched`, `LostOnPrecedence`, `SegmentMismatch`, `ConstraintFailed`), the per-segment reasons and the route that won, from `CompiledRouteTable.Explain`.
  - The query and the fragment are ignored, as in matching.
- **History:** the recent navigations, newest first. Click one to go back to its address.
  - Each shows its trigger, outcome, duration and the time of each stage, from `RouterDiagnostics`.
  - It needs the history turned on: `AddModRouter(routes, options => options.Diagnostics.HistorySize = 50)`. See [Observability](observability.md).

### Styling the panel

- The panel's styles are scoped to it (Blazor CSS isolation) and keep their own colors, light and dark, so they do not clash with the app's.
- They arrive through the app's CSS-isolation bundle, `<link href="{YourApp}.styles.css" rel="stylesheet" />`. The Blazor project templates already put it in `index.html` or `App.razor`. Without that link the panel works but looks unstyled.
- `Tab` picks the tab shown first. `Class` adds classes to the drawer.
- The browser-test app (`ModRouter.BrowserTests`) shows the launcher on every page when run with `dotnet run`.

### Exporting the route table

`RouteTableExport` turns a compiled table into text:

| Method | Output |
|---|---|
| `ToMarkdown(table)` | one bullet per route, indented by depth: full template, component, name, title, flags, aliases, guards, loader, redirect target |
| `ToMermaid(table)` | a `flowchart TD` with a node per route (its full template and name) and an edge from each route to each child, for a diagram in the docs |
| `ToJson(table)` | the tree of `RouteNode`s as indented camel-case JSON, for tools |

The output follows declaration order and uses `\n` line ends on every platform, so it is stable across machines. It leaves out where each route was declared: file and line numbers would change the snapshot whenever an unrelated line moved. `RouteTree.From(table)` returns the same tree as objects (`RouteNode`), for a check of your own.

A snapshot test makes every change to the URL space show up as a diff in code review:

```csharp
[Test]
public void The_route_table_matches_the_checked_in_snapshot()
{
    var map = RouteMap.Create();
    AppRoutes.Map(map);                                   // the same map Program.cs passes to AddModRouter
    var table = RouteCompiler.Compile(map.Build());

    var actual = RouteTableExport.ToMarkdown(table);
    var expected = File.ReadAllText("routes.md").ReplaceLineEndings("\n");

    Assert.That(actual, Is.EqualTo(expected), "the routes changed: update routes.md if that was intended");
}
```

Routes that another `ModRouter` or the compatibility `Router` adds later (markup compiled at the first navigation, pages the compatibility layer discovers then) are not in a table compiled in a test; the inspector, which reads the table the running router serves, shows them.
