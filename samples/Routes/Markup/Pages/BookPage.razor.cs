using Microsoft.AspNetCore.Components;
using ModRouter.Components;
using ModRouter.Samples.MarkupRoutes.Routing;

namespace ModRouter.Samples.MarkupRoutes.Pages;

/// <summary>One book: its heading and tabs. The router loads it once, and the tabs read the same data.</summary>
public partial class BookPage
{
    [CascadingParameter]
    ModRouteData Data { get; set; } = default!;

    BookDetails Details => Data.GetRequired<BookDetails>();
}
