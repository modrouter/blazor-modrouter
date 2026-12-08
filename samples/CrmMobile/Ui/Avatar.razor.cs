using Microsoft.AspNetCore.Components;

namespace ModRouter.CrmMobile.Ui;

/// <summary>Initials on a color that follows from the name: a circle for a person, a rounded square for a company.</summary>
public partial class Avatar
{
    /// <summary>Whose initials.</summary>
    [Parameter, EditorRequired]
    public string Name { get; set; } = string.Empty;

    /// <summary>True for a company.</summary>
    [Parameter]
    public bool Square { get; set; }

    /// <summary>"large" or empty.</summary>
    [Parameter]
    public string Size { get; set; } = string.Empty;

    string Initials => string.Concat(Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(word => word[0]));

    int Hue => Name.Sum(c => c) * 37 % 360;
}
