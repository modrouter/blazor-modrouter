using Microsoft.AspNetCore.Components;
using ModRouter.Components;
using ModRouter.Samples.WebAssembly.Routing;

namespace ModRouter.Samples.WebAssembly.Pages;

/// <summary>One book. The router loads it before the page shows.</summary>
public partial class BookPage
{
    /// <summary>The book number from the address.</summary>
    [Parameter]
    public int Id { get; set; }

    [CascadingParameter]
    ModRouteData Data { get; set; } = default!;

    BookDetails Details => Data.GetRequired<BookDetails>();
}
