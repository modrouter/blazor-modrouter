using Microsoft.AspNetCore.Components;
using ModRouter.Components;

namespace ModRouter.Test;

/// <summary>The binding checks of <c>AddModRouter</c>, callable on a compiled table from a unit test.</summary>
[TestFixture]
public sealed class RouteBindingValidatorTests
{
    public sealed class IdPage : ComponentBase
    {
        [Parameter]
        public int Id { get; set; }
    }

    public sealed class NoParametersPage : ComponentBase
    {
    }

    [Test]
    public void A_route_parameter_that_nearly_matches_an_unfed_component_parameter_is_reported_with_both_names()
    {
        var table = RouteTestKit.Compile(map => map.Route("/customers/{CustomerId:int}", typeof(IdPage), name: "customer"));

        var advisories = RouteBindingValidator.FindUnbound(table);

        Assert.That(RouteBindingValidator.Validate(table), Is.Empty, "it is not an error: a loader may read the value");
        Assert.That(advisories, Has.Count.EqualTo(1));
        Assert.That(advisories[0], Does.Contain("CustomerId").And.Contain("IdPage").And.Contain("'Id'"));
    }

    [Test]
    public void A_matching_name_or_a_parameter_nothing_resembles_is_not_reported()
    {
        var matching = RouteTestKit.Compile(map => map.Route("/customers/{id:int}", typeof(IdPage)));
        var read_by_a_loader = RouteTestKit.Compile(map => map.Route("/customers/{tenant}", typeof(NoParametersPage)));

        Assert.That(RouteBindingValidator.FindUnbound(matching), Is.Empty);
        Assert.That(RouteBindingValidator.FindUnbound(read_by_a_loader), Is.Empty);
    }

    [Test]
    public void The_validation_errors_of_startup_are_available_to_a_test()
    {
        var table = RouteTestKit.Compile(map => map.Route("/customers/{id}/{rest?}", typeof(IdPageWithNonNullable)));

        Assert.That(RouteBindingValidator.Validate(table), Has.Count.EqualTo(1));
    }

    public sealed class IdPageWithNonNullable : ComponentBase
    {
        [Parameter]
        public int Rest { get; set; }
    }
}
