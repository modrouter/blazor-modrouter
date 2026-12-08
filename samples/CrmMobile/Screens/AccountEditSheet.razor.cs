using Microsoft.AspNetCore.Components;
using ModRouter.Crm.Data;
using ModRouter.CrmMobile.Shell;
using ModRouter.Navigation;

namespace ModRouter.CrmMobile.Screens;

/// <summary>The edit sheet. UnsavedChangesGuard, on its route, asks before unsaved text is lost.</summary>
public partial class AccountEditSheet
{
    /// <summary>The account being edited.</summary>
    [Parameter]
    public int Id { get; set; }

    [Inject]
    EditDraft Draft { get; set; } = default!;

    [Inject]
    AppStack Stack { get; set; } = default!;

    [Inject]
    INavigationService Navigation { get; set; } = default!;

    Account? Account => CrmData.Account(Id);

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        if (Account is { } account)
        {
            Draft.Discard();
            Draft.Begin(account.Id, account.Name);
        }
    }

    void Save()
    {
        CrmData.Rename(Id, Draft.Name.Trim());
        Draft.Save();

        // The screen below was loaded with the old name: its loader has to run again.
        Navigation.ClearLoaderCache();
        Stack.Back();
    }
}
