# Samples Phase 3: Route Sources Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The same small app three times, with its routes declared in the fluent map, with page attributes and in markup.

**Architecture:** Three standalone WebAssembly apps under `samples/Routes/`, each using `samples/Shared`. Their screens and their `Routing/` classes are identical (a test holds them so); only the route declarations differ. One browser check function runs against all three, so they behave alike.

**Tech Stack:** .NET 11, Blazor WebAssembly, ModRouter (project references), ModRouter.Generators (Pages only), NUnit, Node 22 + headless Chrome.

**Spec:** `docs/superpowers/specs/2026-12-07-samples-reorganization-design.md`

## Global Constraints

- No change to the library. If a sample needs one, stop and ask.
- Folders `samples/Routes/{Fluent,Pages,Markup}`; projects and namespaces `ModRouter.Samples.{FluentRoutes,PageRoutes,MarkupRoutes}` (so that no namespace reads `Samples.Pages.Pages`); ports 5304, 5305, 5306.
- Plain CSS (the `Shared` stylesheet), no Node build, no UI library. DevTools in Development only. Project references, not packages.
- A `.razor.cs` beside every `.razor` except `_Imports.razor`.
- README sections in order: **What it shows**, **Run it**, **Read these files first**, **Docs**; each also has a table "What this source cannot express".
- Same shape of project files as `samples/Hosting/WebAssembly` (csproj, `wwwroot/index.html`, `launchSettings.json`).
- Commits carry no Claude co-author trailer. Stop only the servers you started; if Visual Studio is debugging a sample, ask.
- Work stays on `samples-reorganization`, on top of phases 1 and 2.

## Review Focus

- Back button with an unsaved note: the address and the form stay, and the question shows.
- A second link clicked while the question is open: one question remains, and its answer applies to the latest navigation.
- Typing in the book filter: focus stays in the box.
- `/books/999` and `/books/999/edit`: "No such book", no error.
- History jumping from one book's unsaved note to another book's edit page: asks, never carries the text across.

## The app all three declare

| Address | Name | Component | Title | Extras |
|---|---|---|---|---|
| `/` | `home` | `HomePage` | Home | |
| `/books`, alias `/library` | | `BooksSection` (`<ModRouterOutlet />`) | Books | |
| &nbsp;&nbsp;index | `books` | `BooksPage` | | `?q=` filter |
| &nbsp;&nbsp;`{id:int}` | `book` | `BookPage` (heading, tabs, outlet) | the book's title; "Book" where a title cannot be computed | `BookLoader` |
| &nbsp;&nbsp;&nbsp;&nbsp;index | | `BookOverviewPage` | | |
| &nbsp;&nbsp;&nbsp;&nbsp;`author` | `book-author` | `BookAuthorPage` | Author | |
| &nbsp;&nbsp;&nbsp;&nbsp;`edit` | `book-edit` | `BookEditPage` | Edit note | `UnsavedChangesGuard` as leave guard |
| `/account` | `account` | `AccountPage` | Account | `SignedInGuard` |
| `/orders` | `orders` | `OrdersPage` | Orders | `SignedInGuard` |
| `/sign-in` | `sign-in` | `SignInPage` | Sign in | |

`/account` and `/orders` share their guard through a pathless group (`MembersSection`, an outlet only) where the source has groups. Unmatched addresses show `NotFoundPage` (no route of its own). Fluent alone adds the redirect `/shop/{id:int}` → `book`.

**Test ids:** `nav-books`, `nav-account`, `nav-orders`, `book-filter`, `book-link-{id}`, `book-title`, `no-book`, `tab-overview`, `tab-author`, `tab-edit`, `note`, `author-name`, `note-input`, `save-note`, `discard-prompt`, `keep-editing`, `discard`, `account-user`, `sign-in`, `not-found`.

**`Routing/` (identical in all three):**

```csharp
public sealed record BookDetails(Book? Book, Author? Author);
public sealed class BookLoader : IRouteLoader;          // 400 ms delay, as in the hosting samples
public sealed class SignedInGuard : IRouteGuard;        // as in the hosting samples
public sealed class BookNotes { string Get(int bookId); void Save(int bookId, string text); }   // scoped, in memory
public sealed class NoteDraft                           // scoped: what the edit page is typing, and the open question
{
    int BookId; string Text; bool IsDirty; bool Asking; event Action? Changed;
    void Begin(int bookId, string saved);               // does nothing when already editing this book
    void Discard();                                     // back to the saved text
    void MarkSaved();                                   // the typed text is now the saved one
    void Reset();                                       // forgets the draft (the page is gone)
    Task<bool> ConfirmDiscardAsync(CancellationToken cancellationToken);
    void Answer(bool discard);
}
public sealed class UnsavedChangesGuard(NoteDraft draft) : IRouteLeaveGuard;   // clean: allow; else ask; yes: Discard() and allow; no: cancel
```

The question must not outlive its navigation:

```csharp
public async Task<bool> ConfirmDiscardAsync(CancellationToken cancellationToken)
{
    _answer?.TrySetResult(false);                       // an older question is no longer wanted
    var answer = _answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    Changed?.Invoke();
    using var registration = cancellationToken.Register(() => answer.TrySetCanceled(cancellationToken));
    try { return await answer.Task; }
    finally { if (_answer == answer) { _answer = null; Changed?.Invoke(); } }
}
```

**Pages worth pinning:**

- `BooksPage`: `[SupplyParameterFromQuery(Name = "q")] string? Q`; the input filters on `oninput` and navigates with `ModNavigationOptions { ReplaceHistory = true, Focus = false, Scroll = false, Announce = false }`.
- Child pages of a book take their data from `[CascadingParameter] ModRouteData` (`GetRequired<BookDetails>()`), not from an `Id` parameter. `BookPage` shows "No such book" and no tabs or outlet when `Book` is null.
- `BookEditPage`: `Draft.Begin` in `OnParametersSet`; `Draft.Reset` on dispose; renders `discard-prompt` while `Draft.Asking`; `<NavigationLock ConfirmExternalNavigation="@Draft.IsDirty" />`; implements `IRouteNavigationLock`, asking through `UnsavedChangesGuard` only when `context.IsParameterChange`. Save writes `BookNotes`, calls `Draft.MarkSaved()`, then goes to `book`.
- `SignInPage`: copied from `samples/Hosting/WebAssembly`, its `Local` method unchanged.

---

### Task 1: The Fluent sample and the shared browser check

**Files:**
- Create: `samples/Routes/Fluent/` (`ModRouter.Samples.FluentRoutes.csproj`, `Program.cs`, `AppRoutes.cs`, `App.razor[.cs]`, `MainLayout.razor[.cs]`, `_Imports.razor`, `Pages/`, `Routing/`, `wwwroot/index.html`, `Properties/launchSettings.json`, `README.md`)
- Modify: `samples/tools/smoke.mjs`, `samples/Samples.slnx`, `ModRouter/docs/samples.md`, `ModRouter/docs/route-sources.md`, `ModRouter/docs/routing.md`

**Interfaces:**
- Produces: `public static class AppRoutes { public static void Configure(RouteMap routes); }`; `routeSources(page, url, check, { bookTitle })` in `smoke.mjs`; the `Pages/` and `Routing/` folders Tasks 2 and 3 copy.

- [ ] **Step 1: Write `routeSources` and the `fluent` entry** (port 5304). Reuse `drive`. Type into a field by setting `value` and dispatching a bubbling `input` event. Never do a full page load while a note is unsaved (the browser's own prompt would hang the run).
  1. `/books/1`: `book-title` is "Frankenstein"; `document.title` becomes `bookTitle`; the breadcrumb reads `['Home', 'Books', bookTitle]`.
  2. click `tab-author`: path `/books/1/author`, `author-name` present, `book-title` still shown, title `Author`.
  3. `/library`: path stays `/library`, `book-link-1` present.
  4. `/books`, type `frank` in `book-filter`: query `?q=frank`, `book-link-1` present, `book-link-2` absent, `document.activeElement` is the filter; a reload keeps one book.
  5. unsaved note: load `/books/1`, click `tab-edit` (Back in check 6 must stay inside the app), type `draft`; click `tab-overview` → `discard-prompt` shows, path still `/books/1/edit`; `keep-editing` → prompt gone, input still `draft`.
  6. `history.back()` → prompt shows, path is `/books/1/edit` once it settles; `keep-editing`.
  7. click `tab-author`, then `nav-books` with the question open → exactly one `discard-prompt`; `discard` → path `/books`.
  8. open the edit page again from the book: input is empty; type `kept`, click `save-note`: path `/books/1`, no prompt, `note` is `kept`.
  9. history jump between two edit pages: in one page session visit `/books/1/edit`, then `nav-books`, `book-link-2`, `tab-edit`, type `x`, `history.go(-3)` → prompt shows; `discard` → path `/books/1/edit`, input does not read `x`.
  10. `/books/999` and `/books/999/edit`: `no-book` shown.
  11. `/account` signed out → `/sign-in?returnUrl=/account` → `sign-in` → `account-user` is `Ada`; click `nav-orders` → path `/orders`; a fresh load of `/orders` → `/sign-in`.
  12. the four `returnUrl` cases of `hosting` (move that loop into a function both use).
  13. `/nowhere`: `not-found`. No console errors.
  - `fluent` also: `/shop/1` ends at `/books/1`.
- [ ] **Step 2: Run, expect failure.** `node samples/tools/smoke.mjs fluent` → "The provided file path does not exist".
- [ ] **Step 3: Build the sample.** Everything is declared in `AppRoutes.Configure`: computed title with the `Func<RouteParameters, string>` overload of `Route` (`Catalog.FindBook(p.Get<int>("id"))?.Title ?? "No such book"`), `Group(typeof(MembersSection), …)` with `.Guard<SignedInGuard>()`, `.Redirect("/shop/{id:int}", "book")`. `Program.cs`: `AddModRouter(AppRoutes.Configure)`. Layout: shell, `<RouteBreadcrumb Home="Home" />`, `@Body`.
- [ ] **Step 4: README** (table row: no generated typed helpers, because the generator reads attributes only), the `docs/samples.md` row, and "See it running" lines in `route-sources.md` and `routing.md`.
- [ ] **Step 5: Verify:** `node samples/tools/smoke.mjs fluent webassembly` and `dotnet test ModRouter.Test -f net10.0`. If a breadcrumb or title differs from check 1, find out why before changing the check.
- [ ] **Step 6: Commit** — "Add the fluent routes sample"

---

### Task 2: The Pages sample

**Files:**
- Create: `samples/Routes/Pages/` (as Task 1, without `AppRoutes.cs` and `MembersSection`)
- Modify: `ModRouter.Test/SampleConsistencyTests.cs`, `samples/tools/smoke.mjs`, `samples/Samples.slnx`, `ModRouter/docs/samples.md`, `ModRouter/docs/route-sources.md`, `ModRouter/docs/typed-routes.md`

**Interfaces:**
- Consumes: Task 1's `Pages/`, `Routing/`, `routeSources`.

- [ ] **Step 1: Write the failing test** `Route_samples_share_their_screens_and_routing`: for every folder in `samples/Routes`, compare with Fluent's, after the namespace normalizing the hosting test uses:
  - `Routing/*`: same file names, same text;
  - `Pages/*.razor` and `.razor.cs`: same text once lines starting `@page `, `@attribute ` or `@using ` are dropped;
  - allowed differences, by name: `MembersSection.*` may be absent from Pages; `BookEditPage.razor.cs` may differ in Pages.
  - Assert `samples/Routes` holds at least two samples, so it fails now.
- [ ] **Step 2: Run, expect failure.** `dotnet test ModRouter.Test -f net10.0 --filter "FullyQualifiedName~SampleConsistencyTests"`
- [ ] **Step 3: Add the `pages` smoke entry** (port 5305, `bookTitle: 'Book'`), run it, expect failure.
- [ ] **Step 4: Build the sample.** `@page` and `Route*` attributes on each page, nested with `[RouteParent]` and `[RouteIndex]`; `/library` is a second `@page` on `BooksSection`; the guard attribute is repeated on both member pages. `Program.cs`: `AddModRouter(routes => routes.AddPages(typeof(Program).Assembly))`. Reference the generator (`OutputItemType="Analyzer" ReferenceOutputAssembly="false"`); layout links use `RouteNames`, and Save calls `Navigation.NavigateToBookAsync(id)`.
- [ ] **Step 5: README** (table: pathless groups → guard on each page; redirect rules → a `.Redirect` in the map beside `AddPages`; computed titles → static "Book"), the `docs/samples.md` row, "See it running" in `typed-routes.md` and `route-sources.md`.
- [ ] **Step 6: Verify:** `node samples/tools/smoke.mjs pages` and `dotnet test ModRouter.Test -f net10.0`. If `/library` does not work with page attributes, stop and ask: that would be a library gap.
- [ ] **Step 7: Commit** — "Add the page attribute routes sample"

---

### Task 3: The Markup sample

**Files:**
- Create: `samples/Routes/Markup/` (as Task 1, without `AppRoutes.cs`)
- Modify: `samples/tools/smoke.mjs`, `samples/Samples.slnx`, `ModRouter/docs/samples.md`, `ModRouter/docs/route-sources.md`

**Interfaces:** Consumes Task 1's `Pages/`, `Routing/`, `routeSources`.

- [ ] **Step 1: Add the `markup` smoke entry** (port 5306), run it, expect failure.
- [ ] **Step 2: Build the sample.** `App.razor` holds `<ModRouter><Routes>` with nested `ModRouteEntry` for the whole table: `TitleFunc` for the book, `<ModRouteEntry Group Component="typeof(MembersSection)" Guard="typeof(SignedInGuard)">`, `LeaveGuard`, `Loader`, `Aliases`, and a `Loading` fragment. `Program.cs`: `AddModRouter()` with no routes.
- [ ] **Step 3: README** (table: redirect rules → none, because the startup table cannot name a markup route; typed helpers → none; prerendering → not supported, so WebAssembly only), the `docs/samples.md` row.
- [ ] **Step 4: Final verification.** `dotnet test ModRouter.Test`, `dotnet build samples/Samples.slnx -c Release`, `node samples/tools/smoke.mjs`, `dotnet docfx docs-site/docfx.json`. Expected: all pass; docfx shows only its three earlier warnings.
- [ ] **Step 5: Commit** — "Add the markup routes sample"
