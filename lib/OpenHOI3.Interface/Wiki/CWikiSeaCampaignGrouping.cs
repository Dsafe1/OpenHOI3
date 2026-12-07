using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// How a war's battles at sea - naval battles and air attacks on shipping - fall into campaigns
/// (<c>docs/mechanics/wiki.md</c>, section 2, <i>Campaigns at sea</i>), after its battles on land are grouped
/// (<see cref="CWikiCampaignGrouping"/>), which this only reads. Taken in the order they began, a battle at sea first
/// <b>joins a campaign on land</b> that, as it began: had a battle fought within the last <see cref="GapHours"/> in a
/// province its sea zone touches; was still open - a year from its opening, its land's country not surrendered; had
/// <see cref="LeastLandBattles"/> battles on land; and was amphibious - its first battle on an island, a piece of land of
/// fewer than <see cref="IslandProvinces"/> provinces, or a landing come ashore on its own land within
/// <see cref="LandingReachKm"/> of a battle of it, from <see cref="LandingBeforeHours"/> before it opened. Of several, the
/// one whose battle is nearest, then the lower id. The others <b>chain into campaigns at sea</b> as battles on land do: each
/// joins the campaign at sea of the nearest battle at sea within <see cref="ReachKm"/>, fought within the last
/// <see cref="GapHours"/>, of a campaign opened no more than a year before - else it opens one, whose id is its number.
/// <b>Convoy raids are counted, never grouped</b> (<see cref="CountRaids"/>). Every test is of what was so as the battle
/// began, so the record cut at any hour gives each battle at sea begun by then what the whole record gives it.
/// </summary>
public static class CWikiSeaCampaignGrouping
{
	/// <summary>A battle at sea joins a campaign whose battle was fought within this many hours before it, on land or at sea.</summary>
	public const long GapHours = CWikiCampaignGrouping.GapHours;

	/// <summary>A campaign at sea takes no battle begun this long after its first, as one on land.</summary>
	public const long YearHours = CWikiCampaignGrouping.YearHours;

	/// <summary>The farthest from a battle of a campaign at sea, in the game's kilometres, that a battle at sea joins it: sea zones are larger than provinces.</summary>
	public const long ReachKm = 800;

	/// <summary>The fewest battles on land a campaign had begun as a battle at sea began, for that battle to join it.</summary>
	public const int LeastLandBattles = 10;

	/// <summary>A piece of land - provinces touching one another, on land - of fewer provinces than this is an island.</summary>
	public const int IslandProvinces = 40;

	/// <summary>The farthest a landing on a campaign's land is from a battle of it, in the game's kilometres, to make it amphibious.</summary>
	public const long LandingReachKm = 600;

	/// <summary>A landing this long before a campaign opened makes it amphibious from its opening.</summary>
	public const long LandingBeforeHours = 30 * CGameState.HoursPerDay;

	/// <summary>The fewest battles of a campaign at sea listed as a quarter of its war's battles at sea.</summary>
	public const int LeastQuarterListed = 3;

	/// <summary>The side of the squares of the map battles at sea are kept in, in its pixels: past the reach, four kilometres a pixel.</summary>
	private const int Square = (int)(ReachKm / 4) + 1;

	/// <summary>Whether a kind of battle is one at sea: a naval battle, or an air attack on shipping.</summary>
	public static bool IsAtSea(ECombatKind kind) => kind is ECombatKind.Naval or ECombatKind.NavalBombing;

	/// <summary>A campaign at sea as grouped, before it is named or counted.</summary>
	public sealed class CSeaGroup
	{
		/// <summary>Its id: the number of its first battle.</summary>
		public required int Id { get; init; }

		/// <summary>The hour its first battle began.</summary>
		public required long Opened { get; init; }

		/// <summary>Its battles, each by its number, in the order they began.</summary>
		public List<int> Battles { get; } = new();

		/// <summary>Its battles' engagements at sea of the war, in the order they began.</summary>
		public List<CWikiRecord.CEngagement> Engagements { get; } = new();

		/// <summary>The convoy raids counted in it, each a row of <c>convoy_raid</c>, in the order of the rows.</summary>
		public List<int> Raids { get; } = new();
	}

	/// <summary>A war's battles at sea grouped: those that joined each campaign on land, by its id, and the campaigns at sea, every one however small.</summary>
	public sealed class CGrouped
	{
		public Dictionary<int, List<int>> Joined { get; } = new();

		public List<CSeaGroup> AtSea { get; } = new();

		/// <summary>The battles at sea that joined no campaign on land.</summary>
		public int Unjoined { get; set; }
	}

	/// <summary>A battle as it is placed: where, when, and its engagements' starts with the furthest end by each.</summary>
	private sealed class CBattle
	{
		public required int Id { get; init; }
		public required int Province { get; init; }
		public required int X { get; init; }
		public required int Y { get; init; }
		public required long Start { get; init; }
		public required long End { get; init; }
		public required long[] Starts { get; init; }
		public required long[] FurthestEnds { get; init; }
		public CWikiCampaignGrouping.CGroup? Land { get; set; }
		public CSeaGroup? Sea { get; set; }

		/// <summary>The last hour it was fought by an hour, as known then (<c>CWikiCampaignGrouping</c>'s rule); long.MinValue where none had begun.</summary>
		public long FoughtBy(long hour)
		{
			int i = Array.BinarySearch(Starts, hour);
			if (i >= 0)
			{
				while (i + 1 < Starts.Length && Starts[i + 1] == hour)
				{
					i++;
				}
			}
			else
			{
				i = ~i - 1;
			}
			return i < 0 ? long.MinValue : Math.Min(FurthestEnds[i], hour);
		}
	}

	/// <summary>Some engagements as battles, each by its number, its province's centre kept on it.</summary>
	private static Dictionary<int, CBattle> Battles(CWikiRecord r, IEnumerable<CWikiRecord.CEngagement> engagements)
	{
		CGameState state = r.State;
		var byBattle = new Dictionary<int, List<(long Start, long End)>>();
		foreach (CWikiRecord.CEngagement e in engagements)
		{
			int battle = r.BattleOf(e.Number);
			(byBattle.TryGetValue(battle, out var list) ? list : byBattle[battle] = new List<(long Start, long End)>()).Add((e.Start, e.End));
		}
		var battles = new Dictionary<int, CBattle>(byBattle.Count);
		foreach ((int id, var list) in byBattle)
		{
			list.Sort();
			var starts = new long[list.Count];
			var furthest = new long[list.Count];
			long most = long.MinValue;
			for (int i = 0; i < list.Count; i++)
			{
				starts[i] = list[i].Start;
				most = Math.Max(most, list[i].End);
				furthest[i] = most;
			}
			int province = r.Eng(id).Province;
			bool known = province > 0 && province < state.Provinces.Count;
			battles[id] = new CBattle
			{
				Id = id, Province = province, X = known ? state.Province(province).CentreX : 0, Y = known ? state.Province(province).CentreY : 0,
				Start = starts[0], End = most, Starts = starts, FurthestEnds = furthest,
			};
		}
		return battles;
	}

	/// <summary>
	/// The size of the piece of land each province is on - the land provinces reached from it through land provinces it
	/// touches - by its id; 0 for a sea zone or a province the game does not hold. Worked out once a record
	/// (<see cref="CWikiRecord.LandPieces"/>).
	/// </summary>
	public static int[] LandPieces(CGameState state)
	{
		int n = state.Provinces.Count;
		var piece = new int[n];
		Array.Fill(piece, -1);
		var sizes = new List<int>();
		var stack = new Stack<int>();
		for (int id = 1; id < n; id++)
		{
			if (piece[id] >= 0 || state.Province(id).IsSea)
			{
				continue;
			}
			int number = sizes.Count, size = 0;
			piece[id] = number;
			stack.Push(id);
			while (stack.Count > 0)
			{
				int at = stack.Pop();
				size++;
				foreach (int next in state.Province(at).Neighbours)
				{
					if (next > 0 && next < n && piece[next] < 0 && !state.Province(next).IsSea)
					{
						piece[next] = number;
						stack.Push(next);
					}
				}
			}
			sizes.Add(size);
		}
		var sized = new int[n];
		for (int id = 1; id < n; id++)
		{
			sized[id] = piece[id] >= 0 ? sizes[piece[id]] : 0;
		}
		return sized;
	}

	/// <summary>
	/// A war's battles at sea grouped (see the class), from its campaigns on land, every one however small, with their
	/// engagements, and its engagements at sea in the order they began.
	/// </summary>
	public static CGrouped Of(CWikiRecord r, int war, IReadOnlyList<CWikiCampaignGrouping.CGroup> land, IReadOnlyList<CWikiRecord.CEngagement> sea)
	{
		CGameState state = r.State;
		int width = state.MapWidth > 0 ? state.MapWidth : r.Map?.Width ?? 0;
		var grouped = new CGrouped();
		// Only a battle fought in a sea zone is at sea.
		var atSea = sea.Where(e => e.Province > 0 && e.Province < state.Provinces.Count && state.Province(e.Province).IsSea).ToList();
		if (atSea.Count == 0)
		{
			return grouped;
		}
		Dictionary<int, CBattle> seaBattles = Battles(r, atSea);
		var order = seaBattles.Values.OrderBy(b => b.Start).ThenBy(b => b.Id).ToList();

		// The campaigns on land: each battle of each, by its province in the order they began; how many each had begun by an
		// hour; and from when each was amphibious.
		var rest = new List<CBattle>();
		if (land.Count > 0)
		{
			Dictionary<int, CBattle> landBattles = Battles(r, land.SelectMany(g => g.Engagements));
			var byProvince = new Dictionary<int, List<CBattle>>();
			var starts = new Dictionary<CWikiCampaignGrouping.CGroup, long[]>();
			foreach (CWikiCampaignGrouping.CGroup g in land)
			{
				var begun = new long[g.Battles.Count];
				for (int i = 0; i < g.Battles.Count; i++)
				{
					CBattle b = landBattles[g.Battles[i]];
					b.Land = g;
					begun[i] = b.Start;
					(byProvince.TryGetValue(b.Province, out var list) ? list : byProvince[b.Province] = new List<CBattle>()).Add(b);
				}
				starts[g] = begun;
			}
			foreach (var list in byProvince.Values)
			{
				list.Sort((a, b) => a.Start != b.Start ? a.Start.CompareTo(b.Start) : a.Id.CompareTo(b.Id));
			}
			Dictionary<CWikiCampaignGrouping.CGroup, long> amphibious = Amphibious(r, war, land, landBattles, width);
			foreach (CBattle s in order)
			{
				long t = s.Start;
				CWikiCampaignGrouping.CGroup? best = null;
				long bestKm = long.MaxValue;
				foreach (int beside in state.Province(s.Province).Neighbours)
				{
					if (!byProvince.TryGetValue(beside, out var there))
					{
						continue;
					}
					long km = CMapDistance.WholeRoot(Squared(s, there[0], width));
					// Its battles begun by the hour, the latest first, back to a year before: no campaign opened earlier is open.
					int i = UpperBound(there, t) - 1;
					for (; i >= 0 && there[i].Start >= t - YearHours; i--)
					{
						CBattle q = there[i];
						CWikiCampaignGrouping.CGroup g = q.Land!;
						if (q.FoughtBy(t) < t - GapHours || t - g.Opened > YearHours || g.Closed < t
							|| !amphibious.TryGetValue(g, out long from) || from > t || Begun(starts[g], t) < LeastLandBattles)
						{
							continue;
						}
						if (best is null || km < bestKm || (km == bestKm && g.Id < best.Id))
						{
							best = g;
							bestKm = km;
						}
					}
				}
				if (best is null)
				{
					rest.Add(s);
					continue;
				}
				(grouped.Joined.TryGetValue(best.Id, out var joined) ? joined : grouped.Joined[best.Id] = new List<int>()).Add(s.Id);
			}
		}
		else
		{
			rest.AddRange(order);
		}
		grouped.Unjoined = rest.Count;

		// The rest chained into campaigns at sea, as battles on land are: the nearest battle at sea fought in the last sixty
		// days, of a campaign opened within a year; of two as near - whole kilometres - the lower id.
		long seaReach = (ReachKm + 1) * (ReachKm + 1);
		int columns = width > 0 ? width / Square : 0;
		var recent = new Dictionary<long, List<CBattle>>();
		foreach (CBattle b in rest)
		{
			long t = b.Start;
			CSeaGroup? best = null;
			long bestKm = long.MaxValue;
			foreach (long square in Around(b, width, columns))
			{
				if (!recent.TryGetValue(square, out var near))
				{
					continue;
				}
				int kept = 0;
				for (int i = 0; i < near.Count; i++)
				{
					CBattle q = near[i];
					if (q.End < t - GapHours)
					{
						continue;
					}
					near[kept++] = q;
					long squared = Squared(q, b, width);
					if (squared >= seaReach || t - q.Sea!.Opened > YearHours || q.FoughtBy(t) < t - GapHours)
					{
						continue;
					}
					long km = CMapDistance.WholeRoot(squared);
					if (best is null || km < bestKm || (km == bestKm && q.Sea.Id < best.Id))
					{
						best = q.Sea;
						bestKm = km;
					}
				}
				near.RemoveRange(kept, near.Count - kept);
			}
			if (best is null)
			{
				best = new CSeaGroup { Id = b.Id, Opened = t };
				grouped.AtSea.Add(best);
			}
			best.Battles.Add(b.Id);
			b.Sea = best;
			long own = Key(ColumnOf(b.X, width, columns), Math.Max(0, b.Y) / Square);
			(recent.TryGetValue(own, out var here) ? here : recent[own] = new List<CBattle>()).Add(b);
		}
		foreach (CWikiRecord.CEngagement e in atSea)
		{
			if (seaBattles[r.BattleOf(e.Number)].Sea is { } g)
			{
				g.Engagements.Add(e);
			}
		}
		return grouped;
	}

	/// <summary>
	/// Whether a campaign at sea of so many battles is listed among its war's: ten battles, as on land, or a quarter of the
	/// war's battles at sea that joined no campaign on land and <see cref="LeastQuarterListed"/> at least.
	/// </summary>
	public static bool Listed(int battles, int ofWar) => battles >= 10 || (battles >= LeastQuarterListed && battles * 4 >= ofWar);

	/// <summary>
	/// The convoy raids of a war counted in its listed campaigns at sea, each in the campaign of the nearest battle at sea
	/// within <see cref="ReachKm"/>, begun by the raid's hour and fought within the <see cref="GapHours"/> before it - of two
	/// as near, the lower id. A raid opens no campaign and keeps none open; one near none is counted in none.
	/// </summary>
	public static void CountRaids(CWikiRecord r, int war, IReadOnlyList<CSeaGroup> listed)
	{
		if (listed.Count == 0)
		{
			return;
		}
		CGameState state = r.State;
		int width = state.MapWidth > 0 ? state.MapWidth : r.Map?.Width ?? 0;
		int columns = width > 0 ? width / Square : 0;
		Dictionary<int, CBattle> battles = Battles(r, listed.SelectMany(g => g.Engagements));
		foreach (CSeaGroup g in listed)
		{
			foreach (int id in g.Battles)
			{
				battles[id].Sea = g;
			}
		}
		// The battles put in their squares as the raids' hours reach their starts, and dropped once they ended more than the
		// gap before: the raids are taken in the order of their hours.
		var coming = battles.Values.OrderBy(b => b.Start).ThenBy(b => b.Id).ToList();
		int next = 0;
		var squares = new Dictionary<long, List<CBattle>>();
		long seaReach = (ReachKm + 1) * (ReachKm + 1);
		CPlaythroughTable raids = r.T("convoy_raid");
		int provinceColumn = CWikiRecord.C(raids, "province");
		// Each raid's zone as a place, and the squares about it, made once a zone.
		var places = new Dictionary<int, (CBattle Place, List<long> Around)>();
		// Raids in one zone in one hour are counted alike: the campaign found for the first is kept for the others.
		var found = new Dictionary<int, CSeaGroup?>();
		long foundAt = long.MinValue;
		foreach (int row in raids.Where(CWikiRecord.C(raids, "war"), war).OrderBy(row => raids.Hours[row]).ThenBy(row => row))
		{
			int province = raids[row, provinceColumn];
			if (province <= 0 || province >= state.Provinces.Count)
			{
				continue;
			}
			long hour = raids.Hours[row];
			if (hour != foundAt)
			{
				found.Clear();
				foundAt = hour;
			}
			else if (found.TryGetValue(province, out CSeaGroup? same))
			{
				same?.Raids.Add(row);
				continue;
			}
			for (; next < coming.Count && coming[next].Start <= hour; next++)
			{
				CBattle b = coming[next];
				long own = Key(ColumnOf(b.X, width, columns), Math.Max(0, b.Y) / Square);
				(squares.TryGetValue(own, out var here) ? here : squares[own] = new List<CBattle>()).Add(b);
			}
			if (!places.TryGetValue(province, out var at))
			{
				CProvince p = state.Province(province);
				var place = new CBattle { Id = 0, Province = province, X = p.CentreX, Y = p.CentreY, Start = 0, End = 0, Starts = Array.Empty<long>(), FurthestEnds = Array.Empty<long>() };
				places[province] = at = (place, Around(place, width, columns));
			}
			CBattle raid = at.Place;
			CSeaGroup? best = null;
			// The nearest so far in whole kilometres, and the square below which another is as near or nearer: a root is taken
			// only of one that may be.
			long bestKm = long.MaxValue, below = seaReach;
			foreach (long square in at.Around)
			{
				if (!squares.TryGetValue(square, out var near))
				{
					continue;
				}
				int kept = 0;
				for (int i = 0; i < near.Count; i++)
				{
					if (near[i].End >= hour - GapHours)
					{
						near[kept++] = near[i];
					}
				}
				near.RemoveRange(kept, near.Count - kept);
				foreach (CBattle q in near)
				{
					long squared = Squared(q, raid, width);
					if (squared >= below || q.FoughtBy(hour) < hour - GapHours)
					{
						continue;
					}
					long km = CMapDistance.WholeRoot(squared);
					if (best is null || km < bestKm || (km == bestKm && q.Sea!.Id < best.Id))
					{
						best = q.Sea;
						bestKm = km;
						below = (km + 1) * (km + 1);
					}
				}
			}
			best?.Raids.Add(row);
			found[province] = best;
		}
		foreach (CSeaGroup g in listed)
		{
			g.Raids.Sort();
		}
	}

	/// <summary>
	/// From when each campaign on land was amphibious, by the hour; none for one that never was. An island's from its
	/// opening; else from a landing on its own land - its key's - from <see cref="LandingBeforeHours"/> before it opened and
	/// a year after at most, within <see cref="LandingReachKm"/> of a battle of it begun by the later of the landing and its
	/// opening, from that hour.
	/// </summary>
	private static Dictionary<CWikiCampaignGrouping.CGroup, long> Amphibious(CWikiRecord r, int war, IReadOnlyList<CWikiCampaignGrouping.CGroup> land,
		Dictionary<int, CBattle> battles, int width)
	{
		CGameState state = r.State;
		int[] pieces = r.LandPieces;
		var from = new Dictionary<CWikiCampaignGrouping.CGroup, long>();
		var byLand = new Dictionary<string, List<CWikiCampaignGrouping.CGroup>>();
		foreach (CWikiCampaignGrouping.CGroup g in land)
		{
			int first = battles[g.Battles[0]].Province;
			if (first > 0 && first < pieces.Length && pieces[first] > 0 && pieces[first] < IslandProvinces)
			{
				from[g] = g.Opened;
			}
			string key = g.Land + "/" + g.Continent;
			(byLand.TryGetValue(key, out var list) ? list : byLand[key] = new List<CWikiCampaignGrouping.CGroup>()).Add(g);
		}
		CPlaythroughTable carried = r.T("unit_carried");
		int landingColumn = CWikiRecord.C(carried, "landing"), provinceColumn = CWikiRecord.C(carried, "province");
		Func<int, string>? landOf = null;
		long reach = (LandingReachKm + 1) * (LandingReachKm + 1);
		for (int row = 0; row < carried.Count; row++)
		{
			int province = carried[row, provinceColumn];
			if (carried[row, landingColumn] != 1 || province <= 0 || province >= state.Provinces.Count || state.Province(province).IsSea)
			{
				continue;
			}
			long hour = carried.Hours[row];
			landOf ??= CWikiCampaignGrouping.Lands(r, war, CWikiCampaignGrouping.WarBegan(r, war, land.Min(g => g.Opened)));
			if (!byLand.TryGetValue(landOf(province), out var groups))
			{
				continue;
			}
			CProvince ashore = state.Province(province);
			foreach (CWikiCampaignGrouping.CGroup g in groups)
			{
				if (hour < g.Opened - LandingBeforeHours || hour > g.Opened + YearHours || (from.TryGetValue(g, out long already) && already <= Math.Max(hour, g.Opened)))
				{
					continue;
				}
				long at = Math.Max(hour, g.Opened);
				foreach (int id in g.Battles)
				{
					CBattle b = battles[id];
					if (b.Start > at)
					{
						break;
					}
					if (b.Province > 0 && b.Province < state.Provinces.Count && CMapDistance.Squared(state.Province(b.Province), ashore, width) < reach)
					{
						from[g] = at;
						break;
					}
				}
			}
		}
		return from;
	}

	/// <summary>How many of some hours, ascending, are at or before an hour.</summary>
	private static int Begun(long[] hours, long hour)
	{
		int i = Array.BinarySearch(hours, hour);
		if (i < 0)
		{
			return ~i;
		}
		while (i + 1 < hours.Length && hours[i + 1] == hour)
		{
			i++;
		}
		return i + 1;
	}

	/// <summary>How many of some battles, in the order they began, began at or before an hour.</summary>
	private static int UpperBound(List<CBattle> battles, long hour)
	{
		int lo = 0, hi = battles.Count;
		while (lo < hi)
		{
			int mid = (lo + hi) / 2;
			if (battles[mid].Start <= hour)
			{
				lo = mid + 1;
			}
			else
			{
				hi = mid;
			}
		}
		return lo;
	}

	/// <summary>A battle's column of squares: the map's last the wider, so that the seam's two sides are neighbours; one where the map is too narrow for three.</summary>
	private static int ColumnOf(int x, int width, int columns) =>
		width <= 0 ? Math.Max(0, x) / Square : columns >= 3 ? Math.Min(Math.Max(0, x) / Square, columns - 1) : 0;

	private static long Key(int column, int row) => ((long)(column & 0xFFFFF) << 20) | (long)(row & 0xFFFFF);

	/// <summary>The squares of a battle and the eight about it, round the seam where the map wraps.</summary>
	private static List<long> Around(CBattle b, int width, int columns)
	{
		int column = ColumnOf(b.X, width, columns), row = Math.Max(0, b.Y) / Square;
		var keys = new List<long>(9);
		var seen = new List<int>(3);
		foreach (int step in new[] { -1, 0, 1 })
		{
			int c = width > 0 ? (columns >= 3 ? (column + step + columns) % columns : 0) : column + step;
			if (c < 0 || seen.Contains(c))
			{
				continue;
			}
			seen.Add(c);
			for (int up = row - 1; up <= row + 1; up++)
			{
				if (up >= 0)
				{
					keys.Add(Key(c, up));
				}
			}
		}
		return keys;
	}

	/// <summary>The square of the game's distance between two battles' places, from their centres, the short way round the map.</summary>
	private static long Squared(CBattle a, CBattle b, int width)
	{
		long across = Math.Abs((long)a.X - b.X), up = (long)a.Y - b.Y;
		if (width > 0 && across > width / 2)
		{
			across = width - across;
		}
		return (across * across + up * up) * 16;
	}
}
