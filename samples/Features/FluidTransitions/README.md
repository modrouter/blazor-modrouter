# Fluid transitions

## What it shows

Live page transitions (`ModRouterOptions.Transitions`): the old and the new screen move together, as in a phone app.

- A list and a person's screen: forward slides in over the list, back uncovers it, with parallax and dimming.
- Swipe back from the left edge (a mouse works here). A short drag springs back, a flick goes.
- Press Back while a screen is still moving: it turns around from where it is.
- The screen you came from stays mounted, so its scroll position and your typed note survive.
- The tabs of a person are a nested outlet: only they move.
- A leave guard on "New message" and a slow loader, which move nothing until the router commits.
- A playground for the preset, engine, timing, spring and swipe settings, right-to-left, and a debug readout.

With "reduce motion" on, screens change at once.

## Run it

From the repository root:

```bash
dotnet run --project samples/Features/FluidTransitions
```

It listens on http://localhost:5311. In your own app, add the package instead of the project reference:
`dotnet add package ModRouter --prerelease`.

To try it on a phone on the same network, listen on every address and open `http://<your computer's address>:5311`.
This makes the app reachable by anyone on that network.

```bash
dotnet run --project samples/Features/FluidTransitions --urls http://0.0.0.0:5311
```

Safari's own swipe from the screen edge has **not been checked on a device**; see the
[manual check](../../../ModRouter/docs/transitions.md#checking-on-an-iphone).

## Read these files first

- [`Program.cs`](Program.cs): turning transitions and swipe-back on
- [`AppRoutes.cs`](AppRoutes.cs): a transition per route
- [`MainLayout.razor.cs`](MainLayout.razor.cs): the Back button
- [`wwwroot/demo.js`](wwwroot/demo.js): a preset of the app's own

## Docs

[Live transitions](../../../ModRouter/docs/transitions.md).
