using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours: how much of a unit's way its arrow shows walked, flowing between the game's hours
/// (<c>docs/mechanics/mapunits.md</c>, section 14). Counted in the leg the unit is on: nought in the province it stands in,
/// one in the next - and over it where the next hour takes it farther - below nought while the last of the leg before it is still to be shown. It goes towards what it was told
/// last, by the shares <see cref="CHourFlow"/> gives, and **never back while its unit goes on**: what was shown too soon
/// waits until it is true.
/// </summary>
public sealed class CWayFill
{
	/// <summary>The seconds, as a time to settle in, what is wrong with the game standing or the unit waiting is put right by.</summary>
	private const float Settling = 0.1f;

	/// <summary>How much quicker what is a whole leg behind is caught up with.</summary>
	private const float Closer = 4f;

	/// <summary>Nearer than this is there: a thousandth of a leg's picture's cut, far under a pixel.</summary>
	private const float Near = 1e-5f;

	private readonly List<int> _ahead = new();
	private int _here;

	/// <summary>Whether the next hour takes it no farther; whether the next hour is not looked for.</summary>
	private bool _waits;
	private bool _follows;

	/// <summary>How much of its leg the unit has walked by the game.</summary>
	public float Walked { get; private set; }

	/// <summary>How much of it is to be shown as the next hour comes.</summary>
	public float Goal { get; private set; }

	/// <summary>How much of it is shown now, from minus one - the province before - to one, and over it on the leg after.</summary>
	public float At { get; private set; }

	/// <summary>Whether the unit was found on its way, and not beginning another or a new one, when it was last told.</summary>
	public bool WentOn { get; private set; }

	/// <summary>
	/// What the game says of the unit's way now. The leg it was on, or one after it, goes on from what is shown; anything
	/// else - a new order, a way walked back - is another way, and shown as it is at once.
	/// </summary>
	/// <param name="path">The provinces ahead of it, the next first.</param>
	/// <param name="walked">How much of the way to the next it has walked, 0 to 1.</param>
	/// <param name="hour">How much more it will have by the next hour; null where that is not looked for.</param>
	/// <param name="passed">For another way, how much of the hour has passed already.</param>
	public void Take(int here, IReadOnlyList<int> path, float walked, float? hour, float passed)
	{
		walked = Math.Clamp(walked, 0f, 1f);
		int next = path.Count > 0 ? path[0] : 0;
		if (_ahead.Count > 0 && here == _here && next == _ahead[0] && walked >= Walked - Near)
		{
			WentOn = true;
		}
		else if (here != _here && _ahead.IndexOf(here) is >= 0 and int entered)
		{
			// So many provinces on. What was not shown yet of the way to the last of them is the share of it that is left, all of it now
			// one leg behind the unit's counter.
			At = At >= entered + 1 ? At - (entered + 1) : MathF.Max(0f, At) / (entered + 1) - 1f;
			WentOn = true;
		}
		else
		{
			WentOn = false;
		}
		Walked = walked;
		Goal = MathF.Min(MathF.Max(1f, path.Count), walked + MathF.Max(0f, hour ?? 0f));
		_waits = hour is <= 0f;
		_follows = hour is null;
		if (!WentOn)
		{
			At = walked + (Goal - walked) * Math.Clamp(passed, 0f, 1f);
		}
		_here = here;
		_ahead.Clear();
		for (int index = 0; index < path.Count; index++)
		{
			_ahead.Add(path[index]);
		}
	}

	/// <summary>A frame on; whether what is shown changed.</summary>
	/// <param name="share">The share of what is ahead of it that it covers (<see cref="CHourFlow.Step"/>).</param>
	/// <param name="paused">Whether the game stands.</param>
	public bool Step(float share, float seconds, bool paused)
	{
		float before = At;
		if (At < Goal)
		{
			// Following the game it keeps closer the faster its unit is, or a fleet would be a province on before its arrow shows it.
			// With the game standing only what is already true is still caught up with.
			At = share > 0f ? Towards(Goal, _follows ? share * (1f + Closer * (Goal - At)) : share) : At < Walked ? Towards(Walked, seconds / (Settling + seconds)) : At;
		}
		else if (At > Goal && _waits && !paused)
		{
			// It goes no farther for now - held by a battle, waiting for its hour: put right softly.
			At = Towards(Goal, seconds / (Settling + seconds));
		}
		return At != before;
	}

	private float Towards(float goal, float share)
	{
		float at = At + (goal - At) * Math.Clamp(share, 0f, 1f);
		return MathF.Abs(goal - at) < Near ? goal : at;
	}

	/// <summary>
	/// The place its arrow is filled to, in legs from the arrow's beginning. While the counter is still on its way out of the
	/// province before, the arrow begins at it, with that leg before the one the unit is on: what is shown of it is what lies
	/// between the counter and the end of what is walked.
	/// </summary>
	/// <param name="follows">Whether the arrow begins with that leg; <paramref name="gone"/> how much of it the counter has gone, 0 to 1.</param>
	public float Filled(bool follows, float gone)
	{
		if (!follows)
		{
			return MathF.Max(0f, At);
		}
		return At >= 0f ? 1f + At : MathF.Max(0f, (1f + At - gone) / MathF.Max(1f - gone, 1e-3f));
	}
}
