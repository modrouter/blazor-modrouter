# ModRouter.DevTools

Development tools for [ModRouter](https://www.nuget.org/packages/ModRouter): an in-app **route inspector** and a **text export** of the route table.
Reference it only in development; nothing in it is meant for production.

```bash
dotnet add package ModRouter.DevTools --prerelease
```

- **Route inspector.** `<ModRouteInspector />`, placed once in the layout, is a small launcher in the corner that opens a drawer from the right over
  the page. It shows the route table the router compiled, as a tree: each route's template, name, guards, loader and
  where it was declared, with the levels of the page on screen highlighted. Its other tabs explain how any address matches and list the recent navigations.
  It renders only after the app opts in:

  ```csharp
  if (builder.HostEnvironment.IsDevelopment())
  {
      builder.Services.AddModRouterDevTools();
  }
  ```

- **Export.** `RouteTableExport.ToMarkdown(table)`, `ToMermaid(table)` and `ToJson(table)` turn the compiled table into text, for a snapshot test that
  shows URL changes in code review, or a diagram in the docs.

See the DevTools page of the ModRouter documentation: https://modrouter.github.io/blazor-modrouter/ModRouter/docs/devtools.html
