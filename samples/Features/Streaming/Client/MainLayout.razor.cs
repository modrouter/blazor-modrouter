using Microsoft.AspNetCore.Components;

namespace ModRouter.Samples.Streaming;

/// <summary>The layout every page renders in, with the speed control and the server's count of running queries.</summary>
public partial class MainLayout
{
    [Inject]
    QuerySpeed Speed { get; set; } = default!;
}
