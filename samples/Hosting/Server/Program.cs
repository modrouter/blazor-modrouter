using ModRouter;
using ModRouter.DevTools;
using ModRouter.Samples.Server.Components;
using ModRouter.Samples.Shared;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddScoped<SampleSession>();

// The router: every @page component of this assembly is a route. @page also gives each one the endpoint that the first
// request of its address needs.
builder.Services.AddModRouter(routes => routes.AddPages(typeof(Program).Assembly));

// ModRouter.Server: a server-rendered page answers with the status of what the router showed (404, 401, 403, 500, 302).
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
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
