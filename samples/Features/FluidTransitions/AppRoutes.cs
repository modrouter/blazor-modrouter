using ModRouter.Core.Definitions;
using ModRouter.Samples.FluidTransitions.Pages;

namespace ModRouter.Samples.FluidTransitions;

/// <summary>The screens. A person's screen has tabs in an outlet of its own, so a tab change moves only the tabs.</summary>
public static class AppRoutes
{
    /// <summary>Declares the routes.</summary>
    public static void Configure(RouteMap routes) => routes
        .Route("/", typeof(PeopleScreen), name: "people", title: "People")
        .Route("/people/{id:int}", typeof(PersonScreen), values => Directory.Find(values.Get<int>("id"))?.Name ?? "Nobody", name: "person", children: person => person
            .Index(typeof(AboutTab), name: "about")
            .Route("activity", typeof(ActivityTab), name: "activity", title: "Activity").Transition("slide"))
        .Route("/compose", typeof(ComposeScreen), name: "compose", title: "New message").Transition("slide-up")
        .Route("/slow", typeof(SlowScreen), name: "slow", title: "Slow report").Loader<SlowLoader>();
}
