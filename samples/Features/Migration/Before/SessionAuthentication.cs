using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using ModRouter.Samples.Shared;

namespace ModRouter.Samples.Migration.Before;

/// <summary>Tells Blazor who the sample session says is signed in, so <c>[Authorize]</c> has something to ask.</summary>
public sealed class SessionAuthentication(SampleSession session) : AuthenticationStateProvider
{
    string[] _roles = [];

    /// <inheritdoc />
    public override Task<AuthenticationState> GetAuthenticationStateAsync() => Task.FromResult(Current());

    AuthenticationState Current()
    {
        var identity = session.UserName is { } name
            ? new ClaimsIdentity([new Claim(ClaimTypes.Name, name), .. _roles.Select(role => new Claim(ClaimTypes.Role, role))], "sample")
            : new ClaimsIdentity();

        return new AuthenticationState(new ClaimsPrincipal(identity));
    }

    /// <summary>Signs in under this name with these roles, without asking for a password.</summary>
    public void SignIn(string name, params string[] roles)
    {
        _roles = roles;
        session.SignIn(name);
        NotifyAuthenticationStateChanged(Task.FromResult(Current()));
    }

    /// <summary>Signs out.</summary>
    public void SignOut()
    {
        _roles = [];
        session.SignOut();
        NotifyAuthenticationStateChanged(Task.FromResult(Current()));
    }
}
