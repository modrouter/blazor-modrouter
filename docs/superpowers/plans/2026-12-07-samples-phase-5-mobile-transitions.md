# Samples Phase 5: Mobile Transitions Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A `samples/Features/MobileTransitions` sample that behaves like a phone app: screens slide in going forward and slide out going back.

**Architecture:** A standalone WebAssembly app with nested routes (shelves → shelf → book → author), so "up" is the router's own `NavigateToParentAsync`. One `.Transition("push")` on the root route and the sample's own CSS, keyed on `data-mod-transition` and `data-mod-direction`, animate only the screen under a fixed bar. A few lines of JavaScript make the in-app Back button go back in history, or up when the app was opened straight on a screen.

**Tech Stack:** .NET 11, Blazor WebAssembly, ModRouter fluent routes and view transitions, CSS view transition pseudo-elements, headless Chrome smoke checks.

**Spec:** `docs/superpowers/specs/2026-12-07-samples-reorganization-design.md` ("MobileTransitions", "What every sample shares", "Documentation", "Checks")

## Global Constraints

- No change to the library. If the sample needs one, stop and ask.
- Project and namespace `ModRouter.Samples.MobileTransitions`, `net11.0`, `Nullable` and `ImplicitUsings` enabled, packages at `11.0.0`, as `samples/Routes/Fluent`'s project.
- Port 5308, in `launchSettings.json` (Development) and the README.
- Project reference to `ModRouter` and `Shared`, not packages. Plain CSS, light and dark from the shared variables, no Node, no UI library.
- `SampleShell Title="Bookshop · Mobile" Folder="samples/Features/MobileTransitions"`, with no `Nav`. The DevTools route inspector in Development only. `Shared` is not changed.
- A `.razor.cs` beside every `.razor` except `_Imports.razor`. Folders: `Pages/`, and `Routing/` only if there is something to put in it.
- README sections in order: `## What it shows`, `## Run it`, `## Read these files first`, `## Docs`.
- The project in `samples/Samples.slnx` once; the sample linked once from `ModRouter/docs/samples.md` as `https://github.com/modrouter/blazor-modrouter/tree/main/samples/Features/MobileTransitions`.
- Animation: about 350 ms. The built-in `slide` preset is not used.
- Commits carry no Claude co-author trailer. Keep existing line endings.

## Review Focus

- Opened straight on a deep screen, Back goes up, looks like going back, and does not bounce between two screens (Task 2).
- Back tapped while the previous animation is still running: the right screen, and nothing left half-animated (Task 1).
- On a phone-sized window the app fills it, with no sideways scroll and no sample chrome in the way (Task 2).
- A screen scrolled down: the next one starts at the top, and Back returns to the same place (Task 2).
- A shelf or book that does not exist says so, and Back still works (Task 2).

---

### Task 1: The screens and the push and pop

**Files:**
- Create: `samples/Features/MobileTransitions/{ModRouter.Samples.MobileTransitions.csproj, Program.cs, AppRoutes.cs, Shelves.cs, App.razor[.cs], MainLayout.razor[.cs], _Imports.razor, README.md, Properties/launchSettings.json, wwwroot/index.html, wwwroot/phone.css, wwwroot/back.js}`
- Create: `samples/Features/MobileTransitions/Pages/{Level, ShelvesScreen, ShelfScreen, BookScreen, AuthorScreen, NotFoundPage}.razor[.cs]`
- Modify: `samples/Samples.slnx`, `samples/tools/smoke.mjs`, `ModRouter/docs/samples.md`

**Interfaces:**
- Consumes: `Catalog.FindBook(int)`, `Catalog.FindAuthor(int)`, `SampleShell` from `ModRouter.Samples.Shared`.
- Produces:
  - `record Shelf(string Slug, string Name, int[] BookIds)` and `static Shelves.All`, `Shelves.Find(string)`: `gothic` "Gothic" (1, 4), `voyages` "Voyages" (2, 5), `drawing-room` "Drawing room" (3).
  - Routes, in `AppRoutes.Configure(RouteMap)`, one tree with `.Transition("push")` on its root. `Level` is a component holding only `<ModRouterOutlet />`:

    ```
    "/"                  Level, "Bookshop"
      index              ShelvesScreen  "shelves"
      "shelves/{shelf}"  Level, title: the shelf's name
        index            ShelfScreen    "shelf"
        "{id:int}"       Level, title: the book's title
          index          BookScreen     "book"
          "author"       AuthorScreen   "author", "Author"
    ```
  - `Program.cs`: `AddModRouter(AppRoutes.Configure, o => { o.ViewTransitions.Enabled = true; o.Scroll.Container = ".phone-screen"; })`.
  - `MainLayout` renders, inside the shell: `div.phone` > `div.phone-bar` (the Back button, absent on the "shelves" route and on not found, and the app's name) and `div.phone-screen` holding `@Body`. The layout reads `Navigation.Current` as it renders and does **not** subscribe to `RouteStateChanged`: a render of its own would show the new screen before the browser has pictured the old one. Comment this.
  - `wwwroot/back.js`: `export function goBack()`, in this task just `history.back()`; imported by the layout.
  - `data-testid`s: `back`, `shelf-{slug}`, `book-{id}`, `book-title`, `author-link`, `author-name`, `no-shelf`, `no-book`.

**The animation** (`wwwroot/phone.css`), all under `html[data-mod-transition="push"]`:

```css
/* .phone-screen has view-transition-name: screen, .phone-bar has view-transition-name: bar. */
html[data-mod-transition="push"]::view-transition-group(screen) { overflow: clip; animation: none; }
html[data-mod-transition="push"]::view-transition-old(screen),
html[data-mod-transition="push"]::view-transition-new(screen) {
    animation-duration: 350ms;
    animation-timing-function: cubic-bezier(0.32, 0.72, 0, 1);
    animation-fill-mode: both;
    mix-blend-mode: normal;
}
html[data-mod-transition="push"]::view-transition-new(screen) { animation-name: push-in; }
html[data-mod-transition="push"]::view-transition-old(screen) { animation-name: push-under; }
/* Back: the page on top is the one leaving. */
html[data-mod-transition="push"][data-mod-direction="back"]::view-transition-old(screen) { animation-name: pop-out; z-index: 1; }
html[data-mod-transition="push"][data-mod-direction="back"]::view-transition-new(screen) { animation-name: pop-reveal; }
@keyframes push-in { from { transform: translateX(100%); } }
@keyframes push-under { to { transform: translateX(-30%); filter: brightness(0.7); } }
@keyframes pop-out { to { transform: translateX(100%); } }
@keyframes pop-reveal { from { transform: translateX(-30%); filter: brightness(0.7); } }
```

The screen and bar have opaque backgrounds, so the page on top hides the one under it. On a wide window the shell is a phone-width column (`.sample { max-width: 24rem }`) and `.phone` has a fixed height and a border. Rows are links at least 2.75rem tall.

- [ ] **Step 1: Write the failing smoke checks**

In `samples/tools/smoke.mjs`, add `{ name: 'mobile', project: 'samples/Features/MobileTransitions', port: 5308, checks: mobile }` and:

```js
// Records every view transition the router starts: what ran on the screen, for how long, and whether it is clipped to it.
const screenRecorder = `
  window.__runs = [];
  const original = Document.prototype.startViewTransition;
  Document.prototype.startViewTransition = function (update) {
    const transition = original.call(this, update);
    transition.ready.then(() => {
      const animations = document.getAnimations().filter(a => a.effect?.pseudoElement?.includes('(screen)') && /^p(ush|op)-/.test(a.animationName));
      window.__runs.push({
        names: animations.map(a => a.animationName).sort(),
        ms: animations[0]?.effect.getTiming().duration,
        clip: getComputedStyle(document.documentElement, '::view-transition-group(screen)').overflow,
      });
    }, () => window.__runs.push({ names: 'skipped' }));
    return transition;
  };`;

function phoneApp(page, url) {
  const app = drive(page, url);
  const settled = () => sleep(800);
  return {
    ...app,
    settled,
    present: id => app.evaluate(`return ${sel(id)} !== null;`),
    tap: async id => { await app.evaluate(`${sel(id)}.click(); return true;`); await settled(); },
    ran: () => app.evaluate(`return window.__runs.at(-1)?.names ?? null;`),
    history: async go => { await app.evaluate(`history.${go}(); return true;`); await settled(); },
    // The first screen of a page load is not animated, and the router needs a moment before the next one can be.
    start: async path => { await app.open(path); await settled(); },
  };
}

const push = ['push-in', 'push-under'];
const pop = ['pop-out', 'pop-reveal'];

async function mobileScreens(page, url, check) {
  const { evaluate, path, text, present, tap, ran, history, start } = phoneApp(page, url);

  await start('/');
  check('the first screen has no Back', await present('back'), false);
  await tap('shelf-gothic');
  check('forward slides the new screen in over the old', [await path(), await ran()], ['/shelves/gothic', push]);
  check('for 350 ms, inside the screen', await evaluate(`const r = window.__runs.at(-1); return [r.ms, r.clip];`), [350, 'clip']);
  await tap('book-1');
  await tap('author-link');
  check('down to the author', [await path(), await text('author-name'), await present('back')], ['/shelves/gothic/1/author', 'Mary Shelley', true]);

  const index = () => evaluate(`return window.history.state?._index ?? 0;`);
  const before = await index();
  await tap('back');
  check('Back goes back in history and slides the screen out', [await path(), await index(), await ran()], ['/shelves/gothic/1', before - 1, pop]);
  await history('back');
  check("the browser's own Back does the same", [await path(), await ran()], ['/shelves/gothic', pop]);
  await history('forward');
  check('and forward pushes again', [await path(), await ran()], ['/shelves/gothic/1', push]);

  await evaluate(`${sel('author-link')}.click(); return true;`);
  await waitFor(page, `location.pathname === '/shelves/gothic/1/author'`);
  await evaluate(`${sel('back')}.click(); return true;`);
  await sleep(1500);
  check('Back during the animation lands on the right screen', [await path(), await present('book-title'), await evaluate(`return document.documentElement.hasAttribute('data-mod-direction');`)], ['/shelves/gothic/1', true, false]);

  await page.send('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-reduced-motion', value: 'reduce' }] });
  await start('/');
  await tap('shelf-gothic');
  check('reduced motion changes at once', [await path(), await evaluate(`return window.__runs.length;`)], ['/shelves/gothic', 0]);
  await page.send('Emulation.setEmulatedMedia', { features: [] });
}

async function mobile(page, url, check) {
  await page.send('Page.addScriptToEvaluateOnNewDocument', { source: screenRecorder });
  await mobileScreens(page, url, check);
}
```

- [ ] **Step 2: Run to see them fail**

Run: `node samples/tools/smoke.mjs mobile`
Expected: FAIL, the project does not exist.

- [ ] **Step 3: Build the app to the interfaces above**

Screens have one `h1` each. The shelves screen lists shelves with their book counts; a shelf lists its books; a book shows title, year, summary, a short "About this edition" paragraph and a link to its author; the author screen names the author and lists their books as text. A shelf that does not exist says "No such shelf"; a book that is not on the shelf says "No such book on this shelf".

- [ ] **Step 4: Add the README, the solution entry and the samples page row**

Row: "Pages that slide like a phone app's, forward and back" | `dotnet run --project samples/Features/MobileTransitions`. README docs links: view transitions (`navigation.md#view-transitions`), styling.

- [ ] **Step 5: Run to see them pass**

Run: `node samples/tools/smoke.mjs mobile` then `dotnet test ModRouter.Test -f net10.0 --filter "FullyQualifiedName~SampleConsistencyTests|FullyQualifiedName~Documentation"`
Expected: all PASS.

- [ ] **Step 6: Look at it**

Open it in the Browser pane and screenshot a transition part way (slow it with the browser's animation tools or a temporary longer duration, then put 350 ms back). The screens must not show through each other or spill outside the phone.

- [ ] **Step 7: Commit** "Add the mobile transitions sample"

---

### Task 2: Deep links, the phone window and the docs

**Files:**
- Modify: `samples/Features/MobileTransitions/{MainLayout.razor.cs, wwwroot/back.js, wwwroot/phone.css, README.md}`, `samples/tools/smoke.mjs`, `ModRouter/docs/navigation.md`

**Interfaces:**
- Consumes: Task 1's `goBack`, `phoneApp`, `pop`, `push`.
- Produces:
  - `goBack(): boolean`. Blazor numbers the history entries it adds in `history.state._index`. Above 0: `history.back()`, return true. Otherwise there is nothing of this app behind: mark `<html data-up>`, return false. The mark is removed when the router removes `data-mod-direction` (watch it with a `MutationObserver`).
  - The layout, on false: `Navigation.NavigateToParentAsync(options: new ModNavigationOptions { ReplaceHistory = true })`. Replacing keeps the entry number at 0, so the next Back goes up again instead of returning.
  - CSS: the two Back rules also match `[data-up]`, because a replaced entry reads as forward to the router.

- [ ] **Step 1: Write the failing smoke checks**

Add `await mobilePhone(page, url, check);` to `mobile`, and:

```js
async function mobilePhone(page, url, check) {
  const { evaluate, path, text, present, tap, ran, start } = phoneApp(page, url);

  await start('/shelves/voyages/2/author');
  const entries = await evaluate(`return window.history.length;`);
  await tap('back');
  check('opened deep, Back goes up and looks like going back', [await path(), await ran(), await evaluate(`return window.history.length;`)], ['/shelves/voyages/2', pop, entries]);
  await tap('back');
  check('and up again, not back to where it was', await path(), '/shelves/voyages');
  check('the mark for going up is gone', await evaluate(`return document.documentElement.hasAttribute('data-up');`), false);
  await tap('back');
  check('up to the shelves', [await path(), await present('back')], ['/', false]);
  await tap('shelf-gothic');
  check('a link after going up slides forward', await ran(), push);

  await start('/shelves/nope');
  check('an unknown shelf says so', await text('no-shelf'), 'No such shelf');
  await start('/shelves/gothic/2');
  check('a book from another shelf says so', await text('no-book'), 'No such book on this shelf');
  await tap('back');
  check('and Back still works there', await path(), '/shelves/gothic');

  await page.send('Emulation.setDeviceMetricsOverride', { width: 375, height: 260, deviceScaleFactor: 1, mobile: true });
  await start('/shelves/gothic/1');
  check('on a phone the app is the whole window', await evaluate(`const phone = document.querySelector('.phone').getBoundingClientRect(); return [Math.round(phone.width), Math.round(phone.height), document.documentElement.scrollWidth, getComputedStyle(document.querySelector('.sample-header')).display];`), [375, 260, 375, 'none']);

  const scrolled = () => evaluate(`return Math.round(document.querySelector('.phone-screen').scrollTop);`);
  await evaluate(`document.querySelector('.phone-screen').scrollTop = 60; return true;`);
  await sleep(300);
  const at = await scrolled();
  await tap('author-link');
  check('a new screen starts at the top', [at > 0, await scrolled()], [true, 0]);
  await tap('back');
  check('and Back returns to the same place', await scrolled(), at);
  await page.send('Emulation.clearDeviceMetricsOverride');
}
```

- [ ] **Step 2: Run to see them fail**

Run: `node samples/tools/smoke.mjs mobile`
Expected: Task 1's checks PASS; "opened deep, Back goes up" FAILs.

- [ ] **Step 3: Implement the deep-link Back and the phone window**

In `phone.css`, at `max-width: 30rem`: hide `.sample-header`, `.sample-try` and `.sample-readout`, remove the column's width and padding, make `.phone` `100dvh` tall without border or margin, and pad the bar by `env(safe-area-inset-top)`. `index.html` has `viewport-fit=cover`.

- [ ] **Step 4: Finish the docs**

README "What it shows": the two directions, the still bar, history-based Back and the deep-link fallback, scroll kept per screen, reduced motion and browsers without view transitions changing at once. Under "Run it", how to open it on a phone on the same network (`dotnet run --project samples/Features/MobileTransitions --urls http://0.0.0.0:5308`, which makes it reachable by anyone on that network) and that Safari's own edge swipe has **not yet been checked on a device** and may animate on top of the router's transition. In `ModRouter/docs/navigation.md`, extend the "See it running" line with the mobile sample for view transitions.

- [ ] **Step 5: Verify everything**

Run, each expected to succeed:
- `node samples/tools/smoke.mjs` (all samples, 0 failures)
- `dotnet test ModRouter.Test` (all four frameworks, 0 failures)
- `dotnet build samples/Samples.slnx -c Release` (no new warnings)
- `dotnet tool restore && dotnet docfx docs-site/docfx.json` (0 errors)

- [ ] **Step 6: Commit** "Go up from a deep link in the mobile sample"

## For your human partner

Safari on a real iPhone cannot be checked here. After the build, ask them to open the sample on their phone and swipe from the left edge. If Safari's animation and the router's play on top of each other, replace the README's "not yet checked" sentence with what happens.
