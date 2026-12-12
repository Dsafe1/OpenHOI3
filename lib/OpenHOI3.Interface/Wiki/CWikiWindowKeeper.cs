using System;
using System.Numerics;
using OpenHOI3.Content.Settings;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Whether the Wiki's window was moved or sized by the player, and where to keep it (<c>docs/mechanics/wiki.md</c>,
/// section 5), told frame by frame what the drawing library gave the window. A change is the player's only where it
/// came while the left button was held - a drag of the title bar or of a border - and not in the frame after the window
/// was given a place by the code (its first, or one held to the screen), which the library may have held to a least size
/// of its own. It is kept once the button is let go, and only where it differs from the place last kept: the settings
/// file is written once a drag or a resize, not once a frame. A screen too small for the Wiki's least window - the
/// game's window minimised, where the display may read nought - is neither fitted to nor kept from.
/// </summary>
public sealed class CWikiWindowKeeper
{
	/// <summary>Where the library put the window and how large, as last drawn.</summary>
	private Vector2 _givenAt, _givenSize;

	/// <summary>Where the window was last held to the screen: what a keep writes.</summary>
	private Vector2 _heldAt, _heldSize;

	/// <summary>Whether the frame to come follows a place the code gave; whether a change of the player's is still to be kept.</summary>
	private bool _placing = true, _owed;

	/// <summary>The place last kept, or given from the settings; null where none.</summary>
	public CWindowPlace? Kept { get; set; }

	/// <summary>Whether a move or a resize of the player's has not been kept yet.</summary>
	public bool Owed => _owed;

	/// <summary>The window given a place by the code before it is drawn: what the library gives it next is not the player's.</summary>
	public void Placed() => _placing = true;

	/// <summary>
	/// A move of the player's that was no drag of the window - its title bar dragged while it stood alone, the window then
	/// opened where the bar was left: owed, and kept at the next frame the button is not held.
	/// </summary>
	public void Moved() => _owed = true;

	/// <summary>Whether a screen of that size, or a minimised window, is one the window is neither fitted to nor kept from.</summary>
	public static bool Degenerate(Vector2 screen, bool minimised)
		=> minimised || screen.X < CEnhancedSettings.LeastWikiWidth || screen.Y < CEnhancedSettings.LeastWikiHeight;

	/// <summary>
	/// A frame of the window's: where the library put it and how large, on a screen of that size, with the left button
	/// held or not. Gives the place to set where the window is to be held to the screen (null where it stands on it), and
	/// the place to keep where one is due (null where none).
	/// </summary>
	public (Vector2? At, Vector2? Size, CWindowPlace? Keep) Drawn(Vector2 at, Vector2 size, Vector2 screen, bool minimised, bool buttonDown)
	{
		bool changed = at != _givenAt || size != _givenSize;
		_givenAt = at;
		_givenSize = size;
		if (Degenerate(screen, minimised))
		{
			// What the library does with the window meanwhile, and as the screen comes back, is not the player's.
			_placing = true;
			return (null, null, null);
		}
		if (!_placing && changed && buttonDown)
		{
			_owed = true;
		}
		_placing = false;
		(Vector2 placed, Vector2 fitted) = CWikiWindowPlacing.OnScreen(at, size, screen);
		Vector2? setAt = null, setSize = null;
		if (fitted != size)
		{
			setSize = fitted;
			_placing = true;
		}
		if (placed != at)
		{
			setAt = placed;
			_placing = true;
		}
		_heldAt = placed;
		_heldSize = fitted;
		return (setAt, setSize, _owed && !buttonDown ? Take() : null);
	}

	/// <summary>
	/// The change owed, kept: the place it left the window at, where that differs from the place last kept; null where
	/// none is owed or it is the same.
	/// </summary>
	public CWindowPlace? Take()
	{
		if (!_owed)
		{
			return null;
		}
		_owed = false;
		var place = new CWindowPlace((int)MathF.Round(_heldAt.X), (int)MathF.Round(_heldAt.Y),
			(int)MathF.Round(_heldSize.X), (int)MathF.Round(_heldSize.Y));
		if (place == Kept)
		{
			return null;
		}
		Kept = place;
		return place;
	}
}
