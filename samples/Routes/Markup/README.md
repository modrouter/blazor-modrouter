# Bookshop with markup routes

## What it shows

Every route declared as `<ModRouteEntry>` markup inside the router: nested tabs on a book, a query-string filter, titles
and breadcrumbs, a computed title, a leave guard on an edit form, an alias, and a pathless group that shares one guard.
[The fluent map](../Fluent) and [page attributes](../Pages) declare the same app.

### What this source cannot express

| Not available | What to do |
|---|---|
| A redirect rule | The startup table cannot name a markup route. Declare that route in the fluent map, or give the page an alias for the old address. |
| Generated typed helpers | The generator reads page attributes only. Navigate by route name. |
| Prerendering | Markup routes are compiled after the first render, which prerendering never reaches. This sample is WebAssembly only. |

## Run it

From the repository root:

```bash
dotnet run --project samples/Routes/Markup
```

It listens on http://localhost:5306. In your own app, add the package instead of the project reference:
`dotnet add package ModRouter --prerelease`.

## Read these files first

- [`App.razor`](App.razor): the whole route table
- [`Program.cs`](Program.cs): `AddModRouter()` with no routes
- [`Pages/BookPage.razor`](Pages/BookPage.razor): tabs and the outlet

## Docs

[The markup facade](../../../ModRouter/docs/route-sources.md#the-markup-facade).
