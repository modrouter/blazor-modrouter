# Switching from the built-in Router

## What it shows

One small bookshop, twice. [`Before`](Before) is an ordinary Blazor WebAssembly app: `@page` components, `[Authorize]`,
`AuthorizeRouteView`, `FocusOnNavigate` and a not-found page on the built-in `Router`. [`After`](After) is the same app on
ModRouter's compatibility layer. Every page is the same file in both, and the lines below are all that differs, apart from
the project's name and port.

### App.razor

Four tag names, written in full. A plain `<Router>` would keep meaning the built-in one.

```diff
-    <Router AppAssembly="@typeof(App).Assembly" NotFoundPage="typeof(NotFoundPage)">
+    <ModRouter.Compatibility.Router AppAssembly="@typeof(App).Assembly" NotFoundPage="typeof(NotFoundPage)">
-            <AuthorizeRouteView RouteData="@routeData" DefaultLayout="@typeof(MainLayout)">
+            <ModRouter.Compatibility.AuthorizeRouteView RouteData="@routeData" DefaultLayout="@typeof(MainLayout)">
-            </AuthorizeRouteView>
+            </ModRouter.Compatibility.AuthorizeRouteView>
-    </Router>
+    </ModRouter.Compatibility.Router>
```

### The project file

```diff
+		<!-- In your own app this is a package: dotnet add package ModRouter (with its prerelease switch) -->
+		<ProjectReference Include="..\..\..\..\ModRouter\ModRouter.csproj" />
```

### Program.cs

The switch is `using ModRouter;` and `AddModRouter()`. The rest adds the route inspector these samples show in
development; your app does not need it.

```diff
+using ModRouter;
+using ModRouter.DevTools;

+// The switch: ModRouter's services. The compatibility router finds the pages itself.
+builder.Services.AddModRouter();

+// Not part of a switch: the samples' route inspector, for development only.
+if (builder.HostEnvironment.IsDevelopment())
+{
+    builder.Services.AddModRouterDevTools();
+}
```

### index.html

Optional, and no part of the switch: the default styles of ModRouter's components. The frame these samples share shows a
navigation indicator, a bar while a navigation takes a while; your app has none unless it adds `<ModNavigationIndicator />`.

```diff
+    <link rel="stylesheet" href="_content/ModRouter/mod-router.css" />
```

### What behaves differently

- `[Authorize]` is decided before the page changes, not while it renders, so `Authorizing` content is never shown.
- Following a link to an address no page has shows the not-found page without reloading the app. The built-in `Router`
  loads such an address from the server instead. So a link to something on the same site that is not a page of the app, such
  as a download from an API or a server-rendered page, now needs `target="_top"`, or `download` for a file.
- On that not-found page the title is ModRouter's, "Not found" unless you set `Title.NotFound` in `AddModRouter`'s options.
  It replaces the page's own `<PageTitle>`.
- ModRouter moves focus itself, to the first `h1` after a new navigation, with or without `FocusOnNavigate`. If yours uses
  another selector, give `Focus.Selector` the same one, or set `Focus.Enabled` to false.
- `NavigationManager.NotFound()` does nothing: the router does not listen for it. Have the page say so itself, as
  `BookPage` does for a book that does not exist.
- The `NotAuthorized` content sits in a wrapper `div` with `display: contents`, which a CSS child selector would notice.

The [compatibility matrix](../../../ModRouter/docs/compatibility.md#compatibility-matrix) lists the rest.

## Run it

From the repository root, either or both:

```bash
dotnet run --project samples/Features/Migration/Before
```

```bash
dotnet run --project samples/Features/Migration/After
```

`Before` listens on http://localhost:5309 and `After` on http://localhost:5310. In your own app, add the package instead
of the project reference: `dotnet add package ModRouter --prerelease`.

The line at the bottom of each page says which router you are looking at. `Before` has the ModRouter assemblies on disk
only because the frame all samples share references them; its own code uses none.

## Read these files first

- [`Before/App.razor`](Before/App.razor): the app as it starts
- [`After/App.razor`](After/App.razor): the four renamed tags
- [`After/Program.cs`](After/Program.cs): the registration

## Docs

[Compatibility](../../../ModRouter/docs/compatibility.md), [Authorization](../../../ModRouter/docs/authorization.md).
