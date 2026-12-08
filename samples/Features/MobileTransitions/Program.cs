using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ModRouter;
using ModRouter.DevTools;
using ModRouter.Samples.MobileTransitions;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");

builder.Services.AddModRouter(AppRoutes.Configure, options =>
{
    // Off by default: with it on, a page change runs inside the browser's view transition, which CSS can animate.
    options.ViewTransitions.Enabled = true;

    // The screen scrolls, not the window, so the router has to restore and reset that element.
    options.Scroll.Container = ".phone-screen";
});

if (builder.HostEnvironment.IsDevelopment())
{
    builder.Services.AddModRouterDevTools();
}

await builder.Build().RunAsync();
