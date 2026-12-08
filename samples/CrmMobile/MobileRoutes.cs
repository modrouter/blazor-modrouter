using ModRouter.Core.Definitions;
using ModRouter.Crm.Crm.Routing;
using ModRouter.Crm.Data;
using ModRouter.CrmMobile.Screens;

namespace ModRouter.CrmMobile;

/// <summary>
/// The screens of the app. They sit side by side rather than nested, so the one outlet of the layout pushes and pops every
/// one of them. The sheets name the transition registered in wwwroot/app.js.
/// </summary>
public static class MobileRoutes
{
    /// <summary>Declares the routes.</summary>
    public static void Declare(RouteMap routes) => routes
        .Route("/", typeof(HomeScreen), name: "home", title: "Home").Loader<DashboardLoader>()
        .Route("/accounts", typeof(AccountsScreen), name: "accounts", title: "Accounts")
        .Route("/accounts/{id:int}", typeof(AccountScreen), p => int.TryParse($"{p["id"]}", out var id) && CrmData.Account(id) is { } account ? account.Name : "Account", name: "account", children: account => account
            // The segmented control: three child routes in an outlet of their own.
            .Index(typeof(AccountOverview), name: "account-overview")
            .Route("contacts", typeof(AccountContacts), name: "account-contacts", title: "Contacts")
            .Route("activity", typeof(AccountActivity), name: "account-activity", title: "Activity").Loader<ActivityLoader>())
            .Loader<AccountLoader>()
            .CacheFor(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30))
        .Route("/accounts/{id:int}/edit", typeof(AccountEditSheet), name: "account-edit", title: "Edit Account")
            .Transition("sheet")
            .LeaveGuard<UnsavedChangesGuard>()
        .Route("/contacts", typeof(ContactsScreen), name: "contacts", title: "Contacts")
        .Route("/contacts/{id:int}", typeof(ContactScreen), p => int.TryParse($"{p["id"]}", out var id) && CrmData.Contact(id) is { } contact ? contact.Name : "Contact", name: "contact")
        .Route("/settings", typeof(SettingsScreen), name: "settings", title: "Settings").Guard<SignedInGuard>()
        .Route("/settings/billing", typeof(BillingScreen), name: "settings-billing", title: "Billing").Guard<SignedInGuard>().Guard<AdminOnlyGuard>()
        .Route("/sign-in", typeof(SignInSheet), name: "sign-in", title: "Sign In").Transition("sheet");
}
