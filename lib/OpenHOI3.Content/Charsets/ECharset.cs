namespace OpenHOI3.Content.Charsets;

/// <summary>
/// The character set a game's own text is written in, as its interface files declare it
/// (<see cref="CCharset"/>; <c>docs/mechanics/interface.md</c>, section 6). The game holds a text as its bytes
/// whichever it is; it is what the drawing reads them by.
/// </summary>
public enum ECharset
{
	/// <summary>Windows-1252, a byte a character: the original's, and every game's that declares nothing else.</summary>
	Western,

	/// <summary>Simplified Chinese: GBK, most characters two bytes, among single bytes of ASCII and the game's own escapes.</summary>
	ChineseSimplified,
}
