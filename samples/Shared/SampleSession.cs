namespace ModRouter.Samples.Shared;

/// <summary>
/// A stand-in for real authentication, so a guard has something to ask. It is registered as a scoped service and lasts as
/// long as the page: a reload signs you out. A real app would use ASP.NET Core authentication.
/// </summary>
public class SampleSession
{
    string? _userName;

    /// <summary>The signed-in name, or null.</summary>
    public virtual string? UserName => _userName;

    /// <summary>True when somebody is signed in.</summary>
    public bool IsSignedIn => UserName is not null;

    /// <summary>Signs in under this name, without asking for a password.</summary>
    public virtual void SignIn(string name) => _userName = name;

    /// <summary>Signs out.</summary>
    public virtual void SignOut() => _userName = null;
}
