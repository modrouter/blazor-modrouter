# Tell components why data changed; support state-preserving list updates

Tier 1 (state loss). `0.1.0-preview.6`. Related skill gotchas: 58, 97, 107.

## Need

A grid bound to an `ObservableCollection<T>` keeps scroll, sort, filter and selection only while the same collection instance is mutated.
A revalidation delivers a new list instance, so apps either rebind (losing grid state) or build a notifier service that edits the
collection by hand. Components also cannot tell a navigation from a revalidation, so "reset filters on a new result" logic misfires on a
background refresh (resetting the user's filter) or the reverse.

## Proposal

- `ModRouteData.Cause` (`Navigation`, `Revalidation`, `Background`), readable in `OnParametersSet`.
- A documented pattern, and optionally a small helper, for reconciling a loader's list into an app-owned `ObservableCollection<T>` keyed on
  id (remove missing, insert new, replace changed, minimal events).
- Optional later: `Router.Patch<T>(routeName, mutate)` to apply a local change to a level's loaded data without calling the loader.

## Acceptance

- After a revalidation with one added, one deleted and one updated row, a bound grid keeps scroll position, sort, filter and selection.
- A component can distinguish the three causes without comparing references.

## Resolution

**Partly done.** `ModRouteData.Cause` (`RouteDataCause.Navigation/Revalidation/Background`) added. Not done on purpose: the `ObservableCollection` reconcile helper (grid-specific; a docs recipe if asked) and `Patch<T>` (a second source of truth next to the notifier pattern).
