namespace Viewer3D.Crystal;

/// <summary>
/// Categorical colors. <see cref="Color"/>: ten, for <see cref="AtomColorScheme.Site"/>, repeated past the tenth site.
/// <see cref="ExtendedColor"/>: fifty, for <see cref="AtomColorScheme.ElementOrder"/>, repeated past the fiftieth.
/// </summary>
internal static class SitePalette
{
    static readonly Rgba[] Colors =
    [
        new(31, 119, 180), new(255, 127, 14), new(44, 160, 44), new(214, 39, 40), new(148, 103, 189),
        new(140, 86, 75), new(227, 119, 194), new(127, 127, 127), new(188, 189, 34), new(23, 190, 207),
    ];

    static readonly Rgba White = new(255, 255, 255);
    static readonly Rgba Black = new(0, 0, 0);

    // The ten colors, then the ten mixed with white at 0.40, with black at 0.35, with white at 0.65 and with black at
    // 0.55: fifty distinct colors, the first ten the same as the site palette. Past the fiftieth, they repeat.
    static readonly Rgba[] Extended =
    [
        .. Colors,
        .. Colors.Select(c => Rgba.Lerp(c, White, 0.40f)),
        .. Colors.Select(c => Rgba.Lerp(c, Black, 0.35f)),
        .. Colors.Select(c => Rgba.Lerp(c, White, 0.65f)),
        .. Colors.Select(c => Rgba.Lerp(c, Black, 0.55f)),
    ];

    /// <summary>The number of distinct colors of <see cref="ExtendedColor"/>.</summary>
    public static int ExtendedCount => Extended.Length;

    public static Rgba Color(int order) => Colors[((order % Colors.Length) + Colors.Length) % Colors.Length];

    public static Rgba ExtendedColor(int order) => Extended[((order % Extended.Length) + Extended.Length) % Extended.Length];
}
