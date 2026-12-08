using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ModRouter;
using ModRouter.DevTools;
using ModRouter.Samples.Auto.Client;
using ModRouter.Samples.Shared;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// No root component here: the server's document says where the routes render, and with which render mode.
builder.Services.AddScoped<SampleSession>();
builder.Services.AddModRouter(AppRoutes.Configure);

if (builder.HostEnvironment.IsDevelopment())
{
    builder.Services.AddModRouterDevTools();
}

await builder.Build().RunAsync();
