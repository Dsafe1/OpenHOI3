using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Effects;

/// <summary>
/// An effect of the engine's (<c>docs/mechanics/uilanguage.md</c>, section 15): an effect of the atmosphere filling an
/// <c>effect</c> part's rectangle (15.1), or a group's effect, through which its children are drawn together (15.3). Its
/// schema holds its keys; its drawing is <c>src/Ui/Effects</c>'.
/// </summary>
public sealed record CUiEffectKind(string Name, CUiSchema Schema, bool IsGroup) : CUiEntry(Name)
{
	/// <summary>A group effect whose children cannot read the screen through it: a <c>glass</c> inside one is reported (15.3).</summary>
	public bool HasBuffer { get; init; }
}
