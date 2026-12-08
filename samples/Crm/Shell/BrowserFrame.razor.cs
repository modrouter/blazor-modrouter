using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using ModRouter.Navigation;

namespace ModRouter.Crm.Shell;

/// <summary>A browser-shaped frame around the CRM: tab, back, forward, reload and an address bar that reads and drives the router.</summary>
public partial class BrowserFrame : IDisposable
{
    /// <summary>The page the router rendered.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Inject]
    INavigationService Navigation { get; set; } = default!;

    [Inject]
    IJSRuntime Js { get; set; } = default!;

    string Address { get; set; } = "/";

    string Title => Navigation.Title ?? "Northwind CRM";

    bool Busy => Navigation.IsNavigating;

    protected override void OnInitialized()
    {
        Navigation.RouteStateChanged += OnStateChanged;
        Navigation.NavigatingChanged += OnChanged;
        Sync();
    }

    public void Dispose()
    {
        Navigation.RouteStateChanged -= OnStateChanged;
        Navigation.NavigatingChanged -= OnChanged;
    }

    void Sync() => Address = (Navigation.Current?.Path ?? "/") + (Navigation.Current?.Query ?? string.Empty);

    void OnStateChanged(RouteState state) => OnChanged();

    void OnChanged() => _ = InvokeAsync(() =>
    {
        Sync();
        StateHasChanged();
    });

    void OnKey(KeyboardEventArgs e)
    {
        if (e.Key == "Enter" && !string.IsNullOrWhiteSpace(Address))
        {
            // What is typed is an app address; without its leading slash it is relative to the base path the app is served from.
            Navigation.NavigateTo(Address.Trim().TrimStart('/'));
        }
        else if (e.Key == "Escape")
        {
            Sync();
        }
    }

    Task Back() => FrameAsync("crmFrame.back");

    Task Forward() => FrameAsync("crmFrame.forward");

    async Task FrameAsync(string function)
    {
        try
        {
            await Js.InvokeVoidAsync(function);
        }
        catch (JSException)
        {
            // The script did not load: the browser's own buttons still work.
        }
    }

    Task Reload() => Navigation.ReloadAsync();
}
