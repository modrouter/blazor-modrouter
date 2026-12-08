# Deferred values and streams

## What it shows

A bookshop whose server is slow, and pages that do not wait for it. A loader returns what the page cannot show without,
defers the rest, or hands over a stream of results.

- The book page appears from its critical data, before anything slow.
- Four deferred values arrive at different times.
- One of them fails. The others do not care, and "Try again" brings it.
- Search results appear as the server finds them, with a fallback before the first, a note while more are coming, a
  running count, and a message when there is nothing.
- A search that breaks part way keeps what it had. The API console logs the failure twice, as it would a real one.
- Leaving a page, or searching for something else, stops the query on the server: the count of running queries shows it.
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
- [`Client/Routing/SearchLoader.cs`](Client/Routing/SearchLoader.cs): a stream from an API call
- [`Client/Pages/SearchPage.razor`](Client/Pages/SearchPage.razor): `ModStream` and its five states
- [`Api/Search.cs`](Api/Search.cs): the query that yields as it goes

## Docs

[Loaders](../../../ModRouter/docs/navigation.md#loaders), [Hosting](../../../ModRouter/docs/hosting.md),
[Lesson 9: Deferred values and streams](../../../ModRouter/docs/lessons/09-deferred-and-streams.md).
