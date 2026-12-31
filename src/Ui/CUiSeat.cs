using Godot;
using OpenHOI3.Interface.Ui;

namespace OpenHOI3.Ui;

/// <summary>
/// An element of the engine's a declared window builds (<c>docs/mechanics/uilanguage.md</c>, section 11.1): the control a
/// screen finds by its name, the window whose declaration places it, and what the surface last saw of it - its words,
/// whether its screen shows it, whether a variant hid it - so that a change it tells of costs a comparison.
/// </summary>
public sealed class CUiSeat
{
	public CUiSeat(Control control, string window, string name)
	{
		Control = control;
		Window = window;
		Name = name;
	}

	public Control Control { get; }

	/// <summary>What it stood in as it was adopted: where it goes back to from a <c>scroll</c>'s hold.</summary>
	public Node? Home { get; init; }

	/// <summary>The size its <c>.gui</c> declaration made it, before any layout placed it: what it is where layout gives it none.</summary>
	public Vector2 DeclaredSize { get; init; }

	/// <summary>The <c>.gui</c> window it belongs to: the declared window's own, or a window placed in it.</summary>
	public string Window { get; }

	public string Name { get; }

	/// <summary>The words it was last laid out with; null before it was.</summary>
	public string? Words { get; set; }

	/// <summary>What a condition or a binding could read of it, as the window was last laid out by it.</summary>
	public string? Read { get; set; }

	/// <summary>Whether its screen showed it when it was last laid out.</summary>
	public bool Shown { get; set; } = true;

	/// <summary>Whether the variant on screen does not place it, and so it was hidden by the surface and not by its screen.</summary>
	public bool HiddenByVariant { get; set; }

	/// <summary>Where it stands, in the declared window's coordinates, as last placed.</summary>
	public CUiRect Rect { get; set; }

	/// <summary>The node that places it, and the tree that was found in.</summary>
	public Interface.Ui.Tree.CUiTreeNode? Node { get; set; }

	public Interface.Ui.Tree.CUiTree? InTree { get; set; }

	/// <summary>The colour its style gave an edit's line, null where it says none: let off it where the next look's says none.</summary>
	public Color? Ink { get; set; }

	/// <summary>The letters an edit's line had before a look named others (<c>typed_in</c>): its own again under one that names none.</summary>
	public Gfx.CGuiFont? OwnFont { get; set; }

	/// <summary>The size an icon had of its own when it was last placed.</summary>
	public Vector2 Natural { get; set; }

	/// <summary>The size a window its screen put in was laid out to when it was last placed.</summary>
	public Vector2 PutSize { get; set; }

	/// <summary>Whether a window put here was last given a width or a height its node says, which it is let off where the next look's node says none.</summary>
	public bool Sized { get; set; }

	/// <summary>Whether that was a width: a look that names the height alone leaves it to ask for its width again.</summary>
	public bool SizedWide { get; set; }

	/// <summary>The keys that window declared for where it stands, when it was last placed.</summary>
	public Content.Ui.Values.CUiProps? PutKeys { get; set; }

	/// <summary>How far from where layout put it an animation of something it stands in has it now.</summary>
	public Vector2 CarriedBy { get; set; }

	/// <summary>How far from there the camera has it now, in a <c>sway</c> group.</summary>
	public Vector2 SwayedBy { get; set; }

	/// <summary>Whether it has been made bare - drawn by the style, nothing of its own picture or words drawn.</summary>
	public bool Bare { get; set; }

	public override string ToString() => $"{Window}/{Name}";
}
