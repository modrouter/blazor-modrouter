# Bookshop with fluent routes

## What it shows

Every route declared in one file with the fluent map: nested tabs on a book, a query-string filter, titles and
breadcrumbs, a computed title, a leave guard on an edit form, an alias, a pathless group that shares one guard, and a
redirect rule. [Page attributes](../Pages) and [markup](../Markup) declare the same app.

### What this source cannot express

| Not available | What to do |
|---|---|
| Generated typed helpers (`NavigateToBookAsync`) | The generator reads page attributes only. Navigate by route name: `NavigateToRoute("book", new { id })`. |

## Run it

From the repository root:

```bash
dotnet run --project samples/Routes/Fluent
```

It listens on http://localhost:5304. In your own app, add the package instead of the project reference:
`dotnet add package ModRouter --prerelease`.

## Read these files first

- [`AppRoutes.cs`](AppRoutes.cs): the whole route table
- [`Pages/BookPage.razor`](Pages/BookPage.razor): tabs and the outlet
- [`Routing/UnsavedChangesGuard.cs`](Routing/UnsavedChangesGuard.cs): the leave guard

## Docs

[Routing](../../../ModRouter/docs/routing.md) and [route sources](../../../ModRouter/docs/route-sources.md).
