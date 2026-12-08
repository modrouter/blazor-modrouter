using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ModRouter;
using ModRouter.DevTools;
using ModRouter.Samples.Migration.After;
using ModRouter.Samples.Shared;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Sign-in, as an ordinary Blazor app has it: an authentication state provider and the authorization services.
builder.Services.AddScoped<SampleSession>();
builder.Services.AddScoped<SessionAuthentication>();
builder.Services.AddScoped<AuthenticationStateProvider>(services => services.GetRequiredService<SessionAuthentication>());
builder.Services.AddAuthorizationCore();

// The switch: ModRouter's services. The compatibility router finds the pages itself.
builder.Services.AddModRouter();

// Not part of a switch: the samples' route inspector, for development only.
if (builder.HostEnvironment.IsDevelopment())
{
    builder.Services.AddModRouterDevTools();
}

await builder.Build().RunAsync();
