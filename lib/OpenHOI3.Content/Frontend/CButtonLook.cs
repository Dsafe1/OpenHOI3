using System.Numerics;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// A mod's look for every button drawn with one sprite, a <c>button_look</c> of <c>interface/openhoi/buttons.txt</c>
/// (<c>docs/mechanics/frontendlook.md</c>, section 6): glass behind its picture, a second picture it turns to under the
/// mouse and how fast, a picture for the button a screen marks chosen - an open tab - the colours of its words at rest, under
/// the mouse and chosen (null: the font's own, or rest's), and how much of the front end's lightning its picture catches. An
/// icon drawn with the sprite takes the glass alone.
/// </summary>
public sealed record CButtonLook
{
	public const float DefaultOverIn = 0.12f;
	public const float DefaultOverOut = 0.3f;

	public required string Sprite { get; init; }
	public CGlassLook? Glass { get; init; }

	/// <summary>The picture under the mouse, a path from a layer's root; empty where there is none.</summary>
	public string Over { get; init; } = "";

	/// <summary>The picture shown while the button is the chosen one of its kind - an open tab; empty where there is none.</summary>
	public string Chosen { get; init; } = "";

	public float OverIn { get; init; } = DefaultOverIn;
	public float OverOut { get; init; } = DefaultOverOut;
	public Vector3? TextColour { get; init; }
	public Vector3? OverTextColour { get; init; }
	public Vector3? ChosenTextColour { get; init; }
	public float Lightning { get; init; }

	/// <summary>
	/// Where the words sit across the picture - the original centres them - and how far in from the picture's edge they
	/// start where they are not centred: a list of words down the left of a menu (frontendlook.md, section 6).
	/// </summary>
	public EButtonTextAlign TextAlign { get; init; } = EButtonTextAlign.Centre;

	public float TextInset { get; init; }
}
