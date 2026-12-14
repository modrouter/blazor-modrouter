# Authorization

Authorization as a route guard. Back to the [README](../README.md).

**See it running:** `[Authorize]` pages enforced by the router's guard in the [migration sample](https://github.com/modrouter/blazor-modrouter/tree/main/samples/Features/Migration) ([all samples](samples.md)).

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

### The guard

When a table is compiled (`AddModRouter`, and the markup compile), `AuthorizeAttributeGuard` is attached **first** on every route that needs authorization. A route needs it when:

- its component carries `IAuthorizeData`: `[Authorize]`, with `Roles` and `Policy`, found with `inherit: true`, so a base class and an `_Imports.razor` count; or
- the route declares `.Authorize(...)` / `Authorize`, `Roles` or `Policy`.

`[AllowAnonymous]` on the component, `.AllowAnonymous()` or `AllowAnonymous` means **no guard**, whichever source said so.

Several declarations (attributes, metadata, both) combine with AND, like several `[Authorize]` attributes. An entry with `AllowAnonymous` and one of the others is RT0023.

### The decision

The decision is the built-in `AuthorizeRouteView`'s. `AuthorizationDifferentialTests` runs 25 page classes by 13 users, with and without a fallback policy: 650 cells, every cell equal, exceptions included.

- The user comes from `AuthenticationStateProvider.GetAuthenticationStateAsync()`. It is awaited only when authorization applies, and honors the navigation's cancellation token.
- The policy comes from `AuthorizationPolicy.CombineAsync`.
- The verdict comes from `IAuthorizationService.AuthorizeAsync(user, null, policy)`. The resource is **null**, as the built-in passes.

Details:

- A comma list of roles is OR, with trimmed entries. Roles are case-sensitive.
- `Roles` plus `Policy` on one attribute is AND.
- A roles-only `[Authorize]` admits an identity that has the role claim even when it is not authenticated. No fallback policy applies.
- `AuthenticationSchemes` throws the built-in's `NotSupportedException`.
- A missing policy or an empty `Roles` throw as the built-in does (a `GuardFailed` error at that level).

### The outcome of a denial

A denial is the existing `NotAuthorized` error at that level.

- The navigation commits and the levels above render.
- The level shows the not-authorized content: `ModRouter.NotAuthorized`, the outlet's, or the compatibility `AuthorizeRouteView.NotAuthorized`.
- The router never redirects on a denial. The application's `RedirectToLogin` stays in its fragment.
- `RouteError.GuardType` names the guard that denied or threw. For an `[Authorize]` denial it is the router's own guard, which is internal. A fragment tells its own guards apart by comparing `GuardType` with their types, and treats anything else as the built-in denial.

### A denial ends the guard chain

The pipeline records the first denial and stops running guards (`GuardStage` returns there), and `AuthorizeAttributeGuard` is attached **first**.

An application `[RouteGuard<...>]` that redirects an anonymous user to the login page therefore never runs on a route that carries `[Authorize]`, nor on one that inherits it from an `_Imports.razor`. The anonymous user is denied before it. Put the redirect in the `NotAuthorized` fragment (`RedirectToLogin`, as an app usually has it).

Such a guard still runs on a route without authorization.

### Per chain level, parent first

A nested route is checked at every level. A parent that denies stops the chain before the child's guard runs. The built-in checks the page only.

Child components opened through an outlet of their own are **not routes**, because the route table does not match them. Their `[Authorize]` attributes are not enforced by the router, exactly as `AuthorizeRouteView` never enforced them. Making them routes later would newly enforce them.

### Re-check on authentication change

With an `AuthenticationStateProvider` registered, the router subscribes to `AuthenticationStateChanged` while mounted. Without a provider the feature is off.

On an event, the router re-runs only the `IAuthorizationRouteGuard`s of the committed chain, parent first. `AuthorizeAttributeGuard` is one. An application guard that reads the authentication state should implement the marker too.

It reloads the current URL (trigger `Reload`, every loader runs again) when a level's outcome changed or another principal is signed in:

- a sign-out on a protected page commits `NotAuthorized`. The fragment renders, and a `RedirectToLogin` in it navigates once;
- a sign-in on a not-authorized page shows the page with its data;
- a token refresh reloads nothing.

Other rules:

- An event during a navigation is deferred until it commits or ends.
- Checks are serialized, with at most one follow-up.
- An ordinary guard's denial never causes a reload by itself. A reload for another user runs ordinary guards again too.

### Another user in the same tab

A sign-out, sign-in or account switch without a page reload must not show one user's data to the next. On a change of
principal the router empties the loader cache, never reuses the previous level data, and creates new instances of the
route components and named slot components on screen, whatever their reuse policy. The pages kept by `KeepAlive` or for
swipe-back are removed, with their components and DOM.

A navigation that was loading when the user changed does not show what it loaded: it runs again for the new user, guards
included, without asking a leave guard a second time. `RevalidateAsync` does nothing (`Cancelled`) until the change has
been processed. A custom stage or guard can therefore run twice for one navigation.

So what the user typed into the page is gone after an in-app sign-in or sign-out, also on a public page. A layout is not
a route component and keeps its instance: one that holds data of a user has to watch `AuthenticationStateChanged` itself.

The principal is the authentication type and claims of the user. Claims that only time a token (`exp`, `iat`, `nbf`,
`auth_time`, `nonce`, `jti`, `at_hash`, `c_hash`, `uti`, `aio`, `rh`) are ignored, so a token refresh is not a change. A
provider that puts another changing value in the claims makes each refresh reload the page.

What the router does not hold is the application's to clear: a service that caches data, or a component that is not kept
alive and stays on screen across the change.

### Missing services

A route that needs authorization fails its first evaluation with an `InvalidOperationException` naming what to register: `services.AddAuthorizationCore()` and the application's `AuthenticationStateProvider`, as every Blazor WebAssembly app with authentication already does. An application without authorized routes needs neither.

### Packages

The library references `Microsoft.AspNetCore.Components.Authorization` (shared framework). Only `Authorization/` and `Compatibility/` use it (`ArchitectureTests`). `Core/` knows nothing of it.

## A denied page without the application shell

A denied level renders the not-authorized content inside the layout that hosts the route. A layout that draws the whole shell for any signed-in user therefore shows the denial inside it.

`ModRouter.DeniedLayout` names a layout (for example an empty one) that replaces the page's own when a guard denies the **root** level of the page.

- The denied content renders in it, with no redirect and no reload.
- Back returns to the previous page.
- A denial at a deeper level keeps the layout, because the levels above it still render.

```razor
<ModRouter DefaultLayout="typeof(MainLayout)" DeniedLayout="typeof(EmptyLayout)"> ... </ModRouter>
```

## Returning to the page that was asked for after sign-in

The router never stores a return URL. Keep the requested page in the redirect the application already owns.

- The `NotAuthorized` fragment's `RedirectToLogin` (or `NavigationManager.NavigateToLogin`) passes the current URL as the library's return URL.
- The authentication library sends the user back to it after the callback.
- The callback route belongs in `UnmanagedPaths` (the next section), so the router does not touch it while the library finishes.

A cold deep link can still land on the default page with some identity providers' redirect flows. That is the library's behavior, and it is the same under the built-in `Router`. Compare with the old application before treating it as a regression.

## Sign-in callback pages (MSAL and other OIDC libraries)

A redirect sign-in (`Microsoft.Authentication.WebAssembly.Msal` with `LoginMode = "redirect"`, or any OIDC client) returns to a callback page such as `/authentication/login-callback`.

What goes wrong without help:

1. While the library handles the response, it rewrites the history itself. It clears `#code=...` with `location.hash` and `history.replaceState`, which fires `popstate`.
2. Blazor's browser half treats that differently once **any** location-changing handler is registered. It reverts the navigation with `history.go(-delta)`.
3. On a freshly loaded page the delta is 0, so the page reloads in the middle of the token exchange.
4. The response is lost, and the page stays on "Logged in" with no session.

The built-in `Router` registers no handler and is not affected. This router does, for as long as it is mounted, and the reload happens in Blazor's JavaScript before any C# code can absorb it.

`ModRouterOptions.UnmanagedPaths` lists base-relative paths the router leaves alone. The default is `/authentication/`, so the
standard MSAL route needs no configuration:

```csharp
builder.Services.AddModRouter(routes => routes
    .Route("/authentication/{action}", typeof(Authentication)),      // RemoteAuthenticatorView
    options => options.UnmanagedPaths.Add("/signin-callback/"));      // another callback page; clear the list to opt out
```

For a URL equal to a listed path or below it (case-insensitive, whole segments, so `/auth` does not cover `/authentication`):

- A route is exempt only when its own template lies below a listed path, as `/authentication/{action}` does. A parameter or
  catch-all route that matches such a URL (`/{tenant}/admin`, `/{*slug}`) runs its guards and loaders as anywhere else.
- The exempt route still matches and its component renders, but the pipeline runs **only** normalize, recognize and bind. Guards
  (including `[Authorize]`), loaders, redirects, leave guards and custom stages do not run for it, and the authorization re-check
  skips it.
- While it is on screen the router holds **no location-changing handler**, so Blazor takes its no-handler `popstate` path and
  the page is not reloaded. The router takes the handler again on the first location change away from it.
- That first navigation away is prepared after the platform has moved, because no handler was there to hold it: a guard that
  cancels it cannot keep the unmanaged page on screen (the fragment of the old URL is not restored), and a guard redirect
  still works. Navigate to a managed page from the callback with `NavigateTo`, as `RemoteAuthenticatorView` does.

Any other page that calls `history.replaceState` or changes `location.hash` itself while the router is mounted can trigger
the same reload on a fresh load; list it in `UnmanagedPaths` too.
