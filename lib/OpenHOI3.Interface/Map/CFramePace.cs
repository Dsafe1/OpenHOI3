using System;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours, for the camera's movement under an enhanced mod's map look (<c>docs/mechanics/mapdraw.md</c>, section 9): a
/// frame's time held to a little above the median of the last frames'. After a slow frame the engine's smoothed frame time
/// pays the time back over the next frames - seven frames of 21.6 and 8.3 ms where 5.5 were shown, on a screen of 180 Hz
/// (measured 2026-12-18) - and a camera moved by it lurches. Held, a lost frame is lost and the motion stays even; a frame
/// rate that falls and stays down moves the median after it within half the window.
/// </summary>
public sealed class CFramePace
{
	/// <summary>The frames the median is taken over.</summary>
	public const int Window = 31;

	/// <summary>How far above the median a frame's time may go.</summary>
	public const double Allowance = 1.15;

	private readonly double[] _recent = new double[Window];
	private readonly double[] _sorted = new double[Window];
	private int _count;
	private int _next;

	/// <summary>The time to move the camera by for a frame the engine says took <paramref name="seconds"/>.</summary>
	public double Next(double seconds)
	{
		if (seconds <= 0)
		{
			return 0;
		}
		_recent[_next] = seconds;
		_next = (_next + 1) % Window;
		if (_count < Window)
		{
			_count++;
		}
		Array.Copy(_recent, _sorted, _count);
		Array.Sort(_sorted, 0, _count);
		double median = _sorted[_count / 2];
		return Math.Min(seconds, median * Allowance);
	}

	/// <summary>Forgotten, for a camera that has stood still: the next frames are taken as they come.</summary>
	public void Reset()
	{
		_count = 0;
		_next = 0;
	}
}
