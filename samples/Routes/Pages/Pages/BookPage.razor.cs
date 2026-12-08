using Microsoft.AspNetCore.Components;
using ModRouter.Components;
using ModRouter.Samples.PageRoutes.Routing;

namespace ModRouter.Samples.PageRoutes.Pages;

/// <summary>One book: its heading and tabs. The router loads it once, and the tabs read the same data.</summary>
public partial class BookPage
{
    [CascadingParameter]
    ModRouteData Data { get; set; } = default!;

    BookDetails Details => Data.GetRequired<BookDetails>();
}
