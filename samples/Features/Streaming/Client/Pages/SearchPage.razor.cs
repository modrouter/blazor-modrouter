using Microsoft.AspNetCore.Components;
using ModRouter.Components;
using ModRouter.Core.Loading;
using ModRouter.Navigation;
using ModRouter.Samples.Streaming.Routing;

namespace ModRouter.Samples.Streaming.Pages;

/// <summary>A search whose results appear while the server is still looking.</summary>
public partial class SearchPage
{
    string _words = "";
    bool _breaks;
    SearchRequest? _shown;

    [CascadingParameter]
    ModRouteData Data { get; set; } = default!;

    [Inject]
    INavigationService Navigation { get; set; } = default!;

    // Get, not GetRequired: while the visitor leaves, this page can be handed the next page's data for a moment.
    SearchRequest Request => Data.Get<SearchRequest>() ?? new(null, false);

    RouteStream<Hit> Hits => Data.Stream<Hit>("hits");

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        // A different search in the address (Back, a link) fills the form. Otherwise what is being typed stays.
        if (!ReferenceEquals(_shown, Request) && Data.Get<SearchRequest>() is { } request)
        {
            _shown = request;
            _words = request.Words ?? "";
            _breaks = request.Breaks;
        }
    }

    // The search goes in the address, so it can be reloaded, shared and left with Back.
    async Task Go()
    {
        if (Request.Words == _words && Request.Breaks == _breaks)
        {
            // The same address would not run the loader again.
            await Navigation.ReloadAsync();
        }
        else
        {
            // The router escapes each value, keeps an empty one and leaves a null one out.
            Navigation.NavigateToRoute("search", query: new { q = _words, breaks = _breaks ? "true" : null });
        }
    }
}
