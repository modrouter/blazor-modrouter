using System.Text.Json;
using ModRouter.Core.Compilation;
using ModRouter.Core.Definitions;
using ModRouter.DevTools;
using static ModRouter.Test.RouteTreeTests;

namespace ModRouter.Test;

/// <summary>The route table as Markdown, Mermaid and JSON, for snapshot tests and docs.</summary>
[TestFixture]
public sealed class RouteTableExportTests
{
    static CompiledRouteTable Shared => RouteTreeTests.Table(withRedirect: false);

    [Test]
    public void Markdown_lists_the_tree_with_one_line_per_route()
    {
        Assert.That(RouteTableExport.ToMarkdown(Shared), Is.EqualTo(
            "- `/` · Home · name: home · title: Home\n" +
            "- `/customers` · CustomersPage · name: customers · guards: GuardA, GuardB\n" +
            "  - `/customers` · CustomerList · name: customer-list · index\n" +
            "  - `/customers/{id:int}` · CustomerDetails · name: customer-details · title: (computed) · aliases: `{id:int}/view` · loader: LoaderA\n"));
    }

    [Test]
    public void Mermaid_draws_a_node_per_route_and_an_edge_per_child()
    {
        Assert.That(RouteTableExport.ToMermaid(Shared), Is.EqualTo(
            "flowchart TD\n" +
            "    r0[\"/<br/>home\"]\n" +
            "    r1[\"/customers<br/>customers\"]\n" +
            "    r2[\"/customers<br/>customer-list\"]\n" +
            "    r3[\"/customers/{id:int}<br/>customer-details\"]\n" +
            "    r1 --> r2\n" +
            "    r1 --> r3\n"));
    }

    [Test]
    public void Json_round_trips_the_tree_without_sources()
    {
        var json = RouteTableExport.ToJson(Shared);
        using var document = JsonDocument.Parse(json);

        Assert.Multiple(() =>
        {
            Assert.That(document.RootElement.GetArrayLength(), Is.EqualTo(2));
            Assert.That(document.RootElement[1].GetProperty("fullTemplate").GetString(), Is.EqualTo("/customers"));
            Assert.That(document.RootElement[1].GetProperty("children").GetArrayLength(), Is.EqualTo(2));
            Assert.That(json, Does.Not.Contain("\"source\""));
            Assert.That(json, Does.Not.Contain("\"definition\""));
        });
    }

    [Test]
    public void Mermaid_escapes_characters_that_end_a_label()
    {
        var table = RouteCompiler.Compile(RouteMap.Create().Route("/a", typeof(Home), name: "x\"|<y").Build());

        Assert.That(RouteTableExport.ToMermaid(table), Does.Contain("    r0[\"/a<br/>x#quot;#124;#lt;y\"]\n"));
    }

    [Test]
    public void A_template_with_a_backtick_gets_a_longer_code_fence_in_markdown()
    {
        var table = RouteCompiler.Compile([new RouteDefinition { Template = "/a`b", Component = typeof(Home) }]);

        Assert.That(RouteTableExport.ToMarkdown(table), Is.EqualTo("- ``/a`b`` · Home\n"));
    }

    [Test]
    public void An_empty_table_exports_empty_documents()
    {
        var table = RouteCompiler.Compile([]);

        Assert.Multiple(() =>
        {
            Assert.That(RouteTableExport.ToMarkdown(table), Is.EqualTo(string.Empty));
            Assert.That(RouteTableExport.ToMermaid(table), Is.EqualTo("flowchart TD\n"));
            Assert.That(RouteTableExport.ToJson(table), Is.EqualTo("[]\n"));
        });
    }

    [Test]
    public void The_export_is_the_same_on_every_run()
    {
        var all = string.Join("|", RouteTableExport.ToMarkdown(Shared), RouteTableExport.ToMermaid(Shared), RouteTableExport.ToJson(Shared));
        var again = string.Join("|", RouteTableExport.ToMarkdown(Shared), RouteTableExport.ToMermaid(Shared), RouteTableExport.ToJson(Shared));

        Assert.That(again, Is.EqualTo(all));
        Assert.That(all, Does.Not.Contain("\r"));
    }
}
