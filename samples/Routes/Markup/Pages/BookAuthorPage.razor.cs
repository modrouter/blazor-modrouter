using Microsoft.AspNetCore.Components;
using ModRouter.Components;
using ModRouter.Samples.MarkupRoutes.Routing;

namespace ModRouter.Samples.MarkupRoutes.Pages;

/// <summary>The author tab. It has no loader of its own, so it sees what the book page loaded.</summary>
public partial class BookAuthorPage
{
    [CascadingParameter]
    ModRouteData Data { get; set; } = default!;

    BookDetails Details => Data.GetRequired<BookDetails>();
}
