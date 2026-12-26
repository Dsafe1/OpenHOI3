namespace OpenHOI3.UiCheck;

/// <summary>
/// A typeface as the check measures with it (<c>docs/uicheck.md</c>, section 4): each character's advance and each pair's
/// kerning as shares of the size, and a line's height over the size.
/// </summary>
internal interface IUiCheckFace
{
	/// <summary>What it is, for the report: the file it was read from, and how it was chosen.</summary>
	string Name { get; }

	double Advance(char character);

	double Pair(char first, char second);

	double LineHeight { get; }
}
