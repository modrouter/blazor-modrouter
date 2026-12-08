using System.Text.RegularExpressions;

namespace ModRouter.Test;

/// <summary>
/// Docs pages quote real code from the samples. A code block whose first line names a file under <c>samples/</c>
/// (<c>// samples/Crm/Crm/CrmRoutes.cs</c>, <c>@* samples/Crm/Crm/Pages/AccountPage.razor *@</c> or
/// <c>/* samples/Crm/wwwroot/css/theme.css */</c>) must consist of lines that exist in that file, so a page cannot drift
/// away from the code it teaches. A line that is only an ellipsis is skipped.
/// </summary>
[TestFixture]
public sealed partial class SampleSnippetTests
{
    [GeneratedRegex(@"(?<![\w./-])samples/(?<path>[^\s*]+)")]
    private static partial Regex SamplePath();

    static string RepositoryRoot => Path.GetFullPath(Path.Combine(RouterDocs.Root, ".."));

    static IEnumerable<string> Pages()
    {
        yield return "README.md";

        var docs = Path.Combine(RouterDocs.Root, "docs");

        foreach (var page in Directory.GetFiles(docs, "*.md", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            yield return "docs/" + Path.GetRelativePath(docs, page).Replace(Path.DirectorySeparatorChar, '/');
        }
    }

    static IEnumerable<string> Lessons() => Pages().Where(p => p.StartsWith("docs/lessons/", StringComparison.Ordinal));

    [TestCaseSource(nameof(Pages))]
    public void The_code_a_page_quotes_from_a_sample_exists_in_it(string page)
    {
        var problems = new List<string>();

        foreach (var (file, lines, number) in Snippets(RouterDocs.ReadLines(page)))
        {
            var path = Path.Combine(RepositoryRoot, "samples", file);

            if (!File.Exists(path))
            {
                problems.Add($"block {number}: samples/{file} does not exist");

                continue;
            }

            var known = File.ReadAllLines(path).Select(l => l.Trim()).ToHashSet(StringComparer.Ordinal);

            foreach (var line in lines)
            {
                if (!known.Contains(line))
                {
                    problems.Add($"block {number} (samples/{file}): not in the file: {line}");
                }
            }
        }

        Assert.That(problems, Is.Empty, string.Join(Environment.NewLine, problems));
    }

    [TestCaseSource(nameof(Lessons))]
    public void Every_lesson_quotes_sample_code(string lesson)
        => Assert.That(Snippets(RouterDocs.ReadLines(lesson)).Count(), Is.GreaterThan(0), $"{lesson} quotes no sample code; mark a block with its file");

    // Yields the code blocks whose first line names a sample file, with their other lines trimmed and without blanks or ellipses.
    static IEnumerable<(string File, List<string> Lines, int Number)> Snippets(string[] lines)
    {
        var block = -1;

        for (var i = 0; i < lines.Length; i++)
        {
            if (!lines[i].TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                continue;
            }

            var end = Array.FindIndex(lines, i + 1, l => l.TrimStart().StartsWith("```", StringComparison.Ordinal));
            block++;

            if (end < 0)
            {
                yield break;
            }

            var body = lines[(i + 1)..end];
            var match = body.Length > 0 ? SamplePath().Match(body[0]) : Match.Empty;

            if (match.Success && (body[0].TrimStart().StartsWith("//", StringComparison.Ordinal) || body[0].TrimStart().StartsWith("@*", StringComparison.Ordinal) || body[0].TrimStart().StartsWith("/*", StringComparison.Ordinal)))
            {
                var code = body.Skip(1).Select(l => l.Trim()).Where(l => l.Length > 0 && l is not ("..." or "// ...")).ToList();

                yield return (match.Groups["path"].Value, code, block + 1);
            }

            i = end;
        }
    }
}
