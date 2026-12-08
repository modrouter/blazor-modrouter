using Microsoft.AspNetCore.Components;
using ModRouter.Components;
using ModRouter.Crm.Data;
using ModRouter.Navigation;

namespace ModRouter.CrmMobile.Screens;

/// <summary>The account list. The search, the stage and the sort are in the query string, replaced as they change.</summary>
public partial class AccountsScreen : IKeepAliveRoute
{
    string _text = string.Empty;
    string? _sent;

    /// <summary>The search text.</summary>
    [Parameter, SupplyParameterFromQuery(Name = "q")]
    public string? Q { get; set; }

    /// <summary>A stage name to filter by.</summary>
    [Parameter, SupplyParameterFromQuery(Name = "stage")]
    public string? Stage { get; set; }

    /// <summary>"revenue" sorts by revenue; anything else by name.</summary>
    [Parameter, SupplyParameterFromQuery(Name = "sort")]
    public string? Sort { get; set; }

    [Inject]
    INavigationService Navigation { get; set; } = default!;

    bool ByRevenue => Sort == "revenue";

    IReadOnlyList<Account> Rows
    {
        get
        {
            var rows = CrmData.Accounts.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(_text))
            {
                rows = rows.Where(a => $"{a.Name} {a.Industry} {a.Owner}".Contains(_text.Trim(), StringComparison.OrdinalIgnoreCase));
            }

            if (Enum.TryParse<Stage>(Stage, true, out var stage))
            {
                rows = rows.Where(a => a.Stage == stage);
            }

            return (ByRevenue ? rows.OrderByDescending(a => a.Revenue) : rows.OrderBy(a => a.Name)).ToList();
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        // The field owns what is typed; the address wins only when it changed some other way.
        if (Q != _sent)
        {
            _text = Q ?? string.Empty;
            _sent = Q;
        }
    }

    /// <inheritdoc />
    public ValueTask OnActivatedAsync() => new(InvokeAsync(StateHasChanged));

    /// <inheritdoc />
    public ValueTask OnDeactivatedAsync() => ValueTask.CompletedTask;

    string Pressed(string? stage) => string.Equals(Stage, stage, StringComparison.OrdinalIgnoreCase) ? "true" : "false";

    void Search(ChangeEventArgs e)
    {
        _text = e.Value?.ToString() ?? string.Empty;
        _sent = string.IsNullOrWhiteSpace(_text) ? null : _text.Trim();
        Go(_sent, Stage, Sort);
    }

    void Filter(string? stage) => Go(Q, stage, Sort);

    void ToggleSort() => Go(Q, Stage, ByRevenue ? null : "revenue");

    // A filter is not a new place: no history entry, and the focus stays in the search field.
    void Go(string? q, string? stage, string? sort)
    {
        var url = Navigation.GetRouteUrl("accounts", query: new Dictionary<string, object?> { ["q"] = q, ["stage"] = stage, ["sort"] = sort });
        var basePath = new Uri(Navigation.BaseUri).AbsolutePath;

        Navigation.NavigateTo(url[basePath.Length..], new ModNavigationOptions { ReplaceHistory = true, Focus = false, Scroll = false, Announce = false });
    }
}
