using Microsoft.AspNetCore.Components;

namespace ModRouter.CrmMobile.Ui;

/// <summary>What a screen says when it has nothing to show.</summary>
public partial class Empty
{
    /// <summary>The headline.</summary>
    [Parameter, EditorRequired]
    public string Title { get; set; } = string.Empty;

    /// <summary>The explanation.</summary>
    [Parameter]
    public string? Message { get; set; }

    /// <summary>A button, if there is something to do.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }
}
