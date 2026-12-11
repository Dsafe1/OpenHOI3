using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A ship's page (<c>docs/mechanics/wiki.md</c>, section 4): its class, country, the fleets it sailed in with the battles
/// each fought while it was in them, those battles, the ships it sank, and its fate - each from the record's brigades
/// and sinkings (<c>brigade_created</c>, <c>brigade_moved</c>, <c>ship_sunk</c>).
/// </summary>
public static class CWikiShipPage
{
	public static CWikiPage? Build(CWikiRecord r, int id) => Build(r, id, null);

	public static CWikiPage? Build(CWikiRecord r, int id, CWikiAccess? access)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable created = r.T("brigade_created"), moved = r.T("brigade_moved"), sunk = r.T("ship_sunk"), units = r.T("battle_unit");
		int made = created.Where(CWikiRecord.C(created, "brigade"), id).FirstOrDefault(-1);
		int lost = sunk.Where(CWikiRecord.C(sunk, "brigade"), id).FirstOrDefault(-1);
		// A ship the record never told made is a convoy's, made for a raid and gone with it: no ship of a fleet's, no page.
		// Nor has a land brigade or an air group one, numbered as ships are.
		if (made < 0 || !r.IsShip(id))
		{
			return null;
		}
		if (access is not null && !access.IsShipKnown(id))
		{
			return null;
		}
		string name = r.ShipName(id);
		string type = r.Brigade(id).Type;
		string owner = made >= 0 ? r.Text(created[made, CWikiRecord.C(created, "owner")]) : r.Text(sunk[lost, CWikiRecord.C(sunk, "owner")]);
		long since = made >= 0 ? created.Hours[made] : -1;
		bool fromStart = since < 0 || r.AtStart(since);

		bool restricted = access is not null && !access.HasFullCountryAccess(owner);
		long horizon = restricted ? access!.KnownUpToHour(owner) : long.MaxValue;
		CUnit? liveFleet = restricted ? access!.LiveShipUnit(id) : null;
		bool liveSpotted = liveFleet is not null && access!.UnitSpotLevel(liveFleet) >= 5;

		// Its fleets, each from the hour it joined.
		var fleets = new List<(long From, int Fleet)>();
		if (made >= 0 && (!restricted || horizon >= since || liveSpotted))
		{
			fleets.Add((since, created[made, CWikiRecord.C(created, "unit")]));
		}
		foreach (int row in moved.Where(CWikiRecord.C(moved, "brigade"), id))
		{
			if (restricted && (horizon < 0 || moved.Hours[row] > horizon))
			{
				continue;
			}
			fleets.Add((moved.Hours[row], moved[row, CWikiRecord.C(moved, "to")]));
		}
		if (restricted && liveSpotted && (fleets.Count == 0 || fleets[^1].Fleet != liveFleet!.Id))
		{
			fleets.Add((r.Now, liveFleet!.Id));
		}

		int sunkIn = lost >= 0 ? sunk[lost, CWikiRecord.C(sunk, "battle")] : 0;
		if (restricted && lost >= 0)
		{
			int sinker = sunk[lost, CWikiRecord.C(sunk, "by")];
			bool lostVisible = (horizon >= 0 && sunk.Hours[lost] <= horizon)
				|| (sunkIn != 0 && access!.IsBattleVisible(sunkIn))
				|| (sinker > 0 && access!.ShipOwner(sinker) is { Length: > 0 } sinkerOwner && access.IsAllied(sinkerOwner));
			if (!lostVisible)
			{
				lost = -1;
				sunkIn = 0;
			}
		}

		long end = lost >= 0 ? sunk.Hours[lost] : long.MaxValue;
		int FleetAt(long hour) => fleets.LastOrDefault(f => f.From <= hour).Fleet;

		// The battles its fleets fought while it sailed in them, each with the stay in a fleet it was fought in.
		var battles = new Dictionary<int, int>();
		for (int stay = 0; stay < fleets.Count; stay++)
		{
			(long from, int fleet) = fleets[stay];
			foreach (int row in units.Where(CWikiRecord.C(units, "unit"), fleet))
			{
				int engagement = units[row, CWikiRecord.C(units, "battle")];
				if (r.IsEngagement(engagement) && r.Eng(engagement).Start >= from && r.Eng(engagement).Start <= end && FleetAt(r.Eng(engagement).Start) == fleet)
				{
					int battle = r.BattleOf(engagement);
					if (restricted && !access!.IsBattleVisible(battle) && (horizon < 0 || r.BattleEnd(battle) > horizon))
					{
						continue;
					}
					battles.TryAdd(battle, stay);
				}
			}
		}
		var order = battles.Keys.OrderBy(b => r.Eng(b).Start).ThenBy(b => b).ToList();
		// Warships it sank: a convoy's ships sunk on a raid are its fleet's raids, told on the fleet's page.
		var kills = sunk.Where(CWikiRecord.C(sunk, "by"), id).Where(row => !r.IsConvoyShip(sunk[row, CWikiRecord.C(sunk, "brigade")])).ToList();
		if (restricted)
		{
			int sunkBattleCol = CWikiRecord.C(sunk, "battle");
			int sunkOwnerCol = CWikiRecord.C(sunk, "owner");
			kills = kills.Where(row =>
				(horizon >= 0 && sunk.Hours[row] <= horizon)
				|| (sunk[row, sunkBattleCol] > 0 && access!.IsBattleVisible(sunk[row, sunkBattleCol]))
				|| (r.Text(sunk[row, sunkOwnerCol]) is { Length: > 0 } victimOwner && access!.IsAllied(victimOwner))).ToList();
		}
		// Sunk, or gone from the game another way - with its fleet as its country was annexed, disbanded, by an event - which
		// is never called a sinking.
		EUnitRemoval ending = lost >= 0 ? r.ShipEnd(lost) : EUnitRemoval.Unknown;
		bool wasSunk = lost >= 0 && ending == EUnitRemoval.Sunk;

		var page = new CWikiPage(new CWikiAddress(EWikiKind.Ship, id.ToString()), name)
		{
			Kind = w.Text("WIKI_KIND_SHIP", "Ship"),
			From = Join(Plain(w.Text("WIKI_SHIP_OF", "A ship of ")), Country(r, owner)),
			Flag = owner,
			InfoboxTitle = name,
			Picture = type.Length > 0 ? "GFX_counter_" + type : null,
			PictureSymbol = true,
			// Where its fleet - the last it sailed in - was last seen.
			MapProvince = !restricted ? (fleets.Count > 0 ? r.LastPlace(fleets[^1].Fleet) : 0)
				: liveSpotted ? liveFleet!.Location : 0,
		};
		if (restricted)
		{
			page.Hatnotes.Insert(0, Plain(horizon >= r.Began
				? w.Text("WIKI_INTEL_SHIP_HORIZON", "Intelligence dossier: confirmed records for $COUNTRY$ vessels are available up to $DATE$.",
					("COUNTRY", r.Country(owner)), ("DATE", w.Date(horizon)))
				: w.Text("WIKI_INTEL_SHIP_LIMITED", "Intelligence dossier: details are limited to naval encounters and reconnaissance.")));
		}
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_COUNTRY", "Country"), Value = Country(r, owner) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_TYPE", "Type"), Value = Plain(type.Length > 0 ? w.Game(type) : "–") });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_IN_SERVICE", "In service"),
			Value = Plain(fromStart ? w.Text("WIKI_AT_THE_START_CELL", "At the start") : w.Date(since)) });
		if (battles.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BATTLES", "Battles"), Value = Plain(battles.Count.ToString()) });
		}
		if (kills.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_SANK", "Ships sunk"), Value = Plain(kills.Count.ToString()) });
		}
		if (wasSunk)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_FATE", "Fate"), Value = Join(Plain(w.Text("WIKI_SUNK_DATE", "Sunk $DATE$", ("DATE", w.Date(sunk.Hours[lost])))),
				sunkIn != 0 && r.IsEngagement(sunkIn) ? Join(Plain("\n"), Battle(r, sunkIn)) : new()) });
		}
		else if (lost >= 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_FATE", "Fate"),
				Value = Plain(CWikiUnitPage.Why(w, ending) + "\n" + w.Date(sunk.Hours[lost])) });
		}

		// Told as an encyclopedia tells a ship: present while it sails, its country as running text, its type as the game
		// words it - a mod's type may be a class's name ("Le Provence") or a plural ("Destroyers"), never bent into a noun.
		string adjective = r.Adjective(owner);
		string cls = type.Length > 0
			? w.Text("WIKI_SHIP_OF_TYPE", "ship of the type $TYPE$", ("TYPE", Stories.CWikiGiantKillerPattern.TypeWord(w, type))) : w.Text("WIKI_SHIP_LOWER", "ship");
		page.Lead.AddRange(w.Runs(lost >= 0 ? "WIKI_SHIP_LEAD_WAS" : "WIKI_SHIP_LEAD", lost >= 0 ? "$NAME$ was $A$ $ADJ$ $CLASS$, $SINCE$. " : "$NAME$ is $A$ $ADJ$ $CLASS$, $SINCE$. ",
			("NAME", Bold(name)), ("A", Plain(w.A(adjective))), ("ADJ", Plain(adjective)), ("CLASS", Plain(cls)),
			("SINCE", Plain(fromStart ? w.Text("WIKI_SHIP_SINCE_START", "in service since the start") : w.Text("WIKI_SHIP_SINCE", "in service since $DATE$", ("DATE", w.Date(since)))))));
		var fleetIds = fleets.Select(f => f.Fleet).Distinct().ToList();
		if (fleetIds.Count > 0)
		{
			// Its last fleet named, the others counted: the dated list is below.
			page.Lead.AddRange(fleetIds.Count == 1
				? w.Runs("WIKI_SHIP_FLEET", "It sailed with the $FLEET$. ", ("FLEET", Unit(r, fleetIds[0])))
				: w.Runs("WIKI_SHIP_FLEETS", "It sailed with the $FLEET$ and $N$. ", ("FLEET", Unit(r, fleetIds[^1])),
					("N", Plain(w.Counted(fleetIds.Count - 1, "WIKI_N_OTHER_FLEETS", "other fleet", "other fleets")))));
		}
		// "It took part in 11 battles and sank four ships": a count of none is left out.
		string took = battles.Count > 0 ? w.Text(lost >= 0 ? "WIKI_SHIP_TOOK_PART" : "WIKI_SHIP_HAS_TAKEN_PART", lost >= 0 ? "took part in $N$" : "has taken part in $N$",
			("N", w.Counted(battles.Count, "WIKI_N_BATTLES", "battle", "battles"))) : "";
		string sank = kills.Count > 0 ? w.Text(lost >= 0 ? "WIKI_SHIP_SANK" : "WIKI_SHIP_HAS_SUNK", lost >= 0 ? "sank $N$" : "has sunk $N$",
			("N", w.Counted(kills.Count, "WIKI_N_SHIPS", "ship", "ships"))) : "";
		if (took.Length + sank.Length > 0)
		{
			page.Lead.AddRange(Plain(w.Text("WIKI_SHIP_DID", "It $WHAT$. ", ("WHAT", w.And(new[] { took, sank }.Where(x => x.Length > 0))))));
		}
		if (lost >= 0 && !wasSunk)
		{
			page.Lead.AddRange(Plain(Gone(w, ending, sunk.Hours[lost])));
		}
		else if (lost >= 0)
		{
			int by = sunk[lost, CWikiRecord.C(sunk, "by")];
			page.Lead.AddRange(w.Runs("WIKI_SHIP_SUNK", "It was sunk on $DATE$$BATTLE$$BY$.",
				("DATE", Plain(w.Date(sunk.Hours[lost]))),
				("BATTLE", sunkIn != 0 && r.IsEngagement(sunkIn) ? Join(Plain(w.Text("WIKI_AT_THE", " at the ")), Battle(r, sunkIn)) : new()),
				("BY", by != 0 ? Join(Plain(w.Text("WIKI_BY", " by ")), Firer(r, by, sunk.Hours[lost])) : new())));
		}

		// Its service: each fleet it sailed with, from when to when, and the battles fought while it was there. One fleet is the lead's.
		if (fleets.Count > 1)
		{
			var table = new CWikiTable { Cap = 10 };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_FLEET", "Fleet"), false), (w.Text("WIKI_COL_FROM", "From"), false), (w.Text("WIKI_COL_TO", "To"), false),
				(w.Text("WIKI_COL_BATTLES", "Battles"), true) });
			for (int stay = 0; stay < fleets.Count; stay++)
			{
				(long from, int fleet) = fleets[stay];
				long to = stay + 1 < fleets.Count ? fleets[stay + 1].From : lost >= 0 ? sunk.Hours[lost] : -1;
				int fought = battles.Values.Count(s => s == stay);
				if (fought == 0 && CWikiUnitPage.Passing(r, from, to))
				{
					continue;
				}
				table.Rows.Add((new List<List<CWikiRun>> { Unit(r, fleet), Plain(CWikiUnitPage.Begun(r, from)),
					Plain(to >= 0 ? w.ShortDate(to) : w.Text("WIKI_PRESENT", "present")), Plain(fought > 0 ? CWikiWords.Figure(fought) : "–") }, false));
			}
			if (table.Rows.Count > 1)
			{
				var section = new CWikiSection(w.Text("WIKI_SECTION_SERVICE", "Service"));
				section.Blocks.Add(new CWikiBlock { Table = table });
				page.Sections.Add(section);
			}
		}

		// Its battles: its side's result, a dash where the record does not say which side its fleet was on.
		if (order.Count > 0)
		{
			var table = new CWikiTable { Sortable = true, Cap = 15, Fit = true };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_BATTLE", "Battle"), false), (w.Text("WIKI_COL_DATES", "Dates"), false), (w.Text("WIKI_COL_RESULT", "Result"), false) });
			foreach (int battle in order)
			{
				// Its side: the side its fleet fought on there.
				int camp = 0;
				foreach (int n in r.EngagementsOf(battle))
				{
					int row = units.Where(CWikiRecord.C(units, "battle"), n).FirstOrDefault(x => fleetIds.Contains(units[x, CWikiRecord.C(units, "unit")]), -1);
					if (row >= 0)
					{
						camp = r.UnitCamp(units, row);
						break;
					}
				}
				string result = camp == 0 ? "–" : CWikiUnitPage.Result(r, battle, camp);
				table.Rows.Add((new List<List<CWikiRun>> { Battle(r, battle), Plain(CWikiUnitPage.Dates(r, battle)), Plain(result) }, false));
				table.Keys.Add(new System.IComparable[] { r.BattleName(battle), r.Eng(battle).Start, result });
			}
			var section = new CWikiSection(w.Text("WIKI_SECTION_BATTLES", "Battles"));
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}

		// The ships it sank, in battle or out of one, as raiders sink convoys.
		if (kills.Count > 0)
		{
			var table = new CWikiTable { Sortable = true, Cap = 15 };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_SHIP", "Ship"), false), (w.Text("WIKI_COL_COUNTRY", "Country"), false), (w.Text("WIKI_COL_TYPE", "Type"), false),
				(w.Text("WIKI_COL_DATE", "Date"), false), (w.Text("WIKI_COL_BATTLE", "Battle"), false) });
			foreach (int row in kills)
			{
				int victim = sunk[row, CWikiRecord.C(sunk, "brigade")];
				string tag = r.Text(sunk[row, CWikiRecord.C(sunk, "owner")]);
				string victimType = w.Game(r.Text(sunk[row, CWikiRecord.C(sunk, "type")]));
				int battle = sunk[row, CWikiRecord.C(sunk, "battle")];
				bool inBattle = battle != 0 && r.IsEngagement(battle);
				table.Rows.Add((new List<List<CWikiRun>> { Ship(r, victim),
					tag.Length > 0 ? new List<CWikiRun> { new(r.Country(tag), new CWikiAddress(EWikiKind.Country, tag), Flag: tag, FlagOnly: true) } : Plain("–"),
					Plain(victimType), Plain(w.ShortDate(sunk.Hours[row])), inBattle ? Battle(r, battle) : Plain("–") }, false));
				table.Keys.Add(new System.IComparable[] { r.ShipName(victim), r.Country(tag), victimType, (long)sunk.Hours[row], inBattle ? r.BattleName(battle) : "" });
			}
			var section = new CWikiSection(w.Text("WIKI_SECTION_SHIPS_SUNK", "Ships sunk"));
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}
		CWikiRecord? cut = !restricted ? r
			: horizon >= r.Began ? (horizon >= r.Now ? r : new CWikiRecord(r.State, r.Words, horizon) { Map = r.Map })
			: null;
		if (cut is not null)
		{
			CWikiWarDiary.AddToShip(cut, page, id);
			CWikiObituary.AddShip(cut, page, id);
		}
		CWikiNamesakes.AddHatnote(r, page);
		return page;
	}

	/// <summary>
	/// A ship's end that was no sinking, as a sentence: "It left service on 26 March 1950, lost when its country was
	/// annexed." - the date alone where the record does not say why (<see cref="CWikiRecord.ShipEnd"/>).
	/// </summary>
	public static string Gone(CWikiWords w, EUnitRemoval ending, long hour)
	{
		if (ending == EUnitRemoval.Unknown)
		{
			return w.Text("WIKI_SHIP_GONE_PLAIN", "It left service on $DATE$.", ("DATE", w.Date(hour)));
		}
		string why = CWikiUnitPage.Why(w, ending);
		return w.Text("WIKI_SHIP_GONE", "It left service on $DATE$, $WHY$.", ("DATE", w.Date(hour)),
			("WHY", why.Length > 0 ? char.ToLowerInvariant(why[0]) + why[1..] : why));
	}

	/// <summary>
	/// What sank a ship, as its page names it: another ship, a link to its page; an air wing's group, by its name and its
	/// wing then, the wing a link - a group has no page of its own; the wing alone where the group bears its name ("the 18
	/// Kaigunkugekiki no Hikodan", not "18 Kaigunkugekiki no Hikodan of the 18 Kaigunkugekiki no Hikodan").
	/// </summary>
	public static List<CWikiRun> Firer(CWikiRecord r, int by, long hour)
	{
		int unit = r.UnitOfBrigadeAt(by, hour);
		if (unit == 0 || r.UnitKind(unit) != OpenHOI3.Sim.Units.EUnitKind.Air)
		{
			return Ship(r, by);
		}
		string group = r.Brigade(by).Name is { Length: > 0 } name ? name : r.ShipName(by);
		return string.Equals(group.Trim(), r.UnitName(unit).Trim(), System.StringComparison.Ordinal)
			? Join(Plain(r.Words.Text("WIKI_THE", "the") + " "), Unit(r, unit))
			: r.Words.Runs("WIKI_GROUP_OF_WING", "$GROUP$ of the $WING$", ("GROUP", Plain(group)), ("WING", Unit(r, unit)));
	}
}
