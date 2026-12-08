# Mobile transitions

## What it shows

A bookshop that moves like a phone app. Going forward, the new screen slides in from the right over the old one, which
gives way and dims. Going back, the top screen slides away. The bar stays put.

The router runs each page change inside the browser's view transition and says which way it goes; the animation itself is
this sample's own CSS.

- The in-app Back button goes back in history, which is how the router knows the direction.
- Opened straight on a screen, as from a shared link, there is nothing to go back to: Back goes up the route tree and
  still slides like a way back.
- Each screen scrolls on its own: a new one starts at the top, and Back returns to where you were.
- On a phone the app fills the window.
- With "reduce motion" on, and in browsers without view transitions, screens change at once.

## Run it

From the repository root:

```bash
dotnet run --project samples/Features/MobileTransitions
```

It listens on http://localhost:5308. In your own app, add the package instead of the project reference:
`dotnet add package ModRouter --prerelease`.

To try it on a phone on the same network, listen on every address and open `http://<your computer's address>:5308`.
This makes the app reachable by anyone on that network.

```bash
dotnet run --project samples/Features/MobileTransitions --urls http://0.0.0.0:5308
```

Safari's own swipe from the screen edge has **not yet been checked on a device**. It may draw its own animation and then
the router's on top of it.

## Read these files first

- [`wwwroot/phone.css`](wwwroot/phone.css): the push and the pop
- [`AppRoutes.cs`](AppRoutes.cs): the tree of screens and its transition
- [`Program.cs`](Program.cs): turning transitions on
- [`MainLayout.razor.cs`](MainLayout.razor.cs): the Back button
- [`wwwroot/back.js`](wwwroot/back.js): back, or up when there is nothing behind

## Docs

[View transitions](../../../ModRouter/docs/navigation.md#view-transitions), [Styling](../../../ModRouter/docs/styling.md#page-transitions).
