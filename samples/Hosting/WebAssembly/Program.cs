using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ModRouter;
using ModRouter.DevTools;
using ModRouter.Samples.Shared;
using ModRouter.Samples.WebAssembly;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");

builder.Services.AddScoped<SampleSession>();

// The router: every @page component of this assembly is a route.
builder.Services.AddModRouter(routes => routes.AddPages(typeof(Program).Assembly));

// The route inspector in the corner of the page, for development only.
if (builder.HostEnvironment.IsDevelopment())
{
    builder.Services.AddModRouterDevTools();
}

await builder.Build().RunAsync();
