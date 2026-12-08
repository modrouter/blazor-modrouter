using Microsoft.AspNetCore.Components;
using ModRouter.Samples.Shared;

namespace ModRouter.Samples.Auto.Client.Pages;

/// <summary>A page behind a guard.</summary>
public partial class AccountPage
{
    [Inject]
    SampleSession Session { get; set; } = default!;
}
