# Changelog

All notable changes to ModRouter and ModRouter.Server (named ModRouter.AspNetCore up to 0.1.0-preview.2). The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the
versions follow [Semantic Versioning](https://semver.org); see [Versioning](docs/versioning.md) for what counts as a breaking change.

## Unreleased

## 0.1.0-preview.5

Adds `ModRouter.DevTools`, a development-only package with an in-app route inspector and a text export of the route table. No changes to
`ModRouter` or `ModRouter.Server` beyond the version.

### Added

- **`ModRouter.DevTools`, a development-only package.** `<ModRouteInspector />`, a launcher that opens a drawer over the page, shows the compiled route table as a tree (with where each route
  was declared and the route on screen highlighted), explains how any address matches, and lists the recent navigations; it renders only after
  `AddModRouterDevTools()`. `RouteTableExport` turns the table into Markdown, Mermaid or JSON for snapshot tests and diagrams. See [DevTools](docs/devtools.md).

## 0.1.0-preview.4

Keeps redirects inside the application and adds an optional default stylesheet. One breaking change: a guard or stage that
redirects to another site with `Redirect(url)` must now use `RedirectExternal(url)`.

### Added

- **An optional default stylesheet.** `_content/ModRouter/mod-router.css` styles the progress bar, breadcrumb, route links and the default
  error message through `--mod-*` CSS variables, with single-class selectors so any class rule of the app linked after it wins. The components carry stable class
  hooks (`mod-breadcrumb*`, `mod-route-link`, `mod-route-error`, `mod-navigation-progress`; `RouteBreadcrumb.CssClass` and `RouteLink.CssClass`
  name the root classes). `ModNavigationIndicator` without content now renders a progress bar, named by its new `Label` parameter. See
  [Styling](docs/styling.md).

### Changed

- **Redirects stay in the application (breaking).** `Redirect(url)` on `RouteGuardResult`, `RouteLeaveResult` and `StageResult` now fails the
  navigation when the target is outside the application base, and the page stays, so a `returnUrl` from the query cannot become an open
  redirect. Use the new `RedirectExternal(url)` to leave the application on purpose (an external sign-in page). A redirect now hands the platform
  the absolute URL the router checked instead of the raw target, so a string a browser parses differently (`/\host`) cannot leave the application.

## 0.1.0-preview.3

Renames the server package.

### Changed

- **`ModRouter.AspNetCore` is now `ModRouter.Server`**, the one package to install in the server project of a Blazor Web App (it includes `ModRouter`).
  Replace the package reference; the API (`AddModRouterHttpStatus`) is unchanged. The old id stays on nuget.org at its last version. A WebAssembly app and the
  `.Client` project of a Web App still install `ModRouter` alone. The install tables in the READMEs and the hosting page now say which to choose.

## 0.1.0-preview.2

Adds .NET 11.

### Added

- **.NET 11.** `ModRouter` and `ModRouter.AspNetCore` also target `net11.0`, and the test suite runs on it.

## 0.1.0-preview.1

The first packaged preview. Until 1.0.0 a minor version may break the public API.

### Added

- **Routing core.** A compiled, precedence-based route table (literals, constrained and plain parameters, optional parameters, catch-alls, aliases, canonical
  aliases), nested routes with index routes, named routes with reverse URL generation, `Explain`, and startup errors with stable `RT####` codes for an invalid or
  ambiguous table. The core has no Blazor dependency.
- **Router.** `ModRouter` and `ModRouterOutlet` with layouts, loading, not-found and error content, a navigation indicator, `RouteLink`, `RouteBreadcrumb`,
  `ModDeferred` and `ModStream`, and a compatibility layer (a drop-in `Router`, `RouteView` and `AuthorizeRouteView`).
- **Navigation pipeline.** Route guards, loaders (critical, deferred and streamed data), redirects, error states, `[Authorize]` and `[AllowAnonymous]` as a guard
  that re-checks on sign-in and sign-out, route-declared leave guards, a component-level navigation lock, awaitable navigation results
  (`NavigateToAsync`, `NavigateToRouteAsync`) and history state.
- **Loader cache.** `CacheFor` with stale-while-revalidate, `RevalidateAsync`, `PreloadAsync`, `ClearLoaderCache` and `Preload` on the route links.
- **Layout.** Pathless groups (`Group`), named outlets filled by route slots (`Slot`, `[RouteSlot]`), keep-alive pages (`KeepAlive`, `[RouteKeepAlive]`,
  `IKeepAliveRoute`) and optional view transitions between pages.
- **Browser effects.** The document title, a screen-reader announcement, focus, scroll to the top or a fragment and scroll restoration on back and forward.
- **Route sources.** Fluent maps, `@page` discovery with the `Route*` attributes, and `<Routes>` markup entries.
- **Hosting.** Blazor WebAssembly, and Blazor Web App with interactive Server, WebAssembly or Auto rendering, with or without prerendering; the HTTP status of a
  server-rendered page (`ModRouter.AspNetCore`) and loader data carried across the prerender (`PersistLoaderData`).
- **Typed routes.** A source generator, shipped inside the package, that turns `[Route]` and `[RouteName]` into `RouteNames` constants and typed
  `Get...Url` and `NavigateTo...Async` helpers (`MRG001`, `MRG002`). The attributes can be written in C# or as `@page` and
  `@attribute [RouteName("...")]` in a `.razor` file; the generator reads the directives from the markup, because it cannot see the attributes Razor's own
  generator produces from them.
- **Observability.** Log events, `ActivitySource` tracing, a navigation history and the outlet warning.
- **Targets.** `net8.0`, `net9.0` and `net10.0`.
