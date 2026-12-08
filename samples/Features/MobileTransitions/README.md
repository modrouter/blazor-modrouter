# Mobile transitions

## What it shows

A bookshop that moves like a phone app. Going forward, the new screen slides in from the right over the old one, which
gives way and dims. Going back, the top screen slides away. The bar stays put.

The router runs each page change inside the browser's view transition and says which way it goes; the animation itself is
this sample's own CSS.

- The in-app Back button goes back in history, which is how the router knows the direction.
- With "reduce motion" on, and in browsers without view transitions, screens change at once.

## Run it

From the repository root:

```bash
dotnet run --project samples/Features/MobileTransitions
```

It listens on http://localhost:5308. In your own app, add the package instead of the project reference:
`dotnet add package ModRouter --prerelease`.

## Read these files first

- [`wwwroot/phone.css`](wwwroot/phone.css): the push and the pop
- [`AppRoutes.cs`](AppRoutes.cs): the tree of screens and its transition
- [`Program.cs`](Program.cs): turning transitions on
- [`MainLayout.razor.cs`](MainLayout.razor.cs): the Back button

## Docs

[View transitions](../../../ModRouter/docs/navigation.md#view-transitions), [Styling](../../../ModRouter/docs/styling.md#page-transitions).
