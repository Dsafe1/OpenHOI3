using System.Collections.Generic;

namespace OpenHOI3.Content.MapEdit;

/// <summary>What a change touched, for what shows it to draw again.</summary>
/// <param name="Provinces">Whose figures it may have changed.</param>
/// <param name="Picture">The picture painted on, or null.</param>
/// <param name="Pixels">The places painted, <c>y * width + x</c>.</param>
/// <param name="Colour">The palette number whose terrain or look changed, which every pixel of it shows; null for none.</param>
/// <param name="Shapes">Whether the places painted changed hands: whose province they are.</param>
public sealed record CMapTouched(IReadOnlySet<int> Provinces, EMapPicture? Picture, IReadOnlyList<int> Pixels, byte? Colour, bool Shapes = false);
