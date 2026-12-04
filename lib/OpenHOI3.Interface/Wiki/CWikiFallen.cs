using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Every division, air wing and ship the playthrough lost, as the memorial pages tell them (<c>docs/mechanics/wiki.md</c>,
/// section 4, *The memorial*): read once from the record - <c>unit_removed</c>, which carries the province, the reason and
/// the leader of each removal, and <c>ship_sunk</c> - and tied to an engagement, a war, an encirclement or a carrier only
/// where the record ties it exactly. Commanders are never among the lost: the game kills none in battle, and one leaves
/// only as <c>leader_left</c> tells.
/// </summary>
public sealed class CWikiFallen
{
	public CWikiFallen(CWikiRecord r)
	{
		Record = r;
		Build();
	}

	public CWikiRecord Record { get; }

	/// <summary>Every loss, in the order they fell - by the hour, then divisions, wings, fleets and ships, then by id.</summary>
	public List<CWikiLoss> All { get; } = new();

	private readonly Dictionary<int, CWikiLoss> _units = new();
	private readonly Dictionary<int, CWikiLoss> _ships = new();

	/// <summary>A unit's loss - a division's, a wing's, a fleet's lost whole - or null for one not lost.</summary>
	public CWikiLoss? OfUnit(int unit) => _units.GetValueOrDefault(unit);

	/// <summary>A ship's sinking, or null for one not sunk (or a convoy's).</summary>
	public CWikiLoss? OfShip(int ship) => _ships.GetValueOrDefault(ship);

	/// <summary>A country's losses, in the order they fell.</summary>
	public List<CWikiLoss> OfCountry(string tag) => All.Where(l => l.Owner == tag).ToList();

	/// <summary>A war's losses, both sides', in the order they fell.</summary>
	public List<CWikiLoss> OfWar(int war) => All.Where(l => l.War == war).ToList();

	/// <summary>
	/// Whether a removal is a loss the memorial tells: not merged, disbanded or gone unexplained, as every page counts a
	/// loss; nor removed by an event - BlackICE's events take divisions and ships away by the hundred as they reorganise an
	/// army - nor a rising's units dispersing as it ends.
	/// </summary>
	public static bool Lost(EUnitRemoval reason) => CWikiCategories.IsLoss(reason) && reason is not (EUnitRemoval.Script or EUnitRemoval.RebelsGone);

	private void Build()
	{
		CWikiRecord r = Record;
		CPlaythroughTable removed = r.T("unit_removed"), units = r.T("battle_unit"), sunk = r.T("ship_sunk"), pockets = r.T("pocket_unit"),
			started = r.T("pocket_started"), created = r.T("unit_created");
		int rUnit = CWikiRecord.C(removed, "unit"), rOwner = CWikiRecord.C(removed, "owner"), rProvince = CWikiRecord.C(removed, "province"),
			rReason = CWikiRecord.C(removed, "reason"), rLeader = CWikiRecord.C(removed, "leader");
		for (int row = 0; row < removed.Count; row++)
		{
			var reason = (EUnitRemoval)removed[row, rReason];
			int unit = removed[row, rUnit];
			EUnitKind kind = r.UnitKind(unit);
			// A fleet is told by its ships, which leave the game with it; the AI's units of nothing, made and gone within the hour, by none.
			if (!Lost(reason) || kind is not (EUnitKind.Division or EUnitKind.Air) || !r.HeldAny(unit) || _units.ContainsKey(unit))
			{
				continue;
			}
			long hour = removed.Hours[row];
			string owner = r.Text(removed[row, rOwner]);
			int engagement = EngagementAt(unit, hour, removed[row, rProvince]);
			int pocketRow = pockets.Where(CWikiRecord.C(pockets, "unit"), unit).FirstOrDefault(-1);
			int pocket = pocketRow < 0 ? 0 : pockets[pocketRow, CWikiRecord.C(pockets, "pocket")];
			int carrier = reason == EUnitRemoval.PassengerLost ? CarrierOf(unit, hour) : 0;
			// A passenger's engagement is its carrier's: the battle the fleet carrying it lost its last ship in.
			if (carrier != 0 && engagement == 0)
			{
				engagement = CarrierEngagement(carrier, hour);
			}
			int war = engagement != 0 && r.IsEngagement(engagement) ? r.Eng(engagement).War : 0;
			if (war == 0 && pocket != 0 && started.Where(CWikiRecord.C(started, "pocket"), pocket).FirstOrDefault(-1) is int p and >= 0)
			{
				war = started[p, CWikiRecord.C(started, "war")];
			}
			if (war == 0)
			{
				war = OnlyWar(owner, "", hour);
			}
			int made = created.Where(CWikiRecord.C(created, "unit"), unit).FirstOrDefault(-1);
			string type = made < 0 ? "" : r.Text(created[made, CWikiRecord.C(created, "type")]);
			var loss = new CWikiLoss(kind == EUnitKind.Division ? EWikiLossKind.Division : EWikiLossKind.AirWing, unit, owner, hour, removed[row, rProvince], reason, removed[row, rLeader], engagement, war, pocket, carrier, 0, 0, type);
			_units[unit] = loss;
			All.Add(loss);
		}

		CPlaythroughTable raids = r.T("convoy_raid");
		for (int row = 0; row < sunk.Count; row++)
		{
			int ship = sunk[row, CWikiRecord.C(sunk, "brigade")];
			if (r.IsConvoyShip(ship) || _ships.ContainsKey(ship))
			{
				continue;
			}
			long hour = sunk.Hours[row];
			string owner = r.Text(sunk[row, CWikiRecord.C(sunk, "owner")]);
			int battle = sunk[row, CWikiRecord.C(sunk, "battle")];
			int engagement = battle != 0 && r.IsEngagement(battle) ? battle : 0;
			int by = sunk[row, CWikiRecord.C(sunk, "by")];
			int fleet = r.UnitOfBrigadeAt(ship, hour);
			int province = engagement != 0 ? r.Eng(engagement).Province : 0;
			int war = engagement != 0 ? r.Eng(engagement).War : 0;
			var reason = EUnitRemoval.Sunk;
			int leader = FleetLeaderAt(fleet, hour);
			// Its fleet gone in the same hour: where the fleet was lost. A ship told sunk with neither a battle nor a firer went
			// with its fleet as the fleet left the game (CCombatRetreat.RemoveFromGame lists every ship still in it), and
			// is lost as the fleet was - a fleet merged or disbanded, or one removed by an event, loses no ship; one gone
			// with no fleet leaving was taken away by an event's remove_brigade.
			int gone = fleet == 0 ? -1 : removed.Where(rUnit, fleet, hour, hour + 1).LastOrDefault(-1);
			if (engagement == 0 && by == 0)
			{
				if (gone < 0 || !Lost((EUnitRemoval)removed[gone, rReason]))
				{
					continue;
				}
				reason = (EUnitRemoval)removed[gone, rReason];
				leader = removed[gone, rLeader];
				engagement = EngagementAt(fleet, removed.Hours[gone], removed[gone, rProvince]);
				war = engagement != 0 ? r.Eng(engagement).War : 0;
			}
			if (province == 0 && gone >= 0)
			{
				province = removed[gone, rProvince];
			}
			// A raider's ship sunk by a convoy's escorts: the raid of its fleet in that hour, where it was and its war.
			if (engagement == 0 && fleet != 0 && raids.Where(CWikiRecord.C(raids, "unit"), fleet, hour, hour + 1).LastOrDefault(-1) is int raid and >= 0)
			{
				province = raids[raid, CWikiRecord.C(raids, "province")];
				war = raids[raid, CWikiRecord.C(raids, "war")];
			}
			if (war == 0)
			{
				string enemy = by != 0 ? OwnerOfBrigade(by, hour) : "";
				war = OnlyWar(owner, enemy, hour);
			}
			var loss = new CWikiLoss(EWikiLossKind.Ship, ship, owner, hour, province, reason, leader, engagement, war, 0, 0, fleet, by,
				r.Text(sunk[row, CWikiRecord.C(sunk, "type")]));
			_ships[ship] = loss;
			All.Add(loss);
		}
		All.Sort((a, b) => a.Hour != b.Hour ? a.Hour.CompareTo(b.Hour) : a.Kind != b.Kind ? a.Kind.CompareTo(b.Kind) : a.Id.CompareTo(b.Id));
	}

	/// <summary>
	/// The engagement a unit was lost in: one it left in the hour it went (<c>battle_unit</c>, written as a unit leaves a
	/// battle) - of two, the one fought at the province it went in. 0 for none.
	/// </summary>
	private int EngagementAt(int unit, long hour, int province)
	{
		CWikiRecord r = Record;
		CPlaythroughTable units = r.T("battle_unit");
		var rows = units.Where(CWikiRecord.C(units, "unit"), unit, hour, hour + 1)
			.Select(row => units[row, CWikiRecord.C(units, "battle")]).Where(r.IsEngagement).ToList();
		return rows.Count == 0 ? 0 : rows.FirstOrDefault(n => r.Eng(n).Province == province, rows[0]);
	}

	/// <summary>
	/// The fleet or air unit a passenger was lost aboard: the last it boarded (<c>unit_carried</c>) and never got off, gone
	/// from the game in the same hour. 0 where the record does not say - a record from before passages were kept.
	/// </summary>
	private int CarrierOf(int unit, long hour)
	{
		CWikiRecord r = Record;
		CPlaythroughTable carried = r.T("unit_carried"), removed = r.T("unit_removed");
		int last = carried.Where(CWikiRecord.C(carried, "unit"), unit, 0, hour + 1).LastOrDefault(-1);
		if (last < 0 || carried[last, CWikiRecord.C(carried, "boarded")] != 1)
		{
			return 0;
		}
		int carrier = carried[last, CWikiRecord.C(carried, "carrier")];
		return removed.Where(CWikiRecord.C(removed, "unit"), carrier, hour, hour + 1).Count > 0 ? carrier : 0;
	}

	/// <summary>The engagement a carrier was lost in, in an hour: a ship of its sunk in a battle then, else one it left then.</summary>
	private int CarrierEngagement(int carrier, long hour)
	{
		CWikiRecord r = Record;
		CPlaythroughTable sunk = r.T("ship_sunk"), removed = r.T("unit_removed");
		for (int row = sunk.FirstAtOrAfter(hour); row < sunk.Count && sunk.Hours[row] < hour + 1; row++)
		{
			int battle = sunk[row, CWikiRecord.C(sunk, "battle")];
			if (battle != 0 && r.IsEngagement(battle) && r.UnitOfBrigadeAt(sunk[row, CWikiRecord.C(sunk, "brigade")], hour) == carrier)
			{
				return battle;
			}
		}
		int gone = removed.Where(CWikiRecord.C(removed, "unit"), carrier, hour, hour + 1).FirstOrDefault(-1);
		return EngagementAt(carrier, hour, gone < 0 ? 0 : removed[gone, CWikiRecord.C(removed, "province")]);
	}

	/// <summary>A fleet's commander at an hour: the last the record told it given by then (<c>unit_leader</c>), 0 for none.</summary>
	private int FleetLeaderAt(int fleet, long hour)
	{
		if (fleet == 0)
		{
			return 0;
		}
		CPlaythroughTable leaders = Record.T("unit_leader");
		int last = leaders.Where(CWikiRecord.C(leaders, "unit"), fleet, 0, hour + 1).LastOrDefault(-1);
		return last < 0 ? 0 : leaders[last, CWikiRecord.C(leaders, "to")];
	}

	/// <summary>The country of the unit a ship or group was in at an hour, as the record told it.</summary>
	private string OwnerOfBrigade(int brigade, long hour)
	{
		int unit = Record.UnitOfBrigadeAt(brigade, hour);
		if (unit == 0)
		{
			return "";
		}
		CPlaythroughTable owners = Record.T("unit_owner"), created = Record.T("unit_created");
		int handed = owners.Where(CWikiRecord.C(owners, "unit"), unit, 0, hour + 1).LastOrDefault(-1);
		if (handed >= 0)
		{
			return Record.Text(owners[handed, CWikiRecord.C(owners, "to")]);
		}
		int made = created.Where(CWikiRecord.C(created, "unit"), unit).FirstOrDefault(-1);
		return made < 0 ? "" : Record.Text(created[made, CWikiRecord.C(created, "owner")]);
	}

	private readonly Dictionary<string, List<(int War, int Side, long Joined, long Left)>> _wars = new();
	private Dictionary<int, long>? _warEnds;

	/// <summary>
	/// The one war a country was fighting at an hour - against a given enemy, where one is known - or 0 where it was in
	/// none, or in more than one: a loss tied to no battle is put in a war only where nothing else could be meant.
	/// </summary>
	public int OnlyWar(string owner, string enemy, long hour)
	{
		if (owner.Length == 0)
		{
			return 0;
		}
		if (_warEnds is null)
		{
			_warEnds = new();
			CPlaythroughTable ended = Record.T("war_ended");
			for (int row = 0; row < ended.Count; row++)
			{
				_warEnds.TryAdd(ended[row, CWikiRecord.C(ended, "war")], ended.Hours[row]);
			}
		}
		var at = In(owner, hour);
		if (enemy.Length > 0 && enemy != owner)
		{
			var theirs = In(enemy, hour);
			at = at.Where(m => theirs.Any(t => t.War == m.War && t.Side != m.Side)).ToList();
		}
		return at.Count == 1 ? at[0].War : 0;
	}

	private List<(int War, int Side)> In(string tag, long hour)
	{
		if (!_wars.TryGetValue(tag, out var wars))
		{
			_wars[tag] = wars = Record.CountryWars(tag);
		}
		return wars.Where(m => (m.Joined < 0 || m.Joined <= hour) && (m.Left < 0 || m.Left >= hour)
				&& (!_warEnds!.TryGetValue(m.War, out long end) || end >= hour) && (m.Joined >= 0 || WarBegan(m.War) <= hour))
			// Its side at the hour: one that changed sides is the enemy of its former allies only from then.
			.Select(m => (m.War, Record.SideAt(m.War, tag, hour) is > 0 and int side ? side : m.Side)).ToList();
	}

	/// <summary>When a war began as the record told it, or the record's start for one fought as it began.</summary>
	private long WarBegan(int war)
	{
		CPlaythroughTable begun = Record.T("war_started");
		int row = begun.Where(CWikiRecord.C(begun, "war"), war).FirstOrDefault(-1);
		return row < 0 ? 0 : begun.Hours[row];
	}

	// ---- Words ---------------------------------------------------------------------------------------------------------

	/// <summary>A loss's name, a link to its page: a ship's, else its unit's.</summary>
	public List<CWikiRun> Name(CWikiLoss loss) => loss.Kind == EWikiLossKind.Ship ? Ship(Record, loss.Id) : Unit(Record, loss.Id);

	/// <summary>The name as a sortable table's key takes it.</summary>
	public string NameText(CWikiLoss loss) => loss.Kind == EWikiLossKind.Ship ? Record.ShipName(loss.Id) : Record.UnitName(loss.Id);

	/// <summary>What it was, as a cell gives it: "Division (Infantry)", "Air wing (Interceptor)", "Destroyer".</summary>
	public string What(CWikiLoss loss)
	{
		CWikiWords w = Record.Words;
		string type = loss.Type.Length > 0 ? w.Game(loss.Type).Trim() : "";
		return loss.Kind switch
		{
			EWikiLossKind.Ship => type.Length > 0 ? type : w.Text("WIKI_FALLEN_SHIP", "Ship"),
			EWikiLossKind.AirWing => type.Length > 0 ? w.Text("WIKI_FALLEN_WING_OF", "Air wing ($TYPE$)", ("TYPE", type)) : w.Text("WIKI_FALLEN_WING", "Air wing"),
			_ => type.Length > 0 ? w.Text("WIKI_FALLEN_DIVISION_OF", "Division ($TYPE$)", ("TYPE", type)) : w.Text("WIKI_FALLEN_DIVISION", "Division"),
		};
	}

	/// <summary>
	/// How it was lost, as a cell gives it, from the record's reason worded as the unit's page words it, and what the record
	/// ties it to: "Shattered in the Battle of Kiev", "Destroyed with no way to retreat in the Gurbo pocket", "Lost with the
	/// 2. Transportflotte, which was carrying it", a ship "Sunk in the Battle of the North Sea", "Sunk" where the record
	/// names a firer and no battle; a ship gone with its fleet as its fleet was lost ("Lost with its base").
	/// </summary>
	public List<CWikiRun> Cause(CWikiLoss loss)
	{
		CWikiRecord r = Record;
		CWikiWords w = r.Words;
		string why = CWikiUnitPage.Why(w, loss.Reason);
		if (loss.Kind == EWikiLossKind.Ship && loss.Reason == EUnitRemoval.Sunk)
		{
			return loss.Engagement != 0 ? w.Runs("WIKI_FALLEN_SUNK_IN", "Sunk in the $BATTLE$", ("BATTLE", Battle(r, loss.Engagement))) : Plain(why);
		}
		if (loss.Carrier != 0)
		{
			return w.Runs("WIKI_FALLEN_LOST_WITH", "Lost with the $CARRIER$, which was carrying it", ("CARRIER", Unit(r, loss.Carrier)));
		}
		if (loss.Engagement != 0)
		{
			return w.Runs("WIKI_FALLEN_IN_BATTLE", "$WHY$ in the $BATTLE$", ("WHY", Plain(why)), ("BATTLE", Battle(r, loss.Engagement)));
		}
		if (loss.Pocket != 0 && PocketRow(loss.Pocket) is int row and >= 0)
		{
			return w.Runs("WIKI_FALLEN_IN_POCKET", "$WHY$ in the $POCKET$", ("WHY", Plain(why)),
				("POCKET", new List<CWikiRun> { new(CWikiPocketPage.Name(r, row), new CWikiAddress(EWikiKind.Pocket, loss.Pocket.ToString())) }));
		}
		return Plain(why);
	}

	private int PocketRow(int pocket)
	{
		CPlaythroughTable started = Record.T("pocket_started");
		return started.Where(CWikiRecord.C(started, "pocket"), pocket).FirstOrDefault(-1);
	}

	/// <summary>Its last commander as a cell gives him, a link, or a dash.</summary>
	public List<CWikiRun> LastCommander(CWikiLoss loss) => loss.Leader != 0 ? Leader(Record, loss.Leader) : Plain("–");

	/// <summary>Where it was lost, a link, or a dash where the record does not say.</summary>
	public List<CWikiRun> Place(CWikiLoss loss) => loss.Province > 0 ? Province(Record, loss.Province) : Plain("–");

	/// <summary>
	/// A sortable table of losses in the order given: date, the unit or ship, its country (a flag, where
	/// <paramref name="country"/>), what it was, where, how, and its last commander.
	/// </summary>
	public CWikiTable Table(IEnumerable<CWikiLoss> losses, bool country, int cap)
	{
		CWikiWords w = Record.Words;
		var table = new CWikiTable { Sortable = true, Cap = cap };
		table.Columns.Add((w.Text("WIKI_COL_DATE", "Date"), false));
		table.Columns.Add((w.Text("WIKI_COL_NAME", "Name"), false));
		if (country)
		{
			table.Columns.Add((w.Text("WIKI_COL_COUNTRY", "Country"), false));
		}
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_TYPE", "Type"), false), (w.Text("WIKI_COL_PLACE", "Place"), false),
			(w.Text("WIKI_COL_CAUSE", "Cause"), false), (w.Text("WIKI_COL_LAST_COMMANDER", "Last commander"), false) });
		foreach (CWikiLoss loss in losses)
		{
			var cells = new List<List<CWikiRun>> { Plain(w.ShortDate(loss.Hour)), Name(loss) };
			var keys = new List<IComparable> { loss.Hour, NameText(loss) };
			if (country)
			{
				cells.Add(loss.Owner.Length > 0 ? new List<CWikiRun> { new(Record.Country(loss.Owner), new CWikiAddress(EWikiKind.Country, loss.Owner), Flag: loss.Owner, FlagOnly: true) } : Plain("–"));
				keys.Add(Record.Country(loss.Owner));
			}
			string what = What(loss);
			var cause = Cause(loss);
			cells.AddRange(new[] { Plain(what), Place(loss), cause, LastCommander(loss) });
			keys.AddRange(new IComparable[] { what, loss.Province > 0 ? Record.Province(loss.Province) : "", string.Concat(cause.Select(c => c.Text)),
				loss.Leader != 0 ? Record.Leader(loss.Leader) : "" });
			table.Rows.Add((cells, false));
			table.Keys.Add(keys.ToArray());
		}
		return table;
	}

	/// <summary>A count of losses by kind in words: "12 divisions, three air wings and 41 ships".</summary>
	public string Counts(IEnumerable<CWikiLoss> losses)
	{
		CWikiWords w = Record.Words;
		var list = losses.ToList();
		var parts = new List<string>();
		void Part(EWikiLossKind kind, string key, string one, string many)
		{
			int n = list.Count(l => l.Kind == kind);
			if (n > 0)
			{
				parts.Add(w.Counted(n, key, one, many));
			}
		}
		Part(EWikiLossKind.Division, "WIKI_N_DIVISIONS", "division", "divisions");
		Part(EWikiLossKind.AirWing, "WIKI_N_AIR_WINGS", "air wing", "air wings");
		Part(EWikiLossKind.Ship, "WIKI_N_SHIPS", "ship", "ships");
		return w.And(parts);
	}

	/// <summary>The note under a table of losses: what each column is from, and the rules that tie a loss to a battle and a war.</summary>
	public string Note() => Record.Words.Text("WIKI_NOTE_FALLEN",
		"Every division, air wing and ship lost - not merged, disbanded or removed by an event, nor a rising's dispersing - with its country, type and place as the record told them as it went; a fleet's ships, each with the fleet's end where they went with it. Cause: the reason the game gave as it removed the unit; a battle only where the unit left it in the hour it was lost, a ship's the battle it was sunk in. Last commander: the unit's as it went, a ship's its fleet's then. A convoy's escorts and transports, which the game counts and does not name, are not listed.");

	/// <summary>The rule a loss is put in a war by, printed under a page that groups them so.</summary>
	public string WarRule() => Record.Words.Text("WIKI_NOTE_FALLEN_WAR",
		"A loss is put in a war by the battle it was lost in, else the encirclement it was lost in, else as the one war its country was fighting then - against the sinker's country, where the record names one. A loss that fits none of these, or more than one war, is told apart.");

	/// <summary>
	/// Whether a loss was a last stand, as the Wiki counts one: a division destroyed with no way to retreat in a land
	/// battle it was defending, in the province it stood in, having defended in two of that battle's engagements or more
	/// and attacked in none - each engagement it was in a <c>battle_unit</c> row.
	/// </summary>
	public bool LastStand(CWikiLoss loss, out int engagements)
	{
		engagements = 0;
		CWikiRecord r = Record;
		if (loss.Kind != EWikiLossKind.Division || loss.Reason != EUnitRemoval.NoRetreat || loss.Engagement == 0 || !r.IsEngagement(loss.Engagement))
		{
			return false;
		}
		var lostIn = r.Eng(loss.Engagement);
		if (lostIn.Kind != ECombatKind.Land || lostIn.Province != loss.Province)
		{
			return false;
		}
		int battle = r.BattleOf(loss.Engagement);
		CPlaythroughTable units = r.T("battle_unit");
		var fought = new HashSet<int>();
		foreach (int row in units.Where(CWikiRecord.C(units, "unit"), loss.Id))
		{
			int n = units[row, CWikiRecord.C(units, "battle")];
			if (!r.IsEngagement(n) || r.BattleOf(n) != battle)
			{
				continue;
			}
			if (r.Camp(n, units[row, CWikiRecord.C(units, "side")]) != 2)
			{
				return false;
			}
			fought.Add(n);
		}
		engagements = fought.Count;
		return engagements >= 2;
	}

	/// <summary>The rule a last stand is told by, printed under it.</summary>
	public string LastStandRule() => Record.Words.Text("WIKI_NOTE_LAST_STAND",
		"A last stand, as the Wiki counts one: a division destroyed with no way to retreat in a land battle it was defending, in the province it stood in, having defended in two of that battle's engagements or more and attacked in none.");
}
