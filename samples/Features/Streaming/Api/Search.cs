using System.Runtime.CompilerServices;
using ModRouter.Samples.Shared;

namespace ModRouter.Samples.Streaming.Api;

/// <summary>A catalog search that takes its time: it looks at one shelf record per step and hands over each match as it finds it.</summary>
public static class Search
{
    static readonly string[] Branches = ["Harbour", "Station", "Hill Street", "Old Town"];

    /// <summary>
    /// Every book in every branch whose title, author or branch contains <paramref name="words"/>. With
    /// <paramref name="breaks"/> it fails after the third match, as a real query can.
    /// </summary>
    public static async IAsyncEnumerable<Hit> RunAsync(string words, int stepMs, bool breaks, [EnumeratorCancellation] CancellationToken aborted = default)
    {
        var step = Math.Clamp(stepMs, 0, 5000);
        var found = 0;

        foreach (var branch in Branches)
        {
            foreach (var book in Catalog.Books)
            {
                await Task.Delay(step, aborted);

                if (!Matches(book.Title) && !Matches(Catalog.FindAuthor(book.AuthorId)!.Name) && !Matches(branch))
                {
                    continue;
                }

                yield return new Hit(book.Id, book.Title, branch);

                if (breaks && ++found == 3)
                {
                    await Task.Delay(step, aborted);

                    throw new IOException("The warehouse stopped answering (on purpose: the search asked to break part way).");
                }
            }
        }

        bool Matches(string text) => text.Contains(words, StringComparison.OrdinalIgnoreCase);
    }
}
