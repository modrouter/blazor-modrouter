using Microsoft.AspNetCore.Components;
using ModRouter.Samples.Shared;

namespace ModRouter.Samples.MarkupRoutes.Pages;

/// <summary>A member page, behind the guard.</summary>
public partial class AccountPage
{
    [Inject]
    SampleSession Session { get; set; } = default!;
}
