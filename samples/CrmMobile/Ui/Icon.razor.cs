using Microsoft.AspNetCore.Components;

namespace ModRouter.CrmMobile.Ui;

/// <summary>The app's own icons, drawn for this sample. They take the color of the text around them.</summary>
public partial class Icon
{
    const string Stroke = "fill='none' stroke='currentColor' stroke-linecap='round' stroke-linejoin='round'";

    static readonly Dictionary<string, string> Paths = new()
    {
        ["home"] = "<path d='M12 2.8 3 10.2V20a1 1 0 0 0 1 1h5v-6h6v6h5a1 1 0 0 0 1-1v-9.8z'/>",
        ["accounts"] = "<path fill-rule='evenodd' d='M5 3h9a1 1 0 0 1 1 1v5h4a1 1 0 0 1 1 1v11h-6v-4h-4v4H4V4a1 1 0 0 1 1-1zm2 4v2h2V7zm0 4v2h2v-2zm4-4v2h2V7zm0 4v2h2v-2zm6 1v2h1v-2zm0 4v2h1v-2z'/>",
        ["contacts"] = "<circle cx='9' cy='8' r='4'/><path d='M1.5 20c0-4 3.4-6.5 7.5-6.5s7.5 2.5 7.5 6.5v1h-15z'/><circle cx='17' cy='9' r='3'/><path d='M17 13.5c3.3 0 5.5 2 5.5 5.5v1h-4.3c0-2.8-1-5-2.9-6.2.5-.2 1.1-.3 1.7-.3z'/>",
        ["settings"] = "<path fill-rule='evenodd' d='M10.3 2h3.4l.5 2.6 1.7.7 2.2-1.5 2.4 2.4-1.5 2.2.7 1.7 2.6.5V14l-2.6.5-.7 1.7 1.5 2.2-2.4 2.4-2.2-1.5-1.7.7-.5 2.6h-3.4l-.5-2.6-1.7-.7-2.2 1.5-2.4-2.4 1.5-2.2-.7-1.7L1.7 14v-3.4l2.6-.5.7-1.7-1.5-2.2 2.4-2.4 2.2 1.5 1.7-.7zM12 8.5a3.8 3.8 0 1 0 0 7.6 3.8 3.8 0 0 0 0-7.6z'/>",
        ["chevron-left"] = $"<path d='M15 4 7 12l8 8' stroke-width='2.6' {Stroke}/>",
        ["chevron-right"] = $"<path d='m9 5 7 7-7 7' stroke-width='2.8' {Stroke}/>",
        ["check"] = $"<path d='m4 12.5 5 5L20 6.5' stroke-width='2.6' {Stroke}/>",
        ["search"] = $"<circle cx='10.5' cy='10.5' r='6.5' stroke-width='2.2' {Stroke}/><path d='m15.5 15.5 5 5' stroke-width='2.2' {Stroke}/>",
        ["refresh"] = $"<path d='M19.5 12a7.5 7.5 0 1 1-2.3-5.4M18 2.5v4.8h-4.8' stroke-width='2' {Stroke}/>",
        ["sort"] = $"<path d='M7 4v16m0 0-4-4m4 4 4-4M17 20V4m0 0-4 4m4-4 4 4' stroke-width='2' {Stroke}/>",
        ["phone"] = "<path d='M6.6 2.8 9.8 8 7.6 10.2c1.3 2.7 3.5 4.9 6.2 6.2l2.2-2.2 5.2 3.2-1 3.2c-.3.8-1 1.3-1.9 1.2C9.8 21 3 14.2 2.2 5.7c-.1-.9.4-1.6 1.2-1.9z'/>",
        ["mail"] = "<path d='M3 5h18a1 1 0 0 1 1 1v.4l-10 6.2L2 6.4V6a1 1 0 0 1 1-1zm-1 3.8 10 6.2 10-6.2V18a1 1 0 0 1-1 1H3a1 1 0 0 1-1-1z'/>",
        ["status"] = "<path d='M0 10h3v4H0zm5-3h3v7H5zm5-3h3v10h-3zm5-4h3v14h-3z'/><path d='M31 13.5 22.5 4.7a12.5 12.5 0 0 1 17 0z'/><rect x='42.5' y='1' width='20' height='12' rx='3.5' fill='none' stroke='currentColor' opacity='.45'/><rect x='44.5' y='3' width='16' height='8' rx='2'/>",
    };

    /// <summary>Which icon.</summary>
    [Parameter, EditorRequired]
    public string Name { get; set; } = string.Empty;
}
