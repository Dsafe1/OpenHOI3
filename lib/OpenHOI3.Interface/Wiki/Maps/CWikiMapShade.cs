namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// What colour a province, a path or an arrow takes: a role's shade, which the renderer chooses
/// (<c>CWikiMapPainter.Colour</c>), or a colour of the page's own. Two shades are the same where both are the same role's,
/// or both the same colour.
/// </summary>
public readonly record struct CWikiMapShade(EWikiMapRole Role, byte R, byte G, byte B, bool Own)
{
	public static CWikiMapShade Of(EWikiMapRole role) => new(role, 0, 0, 0, false);

	public static CWikiMapShade Colour(byte r, byte g, byte b) => new(EWikiMapRole.Other, r, g, b, true);

	/// <summary>The sea's role and no colour of its own: no line is drawn between two of it.</summary>
	public bool IsSea => !Own && Role == EWikiMapRole.Sea;
}
