using ModRouter.Components;
using Microsoft.AspNetCore.Components;

namespace ModRouter.BrowserTests.Pages;

public partial class FlakyDetailsPage
{
    [Parameter]
    public int Id { get; set; }

    [CascadingParameter]
    ModRouteData Data { get; set; } = default!;
}
