using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Loading;

/// <summary>
/// A mod's loading slideshow (<c>docs/mechanics/frontendlook.md</c>, section 2): each picture of the order holds, then the
/// next fades in over it at a share that rises smoothly from 0 to 1, a hold from one picture's coming to the next's; after
/// the last the order goes round. It is moved on by the frames' time, and a fade begins only where the screen allows one -
/// while its work runs on a thread of its own - so that work on the main thread, which stops the frames, stops it while a
/// picture holds and never in a fade. A shuffled order is drawn once, never starting with the picture the last loading
/// screen ended on. Where the pictures are given groups, no two of one group stand beside each other in it, the last and the
/// first neither, as far as the groups' sizes let them be kept apart.
/// </summary>
public sealed class CSlideshow
{
	private readonly int[] _order;
	private readonly float _hold;
	private readonly float _fade;

	/// <summary>How many pictures of the order have come in: the one shown is the order's at this place, round.</summary>
	private long _step;

	/// <summary>The seconds into the hold or the fade.</summary>
	private double _into;

	/// <param name="count">How many pictures the folder has.</param>
	/// <param name="next">The draw: a whole number from nought up to, not including, the figure given.</param>
	/// <param name="notFirst">The picture the last loading screen ended on, which a shuffled order does not begin with; -1 for none.</param>
	/// <param name="groups">The group of each picture, -1 for one in none; null where the mod gives no groups.</param>
	public CSlideshow(int count, float hold, float fade, bool shuffled, Func<int, int> next, int notFirst = -1,
		IReadOnlyList<int>? groups = null)
	{
		_hold = Math.Max(hold, 0.25f);
		_fade = Math.Clamp(fade, 0f, _hold);
		_order = Enumerable.Range(0, Math.Max(count, 0)).ToArray();
		if (!shuffled || count < 2)
		{
			return;
		}
		// Fisher-Yates, from the back.
		for (int i = count - 1; i > 0; i--)
		{
			int j = next(i + 1);
			(_order[i], _order[j]) = (_order[j], _order[i]);
		}
		if (groups is not null && groups.Any(group => group >= 0))
		{
			_order = Apart(_order, groups, next);
			if (_order[0] == notFirst)
			{
				// Turned by one, which leaves every picture's neighbours as they are.
				_order = _order.Skip(1).Append(_order[0]).ToArray();
			}
			return;
		}
		if (_order[0] == notFirst)
		{
			(_order[0], _order[1]) = (_order[1], _order[0]);
		}
	}

	/// <summary>A slideshow in the order of another, begun at the picture after the one it stopped on.</summary>
	private CSlideshow(CSlideshow before, float? fade)
	{
		_order = before._order;
		_hold = before._hold;
		_fade = Math.Clamp(fade ?? before._fade, 0f, _hold);
		_step = _order.Length == 0 ? 0 : (before._step + 1) % _order.Length;
	}

	/// <summary>
	/// The next loading screen's slideshow where the mod has it carry on (<c>carry_on</c>): the same order from the picture
	/// after the one shown now, or coming in, so that each is seen once before any is seen again.
	/// </summary>
	/// <param name="fade">How long its pictures take to come in, where it is another than the last one's: the player may have said meanwhile that none does.</param>
	public CSlideshow CarriedOn(float? fade = null) => new(this, fade);

	/// <summary>
	/// An order, taken as a round, with no two pictures of one group beside each other: each picture that follows one of its
	/// own group is taken out and put between two of other groups, the place drawn. Every move leaves one pair fewer; no
	/// such place is left only where the group is more than half of the pictures, whose pairs then stand.
	/// </summary>
	private static int[] Apart(int[] order, IReadOnlyList<int> groups, Func<int, int> next)
	{
		var round = new List<int>(order);
		int Group(int at) => round[at % round.Count] is var picture && picture < groups.Count ? groups[picture] : -1;
		var places = new List<int>();
		for (bool moved = true; moved;)
		{
			moved = false;
			for (int i = 0; i < round.Count && !moved; i++)
			{
				int group = Group(i + 1);
				if (group < 0 || Group(i) != group)
				{
					continue;
				}
				int from = (i + 1) % round.Count;
				int picture = round[from];
				round.RemoveAt(from);
				places.Clear();
				for (int k = 0; k < round.Count; k++)
				{
					if (Group(k) != group && Group(k + 1) != group)
					{
						places.Add(k + 1);
					}
				}
				moved = places.Count > 0;
				round.Insert(moved ? places[next(places.Count)] : from, picture);
			}
		}
		return round.ToArray();
	}

	public int Count => _order.Length;

	/// <summary>The pictures in the order shown.</summary>
	public int[] Order => (int[])_order.Clone();

	/// <summary>Whether a fade is under way.</summary>
	public bool Fading { get; private set; }

	/// <summary>The picture that comes in next, to be read ahead; -1 where there is none.</summary>
	/// <summary>Whether the picture shown has held its time and the next would begin coming in, were it let.</summary>
	public bool Due => _order.Length >= 2 && !Fading && _into >= _hold - _fade;

	public int Next => _order.Length < 2 ? -1 : _order[(int)((_step + 1) % _order.Length)];

	/// <summary>
	/// The slideshow moved on by a frame's time. A picture's hold over, the next fades in where a change is allowed; where
	/// it is not, the picture holds on and the fade begins once one is.
	/// </summary>
	public void Advance(double seconds, bool mayChange)
	{
		if (_order.Length < 2)
		{
			return;
		}
		_into += Math.Max(seconds, 0d);
		if (Fading)
		{
			if (_into < _fade)
			{
				return;
			}
			Fading = false;
			_into -= _fade;
		}
		if (mayChange && _into >= _hold - _fade)
		{
			_step++;
			_into = 0d;
			Fading = _fade > 0f;
		}
	}

	/// <summary>What is drawn: the picture coming in or shown, the one under it - -1 where there is none - and its share.</summary>
	public (int Shown, int Under, float Share) Current
	{
		get
		{
			if (_order.Length == 0)
			{
				return (-1, -1, 0f);
			}
			int shown = _order[(int)(_step % _order.Length)];
			if (!Fading)
			{
				return (shown, -1, 1f);
			}
			int under = _order[(int)((_step - 1) % _order.Length)];
			return (shown, under, Smooth((float)(_into / _fade)));
		}
	}

	/// <summary>3s² − 2s³: a share that leaves and arrives slowly.</summary>
	public static float Smooth(float s)
	{
		s = Math.Clamp(s, 0f, 1f);
		return s * s * (3f - 2f * s);
	}
}
