using ModRouter.Samples.Shared;

namespace ModRouter.Samples.StaticSsr;

/// <summary>The sample's fake sign-in, read from a cookie that <c>/sign-in-as</c> sets.</summary>
public sealed class CookieSession(IHttpContextAccessor accessor) : SampleSession
{
    /// <summary>The cookie that holds the name.</summary>
    public const string CookieName = "sample-user";

    /// <inheritdoc />
    public override string? UserName => accessor.HttpContext?.Request.Cookies[CookieName] is { Length: > 0 } name ? name : null;

    /// <inheritdoc />
    public override void SignIn(string name) => throw new NotSupportedException("A rendering page cannot set the cookie: link to /sign-in-as.");

    /// <inheritdoc />
    public override void SignOut() => throw new NotSupportedException("This sample has no sign-out.");
}
