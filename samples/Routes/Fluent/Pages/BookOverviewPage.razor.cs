using Microsoft.AspNetCore.Components;
using ModRouter.Components;
using ModRouter.Samples.FluentRoutes.Routing;
using ModRouter.Samples.Shared;

namespace ModRouter.Samples.FluentRoutes.Pages;

/// <summary>The first tab: shown when the address names the book and nothing more.</summary>
public partial class BookOverviewPage
{
    [CascadingParameter]
    ModRouteData Data { get; set; } = default!;

    [Inject]
    BookNotes Notes { get; set; } = default!;

    // The book page above renders this tab only when there is a book.
    Book Book => Data.GetRequired<BookDetails>().Book!;
}
