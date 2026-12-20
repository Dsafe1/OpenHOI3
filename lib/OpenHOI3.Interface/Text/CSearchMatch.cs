using System.Globalization;

namespace OpenHOI3.Interface.Text;

/// <summary>
/// How a search of ours finds what was typed in a text - ours, the original having no search: anywhere in it, with no
/// regard to capitals or accents, so that "muller" finds Müller. The leader window's search and the Strategic Effects
/// window's look by it.
/// </summary>
public static class CSearchMatch
{
	/// <summary>Whether the text is found anywhere within the other, capitals and accents aside.</summary>
	public static bool Holds(string within, string text)
	{
		return CultureInfo.InvariantCulture.CompareInfo.IndexOf(within, text,
			CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
	}
}
