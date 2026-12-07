# Styling

The optional default stylesheet and the CSS variables and class hooks of ModRouter's components. Back to the [README](../README.md).

## Styling

ModRouter's components render plain, accessible markup with no inline styles. Each part carries a class hook, and the package
ships an optional stylesheet that styles those hooks through CSS variables. Include it once, in `index.html` (WebAssembly) or
`App.razor` (Web App):

```html
<link rel="stylesheet" href="_content/ModRouter/mod-router.css" />
```

Leave it out and nothing is styled: the hooks are there for your own CSS.

### Changing the look

Set the variables, on `:root` for the whole app or on any element for the part of the page inside it:

```css
:root {
    --mod-accent: #0f766e;
    --mod-progress-height: 2px;
    --mod-breadcrumb-separator-opacity: 0.35;
}

.sidebar {
    --mod-route-link-active-weight: 700;
}
```

Link the stylesheet **before** your own. Every selector is a single class, plus a state where needed (`:hover`,
`[aria-disabled]`), so a class rule of yours that comes later wins over it: `.mod-breadcrumb-link { color: teal; }` is
enough, with no `!important`. Element resets such as Tailwind's `a { color: inherit }` have a lower specificity, so they do
not undo the stylesheet. (The stylesheet does not use a cascade layer on purpose: any style outside a layer, a reset
included, beats every layered rule.)

### Variables

| Variable | Default | Styles |
|---|---|---|
| `--mod-accent` | `#2563eb` (`#60a5fa` in a dark color scheme) | the default of every accent below |
| `--mod-progress-color` | `--mod-accent` | the moving part of the progress bar |
| `--mod-progress-track` | `transparent` | the bar's track |
| `--mod-progress-height` | `3px` | the bar's height |
| `--mod-progress-z-index` | `1000` | the bar's stacking order |
| `--mod-progress-duration` | `1.2s` | one sweep of the bar |
| `--mod-progress-position` | `fixed` | the bar's positioning: `absolute` keeps it inside the nearest positioned container, such as a framed pane |
| `--mod-progress-trickle-duration` | `5s` | how long a `Trickle` bar takes to creep to 80% |
| `--mod-breadcrumb-gap` | `0.5em` | the space between a crumb and its separator |
| `--mod-breadcrumb-font-size` | `inherit` | the trail's text size |
| `--mod-breadcrumb-link-color` | `inherit` | a crumb link |
| `--mod-breadcrumb-link-hover-color` | `--mod-accent` | a crumb link under the pointer |
| `--mod-breadcrumb-current-color` | `inherit` | the current page's crumb |
| `--mod-breadcrumb-current-weight` | `600` | the current page's crumb |
| `--mod-breadcrumb-separator-color` | `currentColor` | the separator |
| `--mod-breadcrumb-separator-opacity` | `0.5` | the separator |
| `--mod-route-link-active-color` | `--mod-accent` | a route link to the current page |
| `--mod-route-link-active-weight` | `600` | a route link to the current page |
| `--mod-route-link-disabled-opacity` | `0.5` | a disabled route link |
| `--mod-route-error-color` | `inherit` | the default error message |
| `--mod-route-error-background` | a light red tint | the default error message |
| `--mod-route-error-border` | `#dc2626` (`#f87171` dark) | the default error message's left edge |
| `--mod-route-error-padding` | `0.75em 1em` | the default error message |
| `--mod-route-error-radius` | `4px` | the default error message |

### Class hooks

| Component | Element | Classes |
|---|---|---|
| `ModNavigationIndicator` without content | `div role="progressbar"` (its accessible name is `Label`, "Loading" by default) | `mod-navigation-progress` (`Trickle` adds `mod-navigation-progress-trickle`, then `-run`, `-done` or `-fade`, around a `mod-navigation-progress-fill` child) |
| `RouteBreadcrumb` | `nav`, `ol`, `li` | `mod-breadcrumb` (then `Class`), `mod-breadcrumb-list`, `mod-breadcrumb-item` |
| | a crumb link, the current page, the collapsed middle, the separator | `mod-breadcrumb-link`, `mod-breadcrumb-current`, `mod-breadcrumb-ellipsis`, `mod-breadcrumb-separator` |
| `RouteLink` | `a` | `mod-route-link` (then `Class`), plus `mod-route-link-active` while it points at the current page; a disabled link has `aria-disabled="true"` |
| An error or not-authorized level without a fragment of its own | `div role="alert"` | `mod-route-error` (and `data-mod-route-error` with the error kind) |

The class names are stable API: they change only in a major version, like any public member. The look of the stylesheet is not:
a release may refine it, so pin what you depend on with the variables.

### Page transitions

With [view transitions](navigation.md#view-transitions) on, the stylesheet animates the routes named `fade`, `slide` or `lift` (200 ms).

- Put `class="mod-page-transition"` on the element that holds the page, so headers and sidebars stay still. If the page scrolls inside an element, put it on that element.
- Only one element on screen may carry the class. With two, the browser skips the animation and just switches the page.
- Without the class, `slide` and `lift` have no effect and `fade` is the browser's cross-fade.
- A sticky header over a window-scrolled page can be covered during the animation. Give it a `view-transition-name` of its own.

### What the stylesheet does

- **Progress bar:** an indeterminate bar along the top edge of the window, shown only while a navigation outlasts the
  indicator's `Delay`. With `prefers-reduced-motion` it stands still instead of sweeping.
  With `Trickle` it creeps to 80%, runs to the end when the page commits and fades; the percentage is cosmetic.
- **Breadcrumb:** the crumbs in one line that wraps when it must, with no list bullets; the current page is bold and the
  separators are faded.
- **Route link:** the link to the current page takes the accent color and weight, and a disabled link is faded. Other
  links keep the app's own link style.
- **Error message:** the plain message a level shows when you give it no error fragment, as a tinted box with a red edge.

Your own fragments (`NotAuthorized`, `Error`, the indicator's content) are never styled.
