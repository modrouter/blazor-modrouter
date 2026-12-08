using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using ModRouter.Samples.Shared;

namespace ModRouter.Samples.StaticSsr;

/// <summary>The sample's fake sign-in, read from a cookie that <c>/sign-in-as</c> sets and <c>/sign-out</c> removes.</summary>
public sealed class CookieSession(IHttpContextAccessor accessor, IDataProtectionProvider protection) : SampleSession
{
    /// <summary>The cookie that holds the name.</summary>
    public const string CookieName = "sample-user";

    /// <summary>Encrypts and signs the cookie with the app's own keys, so nobody can write one by hand.</summary>
    public static IDataProtector Protector(IDataProtectionProvider provider) => provider.CreateProtector("ModRouter.Samples.StaticSsr.SignIn");

    /// <inheritdoc />
    public override string? UserName
    {
        get
        {
            if (accessor.HttpContext?.Request.Cookies[CookieName] is not { Length: > 0 } value)
            {
                return null;
            }

            try
            {
                return Protector(protection).Unprotect(value);
            }
            catch (CryptographicException)
            {
                // Not written by this app, or written with keys it no longer has.
                return null;
            }
        }
    }

    /// <inheritdoc />
    public override void SignIn(string name) => throw new NotSupportedException("A rendering page cannot set the cookie: link to /sign-in-as.");

    /// <inheritdoc />
    public override void SignOut() => throw new NotSupportedException("A rendering page cannot remove the cookie: link to /sign-out.");
}
