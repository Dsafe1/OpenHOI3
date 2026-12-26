using System.Collections.Generic;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// The main menu's scene, <c>scene</c> of <c>main_menu</c>: its layers, back to front, and what lies over them all - how
/// much darker, the grain, the vignette - and its lightning, where it has one. See
/// <c>docs/mechanics/frontendlook.md</c>, section 4.2.
/// </summary>
public sealed record CMenuSceneLook
{
	/// <summary>The theme of the declared interface it is shown under in place of the scene that says none; empty for that one.</summary>
	public string Theme { get; init; } = "";

	public float Darken { get; init; }
	public float Grain { get; init; }
	public float Vignette { get; init; }

	/// <summary>How far the layers are drawn larger at the slow push's deepest, 1 for none: the camera creeping in and out.</summary>
	public float Push { get; init; } = 1f;

	/// <summary>The seconds from the push's widest to its deepest; it goes back as slowly.</summary>
	public float PushTime { get; init; } = 40f;

	/// <summary>
	/// How far the whole scene is lifted, as a share of the screen's height, nought for none: so that what is at its foot
	/// stands clear of a bar a mod lays along the screen's foot, which covers what is left below.
	/// </summary>
	public float Rise { get; init; }
	public IReadOnlyList<CMenuLayerLook> Layers { get; init; } = new List<CMenuLayerLook>();
	public CLightningLook? Lightning { get; init; }
}
