# Deferred loader values as a first-class API

Tier 3. `0.1.0-preview.6`. Related skill gotchas: 14, 17.

## Need

`ModRouteData.FindDeferred` is not public, so components use `Data.Deferred<T>(name)` and await `.Task` themselves in
`OnParametersSetAsync`. `ModDeferred<T>` would force the form markup into a child component. Every pane then re-implements the same
guard: remember the pending deferred object, await it, and ignore the result unless `ReferenceEquals(deferred, pending)` still holds
before and after the await.

## Proposal

- Document `Data.Deferred<T>(name)` as the supported accessor.
- A small helper or base type that owns the pending-completion guard (for example `await Data.AwaitDeferredAsync<T>(name, onLoaded)`),
  so a stale completion is dropped automatically.
- Optionally a variant of `ModDeferred<T>` that does not require a child component.

## Acceptance

- A pane that switches records quickly never applies a stale completion, with no hand-written reference comparison.

## Resolution

**Docs only for now.** `Data.Deferred<T>(name)` is already public and documented. The stale-completion watcher helper is optional and not built.
