# Samples Phase 6: Migration Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A `samples/Features/Migration` sample holding one app twice, on the built-in `Router` and on ModRouter's compatibility layer, so a reader sees exactly what switching changes.

**Architecture:** `Before` is an ordinary standalone WebAssembly app with `@page`, `[Authorize]`, `AuthorizeRouteView`, `FocusOnNavigate` and `NotFoundPage`. `After` is a copy whose only differences are the router reference, its registration and four tag names, and a test holds the README to those differences line by line. The shared shell learns to run without ModRouter, so both apps keep the same frame.

**Tech Stack:** .NET 11, Blazor WebAssembly, `ModRouter.Compatibility`, `Microsoft.AspNetCore.Components.Authorization`, NUnit, headless Chrome smoke checks.

**Spec:** `docs/superpowers/specs/2026-12-07-samples-reorganization-design.md` ("Migration", "What every sample shares", "Documentation", "Checks")

## Global Constraints

- No change to the library. If the sample needs one, or `Before` and `After` behave differently in a smoke check, stop and ask.
- Projects and namespaces `ModRouter.Samples.Migration.Before` and `ModRouter.Samples.Migration.After`, `net11.0`, `Nullable` and `ImplicitUsings` enabled, packages at `11.0.0`.
- Ports: `Before` 5309, `After` 5310, in each `launchSettings.json` (Development) and the README.
- Project references, not packages. `Before` references only `Shared`; `After` references `Shared` and `ModRouter`.
- One README, `samples/Features/Migration/README.md`, with `## What it shows`, `## Run it`, `## Read these files first`, `## Docs` in that order.
- Plain CSS from `Shared`, no Node, no UI library. `SampleShell Title="Bookshop · Migration" Folder="samples/Features/Migration"` in both.
- A `.razor.cs` beside every `.razor` except `_Imports.razor`.
- Each project in `samples/Samples.slnx` once; the sample linked once from `ModRouter/docs/samples.md` as `https://github.com/modrouter/blazor-modrouter/tree/main/samples/Features/Migration`.
- Commits carry no Claude co-author trailer. Keep existing line endings.

## Review Focus

- A signed-out click on a protected link: one redirect, and Back returns to the page before, with no bouncing (Task 1).
- Signing out while on a protected page leaves it (Task 1).
- A signed-in reader on a page for another role is told so, not sent to sign in again (Task 1).
- A link to an address no page has shows the not-found page and its title (Task 1).
- Title and focus after a link click are the same in both apps (Task 1, run again on `After` in Task 2).

---

### Task 1: The app on the built-in Router

**Files:**
- Create: `samples/Features/Migration/Before/{ModRouter.Samples.Migration.Before.csproj, Program.cs, SessionAuthentication.cs, RedirectToSignIn.cs, App.razor[.cs], MainLayout.razor[.cs], _Imports.razor, Properties/launchSettings.json, wwwroot/index.html}`
- Create: `samples/Features/Migration/Before/Pages/{HomePage, BooksPage, BookPage, AccountPage, StaffPage, SignInPage, NotFoundPage}.razor[.cs]`
- Modify: `samples/Shared/SampleShell.razor`, `samples/Shared/SampleShell.razor.cs`, `samples/Samples.slnx`, `samples/tools/smoke.mjs`

**Interfaces:**
- Consumes: `Catalog.Books`, `Catalog.FindBook(int)`, `Catalog.FindAuthor(int)`, `SampleSession`, `SampleShell`; smoke helpers `drive`, `sel`, `signsIn`, `staysInApp`.
- Produces:
  - `SampleShell` works without ModRouter: `bool UsesModRouter` is whether `INavigationService` is registered (`[Inject] IServiceProvider`). Without it, no `ModNavigationIndicator`, `RouteReadout` or `ModRouteInspector`, and the readout line is `<p class="sample-readout">Router: <code data-testid="route-readout">the built-in Blazor Router</code></p>`.
  - `sealed class SessionAuthentication(SampleSession session) : AuthenticationStateProvider` with `SignIn(string name, params string[] roles)` and `SignOut()`, both notifying. Registered scoped, and as the `AuthenticationStateProvider`, with `AddAuthorizationCore()`.
  - `sealed class RedirectToSignIn : ComponentBase`: on initialized, `NavigateTo("sign-in?returnUrl=" + Uri.EscapeDataString("/" + base-relative path), replace: true)`.
  - Pages, each with one `h1` and a `PageTitle`:

    | Page | `@page` | Content |
    |---|---|---|
    | `HomePage` | `/` | a line about the app and a link to `/nowhere` (`broken-link`) |
    | `BooksPage` | `/books` | links `book-link-{id}` |
    | `BookPage` | `/books/{Id:int}` | `h1` `book-title`, `PageTitle` the book's title, author and summary; else `no-book` "No such book" |
    | `AccountPage` | `/account`, `[Authorize]` | `account-user` with the name, button `sign-out` |
    | `StaffPage` | `/staff`, `[Authorize(Roles = "librarian")]` | `staff` |
    | `SignInPage` | `/sign-in` | `sign-in` signs in "Ada"; `sign-in-librarian` signs in "Mary" as `librarian`; follows `returnUrl` only through the same `Local` check as `samples/Hosting/WebAssembly/Pages/SignInPage.razor.cs` |
    | `NotFoundPage` | `/not-found` | `h1` "Nothing here", `PageTitle` "Not found" |

  - `App.razor`, which Task 2 copies:

    ```razor
    <CascadingAuthenticationState>
        <Router AppAssembly="@typeof(App).Assembly" NotFoundPage="typeof(NotFoundPage)">
            <Found Context="routeData">
                <AuthorizeRouteView RouteData="@routeData" DefaultLayout="@typeof(MainLayout)">
                    <NotAuthorized>
                        @if (context.User.Identity?.IsAuthenticated != true)
                        {
                            <RedirectToSignIn />
                        }
                        else
                        {
                            <h1>Librarians only</h1>
                            <p data-testid="no-entry">Your account does not have that role.</p>
                        }
                    </NotAuthorized>
                </AuthorizeRouteView>
                <FocusOnNavigate RouteData="@routeData" Selector="h1" />
            </Found>
        </Router>
    </CascadingAuthenticationState>
    ```
  - `MainLayout`: `NavLink`s Home, Books (`nav-books`), Account (`nav-account`), Staff (`nav-staff`). "What to try": open Account signed out; sign in as Ada and open Staff; click the broken link; run the other app and do the same. No `@using ModRouter.*` anywhere in `Before` except `ModRouter.Samples.*`.
  - `Program.cs` adds `HeadOutlet` at `head::after`. `index.html` links `_content/ModRouter.Samples.Shared/sample.css` and `ModRouter.Samples.Migration.Before.styles.css`, not `mod-router.css`.

- [ ] **Step 1: Write the failing smoke checks**

In `samples/tools/smoke.mjs`, add `{ name: 'migration-before', project: 'samples/Features/Migration/Before', port: 5309, checks: migrationBefore }` and:

```js
// One app before and after the switch of router, so one set of checks.
async function migrated(page, url, check) {
  const { evaluate, path, text, open, click } = drive(page, url);
  const title = () => evaluate(`return document.title;`);
  const headed = heading => `document.querySelector('.sample-main h1')?.textContent.trim() === '${heading}'`;
  const press = id => evaluate(`${sel(id)}.click(); return true;`);
  const voyage = 'Twenty Thousand Leagues Under the Seas';

  await open('/books/1');
  check('a deep link renders the book and its title', [await text('book-title'), await title()], ['Frankenstein', 'Frankenstein']);
  await click('nav-books', `${sel('book-link-2')} !== null`);
  await click('book-link-2', headed(voyage));
  await sleep(500);
  check('a link changes the page, the title and the focus', [await path(), await title(), await evaluate(`return document.activeElement.tagName;`)], ['/books/2', voyage, 'H1']);
  await open('/books/999');
  check('an unknown book says so', await text('no-book'), 'No such book');

  await open('/');
  await press('broken-link');
  await sleep(2000); // the built-in router loads the whole page again for this one
  await waitFor(page, headed('Nothing here'), 60000);
  check('a link to nowhere shows the not-found page', [await path(), await title()], ['/nowhere', 'Not found']);

  await open('/books');
  await press('nav-account');
  await waitFor(page, `location.pathname === '/sign-in' && ${sel('sign-in')} !== null`);
  await evaluate(`history.back(); return true;`);
  await sleep(800);
  check('a signed-out click is redirected, and Back returns to where it was', await path(), '/books');

  await signsIn(page, url, check);
  await click('nav-staff', `${sel('no-entry')} !== null`);
  check('a reader without the role is told so', await path(), '/staff');
  await click('nav-account', `${sel('sign-out')} !== null`);
  await click('sign-out', `location.pathname === '/sign-in'`);
  check('signing out on a protected page leaves it', await evaluate(`return new URLSearchParams(location.search).get('returnUrl');`), '/account');
  await click('sign-in-librarian', `${sel('account-user')} !== null`);
  await click('nav-staff', `${sel('staff')} !== null`);
  check('the librarian gets the staff page', await path(), '/staff');
  await staysInApp(page, url, check);
}

async function migrationBefore(page, url, check) {
  await migrated(page, url, check);
  const { text, open } = drive(page, url);
  await open('/books/1');
  check('it runs on the built-in Router', await text('route-readout'), 'the built-in Blazor Router');
}
```

- [ ] **Step 2: Run to see them fail**

Run: `node samples/tools/smoke.mjs migration-before`
Expected: FAIL, the project does not exist.

- [ ] **Step 3: Make the shell run without ModRouter, then build `Before` to the interfaces above**

Add the project to `samples/Samples.slnx`. The csproj follows `samples/Hosting/WebAssembly`'s, adds `Microsoft.AspNetCore.Components.Authorization`, and references `..\..\..\Shared\ModRouter.Samples.Shared.csproj` only.

- [ ] **Step 4: Run to see them pass**

Run: `node samples/tools/smoke.mjs migration-before webassembly`
Expected: all PASS (`webassembly` shows the shell still behaves with ModRouter).

- [ ] **Step 5: Commit** "Add the migration sample's starting app"

---

### Task 2: The app on ModRouter, the README and the docs

**Files:**
- Create: `samples/Features/Migration/After/` (a copy of `Before`), `samples/Features/Migration/README.md`
- Modify: `After/{App.razor, Program.cs, ModRouter.Samples.Migration.After.csproj, wwwroot/index.html, Properties/launchSettings.json}`, `samples/Samples.slnx`, `samples/tools/smoke.mjs`, `ModRouter.Test/SampleConsistencyTests.cs`, `ModRouter/docs/{samples.md, compatibility.md, authorization.md}`

**Interfaces:**
- Consumes: Task 1's whole `Before` app and `migrated(page, url, check)`; `SourceFiles`, `SamplesRoot` in `SampleConsistencyTests`.
- Produces: the switch, and nothing else:
  - `App.razor`: `Router` → `ModRouter.Compatibility.Router`, `AuthorizeRouteView` → `ModRouter.Compatibility.AuthorizeRouteView`, opening and closing.
  - `Program.cs`: `using ModRouter;`, `builder.Services.AddModRouter();`, and the sample's inspector (`using ModRouter.DevTools;`, `AddModRouterDevTools()` inside `IsDevelopment()`).
  - csproj: a reference to `..\..\..\..\ModRouter\ModRouter.csproj`.
  - `index.html`: `<link rel="stylesheet" href="_content/ModRouter/mod-router.css" />` for the navigation indicator.

- [ ] **Step 1: Write the failing tests**

In `SampleConsistencyTests`:

```csharp
// One side of the migration sample by relative path, with its own name taken out. The ports are the only other difference
// in launchSettings.json, which is left out.
static SortedDictionary<string, string> Migration(string side)
{
    var root = Path.Combine(SamplesRoot, "Features", "Migration", side);
    var files = new SortedDictionary<string, string>(StringComparer.Ordinal);

    foreach (var file in SourceFiles(root, "*").Where(f => Path.GetFileName(f) != "launchSettings.json"))
    {
        var name = Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/');

        files.Add(Neutral(name), Neutral(File.ReadAllText(file).ReplaceLineEndings("\n")));
    }

    return files;

    static string Neutral(string text) => Regex.Replace(text, @"ModRouter\.Samples\.Migration\.(Before|After)", "ModRouter.Samples.Migration.X");
}

// "-line" for what only the first has and "+line" for what only the second has, ignoring indentation and blank lines.
static IEnumerable<string> Changes(string before, string after)
{
    static List<string> Lines(string text) => text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();

    static IEnumerable<string> Only(List<string> lines, List<string> other, char sign)
    {
        var rest = other.ToList();

        return lines.Where(line => !rest.Remove(line)).Select(line => sign + line).ToList();
    }

    return Only(Lines(before), Lines(after), '-').Concat(Only(Lines(after), Lines(before), '+'));
}

[Test]
public void The_migration_apps_differ_only_in_the_files_that_switch_router()
{
    var before = Migration("Before");
    var after = Migration("After");

    Assert.That(after.Keys, Is.EqualTo(before.Keys));
    Assert.That(before.Keys.Where(f => before[f] != after[f]),
        Is.EqualTo(new[] { "App.razor", "ModRouter.Samples.Migration.X.csproj", "Program.cs", "wwwroot/index.html" }));
}

[Test]
public void The_migration_readme_lists_every_changed_line()
{
    var before = Migration("Before");
    var after = Migration("After");
    var listed = new List<string>();
    var inDiff = false;

    foreach (var line in File.ReadAllLines(Path.Combine(SamplesRoot, "Features", "Migration", "README.md")))
    {
        if (line.StartsWith("```", StringComparison.Ordinal))
        {
            inDiff = line == "```diff";
        }
        else if (inDiff && line is ['+' or '-', ..] && line[1..].Trim().Length > 0)
        {
            listed.Add(line[0] + line[1..].Trim());
        }
    }

    var changed = before.Keys.SelectMany(f => Changes(before[f], after[f]));

    Assert.That(listed.Order(StringComparer.Ordinal), Is.EqualTo(changed.Order(StringComparer.Ordinal)));
}
```

In `smoke.mjs`, add `{ name: 'migration-after', project: 'samples/Features/Migration/After', port: 5310, checks: migrationAfter }` and:

```js
async function migrationAfter(page, url, check) {
  await migrated(page, url, check);
  const { text, open } = drive(page, url);
  await open('/books/1');
  check('it runs on ModRouter', (await text('route-readout')).includes('/books/{'), true);
}
```

- [ ] **Step 2: Run to see them fail**

Run: `dotnet test ModRouter.Test -f net10.0 --filter "FullyQualifiedName~SampleConsistencyTests"` and `node samples/tools/smoke.mjs migration-after`
Expected: both migration tests FAIL (no `After`), and the smoke check fails to start.

- [ ] **Step 3: Make `After` and add it to the solution**

Copy `Before` without `bin` and `obj`, rename to `After`, and make only the changes in Interfaces.

- [ ] **Step 4: Write the README and the docs links**

`samples/Features/Migration/README.md`:
- **What it shows:** the switch, as one `###` heading and one ` ```diff ` block per file (`App.razor`, `Program.cs`, the project file, `index.html`), saying which lines are the sample's extras (inspector) or optional (stylesheet). Every page is the same file in both. Then what behaves differently, in short: `[Authorize]` is decided before the page changes; a link to an unmatched address no longer reloads the page; the `NotAuthorized` content sits in a wrapper `div` with `display: contents`. `Before` holds the ModRouter assemblies only because the shared frame references them; its own code uses none.
- **Run it:** both commands, ports 5309 and 5310, and `dotnet add package ModRouter --prerelease` for a real app.
- **Read these files first:** `Before/App.razor`, `After/App.razor`, `After/Program.cs`.
- **Docs:** compatibility, authorization.

`ModRouter/docs/samples.md` row: "An app switched from the built-in `Router`" | the folder link | `dotnet run --project samples/Features/Migration/After`.

A "See it running" line, as line 5 like the other pages, in `compatibility.md` (one app before and after the switch) and `authorization.md` (`[Authorize]` pages enforced by the router's guard), both linking the folder, ending `([all samples](samples.md))`.

- [ ] **Step 5: Run to see them pass**

Run: `dotnet test ModRouter.Test -f net10.0 --filter "FullyQualifiedName~SampleConsistencyTests|FullyQualifiedName~Documentation"` and `node samples/tools/smoke.mjs migration-before migration-after`
Expected: all PASS.

- [ ] **Step 6: Verify everything**

Run, each expected to succeed:
- `node samples/tools/smoke.mjs` (all samples, 0 failures)
- `dotnet test ModRouter.Test` (all four frameworks, 0 failures)
- `dotnet build samples/Samples.slnx -c Release` (no new warnings)
- `dotnet tool restore && dotnet docfx docs-site/docfx.json` (0 errors)

- [ ] **Step 7: Commit** "Add the migration sample on the compatibility layer"

## For your human partner

This is the last phase. After it, the whole `samples-reorganization` branch is ready for the merge decision, and the Safari edge-swipe check on a real iPhone is still yours to do.
