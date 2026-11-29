using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using ModRouter.Core.Compilation;

namespace ModRouter.DevTools;

/// <summary>
/// The compiled route table as text: Markdown for a snapshot test or a doc page, Mermaid for a diagram, JSON for tools. The
/// output follows declaration order, separates lines with <c>\n</c> on every platform and leaves out where each route was
/// declared, so a snapshot changes only when the routes do.
/// </summary>
public static class RouteTableExport
{
    static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { WithoutSource } },
    };

    /// <summary>One bullet per route, indented by depth: its full template, component, and name, title, flags, guards and loader when present.</summary>
    public static string ToMarkdown(CompiledRouteTable table)
    {
        var text = new StringBuilder();
        WriteMarkdown(text, RouteTree.From(table), 0);

        return text.ToString();
    }

    /// <summary>A Mermaid <c>flowchart TD</c> with a node per route (its full template and name) and an edge from each route to each child.</summary>
    public static string ToMermaid(CompiledRouteTable table)
    {
        var nodes = new StringBuilder();
        var edges = new StringBuilder();
        var next = 0;

        foreach (var root in RouteTree.From(table))
        {
            WriteMermaid(root, nodes, edges, ref next);
        }

        return "flowchart TD\n" + nodes + edges;
    }

    /// <summary>The tree of <see cref="RouteNode"/>s as indented camel-case JSON, without null values or sources.</summary>
    public static string ToJson(CompiledRouteTable table)
        => JsonSerializer.Serialize(RouteTree.From(table), JsonOptions).Replace("\r\n", "\n", StringComparison.Ordinal) + "\n";

    static void WriteMarkdown(StringBuilder text, IReadOnlyList<RouteNode> nodes, int depth)
    {
        foreach (var node in nodes)
        {
            var parts = new List<string> { CodeSpan(node.FullTemplate), node.ComponentName };
            Add(parts, "name: ", node.Name);
            Add(parts, "title: ", node.Title);

            if (node.IsIndex)
            {
                parts.Add("index");
            }

            if (node.IsGroup)
            {
                parts.Add("group");
            }

            Add(parts, "aliases: ", node.Aliases.Count == 0 ? null : string.Join(", ", node.Aliases.Select(CodeSpan)));
            Add(parts, "guards: ", node.Guards.Count == 0 ? null : string.Join(", ", node.Guards));
            Add(parts, "leave guards: ", node.LeaveGuards.Count == 0 ? null : string.Join(", ", node.LeaveGuards));
            Add(parts, "loader: ", node.Loader);
            Add(parts, "redirect to: ", node.RedirectTo);

            text.Append(' ', depth * 2).Append("- ").Append(string.Join(" · ", parts)).Append('\n');
            WriteMarkdown(text, node.Children, depth + 1);
        }
    }

    static void Add(List<string> parts, string label, string? value)
    {
        if (value is not null)
        {
            parts.Add(label + value);
        }
    }

    // A CommonMark code span: a fence one backtick longer than the longest run inside, padded when the text starts or ends with one.
    static string CodeSpan(string text)
    {
        var longest = 0;
        var run = 0;

        foreach (var character in text)
        {
            run = character == '`' ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        var fence = new string('`', longest + 1);
        var padding = text.StartsWith('`') || text.EndsWith('`') ? " " : string.Empty;

        return fence + padding + text + padding + fence;
    }

    static int WriteMermaid(RouteNode node, StringBuilder nodes, StringBuilder edges, ref int next)
    {
        var id = next++;
        var label = Escape(node.FullTemplate) + (node.Name is null ? string.Empty : "<br/>" + Escape(node.Name));
        nodes.Append("    r").Append(id).Append("[\"").Append(label).Append("\"]\n");

        foreach (var child in node.Children)
        {
            var childId = WriteMermaid(child, nodes, edges, ref next);
            edges.Append("    r").Append(id).Append(" --> r").Append(childId).Append('\n');
        }

        return id;
    }

    static string Escape(string text)
        => text.Replace("\"", "#quot;", StringComparison.Ordinal)
            .Replace("<", "#lt;", StringComparison.Ordinal)
            .Replace("|", "#124;", StringComparison.Ordinal);

    static void WithoutSource(JsonTypeInfo info)
    {
        if (info.Type != typeof(RouteNode))
        {
            return;
        }

        for (var i = info.Properties.Count - 1; i >= 0; i--)
        {
            // The definition is an object graph for the inspector, not data; a required property that is ignored would also fail validation.
            if (info.Properties[i].Name is "source" or "definition")
            {
                info.Properties.RemoveAt(i);
            }
        }
    }
}
