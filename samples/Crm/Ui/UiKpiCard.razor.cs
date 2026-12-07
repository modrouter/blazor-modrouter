using Microsoft.AspNetCore.Components;

namespace ModRouter.Crm.Ui;

/// <summary>One number on a dashboard: an icon, the figure (the content) and what it counts. Place cards in a list.</summary>
public partial class UiKpiCard
{
    /// <summary>What the figure counts.</summary>
    [Parameter]
    public string Label { get; set; } = string.Empty;

    /// <summary>An icon name from <see cref="Icons.Outlined"/>.</summary>
    [Parameter]
    public string? Icon { get; set; }

    /// <summary>How much the card stands out.</summary>
    [Parameter]
    public KpiState State { get; set; }

    /// <summary>The figure: text, or a loading and an error view while it is on its way.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    static string Chip(KpiState state) => state switch
    {
        KpiState.Highlight => "bg-brandBackground/10 text-brandForeground",
        KpiState.Positive => "bg-statusSuccessBackground2 text-statusSuccessForeground",
        _ => "bg-background3 text-foreground2",
    };
}
