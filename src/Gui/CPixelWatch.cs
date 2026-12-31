using System;
using Godot;

namespace OpenHOI3.Gui;

/// <summary>
/// Tells when what it stands in has come to lie otherwise on the screen's pixels than as it was last drawn. Glyphs are set on whole pixels as they are drawn
/// (<see cref="Gfx.CGuiFont"/>), and moving a node draws nothing again: a line drawn while its window still slid in stayed set to where the window was in that
/// frame, a pixel over or under once it stood. It costs nothing while nothing moves.
/// </summary>
public partial class CPixelWatch : Node2D
{
	/// <summary>
	/// What the arithmetic of a place is off by, and no more: letters set a hundredth of a pixel from where they come to lie fall on the pixels beside.
	/// </summary>
	private const float Near = 0.0002f;

	private Vector2 _drawn;

	/// <summary>Told as the line has to be set again.</summary>
	public Action? Shifted { get; init; }

	public override void _Ready() => SetNotifyTransform(true);

	/// <summary>As it lies now is how it is drawn.</summary>
	public void Drawn() => _drawn = Part();

	public override void _Notification(int what)
	{
		if (what == NotificationTransformChanged && Part() is var part && (Apart(part.X, _drawn.X) || Apart(part.Y, _drawn.Y)))
		{
			Shifted?.Invoke();
		}
	}

	private Vector2 Part()
	{
		Vector2 at = (GetViewport().GetFinalTransform() * GetGlobalTransformWithCanvas()).Origin;
		return at - at.Floor();
	}

	/// <summary>Whether two parts of a pixel are not one: 0.999 and 0.001 are.</summary>
	private static bool Apart(float one, float other)
	{
		float by = Mathf.Abs(one - other);
		return Mathf.Min(by, 1f - by) > Near;
	}
}
