# Samples reorganization

Size: a project. Status: waiting for approval (written 2026-12-07).

## Why

The samples are uneven and hard to choose between. `ModRouter.Sample` is mostly a browser-test rig (hidden modes, more than
a hundred assertions, notes by development slice), the CRM is a guided tour, and several things a reader looks for (each
hosting model, each way of declaring routes, streaming, transitions) have no sample of their own. The docs point at the
samples loosely.

## Goals

- One `samples/` folder, separate from the docs, where every sample looks and is laid out the same way.
- A sample for each supported Blazor app type, for each route source, for deferred values and streams, for transitions, and
  for migrating from the built-in `Router`.
- Docs that say which sample shows what, and quoted code that cannot drift.

## Non-goals and anti-goals

- No change to the library. If a sample needs one, stop and ask.
- No Blazor Hybrid sample (documented as not handled).
- No finger-following swipe in the mobile sample.
- No Workspace (outlets, kept-alive tabs) or Modular (lazy-loaded libraries) sample in this round.
- No new live demo: only the CRM is published to GitHub Pages, at the same address.
- Failure: a reader has to learn the shared code to understand how a sample routes, or the browser checks lose coverage.

## Approaches

| | What | Trade-off |
|---|---|---|
| **A. Shared look and data, own routing code (picked)** | `samples/Shared` holds theme, UI pieces and data; each sample owns its routes and pages | Copying a sample out means taking `Shared` too |
| B. Fully self-contained | Each folder stands alone | The same styling and data repeated about ten times, which drifts |
| C. One shared app, thin hosts | Pages written once; samples are wiring only | A sample cannot be read in one place, and `@page` attributes live on pages, so the route-source samples do not fit |

A was picked: consistency is the goal, and what a reader studies stays inside the sample.

## Layout

```
samples/
  README.md              how to run them; links to the guide page that compares them
  Samples.slnx
  Shared/                Razor class library: stylesheet, shell, route readout, data
  Hosting/
    WebAssembly/         standalone
    Server/              Blazor Web App, interactive Server, prerendered
    Auto/                Blazor Web App, InteractiveAuto (+ .Client project)
    StaticSsr/           only if the check below passes
  Routes/
    Fluent/
    Pages/
    Markup/
  Features/
    Streaming/           Client + Api
    MobileTransitions/
    Migration/           Before + After
  Crm/                   moved from ModRouter.Crm
```

`ModRouter.Sample` becomes `ModRouter.BrowserTests` and `ModRouter.Sample.Extra` becomes `ModRouter.BrowserTests.Extra`.
Both stay at the repository root beside the other test projects: they are not samples, and the docs stop presenting them as
one. Their behavior and checks do not change.

## What every sample shares

- A small bookshop domain (books, authors, a sign-in) with fixed data and a fake session.
- The `Shared` shell: header, navigation, a "what to try" panel with a link to the sample's source, and a one-line readout of
  the matched route and its parameters. The shell takes navigation links from the sample and never declares routes, guards
  or loaders.
- Plain CSS, light and dark following the system. No Node, no UI library.
- `net10.0`, project and namespace `ModRouter.Samples.<Name>`, a fixed local port per sample from 5300 up, recorded in
  `launchSettings.json` and the README.
- The same folders: `Program.cs`, a routes file or component, `Pages/`, `Routing/` (guards, loaders), `README.md`.
- The README sections, in order: **What it shows**, **Run it**, **Read these files first**, **Docs**.
- A `.razor.cs` beside every component, as in the library.
- The DevTools route inspector, in Development only.
- A project reference to `ModRouter`, not the NuGet package, so a sample always shows the current code. The README gives the
  package command.

The CRM is the exception: it moves and keeps its own look, Tailwind build, assembly name and guide. It gets the README
sections and nothing else.

## The samples

### Hosting

One small app in each: home, book list, book details with a loader, a guarded account page with sign-in, not found. Routes
are `@page` plus `Route*` attributes, found with `AddPages`, because prerendering needs `@page` on every routed component.
Standalone WebAssembly uses the same pages, so the only differences between the four are hosting.

- **WebAssembly:** the minimum setup.
- **Server:** `ModRouter.Server`, the HTTP status of a server-rendered page, `UseStatusCodePagesWithReExecute`, and
  `PersistLoaderData` so the loader runs once.
- **Auto:** shared registration in `.Client`, and a visible note of whether the circuit or WebAssembly ran the last loader.
  The README shows the change that makes it WebAssembly-only (`InteractiveWebAssembly`), which has no sample of its own.
- **StaticSsr:** first a throwaway check that a Web App with no interactivity routes, links, redirects and answers status
  codes correctly. If it does, build the sample and add the mode to `docs/hosting.md`. If not, drop the sample, record the
  gap in `docs/known-limitations.md`, and say so.

### Routes

The same standalone WebAssembly app three times, with the same URLs and screens: the hosting app plus nested tabs on a book,
a query-string filter, titles, breadcrumbs, a leave guard on an edit form and an alias. Each README has a table of what that
source cannot express and how the sample handles it.

- **Fluent:** everything in one routes file; also shows what only the map can do: groups, redirect rules, computed titles.
- **Pages:** `@page` with `[RouteName]`, `[RouteParent]`, `[RouteIndex]`, guard and loader attributes, and the generated
  typed helpers.
- **Markup:** `<Routes>` with `ModRouteEntry`. WebAssembly only, since markup routes do not work with prerendering.

### Streaming

A WebAssembly client and an ASP.NET Core API. The API simulates a long-running catalog query and writes results as it finds
them (`IAsyncEnumerable<T>`); the client reads them with response streaming into a loader's `Stream`.

It shows, each on screen and labelled:

- the page appearing from critical data before anything slow;
- several `Defer` values arriving at different times;
- one deferred value that fails, with retry;
- a result stream with `Fallback`, `InProgress`, a running count, and `Empty`;
- a stream that fails part way and keeps what it had;
- cancellation: leaving the page or starting a new search stops the query on the server, and the page shows the API's count
  of running queries to prove it;
- a speed control for the simulated query.

### MobileTransitions

A standalone WebAssembly app styled as a phone app (full screen on a phone, a phone-width column on a desktop): shelves, then
a shelf's books, then a book, then its author.

- Forward: the new page slides in from the right over the old one, which moves partly left and dims.
- Back: the top page slides out to the right and reveals the one under it.
- The header stays put; only the page area moves. About 350 ms.
- Done with `.Transition(...)`, `ViewTransitions.Enabled` and the sample's own CSS keyed on `data-mod-transition` and
  `data-mod-direction`. The built-in `slide` preset (24 px and a fade) is not used.
- The in-app Back button goes back in history, because the router reads direction from history.
- Reduced motion and browsers without view transitions get an instant change.

Check on a real iPhone: Safari's own edge swipe may animate on top of the router's transition. If it does, document it in
the README. Deep links have no history to go back to; the Back button then goes to the parent.

### Migration

`Before` is an ordinary Blazor WebAssembly app on the built-in `Router` with `@page` and `[Authorize]`. `After` is the same
app on the compatibility layer. The README lists every changed line, and a test checks that the pages are identical.

## Documentation

- A new guide page, `ModRouter/docs/samples.md`: the one table of samples ("I want to see... / open this / run it with").
  Add it to `ModRouter/README.md`, `docs-site/ModRouter/toc.yml`, the docs landing page and the root README.
- Each reference page that has a sample ends its introduction with a "See it running" link: hosting, route sources, routing,
  navigation (loaders, streams, transitions), authorization, compatibility, typed routes.
- Links from docs pages to samples are absolute GitHub URLs, since sample folders are not part of the docs site.
  `DocumentationLinkTests` checks that each such URL under `samples/` names a file or folder that exists.
- `CrmSnippetTests` becomes a sample snippet test over every docs page: a fenced block whose first line names a file under
  `samples/` must consist of lines in that file. Lessons must still quote at least once. Lesson fences are updated to the
  new CRM paths.
- Remove the old sample README from `docfx.json`.
- Update `CLAUDE.md`, `PRODUCT.md`, the root README's layout table and `development.md` for the new paths.

## Checks

- A test fails when a sample folder lacks the README sections, is missing from `Samples.slnx`, or is not listed in
  `docs/samples.md`.
- CI builds `Samples.slnx` and runs one browser smoke check per sample: it starts, a deep link renders, and the sample's
  main behavior works.
- The `browser` job and `verify-all.mjs` keep running against `ModRouter.BrowserTests` with the same assertions.
- The docs workflow publishes the CRM from its new path to the same URL.

## Order of work

Each phase ends with a passing build and is its own pull request.

1. Move and rename: CRM, browser-test projects, paths in CI, tests and docs.
2. `Shared`, the hosting samples, the consistency test and the smoke checks.
3. Route-source samples.
4. Streaming.
5. MobileTransitions.
6. Migration.

`docs/samples.md` starts in phase 1 with the CRM and grows with each phase.

## Calls made while writing

Not discussed in conversation; check these.

- The bookshop domain.
- `net10.0` (long-term support), although the old sample is on `net11.0`.
- No separate sample for interactive WebAssembly inside a Web App; the Auto README covers it.
- Hosting samples use page attributes for their routes.
- Streaming has its own small API rather than being added to a hosting sample.
- Migration as a before and after pair.
- The old sample keeps running unchanged under a test name rather than being retired.
- The route inspector in every sample.

## Left to the builder

Visual design of the shell, data values, file names inside a sample, how the smoke checks share code with
`ModRouter.BrowserTests/tools`, and the exact markup of the "what to try" panel.
