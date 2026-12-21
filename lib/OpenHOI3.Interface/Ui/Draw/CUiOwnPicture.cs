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

	/// <summary>The node whose own picture a name is; null for any other picture's.</summary>
	public static int? NodeOf(string name) =>
		name.StartsWith(Mark, StringComparison.Ordinal) && int.TryParse(name.AsSpan(Mark.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int node)
			? node : null;
}
