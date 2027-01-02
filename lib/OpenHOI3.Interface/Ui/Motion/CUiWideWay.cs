using System;

namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// A panel's way from its place to the room it takes as it is made wide, and back (<c>docs/mechanics/uilanguage.md</c>,
/// section 10.4), as a pure function of the wall's clock: the rectangle it is drawn at, from wherever it was as it was sent.
/// Turned round on its way, it goes back from there.
/// </summary>
public sealed class CUiWideWay
{
	private CUiRect _from;
	private double _since;
	private CUiMotionSpec _motion = CUiMotionSpec.Instant;

	public CUiWideWay(string window, string name)
	{
		Window = window;
		Name = name;
	}

	/// <summary>The panel, by its name and the window whose declaration it stands in: the same one under another look.</summary>
	public string Window { get; }

	public string Name { get; }

	/// <summary>Whether it is wide, or on its way there; not, on its way back.</summary>
	public bool Out { get; private set; }

	/// <summary>Sent the one way or the other from a rectangle, where it stands until it begins; there at once where the motion takes no time.</summary>
	public void Send(bool wide, CUiRect from, CUiMotionSpec motion)
	{
		Out = wide;
		_from = from;
		_since = motion.Delay + motion.Time > 0 ? double.PositiveInfinity : double.NegativeInfinity;
		_motion = motion;
	}

	/// <summary>It sets out now, unless it has.</summary>
	public void Begin(double now)
	{
		if (double.IsPositiveInfinity(_since))
		{
			_since = now;
		}
	}

	public bool Arrived(double now) => now - _since >= _motion.Delay + _motion.Time - 1e-9;

	/// <summary>Where it is drawn at a time, sent to a rectangle.</summary>
	public CUiRect At(double now, CUiRect to)
	{
		if (Arrived(now))
		{
			return to;
		}
		double share = _motion.Time <= 0 ? 0 : CUiEase.Apply(_motion.Ease, Math.Max(0, now - _since - _motion.Delay) / _motion.Time);
		return CUiRect.FromEdges(CUiMotion.Between(_from.Left, to.Left, share), CUiMotion.Between(_from.Top, to.Top, share),
			CUiMotion.Between(_from.Right, to.Right, share), CUiMotion.Between(_from.Bottom, to.Bottom, share));
	}
}
