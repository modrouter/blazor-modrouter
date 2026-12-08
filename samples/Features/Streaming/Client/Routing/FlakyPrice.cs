namespace ModRouter.Samples.Streaming.Routing;

/// <summary>The price service is down for each book until "Try again", so the page has a failure to show.</summary>
public sealed class FlakyPrice
{
    readonly HashSet<int> _retried = [];

    /// <summary>Whether to ask the server to refuse this book's price.</summary>
    public bool Fails(int bookId) => !_retried.Contains(bookId);

    /// <summary>The visitor asked again: from now on the price answers.</summary>
    public void Retried(int bookId) => _retried.Add(bookId);
}
