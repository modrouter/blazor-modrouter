# Live transitions

Page changes that move as in a phone app: the old and the new page are both on screen, a change can be turned around while it
runs, and the visitor can swipe back. Back to the [README](../README.md).

**See it running:** the [fluid transitions sample](https://github.com/modrouter/blazor-modrouter/tree/main/samples/Features/FluidTransitions), with a playground for the settings; a whole app built this way, the [CRM for iPhone](https://modrouter.github.io/blazor-modrouter/crm-mobile/) ([all samples](samples.md)).

## Turn them on

```csharp
builder.Services.AddModRouter(AppRoutes.Configure, o =>
{
    o.Transitions.Enabled = true;          // off by default
    o.Transitions.EnableSwipeBack = true;  // off by default
});
```

Link the stylesheet, which holds the timing, the dimming color, the shadow and the background of a moving page:

```html
<link rel="stylesheet" href="_content/ModRouter/mod-router.css" />
```

Going forward, the new page comes in over the old one, which gives way and dims. Going back, the top page leaves and uncovers
the one underneath. Which way a navigation goes is read from the browser history, not from the URL, so the browser's Back and
Forward buttons animate too. The first page of a visit does not animate, and neither does a change of the query or fragment
alone, or a change to or from an error state.

Live transitions and [view transitions](navigation.md#view-transitions) are two ways to do one job. Turning both on stops the
app at startup.

| | View transitions | Live transitions |
|---|---|---|
| What moves | a picture of the old page, taken by the browser | the old page itself, still mounted |
| Interruptible, swipe-back | no | yes |
| Markup added | none | a wrapper element around each page |
| Browsers | those with `startViewTransition` | those with the Web Animations API |

## Choose the transition

The built-in presets, with their constants in `NavigationTransitionNames`:

| Name | What it does |
|---|---|
| `ios` (the default) | the new page slides over the old one, which moves a third as far and dims |
| `slide` | both pages slide together |
| `fade` | a cross-fade |
| `slide-up` | the new page comes up from below |
| `scale-fade` (also `lift`) | a fade with a slight change of size |
| `none` | switch at once |

A name comes from the most specific place that gives one:

1. The navigation: `new ModNavigationOptions { Transition = "slide-up" }`.
2. For a replaced history entry, `Transitions.ReplaceName` (`none` by default; null treats it like any other navigation).
3. The route: `.Transition(name)`, `[RouteTransition(name)]` or `<ModRouteEntry Transition="name">`. Going forward it is the
   route being opened, going back the route being left, so a screen leaves the way it came. The deepest level with a name wins.
4. The outlet: `<ModRouterOutlet Transition="fade" />`.
5. `Transitions.Name`.

The direction can be set by hand, for an "up" button on a page opened straight from a link:

```csharp
await Navigation.NavigateToAsync("people", new ModNavigationOptions
{
    ReplaceHistory = true,
    Transition = NavigationTransitionNames.IOS,
    TransitionDirection = NavigationTransitionDirection.Backward,
});
```

A redirect does not carry these options to the page it goes to.

### A preset of your own

A preset is a function of one number, `p`: 0 is the top page fully shown, 1 is the top page gone. Register it from a module
your page loads, then use the name like a built-in one.

```js
import { registerTransition } from './_content/ModRouter/mod-router-transitions.js';

registerTransition('swing', (p, { parallax, dimming, sign }) => ({
  over: { transform: `translateX(${sign * p * 100}%)`, opacity: 1 - p * 0.4 },
  under: { transform: `scale(${0.94 + 0.06 * p})`, opacity: 1 },
  dim: dimming * (1 - p),
}), { shadow: true });
```

`over` and `under` are the two pages, `dim` the darkening between them, and `sign` is -1 right to left. Return `transform` and
`opacity` only, so the browser can animate off the main thread. A name nobody registered fades and warns in the console.

## Timing and appearance

The stylesheet's variables set the defaults. Override them on `:root`, or on one `.mr-transition-host`.

| Variable | Default |
|---|---|
| `--mr-motion-navigation` | `450ms` |
| `--mr-ease-swipe` | `cubic-bezier(.32, .72, 0, 1)` |
| `--mr-navigation-parallax` | `30%` |
| `--mr-navigation-dimming` | `0.15` |
| `--mr-navigation-shadow` | `-8px 0 24px rgb(0 0 0 / 12%)` |
| `--mr-page-background` | `Canvas` (a page is opaque only while it moves) |

It also defines `--mr-motion-instant`, `-fast`, `-normal` and `-slow`, and the easings `--mr-ease-standard`, `-enter`, `-exit`,
`-spring`, `-bounce`, `-spring-smooth` and `-spring-bouncy` for your own rules. The last two are springs written as `linear()`,
with a `cubic-bezier` for a browser without it.

`Transitions.Duration`, `Easing`, `Parallax` and `BackgroundDimming` win over the variables for the whole app.

### Curve or spring

- `Engine = NavigationAnimationEngine.Curve` (default): a fixed duration and easing. Turned around part way, it carries on from
  where it is, with the share of the time that is left.
- `Engine = NavigationAnimationEngine.Spring`: `Transitions.Spring` (mass 1, stiffness 300, damping 35) decides the duration,
  and a turned-around page keeps its velocity. The defaults do not bounce, and a bouncing spring is stopped at the page's place.

A released swipe always settles with the spring, so it keeps the speed of the finger.

## Layout

Each unnamed outlet puts its pages inside `<div class="mr-transition-host">`, one `.mr-page` per page. Check any CSS that
relied on a page being a direct child of what holds the outlet.

- **Screens of a fixed size** (a phone app's shell): put `class="mr-fill"` on the element around the outlet and give it a
  height. Each page then scrolls on its own and keeps its position while it waits to be returned to.
- **A page that scrolls the window:** nothing to add. The router scrolls as it always does, and the page being left is held
  where it was while it moves.

Only the outlet whose page changes animates: a change of tabs moves the tabs, not the screen around them. Named outlets do not
animate, and neither does a change of layout, because the new layout brings a new outlet. To leave one outlet alone, write
`<ModRouterOutlet Transition="none" />`.

By default a change of route values alone (`/items/1` to `/items/2`) keeps the component and does not animate.
`Transitions.AnimateParameterChanges = true` gives each set of values its own instance and a transition.

## Component lifetime

The page being left stays mounted until its transition ends, so it is disposed later than without transitions. It cannot be
clicked or focused meanwhile (`inert`). With swipe-back on, up to `Transitions.RetainedPages` (3) earlier pages stay mounted and
hidden, with their state; `IKeepAliveRoute` tells a page when it is left and returned to. They are thrown away when the user
signs in or out, as are the pages of `KeepAlive` routes.

## Swipe back

```csharp
o.Transitions.EnableSwipeBack = true;
```

or `EnableSwipeBack="true"` on one of your own outlets. A swipe starts within `Swipe.EdgeActivationWidth` (24 px) of the
outlet's leading edge (the right edge, right to left), with a finger or pen. `Swipe.EnableMouseGestures` adds the mouse, for
testing.

It is offered only when the page behind in history is still mounted. After a reload or on a page opened from a link there is
nothing to show, so keep a Back button: the swipe is never the only way back.

No swipe starts on a form field, an element with `role="slider"`, anything under `data-mr-no-swipe` or matching
`Swipe.Exclude`, or a horizontally scrolled element that is not at its start. Up and down still scrolls.

On release, the page goes back if the position plus `ProjectionTimeMs` (180) of the finger's speed passes
`CompletionThreshold` (half the width). A short fast flick therefore goes back, and a finger that turned around does not.

Going back is `history.back()`, so guards and loaders run once, as for the Back button. If the router has not shown the page
within `Swipe.CommitTimeout` (500 ms), because a [leave guard](navigation.md) is asking or a loader is slow, the screen springs
back. A later commit animates as usual.

### Safari's own swipe

iOS and macOS browsers have a swipe from the screen edge that goes back in history. A page cannot reliably turn it off, and it
has **not been checked on a device** here. Where the browser takes the gesture, the router's own swipe is canceled, and the
router then sees an ordinary Back. See [Checking on an iPhone](#checking-on-an-iphone).

## Accessibility

- A visitor who prefers reduced motion gets the new page at once (`ReducedMotionFade = true` gives a short fade instead). The
  setting is read at each transition. A swipe still follows the finger and finishes at once.
- Focus, the document title and the screen-reader announcement work as without transitions, once per navigation.
- The pages not on screen are `inert`.

## Watching a transition

The host element carries `data-mr-state`: `idle`, `animating`, `interactive`, `settling`, `cancelling` or `completing`. It
raises a bubbling `mr:transition` event with `state`, `outlet`, `id`, `direction` and, where they apply, `progress`, `target`,
`velocity` and `engine`. `Transitions.Debug = true` also reports every frame of a drag, with the projected position.

Nothing calls .NET during a movement; the router hears only that a transition ended. If that call never comes, a timer ends the
transition, and if the script cannot load, pages change at once.

## Options

All under `ModRouterOptions.Transitions`. They are read at each navigation, so a change applies to the next one, except
`Enabled`, which an outlet reads once.

| Option | Default |
|---|---|
| `Enabled` | `false` |
| `Name` / `ReplaceName` | `ios` / `none` |
| `Engine` | `Curve` |
| `Duration`, `Easing`, `Parallax`, `BackgroundDimming` | null: the CSS variables |
| `AnimateParameterChanges` | `false` |
| `EnableSwipeBack` / `RetainedPages` | `false` / 3 |
| `RespectReducedMotion` / `ReducedMotionFade` | `true` / `false` |
| `Debug` | `false` |
| `Swipe.EdgeActivationWidth`, `GestureSlop`, `HorizontalDominanceRatio` | 24, 8, 1.5 |
| `Swipe.CompletionThreshold`, `ProjectionTimeMs`, `MinimumFlickDistance` | 0.5, 180, 12 |
| `Swipe.EnableRubberBanding`, `EnableMouseGestures` | `false`, `false` |
| `Swipe.Exclude` / `CommitTimeout` | null / 500 ms |
| `Spring.Mass`, `Stiffness`, `Damping` | 1, 300, 35 |
| `Spring.PositionTolerance`, `VelocityTolerance`, `MaximumDuration` | 0.0005, 0.002, 1200 ms |

A value out of range stops the app at startup.

## Browsers

The movement uses the Web Animations API and Pointer Events, and the pages not on screen use `inert`: Chrome and Edge 102,
Firefox 112, Safari 16, or later. **Only Chrome has been tested.**

## Checking on an iPhone

A desktop browser, WebKit included, cannot show what Safari on a phone does. Run the sample on your network (its README has the
command), open it on the phone, and check:

1. Open a person. The screen slides in smoothly, and the list behind it dims.
2. Drag from the left edge of the white screen, slowly past halfway, and let go: back to the list, once.
3. Drag a little and let go: the screen returns, and the address has not changed.
4. Flick from the edge: back to the list.
5. Drag from the very edge of the display: note whether Safari's own swipe, the router's or both react, and that you end up one
   page back, not two.
6. Scroll the list up and down, starting near the left edge: it scrolls.
7. Scroll the row of names on a person's screen sideways: it scrolls, and does not go back.
8. Turn on Settings, Accessibility, Motion, Reduce Motion: screens change at once.
9. Add the page to the Home Screen and repeat 2 to 5.
