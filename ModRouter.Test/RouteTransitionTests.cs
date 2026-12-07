using ModRouter.Core.Compilation;
using ModRouter.Core.Definitions;

namespace ModRouter.Test;

/// <summary>Declaring a page transition on a route (<c>.Transition(name)</c>) and the startup checks on it.</summary>
[TestFixture]
public sealed class RouteTransitionTests
{
    [Test]
    public void Transition_becomes_metadata_on_the_route_declared_last()
    {
        var table = RouteTestKit.Compile(map => map
            .Route("/x", typeof(ShowProbe), name: "x").Transition("slide")
            .Route("/y", typeof(ShowProbe), name: "y"));

        Assert.That(table.TryGetRoute("x", out var x), Is.True);
        Assert.That(table.TryGetRoute("y", out var y), Is.True);
        Assert.That(x!.Metadata.Get<RouteTransitionMetadata>(), Is.EqualTo(new RouteTransitionMetadata("slide")));
        Assert.That(y!.Metadata.Get<RouteTransitionMetadata>(), Is.Null);
    }

    [Test]
    public void A_group_can_declare_a_transition()
        => Assert.DoesNotThrow(() => RouteTestKit.Compile(map => map
            .Group(typeof(GroupLayoutProbe), g => g.Route("a", typeof(ShowProbe), name: "a")).Transition("lift")));

    [Test]
    public void A_blank_name_is_rejected()
        => Assert.Throws<ArgumentException>(() => RouteMap.Create().Route("/x", typeof(ShowProbe)).Transition(" "));

    [Test]
    public void Two_transitions_or_one_on_a_redirect_are_RT0030()
    {
        var twice = Assert.Throws<RouteCompilationException>(() => RouteTestKit.Compile(map => map
            .Route("/x", typeof(ShowProbe), name: "x").Transition("slide").Transition("lift")))!;
        var redirect = Assert.Throws<RouteCompilationException>(() => RouteTestKit.Compile(map => map
            .Route("/x", typeof(ShowProbe), name: "x")
            .Redirect("/old", "x").Transition("fade")))!;

        Assert.That(twice.Errors.Select(e => e.Code), Does.Contain("RT0030"));
        Assert.That(redirect.Errors.Select(e => e.Code), Does.Contain("RT0030"));
    }
}
