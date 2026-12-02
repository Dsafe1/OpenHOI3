using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Revolts;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// The playthrough record's encirclements (<c>docs/mechanics/playthrough.md</c>, section 2): looked at once a day. The
/// supply network's region groups - the land a country and those fighting beside it hold in one piece - make a holder's
/// land home where its group holds that holder's own acting capital. A pocket is a group that is no home, borders an enemy, holds land
/// divisions of its holders, and was cut out of a home: some of its land was home the day before, which keeps colonies,
/// islands and landings out. **It counts once it has lasted <see cref="LastsDays"/> days** - the front moving past a
/// division for a day or two is no pocket: till then it is followed and nothing told, and once it has, it is told from
/// the day it formed, with the divisions lost in it meanwhile. It keeps its number while it shares land with what it was
/// the day before, and ends when no group does: relieved, broken out of, destroyed or overrun - its land as it formed, at
/// its largest and last then written for its map (<c>pocket_province</c>). Reads the game and changes nothing - the network is the
/// game's own where it is current, else one made beside it, as a screen's look is (<see cref="CSupplyNetworks.Build"/>).
/// </summary>
public sealed class CPlaythroughPockets
{
	private readonly CPlaythroughTable _started, _ended, _unit, _province;
	private readonly Func<CCountryTag?, int> _tag;

	/// <summary>Days a pocket must last to count: a judgement on the game's pace, its pockets a week to weeks.</summary>
	public const int LastsDays = 7;

	/// <summary>
	/// An encirclement being followed: its number - 0 till it has lasted - its main holder, when it formed, its land and
	/// units as last seen; and, till it has lasted, what it was as it formed and the divisions lost in it meanwhile.
	/// </summary>
	public sealed class CPocket
	{
		public int Number { get; set; }
		public CCountryTag Country { get; init; }
		public long Started { get; init; }
		public HashSet<int> Provinces { get; set; } = new();
		public HashSet<int> Units { get; set; } = new();
		public long Men { get; set; }

		/// <summary>As it formed: its encircler, war, named province, land, divisions, men, and whether a port supplies it.</summary>
		public CCountryTag? Encircler { get; init; }
		public int War { get; init; }
		public int Named { get; init; }
		public int FirstProvinces { get; init; }
		public int FirstDivisions { get; init; }
		public long FirstMen { get; init; }
		public bool BySea { get; init; }

		/// <summary>Divisions lost in it before it counted: when, which, whose, why.</summary>
		public List<(long Hour, int Unit, CCountryTag Owner, int Reason)> Lost { get; } = new();

		/// <summary>Its land on the day it formed; empty for one read from a save made before it was kept.</summary>
		public HashSet<int> FormedLand { get; set; } = new();

		/// <summary>
		/// Its land on the day it held the most divisions - the first such day - with how many and the hour; empty for one
		/// read from a save made before it was kept, till the next look.
		/// </summary>
		public HashSet<int> LargestLand { get; set; } = new();
		public int LargestDivisions { get; set; }
		public long LargestHour { get; set; }

		/// <summary>
		/// A day's look at it: its land, divisions and men as they now stand, and its largest where it holds more divisions
		/// than it ever has - or where none is known, a save's from before it was kept.
		/// </summary>
		public void Saw(HashSet<int> land, HashSet<int> units, long men, long hour)
		{
			Provinces = land;
			Units = units;
			Men = men;
			if (LargestLand.Count == 0 || units.Count > LargestDivisions)
			{
				LargestLand = new HashSet<int>(land);
				LargestDivisions = units.Count;
				LargestHour = hour;
			}
		}

		/// <summary>
		/// Its land at each stage - <see cref="StageFormed"/>, <see cref="StageLargest"/>, <see cref="StageLast"/> - the hour
		/// it stood so and the divisions it held then, as it ends or stands at <paramref name="now"/>; where a save from
		/// before they were kept gave none, its land as it now stands, the formed at the hour it formed and the largest now.
		/// </summary>
		public (IReadOnlyCollection<int> Land, long Hour, int Divisions) Stage(int stage, long now) => stage switch
		{
			StageFormed => (FormedLand.Count > 0 ? FormedLand : Provinces, Started, FirstDivisions),
			StageLargest => LargestLand.Count > 0 ? (LargestLand, LargestHour, LargestDivisions) : (Provinces, now, Units.Count),
			_ => (Provinces, now, Units.Count),
		};
	}

	/// <summary>The stages a pocket's land is kept at (<c>pocket_province</c>'s stage): as it formed, at its largest, its last.</summary>
	public const int StageFormed = 0;
	public const int StageLargest = 1;
	public const int StageLast = 2;

	private readonly List<CPocket> _open = new();
	private readonly Dictionary<int, CPocket> _pocketOf = new();
	private readonly Dictionary<int, CPocket> _pocketOfUnit = new();
	private HashSet<int> _homeYesterday = new();
	private bool _reopened;

	public CPlaythroughPockets(Func<string, string, CPlaythroughTable> table, Func<CCountryTag?, int> tag)
	{
		_tag = tag;
		// Told as it has lasted: formed is the hour it formed, its figures what it was then.
		_started = table("pocket_started", "*pocket *$country *$encircler *war *province provinces divisions men by_sea formed");
		_ended = table("pocket_ended", "*pocket outcome provinces divisions men");
		_unit = table("pocket_unit", "*pocket *unit *$owner reason lost");
		// Written as it ends: its land at each stage - formed, largest, last - the hour it stood so and its divisions then.
		_province = table("pocket_province", "*pocket stage *province at divisions");
	}

	public int NextPocket { get; private set; } = 1;

	public IReadOnlyList<CPocket> Open => _open;

	/// <summary>The land that was home at the last look: what a new pocket must have been cut out of.</summary>
	public IReadOnlyCollection<int> HomeYesterday => _homeYesterday;

	public void Clear()
	{
		_open.Clear();
		_pocketOf.Clear();
		_pocketOfUnit.Clear();
		_homeYesterday = new HashSet<int>();
		_reopened = false;
		NextPocket = 1;
	}

	/// <summary>A save's pockets and home, read with the record; kept as the record starts again.</summary>
	public void Reopen(int nextPocket, IEnumerable<CPocket> open, IEnumerable<int> homeYesterday)
	{
		NextPocket = Math.Max(1, nextPocket);
		_open.Clear();
		_open.AddRange(open);
		_homeYesterday = new HashSet<int>(homeYesterday);
		_reopened = true;
		MapProvinces();
	}

	/// <summary>The record starting: its home as the game stands, unless a save gave it.</summary>
	public void Begin(CGameState state)
	{
		if (!_reopened)
		{
			Look(state, first: true);
		}
		_reopened = false;
	}

	/// <summary>
	/// Told as a unit leaves the game: a division among a pocket's at the last look, or standing in its land and of the
	/// trapped side - its holder's, or of a country not at war with it - was lost in it; an encircler's division lost
	/// attacking into it was not. One cut off falling back out of a province taken since stands in no land of the pocket's.
	/// </summary>
	public void UnitRemoved(CGameState state, CUnit unit, EUnitRemoval reason)
	{
		if (unit.Kind != EUnitKind.Division)
		{
			return;
		}
		if (_pocketOfUnit.TryGetValue(unit.Id, out CPocket? pocket)
			|| (_pocketOf.TryGetValue(unit.Location, out pocket) && Trapped(state, pocket, unit.Owner)))
		{
			if (pocket.Number == 0)
			{
				pocket.Lost.Add((state.TotalHours, unit.Id, unit.Owner, (int)reason));
			}
			else
			{
				_unit.Add(state.TotalHours, pocket.Number, unit.Id, _tag(unit.Owner), (int)reason, Hour(state.TotalHours));
			}
		}
	}

	/// <summary>
	/// Whether a division's owner is of a pocket's trapped side: its main holder, or a country not at war with it and no
	/// rising's - an ally beside it, not the encircler or one fighting beside the encircler.
	/// </summary>
	public static bool Trapped(CGameState state, CPocket pocket, CCountryTag owner) =>
		OfTrappedSide(owner, pocket.Country, other => CWarSides.Between(state, other, pocket.Country) is not null);

	/// <summary>
	/// The trapped side's rule, one for the record as it writes a loss and for the Wiki as it reads one: a division's
	/// owner is the pocket's main holder, or no rising's and not at war with the holder - the record asks the game, the
	/// Wiki the record's wars as they stood at the hour of the loss.
	/// </summary>
	public static bool OfTrappedSide(CCountryTag owner, CCountryTag holder, Func<CCountryTag, bool> atWarWithHolder) =>
		owner == holder || (!CRebelFactions.IsRebels(owner) && !atWarWithHolder(owner));

	/// <summary>The day's look.</summary>
	public void Day(CGameState state) => Look(state, first: false);

	private void Look(CGameState state, bool first)
	{
		CSupplyNetwork network = state.SupplyNetwork is { } own && own.ControlChanges == state.ControlChanges && own.ProvinceCount == state.Provinces.Count
			? own
			: CSupplyNetworks.Build(state);

		// Divisions by province, and the units alive.
		var divisions = new Dictionary<int, List<CUnit>>();
		var alive = new Dictionary<int, CUnit>();
		foreach (CCountry country in state.Countries)
		{
			foreach (CUnit unit in country.AllUnits())
			{
				alive[unit.Id] = unit;
				// A rising's divisions are no army cut off: rebels hold no home to be cut out of.
				if (unit.Kind == EUnitKind.Division && !CRebelFactions.IsRebels(unit.Owner))
				{
					int place = Place(state, unit);
					if (!divisions.TryGetValue(place, out var here))
					{
						divisions[place] = here = new List<CUnit>();
					}
					here.Add(unit);
				}
			}
		}

		var home = new HashSet<int>();
		// Land in one piece with a capital, by the side that holds it: a pocket whose land is in it again with its own holder
		// there was relieved, though the capital be an ally's - Japan's armies in China joined to Manchukuo's.
		var joined = new Dictionary<int, HashSet<CCountryTag>>();
		var candidates = new List<(CSupplyGroup Group, HashSet<int> Land, List<CUnit> Units, HashSet<CCountryTag> Holders)>();
		var seen = new HashSet<CSupplyGroup>(ReferenceEqualityComparer.Instance);
		foreach (CSupplyArea area in network.Areas)
		{
			if (area.RegionGroup is not { } group || !seen.Add(group))
			{
				continue;
			}
			var land = new HashSet<int>(group.Areas.SelectMany(a => a.Provinces));
			var holders = new HashSet<CCountryTag>(group.Areas.Select(a => a.Controller));
			// Home for each holder whose own capital it holds: its land is home, an ally's beside it not - so that a colony
			// joined for a while to an ally's homeland is never cut out of a home of its own.
			var homeOf = holders.Where(h => state.Country(h) is { } c && land.Contains(c.ActingCapital)).ToHashSet();
			if (homeOf.Count > 0)
			{
				foreach (int province in land)
				{
					joined[province] = holders;
				}
				foreach (CSupplyArea part in group.Areas)
				{
					if (homeOf.Contains(part.Controller))
					{
						home.UnionWith(part.Provinces);
					}
				}
				continue;
			}
			// Land that draws on a depot without a capital of its own draws on a port supplied by sea: no pocket, but home to
			// its holders as their capital's is - Italy's East Africa fed by its convoys. Cut from the sea - its port taken,
			// a blockade where a mod has them - it is a pocket cut out of that home.
			if (land.Any(p => network.DepotOf(p) != 0))
			{
				foreach (int province in land)
				{
					joined[province] = holders;
				}
				home.UnionWith(land);
				continue;
			}
			if (first || !CAreaHostility.GroupBordersEnemy(state, group))
			{
				continue;
			}
			var units = land.Where(divisions.ContainsKey).SelectMany(p => divisions[p]).Where(u => holders.Contains(u.Owner)).ToList();
			if (units.Count > 0)
			{
				candidates.Add((group, land, units, holders));
			}
		}

		if (!first)
		{
			long hour = state.TotalHours;
			var kept = new HashSet<CPocket>(ReferenceEqualityComparer.Instance);
			// The largest first, so that a pocket cut in two goes on as its larger part.
			foreach (var (group, land, units, holders) in candidates.OrderByDescending(c => c.Land.Count))
			{
				// The pocket it goes on: the open one it shares most land with, not already taken today.
				CPocket? was = _open.Where(p => !kept.Contains(p)).Select(p => (p, Shared: p.Provinces.Count(land.Contains)))
					.Where(x => x.Shared > 0).OrderByDescending(x => x.Shared).Select(x => x.p).FirstOrDefault();
				long men = units.Sum(u => CPlaythrough.Strength(u)) / 10;
				if (was is not null)
				{
					was.Saw(land, new HashSet<int>(units.Select(u => u.Id)), men, hour);
					kept.Add(was);
					continue;
				}
				if (!land.Any(_homeYesterday.Contains))
				{
					continue;
				}
				// A new one: its main holder the one with most divisions in it, named after its province of most victory
				// points, its encircler the holder of the first enemy land beside it.
				CCountryTag country = units.GroupBy(u => u.Owner).OrderByDescending(g => g.Count()).First().Key;
				CCountryTag? encircler = null;
				foreach (CSupplyArea area in group.Areas)
				{
					foreach (CSupplyArea next in area.Neighbours)
					{
						if (encircler is null && CWarSides.Between(state, country, next.Controller) is not null)
						{
							encircler = next.Controller;
						}
					}
				}
				int war = encircler is { } e && CWarSides.Between(state, country, e) is { } w ? state.Wars.IndexOf(w) + 1 : 0;
				int named = land.OrderByDescending(p => state.Province(p).Points).ThenByDescending(p => divisions.TryGetValue(p, out var d) ? d.Count : 0)
					.ThenBy(p => p).First();
				bool bySea = land.Any(p => network.DepotOf(p) != 0);
				var pocket = new CPocket { Country = country, Started = hour, Provinces = land, Units = new HashSet<int>(units.Select(u => u.Id)),
					Men = men, Encircler = encircler, War = war, Named = named, FirstProvinces = land.Count, FirstDivisions = units.Count,
					FirstMen = men, BySea = bySea, FormedLand = new HashSet<int>(land), LargestLand = new HashSet<int>(land),
					LargestDivisions = units.Count, LargestHour = hour };
				_open.Add(pocket);
				kept.Add(pocket);
			}

			// The pockets that have now lasted: numbered, and told from when they formed.
			foreach (CPocket lasted in _open.Where(p => p.Number == 0 && kept.Contains(p) && hour - p.Started >= LastsDays * CGameState.HoursPerDay))
			{
				lasted.Number = NextPocket++;
				_started.Add(hour, lasted.Number, _tag(lasted.Country), _tag(lasted.Encircler), lasted.War, lasted.Named, lasted.FirstProvinces,
					lasted.FirstDivisions, (int)Math.Min(lasted.FirstMen, int.MaxValue), lasted.BySea ? 1 : 0, Hour(lasted.Started));
				foreach ((long when, int unit, CCountryTag owner, int reason) in lasted.Lost)
				{
					_unit.Add(hour, lasted.Number, unit, _tag(owner), reason, Hour(when));
				}
				lasted.Lost.Clear();
			}

			// The pockets no group goes on: ended, and how. Relieved where most of its land is in one piece with a capital
			// again and its holder holds some of that piece; joined where most of it goes on in a pocket kept today - two met;
			// destroyed with none of its divisions left; broken out where one stands on such land; else overrun.
			var keptLand = new HashSet<int>(kept.SelectMany(p => p.Provinces));
			bool Rejoined(int province, CCountryTag holder) => joined.TryGetValue(province, out var side) && side.Contains(holder);
			foreach (CPocket gone in _open.Where(p => !kept.Contains(p)).ToList())
			{
				EPocketEnd outcome = Judge(gone, id => alive.TryGetValue(id, out CUnit? u) ? (u.Location, u.Owner) : null, Rejoined, keptLand);
				// One that never lasted was no pocket, and leaves nothing behind.
				if (gone.Number != 0)
				{
					_ended.Add(hour, gone.Number, (int)outcome, gone.Provinces.Count, gone.Units.Count, (int)Math.Min(gone.Men, int.MaxValue));
					// Its land as it formed, at its largest and last, each with the hour it stood so: what its map is drawn from.
					// Its last land is the last look's, the day before this one that found it gone.
					foreach ((int stage, int province, long at, int held) in StageRows(gone, hour - CGameState.HoursPerDay))
					{
						_province.Add(hour, gone.Number, stage, province, Hour(at), held);
					}
				}
				_open.Remove(gone);
			}
		}
		_homeYesterday = home;
		MapProvinces();
	}

	private static int Hour(long hour) => (int)Math.Min(hour, int.MaxValue);

	/// <summary>
	/// Where a division is counted: where it stands - or, on the move out of a province an enemy now holds, the province
	/// it is going to. A division falling back keeps the province it left till it arrives, and the enemy may take that
	/// behind it: it is in the land it is falling back into, not in the enemy's.
	/// </summary>
	public static int Place(CGameState state, CUnit unit)
	{
		int at = unit.Location;
		if (unit.Path.Count > 0 && at > 0 && at < state.Provinces.Count && state.Province(at).Controller is { } holder
			&& holder != unit.Owner && CWarSides.Between(state, unit.Owner, holder) is not null)
		{
			return unit.Path[0];
		}
		return at;
	}

	/// <summary>
	/// The rows <c>pocket_province</c> keeps of a pocket ending at an hour: each stage's provinces in order, each with the
	/// hour its stage stood so and the divisions it held then.
	/// </summary>
	public static IEnumerable<(int Stage, int Province, long At, int Divisions)> StageRows(CPocket pocket, long hour)
	{
		for (int stage = StageFormed; stage <= StageLast; stage++)
		{
			(IReadOnlyCollection<int> land, long at, int divisions) = pocket.Stage(stage, hour);
			foreach (int province in land.OrderBy(p => p))
			{
				yield return (stage, province, at, divisions);
			}
		}
	}

	private void MapProvinces()
	{
		_pocketOf.Clear();
		_pocketOfUnit.Clear();
		foreach (CPocket pocket in _open)
		{
			foreach (int province in pocket.Provinces)
			{
				_pocketOf[province] = pocket;
			}
			foreach (int unit in pocket.Units)
			{
				_pocketOfUnit[unit] = pocket;
			}
		}
	}

	/// <summary>
	/// How a pocket no group goes on ended: relieved where most of its land is in one piece with a capital again and its
	/// holder holds some of that piece (<paramref name="rejoined"/>, of a province and a holder); joined where most of it
	/// goes on in a pocket kept today; destroyed with none of its divisions left (<paramref name="unit"/> - where one stands
	/// and whose it is, or null for one gone); broken out where one stands on such land; else overrun.
	/// </summary>
	public static EPocketEnd Judge(CPocket gone, Func<int, (int Location, CCountryTag Owner)?> unit, Func<int, CCountryTag, bool> rejoined, ISet<int> keptLand)
	{
		int count = gone.Provinces.Count;
		if (gone.Provinces.Count(p => rejoined(p, gone.Country)) * 2 >= count)
		{
			return EPocketEnd.Relieved;
		}
		if (gone.Provinces.Count(keptLand.Contains) * 2 >= count)
		{
			return EPocketEnd.Joined;
		}
		var left = gone.Units.Select(unit).OfType<(int Location, CCountryTag Owner)>().ToList();
		return left.Count == 0 ? EPocketEnd.Destroyed
			: left.Any(u => rejoined(u.Location, u.Owner)) ? EPocketEnd.BrokeOut
			: EPocketEnd.Overrun;
	}

	public long MemoryBytes() => _homeYesterday.Count * 8L + _open.Sum(p => (p.Provinces.Count + p.Units.Count + p.FormedLand.Count + p.LargestLand.Count) * 8L);
}
