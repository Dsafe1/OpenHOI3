using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// How a war's land battles fall into campaigns (<c>docs/mechanics/wiki.md</c>, section 2, <i>A war's campaigns</i>): a
/// series of battles in one delimited area, as an encyclopedia's campaign is. The battles are taken in the order they
/// began, and each joins the campaign of the nearest battle fought on the same <b>land</b> - the country that owned its
/// province as the war began, and the province's continent - within <see cref="ReachKm"/> by the game's own distance,
/// fought within the last <see cref="GapHours"/>. A campaign takes no battle a year after it opened
/// (<see cref="YearHours"/>), nor after its land's country surrendered in the war. A battle near none joins a campaign of
/// its land opened in the last <see cref="JoinHours"/> within <see cref="JoinReachKm"/> of one of its battles - an
/// invasion opened on several fronts at once - and else opens a campaign of its own, whose id is its number. In a civil
/// war - both leaders' capitals holding the same of the two leaders' cores (<see cref="SharedCores"/>) - the land either
/// leader owned that holds one of those cores is one land. Everything else a battle is placed by was so as it began, so a
/// campaign only grows and closes: the record cut at any hour gives each battle begun by then the campaign the whole
/// record gives it. The cores are the game's as they stand, the record keeping none of the past, so a civil war's two
/// lands are one from when its leaders' capitals hold the same of their cores - the base game's Spain only once the war
/// is over, its Republic's cores gone.
/// </summary>
public static class CWikiCampaignGrouping
{
	/// <summary>A battle joins a campaign of a battle fought within this many hours before it.</summary>
	public const long GapHours = 60 * CGameState.HoursPerDay;

	/// <summary>A campaign takes no battle begun this long after its first.</summary>
	public const long YearHours = 365 * CGameState.HoursPerDay;

	/// <summary>A battle near none joins a campaign of its land opened within this many hours before it.</summary>
	public const long JoinHours = 14 * CGameState.HoursPerDay;

	/// <summary>The farthest from a battle of a campaign, in the game's kilometres, that a battle joins it.</summary>
	public const long ReachKm = 600;

	/// <summary>The farthest from any battle of a campaign opened within <see cref="JoinHours"/> that a battle near none joins it.</summary>
	public const long JoinReachKm = 2 * ReachKm;

	/// <summary>
	/// The side of the squares of the map battles are kept in, in its pixels: past the reach - four kilometres a pixel - so
	/// that two battles within it are in the same square or two beside each other.
	/// </summary>
	private const int Square = (int)(ReachKm / 4) + 1;

	/// <summary>A campaign as grouped, before it is named or counted.</summary>
	public sealed class CGroup
	{
		/// <summary>Its id: the number of its first battle.</summary>
		public required int Id { get; init; }

		/// <summary>
		/// The country whose land it was fought on as the war began - a civil war's two leaders joined by "+", "SPA+SPR" -
		/// and "" for land of no country's.
		/// </summary>
		public required string Land { get; init; }

		/// <summary>The continent of its land, by its key in <c>map/continent.txt</c>; "" for none.</summary>
		public required string Continent { get; init; }

		/// <summary>The hour its first battle began.</summary>
		public required long Opened { get; init; }

		/// <summary>The hour its land's country surrendered in the war after it opened, which closed it; long.MaxValue for none.</summary>
		public required long Closed { get; init; }

		/// <summary>Its battles, each by its number, in the order they began.</summary>
		public List<int> Battles { get; } = new();

		/// <summary>Its battles' land engagements of the war, in the order they began.</summary>
		public List<CWikiRecord.CEngagement> Engagements { get; } = new();
	}

	/// <summary>A battle as the grouping places it: where, when, and its engagements' starts with the furthest end by each.</summary>
	private sealed class CBattle
	{
		public required int Id { get; init; }
		public required int Province { get; init; }
		public required int X { get; init; }
		public required int Y { get; init; }
		public required long Start { get; init; }
		public required long End { get; init; }
		public required string Land { get; init; }
		public required int LandNumber { get; init; }
		public required long[] Starts { get; init; }
		public required long[] FurthestEnds { get; init; }
		public CGroup? Group { get; set; }

		/// <summary>
		/// The last hour it was fought by an hour, as known then: the furthest end of its engagements begun by then, no later
		/// than the hour; long.MinValue where none had begun.
		/// </summary>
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

	/// <summary>
	/// A war's campaigns, every one however small, in the order they opened, from its land engagements in the order they
	/// began.
	/// </summary>
	public static List<CGroup> Of(CWikiRecord r, int war, IReadOnlyList<CWikiRecord.CEngagement> engagements)
	{
		CGameState state = r.State;
		int width = state.MapWidth > 0 ? state.MapWidth : r.Map?.Width ?? 0;
		// Each battle's engagements' starts and ends.
		var byBattle = new Dictionary<int, List<(long Start, long End)>>();
		var battleOf = new int[engagements.Count];
		for (int i = 0; i < engagements.Count; i++)
		{
			CWikiRecord.CEngagement e = engagements[i];
			int battle = r.BattleOf(e.Number);
			battleOf[i] = battle;
			(byBattle.TryGetValue(battle, out var list) ? list : byBattle[battle] = new List<(long Start, long End)>()).Add((e.Start, e.End));
		}
		var groups = new List<CGroup>();
		if (byBattle.Count == 0)
		{
			return groups;
		}

		// The land of a province: its owner as the war began, and its continent - a civil war's leaders' shared land one.
		Func<int, string> LandOf = Lands(r, war, WarBegan(r, war, engagements.Min(e => e.Start)));

		// Each battle where it was fought - its province's centre kept on it, a land a number - and when.
		var landNumbers = new Dictionary<string, int>();
		var battles = new List<CBattle>(byBattle.Count);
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
			string land = LandOf(province);
			if (!landNumbers.TryGetValue(land, out int number))
			{
				landNumbers[land] = number = landNumbers.Count;
			}
			battles.Add(new CBattle
			{
				Id = id, Province = province, X = known ? state.Province(province).CentreX : 0, Y = known ? state.Province(province).CentreY : 0,
				Start = starts[0], End = most, Land = land, LandNumber = number, Starts = starts, FurthestEnds = furthest,
			});
		}
		battles.Sort((a, b) => a.Start != b.Start ? a.Start.CompareTo(b.Start) : a.Id.CompareTo(b.Id));

		// When each country surrendered in the war, in order.
		var surrendered = new Dictionary<string, List<long>>();
		foreach ((long hour, string country, _, _) in CWikiSettlement.Surrenders(r, war))
		{
			(surrendered.TryGetValue(country, out var hours) ? hours : surrendered[country] = new List<long>()).Add(hour);
		}
		long ClosedAfter(string land, long opened)
		{
			long closed = long.MaxValue;
			foreach (string country in land.Split('+'))
			{
				if (surrendered.TryGetValue(country, out var hours))
				{
					foreach (long hour in hours)
					{
						if (hour >= opened && hour < closed)
						{
							closed = hour;
						}
					}
				}
			}
			return closed;
		}

		long reach = (ReachKm + 1) * (ReachKm + 1), joinReach = (JoinReachKm + 1) * (JoinReachKm + 1);
		static bool Open(CGroup g, long hour) => hour - g.Opened <= YearHours && g.Closed >= hour;
		// The battles that may still be fought, by land - a battle joins only its own land's - in squares of the map a reach
		// wide, so that a battle is set only against those of its own square and the eight about it; the map's last column
		// of squares is the wider, so that the seam's two sides are neighbours too. Where the map is too narrow for three,
		// one column; where it does not wrap, the squares go on.
		int columns = width > 0 ? width / Square : 0;
		int ColumnOf(int x) => width <= 0 ? Math.Max(0, x) / Square : columns >= 3 ? Math.Min(Math.Max(0, x) / Square, columns - 1) : 0;
		long Key(int land, int column, int row) => ((long)land << 40) | ((long)(column & 0xFFFFF) << 20) | (long)(row & 0xFFFFF);
		var recent = new Dictionary<long, List<CBattle>>();
		var young = new Dictionary<string, List<CGroup>>();
		var members = new Dictionary<CGroup, List<CBattle>>();
		var around = new List<int>(3);
		foreach (CBattle b in battles)
		{
			long t = b.Start;
			int column = ColumnOf(b.X), row = Math.Max(0, b.Y) / Square;
			around.Clear();
			foreach (int step in new[] { -1, 0, 1 })
			{
				int c = width > 0 ? (columns >= 3 ? (column + step + columns) % columns : 0) : column + step;
				if (c >= 0 && !around.Contains(c))
				{
					around.Add(c);
				}
			}
			// The nearest battle fought in the last sixty days, of an open campaign; the lower id of two as near - near as the
			// game measures, whole kilometres rounded down. Its kilometres' squares from and to are kept, so that a root is taken
			// only of one nearer.
			CGroup? best = null;
			long bestFrom = 0, bestTo = reach;
			foreach (int c in around)
			{
				for (int up = row - 1; up <= row + 1; up++)
				{
					if (up < 0 || !recent.TryGetValue(Key(b.LandNumber, c, up), out var near))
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
						if (squared >= bestTo)
						{
							continue;
						}
						CGroup g = q.Group!;
						bool nearer = best is null || squared < bestFrom;
						if ((!nearer && g.Id >= best!.Id) || !Open(g, t) || q.FoughtBy(t) < t - GapHours)
						{
							continue;
						}
						best = g;
						if (nearer)
						{
							long km = CMapDistance.WholeRoot(squared);
							(bestFrom, bestTo) = (km * km, (km + 1) * (km + 1));
						}
					}
					near.RemoveRange(kept, near.Count - kept);
				}
			}
			// Near none: a campaign of its land opened lately, within reach of one of its battles - the first opened.
			if (best is null && young.TryGetValue(b.Land, out var lately))
			{
				foreach (CGroup g in lately)
				{
					if (t - g.Opened <= JoinHours && Open(g, t) && (best is null || g.Opened < best.Opened || (g.Opened == best.Opened && g.Id < best.Id))
						&& members[g].Any(m => Squared(m, b, width) < joinReach))
					{
						best = g;
					}
				}
			}
			if (best is null)
			{
				string land = b.Land[..b.Land.LastIndexOf('/')];
				best = new CGroup { Id = b.Id, Land = land, Continent = b.Land[(b.Land.LastIndexOf('/') + 1)..], Opened = t, Closed = ClosedAfter(land, t) };
				groups.Add(best);
				members[best] = new List<CBattle>();
				if (!young.TryGetValue(b.Land, out var opened))
				{
					young[b.Land] = opened = new List<CGroup>();
				}
				opened.RemoveAll(g => t - g.Opened > JoinHours);
				opened.Add(best);
			}
			best.Battles.Add(b.Id);
			members[best].Add(b);
			b.Group = best;
			long square = Key(b.LandNumber, column, row);
			if (!recent.TryGetValue(square, out var here))
			{
				recent[square] = here = new List<CBattle>();
			}
			here.Add(b);
		}
		var groupOf = battles.ToDictionary(b => b.Id, b => b.Group!);
		for (int i = 0; i < engagements.Count; i++)
		{
			groupOf[battleOf[i]].Engagements.Add(engagements[i]);
		}
		return groups;
	}

	/// <summary>
	/// Campaigns by the continent of their land, each continent where its first was, in the order given: how a war's page
	/// and box group them where it was fought on more than one.
	/// </summary>
	public static List<(string Continent, List<CWikiCampaign> Campaigns)> ByContinent(IEnumerable<CWikiCampaign> campaigns)
	{
		var groups = new List<(string Continent, List<CWikiCampaign> Campaigns)>();
		foreach (CWikiCampaign c in campaigns)
		{
			string key = c.AtSea ? AtSea : c.Continent;
			int at = groups.FindIndex(g => g.Continent == key);
			if (at < 0)
			{
				groups.Add((key, new List<CWikiCampaign>()));
				at = groups.Count - 1;
			}
			groups[at].Campaigns.Add(c);
		}
		// The campaigns at sea last, as an encyclopedia's box puts its "other campaigns" after its theatres.
		return groups.OrderBy(g => g.Continent == AtSea ? 1 : 0).ToList();
	}

	/// <summary>The key <see cref="ByContinent"/> groups the campaigns at sea under, which no continent of <c>map/continent.txt</c> can be.</summary>
	public const string AtSea = "\u0001sea";

	/// <summary>
	/// A continent's name over a war's campaigns on it: "Europe"; those on land of no continent's "Elsewhere"; the campaigns
	/// at sea "At sea".
	/// </summary>
	public static string ContinentHeading(CWikiRecord r, string continent) => continent == AtSea
		? r.Words.Text("WIKI_CAMPAIGNS_AT_SEA", "At sea")
		: CWikiProvinceRegions.ContinentName(r, continent) is { Length: > 0 } name ? name : r.Words.Text("WIKI_CAMPAIGNS_ELSEWHERE", "Elsewhere");

	/// <summary>
	/// The square of the distance between two battles' provinces as <see cref="CMapDistance.Squared"/> measures it - four
	/// times the pixels between their centres, the short way round the map - from the centres kept on them.
	/// </summary>
	private static long Squared(CBattle a, CBattle b, int width)
	{
		long across = Math.Abs((long)a.X - b.X), up = (long)a.Y - b.Y;
		if (width > 0 && across > width / 2)
		{
			across = width - across;
		}
		return (across * across + up * up) * 16;
	}

	/// <summary>
	/// Each province's land in a war, as a campaign is keyed by it: "owner/continent", the owner as the war began - a civil
	/// war's two leaders joined by "+" where the province holds one of the cores they share (<see cref="SharedCores"/>) - and
	/// "/" for a province the game does not hold. Each worked out once, when first asked.
	/// </summary>
	public static Func<int, string> Lands(CWikiRecord r, int war, long began)
	{
		CGameState state = r.State;
		CPlaythroughTable owners = r.Full("province_owner");
		(string attacker, string defender) = Leaders(r, war);
		List<string> shared = SharedCores(state, attacker, defender);
		var lands = new Dictionary<int, string>();
		return province =>
		{
			if (lands.TryGetValue(province, out string? known))
			{
				return known;
			}
			if (province <= 0 || province >= state.Provinces.Count)
			{
				return lands[province] = "/";
			}
			CProvince p = state.Province(province);
			string owner = CWikiBattleLands.OwnerAsBegan(r, owners, province, began);
			if (shared.Count > 0 && (owner == attacker || owner == defender) && shared.Any(core => HasCore(p, core)))
			{
				owner = string.CompareOrdinal(attacker, defender) < 0 ? attacker + "+" + defender : defender + "+" + attacker;
			}
			return lands[province] = owner + "/" + p.Continent;
		};
	}

	/// <summary>The hour a war began: its first country's joining as the record told it, else its first battle's.</summary>
	public static long WarBegan(CWikiRecord r, int war, long firstBattle)
	{
		CPlaythroughTable sides = r.T("war_side");
		long began = long.MaxValue;
		foreach (int row in sides.Where(CWikiRecord.C(sides, "war"), war))
		{
			began = Math.Min(began, sides.Hours[row]);
		}
		return began == long.MaxValue ? firstBattle : began;
	}

	/// <summary>
	/// A war's two leaders: the first country the record told joining each side - who declared it and on whom - else the
	/// first of each of the game's sides.
	/// </summary>
	public static (string Attacker, string Defender) Leaders(CWikiRecord r, int war)
	{
		CPlaythroughTable sides = r.T("war_side");
		string attacker = "", defender = "";
		foreach (int row in sides.Where(CWikiRecord.C(sides, "war"), war))
		{
			if (sides[row, CWikiRecord.C(sides, "joined")] != 1)
			{
				continue;
			}
			string tag = r.Text(sides[row, CWikiRecord.C(sides, "country")]);
			if (sides[row, CWikiRecord.C(sides, "attacking")] == 1)
			{
				attacker = attacker.Length > 0 ? attacker : tag;
			}
			else
			{
				defender = defender.Length > 0 ? defender : tag;
			}
		}
		if (war >= 1 && war <= r.State.Wars.Count)
		{
			var game = r.State.Wars[war - 1];
			attacker = attacker.Length > 0 ? attacker : game.Attackers.Count > 0 ? game.Attackers[0].Value : "";
			defender = defender.Length > 0 ? defender : game.Defenders.Count > 0 ? game.Defenders[0].Value : "";
		}
		return (attacker, defender);
	}

	/// <summary>
	/// The cores a civil war's two leaders share, as the cores stand: of the two leaders' cores, those both leaders'
	/// capitals hold - where each capital holds the same of them, so that the two are one country's land - in tag order;
	/// none for a war that is not one. An invader's claim on its victim's capital, the victim's own core there and none of
	/// its on the invader's, makes none.
	/// </summary>
	public static List<string> SharedCores(CGameState state, string attacker, string defender)
	{
		List<string>? LeadersAtCapital(string of) => of.Length > 0 && state.Country(new CCountryTag(of)) is { Capital: > 0 } country && country.Capital < state.Provinces.Count
			? state.Province(country.Capital).Cores.Select(t => t.Value).Where(t => t == attacker || t == defender).Distinct().OrderBy(t => t, StringComparer.Ordinal).ToList()
			: null;
		if (attacker == defender || LeadersAtCapital(attacker) is not { Count: > 0 } one || LeadersAtCapital(defender) is not { } other || !one.SequenceEqual(other))
		{
			return new List<string>();
		}
		return one;
	}

	private static bool HasCore(CProvince province, string tag)
	{
		foreach (CCountryTag core in province.Cores)
		{
			if (core.Value == tag)
			{
				return true;
			}
		}
		return false;
	}
}
