namespace ModRouter.CrmMobile.Ui;

/// <summary>How figures are written on a narrow screen.</summary>
public static class Format
{
    /// <summary>$482K, $1.2M.</summary>
    public static string Money(decimal value) => value >= 1_000_000 ? $"${value / 1_000_000:0.##}M" : $"${value / 1_000:0}K";
}
