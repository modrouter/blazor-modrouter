using Microsoft.AspNetCore.Components;
using ModRouter.Components;
using ModRouter.Core.Guards;
using ModRouter.Navigation;
using ModRouter.Samples.PageRoutes.Routing;

namespace ModRouter.Samples.PageRoutes.Pages;

/// <summary>Edits your note about a book. Leaving with unsaved text asks first.</summary>
public partial class BookEditPage : IRouteNavigationLock, IDisposable
{
    ElementReference _note;
    ElementReference _keep;
    bool _focusQuestion;

    [CascadingParameter]
    ModRouteData Data { get; set; } = default!;

    [Inject]
    NoteDraft Draft { get; set; } = default!;

    [Inject]
    BookNotes Notes { get; set; } = default!;

    [Inject]
    INavigationService Navigation { get; set; } = default!;

    int BookId => Data.GetRequired<BookDetails>().Book!.Id;

    /// <summary>
    /// The route's leave guard is not asked when only the book changes (the same route stays), so the page asks the same
    /// question itself in that case.
    /// </summary>
    public ValueTask<RouteLeaveResult> CanLeaveAsync(RouteLeaveContext context)
        => context.IsParameterChange ? new UnsavedChangesGuard(Draft).CanDeactivateAsync(context) : ValueTask.FromResult(RouteLeaveResult.Allow());

    /// <inheritdoc />
    public void Dispose()
    {
        Draft.Changed -= Refresh;
        Draft.Reset();
    }

    /// <inheritdoc />
    protected override void OnInitialized() => Draft.Changed += Refresh;

    /// <inheritdoc />
    protected override void OnParametersSet() => Draft.Begin(BookId, Notes.Get(BookId));

    void Refresh() => _ = InvokeAsync(() =>
    {
        _focusQuestion = Draft.Asking;
        StateHasChanged();
    });

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // A question that does not take the focus is missed by keyboard and screen reader users.
        if (_focusQuestion && Draft.Asking)
        {
            _focusQuestion = false;
            await _keep.FocusAsync();
        }
    }

    async Task KeepEditing()
    {
        Draft.Answer(false);
        await _note.FocusAsync();
    }

    void Type(ChangeEventArgs change) => Draft.Text = change.Value as string ?? "";

    async Task Save()
    {
        Notes.Save(BookId, Draft.Text);
        Draft.MarkSaved();
        // Generated from the book page's attributes: a wrong parameter is a compile error.
        await Navigation.NavigateToBookAsync(BookId);
    }
}
