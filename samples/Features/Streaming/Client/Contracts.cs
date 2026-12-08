namespace ModRouter.Samples.Streaming;

/// <summary>What a book costs.</summary>
public sealed record Price(decimal Amount);

/// <summary>How many copies are on the shelf.</summary>
public sealed record Stock(int Copies);

/// <summary>What readers said.</summary>
public sealed record Reviews(int Count, string Best);

/// <summary>One thing a search found: a book in a branch of the shop.</summary>
public sealed record Hit(int BookId, string Title, string Branch);
