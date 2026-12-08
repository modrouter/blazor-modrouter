# Deferred values and streams

## What it shows

A bookshop whose server is slow, and pages that do not wait for it. The loader returns what the page cannot show without
and defers the rest.

- The book page appears from its critical data, before anything slow.
- Four deferred values arrive at different times.
- One of them fails. The others do not care, and "Try again" brings it.
- Leaving the page stops the queries on the server: the count at the top drops to 0.
- "Server speed" slows the queries down so there is time to watch.

`Api/` is the server, which also serves the WebAssembly app in `Client/`.

## Run it

From the repository root:

```bash
dotnet run --project samples/Features/Streaming/Api
```

It listens on http://localhost:5307. In your own app, add the package instead of the project reference:
`dotnet add package ModRouter --prerelease`.

The launch profile runs it in Development. To run it in another environment, `dotnet publish` it and start the
published app: outside Development `dotnet run` serves no scripts or styles.

## Read these files first

- [`Client/Routing/BookLoader.cs`](Client/Routing/BookLoader.cs): critical data, deferred values and the two tokens
- [`Client/Pages/BookPage.razor`](Client/Pages/BookPage.razor): `ModDeferred`, its fallback and its error
- [`Api/Program.cs`](Api/Program.cs): the pretend queries

## Docs

[Loaders](../../../ModRouter/docs/navigation.md#loaders),
[Lesson 9: Deferred values and streams](../../../ModRouter/docs/lessons/09-deferred-and-streams.md).
