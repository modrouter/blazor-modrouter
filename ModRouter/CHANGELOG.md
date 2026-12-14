# Changelog

All notable changes to ModRouter and ModRouter.Server (named ModRouter.AspNetCore up to 0.1.0-preview.2). The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the
versions follow [Semantic Versioning](https://semver.org); see [Versioning](docs/versioning.md) for what counts as a breaking change.

## 0.1.0-preview.13

Security fixes. Upgrade if users sign out or switch accounts without a page reload.

### Fixed

- **Page state after a sign-out or user switch.** A route or named slot component with no loader that was not kept alive
  stayed on screen with its state, for example data it had loaded in `OnInitializedAsync`, when the signed-in user
  changed without a page reload.
- **Pages recreated on back and forward after a user change.** Once the user had changed, a back, forward or reloaded
  navigation could be taken for another user's, which recreated kept and reused pages and ran their loaders again.
- **A navigation that overlaps a user change.** It could show data loaded for the previous user until the reload that
  followed. It now discards what it loaded and runs again for the new user.
- **Revalidation during a sign-in or sign-out.** `RevalidateAsync` could run loaders and show their data before the
  authorization guards had been checked for the new user.
- **CrmMobile sample: open redirect.** A `returnUrl` such as `/https://example.com` left the app after sign-in.

### Changed

- Every change of principal now reloads the current URL and creates new route and slot components, also on a page with
  nothing to load. Input typed into the page before an in-app sign-in or sign-out is gone. Layouts keep their instance.
- `RevalidateAsync` returns `Cancelled` while a sign-in or sign-out is being processed, and guards and custom stages can
  run twice for a navigation during which the user changed.

## 0.1.0-preview.12

Security fixes. Upgrade if users sign out or switch accounts without a page reload, or if a parameter or catch-all route can
match a URL under `/authentication/`.

### Fixed

- **Another user's data after a sign-out or user switch.** A change of principal now empties the loader cache, reloads the
  loaders of the page on screen, and removes the pages kept by `KeepAlive` or for swipe-back.
- **Guards skipped under `/authentication/`.** Only a route whose own template lies below an `UnmanagedPaths` entry is exempt
  from guards and loaders. A route such as `/{tenant}/admin` or `/{*slug}` that matches such a URL runs them.
- **Vulnerable dependency.** On `net10.0` the package now asks for `Microsoft.AspNetCore.Components` 10.0.16, past the
  advisory against `Microsoft.Extensions.Validation` 10.0.10 ([GHSA-rqwp-67g9-2w53](https://github.com/advisories/GHSA-rqwp-67g9-2w53)).

### Changed

- **Exception text is no longer shown to users.** `RouteError.Message` and the default error views of `ModDeferred` and
  `ModStream` hold a generic message. The exception is still in `RouteError.Exception`, in the `Error` fragments and in the log.

## 0.1.0-preview.11

A documentation release: the library code is the same as in 0.1.0-preview.10, so there is nothing to change in an app.

### Added

- **[CRM for iPhone](https://modrouter.github.io/blazor-modrouter/crm-mobile/)**, a sample that looks and behaves like a native
  iPhone app, built on live transitions: a stack per tab, swipe-back and sheets. The package README and the docs link to it.

## 0.1.0-preview.10

Live page transitions with swipe-back. No API breaks, and nothing changes for an app that does not turn them on.

### Added

- **[Live transitions](docs/transitions.md)** (`ModRouterOptions.Transitions`, off by default). The old and the new page are both
  mounted and move together, a transition can be turned around while it runs, and the visitor can swipe back. Presets `ios`,
  `slide`, `fade`, `slide-up` and `scale-fade`, your own through `registerTransition`, a curve or a spring, and reduced-motion
  support. `ModNavigationOptions.Transition` and `TransitionDirection` choose for one navigation, and `ModRouterOutlet` takes
  `Transition` and `EnableSwipeBack`. A new static asset, `mod-router-transitions.js`, and new `--mr-*` variables in
  `mod-router.css`.

### Deprecated

- **.NET 8 and .NET 9** reached end of support in November 2026. This release still targets and tests `net8.0` and `net9.0`; they
  will be dropped in a later minor version.

## 0.1.0-preview.9

Per-route page transitions, and a fix so that view transitions show the old page on WebAssembly. No API breaks.

### Added

- **Per-route page transitions.** `.Transition(name)`, `[RouteTransition(name)]` or `ModRouteEntry Transition` name a route's view
  transition, `ViewTransitions.Name` sets the default, and Back plays the name of the page left in reverse. `mod-router.css` ships
  `fade`, `slide` and `lift`, which animate the element with `mod-page-transition`; `<html>` carries `data-mod-transition` and
  `data-mod-direction` for your own effects. A name declared twice, blank or on a redirect is `RT0030`.

### Fixed

- **View transitions on WebAssembly.** The new page rendered before the browser had its picture of the old one, so a transition
  animated the new page to itself. The router now renders only after the picture is taken.

## 0.1.0-preview.8

A trickle mode for `ModNavigationIndicator`, a deferred-and-streams demo in the CRM and a rewrite of the docs into shorter sections. No API breaks.

### Added

- **`ModNavigationIndicator Trickle`.** Draws the default bar as a trickle: it creeps towards 80% while the navigation runs, runs to the end when the page commits and then fades,
  instead of sweeping until the navigation stops. The percentage is cosmetic. A navigation that ends inside `Delay` still never shows it, and a navigation that starts
  while the bar finishes restarts it at once. New classes `mod-navigation-progress-trickle`, `-run`, `-done`, `-fade` and `mod-navigation-progress-fill`.
- **`--mod-progress-position`** (`fixed` by default; `absolute` keeps the bar inside a positioned container) and **`--mod-progress-trickle-duration`** (`5s`).
- **A deferred-and-streams demo in the CRM.** The dashboard loader returns the page at once, defers three figures (one fails and retries on its own) and streams a live feed; guide chapter 9 and [lesson 9, Deferred values and streams](docs/lessons/09-deferred-and-streams.md) walk through it. The route log lesson is now lesson 10.

### Changed

- **Documentation.** Long paragraphs on the reference pages, the README, concepts and lesson 7 are split into short subsections, lists and numbered steps. Headings, anchors and facts are unchanged.

## 0.1.0-preview.7

Scoped revalidation, parent navigation, level and data-cause APIs, a denied layout and an object query argument. One signature change: an application type that
implements `INavigationService` itself must add the two new members (see Changed).

### Added

- **`INavigationService.RevalidateAsync(routeName)`.** Reruns only the loaders of the levels on screen with that route name; every other level keeps the same
  `ModRouteData` instance, whatever its reload policy, so a list can refresh without reloading (and rebinding) the open child. Also applies to the router's own
  background refresh of stale cached data, which now reruns only the stale levels. See [Navigation](docs/navigation.md#caching-loader-data-revalidating-and-preloading).
- **`INavigationService.NavigateToParentAsync(preserveQuery = true)`.** Goes up one level of the current chain (skipping index and group levels that share the
  path) and keeps the current query, so closing a child returns to the filtered list with no ancestor values.
- **`RouteLevel`**, cascaded to every route component: `Depth`, `IsLeaf`, `Route` and `Parent`. A pane acts only when it is the deepest page on screen without
  naming its route.
- **`ModRouteData.Parameters`, `Query` and `Cause`.** The route values and query the data was loaded for, and why the loader ran (`RouteDataCause.Navigation`,
  `Revalidation` or `Background`).
- **`ModRouter.DeniedLayout`.** The layout used when a guard denies the root level of the page, so the denied content renders without the application shell, with
  no redirect.
- **A migration page** for component trees that parse their own sub-URL: [Migrating a page that parses its own sub-URL](docs/migrating-segment-parsing-pages.md).
- **`RouteBindingValidator`.** `Validate` (the startup binding errors) and `FindUnbound` (a route parameter that nearly matches an unfed `[Parameter]`, such as
  `{CustomerId}` against `Id`) for a unit test of the route table.

### Changed

- **A reload or revalidation now updates the document title** when the refreshed data changed it (a title factory reading data that was just saved). It still moves no focus, scrolls nothing and announces nothing, and a refresh that leaves the title unchanged makes no browser call.
- **The `query` argument** of `NavigateToRoute`, `NavigateToRouteAsync`, `GetRouteUrl`, `TryGetRouteUrl` and the generated typed helpers is an `object?`: an
  anonymous object (`new { inactive = true }`) or a dictionary, like the route values. A null value omits the key. A call that passes a dictionary compiles as before;
  an application type that implements `INavigationService` itself must follow the new signatures and add `RevalidateAsync(string, CancellationToken)` and
  `NavigateToParentAsync`.
- **RT0006's message** says why a value cannot follow an optional parameter and suggests literal child routes.

## 0.1.0-preview.6

Fixes a sign-in callback page (`Microsoft.Authentication.WebAssembly.Msal` redirect flow) that reloaded in the middle of the token exchange
under a mounted `<ModRouter>`. One behavior change: routes under `/authentication/` no longer run guards or loaders unless the app clears
`UnmanagedPaths`.

### Added

- **`ModRouterOptions.UnmanagedPaths`.** Base-relative paths the router leaves alone (case-insensitive, whole segments). A URL on or below one is matched
  and rendered through normalize, recognize and bind only, with no guards, loaders, redirects, leave guards or custom stages, and the router holds no
  location-changing handler while it is on screen. Blazor reverts a history rewrite it did not start with `history.go(-delta)` whenever any such handler is
  registered, which reloads a freshly loaded callback page that clears its own `#code=...` fragment. See
  [Authorization](docs/authorization.md#sign-in-callback-pages-msal-and-other-oidc-libraries).

### Changed

- **`/authentication/` is unmanaged by default.** The standard MSAL route needs no configuration. A route an app already has under that prefix loses its
  guards and loaders until it clears the list (`options.UnmanagedPaths.Clear()`). The first navigation away from an unmanaged page is prepared after the
  platform has moved, so a guard that cancels it cannot keep the old page; a guard redirect still works.

### Fixed

- **A redirect sign-in no longer reloads its callback page** under `<ModRouter>`, which lost the sign-in response and left the user signed out.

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
