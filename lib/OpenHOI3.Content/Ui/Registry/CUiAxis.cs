using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// An axis of the look (<c>docs/mechanics/uilanguage.md</c>, section 8.3): its top-level block, the context taken where
/// none is chosen, its key in the player's <c>openhoi_settings.txt</c> and the <c>when</c> condition of its name. Theme
/// and density are the two; a third is a row here.
/// </summary>
public sealed record CUiAxis(string Name, string SettingsKey, string DefaultContext) : CUiEntry(Name)
{
	/// <summary>Whether a context of this axis inherits from another by <c>parent</c>: a theme does.</summary>
	public bool HasParents { get; init; }
}
