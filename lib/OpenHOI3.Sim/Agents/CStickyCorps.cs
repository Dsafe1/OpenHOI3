using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// An enhanced game's choice <c>front_sectors</c>, the part that keeps a division with its corps: when the AI's ladder of
/// commands may take a unit from its commander, and which corps a theatre gives another. Ours; the original asks a
/// commander's radio and how many he has, and gives single divisions. See <c>docs/mechanics/sectors.md</c>, section 6.
/// </summary>
public static class CStickyCorps
{
	/// <summary>The defines of the <c>military</c> section, each with what it is where a mod gives none.</summary>
	public const string DistanceDefine = "OPENHOI_CORPS_STICKY_DISTANCE";

	public const string ShareDefine = "OPENHOI_CORPS_STICKY_SHARE";

	public const string SplitDefine = "OPENHOI_CORPS_SPLIT_NEED";

	public const string StayDefine = "OPENHOI_THEATRE_STAY_DAYS";

	private const long Whole = 1000;

	/// <summary>The days a division stays with a theatre the balance gave it to.</summary>
	private const long Stay = 30 * Whole;

	private const long Distance = 400 * Whole;

	/// <summary>Nought is nobody ever leaves (docs/mechanics/sectors.md, section 6.1).</summary>
	private const long Share = 250;

	private const long Split = 500;

	/// <summary>The days between two looks at whether a unit has lost its command.</summary>
	private const int Week = 7;

	public static bool IsOn(CGameState state) => state.Rules.Chooses(Rules.EChoice.FrontSectors);

	/// <summary>Whether a unit's commanders are looked at today: a day of the year divisible by 7, counted from nought.</summary>
	public static bool IsDue(CGameState state)
	{
		CDate date = state.Date;
		return (date.DayNumber - new CDate(date.Year, 1, 1).DayNumber) % Week == 0;
	}

	/// <summary>
	/// Whether a division is kept from the balance: with the choice on, given to its theatre less than the define's days
	/// ago, and the theatre that would have it not in real need. Without this the balance passed the same corps to and fro
	/// daily.
	/// </summary>
	public static bool StaysInTheatre(CGameState state, CUnit unit, CAgent taker)
	{
		return unit.TheatreGivenDay > 0 && IsOn(state)
			&& (state.Date.DayNumber - unit.TheatreGivenDay) * Whole < Define(state, StayDefine, Stay)
			&& taker.DivisionCount * Whole >= taker.DivisionNeed * Define(state, SplitDefine, Split);
	}

	/// <summary>The divisions at or below a unit the balance gives away, marked with the day.</summary>
	public static void NoteGiven(CGameState state, CUnit unit)
	{
		if (!IsOn(state))
		{
			return;
		}
		foreach (CUnit below in unit.WithAllBelow())
		{
			if (below.Kind == EUnitKind.Division)
			{
				below.TheatreGivenDay = state.Date.DayNumber;
			}
		}
	}

	/// <summary>
	/// The command that takes a unit from a commander it has lost, or null where it stays: it is at rest, further than the
	/// define from the middle of his other divisions, and of the commands with room the nearest one's divisions have their middle
	/// at most the define's share of that away. The first of equals.
	/// </summary>
	/// <param name="hasRoom">Whether a command may take one more.</param>
	public static CUnit? Better(CGameState state, CUnit unit, List<CUnit> commands, Func<CUnit, bool> hasRoom)
	{
		long share = Define(state, ShareDefine, Share);
		if (share <= 0 || unit.Parent is not { } parent || unit.IsRetreating || unit.IsFighting || CCommandLadder.IsBlocked(unit)
			|| parent.Sector?.Provinces.Contains(unit.Location) == true || Middle(state, new[] { unit }, null) is not { } here || Middle(state, parent.Children, unit) is not { } theirs)
		{
			return null;
		}
		long away = Between(state, here, theirs);
		if (away * Whole <= Define(state, DistanceDefine, Distance))
		{
			return null;
		}
		CUnit? best = null;
		long least = away * share / Whole;
		foreach (CUnit command in commands)
		{
			if (command.IsRemoved || ReferenceEquals(command, parent) || !hasRoom(command)
				|| Middle(state, command.Children, null) is not { } middle)
			{
				continue;
			}
			long distance = Between(state, here, middle);
			if (distance < least || (distance == least && best is null))
			{
				least = distance;
				best = command;
			}
		}
		return best;
	}

	/// <summary>
	/// The divisions a theatre gives, each corps' together: whole corps no larger than what is left to give, the best mean
	/// score first; then divisions with no corps, the best first; then, while the taker has less than the define's share of its need,
	/// single divisions out of a corps, the one furthest from its sisters first.
	/// </summary>
	/// <param name="candidates">The divisions that may go.</param>
	/// <param name="score">What a division is worth giving after those picked, nought or less for one that may not go.</param>
	public static List<CUnit> Pick(CGameState state, List<CUnit> candidates, int wanted, long count, long need,
		Func<CUnit, List<CUnit>, float> score)
	{
		var picked = new List<CUnit>();
		var corps = new List<(CUnit Corps, List<CUnit> Divisions)>();
		var seen = new HashSet<CUnit>();
		var may = new HashSet<CUnit>(candidates);
		foreach (CUnit unit in candidates)
		{
			if (CorpsOf(unit) is { IsFighting: false, IsRetreating: false } parent && seen.Add(parent))
			{
				List<CUnit> divisions = DivisionsOf(parent);
				if (divisions.TrueForAll(may.Contains))
				{
					corps.Add((parent, divisions));
				}
			}
		}
		while (picked.Count < wanted)
		{
			int best = -1;
			float bestScore = 0f;
			for (int index = 0; index < corps.Count; index++)
			{
				List<CUnit> divisions = corps[index].Divisions;
				if (divisions.Count > wanted - picked.Count)
				{
					continue;
				}
				// Each asked as if its sisters had gone, so that a corps does not leave a border bare.
				var gone = new List<CUnit>(picked);
				gone.AddRange(divisions);
				double sum = 0;
				foreach (CUnit division in divisions)
				{
					float mine = score(division, gone);
					if (mine <= 0f)
					{
						sum = 0;
						break;
					}
					sum += mine;
				}
				float mean = (float)(sum / divisions.Count);
				if (mean > bestScore)
				{
					bestScore = mean;
					best = index;
				}
			}
			if (best < 0)
			{
				break;
			}
			picked.AddRange(corps[best].Divisions);
			corps.RemoveAt(best);
		}
		var taken = new HashSet<CUnit>(picked);
		while (picked.Count < wanted)
		{
			CUnit? best = null;
			float bestScore = 0f;
			foreach (CUnit unit in candidates)
			{
				if (CorpsOf(unit) is null && !taken.Contains(unit) && score(unit, picked) is var mine && mine > bestScore)
				{
					bestScore = mine;
					best = unit;
				}
			}
			if (best is null)
			{
				break;
			}
			picked.Add(best);
			taken.Add(best);
		}
		long split = Define(state, SplitDefine, Split);
		while (picked.Count < wanted && (count + picked.Count) * Whole < need * split)
		{
			CUnit? best = null;
			long furthest = -1;
			float bestScore = 0f;
			foreach (CUnit unit in candidates)
			{
				if (taken.Contains(unit) || CorpsOf(unit) is not { } parent || score(unit, picked) is var mine && mine <= 0f)
				{
					continue;
				}
				long away = Middle(state, parent.Children, unit) is { } theirs && Middle(state, new[] { unit }, null) is { } here
					? Between(state, here, theirs) : 0;
				if (away > furthest || (away == furthest && mine > bestScore))
				{
					furthest = away;
					bestScore = mine;
					best = unit;
				}
			}
			if (best is null)
			{
				break;
			}
			picked.Add(best);
			taken.Add(best);
		}
		return picked;
	}

	/// <summary>
	/// What the mobile grab takes: every division of a corps at least half of whose are mobile, and mobile ones with no corps.
	/// </summary>
	public static List<CUnit> Mobile(List<CUnit> land, Func<CUnit, bool> isMobile)
	{
		var taken = new List<CUnit>();
		foreach (CUnit unit in land)
		{
			if (unit.Kind != EUnitKind.Division || unit.IsRemoved)
			{
				continue;
			}
			if (CorpsOf(unit) is not { } corps)
			{
				if (isMobile(unit))
				{
					taken.Add(unit);
				}
				continue;
			}
			List<CUnit> divisions = DivisionsOf(corps);
			if (2 * divisions.FindAll(division => isMobile(division)).Count >= divisions.Count)
			{
				taken.Add(unit);
			}
		}
		return taken;
	}

	/// <summary>
	/// The theatre most of a corps' divisions stand in, the one given for its headquarters where that is among equals, else
	/// the first met; null where none of them stands in one.
	/// </summary>
	public static T? MostOf<T>(CUnit corps, Func<CUnit, T?> theatreAt) where T : class
	{
		var counts = new List<(T Theatre, int Count)>();
		foreach (CUnit division in DivisionsOf(corps))
		{
			if (theatreAt(division) is not { } theatre)
			{
				continue;
			}
			int at = counts.FindIndex(entry => ReferenceEquals(entry.Theatre, theatre));
			if (at < 0)
			{
				counts.Add((theatre, 1));
			}
			else
			{
				counts[at] = (theatre, counts[at].Count + 1);
			}
		}
		T? own = theatreAt(corps);
		T? best = null;
		int most = 0;
		foreach ((T theatre, int count) in counts)
		{
			if (count > most || (count == most && ReferenceEquals(theatre, own)))
			{
				most = count;
				best = theatre;
			}
		}
		return best ?? own;
	}

	/// <summary>The corps a division stands directly under, or null.</summary>
	public static CUnit? CorpsOf(CUnit unit)
	{
		return unit.Kind == EUnitKind.Division && unit.Parent is { Kind: EUnitKind.Corps } corps ? corps : null;
	}

	private static List<CUnit> DivisionsOf(CUnit corps)
	{
		return corps.Children.FindAll(child => child.Kind == EUnitKind.Division && !child.IsRemoved);
	}

	/// <summary>The middle of the divisions at or below the units, by where each is bound, in the map's pixels; null with none.</summary>
	internal static (long X, long Y)? Middle(CGameState state, IEnumerable<CUnit> units, CUnit? without)
	{
		var places = new List<int>();
		void Add(CUnit unit)
		{
			if (ReferenceEquals(unit, without) || unit.IsRemoved)
			{
				return;
			}
			if (unit.Kind != EUnitKind.Division)
			{
				foreach (CUnit child in unit.Children)
				{
					Add(child);
				}
			}
			else if (CAgentUnits.DestinationOrPlace(unit) is > 0 and var place)
			{
				places.Add(place);
			}
		}
		foreach (CUnit unit in units)
		{
			Add(unit);
		}
		return MiddleOf(state, places);
	}

	/// <summary>The middle of some provinces, taken the short way round the map from the first of them; null with none.</summary>
	internal static (long X, long Y)? MiddleOf(CGameState state, List<int> places)
	{
		if (places.Count == 0)
		{
			return null;
		}
		long x = 0, y = 0, first = state.Province(places[0]).CentreX;
		foreach (int place in places)
		{
			CProvince province = state.Province(place);
			long across = province.CentreX;
			if (state.MapWidth > 0)
			{
				across += across - first > state.MapWidth / 2 ? -state.MapWidth : first - across > state.MapWidth / 2 ? state.MapWidth : 0;
			}
			x += across;
			y += province.CentreY;
		}
		long middle = x / places.Count;
		if (state.MapWidth > 0)
		{
			middle = (middle % state.MapWidth + state.MapWidth) % state.MapWidth;
		}
		return (middle, y / places.Count);
	}

	/// <summary>In the game's kilometres, the short way round.</summary>
	internal static long Between(CGameState state, (long X, long Y) a, (long X, long Y) b)
	{
		long across = Math.Abs(a.X - b.X);
		if (state.MapWidth > 0 && across > state.MapWidth / 2)
		{
			across = state.MapWidth - across;
		}
		long up = a.Y - b.Y;
		return CMapDistance.WholeRoot((across * across + up * up) * 16);
	}

	internal static long Define(CGameState state, string name, long otherwise)
	{
		return state.Defines.Has(CManpower.MilitarySection, name) ? state.Defines[CManpower.MilitarySection, name].Raw : otherwise;
	}
}
