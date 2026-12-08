using ModRouter.Components;
using ModRouter.Crm.Data;

namespace ModRouter.CrmMobile.Screens;

/// <summary>The people, by last name, as the phone's own Contacts lists them.</summary>
public partial class ContactsScreen : IKeepAliveRoute
{
    string _text = string.Empty;

    IEnumerable<IGrouping<char, Contact>> Groups => CrmData.Contacts
        .Where(c => $"{c.Name} {CrmData.Account(c.AccountId)?.Name}".Contains(_text.Trim(), StringComparison.OrdinalIgnoreCase))
        .OrderBy(c => Last(c.Name))
        .GroupBy(c => Last(c.Name)[0]);

    /// <inheritdoc />
    public ValueTask OnActivatedAsync() => new(InvokeAsync(StateHasChanged));

    /// <inheritdoc />
    public ValueTask OnDeactivatedAsync() => ValueTask.CompletedTask;

    static string Last(string name) => name[(name.LastIndexOf(' ') + 1)..];

    static string First(string name) => name[..Math.Max(0, name.LastIndexOf(' '))];
}
