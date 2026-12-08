using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ModRouter.Samples.Migration.Before;
using ModRouter.Samples.Shared;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Sign-in, as an ordinary Blazor app has it: an authentication state provider and the authorization services.
builder.Services.AddScoped<SampleSession>();
builder.Services.AddScoped<SessionAuthentication>();
builder.Services.AddScoped<AuthenticationStateProvider>(services => services.GetRequiredService<SessionAuthentication>());
builder.Services.AddAuthorizationCore();

await builder.Build().RunAsync();
