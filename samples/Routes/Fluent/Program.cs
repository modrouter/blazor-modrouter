using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ModRouter;
using ModRouter.DevTools;
using ModRouter.Samples.FluentRoutes;
using ModRouter.Samples.FluentRoutes.Routing;
using ModRouter.Samples.Shared;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");

builder.Services.AddScoped<SampleSession>();
builder.Services.AddScoped<BookNotes>();
builder.Services.AddScoped<NoteDraft>();

// The router: the whole route table is in AppRoutes.cs.
builder.Services.AddModRouter(AppRoutes.Configure);

if (builder.HostEnvironment.IsDevelopment())
{
    builder.Services.AddModRouterDevTools();
}

await builder.Build().RunAsync();
