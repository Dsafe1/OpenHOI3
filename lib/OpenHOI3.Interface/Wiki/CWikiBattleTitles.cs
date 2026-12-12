using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Battles' titles (<c>docs/mechanics/wiki.md</c>, section 2, <i>Its name</i>), worked out once for a reading of the
/// record. A battle's form - what its title says it was (<see cref="EWikiBattleForm"/>) - is earned by a fact of the record
/// and judged as the battle stood: while it is fought, as it stands; once over (<see cref="CWikiRecord.BattleOverAt"/>),
/// as it stood that hour, for good. Battles of one name at one place are told apart as an encyclopedia's military
/// history tells them: by their years, "First" and "Second" only within a year; a Fall, a Liberation, a Capture, a Landing
/// or an Action, which no encyclopedia numbers, by year, then month, then day. Every title a battle had before the one
/// it has is a former name of it.
/// </summary>
public sealed class CWikiBattleTitles
{
	/// <summary>
	/// A battle's title: its <see cref="Form"/>; its form's name at its place (<see cref="Bare"/>, "Battle of Kharkov"); the
	/// name it shares with the battles it is numbered among, its year or date added where others at its place have its
	/// form's name too (<see cref="Named"/>, "Battle of Kharkov (1943)"); its number among them, 0 for none; the title,
	/// numbered (<see cref="Title"/>, "Second Battle of Kharkov (1943)"); and the titles it had before, oldest first.
	/// </summary>
	public sealed record CTitle(EWikiBattleForm Form, string Bare, string Named, int Number, string Title, IReadOnlyList<string> Former);

	/// <summary>The most ships, both sides together, a fight at sea may have at its start and be an Action, not a Battle.</summary>
	public const int ActionShipsMost = 8;

	/// <summary>A landing counts from this many hours before a battle's start: the fleet's passengers stepping ashore as it begins.</summary>
	public const long LandingHoursBefore = 24;

	/// <summary>A landing counts until this many hours after a battle's start: the first three days.</summary>
	public const long LandingHoursAfter = 72;

	private readonly CWikiRecord _r;
	private readonly Dictionary<int, CTitle> _titles = new();
	private readonly Dictionary<long, string> _bases = new();
	private Dictionary<int, List<(long Hour, string Owner)>>? _landings;
	private HashSet<int>? _capitalSunk;
	private HashSet<int>? _originalCapitals;
	private HashSet<int>? _capitalsNow;

	/// <summary>The titles of every battle, from the battles of each place - a kind of fighting at a province - in the order they began.</summary>
	public CWikiBattleTitles(CWikiRecord r, IEnumerable<List<int>> places)
	{
		_r = r;
		_capitalsKept = CWikiCapitals.KeptSince(r);
		_provinces = ProvincesFigure(r);
		_shipsRows = r.T("brigade_created").Count;
		foreach (List<int> battles in places)
		{
			Name(battles);
		}
	}

	private CWikiBattleTitles(CWikiRecord r)
	{
		_r = r;
	}

	// ---- Grown with the record (docs/mechanics/wiki.md, section 5, The indexes grown with the record) -----------------

	/// <summary>The places one of whose battles was not over as the titles were worked out: its title may move with the hour.</summary>
	private readonly HashSet<long> _openPlaces = new();

	/// <summary>What the titles read beyond the battles: the hour capitals were first kept from, and a figure of the provinces' cores and worth.</summary>
	private long _capitalsKept, _provinces;

	/// <summary>The rows of <c>unit_carried</c> and <c>ship_sunk</c> the landings and the capital ships sunk were read from.</summary>
	private int _landingsRows, _capitalSunkRows;

	/// <summary>
	/// The rows of <c>brigade_created</c> there were: a ship made since in a fleet counts among those it had as a battle of
	/// its began (<see cref="IsAction"/>, <see cref="CWikiRecord.UnitOfBrigadeAt"/>), so its battles at sea are named again.
	/// </summary>
	private int _shipsRows;

	/// <summary>A place's key: its kind of fighting in the high half, its province in the low.</summary>
	private static long PlaceOf(CWikiRecord.CEngagement first) => (long)first.Kind << 32 | (uint)first.Province;

	/// <summary>A figure of what a title reads of the provinces as they stand: their cores, which make a Liberation, and their worth, a Fall's.</summary>
	internal static long ProvincesFigure(CWikiRecord r)
	{
		long figure = r.State.Provinces.Count;
		for (int p = 1; p < r.State.Provinces.Count; p++)
		{
			var province = r.State.Province(p);
			figure = figure * 31 + province.Points;
			foreach (var core in province.Cores)
			{
				figure = figure * 37 + core.Value.GetHashCode(StringComparison.Ordinal);
			}
		}
		return figure;
	}

	/// <summary>
	/// The titles of a record read later, from these: each place untouched kept as it was named - all its battles over then,
	/// none of them touched, no change of hands, landing or capital ship sunk told there since - and every other place named
	/// again from its battles as they stand. Null where what the titles read of the game has changed - the capitals, the
	/// provinces' cores and worth, the hour capitals were first kept from - so that they are worked out whole again.
	/// </summary>
	/// <param name="places">Each place's battles, as they stand.</param>
	/// <param name="touched">The battles whose engagements were placed again or begun since.</param>
	/// <param name="control">The rows of <c>province_controller</c> there were as these were worked out.</param>
	internal CWikiBattleTitles? Grown(CWikiRecord r, IEnumerable<List<int>> places, IReadOnlySet<int> touched, int control)
	{
		// The capitals first declared in play too, which a "Fall" is told by at any hour (WasCapital): a country that
		// declares its first one in play - its capital lost, or moved by an event - adds to them with no row of any table.
		if (CWikiCapitals.KeptSince(r) != _capitalsKept || ProvincesFigure(r) != _provinces
			|| _capitalsNow is not null && !_capitalsNow.SetEquals(r.State.Countries.Select(c => c.Capital).Where(p => p > 0))
			|| _originalCapitals is not null && !_originalCapitals.SetEquals(r.State.Countries.Select(c => c.OriginalCapital).Where(p => p > 0)))
		{
			return null;
		}
		var grown = new CWikiBattleTitles(r)
		{
			_capitalsKept = _capitalsKept, _provinces = _provinces, _capitalsNow = _capitalsNow, _originalCapitals = _originalCapitals,
			_shipsRows = r.T("brigade_created").Count,
		};
		foreach ((long key, string name) in _bases)
		{
			grown._bases[key] = name;
		}
		var again = new HashSet<long>(_openPlaces);
		foreach (int battle in touched)
		{
			if (r.IsEngagement(battle))
			{
				again.Add(PlaceOf(r.Eng(battle)));
			}
		}
		// A change of hands, a landing or a capital ship sunk told since, at its place.
		var provinces = new HashSet<int>();
		CPlaythroughTable controller = r.T("province_controller");
		int controllerProvince = CWikiRecord.C(controller, "province");
		for (int row = control; row < controller.Count; row++)
		{
			provinces.Add(controller[row, controllerProvince]);
		}
		if (_landings is { } landings && grown.GrowLandings(landings, _landingsRows, _landingsCreated, provinces))
		{
			grown._landings = landings;
		}
		else if (_landings is not null)
		{
			// Read whole again, every landing's place named again.
			foreach (int province in grown.Landings().Keys)
			{
				provinces.Add(province);
			}
		}
		if (_capitalSunk is { } capitalSunk)
		{
			grown._capitalSunk = capitalSunk;
			grown._capitalSunkRows = _capitalSunkRows;
			foreach (int engagement in grown.AddCapitalSunk())
			{
				if (r.IsEngagement(engagement))
				{
					again.Add(PlaceOf(r.Eng(engagement)));
				}
			}
		}
		// A ship made since in a fleet: its fleet's battles at sea.
		CPlaythroughTable ships = r.T("brigade_created"), fought = r.T("battle_unit");
		int shipUnit = CWikiRecord.C(ships, "unit"), foughtUnit = CWikiRecord.C(fought, "unit"), foughtBattle = CWikiRecord.C(fought, "battle");
		var fleets = new HashSet<int>();
		for (int row = _shipsRows; row < ships.Count; row++)
		{
			int fleet = ships[row, shipUnit];
			if (r.UnitKind(fleet) == EUnitKind.Navy && fleets.Add(fleet))
			{
				foreach (int at in fought.Where(foughtUnit, fleet))
				{
					if (r.IsEngagement(fought[at, foughtBattle]) && r.Eng(fought[at, foughtBattle]).Kind == ECombatKind.Naval)
					{
						again.Add(PlaceOf(r.Eng(fought[at, foughtBattle])));
					}
				}
			}
		}
		foreach (List<int> battles in places)
		{
			CWikiRecord.CEngagement first = r.Eng(battles[0]);
			if (again.Contains(PlaceOf(first)) || provinces.Contains(first.Province))
			{
				grown.Name(battles);
				foreach (int battle in battles)
				{
					if (_titles.GetValueOrDefault(battle) is not { } was || !Same(was, grown._titles[battle]))
					{
						grown.Renamed.Add(battle);
					}
				}
			}
			else
			{
				foreach (int battle in battles)
				{
					grown._titles[battle] = _titles[battle];
				}
			}
		}
		return grown;
	}

	/// <summary>The battles named again whose title or former names changed as these titles were grown (<see cref="Grown"/>).</summary>
	public HashSet<int> Renamed { get; } = new();

	private static bool Same(CTitle a, CTitle b) => a.Form == b.Form && a.Bare == b.Bare && a.Named == b.Named && a.Number == b.Number
		&& a.Title == b.Title && a.Former.SequenceEqual(b.Former);

	/// <summary>
	/// The landings taken over, those told since added, their provinces among <paramref name="provinces"/>; false where a unit
	/// told made since had landed before - its owner, unknown then, says otherwise now - so they are read whole again.
	/// </summary>
	private bool GrowLandings(Dictionary<int, List<(long Hour, string Owner)>> landings, int from, int createdFrom, HashSet<int> provinces)
	{
		CWikiRecord r = _r;
		CPlaythroughTable carried = r.T("unit_carried"), created = r.T("unit_created");
		if (carried.Count < from || created.Count < createdFrom)
		{
			return false;
		}
		// A unit told made since that was carried before - its owner - or carried others before - a fleet's kind.
		int createdUnit = CWikiRecord.C(created, "unit"), carriedUnit = CWikiRecord.C(carried, "unit"), carriedCarrier = CWikiRecord.C(carried, "carrier");
		for (int row = createdFrom; row < created.Count; row++)
		{
			int unit = created[row, createdUnit];
			if (created.Where(createdUnit, unit).FirstOrDefault(row) == row
				&& (carried.Where(carriedUnit, unit).FirstOrDefault(int.MaxValue) < from || carried.Where(carriedCarrier, unit).FirstOrDefault(int.MaxValue) < from))
			{
				return false;
			}
		}
		_landings = landings;
		AddLandings(landings, from, provinces);
		return true;
	}

	/// <summary>A battle's title, or null for a number that is no battle's.</summary>
	public CTitle? Of(int battle) => _titles.GetValueOrDefault(battle);

	// ---- Forms ------------------------------------------------------------------------------------------------------

	/// <summary>
	/// What a battle was, as the record stood at an hour: once it is over, as it stood the hour it became so. Of an
	/// engagement still fought then, its end is that hour and its winner not yet known.
	/// </summary>
	public EWikiBattleForm Form(int battle, long hour)
	{
		CWikiRecord r = _r;
		CWikiRecord.CEngagement first = r.Eng(battle);
		long over = r.BattleOverAt(battle);
		bool isOver = over <= hour;
		if (isOver)
		{
			hour = over;
		}
		if (first.Kind == ECombatKind.Naval)
		{
			return isOver && IsAction(battle) ? EWikiBattleForm.Action : EWikiBattleForm.Plain;
		}
		if (first.Kind != ECombatKind.Land)
		{
			return EWikiBattleForm.Plain;
		}
		CFacts facts = FactsOf(battle);
		// The engagements begun by the hour, and the furthest end of theirs by then.
		int count = Upto(facts.Starts, hour);
		if (count == 0)
		{
			return EWikiBattleForm.Plain;
		}
		long end = Math.Max(first.Start, Math.Min(facts.MostEnd[count - 1], hour));
		var province = r.State.Province(first.Province);
		// Taken: passed to the attackers' camp during the battle or two days after - a country of the camp's by then.
		bool taken = false, liberated = false;
		long until = Math.Min(end + 48, hour);
		for (int k = facts.ControlFrom; k < facts.Control.Count && facts.Control[k].Hour <= until; k++)
		{
			var c = facts.Control[k];
			if (facts.Attacking.TryGetValue(c.To, out long since) && since <= hour)
			{
				taken = true;
				liberated |= province.Cores.Any(core => core.Value == c.To) && !province.Cores.Any(core => core.Value == c.From);
			}
		}
		if (taken && liberated && province.Points >= 1)
		{
			return EWikiBattleForm.Liberation;
		}
		if (taken && (WasCapital(first.Province, first.Start, end) || province.Points >= 10))
		{
			return EWikiBattleForm.Fall;
		}
		// Its days as its dates give them, as every page counts them (BattleDays).
		long days = CWikiRecord.Days(first.Start, end);
		// The first camp attacking, and an engagement's winner once it has ended by the hour.
		int firstCamp = facts.FirstCampAttacking[count - 1];
		int ended = Upto(facts.DecidedEnds, hour);
		int decided = ended, held = ended == 0 ? 0 : facts.Held[ended - 1];
		double firstCampAttacking = firstCamp / (double)count;
		if (r.IsCity(first.Province) && days >= 14 && count >= 3 && firstCampAttacking >= 0.75)
		{
			return EWikiBattleForm.Siege;
		}
		if (count >= 5 && decided > 0 && held >= 0.8 * decided)
		{
			return EWikiBattleForm.Defence;
		}
		if (Landed(first, facts.Fought, hour, Math.Min(end, hour)))
		{
			return EWikiBattleForm.Landing;
		}
		if (taken && r.IsCity(first.Province))
		{
			return EWikiBattleForm.Capture;
		}
		return EWikiBattleForm.Plain;
	}

	/// <summary>
	/// Whether a province was a capital as a battle for it was fought: the first declared in play, or, where the record kept
	/// capitals at its start (<c>capital_moved</c>), some country's at its start or its end; where it did not, one at its end
	/// as far as the record knows, or one of the game's now.
	/// </summary>
	private bool WasCapital(int province, long start, long end)
	{
		CWikiRecord r = _r;
		_originalCapitals ??= r.State.Countries.Select(c => c.OriginalCapital).Where(p => p > 0).ToHashSet();
		if (_originalCapitals.Contains(province))
		{
			return true;
		}
		long since = CWikiCapitals.KeptSince(r);
		if (since >= 0 && start >= since)
		{
			return CWikiCapitals.WasCapital(r, province, start) || CWikiCapitals.WasCapital(r, province, end);
		}
		_capitalsNow ??= r.State.Countries.Select(c => c.Capital).Where(p => p > 0).ToHashSet();
		return CWikiCapitals.WasCapital(r, province, end) || _capitalsNow.Contains(province);
	}

	/// <summary>
	/// Whether a fleet put a land unit of a country that fought in the battle ashore on enemy ground at its province
	/// (<c>unit_carried</c>, a landing) from a day before its start to its third day's end, and no later than
	/// <paramref name="until"/>. Of either camp: a force landed on ground its enemy holds but has left empty is attacked
	/// there, and the game makes it the defender - so the vanilla game's four landings, Rethymno's among them. A country
	/// counts from the start of its first engagement in the battle, by <paramref name="hour"/>.
	/// </summary>
	private bool Landed(CWikiRecord.CEngagement first, Dictionary<string, long> countries, long hour, long until)
	{
		if (!Landings().TryGetValue(first.Province, out var at))
		{
			return false;
		}
		long last = Math.Min(until, first.Start + LandingHoursAfter);
		return at.Any(l => l.Hour >= first.Start - LandingHoursBefore && l.Hour <= last && countries.TryGetValue(l.Owner, out long since) && since <= hour);
	}

	/// <summary>
	/// What <see cref="Form"/> reads of a land battle's engagements, gathered once so that a battle of a thousand
	/// engagements is judged at each of its hours without going through them all: their starts in order, and of the first
	/// so many, the furthest end and how many its first camp attacked in; the ends of those decided in order, and of the first
	/// so many, how many its defenders won; each country of its attackers' camp, and of either, by the start of its first
	/// engagement in it; and its province's changes of hands, the first from its start.
	/// </summary>
	private sealed record CFacts(long[] Starts, long[] MostEnd, int[] FirstCampAttacking, long[] DecidedEnds, int[] Held,
		Dictionary<string, long> Attacking, Dictionary<string, long> Fought, List<(long Hour, string From, string To)> Control, int ControlFrom);

	/// <summary>How many of an ordered list of hours are at or before an hour.</summary>
	private static int Upto(long[] hours, long hour)
	{
		int at = Array.BinarySearch(hours, hour);
		if (at < 0)
		{
			return ~at;
		}
		while (at + 1 < hours.Length && hours[at + 1] == hour)
		{
			at++;
		}
		return at + 1;
	}

	/// <summary>The facts of the battle last asked: a battle's timeline asks them at each hour it is judged.</summary>
	private (int Battle, CFacts Facts)? _facts;

	private CFacts FactsOf(int battle)
	{
		if (_facts is { } known && known.Battle == battle)
		{
			return known.Facts;
		}
		CWikiRecord r = _r;
		IReadOnlyList<int> list = r.EngagementsOf(battle);
		var engagements = list.Select(r.Eng).OrderBy(e => e.Start).ToArray();
		var starts = new long[list.Count];
		var mostEnd = new long[list.Count];
		var firstCamp = new int[list.Count];
		var attacking = new Dictionary<string, long>();
		var fought = new Dictionary<string, long>();
		for (int i = 0; i < engagements.Length; i++)
		{
			CWikiRecord.CEngagement e = engagements[i];
			starts[i] = e.Start;
			mostEnd[i] = Math.Max(i > 0 ? mostEnd[i - 1] : long.MinValue, e.End);
			firstCamp[i] = (i > 0 ? firstCamp[i - 1] : 0) + (r.Camp(e.Number, 1) == 1 ? 1 : 0);
			foreach (string country in r.EngagementCountries(e.Number, 1))
			{
				attacking[country] = Math.Min(attacking.GetValueOrDefault(country, long.MaxValue), e.Start);
				fought[country] = Math.Min(fought.GetValueOrDefault(country, long.MaxValue), e.Start);
			}
			foreach (string country in r.EngagementCountries(e.Number, 2))
			{
				fought[country] = Math.Min(fought.GetValueOrDefault(country, long.MaxValue), e.Start);
			}
		}
		// Those decided - ended with a winner, not still fought - by their ends.
		var decided = engagements.Where(e => e.Winner != 0 && !e.Ongoing).OrderBy(e => e.End).ToArray();
		var decidedEnds = decided.Select(e => e.End).ToArray();
		var held = new int[decided.Length];
		for (int i = 0; i < decided.Length; i++)
		{
			held[i] = (i > 0 ? held[i - 1] : 0) + (r.Camp(decided[i].Number, decided[i].Winner) == 2 ? 1 : 0);
		}
		// The record's changes of hands are in the order they were made.
		var control = r.ControlOf(engagements[0].Province);
		int from = 0;
		while (from < control.Count && control[from].Hour < engagements[0].Start)
		{
			from++;
		}
		var facts = new CFacts(starts, mostEnd, firstCamp, decidedEnds, held, attacking, fought, control, from);
		_facts = (battle, facts);
		return facts;
	}

	/// <summary>
	/// The landings on enemy ground from a fleet (<c>unit_carried</c>), by the province: the hour, and the landed unit's
	/// owner as the record told it made.
	/// </summary>
	private Dictionary<int, List<(long Hour, string Owner)>> Landings()
	{
		if (_landings is null)
		{
			var landings = new Dictionary<int, List<(long, string)>>();
			(_landingsRows, _landingsCreated) = (0, _r.T("unit_created").Count);
			AddLandings(landings, 0, null);
			_landings = landings;
		}
		return _landings;
	}

	/// <summary>The landings from a row of <c>unit_carried</c> on added, each province landed at among <paramref name="provinces"/>.</summary>
	private void AddLandings(Dictionary<int, List<(long Hour, string Owner)>> landings, int from, HashSet<int>? provinces)
	{
		CWikiRecord r = _r;
		CPlaythroughTable carried = r.T("unit_carried"), created = r.T("unit_created");
		int unit = CWikiRecord.C(carried, "unit"), carrier = CWikiRecord.C(carried, "carrier"), boarded = CWikiRecord.C(carried, "boarded"),
			province = CWikiRecord.C(carried, "province"), landing = CWikiRecord.C(carried, "landing");
		int createdUnit = CWikiRecord.C(created, "unit"), owner = CWikiRecord.C(created, "owner");
		for (int row = from; row < carried.Count; row++)
		{
			if (carried[row, boarded] != 0 || carried[row, landing] != 1 || r.UnitKind(carried[row, carrier]) != EUnitKind.Navy)
			{
				continue;
			}
			int made = created.Where(createdUnit, carried[row, unit]).FirstOrDefault(-1);
			string tag = made < 0 ? "" : r.Text(created[made, owner]);
			int p = carried[row, province];
			if (!landings.TryGetValue(p, out var list))
			{
				landings[p] = list = new List<(long, string)>();
			}
			list.Add((carried.Hours[row], tag));
			provinces?.Add(p);
		}
		(_landingsRows, _landingsCreated) = (carried.Count, created.Count);
	}

	/// <summary>The rows of <c>unit_created</c> there were as the landings were read: a unit told made since may own a landing read before.</summary>
	private int _landingsCreated;

	/// <summary>The engagements a capital ship was sunk in, from the rows of <c>ship_sunk</c> not read yet added; those added.</summary>
	private List<int> AddCapitalSunk()
	{
		CWikiRecord r = _r;
		CPlaythroughTable sunk = r.T("ship_sunk");
		int sunkBattle = CWikiRecord.C(sunk, "battle"), type = CWikiRecord.C(sunk, "type");
		var added = new List<int>();
		for (int row = _capitalSunkRows; row < sunk.Count; row++)
		{
			if (sunk[row, sunkBattle] != 0 && r.CapitalShip(r.Text(sunk[row, type])) == true)
			{
				_capitalSunk!.Add(sunk[row, sunkBattle]);
				added.Add(sunk[row, sunkBattle]);
			}
		}
		_capitalSunkRows = sunk.Count;
		return added;
	}

	/// <summary>
	/// Whether a battle at sea was an Action: one engagement, within a day, no capital ship sunk in it (<c>capital = yes</c>
	/// in its unit file), and at most <see cref="ActionShipsMost"/> ships in the fleets that fought it as it began.
	/// </summary>
	private bool IsAction(int battle)
	{
		CWikiRecord r = _r;
		IReadOnlyList<int> list = r.EngagementsOf(battle);
		if (list.Count != 1)
		{
			return false;
		}
		CWikiRecord.CEngagement e = r.Eng(list[0]);
		if (CWikiRecord.Days(e.Start, e.End) > 1)
		{
			return false;
		}
		CPlaythroughTable sunk = r.T("ship_sunk");
		if (_capitalSunk is null)
		{
			(_capitalSunk, _capitalSunkRows) = (new HashSet<int>(), 0);
			AddCapitalSunk();
		}
		if (_capitalSunk.Contains(e.Number))
		{
			return false;
		}
		// The ships of the fleets on the engagement's rows, as they stood when it began.
		CPlaythroughTable units = r.T("battle_unit");
		int ships = 0;
		foreach (int fleet in units.Where(CWikiRecord.C(units, "battle"), e.Number).Select(row => units[row, CWikiRecord.C(units, "unit")]).Distinct())
		{
			foreach (int ship in r.BrigadesOf(fleet))
			{
				if (r.UnitOfBrigadeAt(ship, e.Start) != fleet || !r.IsShip(ship))
				{
					continue;
				}
				int gone = r.ShipGoneRow(ship);
				if (gone < 0 || sunk.Hours[gone] >= e.Start)
				{
					ships++;
				}
			}
		}
		return ships <= ActionShipsMost;
	}

	// ---- Names ------------------------------------------------------------------------------------------------------

	/// <summary>
	/// A battle's form at each hour it changed, the first at its start: judged at each hour the record could change it - an
	/// engagement's start or end, the ground changing hands, a landing, its fourteenth day, the hour it became over.
	/// </summary>
	private List<(long Hour, EWikiBattleForm Form)> Timeline(int battle)
	{
		CWikiRecord r = _r;
		CWikiRecord.CEngagement first = r.Eng(battle);
		long now = r.Now, over = r.BattleOverAt(battle), last = Math.Min(now, over);
		var hours = new List<long> { first.Start };
		if (first.Kind == ECombatKind.Land)
		{
			foreach (int n in r.EngagementsOf(battle))
			{
				CWikiRecord.CEngagement e = r.Eng(n);
				hours.Add(e.Start);
				hours.Add(e.End);
			}
			hours.AddRange(r.ControlOf(first.Province).Select(c => c.Hour));
			if (Landings().TryGetValue(first.Province, out var landings))
			{
				// A landing the day before the start counts from the start.
				hours.AddRange(landings.Select(l => Math.Max(l.Hour, first.Start)));
			}
			// The fourteenth day as its dates count it: a Siege's mark.
			hours.Add((first.Start / CGameState.HoursPerDay + 13) * CGameState.HoursPerDay);
		}
		hours.Add(last);
		var line = new List<(long, EWikiBattleForm)>();
		foreach (long hour in hours.Where(h => h >= first.Start && h <= last).Distinct().OrderBy(h => h))
		{
			EWikiBattleForm form = Form(battle, hour);
			if (line.Count == 0 || line[^1].Item2 != form)
			{
				line.Add((hour, form));
			}
		}
		return line;
	}

	/// <summary>
	/// Names the battles of one place: each one's title as the record stood at every hour one of theirs began or changed
	/// form, each new title kept, the last its title now.
	/// </summary>
	private void Name(List<int> battles)
	{
		// A place with a battle not over yet: its titles move with the hour, and are named again as the record grows.
		if (battles.Any(b => _r.BattleOverAt(b) > _r.Now))
		{
			_openPlaces.Add(PlaceOf(_r.Eng(battles[0])));
		}
		var lines = battles.Select(Timeline).ToList();
		var had = battles.Select(_ => new List<string>()).ToArray();
		var now = new (string Named, int Number, string Title)[battles.Count];
		var form = new EWikiBattleForm[battles.Count];
		var name = new string?[battles.Count];
		var keys = new (string? Name, int Level, int Number)[battles.Count];
		var began = battles.Select(b => CWikiRecord.DateOf(_r.Eng(b).Start)).ToArray();
		// The battles begun holding each name, in the order they began; a name's titles change only as its battles do.
		var byName = new Dictionary<string, List<int>>();
		var changes = lines.SelectMany((line, i) => line.Select(x => (x.Hour, Index: i, x.Form))).OrderBy(x => x.Hour).ThenBy(x => x.Index).ToList();
		var touched = new HashSet<string>();
		for (int c = 0; c < changes.Count; c++)
		{
			(long hour, int i, EWikiBattleForm to) = changes[c];
			if (name[i] is { } was)
			{
				byName[was].Remove(i);
				touched.Add(was);
			}
			string named = Base(battles[i], to);
			if (!byName.TryGetValue(named, out var list))
			{
				byName[named] = list = new List<int>();
			}
			int at = list.BinarySearch(i);
			list.Insert(at < 0 ? ~at : at, i);
			name[i] = named;
			form[i] = to;
			touched.Add(named);
			if (c + 1 < changes.Count && changes[c + 1].Hour == hour)
			{
				continue;
			}
			// The hour's changes made: the titles of each name they touched, as they stand.
			foreach (string n in touched)
			{
				List<int> holders = byName[n];
				if (holders.Count == 0)
				{
					continue;
				}
				Disambiguate(battles, began, n, form[holders[0]], holders, now, keys);
				foreach (int k in holders)
				{
					if ((had[k].Count == 0 || had[k][^1] != now[k].Title) && !had[k].Contains(now[k].Title))
					{
						had[k].Add(now[k].Title);
					}
				}
			}
			touched.Clear();
		}
		// A title another battle of the place has now is its, not a former name of this one's.
		var titles = now.Select(t => t.Title).ToHashSet();
		for (int i = 0; i < battles.Count; i++)
		{
			string title = now[i].Title;
			_titles[battles[i]] = new CTitle(form[i], CWikiWords.Capital(name[i]!), now[i].Named, now[i].Number, title, had[i].Where(t => !titles.Contains(t)).ToList());
		}
	}

	/// <summary>
	/// The titles of the battles of a place that share a form's name, in the order they began: alone, the name; else each by
	/// its year where it is the only one of its year. Of several in a year, a Battle, a Siege or a Defence is numbered within
	/// it - "First Battle of X (1942)", the year left out where all are of one year, "First Battle of X" - and, in a year of
	/// more than <see cref="MostNumbered"/>, by its month and numbered within that; the others, which an encyclopedia does not
	/// number, are told by their month, "Fall of X (May 1940)", or their day. Of several on one day, all are numbered.
	/// </summary>
	private void Disambiguate(List<int> battles, CDate[] began, string name, EWikiBattleForm form, List<int> list, (string Named, int Number, string Title)[] into,
		(string? Name, int Level, int Number)[] keys)
	{
		// Each battle's title is made again only where what it is made of has changed: a name's titles are asked again each
		// time one of its battles begins or changes form, most of them the same.
		void Set(int i, int level, int number)
		{
			if (keys[i].Name == name && keys[i].Level == level && keys[i].Number == number)
			{
				return;
			}
			keys[i] = (name, level, number);
			into[i] = Format(battles[i], name, level, number);
		}
		if (list.Count == 1)
		{
			Set(list[0], 0, 0);
			return;
		}
		var dates = new CDate[list.Count];
		for (int k = 0; k < list.Count; k++)
		{
			dates[k] = began[list[k]];
		}
		bool oneYear = dates.All(d => d.Year == dates[0].Year);
		bool counted = form is EWikiBattleForm.Plain or EWikiBattleForm.Siege or EWikiBattleForm.Defence;
		// The dates are in order, as the battles began: a year's, a month's and a day's battles are each one run of them.
		int yearFrom = 0, monthFrom = 0, dayFrom = 0, yearTo = 0, monthTo = 0, dayTo = 0;
		for (int k = 0; k < list.Count; k++)
		{
			CDate date = dates[k];
			if (k == 0 || dates[k - 1].Year != date.Year)
			{
				yearFrom = k;
				for (yearTo = k; yearTo + 1 < dates.Length && dates[yearTo + 1].Year == date.Year; yearTo++)
				{
				}
			}
			if (k == 0 || dates[k - 1].Year != date.Year || dates[k - 1].Month != date.Month)
			{
				monthFrom = k;
				for (monthTo = k; monthTo + 1 < dates.Length && dates[monthTo + 1].Year == date.Year && dates[monthTo + 1].Month == date.Month; monthTo++)
				{
				}
			}
			if (k == 0 || dates[k - 1] != date)
			{
				dayFrom = k;
				for (dayTo = k; dayTo + 1 < dates.Length && dates[dayTo + 1] == date; dayTo++)
				{
				}
			}
			// The battles of the name in its year, its month and on its day; its place among each, 1 the first.
			int ofYear = yearTo - yearFrom + 1, ofMonth = monthTo - monthFrom + 1, ofDay = dayTo - dayFrom + 1;
			int inYear = k - yearFrom + 1, inMonth = k - monthFrom + 1, inDay = k - dayFrom + 1;
			if (counted && ofYear <= MostNumbered)
			{
				// Numbered within the year: its year left out where every battle of the name is of it.
				Set(list[k], oneYear ? 0 : 1, ofYear == 1 ? 0 : inYear);
			}
			else if (!counted && !oneYear && ofYear == 1)
			{
				Set(list[k], 1, 0);
			}
			else if (counted && ofMonth <= MostNumbered)
			{
				// A year of more than the most numbered: by month, numbered within it.
				Set(list[k], 2, ofMonth == 1 ? 0 : inMonth);
			}
			else if (!counted && ofMonth == 1)
			{
				Set(list[k], 2, 0);
			}
			else
			{
				Set(list[k], 3, ofDay == 1 ? 0 : inDay);
			}
		}
	}

	/// <summary>
	/// A battle's title from its form's name, what tells it apart - 0 nothing, 1 its year, 2 its month, 3 its day - and its
	/// number, 0 for none; with the name it is numbered under. The first letter raised once the whole is made, the number
	/// before it or not: "Second air battle over X".
	/// </summary>
	private (string Named, int Number, string Title) Format(int battle, string name, int level, int number)
	{
		CWikiWords w = _r.Words;
		CDate date = CWikiRecord.DateOf(_r.Eng(battle).Start);
		string year = date.Year.ToString(System.Globalization.CultureInfo.InvariantCulture);
		string named = level switch
		{
			1 => w.Text("WIKI_TITLE_YEAR", "$NAME$ ($YEAR$)", ("NAME", name), ("YEAR", year)),
			2 => w.Text("WIKI_TITLE_MONTH", "$NAME$ ($MONTH$ $YEAR$)", ("NAME", name), ("MONTH", w.Month(date.Month)), ("YEAR", year)),
			3 => w.Text("WIKI_TITLE_DATE", "$NAME$ ($DATE$)", ("NAME", name), ("DATE", w.Date(date))),
			_ => name,
		};
		string title = number == 0 ? named : w.Text("WIKI_NUMBERED_BATTLE", "$ORDINAL$ $NAME$", ("ORDINAL", w.Ordinal(number)), ("NAME", named));
		return (CWikiWords.Capital(named), number, CWikiWords.Capital(title));
	}

	/// <summary>
	/// The most battles of a name numbered within a year: a year of more is told by month, and a month of more by day, so
	/// that no title reads "Tenth" or "126th".
	/// </summary>
	public const int MostNumbered = 9;

	/// <summary>
	/// The name of a battle's form at its place, before it is told from others: "Battle of X" (<c>BATTLE_OF</c>), "air battle
	/// over X", "Bombing of X" (<c>BOMBING_OF</c>), "air attack on X", "air attack on shipping in X", "Siege of X" and the
	/// others - a sea zone with "the", "Battle of the Northern Tyrrhenian Sea", but not "the The Narrows", nor "the Cape
	/// Finisterre", a name that has its article or is a headland's.
	/// </summary>
	private string Base(int battle, EWikiBattleForm form)
	{
		long key = (long)battle << 4 | (long)form;
		if (_bases.TryGetValue(key, out string? known))
		{
			return known;
		}
		CWikiRecord r = _r;
		CWikiWords w = r.Words;
		CWikiRecord.CEngagement first = r.Eng(battle);
		string place = r.Province(first.Province);
		string sea = first.Province > 0 && first.Province < r.State.Provinces.Count && r.State.Province(first.Province).IsSea
			&& !place.StartsWith("The ", StringComparison.Ordinal) && !place.StartsWith("Cape ", StringComparison.Ordinal)
			? w.Text("WIKI_THE_SEA", "the $PLACE$", ("PLACE", place)) : place;
		string name = form switch
		{
			EWikiBattleForm.Liberation => w.Text("WIKI_LIBERATION_OF", "Liberation of $PLACE$", ("PLACE", place)),
			EWikiBattleForm.Fall => w.Text("WIKI_FALL_OF", "Fall of $PLACE$", ("PLACE", place)),
			EWikiBattleForm.Siege => w.Text("WIKI_SIEGE_OF", "Siege of $PLACE$", ("PLACE", place)),
			EWikiBattleForm.Defence => w.Text("WIKI_DEFENCE_OF", "Defence of $PLACE$", ("PLACE", place)),
			EWikiBattleForm.Landing => w.Text("WIKI_LANDING_AT", "Landing at $PLACE$", ("PLACE", place)),
			EWikiBattleForm.Capture => w.Text("WIKI_CAPTURE_OF", "Capture of $PLACE$", ("PLACE", place)),
			EWikiBattleForm.Action => w.Text("WIKI_ACTION_OFF", "Action off $PLACE$", ("PLACE", sea)),
			_ => first.Kind switch
			{
				ECombatKind.Air => w.Text("WIKI_AIR_BATTLE_OVER", "air battle over $PLACE$", ("PLACE", sea)),
				ECombatKind.GroundBombing => w.Has("BOMBING_OF") ? $"{w.Game("BOMBING_OF")} {place}" : $"bombing of {place}",
				ECombatKind.LandBombing => w.Text("WIKI_AIR_ATTACK_ON", "air attack on $PLACE$", ("PLACE", place)),
				ECombatKind.NavalBombing => w.Text("WIKI_AIR_ATTACK_ON_SHIPPING", "air attack on shipping in $PLACE$", ("PLACE", sea)),
				_ => w.Has("BATTLE_OF") ? $"{w.Game("BATTLE_OF")} {sea}" : $"Battle of {sea}",
			},
		};
		_bases[key] = name;
		return name;
	}
}
