using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ModRouter;
using ModRouter.DevTools;
using ModRouter.Samples.MarkupRoutes;
using ModRouter.Samples.MarkupRoutes.Routing;
using ModRouter.Samples.Shared;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");

builder.Services.AddScoped<SampleSession>();
builder.Services.AddScoped<BookNotes>();
builder.Services.AddScoped<NoteDraft>();

// The router, with no routes here: App.razor declares them as markup.
builder.Services.AddModRouter();

if (builder.HostEnvironment.IsDevelopment())
{
    builder.Services.AddModRouterDevTools();
}

await builder.Build().RunAsync();
