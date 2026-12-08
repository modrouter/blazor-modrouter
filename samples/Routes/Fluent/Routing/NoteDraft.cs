namespace ModRouter.Samples.FluentRoutes.Routing;

/// <summary>
/// What the edit page is typing, and the open "discard it?" question. A scoped service, so the page that types and the
/// guard that asks see the same thing.
/// </summary>
public sealed class NoteDraft
{
    string _saved = "";
    TaskCompletionSource<bool>? _answer;

    /// <summary>The book being edited, or 0.</summary>
    public int BookId { get; private set; }

    /// <summary>The text in the box.</summary>
    public string Text { get; set; } = "";

    /// <summary>True when the text is not what was saved.</summary>
    public bool IsDirty => Text != _saved;

    /// <summary>True while the question waits for an answer.</summary>
    public bool Asking => _answer is not null;

    /// <summary>Raised when the page should render again.</summary>
    public event Action? Changed;

    /// <summary>Starts editing a book's note. Does nothing when that book is already being edited.</summary>
    public void Begin(int bookId, string saved)
    {
        if (BookId != bookId)
        {
            BookId = bookId;
            Text = _saved = saved;
        }
    }

    /// <summary>Goes back to the saved text.</summary>
    public void Discard()
    {
        Text = _saved;
        Changed?.Invoke();
    }

    /// <summary>The text in the box is now the saved one.</summary>
    public void MarkSaved() => _saved = Text;

    /// <summary>Forgets the draft: its page is gone.</summary>
    public void Reset()
    {
        BookId = 0;
        Text = _saved = "";
    }

    /// <summary>Asks whether the unsaved text may be thrown away, and waits.</summary>
    public async Task<bool> ConfirmDiscardAsync(CancellationToken cancellationToken)
    {
        _answer?.TrySetResult(false);   // an older question is no longer wanted
        var answer = _answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Changed?.Invoke();

        // A newer navigation cancels this one, and its question goes with it.
        using var registration = cancellationToken.Register(() => answer.TrySetCanceled(cancellationToken));

        try
        {
            return await answer.Task;
        }
        finally
        {
            if (_answer == answer)
            {
                _answer = null;
                Changed?.Invoke();
            }
        }
    }

    /// <summary>Answers the question: true throws the text away.</summary>
    public void Answer(bool discard) => _answer?.TrySetResult(discard);
}
