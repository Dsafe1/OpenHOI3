using System;

namespace OpenHOI3.Content.Ui.Schema;

/// <summary>
/// The one other spelling the files' keys are read in: <c>color</c> wherever <c>colour</c> is
/// (<c>docs/mechanics/uilanguage.md</c>, section 7) - in a key, as <c>colors</c>, and as a token's group.
/// </summary>
public static class CUiSpelling
{
	/// <summary>A key as the registry writes it: written small, <c>color</c> made <c>colour</c>.</summary>
	public static string Key(string key)
	{
		string small = key.ToLowerInvariant();
		return small.Contains("color", StringComparison.Ordinal) && !small.Contains("colour", StringComparison.Ordinal)
			? small.Replace("color", "colour", StringComparison.Ordinal)
			: small;
	}
}
