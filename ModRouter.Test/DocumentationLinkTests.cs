using System.Text.RegularExpressions;

namespace ModRouter.Test;

/// <summary>The router's README and topic pages link to each other: every relative link and anchor resolves, the README lists every page, and no page keeps a slice label.</summary>
[TestFixture]
public sealed partial class DocumentationLinkTests
{
    [GeneratedRegex(@"\[[^\]]*\]\(([^)\s]+)(?:\s+""[^""]*"")?\)")]
    private static partial Regex LinkPattern();

    [GeneratedRegex(@"^(#{1,6})\s+(.*?)\s*#*\s*$")]
    private static partial Regex HeadingPattern();

    [GeneratedRegex(@"\(slice \d[a-d]?\)", RegexOptions.IgnoreCase)]
    private static partial Regex SliceLabelPattern();

    [GeneratedRegex(@"^https://github\.com/modrouter/blazor-modrouter/(?:blob|tree)/main/(?<path>[^#?]+)")]
    private static partial Regex RepositoryLinkPattern();

    static IEnumerable<string> Files()
    {
        yield return "README.md";

        var docs = Path.Combine(RouterDocs.Root, "docs");

        // The lessons live in docs/lessons; the lessons page links them, the README links every page directly in docs.
        foreach (var page in Directory.GetFiles(docs, "*.md", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            yield return "docs/" + Path.GetRelativePath(docs, page).Replace(Path.DirectorySeparatorChar, '/');
        }
    }

    [TestCaseSource(nameof(Files))]
    public void Every_relative_link_and_anchor_resolves(string file)
    {
        var broken = new List<string>();

        foreach (var link in Links(RouterDocs.Read(file)))
        {
            if (link.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || link.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || link.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var hash = link.IndexOf('#');
            var target = hash < 0 ? link : link[..hash];
            var anchor = hash < 0 ? null : link[(hash + 1)..];
            var path = target.Length == 0
                ? Path.Combine(RouterDocs.Root, file)
                : Path.GetFullPath(Path.Combine(RouterDocs.Root, Path.GetDirectoryName(file) ?? string.Empty, target));

            if (!File.Exists(path))
            {
                broken.Add($"{link} (no such file)");

                continue;
            }

            if (anchor is not null && path.EndsWith(".md", StringComparison.OrdinalIgnoreCase) && !Anchors(File.ReadAllText(path)).Contains(anchor))
            {
                broken.Add($"{link} (no such heading)");
            }
        }

        Assert.That(broken, Is.Empty, $"{file}: {string.Join("; ", broken)}");
    }

    [Test]
    public void The_README_lists_every_topic_page()
    {
        var readme = RouterDocs.Read("README.md");

        foreach (var page in Files().Where(f => f.StartsWith("docs/", StringComparison.Ordinal) && f.Count(c => c == '/') == 1))
        {
            Assert.That(readme, Does.Contain($"]({page})"), $"README.md does not link {page}");
        }
    }

    [Test]
    public void The_lessons_page_lists_every_lesson()
    {
        var lessons = RouterDocs.Read("docs/lessons.md");

        foreach (var page in Files().Where(f => f.StartsWith("docs/lessons/", StringComparison.Ordinal)))
        {
            Assert.That(lessons, Does.Contain($"]({page["docs/".Length..]})"), $"docs/lessons.md does not link {page}");
        }
    }

    [TestCaseSource(nameof(Files))]
    public void No_heading_carries_a_slice_label(string file)
    {
        var labelled = RouterDocs.Read(file).Split('\n').Where(l => l.StartsWith('#') && SliceLabelPattern().IsMatch(l)).ToList();

        Assert.That(labelled, Is.Empty);
    }

    [TestCaseSource(nameof(Files))]
    public void Every_link_into_the_repository_names_something_that_exists(string file)
    {
        var broken = new List<string>();

        foreach (var link in Links(RouterDocs.Read(file)))
        {
            var match = RepositoryLinkPattern().Match(link);

            if (!match.Success)
            {
                continue;
            }

            var path = Path.Combine(RouterDocs.Root, "..", match.Groups["path"].Value);

            if (!File.Exists(path) && !Directory.Exists(path))
            {
                broken.Add(link);
            }
        }

        Assert.That(broken, Is.Empty, $"{file}: {string.Join("; ", broken)}");
    }

    [TestCaseSource(nameof(Files))]
    public void No_page_names_a_folder_that_moved(string file)
        => Assert.That(RouterDocs.Read(file), Does.Not.Match(@"ModRouter\.Sample(?!s)|ModRouter\.Crm/|--project ModRouter\.Crm"));

    // Links outside fenced code blocks: a link in an example is not a link.
    static IEnumerable<string> Links(string text)
    {
        var inFence = false;

        foreach (var line in text.Split('\n'))
        {
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                inFence = !inFence;

                continue;
            }

            if (inFence)
            {
                continue;
            }

            foreach (Match match in LinkPattern().Matches(line))
            {
                yield return match.Groups[1].Value;
            }
        }
    }

    // GitHub-style heading slugs: lower case, punctuation removed, spaces to hyphens, a numeric suffix for a repeat.
    static HashSet<string> Anchors(string text)
    {
        var anchors = new HashSet<string>(StringComparer.Ordinal);
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        var inFence = false;

        foreach (var line in text.Split('\n'))
        {
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                inFence = !inFence;

                continue;
            }

            var heading = inFence ? Match.Empty : HeadingPattern().Match(line.TrimEnd('\r'));

            if (!heading.Success)
            {
                continue;
            }

            var slug = new string(heading.Groups[2].Value.ToLowerInvariant().Where(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_').ToArray()).Replace(' ', '-');
            var count = seen.GetValueOrDefault(slug);
            seen[slug] = count + 1;
            anchors.Add(count == 0 ? slug : $"{slug}-{count}");
        }

        return anchors;
    }
}
