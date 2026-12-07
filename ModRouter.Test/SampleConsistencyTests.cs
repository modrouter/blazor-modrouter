namespace ModRouter.Test;

/// <summary>The samples stay findable: a sample is any folder below <c>samples/</c> that has a README.md.</summary>
[TestFixture]
public sealed class SampleConsistencyTests
{
    static string RepositoryRoot => Path.GetFullPath(Path.Combine(RouterDocs.Root, ".."));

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
            Assert.That(page, Does.Contain($"https://github.com/modrouter/blazor-modrouter/tree/main/{sample})"), $"docs/samples.md does not link {sample}");
        }
    }
}
