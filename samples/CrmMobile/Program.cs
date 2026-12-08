using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ModRouter;
using ModRouter.Crm.Data;
using ModRouter.Crm.Ui;
using ModRouter.CrmMobile;
using ModRouter.CrmMobile.Shell;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddSingleton<Session>();
// A short pretend network: a push should not keep a finger waiting. Settings can slow it down.
builder.Services.AddSingleton(new Network { LatencyMs = 250 });
builder.Services.AddSingleton<EditDraft>();
builder.Services.AddSingleton<DialogService>();
builder.Services.AddScoped<AppStack>();

builder.Services.AddModRouter(MobileRoutes.Declare, options =>
{
    options.Title.Format = "{0} - Northwind CRM";
    options.Title.Default = "Northwind CRM";
    options.Focus.Selector = ".stage h1";

    options.Transitions.Enabled = true;
    options.Transitions.EnableSwipeBack = true;
    options.Transitions.AnimateParameterChanges = true;
    options.Transitions.RetainedPages = 5;
    // So the swipe can be tried with a mouse in the phone frame on a desktop.
    options.Transitions.Swipe.EnableMouseGestures = true;
});

await builder.Build().RunAsync();
