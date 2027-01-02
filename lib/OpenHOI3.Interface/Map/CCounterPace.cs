using System;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours: how long the counters' motions take beside the game's own speed (<c>docs/mechanics/mapunits.md</c>, section 13).
/// Up to the speeds a player follows a unit at they take the mod's times; as the hours run faster they are cut, and one
/// unit's way from province to province is cut to a share of the time its last took, so that no counter is still on its way
/// to a province its unit has left.
/// </summary>
public sealed class CCounterPace
{
	/// <summary>The hours a second up to which nothing is cut: past the fourth speed's two.</summary>
	public const float Easy = 6f;

	/// <summary>The least share of a time that is left at any speed.</summary>
	public const float Least = 0.45f;

	/// <summary>The share of the time between a unit's last two provinces that its next way may take.</summary>
	public const float LegShare = 0.6f;

	/// <summary>A motion of fewer seconds is not made: two frames of sixty a second.</summary>
	public const float Shortest = 1f / 30f;

	/// <summary>More hours than this between two looks is a jump of the game's: nothing travels over it.</summary>
	public const long Jump = 48;

	private double _at = double.NaN;
	private long _hour;

	/// <summary>The hours a second the game runs at, evened out over about half a second; nought while it stands.</summary>
	public float HoursASecond { get; private set; }

	/// <summary>
	/// The counters worked out again, at a moment of the clock on the wall in seconds and an hour of the game; answers
	/// whether the game went on to it as it plays - false for a jump, back or far ahead, and for the first.
	/// </summary>
	public bool Look(double at, long hour)
	{
		bool plays = !double.IsNaN(_at) && hour >= _hour && hour - _hour <= Jump;
		if (plays && at > _at)
		{
			float passed = (float)(at - _at);
			float rate = (hour - _hour) / passed;
			HoursASecond += (rate - HoursASecond) * (1f - MathF.Exp(-passed / 0.5f));
		}
		else if (!plays)
		{
			HoursASecond = 0f;
		}
		_at = at;
		_hour = hour;
		return plays;
	}

	/// <summary>A time of the mod's as it is at the game's speed.</summary>
	public float Seconds(float written)
	{
		return Kept(HoursASecond <= Easy ? written : written * MathF.Max(Least, MathF.Sqrt(Easy / HoursASecond)));
	}

	/// <summary>
	/// The seconds of a way of so many map pixels: a short one - a stack making room - three quarters of the time, a
	/// province's or more the whole; and held to a share of the seconds since the unit last changed its province, where
	/// this way is to another.
	/// </summary>
	public float SecondsOf(float written, float way, float? sinceLast)
	{
		float seconds = Seconds(written) * (0.75f + 0.25f * MathF.Min(1f, way / 15f));
		return Kept(sinceLast is { } leg ? MathF.Min(seconds, leg * LegShare) : seconds);
	}

	private static float Kept(float seconds) => seconds < Shortest ? 0f : seconds;
}
