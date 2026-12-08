using Microsoft.AspNetCore.Components;
using ModRouter.CrmMobile.Shell;

namespace ModRouter.CrmMobile.Ui;

/// <summary>
/// One screen: the navigation bar, the large title that shrinks into it on scroll, and the content. The Back button and
/// whether a swipe may go back are settled when the screen appears and stay as they are while it is kept.
/// </summary>
public partial class Screen
{
    StackScreen? _back;
    bool _swipe;

    /// <summary>The title of the screen.</summary>
    [Parameter, EditorRequired]
    public string Title { get; set; } = string.Empty;

    /// <summary>False for a screen that shows its title in the bar only.</summary>
    [Parameter]
    public bool Large { get; set; } = true;

    /// <summary>True for a sheet that comes up from below.</summary>
    [Parameter]
    public bool Sheet { get; set; }

    /// <summary>Takes the place of the Back button.</summary>
    [Parameter]
    public RenderFragment? Leading { get; set; }

    /// <summary>The buttons at the end of the bar.</summary>
    [Parameter]
    public RenderFragment? Trailing { get; set; }

    /// <summary>The content.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Inject]
    AppStack Stack { get; set; } = default!;

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        Stack.Sync();

        if (!Sheet)
        {
            _back = Stack.Below;
            _swipe = Stack.CanPopHistory;
        }
    }
}
