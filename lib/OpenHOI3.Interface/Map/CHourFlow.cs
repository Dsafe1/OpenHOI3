using System;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours: the game's hours, which come one at a time, made to flow for what is drawn of a progress
/// (<c>docs/mechanics/mapunits.md</c>, section 14). Each frame it answers which share of the way still ahead of it a progress
/// covers in that frame, so that it goes evenly and is there as the next hour is. **Where the next hour can be told
/// (<see cref="Ahead"/>) the way ahead is to where the progress will be then** - one hour and never more; at the top speed,
/// where the hours come in bursts, it is to where the progress is, which it follows a little behind (<see cref="Behind"/>)
/// and never passes. It knows nothing of the game but how many hours it has run.
/// </summary>
public sealed class CHourFlow
{
	/// <summary>Another machine's hours that come more often than this many seconds are taken as bursts.</summary>
	public const float Often = 0.2f;

	/// <summary>
	/// In bursts, the seconds by which what flows follows the game: three times the time from one to the next, so that neither
	/// their unevenness nor the longer wait a day turns in makes it stand. The game standing, it runs out as softly.
	/// </summary>
	public const float Behind = 0.25f;

	private double _lookedAt = double.NaN;
	private long _hour;
	private EHourPace _pace;

	/// <summary>The seconds between two looks that found hours gone by, evened out; nought before there are any.</summary>
	private float _between;

	/// <summary>The seconds an hour takes to be there once it is due, evened out, and how long the one running has taken.</summary>
	private float _work;
	private float _working;

	/// <summary>The seconds until the next hour is there, as the last frame left them, since the last look that found any, and of these the game ran.</summary>
	private float _left;
	private float _since;
	private float _ran;

	/// <summary>Whether what flows goes on to where the next hour will find it, not only to where the last did.</summary>
	public bool Ahead { get; private set; } = true;

	/// <summary>How much of the way from the last hour to the next has gone by, 0 to 1.</summary>
	public float Passed => Ahead && _since > 0f ? Math.Clamp(_since / (_since + MathF.Max(0f, _left)), 0f, 1f) : 0f;

	/// <summary>
	/// The game looked at, at a moment of the clock on the wall in seconds and an hour of the game; false where it did not go
	/// on to it as it plays - another game, one gone back, one far on - and nothing is to flow there.
	/// </summary>
	public bool Look(double at, long hour)
	{
		bool plays = !double.IsNaN(_lookedAt) && hour >= _hour && hour - _hour <= CCounterPace.Jump;
		if (!plays)
		{
			_between = _work = _working = _since = _ran = 0f;
		}
		else if (hour > _hour)
		{
			// The time the game ran in: what it stood between is no part of how its hours come.
			float passed = MathF.Min((float)(at - _lookedAt), MathF.Max(_ran, 1e-3f));
			_between = _between <= 0f ? passed : _between + (MathF.Min(passed, 4f * _between) - _between) * 0.2f;
			_work = _work <= 0f ? _working : _work + (_working - _work) * 0.3f;
			_working = _since = _ran = 0f;
		}
		if (!plays || hour > _hour)
		{
			_lookedAt = at;
		}
		_hour = hour;
		return plays;
	}

	/// <summary>
	/// A frame on: the share of the way ahead that is covered in it, 0 to 1.
	/// </summary>
	/// <param name="seconds">The frame's.</param>
	/// <param name="paused">Whether the game stands: nothing goes on to an hour that does not come, and what is behind catches up.</param>
	/// <param name="untilDue">For <see cref="EHourPace.Timed"/>, the seconds from the end of this frame until the clock has the next hour begin.</param>
	/// <param name="busy">Whether the game runs beside the frame: its clock then stands, and the hour due is on its way.</param>
	public float Step(float seconds, EHourPace pace, bool paused, float untilDue, bool busy)
	{
		if (pace != _pace)
		{
			_pace = pace;
			_between = _work = 0f;
		}
		Ahead = pace == EHourPace.Timed || (pace == EHourPace.Follows && _between > Often);
		float left = _left;
		if (busy)
		{
			_working += seconds;
		}
		else
		{
			_working = 0f;
			left = pace == EHourPace.Timed ? untilDue + seconds + _work : _between - _since;
		}
		if (paused && Ahead)
		{
			return 0f;
		}
		_since += seconds;
		_ran += paused ? 0f : seconds;
		_left = left - seconds;
		if (!Ahead)
		{
			return 1f - MathF.Exp(-seconds / Behind);
		}
		return left <= seconds ? 1f : seconds / left;
	}
}
