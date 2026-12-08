using Microsoft.AspNetCore.Components;
using ModRouter.Components;
using ModRouter.Core.Loading;
using ModRouter.Crm.Data;

namespace ModRouter.CrmMobile.Screens;

/// <summary>The timeline of an account. Its loader deferred the feed, so the segment appears first.</summary>
public partial class AccountActivity
{
    [CascadingParameter]
    ModRouteData Data { get; set; } = default!;

    DeferredValue<IReadOnlyList<Activity>> Feed => Data.Deferred<IReadOnlyList<Activity>>("activity");
}
