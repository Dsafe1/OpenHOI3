namespace OpenHOI3.Ui;

/// <summary>
/// What a window drawn once was drawn under: the theme with those it stands on, the density, whether anything moves, and the canvas with
/// its pixels. Under another it is another drawing - other materials and pictures, letters of another size.
/// </summary>
public sealed record CUiUnseenUnder(string Themes, string Density, bool Still, int Width, int Height, double Scale);
