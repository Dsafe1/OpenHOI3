using System;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours, for the camera's movement under an enhanced mod's map look (<c>docs/mechanics/mapdraw.md</c>, section 9): the time
/// each frame moves the camera by, kept even. What is seen is a frame a refresh of the screen, while the time told of a frame
/// is that from the one before's start: after a slow frame, those kept ready are drawn in a burst - 28 ms and then six of 2.5
/// where 5.5 were shown, on a screen of 180 Hz (measured 2026-12-24) - and a camera moved by it lurches. So a frame moves it by
/// the median of the last frames', and what that falls behind the clock, or runs ahead of it, is made up a little a frame:
/// a lost frame is neither leapt over nor lost, and the motion goes on as fast as it was. A frame rate that falls and stays
/// down moves the median after it within half the window.
/// </summary>
public sealed class CFramePace
{
	/// <summary>The frames the median is taken over.</summary>
	public const int Window = 31;

	/// <summary>How far from the median, up or down, a frame's time may go.</summary>
	public const double Allowance = 0.3;

	/// <summary>The share of what it is behind the clock that a frame makes up.</summary>
	private const double Share = 0.12;

	/// <summary>The most that is made up, in seconds: what a longer frame lost beyond it is let go.</summary>
	public const double Most = 0.05;

	private readonly double[] _recent = new double[Window];
	private readonly double[] _sorted = new double[Window];
	private int _count;
	private int _next;
	private double _behind;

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
		_behind = Math.Clamp(_behind + seconds - median, -Most, Most);
		double made = Math.Clamp(_behind * Share, -median * Allowance, median * Allowance);
		_behind -= made;
		return median + made;
	}

	/// <summary>Forgotten, for a camera that has stood still: the next frames are taken as they come.</summary>
	public void Reset()
	{
		_count = 0;
		_next = 0;
		_behind = 0;
	}
}
