namespace ModRouter.Samples.MarkupRoutes.Routing;

/// <summary>The notes you saved, kept in memory for as long as the page.</summary>
public sealed class BookNotes
{
    readonly Dictionary<int, string> _notes = [];

    /// <summary>The note on this book, or empty.</summary>
    public string Get(int bookId) => _notes.GetValueOrDefault(bookId, "");

    /// <summary>Saves the note on this book.</summary>
    public void Save(int bookId, string text) => _notes[bookId] = text;
}
