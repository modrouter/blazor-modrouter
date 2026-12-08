using Microsoft.AspNetCore.Components;
using ModRouter.Samples.Shared;

namespace ModRouter.Samples.Migration.Before.Pages;

/// <summary>For the signed in.</summary>
public partial class AccountPage
{
    [Inject]
    SampleSession Session { get; set; } = default!;

    [Inject]
    SessionAuthentication Authentication { get; set; } = default!;
}
