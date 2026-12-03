# Authorization

Authorization as a route guard. Back to the [README](../README.md).

## Authorization

Authorization is a route guard, so every route source gets the same enforcement and the same error state:

```razor
@page "/reports"
@attribute [Authorize(Roles = "admin")]      @* the standard attributes; nothing router-specific *@
```

```csharp
routes.Route("/reports", typeof(ReportsPage), name: "reports").Authorize(roles: "admin")   // fluent: Authorize(roles, policy), AllowAnonymous()
```

```razor
<ModRouteEntry Path="/reports" Component="typeof(ReportsPage)" Roles="admin" />               @* markup: Authorize, Roles, Policy, AllowAnonymous *@
```

- **The guard.** When a table is compiled (`AddModRouter`, and the markup compile) `AuthorizeAttributeGuard` is attached
  **first** on every route whose component carries `IAuthorizeData` (`[Authorize]`, with `Roles` and `Policy`, found with
  `inherit: true`, so a base class and an `_Imports.razor` count) or whose route declares `.Authorize(...)` / `Authorize`,
  `Roles`, `Policy`; `[AllowAnonymous]` on the component, `.AllowAnonymous()` or `AllowAnonymous` means **no guard**, whichever
  source said so. Several declarations (attributes, metadata, both) combine with AND, like several `[Authorize]` attributes;
  an entry with `AllowAnonymous` and one of the others is RT0023.
- **The decision** is the built-in `AuthorizeRouteView`'s (`AuthorizationDifferentialTests`: 25 page classes by 13 users, with
  and without a fallback policy, 650 cells, every cell equal, exceptions included): the user from
  `AuthenticationStateProvider.GetAuthenticationStateAsync()` (awaited only when authorization applies, honoring the
  navigation's cancellation token), the policy from `AuthorizationPolicy.CombineAsync`, the verdict from
  `IAuthorizationService.AuthorizeAsync(user, null, policy)` (a **null** resource, as the built-in passes). A comma list of
  roles is OR with trimmed entries, roles are case-sensitive, `Roles` plus `Policy` on one attribute is AND, a roles-only
  `[Authorize]` admits an identity that has the role claim even when it is not authenticated, no fallback policy applies.
  `AuthenticationSchemes` throws the built-in's `NotSupportedException`; a missing policy or an empty `Roles` throw as the
  built-in does (a `GuardFailed` error at that level).
- **The outcome** of a denial is the existing `NotAuthorized` error at that level: the navigation commits, the levels above
  render, the level shows the not-authorized content (`ModRouter.NotAuthorized`, the outlet's, or the compatibility
  `AuthorizeRouteView.NotAuthorized`). The router never redirects on a denial; the application's `RedirectToLogin` stays
  in its fragment. `RouteError.GuardType` names the guard that denied or threw; for an `[Authorize]` denial it is the
  router's own guard, which is internal, so a fragment tells its own guards apart by comparing `GuardType`
  with their types and treats anything else as the built-in denial.
- **A denial ends the guard chain.** The pipeline records the first denial and stops running guards (`GuardStage` returns
  there), and `AuthorizeAttributeGuard` is attached **first**. An application `[RouteGuard<...>]` that redirects an
  anonymous user to the login page therefore never runs on a route that carries `[Authorize]` (nor on one that inherits it from
  an `_Imports.razor`): the anonymous user is denied before it, and the redirect belongs in the `NotAuthorized` fragment
  (`RedirectToLogin`, as an app usually has it). Such a guard still runs on a route without authorization.
- **Per chain level, parent first.** A nested route is checked at every level; a parent that denies stops the chain before
  the child's guard runs. The built-in checks the page only. Child components opened through an outlet of their own are **not routes** (the route table does not match them), so their `[Authorize]` attributes are not enforced by the router, exactly as
  `AuthorizeRouteView` never enforced them; making them routes later would newly enforce them.
- **Re-check on authentication change.** With an `AuthenticationStateProvider` registered, the router subscribes to
  `AuthenticationStateChanged` while mounted. On an event it re-runs only the `IAuthorizationRouteGuard`s of the committed
  chain (parent first; `AuthorizeAttributeGuard` is one, an application guard that reads the authentication state should
  implement the marker too) and reloads the current URL (trigger `Reload`, loaders by their policy) only when a level's
  outcome changed: a sign-out on a protected page commits `NotAuthorized` (the fragment renders, a `RedirectToLogin` in it
  navigates once), a sign-in on a not-authorized page shows the page with its data, a token refresh reloads nothing. An event
  during a navigation is deferred until it commits or ends; checks are serialized with at most one follow-up; an ordinary
  guard's denial never causes a reload. Without a provider the feature is off.
- **Missing services.** A route that needs authorization fails its first evaluation with an `InvalidOperationException`
  naming what to register (`services.AddAuthorizationCore()` and the application's `AuthenticationStateProvider`, as every
  Blazor WebAssembly app with authentication already does); an application without authorized routes needs neither.
- The library references `Microsoft.AspNetCore.Components.Authorization` (shared framework); only `Authorization/` and
  `Compatibility/` use it (`ArchitectureTests`). `Core/` knows nothing of it.

## A denied page without the application shell

A denied level renders the not-authorized content inside the layout that hosts the route, so a layout that draws the whole shell for any
signed-in user shows the denial inside it. `ModRouter.DeniedLayout` names a layout (for example an empty one) that replaces the page's own when a
guard denies the **root** level of the page; the denied content renders in it with no redirect and no reload, and Back returns to the previous
page. A denial at a deeper level keeps the layout, because the levels above it still render.

```razor
<ModRouter DefaultLayout="typeof(MainLayout)" DeniedLayout="typeof(EmptyLayout)"> ... </ModRouter>
```

## Returning to the page that was asked for after sign-in

The router never stores a return URL. Keep the requested page in the redirect the application already owns: the `NotAuthorized` fragment's
`RedirectToLogin` (or `NavigationManager.NavigateToLogin`) passes the current URL as the library's return URL, and the authentication library
sends the user back to it after the callback. The callback route belongs in `UnmanagedPaths` (the next section), so the router does not touch it
while the library finishes. A cold deep link can still land on the default page with some identity providers' redirect flows; that is the library's
behavior and is the same under the built-in `Router`, so compare with the old application before treating it as a regression.

## Sign-in callback pages (MSAL and other OIDC libraries)

A redirect sign-in (`Microsoft.Authentication.WebAssembly.Msal` with `LoginMode = "redirect"`, or any OIDC client) returns to a callback page
such as `/authentication/login-callback`. While it handles the response, the library rewrites the history itself (it clears
`#code=...` with `location.hash` and `history.replaceState`), which fires `popstate`. Blazor's browser half treats that
differently once **any** location-changing handler is registered: it reverts the navigation with `history.go(-delta)`, and on a
freshly loaded page the delta is 0, so the page reloads in the middle of the token exchange, the response is lost and the
page stays on "Logged in" with no session. The built-in `Router` registers no handler and is not affected; the router does,
for as long as it is mounted, and the reload happens in Blazor's JavaScript before any C# code can absorb it.

`ModRouterOptions.UnmanagedPaths` lists base-relative paths the router leaves alone. The default is `/authentication/`, so the
standard MSAL route needs no configuration:

```csharp
builder.Services.AddModRouter(routes => routes
    .Route("/authentication/{action}", typeof(Authentication)),      // RemoteAuthenticatorView
    options => options.UnmanagedPaths.Add("/signin-callback/"));      // another callback page; clear the list to opt out
```

For a URL equal to a listed path or below it (case-insensitive, whole segments, so `/auth` does not cover `/authentication`):

- The route still matches and its component renders, but the pipeline runs **only** normalize, recognize and bind. Guards
  (including `[Authorize]`), loaders, redirects, leave guards and custom stages do not run for it, and the authorization re-check
  skips it.
- While it is on screen the router holds **no location-changing handler**, so Blazor takes its no-handler `popstate` path and
  the page is not reloaded. The router takes the handler again on the first location change away from it.
- That first navigation away is prepared after the platform has moved, because no handler was there to hold it: a guard that
  cancels it cannot keep the unmanaged page on screen (the fragment of the old URL is not restored), and a guard redirect
  still works. Navigate to a managed page from the callback with `NavigateTo`, as `RemoteAuthenticatorView` does.

Any other page that calls `history.replaceState` or changes `location.hash` itself while the router is mounted can trigger
the same reload on a fresh load; list it in `UnmanagedPaths` too.
