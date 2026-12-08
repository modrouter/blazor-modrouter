using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ModRouter.Crm.Ui;

namespace ModRouter.CrmMobile.Shell;

/// <summary>Draws the question a <see cref="DialogService"/> asks as an iOS action sheet.</summary>
public partial class ActionSheetHost : IDisposable
{
    ElementReference _cancel;
    bool _focus;

    /// <summary>Told when the sheet opens and closes, so what is behind it can be made inert.</summary>
    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    [Inject]
    DialogService Dialogs { get; set; } = default!;

    ConfirmRequest? Current { get; set; }

    /// <inheritdoc />
    protected override void OnInitialized() => Dialogs.Requested += OnRequested;

    /// <inheritdoc />
    public void Dispose() => Dialogs.Requested -= OnRequested;

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focus && Current is not null)
        {
            _focus = false;
            await _cancel.FocusAsync(preventScroll: true);
        }
    }

    void OnRequested(ConfirmRequest request) => _ = InvokeAsync(async () =>
    {
        // A newer question replaces an older one that is still open: the older one is answered no.
        Current?.Completion.TrySetResult(false);
        Current = request;
        _focus = true;
        await OpenChanged.InvokeAsync(true);
        StateHasChanged();
    });

    async Task Answer(bool answer)
    {
        Current?.Completion.TrySetResult(answer);
        Current = null;
        await OpenChanged.InvokeAsync(false);
    }

    Task OnKey(KeyboardEventArgs e) => e.Key == "Escape" ? Answer(false) : Task.CompletedTask;
}
