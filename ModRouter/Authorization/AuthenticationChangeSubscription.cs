using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace ModRouter.Authorization;

/// <summary>
/// The coordinator's window onto <c>AuthenticationStateProvider.AuthenticationStateChanged</c>, kept here so that
/// <c>Navigation/</c> never names the authorization package: an application without a provider gets no subscription
/// and pays nothing.
/// </summary>
internal static class AuthenticationChangeSubscription
{
    /// <summary>
    /// Claims that say when a token was issued rather than who it is for. A token refresh changes them, so they are left
    /// out of the identity; any other claim that differs counts as another principal.
    /// </summary>
    static readonly HashSet<string> TokenClaims = new(StringComparer.Ordinal) { "exp", "iat", "nbf", "auth_time", "nonce", "jti", "at_hash", "c_hash", "uti", "aio", "rh" };

    /// <summary>
    /// What identifies the current principal of the registered provider (null text when it cannot be read); null when no
    /// <see cref="AuthenticationStateProvider"/> is registered. Kept in memory only, never logged.
    /// </summary>
    public static Task<string?>? ReadIdentity(IServiceProvider services)
    {
        if (services.GetService<AuthenticationStateProvider>() is not { } provider)
        {
            return null;
        }

        try
        {
            return IdentifyAsync(provider.GetAuthenticationStateAsync());
        }
        catch (Exception)
        {
            return Task.FromResult<string?>(null);
        }
    }

    static async Task<string?> IdentifyAsync(Task<AuthenticationState> state)
    {
        try
        {
            var user = (await state).User;
            var text = new StringBuilder();

            foreach (var identity in user.Identities)
            {
                Append(identity.AuthenticationType ?? string.Empty);
                Append(identity.IsAuthenticated ? "1" : "0");

                foreach (var claim in identity.Claims.Where(c => !TokenClaims.Contains(c.Type)).OrderBy(c => c.Type, StringComparer.Ordinal).ThenBy(c => c.Value, StringComparer.Ordinal))
                {
                    Append(claim.Type);
                    Append(claim.Value);
                }

                text.Append(';');
            }

            return text.ToString();

            // Length-prefixed, so that no claim value can pose as the next claim.
            void Append(string value) => text.Append(value.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(value);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Subscribes <paramref name="onChanged"/> to the registered provider's event; null when no
    /// <see cref="AuthenticationStateProvider"/> is registered. Dispose the result to unsubscribe.
    /// </summary>
    public static IDisposable? Subscribe(IServiceProvider services, Action<Task<string?>> onChanged)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(onChanged);

        if (services.GetService<AuthenticationStateProvider>() is not { } provider)
        {
            return null;
        }

        return new Subscription(provider, onChanged);
    }

    sealed class Subscription : IDisposable
    {
        readonly AuthenticationStateProvider _provider;
        readonly Action<Task<string?>> _onChanged;
        readonly AuthenticationStateChangedHandler _handler;
        bool _disposed;

        public Subscription(AuthenticationStateProvider provider, Action<Task<string?>> onChanged)
        {
            _provider = provider;
            _onChanged = onChanged;
            _handler = OnChanged;
            provider.AuthenticationStateChanged += _handler;
        }

        void OnChanged(Task<AuthenticationState> task)
        {
            if (!_disposed)
            {
                _onChanged(IdentifyAsync(task));
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _provider.AuthenticationStateChanged -= _handler;
        }
    }
}
