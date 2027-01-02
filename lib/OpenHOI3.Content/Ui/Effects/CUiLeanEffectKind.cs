using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Effects;

/// <summary><c>lean</c>, a group effect: a plane leant back about an edge, in perspective, its input passed through the same mapping (<c>docs/mechanics/uilanguage.md</c>, section 15.3).</summary>
public static class CUiLeanEffectKind
{
	public static readonly CUiEffectKind Kind = CUiEffectKeys.Group("lean", "a plane leant back about an edge, in perspective, its input passed through the same mapping", hasBuffer: true, Own);

	/// <summary>How far it leans, about which edge, and how far before that edge the eye stands: a group's keys.</summary>
	internal static CUiKey[] Own => new[]
	{
		CUiKeys.Number("angle", 0, 85) with { Default = "30", Doc = "degrees leant back" },
		CUiKeys.Word("about", "bottom", "top", "left", "right") with { Default = "bottom", Doc = "the edge that stays where it is" },
		CUiKeys.Length("distance") with { Default = "1600", Doc = "the eye's from that edge: the nearer, the more the far edge narrows" },
		CUiKeys.Number("sway_angle", -45, 45) with { Default = "0", Doc = "degrees it leans further with the map's camera at its full speed across the screen", Capability = "group_sway" },
		CUiSwayEffectKind.By,
		CUiKeys.Length("raise_by") with { Default = "18", Doc = "how far what a style raises comes up off the plane", Capability = "raise" },
		CUiKeys.Number("raise_turn", 0, 1) with { Default = "0.5", Doc = "how much of the lean it gives up", Capability = "raise" },
		CUiKeys.Number("raise_near", 0, 1) with { Default = "0.05", Doc = "how much larger it is drawn, being nearer", Capability = "raise" },
		CUiKeys.Colour("raise_edge") with { Doc = "its front, the thickness that shows under it; none where not given", Capability = "raise" },
		CUiKeys.Colour("raise_lip") with { Doc = "a line along the foot of that", Capability = "raise" },
		CUiKeys.Number("dim", 0, 1) with { Default = "0", Doc = "how much darker its far edge is drawn", Capability = "group_sway" },
	};
}
