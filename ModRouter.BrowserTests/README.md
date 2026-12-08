# ModRouter.BrowserTests

The browser-test app for ModRouter: a standalone Blazor WebAssembly app that the checks in `tools/` drive. It is not a
sample to learn from; for those see the [samples](../samples/README.md). The router's documentation starts at the
[router README](../ModRouter/README.md), and how these checks fit the development workflow is in
[Development](../ModRouter/docs/development.md).
`ModRouter.BrowserTests.Extra` is a small class library beside it whose two pages are referenced by nothing
and found by reflection alone (see "Route sources" and "Trimming check").

## What is in the app

- Root `ModRouter` with a default layout and `NotFound` content (inside the layout).
- Nested routes with an index route: `/` Home, `/customers` (list), `/customers/{id:int}` (details),
  `/customers/{id:int}/orders/{orderId:guid}` (order), a second section `/vendors` (list) and `/vendors/{id:int}`
  (details) whose parent also hosts an outlet, plus `/query?tab=..&q=..&nums=..` (Blazor's built-in
  `[SupplyParameterFromQuery]`, which works under the router unchanged).
- Retention: each page prints `instance #N, parameters set Mx`. Moving between children never recreates the parent
  and updating `/customers/42` to `/customers/43` updates the same child instance in place.
- `INavigationService`: `NavigateTo`, `NavigateToRoute` by name (including ambient values) and `GetRouteUrl`.
- A state panel with the committed `RouteState` (path, query, trigger, failure, leaf, title, error, failed level, how
  many redirects led here).

Guards, loaders and redirects (the buttons under the second nav row of the layout switch the fake session between signed
out, user and admin):

- **Guard redirect:** `/account` is guarded by `SignedInGuard`; signed out, it redirects to `/login?returnUrl=...`, and
  signing in continues to the original page. Back from the login page returns to where the user came from.
- **Not authorized in place:** `/account/admin` is guarded by `AdminOnlyGuard`; a plain user gets the not-authorized
  content inside the (never remounted) account page, with a "Check again" button that runs the guard again.
- **Slow loader, streamed:** `/slow/{id}` keeps the old page for 1.2 s (the navigation indicator appears after 150 ms),
  then renders with its critical data; the orders arrive 1.5 s later (`ModDeferred`) and a feed streams in item by item
  (`ModStream`).
- **Loader failure and retry:** `/flaky/{id}` fails the first time per id; the error view renders inside the parent with
  a Retry button.
- **Redirect rule and aliases:** `/old/customers/{id}` forwards to the customer route; `/suppliers/...` is a canonical
  alias of `/vendors/...`.
- **Redirect loop and canceled guard:** `/loop-a` and `/loop-b` redirect to each other (a router-level error);
  `/blocked` always cancels, so the page and URL stay.

What happens around a navigation (the third nav row of the layout uses `RouteLink`; the breadcrumb and a search box sit
below it):

- **Title and announcement:** every navigation sets `document.title` through `"{0} - Router sample"` (the state panel shows
  it) and a hidden live region announces it; back/forward set the title only.
- **Focus:** a link navigation moves focus to the first `h1`/`h2` in the content (`Focus.Selector = "#body h1, #body h2"`);
  `/late` renders its heading after 500 ms and focus waits for it; focus is never taken from the search box; the redirect-loop
  error content (a `role="alert"` element) takes focus when no heading matches. `MainLayout` carries a permanent
  `role="alert"` notice (`#layout-alert`), and `/no-heading` has no heading: the router never moves focus to the notice, only to its own
  error content, which it wraps in a `display: contents` error host.
- **Scroll:** `/long/1` and `/long/2` are tall pages: a new navigation starts at the top, back and forward restore each
  entry's own position. `/anchors#target` scrolls to a target that renders 400 ms after the navigation. Opening the app with
  `?scroller=1` puts the content in a scrolling container and tells the router to manage that container instead of the window.
- **Route links and breadcrumb:** `aria-current="page"` on the link to the current page, `"true"` on a link to an ancestor, an
  exact `Href` link that is not current on a child page; the breadcrumb `Home › Customers › Customer 42` has real anchors and
  no link on the last crumb (vendors show `.Breadcrumb(...)` labels).

## Route sources

The route source is chosen by the page URL before the host is built (`?mode=...`, read like `?scroller=1` through a tiny
function in `index.html`); everything else (layout, links, state panel) is the same in every mode:

| URL | Routes come from |
|---|---|
| `/` (default) | the fluent map in `Program.cs` |
| `/?mode=pages` | `@page` and the `Route*` attributes on every page of the app (`[RouteName]`, `[RouteTitle]`, `[RouteParent]` + `[RouteIndex]` for the customers, vendors, account and flaky trees, `[RouteBreadcrumb]`, `[RouteCanonicalAlias]` with a second `@page "/suppliers"`, `@attribute [RouteGuard<SignedInGuard>]` and `[RouteGuard(typeof(AdminOnlyGuard))]`, `[RouteLoader<SlowCustomerLoader>]` and `[RouteLoader(typeof(FlakyLoader))]`), discovered with `routes.AddPages(typeof(Program).Assembly).AddPages(typeof(ExtraMarker).Assembly)`; only the redirect rule and the three guard routes that reuse the home component stay fluent. `/extra` and `/extra/{Id:int}` come from the Extra library, `/trim-probe` is an app page nothing references. |
| `/?mode=markup` | `AppMarkup.razor`: the customers tree (with `TitleFunc`), long, late, anchors, no-heading and about are `<ModRouteEntry>`s inside `<ModRouter><Routes>`; home, vendors, query and the guard and loader routes stay in `Program.cs`. Two buttons break the static-content rule on purpose: one renders a new entry after the freeze (an unhandled render exception in the console, the app goes on), one changes a registered entry's `Path` (ignored). The redirect rule is left out: its target is a markup route, which the startup compile cannot see. |
| `/?mode=markup-dup` | the same markup with the about entry named `home`, a duplicate of the startup route: the router renders the compile error (RT0010) through its `Error` fragment as `ConfigurationFailed`, bare, instead of an endless Loading. |
| `/?mode=compat` | `AppCompat.razor`: the `App.razor` of a typical site over the compatibility layer, with the fully-qualified tags `<ModRouter.Compatibility.Router>` and `<...AuthorizeRouteView>`, `CascadingAuthenticationState`, a `NotAuthorized` fragment that renders `RedirectToLogin` for an anonymous user, `NotFound` in its own `LayoutView`, and an `OnNavigate` that adds the Extra assembly (the "lazy" assembly of the sites). The pages are discovered by the Router itself; only the three guard routes that reuse the home component stay fluent (no redirect rule: its target would be a discovered page, RT0017). `Pages/Compat` shows the pattern: `_Imports.razor` stamps `[Authorize]` on every page there, `/reports` adds `[Authorize(Roles = "admin")]`, `/profile` has only the folder's attribute, `/notice` opts out with `[AllowAnonymous]`. The fake session doubles as the `AuthenticationStateProvider` (`SampleAuthenticationStateProvider`, registered with `AddAuthorizationCore` in every mode), so the session buttons sign in and out for the router's guard and its re-check too. `?slownav=1` makes `OnNavigateAsync` take 1.5 s. |

`index.html` also records the painted milestones (Loading, Navigating, layout, page, not-found, error) in `window.__domLog` so the
checks can prove that a deep link never shows not-found and that only a slow first navigation shows the bare Loading or Navigating.

## Run it

Open `ModRouter.BrowserTests.slnx` in Visual Studio (the app, the Extra library, the router library, its tests and the analyzer), or from the command line:

```bash
dotnet run --project ModRouter.BrowserTests --urls http://localhost:5199
```

## Verify it in a real browser

Needs Node 22+ and Chrome (`CHROME_PATH` overrides the default location). With the app running:

```bash
node ModRouter.BrowserTests/tools/verify.mjs http://localhost:5199/
```

108 assertions. 24 for navigation and rendering: link clicks, `NavigateTo` (relative and rooted, the latter from
`GetRouteUrl`), named-route navigation with ambient values, browser back/forward recognized as `HistoryRestore`,
query-only updates in place, not-found inside the layout (including leaving a page that hosts an outlet), navigation
between two sections that both have child routes and rapid clicks. 33 for guards, loaders and redirects: every behavior listed above (the
history entry count of a guard redirect, the held old page and the indicator during a slow load, the deferred value and
the stream filling in, the parent surviving an error and its retry, a superseded slow navigation never rendering). 31 for
what happens around a navigation: the title after every navigation, the announcement, focus on the heading, not from the search box, after a late
heading and on error content, scroll to the top, restore on back and forward and a late fragment target, the route link
states and hrefs and the breadcrumb, no full page reload across all of it, and two probes of the JavaScript module (an
immediately satisfied effect releases its listeners; scroll tracking tolerates a missing container). Then 6 with the
content in a scrolling container (`?scroller=1`): the scroll behavior again against the container, and a clean browser
console (no unhandled exceptions, no router warning such as "without a prepared navigation", no `fail:`/`crit:` log lines
other than the two the app provokes on purpose: the flaky loader and the redirect loop). 10 more:
eight that call the module directly with a bad focus selector, a bad scroll container and a malformed fragment (no throw, the
element with the literal id is scrolled to, the error alert takes focus, a warning once per selector, listeners released at
once and at the deadlines, the other effect still runs), and two for the alert of the layout (above). The last 4 sign in with a crafted `returnUrl` that
names another site and check that the app is not left.

For the base-path run set `<base href="/myapp/" />` in `wwwroot/index.html`, serve with
`MSYS_NO_PATHCONV=1 dotnet run ... --urls http://localhost:5198 -- --pathbase=/myapp` (the dev server's `--pathbase`
does not rewrite the base tag) and pass `http://localhost:5198/myapp/`. Restore the base tag afterwards.

The pages and markup modes have their own script (the default mode's checks above are unchanged):

```bash
node ModRouter.BrowserTests/tools/verify-modes.mjs http://localhost:5199/ all   # or: markup | pages
```

39 assertions per base path. 23 for the markup mode: the startup and markup routes in one table, one painted state at `/`
(no Loading, no not-found), `GetRouteUrl` and `RouteLink` by a markup route name, a deep link into the nested markup
chain as the first painted state with its `TitleFunc` title and breadcrumb, a three-level chain, bare Loading then the page
for a slow deep link, back/forward, `NavigateToRoute` with ambient values, not-found, a startup guard, a changed entry
parameter ignored (checked with in-app navigations, since a full page load would reboot the app and register the entry
afresh: the old path still matches and the new one does not), an entry rendered after the freeze throwing while the app
keeps navigating, and `?mode=markup-dup`
rendering the RT0010 error through `Error` with nothing else on screen and no unhandled exception. 16 for the pages mode:
one painted state at `/`, titles and links from the attributes, nested pages as a chain, the index page, breadcrumb labels,
the second `@page` as a canonical alias, the Razor `[RouteGuard<T>]` and `[RouteGuard(typeof(...))]` guards, a `[RouteLoader<T>]`
loader, the fluent redirect into a discovered route, the Extra library's pages, the unreferenced app page, and a clean console.

The compat mode has its own script too:

```bash
node ModRouter.BrowserTests/tools/verify-compat.mjs http://localhost:5199/
```

30 assertions per base path: the discovered home page inside `MainLayout` in one painted state, `OnNavigateAsync` run once
before the first navigation with the built-in's path form (base-relative, query kept), a deep link rendered through
`Found > AuthorizeRouteView > outlet` as the first painted state, a page of the assembly `OnNavigateAsync` added routable on
the very first navigation, the layout and parent instances kept while the child updates in place, `OnNavigateAsync` on every
navigation, back/forward as `HistoryRestore`, not-found inside the app's own `LayoutView` (a new layout instance, as the
built-in), an anonymous visitor on `/reports` sent through `NotAuthorized` and `RedirectToLogin` to the login page with the
return URL, a signed-in user without the role shown the authenticated `NotAuthorized` branch, a sign-in as admin re-running
the guard and reloading into the page, a sign-out on the page sending the user to the login page, no `OnNavigate` loop, the
`/profile` page for any signed-in user, the `[AllowAnonymous]` `/notice` page for an anonymous user, a session change
without an outcome change reloading nothing, and with `?slownav=1` the bare `Navigating` for the slow first callback, the
old page plus the navigation indicator for a slow later one, a superseded callback's token canceled, and a clean console
throughout. The same script runs against the trimmed Release publish (below), which proves the `[UnsafeAccessor]` path to
the framework's `NavigationContext` on the trimmed Mono build.

`tools/cdp.mjs` gives every CDP call a deadline (`CDP_TIMEOUT_MS`, default 30 s), so a stalled Chrome fails a run instead of
hanging it.

## Trimming check

A Release publish is trimmed (`TrimMode=partial`): the app assembly and ordinary references are kept whole, but the Extra
library is `IsTrimmable` and nothing references its pages, so the app roots it (`TrimmerRootAssembly` in the app's
`.csproj`). Serve a publish with the static SPA server and run the pages checks against it:

```bash
dotnet publish ModRouter.BrowserTests/ModRouter.BrowserTests.csproj -c Release -o /tmp/pub
node ModRouter.BrowserTests/tools/serve.mjs /tmp/pub/wwwroot 5177
node ModRouter.BrowserTests/tools/verify-modes.mjs http://localhost:5177/ pages      # /extra/3 found
```

Then without the root, after deleting the app's `obj/` (ILLink is incremental and does not treat the root as an input;
a root added or removed without that is silently ignored, which the check reproduces):

```bash
rm -rf ModRouter.BrowserTests/obj
dotnet publish ModRouter.BrowserTests/ModRouter.BrowserTests.csproj -c Release -p:RootExtra=false -o /tmp/pub-noroot
node ModRouter.BrowserTests/tools/serve.mjs /tmp/pub-noroot/wwwroot 5178
EXPECT_EXTRA=missing node ModRouter.BrowserTests/tools/verify-modes.mjs http://localhost:5178/ pages   # /extra/3 not found, /trim-probe still found
```
