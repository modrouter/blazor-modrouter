using System.Text.RegularExpressions;

namespace ModRouter.Test;

/// <summary>The samples stay findable and alike: a sample is any folder below <c>samples/</c> that has a README.md.</summary>
[TestFixture]
public sealed partial class SampleConsistencyTests
{
    static string RepositoryRoot => Path.GetFullPath(Path.Combine(RouterDocs.Root, ".."));

    [GeneratedRegex(@"ModRouter\.Samples\.[\w.]+")]
    private static partial Regex SampleNamespace();

    static string SamplesRoot => Path.Combine(RepositoryRoot, "samples");

    // Every file below the samples that somebody wrote: no build output and no npm packages.
    static IEnumerable<string> SourceFiles(string folder, string pattern)
    {
        foreach (var file in Directory.GetFiles(folder, pattern).Where(f => !f.EndsWith(".user", StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            yield return file;
        }

        foreach (var child in Directory.GetDirectories(folder).Order(StringComparer.Ordinal))
        {
            if (Path.GetFileName(child) is not ("bin" or "obj" or "node_modules"))
            {
                foreach (var file in SourceFiles(child, pattern))
                {
                    yield return file;
                }
            }
        }
    }

    // The Pages and Routing files of a hosting sample, by "folder/file", with the sample's own namespace taken out.
    static SortedDictionary<string, string> SharedApp(string sample)
    {
        var files = new SortedDictionary<string, string>(StringComparer.Ordinal);

        foreach (var file in SourceFiles(sample, "*"))
        {
            var folder = Path.GetFileName(Path.GetDirectoryName(file)!);

            // The sample's own folder may be called Pages too (samples/Routes/Pages); its root files are not screens.
            if (folder is "Pages" or "Routing" && Path.GetDirectoryName(file) != sample)
            {
                files.Add($"{folder}/{Path.GetFileName(file)}", SampleNamespace().Replace(File.ReadAllText(file).ReplaceLineEndings("\n"), "ModRouter.Samples.X"));
            }
        }

        return files;
    }

    // A screen without what only one route source writes on it: its route attributes, and the usings they need.
    static string Screen(string text)
        => string.Join('\n', text.Split('\n').Where(line => !line.StartsWith("@page ", StringComparison.Ordinal)
            && !line.StartsWith("@attribute ", StringComparison.Ordinal) && !line.StartsWith("@using ", StringComparison.Ordinal))).TrimStart('\n');

    // Build output and npm packages carry README files of their own.
    static IEnumerable<string> Samples(string folder)
    {
        foreach (var child in Directory.GetDirectories(folder).Order(StringComparer.Ordinal))
        {
            if (Path.GetFileName(child) is "bin" or "obj" or "node_modules")
            {
                continue;
            }

            if (File.Exists(Path.Combine(child, "README.md")))
            {
                yield return Path.GetRelativePath(RepositoryRoot, child).Replace(Path.DirectorySeparatorChar, '/');
            }

            foreach (var nested in Samples(child))
            {
                yield return nested;
            }
        }
    }

    [Test]
    public void The_samples_page_links_every_sample()
    {
        var samples = Samples(Path.Combine(RepositoryRoot, "samples")).ToList();

        Assert.That(samples, Is.Not.Empty);

        var page = RouterDocs.Read("docs/samples.md");

        foreach (var sample in samples)
        {
            Assert.That(page.Split($"https://github.com/modrouter/blazor-modrouter/tree/main/{sample})"), Has.Length.EqualTo(2), $"docs/samples.md must link {sample} once");
        }
    }

    [Test]
    public void Every_sample_readme_has_the_sections_in_order()
    {
        string[] expected = ["## What it shows", "## Run it", "## Read these files first", "## Docs"];

        foreach (var sample in Samples(SamplesRoot))
        {
            var headings = File.ReadAllLines(Path.Combine(RepositoryRoot, sample, "README.md")).Where(l => l.StartsWith("## ", StringComparison.Ordinal)).ToList();

            Assert.That(headings.Take(expected.Length), Is.EqualTo(expected), sample);
        }
    }

    [Test]
    public void Every_sample_project_is_in_the_samples_solution()
    {
        var solution = File.ReadAllText(Path.Combine(SamplesRoot, "Samples.slnx"));

        foreach (var project in SourceFiles(SamplesRoot, "*.csproj"))
        {
            var path = Path.GetRelativePath(SamplesRoot, project).Replace(Path.DirectorySeparatorChar, '/');

            Assert.That(solution.Split($"Path=\"{path}\""), Has.Length.EqualTo(2), $"samples/Samples.slnx must list {path} once");
        }
    }

    [Test]
    public void Every_sample_component_has_a_code_behind()
    {
        var missing = SourceFiles(SamplesRoot, "*.razor")
            .Where(f => Path.GetFileName(f) != "_Imports.razor" && !File.Exists(f + ".cs"))
            .Select(f => Path.GetRelativePath(RepositoryRoot, f))
            .ToList();

        Assert.That(missing, Is.Empty);
    }

    // Outside Development, `dotnet run` serves no scripts or styles from MapStaticAssets: the app looks broken and says nothing.
    [Test]
    public void A_server_sample_readme_says_how_to_run_it_outside_development()
    {
        var checkedSamples = 0;

        foreach (var sample in Samples(SamplesRoot))
        {
            var folder = Path.Combine(RepositoryRoot, sample);

            if (SourceFiles(folder, "Program.cs").Any(f => File.ReadAllText(f).Contains("MapStaticAssets", StringComparison.Ordinal)))
            {
                checkedSamples++;
                Assert.That(File.ReadAllText(Path.Combine(folder, "README.md")), Does.Contain("dotnet publish"), sample);
            }
        }

        Assert.That(checkedSamples, Is.Not.Zero);
    }

    // The comparison below ignores route lines, so the two samples that declare routes elsewhere must have none.
    [Test]
    public void Only_the_page_attribute_sample_puts_routes_on_its_screens()
    {
        var stray = new[] { "Fluent", "Markup" }
            .SelectMany(name => SharedApp(Path.Combine(SamplesRoot, "Routes", name)).Select(f => (File: $"{name}/{f.Key}", Text: f.Value)))
            .Where(f => f.File.EndsWith(".razor", StringComparison.Ordinal))
            .Where(f => f.Text.Split('\n').Any(l => l.StartsWith("@page ", StringComparison.Ordinal) || l.StartsWith("@attribute [Route", StringComparison.Ordinal)))
            .Select(f => f.File);

        Assert.That(stray, Is.Empty);
    }

    // Samples get copied into apps that go to production.
    [Test]
    public void A_server_rendered_sample_has_the_production_middleware()
    {
        var programs = SourceFiles(SamplesRoot, "Program.cs").Where(f => File.ReadAllText(f).Contains("MapRazorComponents", StringComparison.Ordinal)).ToList();

        Assert.That(programs, Is.Not.Empty);

        foreach (var program in programs)
        {
            var text = File.ReadAllText(program).ReplaceLineEndings("\n");

            Assert.That(text, Does.Match(@"if \(!app\.Environment\.IsDevelopment\(\)\)\n\{[^}]*UseExceptionHandler[^}]*UseHsts"), Path.GetRelativePath(RepositoryRoot, program));
        }
    }

    [Test]
    public void Route_samples_share_their_screens_and_routing()
    {
        var root = Path.Combine(SamplesRoot, "Routes");
        var samples = Directory.GetDirectories(root).Order(StringComparer.Ordinal).ToList();

        Assert.That(samples, Has.Count.GreaterThan(1), "samples/Routes has nothing to compare");

        var reference = SharedApp(Path.Combine(root, "Fluent"));

        Assert.That(reference, Is.Not.Empty);

        foreach (var sample in samples)
        {
            var name = Path.GetFileName(sample);
            var files = SharedApp(sample);

            // Page attributes cannot declare a group, so that sample has no layout for one.
            var expected = reference.Keys.Where(f => name != "Pages" || !f.StartsWith("Pages/MembersSection.", StringComparison.Ordinal));

            Assert.That(files.Keys, Is.EqualTo(expected), name);

            foreach (var (file, text) in files)
            {
                // The page attribute sample saves with the generated typed helper.
                if (name != "Pages" || file != "Pages/BookEditPage.razor.cs")
                {
                    Assert.That(Screen(text), Is.EqualTo(Screen(reference[file])), $"{name}/{file} differs from Fluent's");
                }
            }
        }
    }

    // One side of the migration sample by relative path, with its own name taken out. The ports are the only other
    // difference in launchSettings.json, which is left out.
    static SortedDictionary<string, string> Migration(string side)
    {
        var root = Path.Combine(SamplesRoot, "Features", "Migration", side);

        Assert.That(Directory.Exists(root), Is.True, $"samples/Features/Migration/{side} is missing");

        var files = new SortedDictionary<string, string>(StringComparer.Ordinal);

        foreach (var file in SourceFiles(root, "*").Where(f => Path.GetFileName(f) != "launchSettings.json"))
        {
            var name = Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/');

            files.Add(Neutral(name), Neutral(File.ReadAllText(file).ReplaceLineEndings("\n")));
        }

        return files;

        static string Neutral(string text) => Regex.Replace(text, @"ModRouter\.Samples\.Migration\.(Before|After)", "ModRouter.Samples.Migration.X");
    }

    // A diff in the usual sense, blank lines aside: "-line" is gone from where it was and "+line" is new where it is, so a
    // moved or re-indented line shows up as both.
    static List<string> Changes(string before, string after)
    {
        static string[] Lines(string text) => text.Split('\n').Where(l => l.Trim().Length > 0).ToArray();

        var a = Lines(before);
        var b = Lines(after);

        // common[i, j] is how many lines a[i..] and b[j..] keep in the same order.
        var common = new int[a.Length + 1, b.Length + 1];

        for (var i = a.Length - 1; i >= 0; i--)
        {
            for (var j = b.Length - 1; j >= 0; j--)
            {
                common[i, j] = a[i] == b[j] ? common[i + 1, j + 1] + 1 : Math.Max(common[i + 1, j], common[i, j + 1]);
            }
        }

        var changes = new List<string>();

        for (int i = 0, j = 0; i < a.Length || j < b.Length;)
        {
            if (i < a.Length && j < b.Length && a[i] == b[j])
            {
                i++;
                j++;
            }
            else if (j == b.Length || (i < a.Length && common[i + 1, j] >= common[i, j + 1]))
            {
                changes.Add("-" + a[i++]);
            }
            else
            {
                changes.Add("+" + b[j++]);
            }
        }

        return changes;
    }

    [Test]
    public void The_migration_apps_differ_only_in_the_files_that_switch_router()
    {
        var before = Migration("Before");
        var after = Migration("After");

        Assert.That(after.Keys, Is.EqualTo(before.Keys));
        Assert.That(before.Keys.Where(f => before[f] != after[f]),
            Is.EqualTo(new[] { "App.razor", "ModRouter.Samples.Migration.X.csproj", "Program.cs", "wwwroot/index.html" }));
    }

    [Test]
    public void The_migration_readme_lists_every_changed_line()
    {
        var before = Migration("Before");
        var after = Migration("After");
        var listed = new List<string>();
        var inDiff = false;

        foreach (var line in File.ReadAllLines(Path.Combine(SamplesRoot, "Features", "Migration", "README.md")))
        {
            if (line.StartsWith("```", StringComparison.Ordinal))
            {
                inDiff = line == "```diff";
            }
            else if (inDiff && line is ['+' or '-', ..] && line[1..].Trim().Length > 0)
            {
                listed.Add(line.TrimEnd());
            }
        }

        var changed = before.Keys.SelectMany(f => Changes(before[f], after[f]));

        Assert.That(listed.Order(StringComparer.Ordinal), Is.EqualTo(changed.Order(StringComparer.Ordinal)));
    }

    [Test]
    public void Hosting_samples_share_their_pages_and_routing()
    {
        var root = Path.Combine(SamplesRoot, "Hosting");

        Assert.That(Directory.Exists(root), Is.True, "samples/Hosting is missing");

        var reference = SharedApp(Path.Combine(root, "WebAssembly"));

        Assert.That(reference, Is.Not.Empty);

        foreach (var sample in Directory.GetDirectories(root).Order(StringComparer.Ordinal))
        {
            var name = Path.GetFileName(sample);
            var files = SharedApp(sample);

            // Static SSR has no interactivity, so its sign-in page cannot be the interactive one.
            var skip = name == "StaticSsr" ? "Pages/SignInPage." : null;

            Assert.That(files.Keys, Is.EqualTo(reference.Keys), name);

            foreach (var (file, text) in files)
            {
                if (skip is null || !file.StartsWith(skip, StringComparison.Ordinal))
                {
                    Assert.That(text, Is.EqualTo(reference[file]), $"{name}/{file} differs from WebAssembly's");
                }
            }
        }
    }
}
