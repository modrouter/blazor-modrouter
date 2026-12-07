# Samples Phase 2: Shared Shell and Hosting Samples Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** One small bookshop app hosted four ways (standalone WebAssembly, Server, Auto and, if it works, static SSR), built on a shared shell, with tests and a browser smoke check for every sample.

**Architecture:** `samples/Shared` is a Razor class library with the look, the shell, the data and the fake session. Each hosting sample owns identical `Pages/` and `Routing/` folders (a test holds them identical) and differs only in hosting code. `samples/tools/smoke.mjs` starts each sample and drives it in headless Chrome.

**Tech Stack:** .NET 11, Blazor WebAssembly and Blazor Web App, NUnit, Node 22 + Chrome.

**Spec:** `docs/superpowers/specs/2026-12-07-samples-reorganization-design.md`. This plan is its phase 2.

## Global Constraints

- No change to the library projects. If a sample needs one, stop and ask.
- `net11.0`; project and namespace `ModRouter.Samples.<Name>`; Microsoft packages `11.0.0`.
- Ports: WebAssembly 5300, Server 5301, Auto 5302, StaticSsr 5303, in `launchSettings.json` (`ASPNETCORE_ENVIRONMENT=Development`) and the README.
- Plain CSS, light and dark following the system. No Node build, no UI library.
- Folders: `Program.cs`, `Pages/`, `Routing/`, `README.md`. A `.razor.cs` beside every `.razor` except `_Imports.razor`.
- README sections, in order: `## What it shows`, `## Run it`, `## Read these files first`, `## Docs`. "Run it" also gives the package command (`dotnet add package ModRouter --prerelease`, or `ModRouter.Server`).
- Routes are `@page` plus `Route*` attributes, found with `AddPages`.
- Project references to `ModRouter`, not the NuGet package. DevTools route inspector in Development only.
- `Shared` never declares routes, guards or loaders.
- Every new project goes in `samples/Samples.slnx`.
- Commit messages carry no `Co-Authored-By: Claude` trailer. Branch: `samples-reorganization`.
- Stop any running dev server you started; if Visual Studio is debugging a sample, ask instead of killing it.

## Review Focus

- `/sign-in?returnUrl=https://example.com` (or `//example.com`): signing in must stay in the app. Samples get copied.
- `/books/999`: shows "No such book" without an error. The HTTP status stays 200, because a loader cannot answer not-found; the Server README says so.
- A deep link to `/account` while signed out on a server host: a real 302 to sign-in, not a flash of the account page.
- A prerendered page whose loader runs twice shows data that changes under the reader: the load id must not change.
- The Auto sample on its first visit (circuit) and later visits (WebAssembly) behaves the same.

---

## Shared app, used by Tasks 1, 3, 4 and 5

Tasks refer to this section; include it when briefing an implementer.

| File | Route and attributes | Content (test ids are what the smoke checks use) |
|---|---|---|
| `Pages/HomePage` | `@page "/"`, name `home`, title `Home` | `<h1>`, one paragraph on what to try |
| `Pages/BooksPage` | `@page "/books"`, name `books`, title `Books` | a `RouteLink Route="book"` per `Catalog.Books`, `data-testid="book-link-{id}"` |
| `Pages/BookPage` | `@page "/books/{Id:int}"`, name `book`, title `Book`, `[RouteLoader<BookLoader>]`, `[RoutePersistLoaderData<BookDetails>]` | `book-title`, author, year, summary, `loaded-in`, `load-id`; "No such book" (`no-book`) when `Book` is null |
| `Pages/AccountPage` | `@page "/account"`, name `account`, title `Account`, `[RouteGuard<SignedInGuard>]` | `account-user` |
| `Pages/SignInPage` | `@page "/sign-in"`, name `sign-in`, title `Sign in` | `[SupplyParameterFromQuery] string? ReturnUrl`; button `sign-in` calls `Session.SignIn("Ada")` then `NavigateTo(Local(ReturnUrl))` |
| `Pages/NotFoundPage` | `@page "/not-found"`, name `not-found`, title `Not found` | `<h1 data-testid="not-found">` |

```csharp
// Routing/SignedInGuard.cs
public sealed class SignedInGuard(SampleSession session) : IRouteGuard
// signed in: Allow(); else RedirectToRoute("sign-in", query: returnUrl = new Uri(context.To).PathAndQuery)

// Routing/BookLoader.cs
public sealed record BookDetails(Book? Book, Author? Author, string LoadedIn, string LoadId);
public sealed class BookLoader : IRouteLoader
// 400 ms delay honouring context.CancellationToken; LoadedIn = OperatingSystem.IsBrowser() ? "browser" : "server";
// LoadId = Guid.NewGuid().ToString("N")[..6]

// SignInPage.razor.cs: only a rooted path inside this app is followed
internal static string Local(string? returnUrl)
    => returnUrl is ['/', ..] && returnUrl is not ['/', '/' or '\\', ..] && !returnUrl.Any(char.IsControl) ? returnUrl : "";
```

Each sample's `MainLayout` wraps `@Body` in `SampleShell` and passes `RouteLink`s to `home`, `books`, `account`. The `<ModRouter DefaultLayout="typeof(MainLayout)">` has `NotFound` content that renders `<NotFoundPage />`.

---

### Task 1: `Shared`, the WebAssembly sample and the consistency tests

**Files:**
- Create: `samples/Shared/` (`ModRouter.Samples.Shared.csproj`, `_Imports.razor`, `SampleShell.razor[.cs]`, `RouteReadout.razor[.cs]`, `Catalog.cs`, `SampleSession.cs`, `wwwroot/sample.css`)
- Create: `samples/Hosting/WebAssembly/` (`ModRouter.Samples.WebAssembly.csproj`, `Program.cs`, `App.razor[.cs]`, `MainLayout.razor[.cs]`, `_Imports.razor`, `Pages/`, `Routing/`, `wwwroot/index.html`, `Properties/launchSettings.json`, `README.md`)
- Modify: `ModRouter.Test/SampleConsistencyTests.cs`, `samples/Samples.slnx`, `ModRouter/docs/samples.md`, `ModRouter/docs/hosting.md`

**Interfaces:**
- Produces, namespace `ModRouter.Samples.Shared` (references `ModRouter` and `ModRouter.DevTools`):

```csharp
public sealed record Book(int Id, string Title, int AuthorId, int Year, string Summary);
public sealed record Author(int Id, string Name);
public static class Catalog { static IReadOnlyList<Book> Books; static Book? FindBook(int id); static Author? FindAuthor(int id); }

public class SampleSession   // registered scoped; fake, lasts as long as the page
{ public virtual string? UserName { get; } public bool IsSignedIn => UserName is not null;
  public virtual void SignIn(string name); public virtual void SignOut(); }

// SampleShell: [Parameter, EditorRequired] string Title; [Parameter, EditorRequired] string Folder ("samples/Hosting/WebAssembly");
// [Parameter] RenderFragment? Nav, TryThis, ChildContent
```

`SampleShell` renders: header with `Title`, `Nav`, a source link to `https://github.com/modrouter/blazor-modrouter/tree/main/{Folder}`, `ModNavigationIndicator`, a "what to try" panel (`TryThis`), the content in `<main>`, `RouteReadout`, `ModRouteInspector`. Its root has `data-interactive="@RendererInfo.IsInteractive"`. `RouteReadout` subscribes to `INavigationService.RouteStateChanged` and shows, under `data-testid="route-readout"`, `{Chain.Leaf.RouteName} · {Chain.MatchedTemplate} · id=1` (every leaf parameter as `name=value`).

- [ ] **Step 1: Write the failing tests** in `SampleConsistencyTests` (reuse `Samples(...)`; skip `bin`, `obj`, `node_modules` everywhere):

```csharp
[Test] public void Every_sample_readme_has_the_sections_in_order()
// the "## " lines of each sample's README.md start with, in order: What it shows, Run it, Read these files first, Docs

[Test] public void Every_sample_project_is_in_the_samples_solution()
// each samples/**/*.csproj, as a '/' path relative to samples/, appears as Path="..." in samples/Samples.slnx

[Test] public void Every_sample_component_has_a_code_behind()
// each samples/**/*.razor except _Imports.razor has File.Exists(path + ".cs")

[Test] public void Hosting_samples_share_their_pages_and_routing()
// for each folder samples/Hosting/*: its Pages/ and Routing/ folders (found at any depth) hold the same file names as
// WebAssembly's, with equal content after replacing "ModRouter.Samples.<anything>" namespaces with "ModRouter.Samples.X".
// StaticSsr's SignInPage.* is excluded.
```

- [ ] **Step 2: Run, expect failure.** `dotnet test ModRouter.Test -f net10.0 --filter "FullyQualifiedName~SampleConsistencyTests"`. Add `Assert.That(hosting, Is.Not.Empty)` to the last test so it fails now; the other three pass on the CRM alone, so check each can fail by breaking a CRM README heading, then restore it.
- [ ] **Step 3: Build `Shared`, then the WebAssembly sample** to the interfaces above. `Program.cs`: `AddScoped<SampleSession>()`, `AddModRouter(r => r.AddPages(typeof(Program).Assembly))`, `AddModRouterDevTools()` in Development. `index.html` links `_content/ModRouter/mod-router.css`, `_content/ModRouter.Samples.Shared/sample.css` and `ModRouter.Samples.WebAssembly.styles.css`.
- [ ] **Step 4: README, `docs/samples.md` row** ("The least it takes to use the router in a WebAssembly app", linking `.../tree/main/samples/Hosting/WebAssembly`), and a "See it running" line after `hosting.md`'s introduction.
- [ ] **Step 5: Verify.** `dotnet build samples/Samples.slnx -c Release` (0 errors, no new warnings from the new projects); `dotnet test ModRouter.Test -f net10.0` all pass.
- [ ] **Step 6: Commit** — "Add the shared sample shell and the WebAssembly hosting sample"

---

### Task 2: The smoke checks

**Files:**
- Create: `samples/tools/smoke.mjs`
- Modify: `.github/workflows/ci.yml`, `samples/README.md`, `CLAUDE.md`

**Interfaces:**
- Consumes: `launch`, `waitFor`, `sleep` from `ModRouter.BrowserTests/tools/cdp.mjs`.
- Produces: `node samples/tools/smoke.mjs [name ...]` (no name: all). A table `samples = [{ name, project, port, checks(page, url, check) }]` with `check(name, actual, expected)` as in `verify-transitions.mjs`; a `hosting(page, url, check)` function Tasks 3 to 5 reuse.

For each sample the script spawns `dotnet run -c Release --project <project> --urls http://localhost:<port>`, waits up to 120 s for HTTP, runs the checks, and kills the whole process tree (Windows `taskkill /T /F`; elsewhere spawn `detached` and kill the group), also on failure. Exit code 1 if any check fails or a sample never starts.

- [ ] **Step 1: Write the checks** for `crm` (port 5401: a deep link `/accounts/1` shows "Northwind Traders"; no console errors) and `webassembly` (`hosting`):
  1. `/books/1`: `book-title` shows book 1's title; the readout starts with `book`; the title persists after a reload.
  2. click `books` link, then `book-link-2`: path `/books/2`.
  3. `/books/999`: `no-book` present.
  4. `/account` signed out: path `/sign-in`, query has `returnUrl`; click `sign-in`: path `/account`, `account-user` is `Ada`.
  5. `/sign-in?returnUrl=https://example.com`, click `sign-in`: `location.host` unchanged. Same for `//example.com`.
  6. `/nowhere`: `not-found` present.
  7. no `EXCEPTION`, `fail:` or `crit:` console messages.
- [ ] **Step 2: Run** `node samples/tools/smoke.mjs`. Expected: all pass. A failure here is a bug in the sample: fix it there.
- [ ] **Step 3: Prove it can fail:** temporarily make `Local` return `returnUrl ?? ""`; check 5 fails; restore.
- [ ] **Step 4: CI.** Remove the `Samples.slnx` line from the net11.0 test leg and add a job `samples` (SDK 11.0.x, Node 22): `dotnet build samples/Samples.slnx -c Release`, then `node samples/tools/smoke.mjs`. Document the command in `samples/README.md` and `CLAUDE.md`.
- [ ] **Step 5: Commit** — "Smoke-check every sample in a browser"

---

### Task 3: The Server sample

**Files:**
- Create: `samples/Hosting/Server/` (`ModRouter.Samples.Server.csproj` (Sdk.Web, references `ModRouter.Server`, `Shared`), `Program.cs`, `Components/App.razor[.cs]`, `Components/Routes.razor[.cs]`, `MainLayout.razor[.cs]`, `_Imports.razor`, `Pages/`, `Routing/`, `Properties/launchSettings.json`, `README.md`)
- Modify: `samples/tools/smoke.mjs`, `samples/Samples.slnx`, `ModRouter/docs/samples.md`, `ModRouter/docs/hosting.md`

**Interfaces:** Consumes `Shared`, the shared app and `hosting(...)`.

`Program.cs`: `AddRazorComponents().AddInteractiveServerComponents()`; `AddScoped<SampleSession>()`; `AddModRouter(r => r.AddPages(typeof(Program).Assembly))`; `AddModRouterHttpStatus()`; DevTools in Development; `UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true)`; `UseAntiforgery()`; `MapStaticAssets()`; `MapRazorComponents<App>().AddInteractiveServerRenderMode()`. `App.razor` is the HTML document with `<HeadOutlet />`, `<Routes @rendermode="InteractiveServer" />` and `_framework/blazor.web.js`.

- [ ] **Step 1: Add the failing checks** `server` (port 5301): `hosting`, run after waiting for `[data-interactive="True"]`, plus, with Node `fetch(..., { redirect: 'manual' })`:
  - `/books/1` → 200 and the HTML contains the book title
  - `/nowhere` → 404
  - `/account` → 302 with a `location` containing `/sign-in`
  - load id: a script added with `Page.addScriptToEvaluateOnNewDocument` records every `load-id` text it sees; after interactive plus 1.5 s there is exactly one value
- [ ] **Step 2: Run** `node samples/tools/smoke.mjs server`. Expected: FAIL (no project).
- [ ] **Step 3: Build the sample**, copying `Pages/` and `Routing/` from WebAssembly with the namespace changed.
- [ ] **Step 4: README** (what ModRouter.Server adds; the three prerendering requirements as links to `hosting.md`; the fake sign-in is lost on reload; `/books/999` answers 200), `docs/samples.md` row.
- [ ] **Step 5: Verify:** `node samples/tools/smoke.mjs server` and `dotnet test ModRouter.Test -f net10.0` pass.
- [ ] **Step 6: Commit** — "Add the Server hosting sample"

---

### Task 4: The Auto sample

**Files:**
- Create: `samples/Hosting/Auto/README.md`, `Auto/Server/` (`ModRouter.Samples.Auto.csproj`, `Program.cs`, `Components/App.razor[.cs]`, `Properties/launchSettings.json`), `Auto/Client/` (`ModRouter.Samples.Auto.Client.csproj` (Sdk.BlazorWebAssembly), `Program.cs`, `AppRoutes.cs`, `Routes.razor[.cs]`, `MainLayout.razor[.cs]`, `_Imports.razor`, `Pages/`, `Routing/`)
- Modify: `samples/tools/smoke.mjs`, `samples/Samples.slnx`, `ModRouter/docs/samples.md`

**Interfaces:** `public static class AppRoutes { public static void Configure(RouteMap routes) => routes.AddPages(typeof(AppRoutes).Assembly); }`, used by both `Program.cs` files.

Server: `AddInteractiveServerComponents().AddInteractiveWebAssemblyComponents()`, the same router registrations as Task 3, `MapRazorComponents<App>().AddInteractiveServerRenderMode().AddInteractiveWebAssemblyRenderMode().AddAdditionalAssemblies(typeof(AppRoutes).Assembly)`; package `Microsoft.AspNetCore.Components.WebAssembly.Server`. Client: `AddScoped<SampleSession>()`, `AddModRouter(AppRoutes.Configure)`, DevTools in Development. `App.razor` renders `<Routes @rendermode="InteractiveAuto" />`.

- [ ] **Step 1: Add the failing checks** `auto` (port 5302, project `samples/Hosting/Auto/Server`): the Task 3 checks, plus: reload `/books` up to 60 s apart by 3 s until clicking `book-link-2` shows `loaded-in` = `browser`; then repeat `hosting` check 4 in that state.
- [ ] **Step 2: Run, expect failure.**
- [ ] **Step 3: Build the sample.** `loaded-in` is the spec's visible note of where the loader ran.
- [ ] **Step 4: README**, including the WebAssembly-only variant (`InteractiveWebAssembly` in `App.razor`, drop `AddInteractiveServerRenderMode`); `docs/samples.md` row.
- [ ] **Step 5: Verify:** `node samples/tools/smoke.mjs auto` and the consistency tests pass.
- [ ] **Step 6: Commit** — "Add the Auto hosting sample"

---

### Task 5: Static SSR: check, then sample or limitation

**Files (spike):** a throwaway Web App in the session scratch folder referencing `ModRouter.Server` by path. Nothing from it is committed.

- [ ] **Step 1: Spike.** `MapRazorComponents<App>()` with no interactive render mode, `<ModRouter>` rendered statically, pages from the shared app. It passes only if all of these hold:
  - a deep link renders the page inside the layout, with loader data (not `Loading`)
  - clicking a `RouteLink` (with enhanced navigation) shows the target page and URL
  - the guard answers 302, an unknown address 404
  - no server errors in the log
- [ ] **Step 2a: If it passes**, add smoke checks `staticssr` (port 5303; the Task 3 status checks and `hosting` 1 to 4, 6, 7), run them to see them fail, then build `samples/Hosting/StaticSsr/`. It has no circuit, so sign-in differs: `CookieSession : SampleSession` reads a `sample-user` cookie; `SignInPage` is a plain link `sign-in` to `/sign-in-as?returnUrl=...`, a minimal endpoint that sets the cookie and `LocalRedirect`s to `Local(returnUrl)`; run check 5 against it. `Routing/` and the other pages stay identical. Add the README, the `docs/samples.md` row and a "Static SSR only" row in `hosting.md`'s render modes table.
- [ ] **Step 2b: If it fails**, build nothing. Add to `known-limitations.md` a row with status **open** that says what failed and the trigger to reopen it, add the matching row to `hosting.md`'s table, and report it to the user.
- [ ] **Step 3: Final verification.** `dotnet test ModRouter.Test`, `dotnet build samples/Samples.slnx -c Release`, `node samples/tools/smoke.mjs`, `dotnet docfx docs-site/docfx.json`. Expected: all pass, no new docfx warnings.
- [ ] **Step 4: Commit** — "Add the static SSR sample" or "Record that static SSR is not supported"
