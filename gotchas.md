# ModRouter conversion gotchas (generic)

Each entry: symptom, cause, fix. These apply to any Blazor app moving from the built-in `Router` to ModRouter; none assumes a
particular component library, shared package or repo layout. Numbers are shared with a companion file kept in the
app's own repo (entries that only make sense there): a number appears in exactly one of the two files, and gaps here are entries that
live there.
Verified against ModRouter `0.1.0-preview.5` and `0.1.0-preview.6`; re-check against the version you install.
Entries marked **Superseded** describe a limitation of those previews that the Unreleased version fixes (see `ModRouter/CHANGELOG.md`);
they stay for apps still on a preview, with the replacement named.

## Auth and sign-in

1. **MSAL callback reloads and sign-in never completes** (stuck on "Logged in", user signed out).
   MSAL clears `#code=...` and calls `history.replaceState`, firing `popstate`; Blazor answers with `history.go(-delta)` (delta 0 =
   full reload) whenever *any* location-changing handler is registered; ModRouter registers one while mounted. The built-in `Router`
   registers none, so the old app never hit it. Details: `modrouter-issue-msal-callback-reload.md`.
   - **preview.5**: render the authentication page outside `<ModRouter>` for `authentication/` URLs (App.razor workaround).
   - **preview.6+**: fixed. `ModRouterOptions.UnmanagedPaths` defaults to `/authentication/`: matched and rendered like a route but no
     guards/loaders/redirects and no handler. Declare `.Route("/authentication/{Action}", ...)`, delete the workaround. If the app
     uses a different callback path, add it to `UnmanagedPaths`. Verify in a real sign-in: this was found only by running it.
   - The same applies to any code that calls `history.replaceState` or sets `location.hash` while mounted.
2. **Return URL after sign-in landed on the default page** instead of the page first requested. Compare with the old app before
   calling it a regression; check the `NavigateToLoginRequestUrl` behavior.
3. **A denied user is shown inside the full app shell.** The router never redirects; with a shared layout the denied level renders in
   it. **Superseded:** set the `DeniedLayout` parameter on `<ModRouter>` to render the denied view in a standalone layout. On a
   preview, keep a forced redirect to a standalone-layout page (`forceLoad: true`).
5. **The identity provider only allows registered callbacks** (`https://localhost:<port>/authentication/login-callback`); another
   port fails with AADSTS50011. A converted copy of an app shares the original's registration and port: run one at a time.

## Route table and templates

6. **RT0006: optional parameter before a catch-all** (`{Id:int}/{Tab?}/{*ChildRoute}`). Use separate literal child routes.
7. **Ambiguity fails the app at boot** (`RT####`). That is intended; fix the table. Remaining `@page` lines that duplicate a table
   entry are ambiguous: remove them.
8. **Constraints tighten behavior**: `{id:int}` rejects non-numeric ids the old string route accepted. Record it as intended.
9. **Binding mismatches only appear at runtime.** The route-table unit test compiles templates but does not check that parameter
   names match component `[Parameter]`s. Open every route in a browser.
10. **Catch-all generation**: `GenerateUrl` with a multi-segment catch-all value (`"5/case/7"`) was undocumented; only single-segment
    values were generated. **Superseded:** slashes are kept and every other character is escaped per segment (`routing.md`), so
    `NavigateToRouteAsync(name, new { ChildRoute = "5/case/7" })` works. On a preview, build such URLs from a string.
11. **API shapes**: on a preview, `GenerateUrl` / `NavigateToRoute(..., query)` take `IReadOnlyDictionary<string, object?>` for the
    query. **Superseded:** the `query` argument now also takes an anonymous object. Typed helpers exist only for `@page` routes, so
    route names in a fluent table stay string constants.
12. **Old URLs**: add `.Redirect(old, routeName)` for every URL that moved; they are in bookmarks, emails, menus and database-driven
    navigation tables. Anything that stores a URL string (menu rows, permission paths) must keep matching.
13. **`NotFound` flow**: if the old `NotFound` called a method that navigated, use a small redirect component with `replaceHistory: true`.

## Loaders and data

14. **A new route parameter arrives before the new route data** (switching record A -> B shows A until B loads). Clear component state
    when the id changes; compare `ReferenceEquals(deferred, pending)` before and after awaiting. Newer versions expose
    `ModRouteData.Parameters` (and `Query`), the route values the data was loaded for, so the component can ask whether the data is
    the record on screen instead of tracking it itself (see 103).
15. **A pane opened by a critical loader appears only after data arrives** (the old page appeared with a spinner). Use `.Defer(...)`
    for child panes; keep critical loaders for the list/parent and cover the wait with `ModNavigationIndicator`. The `Loading`
    fragment covers only the first load.
16. **`ModNavigationIndicator` is documented as living in the layout.** It also works in `App.razor` beside `<ModRouter>` (it only
    needs `INavigationService`), which matters when the layout belongs to a shared library you do not want to touch.
17. **`ModRouteData.FindDeferred` is not public**: use `Data.Deferred<T>(name)`; the component awaits `.Task` itself.
18. **`RevalidateAsync()` is whole-page**: it reruns every loader on screen, so a list refresh reloads the open child and may drop its
    edits. **Superseded:** `RevalidateAsync("list")` reruns only the named level and leaves the open child's data untouched
    (`navigation.md`). On a preview, mitigate with a leave guard and by not auto-revalidating from the list; see
    `advanced-features.md` ("Updating a parent from a child") for the notifier alternative.
19. **`<PageTitle>` / `HeadOutlet` vs router title**: the docs do not say which wins. Remove per-page `PageTitle`s, set `title:` per
    route and one `Title.Format`, and keep `HeadOutlet` registered.
20. A loader value for `/new` routes: either no loader (the pane starts blank) or a loader returning a response shaped like a loaded
    one, so one pane handles both.

## Layout and outlets

21. **A child renders only where its parent places `<ModRouterOutlet />`.** A parent that renders a tab body inside a child
    component cannot host the child beside it: use a named outlet + `.Slot("side", ...)`; the route's component is an empty marker.
22. **Slot components are bound only to their own level's route values**; read ancestors' values from the route chain.

## Build and run

30. **Stale precompressed `dotnet.js.gz`** makes the browser request old fingerprints and hang on "Loading...": delete
    `Client/obj/Debug/<tfm>/compressed`, rebuild. The browser also caches HTML per URL: hard reload when switching apps on one port.
31. **Building while the Server runs fails (MSB3021, apphost.exe locked)**: stop it, or build only the Client project to check compile
    errors.
33. **Run the Server (host) project**, not the Client: the Client has no API.
34. **Updating the package version**: bump it in **every** csproj that references it (there may be no central package props), then
    `dotnet build-server shutdown` if the Razor compiler reports stale errors.

## Documentation gaps

35. Upstream docs may be unreachable offline; the package README and the XML docs next to the DLL give the API shape. Behavior may
    differ in details not exercised. Re-read the XML docs of the exact version you install.

## Found in browser passes

36. **Closing a child pane drops the parent's query string.** `NavigateToRouteAsync(parentName)` builds a clean URL, so a list filter
    in the query vanished and the list reset. **Superseded:** `NavigateToParentAsync()` keeps the query by default. On a preview, a
    pane that closes by navigating must pass the parent's query again (read it with `[SupplyParameterFromQuery]` in the child, put it
    back in the `query` argument).
37. **A refused leave can leave a grid highlighting the wrong row.** After answering No to the unsaved prompt the URL and pane stay on
    the old record but the grid selection moved to the row that was clicked, and clicking that same row again does nothing (no row
    event). Re-select the current record in the grid on cancel.
39. **Cold load shows a blank page for several seconds** while WASM boots (normal); wait before asserting. Browser automation:
    `get_page_text` and `javascript_exec` are reliable, clicks on grid rows need real coordinates (a JS `.click()` on tab-like
    elements did not always navigate).
40. **Sign-in cannot be automated** (the agent must not type credentials): ask the user to sign in once in the browser pane; the
    session then persists for the rest of the verification.

## Found converting a second site (components that parse their own sub-URL)

41. **`RZ10012: unexpected name 'ModRouter' / 'NotFound' / 'RedirectToX'`**: add to `_Imports.razor` `@using <App>.Client.Routing` and
    `@using ModRouter.Components`. `NotFound`/`NotAuthorized` are child content of `ModRouter`, so one missing `@using` reports all of them.
42. **A component whose namespace equals its class name** (`App.Client.QC.QC`) cannot be used by short name inside the `Routing`
    namespace; alias each page in the route file (`using QCPage = App.Client.QC.QC;`).
43. **Do not use `sed` with backslashes to edit a csproj path** (`..\Client\X.csproj` became `..Clientandmark...`). Use the Edit tool.
44. **A copied unit-test csproj keeps the old ProjectReference**: re-point it, and keep route tests in their own project when the
    site's `Test/` is a browser-driven suite (its SetUpFixture would try to launch a browser for every test in the assembly).
45. **"Loading..." for 10+ seconds is often the app's own slow queries, not the router.** Compare against the old build or wait
    before calling a regression; check the network panel and the server log.
46. **(See 49 first.) The browser keeps the old `index.html` after a rebuild** (404 on `Microsoft.NET.Sdk.WebAssembly.DotNetWatch.*.lib.module.js`
    from a previous `dotnet watch` run, then "Loading..." forever). Stop the server, delete `Client/obj/Debug/<tfm>/compressed` and
    `Client/bin/Debug/<tfm>/wwwroot/_framework`, rebuild, start with `--no-build`, and load a URL variant (trailing slash) so the
    HTML is not served from cache.
48. **Nested `<PageTitle>` in child components** were left alone; the router title wins on navigation and the child title overrides
    after render. Check the tab title in the browser for which wins visually.

## Found converting a nested list > detail chain

49. **Stale precompressed copies live in BOTH `Client/obj/.../compressed` and `Server/obj/.../compressed`** (one folder per target
    framework). Symptom: after a rebuild the browser still runs the old code (old URL shape, old `<App>.Client.<hash>.pdb`) while
    `curl` shows the new files, because the browser asks for gzip/br and gets the stale copy. Diagnose:
    `curl -sk -H "Accept-Encoding: gzip" https://localhost:<port>/_framework/dotnet.js | gunzip | grep -o "<App>.Client\.[a-z0-9]*\.\(wasm\|pdb\)"`
    must name the same hashes as `Client/bin/Debug/<tfm>/wwwroot/_framework`. Fix: stop the server, delete every `compressed`
    folder under the site's `obj`, delete `Client/bin/Debug/<tfm>/wwwroot/_framework`, rebuild the **Server**, start with `--no-build`.
    Clearing browser caches and cache-busting query strings do not help.
51. **Close a nested pane without knowing the ancestors' ids**: **Superseded:** `NavigateToParentAsync()`. On a preview:
    `Router.Current?.Chain?.Leaf?.Parent?.MatchedPath` then `NavigateToAsync(path, new ModNavigationOptions())`; `NavigateToAsync` has
    no overload without options.
52. **Code-behinds need their own `using ModRouter.Components;`** for `ModRouteData` (the `_Imports.razor` entry only covers markup).
53. **Redirect templates must reuse the target's parameter names** (`{FundID:int}`, `{PoolID:int}`):
    `.Redirect("/funds/pools/{FundID:int}/assets/{PoolID:int}", PoolAssets)`.

## Found converting a list pane with a hosted child

57. **The built-in browser pane suppresses native `confirm()` and returns false** ("Page dialog suppressed"), and overriding
    `window.confirm` does not help. Code that guards with `JSRuntime.InvokeAsync<bool>("confirm", ...)` therefore cannot be closed
    or navigated away from in that browser, and `history.back()` is blocked too. That is the guard working, not a router
    regression. Verify with an unmodified record, or in Claude in Chrome / a real browser.
58. **A list whose rows come from a loader must reset its grid filters when a new result arrives** (if the old refresh did): compare the
    loader's items with `ReferenceEquals` in `OnParametersSetAsync` and call the grid reset only when they differ and the grid exists.

## Found converting a filter page (URL-state)

60. **Filter state belongs in the query string, read by the loader**: parse `context.Query` to a filter, write back only non-defaults
    (so `/list` stays clean), use `RouteReloadPolicy.WhenParametersOrQueryChange`, and return a record (`(Filter, Counts)`) so the pane
    renders from one source. Unit-test the round trip and malformed values without a browser.
63. **Derive highlight state from the route, not from click handlers**: compute the active item from the leaf's inherited parameter
    (`Router.Current.Chain.Leaf.InheritedParameters.Get<string>("ChildRoute")`) in `OnParametersSet`, so deep links, Back/Forward and
    close all stay correct.
64. **Multi-segment catch-all values: build the URL string** (`$"/qc/asset-review/{stage}/{status}/{start:MM-dd-yyyy}"`) and
    `NavigateToAsync(url, new ModNavigationOptions())`; do not pass a slash-containing value through `NavigateToRouteAsync`
    (undocumented on a preview, gotcha 10; supported now).
65. **Check the project's nullable setting**: with nullable reference types off, `string?` fails with CS8632; write `string` in new
    files there.
66. **A component that awaits in `OnInitializedAsync` gets `OnParametersSet` BEFORE that await finishes** when the router re-renders
    the chain (loader data arrives while init is pending). Anything `OnParametersSet` makes renderable must not depend on fields that
    `OnInitializedAsync` sets later; guard with `?.` or set the fields before the data is used.
67. **A filter DTO's default can differ per page.** Give the URL helper a `showByDefault`-style argument and write only differences from
    that page's default.
69. **Never navigate from `OnParametersSet` or a refresh path** (a refresh that reopened a child while data reloaded). Reopen only from
    user-initiated handlers.
71. **Changing only the query on the current page**: `NavigationManager.GetUriWithQueryParameters(values)` with `null` for keys to drop,
    then `Router.NavigateToAsync(uri, new ModNavigationOptions())`; this kept `?x=1` and the open child while setting another key.
72. **Browser verification of a page with many children**: real clicks at coordinates read from screenshots; `find` + ref clicks work
    for text items; guessed `querySelector` selectors for nav items did not. External links open new tabs, which the pane blocks (not
    an error).

## Found converting a page with a route parameter and a loader

73. **A page with a route parameter and a loader**: register the numbered URL as its own route with `children:`, plus the bare URL as
    a separate route to the same component (a menu may link to the bare one). Name each; test both.
74. **Page-level state tied to the parameter** (lock check, message-hub subscription) moves from `OnInitializedAsync` to
    `OnParametersSetAsync` keyed on the parameter (`checkedFor != Id`), because the component instance is reused when the id changes.
75. **Un-subscribable lambdas**: an old `hub.OnMessage += () => ...` was never removed. Use a named handler and unsubscribe in `Dispose`.
77. **Clearing a selection when the child closes** (`dropDownList.ClearAsync()` in an old close hook): track `childWasOpen` and compare
    `Router.Current.Chain.Leaf.RouteName == <detail route>` in `OnParametersSetAsync`.

## Found converting a third site (all catch-all pages)

85. **A site whose pages are all `{*ChildRoute}` catch-alls converts in one sitting**: route table + `Routing/` shell + removed `@page`
    lines + deleted `Index` page, no feature rewrite. Convert like this first; nest later.
86. **Literal beats catch-all, and a failed constraint falls through**: `/orders/all` (literal) and `/orders/all/item/{ItemId:int}`
    coexist with `/orders/{*ChildRoute}`; `/.../item/abc` falls through to the catch-all exactly as the built-in router did. Pin it in
    the route test, do not expect a 404.
87. **Namespace == class name again**: alias in the route table (`using UnsubscribePage = ...`), and check the real namespace per page;
    it often differs from the folder.
88. **Pages with no `namespace` line resolve through the project's default namespace + folder.**
89. **csproj edits: use the Edit tool, never `sed`.** A `sed -i "${ln}a\…"` with an empty `ln` appended the line after EVERY line and ate
    the backslashes; recover with `git show HEAD:<path> > <path>` (not `git checkout`), then Edit.
90. **The MSAL callback can lose the deep link on a cold sign-in** (lands on the default page); navigate to the target again once
    signed in. Not a router bug.
91. **Dev-database timeouts look like a routing bug**: "Loading..." in a grid plus a global error dialog was a SQL execution timeout
    in the server log. Check the server log before blaming the conversion; verify routing on a light page first.
92. **Route tests find real behavior differences cheaply**: 30 URL tests ran in 70 ms and caught the constraint fall-through before any
    browser work.

## Findings from an independent review of a conversion

97. **Loader-list "changed?" checks must compare the raw loader reference**, not a substituted `?? new()`: a null `Items` otherwise
    looks new on every render and resets the user's grid filter.
98. **Fire-and-forget (`_ = X()`) in handlers**: make the handler `async Task` and await, so exceptions surface and "can navigate" state
    is read after the navigation. Applies to `OnParametersSet` (use `OnParametersSetAsync`), toolbar handlers and `EventCallback.InvokeAsync`.
99. **FALSE ALARM worth knowing: an empty catch-all binds `""`, it does not throw.** `/x/y` and `/x/y/` give `ChildRoute=""` from
    `InheritedParameters.Get<string>`; no TryGet guard is needed.
101. **Line endings: trust `git ls-files -m --eol`, not `grep -c $'\r'`.** Edits through `perl -0`/heredocs turn CRLF files into LF and
    inflate the diff. Fix with `perl -pi -e 's/\r?\n/\r\n/'` on exactly the `i/crlf w/lf` files; new files can stay as written.
102. **Existing browser E2E suites assert the old URLs**; list them under "test impact" in the PR rather than editing them as part of
    the conversion.

## Found in the second phase of a nested conversion

103. **Route data and the route id can reach a pane in either order**, so a pane that clears on an id change and then trusts "the latest
     data" can drop the new data (or show the old). Have the loader return a record carrying the id (`GroupCategories(GroupId, Response)`)
     and let the pane accept data only when the ids match; clear only when it holds data for another id. Newer versions give the same
     check without a wrapper record: compare `Data.Parameters` with the pane's own id.
106. **Check whether a pane is reachable before converting it.** A pane behind a flag the loader always sets true is dead code. Convert
     only the reachable panes, leave the dead ones compiling, and say so in the PR rather than building routes for them.
107. **A router child has no callback to its parent**: an old `OnChildUpdate` ("save in the pane, the list updates one row") becomes a small
     scoped notifier service (event + `NotifyAsync`) that the list subscribes to and unsubscribes from in `Dispose`. Prefer it to
     `RevalidateAsync` when the list must keep selection, scroll and grid state, and when a revalidate would reload (and silently
     discard) an open dirty child. **Partly superseded:** `RevalidateAsync("list")` leaves the open child alone, so a notifier is only
     needed to keep list-side state (selection, scroll, grid) across the refresh.
108. **Loader that can refuse**: return a result record with the id and a null payload (`IsRefused`) instead of throwing, so the pane
     can toast and close; set the "prevent navigation check" state before that close so the leave guard does not ask about edits that
     are already saved.
109. **Keep the URL shape when the old one already nests** (`/reports/{type}/{id}/item/{itemId}` is already
     parent-then-child): reuse the templates, no redirects. Only reorder or redirect when the parent id came last.
111. **Delete-from-list with an open dirty form**: `(await Router.NavigateToRouteAsync(listRoute)).Status == NavigationStatus.Succeeded`
     before the delete confirm: closing the form runs its leave guard, and a "No" returns `Cancelled` so the delete does not start.
112. **Rebaseline after a save instead of a stuck "prevent check" flag**: old forms set the flag after a save and never cleared it, so
     later edits were unguarded. With a leave guard, reset the dirty tracker after the save and the flag disappears.
113. **A single-value catch-all page becomes a parameter route plus a hosted tail**: `/search/{*ChildRoute}` (value as segment 0) becomes
     `/search/{Term}` with a loader and a child `related/{*ChildRoute}`. Keep a bare `/search` route when the old catch-all matched
     it; a loader reading the missing parameter would throw, so that route has no loader and the page guards the null.
114. **Tag loader data with the raw URL value, not the value the loader derives**: if the loader sanitizes the parameter for its query,
     the data record still holds the raw parameter so the pane's id-match check cannot disagree with it; the pane displays the
     sanitized one.
