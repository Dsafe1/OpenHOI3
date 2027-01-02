using System;
using System.Globalization;

namespace OpenHOI3.Interface.Ui.Draw;

/// <summary>
/// The picture a screen gave an element, drawn by a layer of its style (<c>source = own</c>,
/// <c>docs/mechanics/uilanguage.md</c>, section 9.2): named by its node, for whoever answers with the picture itself - an
/// event's photograph covering its frame, words and shades of the declaration's over it.
/// </summary>
public static class CUiOwnPicture
{
	private const string Mark = "own:";

	public static string Name(int node) => Mark + node.ToString(CultureInfo.InvariantCulture);

	private const string FlagMark = "flag:";

	/// <summary>
	/// The flag of the country an element shows, by the element's name (<c>flag_of</c>, section 10.2) and the window that asks,
	/// whose own element of the name is meant before another's.
	/// </summary>
	public static string Flag(string element, string window = "") => FlagMark + (window.Length > 0 ? window + "/" : "") + element;

	/// <summary>The element whose country's flag a name is, and the window that asks; null for any other picture's.</summary>
	public static (string Element, string Window)? FlagOf(string name)
	{
		if (!name.StartsWith(FlagMark, StringComparison.Ordinal))
		{
			return null;
		}
		string rest = name[FlagMark.Length..];
		int slash = rest.IndexOf('/');
		return slash < 0 ? (rest, "") : (rest[(slash + 1)..], rest[..slash]);
	}

	/// <summary>The node whose own picture a name is; null for any other picture's.</summary>
	public static int? NodeOf(string name) =>
		name.StartsWith(Mark, StringComparison.Ordinal) && int.TryParse(name.AsSpan(Mark.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int node)
			? node : null;
}
