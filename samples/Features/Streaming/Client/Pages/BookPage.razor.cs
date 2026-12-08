using Microsoft.AspNetCore.Components;
using ModRouter.Components;
using ModRouter.Navigation;
using ModRouter.Samples.Streaming.Routing;

namespace ModRouter.Samples.Streaming.Pages;

/// <summary>One book: shown as soon as it is found, with the slow answers filling in.</summary>
public partial class BookPage
{
    /// <summary>The book number from the address.</summary>
    [Parameter]
    public int Id { get; set; }

    [CascadingParameter]
    ModRouteData Data { get; set; } = default!;

    [Inject]
    FlakyPrice Price { get; set; } = default!;

    [Inject]
    INavigationService Navigation { get; set; } = default!;

    BookView View => Data.GetRequired<BookView>();

    // ReloadAsync runs the loader again: the page stays, and the deferred values start over.
    async Task Retry()
    {
        Price.Retried(Id);
        await Navigation.ReloadAsync();
    }
}
