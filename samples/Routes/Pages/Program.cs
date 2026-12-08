using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ModRouter;
using ModRouter.DevTools;
using ModRouter.Samples.PageRoutes;
using ModRouter.Samples.PageRoutes.Routing;
using ModRouter.Samples.Shared;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");

builder.Services.AddScoped<SampleSession>();
builder.Services.AddScoped<BookNotes>();
builder.Services.AddScoped<NoteDraft>();

// The router: every @page component of this assembly is a route, as its attributes describe it.
builder.Services.AddModRouter(routes => routes.AddPages(typeof(Program).Assembly));

if (builder.HostEnvironment.IsDevelopment())
{
    builder.Services.AddModRouterDevTools();
}

await builder.Build().RunAsync();
