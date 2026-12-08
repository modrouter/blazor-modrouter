using Microsoft.AspNetCore.DataProtection;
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

// The sign-in asks for nothing, so it and the sign-out are plain links. A real app uses cookie authentication and posts
// forms with an antiforgery token.
var cookie = new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax };

app.MapGet("/sign-in-as", (HttpContext context, IDataProtectionProvider protection, string? returnUrl) =>
{
    context.Response.Cookies.Append(CookieSession.CookieName, CookieSession.Protector(protection).Protect("Ada"), cookie);

    // Anyone can write a returnUrl into a link, so only an address inside this app is followed.
    return Results.LocalRedirect(RedirectHttpResult.IsLocalUrl(returnUrl) ? returnUrl : "/");
});

app.MapGet("/sign-out", (HttpContext context) =>
{
    context.Response.Cookies.Delete(CookieSession.CookieName, cookie);

    return Results.LocalRedirect("/");
});

app.MapRazorComponents<App>();

app.Run();
