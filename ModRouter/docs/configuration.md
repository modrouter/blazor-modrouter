# Configuration

The options AddModRouter takes. Back to the [README](../README.md).

## Configuration

`AddModRouter` takes `ModRouterOptions`.

| Option | Default | What it does |
|---|---|---|
| `ConstraintRegistry` | the built-in constraints | the route constraints available to templates |
| `ValidateComponentBindings` | `true` | checks that route parameters bind to component parameters |
| `AliasBehavior` | `Render` | an alias URL renders in place |
| `Title.Format` | `"{0}"` | the document title format |
| `Title.Default` | null | the title of an untitled route |
| `Title.NotFound` | `"Not found"` | the title when nothing matched |
| `Announce.Enabled` | `true` | the screen-reader announcement |
| `Focus.Enabled` | `true` | moving focus after a navigation |
| `Focus.Selector` | `"h1"` | the element to focus |
| `Focus.Timeout` | 1 s | how long to wait for it |
| `Scroll.Enabled` | `true` | scroll handling |
| `Scroll.Container` | null | the scrolled container; null is the window |
| `Scroll.Restore` | `true` | restore the position on back and forward |
| `ViewTransitions.Enabled` | `false` | see [Navigation](navigation.md) |
| `ViewTransitions.Timeout` | 300 ms | see [Navigation](navigation.md) |
| `ViewTransitions.Name` | null | the [transition](navigation.md#view-transitions) of routes that declare none; null is the browser's cross-fade |
| `Transitions` | off | pages that move and can be swiped back; see [Live transitions](transitions.md#options) |
| `UnmanagedPaths` | `/authentication/` | base-relative paths rendered without guards or loaders and without a location-changing handler; see [Authorization](authorization.md#sign-in-callback-pages-msal-and-other-oidc-libraries) |
| `Pages` | none | the assemblies whose pages are discovered at startup, after the fluent routes |
| `Diagnostics.HistorySize` | 0 | the navigation history; 0 is off; see [Observability](observability.md) |

Startup fails for an invalid title format, a negative focus timeout, a view-transition timeout that is not positive, a [transition option](transitions.md#options) out of range, view and live transitions both on, or a history size outside 0 to 1000.

Also:

- `AddModRouter` registers `TimeProvider.System` if the app has not registered a `TimeProvider`.
- No settings are read and no external service is called.
- The effects use one static web asset, `_content/ModRouter/mod-router.js`; live transitions add `_content/ModRouter/mod-router-transitions.js`.
