using Microsoft.AspNetCore.Components;
using ModRouter.Samples.Shared;

namespace ModRouter.Samples.StaticSsr;

/// <summary>The layout every page renders in.</summary>
public partial class MainLayout
{
    [Inject]
    SampleSession Session { get; set; } = default!;
}
