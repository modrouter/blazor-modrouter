using Microsoft.AspNetCore.Components;
using ModRouter.Crm.Data;

namespace ModRouter.CrmMobile.Screens;

/// <summary>One person.</summary>
public partial class ContactScreen
{
    /// <summary>The {id} of the address.</summary>
    [Parameter]
    public int Id { get; set; }

    Contact? Contact => CrmData.Contact(Id);
}
