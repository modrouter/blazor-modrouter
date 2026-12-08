using Microsoft.JSInterop;
using ModRouter.Crm.Data;
using ModRouter.Navigation;

namespace ModRouter.CrmMobile.Shell;

/// <summary>The tabs along the bottom of the screen.</summary>
public enum AppTab
{
    /// <summary>The dashboard.</summary>
    Home,

    /// <summary>The account list.</summary>
    Accounts,

    /// <summary>The people.</summary>
    Contacts,

    /// <summary>Who is signed in, and the demo switches.</summary>
    Settings,
}

/// <summary>One screen of a tab's stack. The key says which screen it is, the url how it looked last.</summary>
public sealed record StackScreen(string Key, string Url, string Title);

/// <summary>
/// An iPhone app keeps a stack of screens for each tab; a browser keeps one list of history entries. This holds the stacks
/// and decides, for Back and for a tap on a tab, which of the two to move. Switching tabs replaces the history entry, so the
/// tabs do not pile up in history. Back goes through history only when the entry behind is the screen below in the stack,
/// which is also the only time a swipe back is offered.
/// </summary>
public sealed class AppStack(INavigationService navigation, IJSRuntime js)
{
    readonly IJSInProcessRuntime _js = (IJSInProcessRuntime)js;
    readonly Dictionary<AppTab, List<StackScreen>> _stacks = Enum.GetValues<AppTab>().ToDictionary(tab => tab, tab => new List<StackScreen> { Root(tab) });
    readonly Dictionary<int, (AppTab Tab, string Key)> _history = [];
    long _seen = -1;
    int _index = -1;
    AppTab? _pending;

    /// <summary>The tab that is lit.</summary>
    public AppTab Tab { get; private set; }

    /// <summary>True while a sheet covers the tabs.</summary>
    public bool IsSheet { get; private set; }

    /// <summary>The screen Back would show, or null at the root of a tab.</summary>
    public StackScreen? Below
    {
        get
        {
            var stack = _stacks[Tab];

            return IsSheet ? stack[^1] : stack.Count > 1 ? stack[^2] : null;
        }
    }

    /// <summary>True when the history entry behind this one is <see cref="Below"/>.</summary>
    public bool CanPopHistory => Below is { } below && _history.TryGetValue(_index - 1, out var behind) && behind == (Tab, below.Key);

    /// <summary>Raised when the lit tab changes without a navigation.</summary>
    public event Action? Changed;

    /// <summary>Takes in the committed route. Safe to call any number of times: each navigation counts once.</summary>
    public void Sync()
    {
        if (navigation.Current is not { } state || state.NavigationId == _seen)
        {
            return;
        }

        _seen = state.NavigationId;

        var path = state.Path.Trim('/');
        var index = HistoryIndex();
        var pushed = _index >= 0 && index > _index;

        if (index < _index && _history.TryGetValue(index, out var entry))
        {
            Tab = entry.Tab;
        }
        else if (_pending is { } chosen)
        {
            Tab = chosen;
        }
        else if (_index < 0)
        {
            Tab = TabOf(path);
        }

        _pending = null;
        _index = index;
        IsSheet = path == "sign-in" || path.EndsWith("/edit", StringComparison.Ordinal);

        var stack = _stacks[Tab];
        var key = KeyOf(path);

        if (IsSheet)
        {
            // A sheet lies over the stack and is not part of it. Opened from a link, the edit sheet still needs its account below.
            if (path != "sign-in" && KeyOf(path[..^"/edit".Length]) is var under && stack[^1].Key != under)
            {
                stack.Add(new StackScreen(under, under, TitleOf(under)));
            }
        }
        else
        {
            // A push adds a screen, even one already further down. Back and a replace return to the one that is there.
            var at = pushed
                ? (stack[^1].Key == key ? stack.Count - 1 : -1)
                : stack.FindLastIndex(screen => screen.Key == key);

            if (at >= 0)
            {
                stack.RemoveRange(at, stack.Count - at);
            }

            stack.Add(new StackScreen(key, path + state.Query, TitleOf(key)));
        }

        _history[index] = (Tab, key);
    }

    /// <summary>Shows the screen below, or closes the sheet.</summary>
    public void Back()
    {
        Sync();

        if (Below is not { } below)
        {
            return;
        }

        if (CanPopHistory)
        {
            Run("history.back");
        }
        else
        {
            navigation.NavigateTo(below.Url, new ModNavigationOptions { ReplaceHistory = true, TransitionDirection = NavigationTransitionDirection.Backward });
        }
    }

    /// <summary>
    /// A tap on a tab. Another tab shows its last screen at once; the lit tab goes back to its first screen, or scrolls to
    /// the top when it is there already.
    /// </summary>
    public void SelectTab(AppTab tab)
    {
        Sync();

        var stack = _stacks[tab];

        if (tab == Tab && !IsSheet)
        {
            if (stack.Count > 1)
            {
                navigation.NavigateTo(stack[0].Url, new ModNavigationOptions { ReplaceHistory = true, TransitionDirection = NavigationTransitionDirection.Backward });
            }
            else
            {
                Run("crmMobile.scrollToTop");
            }

            return;
        }

        if (navigation.Current is { } current && current.Path.Trim('/') + current.Query == stack[^1].Url)
        {
            // Both tabs are on the same screen, so there is nowhere to navigate to.
            Tab = tab;
            Changed?.Invoke();

            return;
        }

        _pending = tab;
        navigation.NavigateTo(stack[^1].Url, new ModNavigationOptions { ReplaceHistory = true, Transition = NavigationTransitionNames.None });
    }

    /// <summary>Closes the sign-in sheet without signing in: home, which needs no sign-in.</summary>
    public void CancelSignIn()
    {
        _pending = AppTab.Home;
        navigation.NavigateTo(_stacks[AppTab.Home][^1].Url, new ModNavigationOptions
        {
            ReplaceHistory = true,
            Transition = "sheet",
            TransitionDirection = NavigationTransitionDirection.Backward,
        });
    }

    // Without app.js every entry reads as the first one: the app still navigates, and Back goes down the stack by address.
    int HistoryIndex()
    {
        try
        {
            return _js.Invoke<int>("crmMobile.historyIndex");
        }
        catch (JSException)
        {
            return 0;
        }
    }

    void Run(string function)
    {
        try
        {
            _js.InvokeVoid(function);
        }
        catch (JSException)
        {
            // Nothing moved; the screen on show stays.
        }
    }

    static StackScreen Root(AppTab tab)
    {
        var path = tab == AppTab.Home ? string.Empty : tab.ToString().ToLowerInvariant();

        return new StackScreen(path, path, tab.ToString());
    }

    static AppTab TabOf(string path) => path.Split('/')[0] switch
    {
        "accounts" => AppTab.Accounts,
        "contacts" => AppTab.Contacts,
        "settings" => AppTab.Settings,
        _ => AppTab.Home,
    };

    // The three segments of an account are one screen.
    static string KeyOf(string path)
        => path.Split('/') is ["accounts", var id, "contacts" or "activity"] ? $"accounts/{id}" : path;

    static string TitleOf(string key) => key.Split('/') switch
    {
        [""] => "Home",
        ["accounts"] => "Accounts",
        ["accounts", var id] when int.TryParse(id, out var number) => CrmData.Account(number)?.Name ?? "Account",
        ["contacts"] => "Contacts",
        ["contacts", var id] when int.TryParse(id, out var number) => CrmData.Contact(number)?.Name ?? "Contact",
        ["settings"] => "Settings",
        ["settings", "billing"] => "Billing",
        _ => "Back",
    };
}
