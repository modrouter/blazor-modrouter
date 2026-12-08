# Samples

Apps to run and read, in the repository's `samples/` folder. Back to the [README](../README.md).

```bash
git clone https://github.com/modrouter/blazor-modrouter.git
cd blazor-modrouter
```

Each command below runs from the repository root and needs the .NET 11 SDK.

| I want to see | Sample | Run it |
|---|---|---|
| The router's features one at a time, with a guide | [Sample CRM](https://github.com/modrouter/blazor-modrouter/tree/main/samples/Crm) ([live](https://modrouter.github.io/blazor-modrouter/crm/)) | `dotnet run --project samples/Crm` |
| The same CRM as a native-feeling iPhone app | [CRM for iPhone](https://github.com/modrouter/blazor-modrouter/tree/main/samples/CrmMobile) ([live](https://modrouter.github.io/blazor-modrouter/crm-mobile/)) | `dotnet run --project samples/CrmMobile` |
| The least it takes in a standalone WebAssembly app | [Bookshop on WebAssembly](https://github.com/modrouter/blazor-modrouter/tree/main/samples/Hosting/WebAssembly) | `dotnet run --project samples/Hosting/WebAssembly` |
| Blazor Server with prerendering: status codes, loader data carried across | [Bookshop on Server](https://github.com/modrouter/blazor-modrouter/tree/main/samples/Hosting/Server) | `dotnet run --project samples/Hosting/Server` |
| Interactive Auto: one app, first over a circuit, then in WebAssembly | [Bookshop on Auto](https://github.com/modrouter/blazor-modrouter/tree/main/samples/Hosting/Auto) | `dotnet run --project samples/Hosting/Auto/Server` |
| Static server rendering: loaders, guards and status codes with no circuit and no WebAssembly | [Bookshop with static SSR](https://github.com/modrouter/blazor-modrouter/tree/main/samples/Hosting/StaticSsr) | `dotnet run --project samples/Hosting/StaticSsr` |
| Every route in the fluent map: nested tabs, groups, redirects, a leave guard | [Bookshop with fluent routes](https://github.com/modrouter/blazor-modrouter/tree/main/samples/Routes/Fluent) | `dotnet run --project samples/Routes/Fluent` |
| Every route on its page with `@page` and attributes, plus generated typed helpers | [Bookshop with page attributes](https://github.com/modrouter/blazor-modrouter/tree/main/samples/Routes/Pages) | `dotnet run --project samples/Routes/Pages` |
| Every route written as markup inside the router | [Bookshop with markup routes](https://github.com/modrouter/blazor-modrouter/tree/main/samples/Routes/Markup) | `dotnet run --project samples/Routes/Markup` |
| Deferred values and result streams from a slow API: fallbacks, retry, cancellation | [Streaming](https://github.com/modrouter/blazor-modrouter/tree/main/samples/Features/Streaming) | `dotnet run --project samples/Features/Streaming/Api` |
| Live transitions with swipe-back, springs and a playground | [Fluid transitions](https://github.com/modrouter/blazor-modrouter/tree/main/samples/Features/FluidTransitions) | `dotnet run --project samples/Features/FluidTransitions` |
| Pages that slide like a phone app's, forward and back | [Mobile transitions](https://github.com/modrouter/blazor-modrouter/tree/main/samples/Features/MobileTransitions) | `dotnet run --project samples/Features/MobileTransitions` |
| An app switched from the built-in `Router`, before and after | [Migration](https://github.com/modrouter/blazor-modrouter/tree/main/samples/Features/Migration) | `dotnet run --project samples/Features/Migration/After` |

The [guided lessons](lessons.md) follow the sample CRM chapter by chapter.
