# Bookshop on standalone WebAssembly

## What it shows

The least it takes to use ModRouter in a Blazor WebAssembly app: one registration, routes taken from `@page` components, a
loader, a guard with a return address and a not-found page. The other [hosting samples](..) are this same app, so what
differs between them is only the hosting.

## Run it

From the repository root:

```bash
dotnet run --project samples/Hosting/WebAssembly
```

It listens on http://localhost:5300. In your own app, add the package instead of the project reference:
`dotnet add package ModRouter --prerelease`.

## Read these files first

- [`Program.cs`](Program.cs): the registration
- [`App.razor`](App.razor): the router in place of the built-in one
- [`Pages/BookPage.razor`](Pages/BookPage.razor): a route, its loader and its parameter
- [`Routing/SignedInGuard.cs`](Routing/SignedInGuard.cs): a guard that redirects

## Docs

[Getting started](../../../ModRouter/docs/getting-started.md), [Hosting](../../../ModRouter/docs/hosting.md),
[Route sources](../../../ModRouter/docs/route-sources.md).
