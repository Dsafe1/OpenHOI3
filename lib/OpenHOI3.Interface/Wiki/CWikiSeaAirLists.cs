using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The list articles of losses at sea and in the air (<c>docs/mechanics/wiki.md</c>, section 4, *The memorial*), under
/// <c>wiki://list/</c> beside the records' lists: the divisions lost at sea with the fleets carrying them, the sea zones by
/// ships sunk in them, the air wings by warships sunk and the ace wings by air strength shot down - each figure exact for
/// what its heading says, the rule printed under it.
/// </summary>
public static class CWikiSeaAirLists
{
	public static readonly string[] Keys = { "divisions-lost-at-sea", "sea-zones-by-ships-sunk", "air-wings-by-ships-sunk", "ace-air-wings" };

	/// <summary>The air strength a wing's fire must have shot down to be an ace, in thousandths of a point: 500 points.</summary>
	public const long AceThousandths = 500_000;

	public static string? Title(CWikiWords w, string key) => key switch
	{
		"divisions-lost-at-sea" => w.Text("WIKI_LIST_LOST_AT_SEA", "List of divisions lost at sea"),
		"sea-zones-by-ships-sunk" => w.Text("WIKI_LIST_SEA_ZONES", "List of sea zones by ships sunk"),
		"air-wings-by-ships-sunk" => w.Text("WIKI_LIST_SHIP_KILLERS", "List of air wings by warships sunk"),
		"ace-air-wings" => w.Text("WIKI_LIST_ACES", "List of ace air wings"),
		_ => null,
	};

	/// <summary>A list's page, or null for a key that is none of these - which the records' lists then answer.</summary>
	public static CWikiPage? Build(CWikiRecord r, string key) => Build(r, key, null);

	public static CWikiPage? Build(CWikiRecord r, string key, CWikiAccess? access)
	{
		CWikiWords w = r.Words;
		if (Title(w, key) is not { } title)
		{
			return null;
		}
		var page = new CWikiPage(new CWikiAddress(EWikiKind.List, key), title)
		{
			Kind = w.Text("WIKI_KIND_LIST", "List"),
		};
		switch (key)
		{
			case "divisions-lost-at-sea":
				LostAtSea(r, page, access);
				break;
			case "sea-zones-by-ships-sunk":
				SeaZones(r, page, access);
				break;
			case "air-wings-by-ships-sunk":
				ShipKillers(r, page, access);
				break;
			default:
				Aces(r, page, access);
				break;
		}
		return page;
	}

	/// <summary>The lists' index's section of these: "At sea and in the air", a line each, and the lists of shipwrecks.</summary>
	public static void AddIndexSection(CWikiRecord r, CWikiPage page, CWikiAccess? access = null)
	{
		var list = new CWikiList();
		list.Items.AddRange(IndexItems(r, access));
		var section = new CWikiSection(r.Words.Text("WIKI_LISTS_SEA_AIR", "At sea and in the air"));
		section.Blocks.Add(new CWikiBlock { List = list });
		page.Sections.Add(section);
	}

	/// <summary>Each list's line in the lists' index, with who leads it where it ranks.</summary>
	public static IEnumerable<List<CWikiRun>> IndexItems(CWikiRecord r, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		foreach (string key in Keys)
		{
			var item = new List<CWikiRun> { new(Title(w, key)!, new CWikiAddress(EWikiKind.List, key)) };
			string? leader = key switch
			{
				"divisions-lost-at-sea" when AtSea(r, access) is { Count: > 0 } lost => w.Counted(lost.Count, "WIKI_N_DIVISIONS", "division", "divisions"),
				"sea-zones-by-ships-sunk" when SeaZoneRows(r, access) is { Count: > 0 } zones => w.Text("WIKI_LISTS_LEADER", "led by $NAME$ ($N$)", ("NAME", r.Province(zones[0].Zone)),
					("N", CWikiWords.Figure(zones[0].Warships + zones[0].Convoy))),
				"air-wings-by-ships-sunk" when Killers(r, access) is { Count: > 0 } killers => w.Text("WIKI_LISTS_LEADER", "led by $NAME$ ($N$)", ("NAME", r.UnitName(killers[0].Wing)),
					("N", CWikiWords.Figure(killers[0].Sunk))),
				"ace-air-wings" when ShotDown(r, access).Where(p => p.Value >= AceThousandths).OrderByDescending(p => p.Value).FirstOrDefault() is { Key: > 0 } ace =>
					w.Text("WIKI_LISTS_LEADER", "led by $NAME$ ($N$)", ("NAME", r.UnitName(ace.Key)), ("N", CWikiWords.TenthsDown(ace.Value))),
				_ => null,
			};
			if (leader is not null)
			{
				item.Add(new CWikiRun(" — " + leader, Muted: true));
			}
			yield return item;
		}
		yield return new List<CWikiRun> { new(CWikiShipwrecksPage.IndexTitle(w), CWikiShipwrecksPage.Index) };
	}

	private static List<CWikiRun> FlagCell(CWikiRecord r, string tag) => tag.Length > 0
		? new List<CWikiRun> { new(r.Country(tag), new CWikiAddress(EWikiKind.Country, tag), Flag: tag, FlagOnly: true) }
		: Plain("–");

	/// <summary>How many a list ranks, as the records' lists say it: "46 are ranked.", "The first 500 are ranked."</summary>
	private static string Ranked(CWikiWords w, int count) => count < CWikiCategories.Most
		? w.Text("WIKI_LIST_N", "$N$ are ranked.", ("N", CWikiWords.Capital(w.Count(count))))
		: w.Text("WIKI_LIST_MOST", "The first $N$ are ranked.", ("N", CWikiWords.Figure(count)));

	// ---- Divisions lost at sea ---------------------------------------------------------------------------------------------

	/// <summary>
	/// The divisions lost with the fleet carrying them: their reason "lost with the ships or aircraft carrying it", and the
	/// carrier a fleet - or, where the record tells no carrier (a record from before passages were kept), lost in a sea zone.
	/// </summary>
	public static List<CWikiLoss> AtSea(CWikiRecord r, CWikiAccess? access = null) => r.Fallen.All.Where(l => l.Kind == EWikiLossKind.Division && l.Reason == EUnitRemoval.PassengerLost
		&& (l.Carrier != 0 ? r.UnitKind(l.Carrier) == EUnitKind.Navy : l.Province > 0 && l.Province < r.State.Provinces.Count && r.State.Province(l.Province).IsSea)
		&& (access is not { FullAccess: false }
			|| (access.IsUnitKnown(l.Id) && (access.HasFullCountryAccess(l.Owner) || l.Hour <= access.KnownUpToHour(l.Owner) || (l.Engagement != 0 && access.IsBattleVisible(l.Engagement))))))
		.ToList();

	private static void LostAtSea(CWikiRecord r, CWikiPage page, CWikiAccess? access)
	{
		CWikiWords w = r.Words;
		var lost = AtSea(r, access);
		if (lost.Count == 0)
		{
			page.Lead.AddRange(Plain(w.Text("WIKI_LOST_AT_SEA_NONE_SINCE", "No division has been lost at sea since $START$.", ("START", w.Date(r.Began)))));
			return;
		}
		var countries = lost.GroupBy(l => l.Owner).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).ToList();
		string divisions = CWikiWords.Capital(w.Counted(lost.Count, "WIKI_N_DIVISIONS", "division", "divisions"));
		if (lost.Count == 1)
		{
			page.Lead.AddRange(w.Runs("WIKI_LOST_AT_SEA_LEAD_ONE", "One division has gone down with the ships carrying it: the $UNIT$ of $COUNTRY$, on $DATE$.",
				("UNIT", Unit(r, lost[0].Id)), ("COUNTRY", Plain(CWikiWarPage.NameText(r, lost[0].Owner))), ("DATE", Plain(w.Date(lost[0].Hour)))));
		}
		else if (countries.Count == 1)
		{
			page.Lead.AddRange(Plain(w.Text("WIKI_LOST_AT_SEA_LEAD_ALL", "$N$ have gone down with the ships carrying them, from $FIRST$ to $LAST$, all of them $COUNTRY$'s.",
				("N", divisions), ("FIRST", w.Date(lost[0].Hour)), ("LAST", w.Date(lost[^1].Hour)), ("COUNTRY", CWikiWarPage.NameText(r, countries[0].Key)))));
		}
		else if (countries[1].Count() == countries[0].Count())
		{
			page.Lead.AddRange(Plain(w.Text("WIKI_LOST_AT_SEA_LEAD_EVEN", "$N$ have gone down with the ships carrying them, from $FIRST$ to $LAST$.",
				("N", divisions), ("FIRST", w.Date(lost[0].Hour)), ("LAST", w.Date(lost[^1].Hour)))));
		}
		else
		{
			page.Lead.AddRange(Plain(w.Text("WIKI_LOST_AT_SEA_LEAD",
				"$N$ have gone down with the ships carrying them, from $FIRST$ to $LAST$; the most, $M$, were $COUNTRY$'s.",
				("N", divisions), ("FIRST", w.Date(lost[0].Hour)), ("LAST", w.Date(lost[^1].Hour)),
				("M", w.Count(countries[0].Count())), ("COUNTRY", CWikiWarPage.NameText(r, countries[0].Key)))));
		}
		var table = new CWikiTable { Sortable = true, Cap = 25 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_DATE", "Date"), false), (w.Text("WIKI_COL_DIVISION", "Division"), false), (w.Text("WIKI_COL_COUNTRY", "Country"), false),
			(w.Text("WIKI_COL_CARRIER", "Carried by"), false), (w.Text("WIKI_COL_PLACE", "Place"), false), (w.Text("WIKI_COL_BATTLE", "Battle"), false) });
		foreach (CWikiLoss loss in lost)
		{
			bool showCarrier = loss.Carrier != 0 && (access is not { FullAccess: false } || access.IsUnitKnown(loss.Carrier));
			bool showBattle = loss.Engagement != 0 && (access is not { FullAccess: false } || access.IsBattleVisible(loss.Engagement));
			table.Rows.Add((new List<List<CWikiRun>> { Plain(w.ShortDate(loss.Hour)), Unit(r, loss.Id), FlagCell(r, loss.Owner),
				showCarrier ? Unit(r, loss.Carrier) : Plain("–"), r.Fallen.Place(loss), showBattle ? Battle(r, loss.Engagement) : Plain("–") }, false));
			table.Keys.Add(new IComparable[] { loss.Hour, r.UnitName(loss.Id), r.Country(loss.Owner), showCarrier ? r.UnitName(loss.Carrier) : "",
				loss.Province > 0 ? r.Province(loss.Province) : "", showBattle ? r.BattleName(loss.Engagement) : "" });
		}
		var section = new CWikiSection(w.Text("WIKI_LOST_AT_SEA_SECTION", "Divisions"));
		section.Blocks.Add(new CWikiBlock { Table = table, Hint = w.Text("WIKI_NOTE_LOST_AT_SEA",
			"A division lost with the ships carrying it, as the game gave the reason it removed it; carried by: the fleet it last boarded and never left, gone from the game in the same hour; battle: the one the fleet lost its last ship in, where it was one. The game keeps no crews and no men aboard a ship: a division's men are not counted here."),
			// Only a record begun before passages were kept names no carrier (AtSea).
			Note = lost.Any(l => l.Carrier == 0) ? w.Text("WIKI_NOTE_LOST_AT_SEA_OLD",
				"A division with no carrier is from before the Wiki kept what carried a division: it is listed where it was lost, in a sea zone.") : null });
		page.Sections.Add(section);
	}

	// ---- Sea zones -----------------------------------------------------------------------------------------------------

	/// <summary>
	/// Each sea zone's losses: warships sunk there (in a battle fought there, or a raider's ship sunk raiding there), convoy
	/// ships its raids sank, its raids and its battles - the greatest by ships sunk first.
	/// </summary>
	public static List<(int Zone, long Warships, long Convoy, int Raids, int Battles)> SeaZoneRows(CWikiRecord r, CWikiAccess? access = null)
	{
		bool restricted = access is { FullAccess: false };
		var rows = new Dictionary<int, (long Warships, long Convoy, int Raids, int Battles)>();
		bool Sea(int p) => p > 0 && p < r.State.Provinces.Count && r.State.Province(p).IsSea;
		foreach (CWikiLoss loss in r.Fallen.All.Where(l => l.IsSunk && Sea(l.Province) && (!restricted || access!.IsShipKnown(l.Id))))
		{
			var was = rows.GetValueOrDefault(loss.Province);
			rows[loss.Province] = (was.Warships + 1, was.Convoy, was.Raids, was.Battles);
		}
		CPlaythroughTable raids = r.T("convoy_raid");
		for (int row = 0; row < raids.Count; row++)
		{
			int zone = raids[row, CWikiRecord.C(raids, "province")];
			if (Sea(zone))
			{
				if (restricted)
				{
					string convoy = r.Text(raids[row, CWikiRecord.C(raids, "convoy")]);
					string raider = r.Text(raids[row, CWikiRecord.C(raids, "raider")]);
					if (!access!.HasFullCountryAccess(convoy) && !access.HasFullCountryAccess(raider) && raids.Hours[row] > access.KnownUpToHour(convoy))
					{
						continue;
					}
				}
				var was = rows.GetValueOrDefault(zone);
				long sunk = raids[row, CWikiRecord.C(raids, "escorts_before")] - raids[row, CWikiRecord.C(raids, "escorts_after")]
					+ raids[row, CWikiRecord.C(raids, "transports_before")] - raids[row, CWikiRecord.C(raids, "transports_after")];
				rows[zone] = (was.Warships, was.Convoy + sunk, was.Raids + 1, was.Battles);
			}
		}
		foreach (int battle in r.AllBattles())
		{
			if (restricted && !access!.IsBattleVisible(battle))
			{
				continue;
			}
			int zone = r.Eng(battle).Province;
			if (Sea(zone))
			{
				var was = rows.GetValueOrDefault(zone);
				rows[zone] = (was.Warships, was.Convoy, was.Raids, was.Battles + 1);
			}
		}
		return rows.Where(p => p.Value.Warships + p.Value.Convoy > 0).OrderByDescending(p => p.Value.Warships + p.Value.Convoy).ThenByDescending(p => p.Value.Warships)
			.ThenBy(p => p.Key).Select(p => (p.Key, p.Value.Warships, p.Value.Convoy, p.Value.Raids, p.Value.Battles)).Take(CWikiCategories.Most).ToList();
	}

	private static void SeaZones(CWikiRecord r, CWikiPage page, CWikiAccess? access)
	{
		CWikiWords w = r.Words;
		var zones = SeaZoneRows(r, access);
		page.Lead.AddRange(Plain(w.Text("WIKI_SEA_ZONES_LEAD", "The sea zones where most ships went down: the warships sunk in battles fought there, and the convoy ships raids there sank, which the game counts and does not name.")
			+ " " + (zones.Count == 0 ? w.Text("WIKI_LIST_NONE", "There is nothing to rank yet.") : Ranked(w, zones.Count))));
		if (zones.Count == 0)
		{
			return;
		}
		var table = new CWikiTable { Sortable = true, Cap = 25 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_RANK", "Rank"), true), (w.Text("WIKI_COL_SEA_ZONE", "Sea zone"), false), (w.Text("WIKI_COL_WARSHIPS_SUNK", "Warships sunk"), true),
			(w.Text("WIKI_COL_CONVOY_SHIPS_SUNK", "Convoy ships sunk"), true), (w.Text("WIKI_COL_SHIPS_SUNK_ALL", "Ships sunk"), true), (w.Text("WIKI_COL_RAIDS", "Raids"), true),
			(w.Text("WIKI_COL_BATTLES", "Battles"), true) });
		for (int i = 0; i < zones.Count; i++)
		{
			var z = zones[i];
			string Cell(long n) => n > 0 ? CWikiWords.Figure(n) : "–";
			table.Rows.Add((new List<List<CWikiRun>> { Plain((i + 1).ToString(CultureInfo.InvariantCulture)), Province(r, z.Zone), Plain(Cell(z.Warships)), Plain(Cell(z.Convoy)),
				Plain(CWikiWords.Figure(z.Warships + z.Convoy)), Plain(Cell(z.Raids)), Plain(Cell(z.Battles)) }, false));
			table.Keys.Add(new IComparable[] { (long)i, r.Province(z.Zone), z.Warships, z.Convoy, z.Warships + z.Convoy, (long)z.Raids, (long)z.Battles });
		}
		var section = new CWikiSection(Title(w, "sea-zones-by-ships-sunk")!);
		section.Blocks.Add(new CWikiBlock { Table = table, Hint = w.Text("WIKI_NOTE_SEA_ZONES",
			"Warships sunk: in a battle fought in the zone, or a raider's ship sunk by a convoy's escorts as it raided there. Convoy ships: the escorts and transports a raid there sank, as the convoy counted them before and after. Raids: every strike at a convoy there, beaten off or not. Battles: every battle fought there, at sea or from the air.") });
		page.Sections.Add(section);
	}

	// ---- Air wings by warships sunk ------------------------------------------------------------------------------------

	/// <summary>Each air wing's warships sunk - by its groups, in battle or out of one - the most first.</summary>
	public static List<(int Wing, long Sunk)> Killers(CWikiRecord r, CWikiAccess? access = null)
	{
		bool restricted = access is { FullAccess: false };
		var sunk = new Dictionary<int, long>();
		foreach (CWikiLoss loss in r.Fallen.All.Where(l => l.Kind == EWikiLossKind.Ship && l.By != 0 && (!restricted || access!.IsShipKnown(l.Id))))
		{
			int unit = r.UnitOfBrigadeAt(loss.By, loss.Hour);
			if (unit != 0 && r.UnitKind(unit) == EUnitKind.Air && (!restricted || access!.IsUnitKnown(unit)))
			{
				sunk[unit] = sunk.GetValueOrDefault(unit) + 1;
			}
		}
		return sunk.OrderByDescending(p => p.Value).ThenBy(p => p.Key).Select(p => (p.Key, p.Value)).Take(CWikiCategories.Most).ToList();
	}

	private static void ShipKillers(CWikiRecord r, CWikiPage page, CWikiAccess? access)
	{
		CWikiWords w = r.Words;
		var killers = Killers(r, access);
		page.Lead.AddRange(Plain(w.Text("WIKI_SHIP_KILLERS_LEAD", "The air wings whose groups sank most warships, in battle or out of one; a convoy's escorts and transports, which the game counts and does not name, are not in it.")
			+ " " + (killers.Count == 0 ? w.Text("WIKI_LIST_NONE", "There is nothing to rank yet.") : Ranked(w, killers.Count))));
		if (killers.Count == 0)
		{
			return;
		}
		CPlaythroughTable hit = r.T("ship_hit");
		bool hits = hit.Count > 0;
		var table = new CWikiTable { Sortable = true, Cap = 25 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_RANK", "Rank"), true), (w.Text("WIKI_COL_WING", "Air wing"), false), (w.Text("WIKI_COL_COUNTRY", "Country"), false) });
		if (hits)
		{
			table.Columns.Add((w.Text("WIKI_COL_SHIPS_HIT", "Ships hit"), true));
		}
		table.Columns.Add((w.Text("WIKI_COL_WARSHIPS_SUNK", "Warships sunk"), true));
		for (int i = 0; i < killers.Count; i++)
		{
			(int wing, long n) = killers[i];
			string owner = r.Fallen.OfUnit(wing)?.Owner ?? LastOwner(r, wing);
			var cells = new List<List<CWikiRun>> { Plain((i + 1).ToString(CultureInfo.InvariantCulture)), Unit(r, wing), FlagCell(r, owner) };
			var keys = new List<IComparable> { (long)i, r.UnitName(wing), r.Country(owner) };
			if (hits)
			{
				long shipsHit = CWikiUnitPage.ShipsHit(r, wing);
				cells.Add(Plain(shipsHit > 0 ? CWikiWords.Figure(shipsHit) : "–"));
				keys.Add(shipsHit);
			}
			cells.Add(Plain(CWikiWords.Figure(n)));
			keys.Add(n);
			table.Rows.Add((cells, false));
			table.Keys.Add(keys.ToArray());
		}
		var section = new CWikiSection(Title(w, "air-wings-by-ships-sunk")!);
		section.Blocks.Add(new CWikiBlock { Table = table, Hint = hits ? w.Text("WIKI_NOTE_SHIP_KILLERS",
			"Warships sunk: those whose sinking the record credits to a group of the wing's, as its page counts them. Ships hit: the different enemy ships its fire took strength off, each once.")
			: w.Text("WIKI_NOTE_SHIP_KILLERS_SUNK", "Warships sunk: those whose sinking the record credits to a group of the wing's, as its page counts them."),
			Note = hits ? null : w.Text("WIKI_NOTE_SHIPS_HIT_NONE",
				"The ships each wing hit are not shown: this record holds no hit on a ship - none was made, or the record was begun before the Wiki kept them.") });
		page.Sections.Add(section);
	}

	/// <summary>A unit's last owner as the record told it: the last it passed to (<c>unit_owner</c>), else its maker.</summary>
	public static string LastOwner(CWikiRecord r, int unit)
	{
		CPlaythroughTable owners = r.T("unit_owner"), created = r.T("unit_created");
		int handed = owners.Where(CWikiRecord.C(owners, "unit"), unit).LastOrDefault(-1);
		if (handed >= 0)
		{
			return r.Text(owners[handed, CWikiRecord.C(owners, "to")]);
		}
		int made = created.Where(CWikiRecord.C(created, "unit"), unit).FirstOrDefault(-1);
		return made < 0 ? "" : r.Text(created[made, CWikiRecord.C(created, "owner")]);
	}

	// ---- Ace wings ----------------------------------------------------------------------------------------------------

	/// <summary>
	/// Each air wing's air strength shot down, in thousandths of a point, as its page's "Shot down" counts it: what its fire
	/// took off the enemy in fights where all it could hit was aircraft - air battles, and its guns under a bombing.
	/// </summary>
	public static Dictionary<int, long> ShotDown(CWikiRecord r, CWikiAccess? access = null)
	{
		bool restricted = access is { FullAccess: false };
		var shot = new Dictionary<int, long>();
		CPlaythroughTable units = r.T("battle_unit");
		for (int row = 0; row < units.Count; row++)
		{
			int unit = units[row, CWikiRecord.C(units, "unit")], n = units[row, CWikiRecord.C(units, "battle")];
			if (r.UnitKind(unit) != EUnitKind.Air || !r.IsEngagement(n))
			{
				continue;
			}
			if (restricted)
			{
				if (!access!.IsUnitKnown(unit))
				{
					continue;
				}
				string owner = r.Text(units[row, CWikiRecord.C(units, "owner")]);
				if (!access.HasFullCountryAccess(owner) && access.BattleAccess(r.BattleOf(n)) != EWikiBattleAccess.Full)
				{
					continue;
				}
			}
			ECombatKind kind = r.Eng(n).Kind;
			int side = r.UnitSide(units, row);
			if (kind == ECombatKind.Air || (side == 2 && kind is ECombatKind.LandBombing or ECombatKind.NavalBombing or ECombatKind.GroundBombing))
			{
				shot[unit] = shot.GetValueOrDefault(unit) + units[row, CWikiRecord.C(units, "strength_dealt")];
			}
		}
		return shot;
	}

	private static void Aces(CWikiRecord r, CWikiPage page, CWikiAccess? access)
	{
		CWikiWords w = r.Words;
		var shot = ShotDown(r, access);
		var aces = shot.Where(p => p.Value >= AceThousandths).OrderByDescending(p => p.Value).ThenBy(p => p.Key).Take(CWikiCategories.Most).ToList();
		string threshold = CWikiWords.Figure(AceThousandths / 1000);
		page.Lead.AddRange(Plain(w.Text("WIKI_ACES_LEAD", "The air wings whose fire has shot down $T$ points of air strength or more, the most first. ", ("T", threshold))
			+ (aces.Count == 0 ? w.Text("WIKI_ACES_NONE", "No wing has reached it yet.")
				// One wing "has" reached it, not "have"; and the only one that shot down any is no "one of the 1".
				: aces.Count == 1 && shot.Count(p => p.Value >= 100) == 1 ? w.Text("WIKI_ACES_ONLY", "The only wing that shot down any has reached it.")
				: aces.Count == 1 ? w.Text("WIKI_ACES_ONE", "One of the $M$ wings that shot down any has reached it.", ("M", CWikiWords.Figure(shot.Count(p => p.Value >= 100))))
				: w.Text("WIKI_ACES_N", "$N$ of the $M$ wings that shot down any have reached it.", ("N", CWikiWords.Capital(w.Count(aces.Count))),
					("M", CWikiWords.Figure(shot.Count(p => p.Value >= 100)))))));
		if (aces.Count == 0)
		{
			return;
		}
		var table = new CWikiTable { Sortable = true, Cap = 25 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_RANK", "Rank"), true), (w.Text("WIKI_COL_WING", "Air wing"), false), (w.Text("WIKI_COL_COUNTRY", "Country"), false),
			(w.Text("WIKI_COL_SHOT_DOWN", "Air strength shot down"), true) });
		for (int i = 0; i < aces.Count; i++)
		{
			(int wing, long thousandths) = (aces[i].Key, aces[i].Value);
			string owner = r.Fallen.OfUnit(wing)?.Owner ?? LastOwner(r, wing);
			table.Rows.Add((new List<List<CWikiRun>> { Plain((i + 1).ToString(CultureInfo.InvariantCulture)), Unit(r, wing), FlagCell(r, owner), Plain(CWikiWords.TenthsDown(thousandths)) }, false));
			table.Keys.Add(new IComparable[] { (long)i, r.UnitName(wing), r.Country(owner), thousandths });
		}
		var section = new CWikiSection(Title(w, "ace-air-wings")!);
		// The table is drawn only where some wing reached the mark, so the record holds what was shot down: no word of an older record here.
		section.Blocks.Add(new CWikiBlock { Table = table, Hint = w.Text("WIKI_NOTE_ACES",
			"An ace, as the Wiki counts one: a wing whose fire has shot down $T$ points of air strength or more - in air battles, and its guns under a bombing, where all it could hit was aircraft - as its page's \"Shot down\" counts it, to a tenth. A point is a share of an air group's strength, no count of aircraft: the game keeps none.",
			("T", threshold)) });
		page.Sections.Add(section);
	}
}
