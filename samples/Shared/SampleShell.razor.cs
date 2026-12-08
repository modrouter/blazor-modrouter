using Microsoft.AspNetCore.Components;
using ModRouter.Navigation;

namespace ModRouter.Samples.Shared;

/// <summary>The frame every sample puts around its pages: title, links, a source link, what to try and the matched route.</summary>
public partial class SampleShell
{
    /// <summary>The sample's name.</summary>
    [Parameter, EditorRequired]
    public string Title { get; set; } = "";

    /// <summary>The sample's folder in the repository, for the source link (<c>samples/Hosting/WebAssembly</c>).</summary>
    [Parameter, EditorRequired]
    public string Folder { get; set; } = "";

    /// <summary>The sample's own links.</summary>
    [Parameter]
    public RenderFragment? Nav { get; set; }

    /// <summary>A few things the reader can do to see the point of the sample.</summary>
    [Parameter]
    public RenderFragment? TryThis { get; set; }

    /// <summary>The page.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Inject]
    IServiceProvider Services { get; set; } = default!;

    // The migration sample's starting app runs on the built-in Router, with none of ModRouter's services.
    bool UsesModRouter => Services.GetService(typeof(INavigationService)) is not null;

    string SourceUrl => $"https://github.com/modrouter/blazor-modrouter/tree/main/{Folder}";
}
