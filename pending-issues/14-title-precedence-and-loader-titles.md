# Define title precedence; allow titles derived from loader data

Tier 3. `0.1.0-preview.6`. Related skill gotchas: 19, 48, 38.

## Need

The docs do not say whether a component's `<PageTitle>` or the router's `title:` wins, and nested `<PageTitle>` in child components
behaved as "router title on navigation, child title after render". Apps removed every `PageTitle` to get one predictable source. A route
hosting an adapter component with no `title:` reverted the document title to the default. Titles that include a record id or name
(`Order 1042 - Orders`) need per-page code because `title:` is static.

## Proposal

- Document precedence (router title, `PageTitle`, nesting) and make it deterministic.
- `title:` accepting a factory that reads loader data and route values: `title: data => $"Order {data.Get<Order>().Number}"`.
- A default title for hosted/adapter routes inherited from the nearest ancestor that has one.

## Acceptance

- The document title for a nested chain is the deepest titled level, formatted by `Title.Format`, and updates when loader data changes.

## Resolution

**Docs only.** The title is deliberately the leaf's (an index route inherits its parent's); inheritance for adapter routes would change breadcrumbs, so give the hosting route its own `title`. `title` already takes a factory of route values (`Func<RouteParameters,string>`). Precedence against `PageTitle` documented. A title from loader data is not built: it would need a state-only title separate from the breadcrumb label.
