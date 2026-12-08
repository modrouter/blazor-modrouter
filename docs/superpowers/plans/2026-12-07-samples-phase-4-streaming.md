# Samples Phase 4: Streaming Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A `samples/Features/Streaming` sample that shows deferred values and result streams against an ASP.NET Core API that answers slowly.

**Architecture:** `Api/` is an ASP.NET Core app that simulates the queries and also serves the WebAssembly app in `Client/`, so one command runs both on one origin. Loaders call the API: a book page uses `Defer`, a search page uses `Stream` over a streamed JSON array. The layout shows how many queries the API is running, which proves cancellation.

**Tech Stack:** .NET 11, Blazor WebAssembly, ASP.NET Core minimal API, ModRouter fluent routes, headless Chrome smoke checks.

**Spec:** `docs/superpowers/specs/2026-12-07-samples-reorganization-design.md` ("Streaming", "What every sample shares", "Documentation", "Checks")

## Global Constraints

- No change to the library. If the sample needs one, stop and ask.
- Projects and namespaces: `ModRouter.Samples.Streaming` (client), `ModRouter.Samples.Streaming.Api`. `net11.0`, `Nullable` and `ImplicitUsings` enabled, packages at `11.0.0`.
- Port 5307, in `Api/Properties/launchSettings.json` (Development) and the README. The client has no launch settings of its own.
- Project references to `ModRouter` (and `ModRouter.DevTools` through `Shared`, as the other samples), not packages.
- One `README.md`, at `samples/Features/Streaming/`, with `## What it shows`, `## Run it`, `## Read these files first`, `## Docs` in that order. It says how to run outside Development (`dotnet publish`), as `samples/Hosting/Server/README.md` does.
- A `.razor.cs` beside every `.razor` except `_Imports.razor`. Folders in `Client/`: `Pages/`, `Routing/`.
- `SampleShell Title="Bookshop · Streaming" Folder="samples/Features/Streaming"`. The DevTools route inspector in Development only.
- Both new projects in `samples/Samples.slnx` once; the sample linked once from `ModRouter/docs/samples.md` as `https://github.com/modrouter/blazor-modrouter/tree/main/samples/Features/Streaming`.
- Commits carry no Claude co-author trailer. Keep existing line endings.

## Review Focus

- Leaving a page while its answers are pending: the API stops working on them (tests in Tasks 1 and 2).
- A second search before the first ends, and the same search submitted again: one query runs, and it runs (Task 2).
- Search words with spaces, `&` or `#`: the address and the box keep them as typed (Task 2).
- A book number that does not exist: "No such book", and no slow queries start (Task 1).
- A wrong `/api/...` address: 404, not the app's `index.html` (Task 1).

---

### Task 1: The book page with deferred values

**Files:**
- Create: `samples/Features/Streaming/README.md`
- Create: `samples/Features/Streaming/Api/{ModRouter.Samples.Streaming.Api.csproj, Program.cs, QueryLog.cs, Properties/launchSettings.json}`
- Create: `samples/Features/Streaming/Client/{ModRouter.Samples.Streaming.csproj, Program.cs, Contracts.cs, BookshopApi.cs, QuerySpeed.cs, AppRoutes.cs, App.razor[.cs], MainLayout.razor[.cs], RunningQueries.razor[.cs], _Imports.razor, wwwroot/index.html}`
- Create: `samples/Features/Streaming/Client/Pages/{HomePage, BookPage, NotFoundPage}.razor[.cs]`
- Create: `samples/Features/Streaming/Client/Routing/{BookLoader.cs, FlakyPrice.cs}`
- Modify: `samples/Samples.slnx`, `samples/tools/smoke.mjs`, `samples/Shared/wwwroot/sample.css`, `ModRouter/docs/samples.md`

**Interfaces:**
- Consumes: `Catalog.Books`, `Catalog.FindBook(int)`, `Catalog.FindAuthor(int)`, `Book`, `Author`, `SampleShell` from `ModRouter.Samples.Shared`.
- Produces:
  - `Contracts.cs` (namespace `ModRouter.Samples.Streaming`): `record Price(decimal Amount)`, `record Stock(int Copies)`, `record Reviews(int Count, string Best)`, `record Hit(int BookId, string Title, string Branch)`.
  - `QuerySpeed { int StepMs = 500 }`, scoped; the select offers `100` (Fast), `500` (Normal), `2000` (Slow).
  - `BookshopApi(HttpClient http, QuerySpeed speed)`, scoped: `Task<Book?> BookAsync(int id, CancellationToken)` (404 → null), `Task<Author> AuthorAsync(int, CancellationToken)`, `Task<Price> PriceAsync(int id, bool fail, CancellationToken)`, `Task<Stock> StockAsync(...)`, `Task<Reviews> ReviewsAsync(...)`, `Task<int> RunningAsync(CancellationToken)`. Every query sends `?step={speed.StepMs}`.
  - `QueryLog`, singleton in the API: `int Running`; `Task<T> RunAsync<T>(int steps, int stepMs, T answer, CancellationToken aborted)` counts the query while it waits, and uncounts it in `finally`. `stepMs` is clamped to 0–5000.
  - Routes, fluent in `AppRoutes.cs`: `/` "home", `/books/{id:int}` "book" with `.Loader<BookLoader>()`.
  - `data-testid`s used below: `speed`, `running`, `nav-home`, `nav-book` (to book 1), `book-title`, `no-book`, `author`, `price`, `stock`, `reviews` (each present only once its value arrived), `price-error`, `price-retry`.

**API endpoints** (all `GET`):

| Path | Answers after | Counted |
|---|---|---|
| `/api/books/{id:int}` | 100 ms fixed; 404 for an unknown id | no |
| `/api/books/{id:int}/author` | 2 steps | yes |
| `/api/books/{id:int}/price?fail=` | 3 steps; 503 when `fail=true` | yes |
| `/api/books/{id:int}/stock` | 5 steps | yes |
| `/api/books/{id:int}/reviews` | 8 steps | yes |
| `/api/queries/running` | at once, a number | no |
| `/api/{**rest}` | 404 | no |

The API references the client project and `Microsoft.AspNetCore.Components.WebAssembly.Server`, then `MapStaticAssets()` and `MapFallbackToFile("index.html")`. Data for answers comes from `Catalog`; prices, copies and reviews are fixed functions of the book id.

- [ ] **Step 1: Write the failing smoke checks**

In `samples/tools/smoke.mjs`, add `{ name: 'streaming', project: 'samples/Features/Streaming/Api', port: 5307, checks: streaming }` and:

```js
async function streaming(page, url, check) {
  await streamingBook(page, url, check);
}

function slowQueries(page, url) {
  const app = drive(page, url);
  const running = () => app.evaluate(`return Number(${sel('running')}.textContent.trim());`);
  return {
    ...app,
    running,
    present: id => app.evaluate(`return ${sel(id)} !== null;`),
    shows: id => waitFor(page, `${sel(id)} !== null`, 30000),
    // The count is polled, so give it time to change; the check after it says what it became.
    settles: n => waitFor(page, `${sel('running')}?.textContent.trim() === '${n}'`, 8000).catch(() => {}),
    speed: ms => app.evaluate(`const s = ${sel('speed')}; s.value = '${ms}'; s.dispatchEvent(new Event('change', { bubbles: true })); return true;`),
  };
}

async function streamingBook(page, url, check) {
  const { text, open, click, present, shows, settles, running, speed } = slowQueries(page, url);
  const home = () => click('nav-home', `location.pathname === '/'`);
  const book = () => click('nav-book', `${sel('book-title')} !== null`);

  await open('/');
  await speed(2000);
  await book();
  check('the page shows before anything slow', [await text('book-title'), await present('author'), await present('price'), await present('stock'), await present('reviews')], ['Frankenstein', false, false, false, false]);
  await settles(4);
  check('four slow queries are running', await running(), 4);
  await home();
  await settles(0);
  check('leaving the page stops them on the server', await running(), 0);

  await speed(500);
  await book();
  await shows('author');
  check('the deferred values arrive one by one', await present('reviews'), false);
  await shows('reviews');
  await shows('price-error');
  check('one failure leaves the others', [await present('author'), await present('stock'), await present('price')], [true, true, false]);

  await click('price-retry', `${sel('price')} !== null`);
  check('retry brings the price', await present('price-error'), false);

  await open('/books/999');
  await sleep(1500);
  check('an unknown book starts no slow query', [await text('no-book'), await running()], ['No such book', 0]);
  check('an unknown API address is not the app', (await fetch(url + '/api/nope')).status, 404);
}
```

- [ ] **Step 2: Run to see them fail**

Run: `node samples/tools/smoke.mjs streaming`
Expected: FAIL, the project does not exist.

- [ ] **Step 3: Build the API and the client**

- `BookLoader(BookshopApi api, FlakyPrice price) : IRouteLoader`: awaits `BookAsync` as the critical data (`record BookView(Book? Book)`). Only when found, `.Defer` `"author"`, `"price"`, `"stock"`, `"reviews"`, each given `context.LifetimeToken`.
- `FlakyPrice`, scoped: `bool Fails(int bookId)` is true until `void Retried(int bookId)` was called for that book, so a visit left early does not use up the failure.
- `price-retry` calls `price.Retried(id)` then `Navigation.ReloadAsync()`.
- `BookPage`: one labelled row per `ModDeferred`, the label saying what it shows ("Author, deferred, 2 steps"), with `Fallback`, `ChildContent`, and `Error` on the price. A `sample-pending` style in `sample.css` for the fallbacks.
- `MainLayout`: the speed select and `RunningQueries` above `@Body`. `RunningQueries` polls `RunningAsync` every 500 ms with a `PeriodicTimer`, stops on dispose, and keeps the last number if a poll fails.

- [ ] **Step 4: Add the README, the solution entries and the samples page row**

Row: "Deferred values and result streams from a slow API: fallbacks, retry, cancellation" | `dotnet run --project samples/Features/Streaming/Api`. README docs links: navigation, lesson 9, hosting.

- [ ] **Step 5: Run to see them pass**

Run: `node samples/tools/smoke.mjs streaming` then `dotnet test ModRouter.Test -f net10.0 --filter "FullyQualifiedName~SampleConsistencyTests|FullyQualifiedName~Documentation"`
Expected: all PASS.

- [ ] **Step 6: Commit** "Add the streaming sample's deferred book page"

---

### Task 2: The search stream

**Files:**
- Create: `samples/Features/Streaming/Client/Pages/SearchPage.razor[.cs]`, `Client/ResultCount.razor[.cs]`, `Client/Routing/SearchLoader.cs`, `Api/Search.cs`
- Modify: `Api/Program.cs`, `Api/QueryLog.cs`, `Client/BookshopApi.cs`, `Client/AppRoutes.cs`, `Client/MainLayout.razor`, `samples/Features/Streaming/README.md`, `samples/tools/smoke.mjs`, `ModRouter/docs/navigation.md`

**Interfaces:**
- Consumes: Task 1's `Hit`, `QuerySpeed`, `QueryLog`, `BookshopApi`, `slowQueries`.
- Produces:
  - `GET /api/search?q=&step=&breaks=` returns `IAsyncEnumerable<Hit>`. It scans 20 records (for each of the branches Harbour, Station, Hill Street, Old Town: every book), one step each, and yields those whose title, author or branch contains `q`, ignoring case. With `breaks=true` it throws after the third hit. Counted in `QueryLog` while it runs; the iterator takes the request's cancellation token.
  - `BookshopApi.SearchAsync(string words, bool breaks, CancellationToken ct = default) : IAsyncEnumerable<Hit>` over `GetFromJsonAsAsyncEnumerable<Hit>`, `words` escaped with `Uri.EscapeDataString`.
  - Route `/search` "search" with `.Loader<SearchLoader>(RouteReloadPolicy.WhenParametersOrQueryChange)`.
  - `SearchLoader` returns `RouteLoadResult.Create(new SearchRequest(string? Words, bool Breaks))`, plus `.Stream("hits", ...)` only when the query has `q` (`/search` alone shows the form; `?q=` finds everything).
  - `ResultCount` takes `RouteStream<Hit>`, subscribes to `Changed`, renders `found-count`.
  - `data-testid`s: `nav-search`, `search-text`, `search-break` (checkbox), `search-go`, `search-fallback`, `hit` (each, linking to its book), `found-count`, `search-more` (`InProgress`), `search-empty`, `search-error`.

- [ ] **Step 1: Write the failing smoke checks**

Add `await streamingSearch(page, url, check);` to `streaming`, and:

```js
async function streamingSearch(page, url, check) {
  const { evaluate, text, open, click, shows, settles, running, speed } = slowQueries(page, url);
  const hits = () => evaluate(`return document.querySelectorAll('[data-testid="hit"]').length;`);
  const done = () => waitFor(page, `${sel('found-count')} !== null && ${sel('search-more')} === null && ${sel('search-fallback')} === null`, 30000);
  const search = (words, breaks = false) => evaluate(`
    const field = ${sel('search-text')}; field.value = ${JSON.stringify(words)}; field.dispatchEvent(new Event('input', { bubbles: true }));
    const box = ${sel('search-break')}; if (box.checked !== ${breaks}) box.click();
    ${sel('search-go')}.click(); return true;`);

  await open('/');
  await speed(500);
  await click('nav-search', `${sel('search-text')} !== null`);
  await sleep(1000);
  check('no words, no query', await running(), 0);

  await search('');
  await shows('search-more');
  const partial = await evaluate(`return [document.querySelectorAll('[data-testid="hit"]').length, Number(${sel('found-count')}.textContent.match(/\\d+/)[0])];`);
  check('results show while the query still runs, with their count', [partial[0] < 20, partial[0] === partial[1]], [true, true]);
  await settles(1);

  await search('persuasion');
  await shows('search-fallback');
  await sleep(1500);
  check('a new search stops the old query', await running(), 1);
  await click('nav-home', `location.pathname === '/'`);
  await settles(0);
  check('leaving the search stops its query', await running(), 0);

  await speed(100);
  await click('nav-search', `${sel('search-text')} !== null`);
  await search('persuasion');
  await done();
  check('the finished search', await hits(), 4);
  await search('persuasion');
  await shows('search-more');
  await done();
  check('the same words search again', await hits(), 4);

  await search('zzz');
  await shows('search-empty');
  check('nothing found says so', await hits(), 0);

  await search('', true);
  await shows('search-error');
  check('a broken stream keeps what it had', await hits(), 3);

  await search('s & #t', false);
  await shows('search-empty');
  check('the words survive the address', await evaluate(`return [new URLSearchParams(location.search).get('q'), ${sel('search-text')}.value];`), ['s & #t', 's & #t']);

  await open('/search?q=harbour');
  await done();
  check('a deep link runs the search', [await hits(), await text('found-count')], [5, '5 found']);
}
```

- [ ] **Step 2: Run to see them fail**

Run: `node samples/tools/smoke.mjs streaming`
Expected: Task 1's checks PASS, then ERROR (no `search-text`).

- [ ] **Step 3: Build the search**

- The form submits by navigating to `/search?q=…[&breaks=true]`; when that is the address already, it calls `ReloadAsync()`. The box and checkbox take their values from `SearchRequest` when it changes.
- `ModStream T="Hit" Name="hits"` with `Fallback`, `Empty`, `ItemTemplate`, `InProgress` and `Error` ("The search broke off. These are the books found before it did."), each labelled with its fragment's name. `ResultCount` reads "N found".
- The `QueryLog` counting also wraps an `IAsyncEnumerable<T>`.
- If hits arrive only all at once, find which side buffers before changing anything; do not change the library.

- [ ] **Step 4: Finish the docs**

README: "What it shows" lists the spec's seven points; "Read these files first": `Client/Routing/BookLoader.cs`, `Client/Routing/SearchLoader.cs`, `Client/Pages/SearchPage.razor`, `Api/Search.cs`. In `ModRouter/docs/navigation.md`, after the introduction: `**See it running:** deferred values and result streams in the [streaming sample](…/samples/Features/Streaming) ([all samples](samples.md)).`

- [ ] **Step 5: Verify everything**

Run, each expected to succeed:
- `node samples/tools/smoke.mjs` (all samples, 0 failures)
- `dotnet test ModRouter.Test` (all four frameworks, 0 failures)
- `dotnet build samples/Samples.slnx -c Release` (only the three existing CRM BL0016 warnings)
- `dotnet tool restore && dotnet docfx docs-site/docfx.json` (0 errors)

- [ ] **Step 6: Commit** "Add the streaming sample's search"
