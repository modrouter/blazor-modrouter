# Bookshop on Interactive Auto

## What it shows

The [WebAssembly sample](../WebAssembly)'s app in a Blazor Web App with `InteractiveAuto`: the first visit runs over a
circuit while the browser downloads WebAssembly, later visits run in the browser. Two projects:

- `Client` holds the app: pages, guard, loader and the route table (`AppRoutes`), which both hosts use.
- `Server` renders the document, prerenders, and sets the HTTP status with `ModRouter.Server`.

Each book says where its loader ran. The sign-in is fake and kept by whichever host is running, so a reload signs you out.

**WebAssembly only?** In `Server/Components/App.razor` render `<Routes @rendermode="InteractiveWebAssembly" />`, and in
`Server/Program.cs` drop `AddInteractiveServerComponents` and `AddInteractiveServerRenderMode`.

## Run it

From the repository root:

```bash
dotnet run --project samples/Hosting/Auto/Server
```

It listens on http://localhost:5302. In your own app, add the packages instead of the project references:
`dotnet add package ModRouter --prerelease` to the client and `dotnet add package ModRouter.Server --prerelease` to the server.

The launch profile runs it in Development. To run it in another environment, `dotnet publish` it and start the
published app: outside Development `dotnet run` serves no scripts or styles.

## Read these files first

- [`Client/AppRoutes.cs`](Client/AppRoutes.cs): the route table both hosts build from
- [`Server/Program.cs`](Server/Program.cs): the render modes and the client's assembly
- [`Client/Program.cs`](Client/Program.cs): what the browser registers

## Docs

[Hosting](../../../ModRouter/docs/hosting.md).
