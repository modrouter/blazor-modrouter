namespace ModRouter;

/// <summary>The built-in presets of live page transitions. An app can register its own name in the browser module.</summary>
public static class NavigationTransitionNames
{
    /// <summary>Switch at once.</summary>
    public const string None = "none";

    /// <summary>The new page slides over the old one, which gives way a little and dims.</summary>
    public const string IOS = "ios";

    /// <summary>Both pages slide together.</summary>
    public const string Slide = "slide";

    /// <summary>A cross-fade.</summary>
    public const string Fade = "fade";

    /// <summary>The new page comes up from below.</summary>
    public const string SlideUp = "slide-up";

    /// <summary>A fade with a slight change of size.</summary>
    public const string ScaleFade = "scale-fade";
}

/// <summary>Which way a navigation moves through the pages.</summary>
public enum NavigationTransitionDirection
{
    /// <summary>Read from the browser history.</summary>
    Auto,

    /// <summary>Deeper: the new page comes in over the old one.</summary>
    Forward,

    /// <summary>Back: the old page leaves and uncovers the new one.</summary>
    Backward,

    /// <summary>The history entry is replaced (see <see cref="NavigationTransitionOptions.ReplaceName"/>).</summary>
    Replace,
}

/// <summary>What moves a programmatic transition. A released swipe always settles with the spring.</summary>
public enum NavigationAnimationEngine
{
    /// <summary>A fixed duration and easing curve.</summary>
    Curve,

    /// <summary>The spring of <see cref="NavigationTransitionOptions.Spring"/>, which decides the duration.</summary>
    Spring,
}

/// <summary>Recognizing and judging the swipe-back gesture. Distances are CSS pixels.</summary>
public sealed class SwipeGestureOptions
{
    /// <summary>How far from the outlet's leading edge a swipe may start. Default 24.</summary>
    public double EdgeActivationWidth { get; set; } = 24;

    /// <summary>How far the pointer moves before the router decides what the gesture is. Default 8.</summary>
    public double GestureSlop { get; set; } = 8;

    /// <summary>How much more horizontal than vertical a swipe must be. Default 1.5.</summary>
    public double HorizontalDominanceRatio { get; set; } = 1.5;

    /// <summary>The part of the outlet's width the projected position must pass to go back. Default 0.5.</summary>
    public double CompletionThreshold { get; set; } = 0.5;

    /// <summary>How far ahead the release velocity is projected, in milliseconds. Default 180.</summary>
    public double ProjectionTimeMs { get; set; } = 180;

    /// <summary>The shortest travel at which a flick can go back. Default 12.</summary>
    public double MinimumFlickDistance { get; set; } = 12;

    /// <summary>Resist, rather than ignore, a drag past the resting position. Off by default.</summary>
    public bool EnableRubberBanding { get; set; }

    /// <summary>Let a mouse swipe too, for demonstrations and testing. Off by default.</summary>
    public bool EnableMouseGestures { get; set; }

    /// <summary>
    /// A CSS selector of regions where no swipe starts. Form fields, sliders, horizontally scrolled elements and anything
    /// under <c>data-mr-no-swipe</c> are excluded already.
    /// </summary>
    public string? Exclude { get; set; }

    /// <summary>
    /// How long a completed swipe waits for the router to commit the page before the screen springs back (a leave guard that
    /// asks a question, a slow loader). A later commit still animates. Default 500 ms.
    /// </summary>
    public TimeSpan CommitTimeout { get; set; } = TimeSpan.FromMilliseconds(500);
}

/// <summary>The damped spring, in units of "fraction of the outlet's width" and seconds. The defaults do not bounce.</summary>
public sealed class SpringAnimationOptions
{
    /// <summary>Default 1.</summary>
    public double Mass { get; set; } = 1;

    /// <summary>Default 300.</summary>
    public double Stiffness { get; set; } = 300;

    /// <summary>Default 35.</summary>
    public double Damping { get; set; } = 35;

    /// <summary>The distance from the target at which the spring is at rest. Default 0.0005.</summary>
    public double PositionTolerance { get; set; } = 0.0005;

    /// <summary>The velocity at which the spring is at rest. Default 0.002.</summary>
    public double VelocityTolerance { get; set; } = 0.002;

    /// <summary>The spring stops here whatever it is doing. Default 1200 ms.</summary>
    public TimeSpan MaximumDuration { get; set; } = TimeSpan.FromMilliseconds(1200);
}

/// <summary>
/// Live page transitions (<c>ModRouterOptions.Transitions</c>): the old and the new page are both on screen and move
/// together, can be interrupted, and can be swiped back. Read at each navigation, so a change applies to the next one.
/// Not to be combined with <see cref="ViewTransitionOptions"/>.
/// </summary>
public sealed class NavigationTransitionOptions
{
    /// <summary>
    /// Off by default. When on, every unnamed outlet puts its page inside a wrapper element (<c>.mr-transition-host</c>).
    /// Decided when an outlet is first rendered.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>The preset of a route and outlet that name none. Default <see cref="NavigationTransitionNames.IOS"/>.</summary>
    public string Name { get; set; } = NavigationTransitionNames.IOS;

    /// <summary>
    /// The preset when the history entry is replaced. Default <see cref="NavigationTransitionNames.None"/>; null treats a
    /// replacement like any other navigation.
    /// </summary>
    public string? ReplaceName { get; set; } = NavigationTransitionNames.None;

    /// <summary>Curve (the default) or spring.</summary>
    public NavigationAnimationEngine Engine { get; set; } = NavigationAnimationEngine.Curve;

    /// <summary>Null (the default) takes <c>--mr-motion-navigation</c> from CSS, 450 ms.</summary>
    public TimeSpan? Duration { get; set; }

    /// <summary>A CSS easing; null (the default) takes <c>--mr-ease-swipe</c> from CSS.</summary>
    public string? Easing { get; set; }

    /// <summary>How far the page underneath moves, from 0 to 1 of the width. Null takes <c>--mr-navigation-parallax</c>, 30%.</summary>
    public double? Parallax { get; set; }

    /// <summary>How dark the page underneath gets, from 0 to 1. Null takes <c>--mr-navigation-dimming</c>, 0.15.</summary>
    public double? BackgroundDimming { get; set; }

    /// <summary>
    /// Animate a change of route values alone (<c>/items/1</c> to <c>/items/2</c>) with a new component instance. Off by
    /// default: such a change keeps the instance, as the route's reuse policy says.
    /// </summary>
    public bool AnimateParameterChanges { get; set; }

    /// <summary>Let the visitor swipe back to the page they came from. Off by default.</summary>
    public bool EnableSwipeBack { get; set; }

    /// <summary>
    /// With swipe-back on, how many earlier pages an outlet keeps mounted (hidden) so one can be shown under the finger.
    /// A swipe is offered only to such a page. Default 3.
    /// </summary>
    public int RetainedPages { get; set; } = 3;

    /// <summary>Switch at once for a visitor who prefers reduced motion. On by default.</summary>
    public bool RespectReducedMotion { get; set; } = true;

    /// <summary>With reduced motion, use a short fade instead of switching at once. Off by default.</summary>
    public bool ReducedMotionFade { get; set; }

    /// <summary>Report the gesture and spring values on every frame in the <c>mr:transition</c> DOM event. Off by default.</summary>
    public bool Debug { get; set; }

    /// <summary>The swipe-back gesture.</summary>
    public SwipeGestureOptions Swipe { get; } = new();

    /// <summary>The spring of released swipes and of <see cref="NavigationAnimationEngine.Spring"/>.</summary>
    public SpringAnimationOptions Spring { get; } = new();

    internal void Validate()
    {
        Require(!string.IsNullOrWhiteSpace(Name), "Name cannot be blank; use \"none\" to switch at once.");
        Require(ReplaceName is null || !string.IsNullOrWhiteSpace(ReplaceName), "ReplaceName cannot be blank.");
        Require(Enum.IsDefined(Engine), "Engine is not a known engine.");
        Require(Duration is null || Duration >= TimeSpan.Zero, "Duration cannot be negative.");
        Require(Parallax is null or (>= 0 and <= 1), "Parallax must be between 0 and 1.");
        Require(BackgroundDimming is null or (>= 0 and <= 1), "BackgroundDimming must be between 0 and 1.");
        Require(RetainedPages >= 0, "RetainedPages cannot be negative.");
        Require(Swipe.EdgeActivationWidth > 0, "Swipe.EdgeActivationWidth must be positive.");
        Require(Swipe.GestureSlop >= 0, "Swipe.GestureSlop cannot be negative.");
        Require(Swipe.HorizontalDominanceRatio > 0, "Swipe.HorizontalDominanceRatio must be positive.");
        Require(Swipe.CompletionThreshold is > 0 and <= 1, "Swipe.CompletionThreshold must be above 0 and at most 1.");
        Require(Swipe.ProjectionTimeMs >= 0, "Swipe.ProjectionTimeMs cannot be negative.");
        Require(Swipe.MinimumFlickDistance >= 0, "Swipe.MinimumFlickDistance cannot be negative.");
        Require(Swipe.CommitTimeout > TimeSpan.Zero, "Swipe.CommitTimeout must be positive.");
        Require(Spring.Mass > 0, "Spring.Mass must be positive.");
        Require(Spring.Stiffness > 0, "Spring.Stiffness must be positive.");
        Require(Spring.Damping > 0, "Spring.Damping must be positive.");
        Require(Spring.PositionTolerance > 0 && Spring.VelocityTolerance > 0, "Spring tolerances must be positive.");
        Require(Spring.MaximumDuration > TimeSpan.Zero, "Spring.MaximumDuration must be positive.");

        static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new ArgumentException("ModRouterOptions.Transitions." + message);
            }
        }
    }
}
