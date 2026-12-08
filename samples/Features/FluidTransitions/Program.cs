using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ModRouter;
using ModRouter.DevTools;
using ModRouter.Samples.FluidTransitions;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.Services.AddTransient<SlowLoader>();

builder.Services.AddModRouter(AppRoutes.Configure, options =>
{
    options.Transitions.Enabled = true;
    options.Transitions.EnableSwipeBack = true;

    // For trying the swipe with a mouse. An app for phones leaves this off.
    options.Transitions.Swipe.EnableMouseGestures = true;
    options.Transitions.AnimateParameterChanges = true;
});

if (builder.HostEnvironment.IsDevelopment())
{
    builder.Services.AddModRouterDevTools();
}

await builder.Build().RunAsync();
