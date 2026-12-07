using Microsoft.AspNetCore.Http.HttpResults;
using ModRouter;
using ModRouter.Samples.Shared;
using ModRouter.Samples.StaticSsr;
using ModRouter.Samples.StaticSsr.Components;

var builder = WebApplication.CreateBuilder(args);

// No interactive render mode: every page is HTML from the server.
builder.Services.AddRazorComponents();

// Nothing stays alive between requests, so who is signed in has to travel with each one.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<SampleSession, CookieSession>();

builder.Services.AddModRouter(routes => routes.AddPages(typeof(Program).Assembly));
builder.Services.AddModRouterHttpStatus();

var app = builder.Build();

// An address with no route is answered by running /not-found, with the status kept at 404.
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapStaticAssets();

// The sign-in asks for nothing and so is a plain link. A real app posts a form with an antiforgery token.
app.MapGet("/sign-in-as", (HttpContext context, string? returnUrl) =>
{
    context.Response.Cookies.Append(CookieSession.CookieName, "Ada", new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax });

    // Anyone can write a returnUrl into a link, so only an address inside this app is followed.
    return Results.LocalRedirect(RedirectHttpResult.IsLocalUrl(returnUrl) ? returnUrl : "/");
});

app.MapRazorComponents<App>();

app.Run();
