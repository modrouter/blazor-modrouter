# Per-route Page Transitions Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A route chooses its page transition by name, Back plays it in reverse, and `fade`, `slide` and `lift` ship in the optional stylesheet.

**Architecture:** A `RouteTransitionMetadata` flows through the three route sources into the compiled table. On a page change `ModRouter` passes the target chain's name and the previous chain's name to `mod-router.js`, which picks one by history direction and puts it on `<html>` for CSS. Animation stays pure CSS over the View Transitions API.

**Tech Stack:** C# (net8.0 to net11.0), Blazor, NUnit + bUnit, plain JavaScript and CSS, Node 22 + Chrome for the browser checks.

**Spec:** `docs/superpowers/specs/2026-12-07-route-transitions-design.md`

## Global Constraints

- Work on branch `route-transitions` from `main`. Commit per task, do not push. No `Co-Authored-By: Claude` trailer.
- `ViewTransitions.Enabled` stays the master switch. With it off, no new JS call is made.
- Unchanged: reduced motion, unsupported browsers, first load, query or fragment changes, error pages, the 300 ms timeout.
- Preset names are `fade`, `slide`, `lift`; `none` means no animation. Names are strings, compared as written.
- CSS sees `data-mod-transition="{name}"` and `data-mod-direction="forward|back"` on `<html>`. No view-transition types.
- Every public member has an XML comment (CS1591). `Core/` references no Blazor or JS.
- `CHANGELOG.md` is CRLF.

## Review Focus

- Two elements with `mod-page-transition` on one page: the browser skips the animation; the page must still switch, with no console error. (Task 3)
- Back after a reload in the middle of the history: still read as `back`. (Task 3)
- Old and new pages of very different heights: neither snapshot is stretched. (Task 3)
- A replace navigation (a redirect, `replace: true`): read as `forward`. (Task 3)
- Back after pages that were not animated (error page, query change): direction still correct. (Task 2)

---

### Task 1: Declare a transition on a route

**Files:**
- Modify: `ModRouter/Core/Definitions/RouteBehaviorMetadata.cs`, `Core/Definitions/RouteMap.cs`, `Core/Compilation/RouteTableBuilder.cs`
- Modify: `ModRouter/Discovery/RouteAttributes.cs`, `Discovery/PageDiscovery.cs`
- Modify: `ModRouter/Components/ModRouteEntry.cs`, `Components/RouteEntryCollector.cs`
- Test: create `ModRouter.Test/RouteTransitionTests.cs`; modify `PageDiscoveryTests.cs`, `DiscoveryFixtures.cs`, `MarkupRoutesTests.cs`, `ArchitectureTests.cs` (both reviewed lists)

**Interfaces (Produces):**
- `public sealed record RouteTransitionMetadata(string Name);` in `ModRouter.Core.Definitions`
- `public RouteMap Transition(string name)`: applies to the route or group declared last; `ArgumentException` for a blank name
- `public sealed class RouteTransitionAttribute(string name) : Attribute` with `string Name`, class only, not inherited
- `[Parameter] public string? Transition` on `ModRouteEntry`

- [ ] **Step 1: Write the failing tests** (follow the `KeepAlive` tests beside each)

```csharp
// RouteTransitionTests.cs
public void Transition_becomes_metadata_on_the_route_declared_last()
    // Compile(map => map.Route("/x", typeof(ShowProbe), name: "x").Transition("slide"))
    // route "x" metadata Get<RouteTransitionMetadata>() == new RouteTransitionMetadata("slide")
public void A_group_can_declare_a_transition()          // compiles, no error
public void A_blank_name_is_rejected()                  // .Transition(" ") throws ArgumentException
public void Two_transitions_or_one_on_a_redirect_are_RT0030()
// PageDiscoveryTests: RouteTransition_becomes_metadata_and_a_blank_name_is_RT0022 (fixtures "Moving", "BadTransition");
// add "RouteTransitionAttribute" to the expected attribute names.
// MarkupRoutesTests: a <ModRouteEntry Transition="lift"> compiles to RouteTransitionMetadata("lift").
```

- [ ] **Step 2:** Run `dotnet test ModRouter.Test -f net10.0 --filter "FullyQualifiedName~RouteTransitionTests"`. Expected: build fails, `Transition` is not defined.
- [ ] **Step 3:** Implement the interfaces. Add `ValidateTransition(RouteDefinition)` beside `ValidateKeepAlive` (RT0030: declared twice, blank, or on a redirect). Include `Transition` in the markup entry's change signature in `RouteEntryCollector`, as `KeepAlive` is.
- [ ] **Step 4:** Run `dotnet test ModRouter.Test -f net10.0`. Expected: all pass.
- [ ] **Step 5:** Commit, including the spec and this plan: `Declare a page transition on a route`.

---

### Task 2: The router chooses the names

**Files:**
- Modify: `ModRouter/ExperienceOptions.cs`, `ModRouter/Components/ModRouter.cs`
- Test: `ModRouter.Test/RouterEffectsComponentTests.cs`

**Interfaces:**
- Consumes: `RouteTransitionMetadata`, read as `chain.Matches[i].Metadata.Get<RouteTransitionMetadata>()`
- Produces:
  - `public string? Name { get; set; }` on `ViewTransitionOptions` (default null)
  - JS call `beginTransition(int timeoutMs, string? forwardName, string? backName)`
  - JS call `markEntry()`, after each committed state has rendered, only when `Enabled`

`forwardName` is the deepest declared name in the new chain, else `Options.ViewTransitions.Name`. `backName` is the same for the previous chain.

- [ ] **Step 1: Write the failing tests**

Add routes `/lifted` (`.Transition("lift")`) and a `/section` (`.Transition("slide")`) with children `a` (none) and `b` (`.Transition("none")`). Existing assertions that read `Calls("beginTransition")[0].GetInt32()` become `[0][0].GetInt32()`.

```csharp
public Task The_names_of_the_new_and_the_previous_page_are_passed()
    // "/" -> "/lifted": args [300, "lift", null];  then "/lifted" -> "/about": args [300, null, "lift"]
public Task The_deepest_declared_name_wins_and_children_inherit()
    // into section/a: forwardName "slide"; into section/b: forwardName "none"
public Task The_default_name_applies_to_routes_that_declare_none()
    // o.ViewTransitions.Name = "fade": "/" -> "/about" passes "fade", "fade"
public Task The_entry_on_screen_is_marked_after_every_page_even_unanimated_ones()
    // Enabled: markEntry count grows after the first load, a query-only change and a page change
public Task Without_the_option_the_entry_is_never_marked()
```

- [ ] **Step 2:** Run `dotnet test ModRouter.Test -f net10.0 --filter "FullyQualifiedName~RouterEffectsComponentTests"`. Expected: the new tests fail.
- [ ] **Step 3:** Implement. Pass `previous` into `RenderInTransitionAsync`. Call `markEntry` in `OnAfterRenderAsync` next to `EndTransitionAsync`, with the same exception handling, getting the module with `ModuleAsync()`.
- [ ] **Step 4:** Run the same command. Expected: all pass.
- [ ] **Step 5:** Commit: `Pass the route's transition names to the browser`.

---

### Task 3: Direction, presets and a browser check

**Files:**
- Modify: `ModRouter/wwwroot/mod-router.js`, `ModRouter/wwwroot/mod-router.css`
- Modify: `ModRouter.Sample/Program.cs`, `MainLayout.razor`, `wwwroot/index.html`, `tools/verify-all.mjs`
- Create: `ModRouter.Sample/tools/verify-transitions.mjs`

**Interfaces:**
- Consumes: the two JS calls from Task 2
- Produces: the `<html>` attributes, and the class `mod-page-transition` (`view-transition-name: mod-page`)

- [ ] **Step 1: Make the sample opt in** only with `?transitions=1` (same pattern as `?scroller=1`), so the other checks are unaffected: `Enabled = true`, the stylesheet linked, `class="mod-page-transition"` on `main#body`, `/customers` `.Transition("slide")`, `/long/{id}` `.Transition("none")`.

- [ ] **Step 2: Write the failing browser check.** Wrap `document.startViewTransition` in the page to record `{name, direction}` from `<html>` for each call. Checks:

| Action | Recorded |
|---|---|
| link `/` to `/customers` | `slide`, `forward` |
| `history.back()` | `slide`, `back` (the name of the page left) |
| `history.forward()` | `slide`, `forward` |
| reload on `/customers`, then Back | `back` |
| navigate with `replace: true` | `forward` |
| to `/long/1` | no call |
| after any transition finishes | neither attribute on `<html>` |
| a second `.mod-page-transition` element injected, then navigate | new page shown, no console error |

- [ ] **Step 3:** Run the sample, then `node ModRouter.Sample/tools/verify-transitions.mjs http://localhost:5199/`. Expected: FAIL.

- [ ] **Step 4: Implement the module.**
  - `historyIndex()`: `history.state?._index`, else 0 (reuse it in `entryKey`).
  - `markEntry()`: `shownIndex = historyIndex()`.
  - `beginTransition(timeoutMs, forwardName, backName)`: direction is `back` when `historyIndex() < shownIndex`, else `forward`. Return false for `none`. Set `data-mod-direction`, and `data-mod-transition` when the name is not null, before starting; remove both when it finishes.
  - Add `started.ready.catch(() => {})` so a skipped animation logs nothing.

- [ ] **Step 5: Add the presets** to `mod-router.css`, scoped as `html[data-mod-transition="…"]::view-transition-…(mod-page)`, 200 ms ease:
  - `fade`: opacity only.
  - `slide`: forward, new enters from 24px right and old leaves 24px left; back mirrors it.
  - `lift`: forward, new rises 12px from scale 0.98 while old fades; back, old drops and shrinks while new fades in.
  - No size animation on `::view-transition-group(mod-page)`, and old and new keep their own height.

- [ ] **Step 6:** Run `node ModRouter.Sample/tools/verify-all.mjs http://localhost:5199/`. Expected: all scripts pass. Look at each preset once in a headed browser, including a short page to a long one.
- [ ] **Step 7:** Commit: `Add transition direction and the fade, slide and lift presets`.

---

### Task 4: CRM and docs

**Files:**
- Modify: `ModRouter.Crm/Crm/CrmRoutes.cs`, `Crm/CrmLayout.razor`, `Program.cs`
- Modify: `ModRouter/docs/navigation.md` (the "View transitions" section), `styling.md`, `configuration.md`, `routing.md` (RT0030), `route-sources.md`, `CHANGELOG.md` (new "Unreleased")

- [ ] **Step 1:** CRM: `o.ViewTransitions.Name = "fade"`, `.Transition("lift")` on the `contact` and `account` routes (each on its own line, because `CrmSnippetTests` compares quoted lines), and `mod-page-transition` on the content wrapper around `RouteBreadcrumb` and the outlet. Remove the `crm-in` entrance animation if it plays on top of the transition.
- [ ] **Step 2:** Docs: the three ways to declare, the default, which name applies forward and back, the presets, the one-element class rule, the `<html>` attributes for custom effects, and RT0030.
- [ ] **Step 3:** Run `dotnet test ModRouter.Test`. Expected: all pass on all four frameworks.
- [ ] **Step 4:** Run the CRM on port 5401 or the next free one and check: list to record lifts, Back reverses it, the sidebar stays still.
- [ ] **Step 5:** Commit: `Use route transitions in the CRM and document them`.
