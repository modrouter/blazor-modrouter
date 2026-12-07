using Microsoft.AspNetCore.Components;

namespace ModRouter.BrowserTests.Pages;

public partial class CustomerDetailsPage
{
    [Parameter]
    public int Id { get; set; }
}
