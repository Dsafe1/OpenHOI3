using System;

namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// How a value moves to where it is going (<c>docs/mechanics/uilanguage.md</c>, sections 9.3 and 14), as a pure function
/// of the motion and the seconds since it began - **by the clock on the wall, never the game's**. A timed motion runs its
/// <c>time</c> through its ease after its <c>delay</c>. **An approach** moves each frame <c>1 - exp(-rate x dt)</c> of the
/// distance still to go, which over any frames comes to <c>1 - exp(-rate x t)</c> of the whole: the same curve at 60
/// frames a second and at 180, never past its aim; it is taken to have arrived within a thousandth of the way. A spring
/// is not built and moves as its approach.
/// </summary>
public static class CUiMotion
{
	/// <summary>The share of the way an approach is taken to have arrived at.</summary>
	public const double Arrived = 0.999;

	/// <summary>The share of the way gone after so many seconds - nought to one, or past either for <c>back</c> and <c>elastic</c>.</summary>
	public static double Share(CUiMotionSpec motion, double seconds)
	{
		if (motion.Approach is { } rate && rate > 0)
		{
			double gone = 1 - Math.Exp(-rate * Math.Max(0, seconds - motion.Delay));
			return gone >= Arrived ? 1 : gone;
		}
		if (motion.Time <= 0)
		{
			// One with no delay either is over whenever it is asked: it may have begun a moment after the frame's clock was read.
			return motion.Delay <= 0 || seconds >= motion.Delay ? 1 : 0;
		}
		return CUiEase.Apply(motion.Ease, (seconds - motion.Delay) / motion.Time);
	}

	/// <summary>Whether a motion has come to rest after so many seconds.</summary>
	public static bool Done(CUiMotionSpec motion, double seconds)
	{
		if (motion.Approach is { } rate && rate > 0)
		{
			return 1 - Math.Exp(-rate * Math.Max(0, seconds - motion.Delay)) >= Arrived;
		}
		return seconds >= motion.Delay + motion.Time;
	}

	/// <summary>How long a motion runs, in seconds: for an approach, until it arrives.</summary>
	public static double Length(CUiMotionSpec motion) =>
		motion.Approach is { } rate && rate > 0 ? motion.Delay - Math.Log(1 - Arrived) / rate : motion.Delay + motion.Time;

	public static double Between(double from, double to, double share) => from + (to - from) * share;
}
