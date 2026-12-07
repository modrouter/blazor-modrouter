# Per-route page transitions

Size: a small change. Status: approved 2026-12-07.

## Why

Polish for real apps. Today `ViewTransitions.Enabled` gives one cross-fade for every page change, and anything else is
hand-written CSS that cannot differ by route or reverse on Back.

## Goals

- A route chooses its transition by name.
- Back plays the reverse of Forward.
- Three good presets that move only the page area.

## Non-goals and anti-goals

- No catalog of effects, no enum. Apps write any other effect in CSS.
- No per-navigation override (`ModNavigationOptions`), no JavaScript animation hooks.
- Failure: an app that does not opt in looks or behaves differently, or an animation delays a navigation.

## Approaches

| | What | Trade-off |
|---|---|---|
| A. CSS recipes only | Docs and a CRM demo | No new API; no per-route choice or reverse |
| **B. Hooks plus presets (picked)** | Name per route, direction, a few presets | Modest API |
| C. Full catalog | 14 effects in an enum | CSS to maintain forever; many rarely suit an app |

B was picked for polish: it gives the control apps need without the library owning every effect.

## Design

**Declaring a name.** All three route sources, beside the existing `KeepAlive` equivalents:

- `RouteMap.Transition("slide")`
- `[RouteTransition("slide")]` on a page
- `Transition="slide"` on a markup route entry

It is stored as `RouteTransitionMetadata(string Name)`. `ViewTransitions.Name` sets the app-wide default
(unset: the browser's cross-fade, as today). `ViewTransitions.Enabled` stays the master switch.

**Which name applies.** The deepest level of a chain that declares one wins, so a section can set it for its children.

- Forward: the name of the page being opened.
- Back: the name of the page being left, so the effect that brought it in takes it out.
- `"none"`: no animation.

**Direction.** Blazor already keeps an index per history entry (`history.state._index`, which scroll restore uses). The
module compares it with the index of the page on screen: lower is `back`, anything else (including a replace) is
`forward`. The router passes both candidate names to `beginTransition`, and the module picks.

**What CSS sees.** While a transition runs, `<html>` carries `data-mod-transition="{name}"` and
`data-mod-direction="forward|back"`. Attributes are used instead of view-transition types, which browsers got later.

**Presets.** `fade`, `slide` and `lift`, added to the optional `mod-router.css`. They animate the element with the
class `mod-page-transition`, which the app puts on its content area, so headers and sidebars stay still. The class
must be on one element only. Without it, `fade` still works through the browser's default and `slide` and `lift` have
no effect.

**Unchanged.** Reduced motion, unsupported browsers, the first load, query or fragment changes, error pages and the
300 ms render timeout all behave as now.

## Proof

- Unit tests: the metadata from all three sources, and the names chosen for a chain.
- A browser check in the sample: the attributes and direction on a push, Back and Forward.
- The CRM uses it (`lift` into a record, `fade` between sections).
- Docs: Navigation, Styling, Configuration and the changelog. The new public types go in `ReviewedPublicTypes`.

## Left to the builder

Preset timings and distances, which CRM routes get which preset, and how the module records the index on screen.
