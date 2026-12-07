namespace ModRouter.Samples.Shared;

/// <summary>A book of the sample bookshop.</summary>
public sealed record Book(int Id, string Title, int AuthorId, int Year, string Summary);

/// <summary>An author of the sample bookshop.</summary>
public sealed record Author(int Id, string Name);

/// <summary>The bookshop's data: fixed, in memory, the same in every sample.</summary>
public static class Catalog
{
    static readonly Author[] Authors =
    [
        new(1, "Mary Shelley"),
        new(2, "Jules Verne"),
        new(3, "Jane Austen"),
    ];

    /// <summary>Every book, in shelf order.</summary>
    public static IReadOnlyList<Book> Books { get; } =
    [
        new(1, "Frankenstein", 1, 1818, "A student makes a living being and will not answer for it."),
        new(2, "Twenty Thousand Leagues Under the Seas", 2, 1870, "A naturalist is taken aboard a submarine whose captain has left the land for good."),
        new(3, "Persuasion", 3, 1817, "Anne Elliot meets the man she was talked out of marrying eight years before."),
        new(4, "The Last Man", 1, 1826, "A plague empties the world, and one person is left to write about it."),
        new(5, "Around the World in Eighty Days", 2, 1872, "A man bets his fortune that the timetables are right."),
    ];

    /// <summary>The book with this id, or null.</summary>
    public static Book? FindBook(int id) => Books.FirstOrDefault(b => b.Id == id);

    /// <summary>The author with this id, or null.</summary>
    public static Author? FindAuthor(int id) => Authors.FirstOrDefault(a => a.Id == id);
}
