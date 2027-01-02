using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// A format after a binding's bar (<c>docs/mechanics/uilanguage.md</c>, section 13.3): <c>|signed</c>, <c>|percent</c>,
/// or <c>|ramp:threat</c>, which takes the name of a theme's ramp. Formats never read the game.
/// </summary>
public sealed record CUiFormat(string Name) : CUiEntry(Name)
{
	/// <summary>Whether it is written with a name after a colon: <c>ramp:threat</c>.</summary>
	public bool TakesName { get; init; }
}
