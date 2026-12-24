using System;
using System.Numerics;
using OpenHOI3.Content.Frontend;

namespace OpenHOI3.Interface.Frontend;

/// <summary>
/// The main menu's entrance by the clock (<c>docs/mechanics/frontendlook.md</c>, section 5): the scene out of black over the
/// reveal, eased; element <i>k</i> from its start, delay + <i>k</i> × stagger, moving from its offset to its place and from
/// clear to solid over its time, easing out. An element is pressable once it has arrived.
/// </summary>
public sealed class CEntrance
{
	private readonly CEntranceLook _look;

	public CEntrance(CEntranceLook look)
	{
		_look = look;
	}

	/// <summary>How far the scene has come out of black, 0 to 1.</summary>
	public float Revealed(double seconds)
	{
		return _look.Reveal <= 0f ? 1f : Loading.CSlideshow.Smooth((float)(seconds / _look.Reveal));
	}

	/// <summary>Element <paramref name="index"/>'s offset from its place, in .gui pixels, its alpha, and whether it has arrived.</summary>
	public (Vector2 Offset, float Alpha, bool Arrived) Element(int index, double seconds)
	{
		double start = _look.Delay + index * (double)_look.Stagger;
		float s = _look.Time <= 0f ? (seconds >= start ? 1f : 0f) : Math.Clamp((float)((seconds - start) / _look.Time), 0f, 1f);
		float eased = 1f - (1f - s) * (1f - s) * (1f - s);
		return (_look.From * (1f - eased), eased, s >= 1f);
	}

	/// <summary>When everything has arrived.</summary>
	public double Length => Math.Max(_look.Delay + Math.Max(_look.Elements.Count - 1, 0) * (double)_look.Stagger + _look.Time, _look.Reveal);

	/// <summary>Whether everything has arrived by a time.</summary>
	public bool Over(double seconds) => seconds >= Length;
}
