using System;
using System.Numerics;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours, under a mod's map look (<c>docs/mechanics/mapdraw.md</c>, section 9): how much of the move that keeps the map's
/// point under the pointer while the wheel zooms the camera makes. All of it as long as nobody moves the map. From the first
/// frame the player does - the keys, the screen's edge, a drag, the minimap, wherever a Go To takes him - nothing of it
/// that goes against his way, and what goes with it or across it let go over a few frames, so that the map does not
/// jerk; the zoom then goes on about the middle of the view. A turn of the wheel after he has stopped takes hold
/// again, gently where the zoom is still going.
/// </summary>
public sealed class CSpotHold
{
	/// <summary>How long the hold takes to be all but let go of, in seconds: some four frames of sixty a second.</summary>
	public const float LetGoSeconds = 0.025f;

	/// <summary>How long it takes to take hold while the zoom is going already.</summary>
	public const float TakeSeconds = 0.08f;

	private Vector2 _way;

	/// <summary>The share of the holding move that is made: one, but for the moments after the player has moved the map.</summary>
	public float Share { get; private set; } = 1f;

	/// <summary>Whether the player has moved the map since the spot was last taken.</summary>
	public bool LetGo { get; private set; }

	/// <summary>Whether nothing is held any longer.</summary>
	public bool Gone => LetGo && Share == 0f;

	/// <summary>A notch over a spot, with nobody moving the map; <paramref name="zooming"/> whether the zoom was still going.</summary>
	public void Take(bool zooming)
	{
		LetGo = false;
		if (!zooming)
		{
			Share = 1f;
		}
	}

	/// <summary>The player moves the map the way of <paramref name="by"/>, however far.</summary>
	public void Release(Vector2 by)
	{
		LetGo = true;
		float length = by.Length();
		if (length > 0f)
		{
			_way = by / length;
		}
	}

	/// <summary>A frame's step of <paramref name="seconds"/>, before its <see cref="Move"/>.</summary>
	public void Step(float seconds)
	{
		if (LetGo)
		{
			Share *= MathF.Exp(-seconds / LetGoSeconds);
			Share = Share < 0.01f ? 0f : Share;
		}
		else if (Share < 1f)
		{
			Share = 1f - (1f - Share) * MathF.Exp(-seconds / TakeSeconds);
			Share = Share > 0.99f ? 1f : Share;
		}
	}

	/// <summary>What of the move that would hold the spot the camera makes this frame.</summary>
	public Vector2 Move(Vector2 whole)
	{
		if (!LetGo)
		{
			return whole * Share;
		}
		float along = Vector2.Dot(whole, _way);
		return (along < 0f ? whole - _way * along : whole) * Share;
	}
}
