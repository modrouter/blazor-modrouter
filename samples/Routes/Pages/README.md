# Bookshop with page attributes

## What it shows

Every route declared on its page with `@page` and `Route*` attributes, found by `AddPages`: nesting with
`[RouteParent]` and `[RouteIndex]`, a query-string filter, titles and breadcrumbs, guard, loader and leave guard
attributes, an alias (a second `@page`), and the generated typed helpers (`RouteNames`, `NavigateToBookAsync`).
[The fluent map](../Fluent) and [markup](../Markup) declare the same app.

### What this source cannot express

| Not available | What to do |
|---|---|
| A pathless group | This sample repeats `[RouteGuard<SignedInGuard>]` on both member pages. |
| A redirect rule | Add `.Redirect("/shop/{id:int}", "book")` to the map beside `AddPages`. |
| A computed title | The book's tab and breadcrumb read "Book". A computed title needs the fluent map or markup. |

## Run it

From the repository root:

```bash
dotnet run --project samples/Routes/Pages
```

It listens on http://localhost:5305. In your own app, add the package instead of the project references:
`dotnet add package ModRouter --prerelease`.

## Read these files first

- [`Program.cs`](Program.cs): the one line that finds the pages
- [`Pages/BookPage.razor`](Pages/BookPage.razor): a nested page with a loader
- [`Pages/BookEditPage.razor.cs`](Pages/BookEditPage.razor.cs): a generated helper

## Docs

[Route sources](../../../ModRouter/docs/route-sources.md) and [typed routes](../../../ModRouter/docs/typed-routes.md).
