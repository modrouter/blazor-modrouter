using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using ModRouter.Components;
using ModRouter.Core.Definitions;
using ModRouter.Navigation;

namespace ModRouter.Test;

/// <summary>The cascaded <see cref="RouteLevel"/> tells each page whether it is the deepest one on screen, and updates as levels open and close.</summary>
[TestFixture]
public sealed class RouteLevelTests
{
    public abstract class LevelPage : ComponentBase
    {
        [CascadingParameter]
        RouteLevel? Level { get; set; }

        protected abstract string Id { get; }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "div");
            builder.AddAttribute(1, "id", Id);
            builder.AddAttribute(2, "data-depth", Level?.Depth);
            builder.AddAttribute(3, "data-leaf", Level?.IsLeaf.ToString());
            builder.AddAttribute(4, "data-parent", Level?.Parent?.RouteName ?? "none");
            builder.OpenComponent<ModRouterOutlet>(5);
            builder.CloseComponent();
            builder.CloseElement();
        }
    }

    public sealed class TopPage : LevelPage
    {
        protected override string Id => "top";
    }

    public sealed class MiddlePage : LevelPage
    {
        protected override string Id => "middle";
    }

    public sealed class BottomPage : LevelPage
    {
        protected override string Id => "bottom";
    }

    static void Routes(RouteMap map) => map
        .Route("/a", typeof(TopPage), name: "a", children: a => a
            .Route("b", typeof(MiddlePage), name: "b", children: b => b
                .Route("c", typeof(BottomPage), name: "c")));

    BunitContext _ctx = default!;

    [SetUp]
    public void SetUp() => _ctx = new BunitContext();

    [TearDown]
    public async Task TearDown() => await _ctx.DisposeAsync();

    IRenderedComponent<Components.ModRouter> Mount(string uri)
    {
        _ctx.Services.AddModRouter(Routes);
        _ctx.Services.AddSingleton<INavigationPlatformAdapter>(new FakeNavigationAdapter("http://localhost/", uri) { ExecuteNavigateTo = true });

        return _ctx.Render<Components.ModRouter>();
    }

    static string Leaf(IRenderedComponent<Components.ModRouter> cut, string id) => cut.Find($"#{id}").GetAttribute("data-leaf")!;

    [Test]
    public void Only_the_deepest_level_is_the_leaf()
    {
        var cut = Mount("http://localhost/a/b/c");

        Assert.That(cut.Find("#top").GetAttribute("data-depth"), Is.EqualTo("0"));
        Assert.That(cut.Find("#bottom").GetAttribute("data-depth"), Is.EqualTo("2"));
        Assert.That(Leaf(cut, "top"), Is.EqualTo("False"));
        Assert.That(Leaf(cut, "middle"), Is.EqualTo("False"));
        Assert.That(Leaf(cut, "bottom"), Is.EqualTo("True"));
        Assert.That(cut.Find("#top").GetAttribute("data-parent"), Is.EqualTo("none"));
        Assert.That(cut.Find("#bottom").GetAttribute("data-parent"), Is.EqualTo("b"));
    }

    [Test]
    public async Task The_value_follows_a_deeper_level_that_opens_and_closes()
    {
        var cut = Mount("http://localhost/a/b");
        var navigation = _ctx.Services.GetRequiredService<INavigationService>();
        Assert.That(Leaf(cut, "middle"), Is.EqualTo("True"));

        await _ctx.Renderer.Dispatcher.InvokeAsync(() => navigation.NavigateToAsync("a/b/c"));
        cut.WaitForAssertion(() => Assert.That(Leaf(cut, "middle"), Is.EqualTo("False")));
        Assert.That(Leaf(cut, "bottom"), Is.EqualTo("True"));

        await _ctx.Renderer.Dispatcher.InvokeAsync(() => navigation.NavigateToParentAsync());
        cut.WaitForAssertion(() => Assert.That(cut.FindAll("#bottom"), Is.Empty));
        Assert.That(Leaf(cut, "middle"), Is.EqualTo("True"), "the level is the leaf again once the deeper one closed");
    }
}
