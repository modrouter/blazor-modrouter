# Bookshop on Blazor Server

## What it shows

The [WebAssembly sample](../WebAssembly)'s app in a Blazor Web App with interactive Server rendering and prerendering.
What the server adds:

- `ModRouter.Server` sets the HTTP status of the first response: 404 for an unknown address, 302 for a guard redirect.
- `[RoutePersistLoaderData<T>]` carries the loader's data from the prerender to the circuit, so it loads once.
- Every routed component has `@page`, which prerendering [needs](../../../ModRouter/docs/hosting.md#prerendering-three-requirements).

Two things behave unlike a finished app. The sign-in is fake and lasts as long as the circuit, so a reload signs you out.
And `/books/999` shows "No such book" with status 200: a loader cannot answer "not found".

## Run it

From the repository root:

```bash
dotnet run --project samples/Hosting/Server
```

It listens on http://localhost:5301. In your own app, add the package instead of the project reference:
`dotnet add package ModRouter.Server --prerelease`.

The launch profile runs it in Development. To run it in another environment, `dotnet publish` it and start the
published app: outside Development `dotnet run` serves no scripts or styles.

## Read these files first

- [`Program.cs`](Program.cs): the registration and the status code pages
- [`Components/App.razor`](Components/App.razor): the document and the render mode
- [`Pages/BookPage.razor`](Pages/BookPage.razor): the loader and the persisted data

## Docs

[Hosting](../../../ModRouter/docs/hosting.md).
