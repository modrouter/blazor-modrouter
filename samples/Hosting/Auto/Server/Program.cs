using ModRouter;
using ModRouter.DevTools;
using ModRouter.Samples.Auto.Client;
using ModRouter.Samples.Auto.Components;
using ModRouter.Samples.Shared;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents().AddInteractiveWebAssemblyComponents();

// The same registrations as the client's Program.cs, because the server renders the same components...
builder.Services.AddScoped<SampleSession>();
builder.Services.AddModRouter(AppRoutes.Configure);

// ...plus the one only a server can make: the HTTP status of what the router showed.
builder.Services.AddModRouterHttpStatus();

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddModRouterDevTools();
}

var app = builder.Build();

// Outside Development a failure shows no details, and browsers are told to keep to HTTPS.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(errors => errors.Run(context => context.Response.WriteAsync("Something went wrong.")));
    app.UseHsts();
}

// An address with no route is answered by running /not-found, with the status kept at 404.
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    // The pages live in the client project, so their endpoints are found there.
    .AddAdditionalAssemblies(typeof(AppRoutes).Assembly);

app.Run();
