using System.Text.Json;
using Bunit;
using ModRouter.Components;
using ModRouter.Core.Definitions;
using ModRouter.Navigation;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Microsoft.JSInterop;
using static ModRouter.Test.ComponentTestKit;

namespace ModRouter.Test;

/// <summary>A page with a counter of its own that records its creation and disposal.</summary>
public abstract class StatefulPage : ProbeBase, IDisposable
{
    int _count;

    protected abstract string Label { get; }

    protected override void OnInitialized() => Probes.Events.Add("created:" + Label);

    public void Dispose() => Probes.Events.Add("disposed:" + Label);

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "button");
        builder.AddAttribute(1, "class", "page-" + Label);
        builder.AddAttribute(2, "onclick", EventCallback.Factory.Create(this, () => _count++));
        builder.AddContent(3, $"{Label}:{_count}");
        builder.CloseElement();
    }
}

public sealed class ListPage : StatefulPage
{
    protected override string Label => "list";
}

public sealed class ItemPage : StatefulPage
{
    [Parameter]
    public int Id { get; set; }

    protected override string Label => "item";
}

public sealed class ThirdPage : StatefulPage
{
    protected override string Label => "third";
}

/// <summary>A parent with an outlet and a counter, to show that a child transition leaves it alone.</summary>
public sealed class ShellPage : ProbeBase
{
    protected override void OnInitialized() => Probes.Events.Add("created:shell");

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "section");
        builder.OpenComponent<ModRouterOutlet>(1);
        builder.CloseComponent();
        builder.CloseElement();
    }
}

/// <summary>Live transitions (<c>ModRouterOptions.Transitions</c>) with a faked browser module.</summary>
[TestFixture]
public sealed class FluidTransitionTests
{
    BunitContext _ctx = default!;
    FakeNavigationAdapter _adapter = default!;
    BunitJSModuleInterop _module = default!;
    FakeTimeProvider _time = default!;
    int _index;

    [SetUp]
    public void SetUp()
    {
        Probes.Reset();
        _ctx = new BunitContext();
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _module = _ctx.JSInterop.SetupModule("./_content/ModRouter/mod-router-transitions.js");
        _module.Mode = JSRuntimeMode.Loose;
        _time = new FakeTimeProvider();
        _ctx.Services.AddSingleton<TimeProvider>(_time);
        _index = 0;
    }

    [TearDown]
    public async Task TearDown()
    {
        Assert.That(_ctx.Renderer.UnhandledException.IsCompleted, Is.False, () => "a render exception was swallowed: " + _ctx.Renderer.UnhandledException.Result);

        await _ctx.DisposeAsync();
    }

    static void Routes(RouteMap map) => map
        .Route("/", typeof(ListPage), name: "list")
        .Route("/items/{id:int}", typeof(ItemPage), name: "item")
        .Route("/third", typeof(ThirdPage), name: "third")
        .Route("/shell", typeof(ShellPage), name: "shell", children: shell => shell
            .Index(typeof(ListPage), name: "shell-list")
            .Route("third", typeof(ThirdPage), name: "shell-third"));

    IRenderedComponent<Components.ModRouter> Mount(Action<NavigationTransitionOptions>? configure = null, string uri = "http://localhost/")
    {
        _module.Setup<int>("prepare").SetResult(0);
        _ctx.Services.AddModRouter(Routes, options =>
        {
            options.Transitions.Enabled = true;
            configure?.Invoke(options.Transitions);
        });
        _adapter = new FakeNavigationAdapter("http://localhost/", uri) { ExecuteNavigateTo = true };
        _ctx.Services.AddSingleton<INavigationPlatformAdapter>(_adapter);

        return _ctx.Render<Components.ModRouter>();
    }

    /// <summary>Navigates, with the browser saying the history entry is <paramref name="index"/>.</summary>
    async Task GoAsync(string uri, int? index = null)
    {
        _index = index ?? _index + 1;
        _module.Setup<int>("prepare").SetResult(_index);
        await _adapter.NavigateAsync(uri, intercepted: true);
        await _adapter.SettledAsync();
    }

    static IReadOnlyList<string?> Roles(IRenderedComponent<Components.ModRouter> cut)
        => [.. All(cut, "[data-mr-page]").Select(e => $"{e.GetAttribute("data-mr-page")}:{e.TextContent}")];

    (JsonElement Spec, ModRouterOutlet.TransitionCallback Callback) LastSync(int outlet = -1)
    {
        var calls = _module.Invocations["sync"]
            .Select(i => (Spec: JsonSerializer.SerializeToElement(i.Arguments[1]), Callback: ((DotNetObjectReference<ModRouterOutlet.TransitionCallback>)i.Arguments[2]!).Value))
            .ToList();

        return outlet < 0 ? calls[^1] : calls.Where(c => c.Spec.GetProperty("id").GetString() == calls[outlet].Spec.GetProperty("id").GetString()).Last();
    }

    static bool IsRunning(JsonElement spec) => spec.GetProperty("run").ValueKind == JsonValueKind.Object;

    async Task FinishAsync()
    {
        var (spec, callback) = LastSync();
        await callback.Finished(spec.GetProperty("run").GetProperty("token").GetInt64());
    }

    [Test]
    public void Without_the_option_an_outlet_adds_no_wrapper_and_loads_no_module()
    {
        var cut = Mount(t => t.Enabled = false);

        Assert.That(All(cut, ".mr-transition-host"), Is.Empty);
        Assert.That(_module.Invocations, Is.Empty);
    }

    [Test]
    public async Task The_page_left_stays_mounted_and_inert_until_the_browser_reports_the_end()
    {
        var cut = Mount();

        await GoAsync("items/1");

        Assert.That(Roles(cut), Is.EqualTo(new[] { "leaving:list:0", "active:item:0" }));
        Assert.That(One(cut, "[data-mr-page=leaving]").HasAttribute("inert"), Is.True);
        Assert.That(Probes.Events, Does.Not.Contain("disposed:list"));
        var run = LastSync().Spec.GetProperty("run");
        Assert.That((run.GetProperty("from").GetInt32(), run.GetProperty("to").GetInt32()), Is.EqualTo((1, 0)), "forward brings the new page in from p = 1");

        await FinishAsync();

        Assert.That(Roles(cut), Is.EqualTo(new[] { "active:item:0" }));
        Assert.That(Probes.Events.Count(e => e == "disposed:list"), Is.EqualTo(1));
    }

    [Test]
    public async Task A_report_of_a_replaced_transition_changes_nothing()
    {
        var cut = Mount();
        await GoAsync("items/1");
        var (spec, callback) = LastSync();
        var stale = spec.GetProperty("run").GetProperty("token").GetInt64();

        await GoAsync("third");
        await callback.Finished(stale);

        Assert.That(Roles(cut), Is.EqualTo(new[] { "active:third:0", "leaving:item:0" }).Or.EqualTo(new[] { "leaving:item:0", "active:third:0" }));
        Assert.That(Probes.Events, Does.Contain("disposed:list"), "the first transition was ended before the second started");
    }

    [Test]
    public async Task Going_back_while_going_forward_turns_around_with_the_same_instances()
    {
        var cut = Mount();
        await cut.Find(".page-list").ClickAsync(new());
        await GoAsync("items/1");

        await GoAsync("", index: 0);

        Assert.That(Roles(cut), Is.EqualTo(new[] { "active:list:1", "leaving:item:0" }));
        Assert.That(Probes.Events.Count(e => e == "created:list"), Is.EqualTo(1));
        var run = LastSync().Spec.GetProperty("run");
        Assert.That(run.GetProperty("to").GetInt32(), Is.EqualTo(1), "the page on top leaves");
    }

    [Test]
    public async Task With_swipe_back_the_page_left_waits_hidden_and_comes_back_as_it_was()
    {
        var cut = Mount(t => t.EnableSwipeBack = true);
        await cut.Find(".page-list").ClickAsync(new());

        await GoAsync("items/1");
        await FinishAsync();

        Assert.That(Roles(cut), Is.EqualTo(new[] { "previous:list:1", "active:item:0" }));
        Assert.That(LastSync().Spec.GetProperty("previous").ValueKind, Is.EqualTo(JsonValueKind.Number));

        await GoAsync("", index: 0);
        await FinishAsync();

        Assert.That(Roles(cut), Is.EqualTo(new[] { "active:list:1" }));
        Assert.That(Probes.Events.Count(e => e == "disposed:item"), Is.EqualTo(1));
    }

    [Test]
    public async Task Only_the_configured_number_of_earlier_pages_stays()
    {
        var cut = Mount(t =>
        {
            t.EnableSwipeBack = true;
            t.RetainedPages = 1;
        });

        await GoAsync("items/1");
        await FinishAsync();
        await GoAsync("third");
        await FinishAsync();

        Assert.That(Roles(cut), Is.EqualTo(new[] { "previous:item:0", "active:third:0" }));
        Assert.That(Probes.Events, Does.Contain("disposed:list"));
    }

    [Test]
    public async Task A_replaced_history_entry_switches_at_once_by_default()
    {
        var cut = Mount();

        await GoAsync("third", index: 0);

        Assert.That(Roles(cut), Is.EqualTo(new[] { "active:third:0" }));
    }

    [Test]
    public async Task A_change_of_route_values_keeps_the_instance_unless_asked_to_animate_it()
    {
        var cut = Mount(uri: "http://localhost/items/1");

        await GoAsync("items/2");

        Assert.That(Roles(cut), Is.EqualTo(new[] { "active:item:0" }));
        Assert.That(Probes.Events.Count(e => e == "created:item"), Is.EqualTo(1));
    }

    [Test]
    public async Task Animating_route_values_makes_a_second_instance()
    {
        var cut = Mount(t => t.AnimateParameterChanges = true, "http://localhost/items/1");

        await GoAsync("items/2");

        Assert.That(All(cut, "[data-mr-page]"), Has.Count.EqualTo(2));
        Assert.That(Probes.Events.Count(e => e == "created:item"), Is.EqualTo(2));
    }

    [Test]
    public async Task Only_the_outlet_whose_page_changes_animates()
    {
        var cut = Mount(uri: "http://localhost/shell");

        await GoAsync("shell/third");

        Assert.That(All(cut, ".mr-transition-host"), Has.Count.EqualTo(2));
        Assert.That(All(cut, "[data-mr-outlet='0'] > [data-mr-page]"), Has.Count.EqualTo(1));
        Assert.That(All(cut, "[data-mr-outlet='1'] > [data-mr-page]"), Has.Count.EqualTo(2));
        Assert.That(Probes.Events.Count(e => e == "created:shell"), Is.EqualTo(1));
    }

    [Test]
    public async Task A_browser_that_never_reports_does_not_leave_the_outlet_in_the_transition()
    {
        var cut = Mount();
        await GoAsync("items/1");

        _time.Advance(TimeSpan.FromSeconds(10));

        await EventuallyAsync(() => All(cut, "[data-mr-page]").Count, Is.EqualTo(1));
    }

    [Test]
    public async Task A_browser_call_that_fails_leaves_the_new_page_shown()
    {
        _module.SetupVoid("sync", _ => true).SetException(new JSException("no module"));
        var cut = Mount();

        await GoAsync("items/1");

        await EventuallyAsync(() => Roles(cut), Is.EqualTo(new[] { "active:item:0" }));
        Assert.That(One(cut, "[data-mr-page]").GetAttribute("style"), Is.EqualTo("display:flow-root;position:relative"));
    }

    [Test]
    public async Task Zero_duration_is_passed_on_to_the_browser()
    {
        Mount(t => t.Duration = TimeSpan.Zero);

        await GoAsync("items/1");

        Assert.That(LastSync().Spec.GetProperty("config").GetProperty("duration").GetDouble(), Is.Zero);
        Assert.That(IsRunning(LastSync().Spec), Is.True);
    }

    [TestCase(-1d, 0.1, 35d)]
    [TestCase(0.3, 2d, 35d)]
    [TestCase(0.3, 0.1, 0d)]
    public void Invalid_settings_fail_at_startup(double parallax, double dimming, double damping)
        => Assert.Throws<ArgumentException>(() => new ServiceCollection().AddModRouter(Routes, o =>
        {
            o.Transitions.Parallax = parallax;
            o.Transitions.BackgroundDimming = dimming;
            o.Transitions.Spring.Damping = damping;
        }));

    [Test]
    public void Live_and_view_transitions_cannot_both_be_on()
        => Assert.Throws<ArgumentException>(() => new ServiceCollection().AddModRouter(Routes, o =>
        {
            o.Transitions.Enabled = true;
            o.ViewTransitions.Enabled = true;
        }));

    static RouteState State(string path, ModNavigationOptions? options = null)
    {
        var table = RouteTestKit.Compile(map => map
            .Route("/", typeof(ListPage), name: "list")
            .Route("/named", typeof(ThirdPage), name: "named").Transition("fade")
            .Route("/plain", typeof(ItemPage), name: "plain"));

        return new RouteState
        {
            NavigationId = 1,
            AbsoluteUri = "http://localhost" + path,
            Path = path,
            Chain = table.Match(path).Chain,
            Trigger = NavigationTrigger.Link,
            Options = options,
        };
    }

    static TransitionPlan? Plan(string from, string to, int index, int previousIndex, string? outlet = null, ModNavigationOptions? options = null)
        => TransitionPlanner.Plan(new NavigationTransitionOptions(), outlet, State(from), State(to, options), new TransitionNavigation(1, index, previousIndex));

    [Test]
    public void The_most_specific_name_wins()
    {
        Assert.That(Plan("/", "/plain", 1, 0), Is.EqualTo(new TransitionPlan("ios", false)), "the app");
        Assert.That(Plan("/", "/plain", 1, 0, outlet: "slide"), Is.EqualTo(new TransitionPlan("slide", false)), "the outlet");
        Assert.That(Plan("/", "/named", 1, 0, outlet: "slide"), Is.EqualTo(new TransitionPlan("fade", false)), "the route");
        Assert.That(Plan("/", "/named", 1, 0, options: new() { Transition = "slide-up" }), Is.EqualTo(new TransitionPlan("slide-up", false)), "the navigation");
        Assert.That(Plan("/", "/named", 1, 0, options: new() { Transition = "none" }), Is.Null);
    }

    [Test]
    public void The_direction_comes_from_the_history_unless_the_navigation_says()
    {
        Assert.That(Plan("/named", "/", 0, 1), Is.EqualTo(new TransitionPlan("fade", true)), "back plays the name of the page left");
        Assert.That(Plan("/", "/plain", 1, 1), Is.Null, "a replaced entry");
        Assert.That(Plan("/", "/plain", 1, 1, options: new() { TransitionDirection = NavigationTransitionDirection.Backward }), Is.EqualTo(new TransitionPlan("ios", true)));
    }

    [Test]
    public void The_same_path_is_not_a_page_change()
        => Assert.That(Plan("/plain", "/plain", 1, 0), Is.Null);
}
