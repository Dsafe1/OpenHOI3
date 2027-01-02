using System.Numerics;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// A layer of the main menu's scene, a <c>layer</c> of <c>scene</c>: its picture, how clear it is, how a flash of the
/// lightning lights it, how its picture drifts and is pushed about inside it and where, how it breaks up under a flash,
/// and how it is laid over what is behind. See <c>docs/mechanics/frontendlook.md</c>, section 4.2.
/// </summary>
public sealed record CMenuLayerLook
{
	public string Texture { get; init; } = "";

	/// <summary>
	/// Whether the picture is as high as the screen and in its middle, <c>fit = height</c>, and not covering it: a name that
	/// is to have one size and one place on a screen of any width.
	/// </summary>
	public bool ByHeight { get; init; }

	/// <summary>0 to 1.</summary>
	public float Alpha { get; init; } = 1f;

	/// <summary>The colour at a full flash is the picture's times one and this.</summary>
	public float Lit { get; init; }

	/// <summary>The colour of the flash's light on the layer, each part 0 to 1: white where nothing is said.</summary>
	public Vector3 LitTint { get; init; } = Vector3.One;

	/// <summary>The alpha at a full flash; the alpha moves between <see cref="Alpha"/> and this with the flash.</summary>
	public float LitAlpha { get; init; } = 1f;

	/// <summary>Where, in shares of the picture, what is shown of it begins and ends: a frame drawn round a photograph in its file left out.</summary>
	public Vector2 CropStart { get; init; }

	public Vector2 CropEnd { get; init; } = Vector2.One;

	/// <summary>The picture's movement, in its own widths and heights a second. It wraps.</summary>
	public Vector2 Drift { get; init; }

	/// <summary>
	/// The picture flowing on for ever, in its own widths and heights a second, where the mask allows: smoke rising. Two
	/// copies a half cycle apart, each moved along and cross-faded, so that it never stretches.
	/// </summary>
	public Vector2 Flow { get; init; }

	/// <summary>The seconds of one cycle of the flow: how far one copy moves before it gives way to the other.</summary>
	public float FlowCycle { get; init; } = 6f;

	/// <summary>How much the slow noise of the warp turns the flow's direction about, 0 for a straight flow.</summary>
	public float FlowTurbulence { get; init; }

	/// <summary>How far a slow noise pushes the picture, in its widths.</summary>
	public float Warp { get; init; }

	/// <summary>How fast the noise changes, a second.</summary>
	public float WarpSpeed { get; init; } = 0.05f;

	/// <summary>How many of the noise's waves across the picture.</summary>
	public float WarpScale { get; init; } = 3f;

	/// <summary>A picture whose red says where the drift and the warp act; empty where they act everywhere.</summary>
	public string Mask { get; init; } = "";

	/// <summary>
	/// A picture whose red the layer's alpha is multiplied by, standing still on the screen whatever the layer's picture
	/// does: where flowing sparks may show. Empty for none.
	/// </summary>
	public string Clip { get; init; } = "";

	/// <summary>0 to 1: how far the alpha dips and rises with a quick noise of time, as a fire's light does.</summary>
	public float Flicker { get; init; }

	/// <summary>How fast the flicker's noise changes, a second.</summary>
	public float FlickerSpeed { get; init; } = 3f;

	/// <summary>0 to 1: how far the colours split and the rows slip under a flash.</summary>
	public float Glitch { get; init; }

	public EMenuLayerBlend Blend { get; init; } = EMenuLayerBlend.Mix;
}
