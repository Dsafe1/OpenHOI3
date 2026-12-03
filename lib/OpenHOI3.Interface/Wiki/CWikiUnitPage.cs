using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A unit's page (<c>docs/mechanics/wiki.md</c>, section 4): whose and what, its history - raised or in service at the
/// start, its brigades, its commanders, the hands it passed through, its road - a fleet's ships and a headquarters' units
/// as tables, and its battles as a table with what it lost in each; in its statistics, its strength month by month and its
/// losses by cause.
/// </summary>
public static class CWikiUnitPage
{
	public static CWikiPage? Build(CWikiRecord r, int id)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable created = r.T("unit_created"), removed = r.T("unit_removed"), leaders = r.T("unit_leader"), parents = r.T("unit_parent");
		CPlaythroughTable battles = r.T("battle_unit"), months = r.T("unit_month"), brigades = r.T("brigade_created"), owners = r.T("unit_owner");
		CPlaythroughTable moved = r.T("brigade_moved"), sunk = r.T("ship_sunk");
		int c = created.Where(CWikiRecord.C(created, "unit"), id).FirstOrDefault(-1);
		if (c < 0)
		{
			return null;
		}
		int gone = removed.Where(CWikiRecord.C(removed, "unit"), id).FirstOrDefault(-1);
		long goneAt = gone >= 0 ? removed.Hours[gone] : -1;
		string name = r.UnitName(id);
		// Its owner now, or when it was lost: the last the record told it passing to, else its first.
		int handed = owners.Where(CWikiRecord.C(owners, "unit"), id).LastOrDefault(-1);
		string owner = handed >= 0 ? r.Text(owners[handed, CWikiRecord.C(owners, "to")]) : r.Text(created[c, CWikiRecord.C(created, "owner")]);
		var kind = (EUnitKind)created[c, CWikiRecord.C(created, "kind")];
		long madeAt = created.Hours[c];
		bool atStart = r.AtStart(madeAt);
		// A division's strength is men - a headquarters' own brigade's too; a fleet's and a wing's are not.
		bool fleet = kind == EUnitKind.Navy, air = kind == EUnitKind.Air, men = !fleet && !air;
		bool headquarters = kind is EUnitKind.Corps or EUnitKind.Army or EUnitKind.ArmyGroup or EUnitKind.Theatre;
		string kindName = KindName(w, kind);

		// Its battles: by battle, its camp, its first hour in it, the engagements it was in and its losses over them.
		var byBattle = new Dictionary<int, (int Camp, long First, long Lost, HashSet<int> Engagements)>();
		foreach (int row in battles.Where(CWikiRecord.C(battles, "unit"), id))
		{
			int engagement = battles[row, CWikiRecord.C(battles, "battle")];
			if (!r.IsEngagement(engagement))
			{
				continue;
			}
			int battle = r.BattleOf(engagement);
			(int Camp, long First, long Lost, HashSet<int> Engagements) was = byBattle.GetValueOrDefault(battle, (r.Camp(engagement, battles[row, CWikiRecord.C(battles, "side")]), r.Eng(engagement).Start, 0L, new HashSet<int>()));
			was.Engagements.Add(engagement);
			byBattle[battle] = (was.Camp, Math.Min(was.First, r.Eng(engagement).Start), was.Lost + battles[row, CWikiRecord.C(battles, "strength_lost")], was.Engagements);
		}
		// What it lost, as the page shows it: men; a fleet's strength in whole points; a wing's in tenths of one.
		long Shown(long strength) => men ? CWikiRecord.Men(strength) : air ? strength / 100 : strength / 1000;
		string Figure(long shown) => shown == 0 ? "–" : air ? $"{CWikiWords.Figure(shown / 10)}.{shown % 10}" : CWikiWords.Figure(shown);

		// A fleet's ships, each stay in it: from when, until when (-1 still), and how it left - to another fleet, or sunk.
		var served = r.BrigadesOf(id);
		var stays = fleet ? Stays(r, id, served) : new();
		// The warships its ships or groups sank while in it, in battle or out of one; a convoy's ships are its raids'.
		var kills = fleet || air ? Sinkings(r, fleet ? stays : Stays(r, id, served)) : new List<int>();
		var raids = fleet || air ? Raids(r, id) : new List<int>();
		bool InFleet(int ship, long hour) => stays.Any(s => s.Ship == ship && s.From <= hour && (s.To < 0 || hour <= s.To));
		// What a fleet sank and lost in each battle: the sinkings of its engagements by and of the ships then in it.
		var sankLost = new Dictionary<int, (int Sank, int Lost)>();
		if (fleet)
		{
			foreach ((int battle, var b) in byBattle)
			{
				int sank = 0, lostShips = 0;
				foreach (int engagement in b.Engagements)
				{
					foreach (int row in sunk.Where(CWikiRecord.C(sunk, "battle"), engagement))
					{
						sank += InFleet(sunk[row, CWikiRecord.C(sunk, "by")], sunk.Hours[row]) ? 1 : 0;
						lostShips += InFleet(sunk[row, CWikiRecord.C(sunk, "brigade")], sunk.Hours[row]) ? 1 : 0;
					}
				}
				sankLost[battle] = (sank, lostShips);
			}
		}

		// What it inflicted in its land battles, as the game keeps it, men for an army's unit: shown only where it dealt any,
		// an older record's battles having none to tell.
		var inflicted = men ? r.InflictedByBattle(id) : new Dictionary<int, (long Inflicted, long Lost)>();
		bool dealt = inflicted.Values.Any(v => v.Inflicted > 0);
		long InflictedIn(int battle) => inflicted.TryGetValue(battle, out var v) ? CWikiRecord.Men(v.Inflicted) : 0;
		long inflictedShown = byBattle.Keys.Sum(InflictedIn);
		long landLost = inflicted.Keys.Where(byBattle.ContainsKey).Sum(b => Shown(byBattle[b].Lost));

		var commanders = leaders.Where(CWikiRecord.C(leaders, "unit"), id).Select(row => leaders[row, CWikiRecord.C(leaders, "to")]).Where(l => l != 0).Distinct().ToList();
		// Its headquarters: the last it was moved under - none where it was detached - else the one it was made under.
		int parent = r.ParentOf(id);
		var reason = gone < 0 ? EUnitRemoval.Unknown : (EUnitRemoval)removed[gone, CWikiRecord.C(removed, "reason")];
		int lostAt = gone < 0 ? 0 : removed[gone, CWikiRecord.C(removed, "province")];
		int mergedInto = reason == EUnitRemoval.Merged ? r.MergedInto(id, goneAt) : 0;
		var taken = kind == EUnitKind.Division ? r.ProvincesTaken(id) : new();

		var page = new CWikiPage(new CWikiAddress(EWikiKind.Unit, id.ToString()), name)
		{
			Kind = w.Text("WIKI_KIND_UNIT", "Military unit · $KIND$", ("KIND", kindName)),
			From = Plain(w.Text("WIKI_FROM", "From the Wiki, the chronicle of this playthrough, as of $DATE$", ("DATE", w.Date(r.State.Date)))),
			InfoboxTitle = name,
			// Its counter's symbol, as the map draws it now: the sprite of its first brigade's, ship's or wing's type.
			Picture = r.CounterTypeNow(id) is { Length: > 0 } counter ? "GFX_counter_" + counter : null,
			PictureSymbol = true,
			MapProvince = r.LastPlace(id),
		};
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_COUNTRY", "Country"), Value = Country(r, owner) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_TYPE", "Type"), Value = Plain(CWikiWords.Capital(kindName) + Role(r, id, kind)) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_ACTIVE", "Active"), Value = Plain(atStart
			? gone < 0 ? w.Text("WIKI_SINCE_THE_START", "Since the start") : w.Text("WIKI_FROM_THE_START_TO", "From the start to $DATE$", ("DATE", w.Date(goneAt)))
			: gone < 0 ? w.OpenSpan(madeAt) : w.Span(madeAt, goneAt)) });
		if (gone >= 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_FATE", "Fate"), Value = mergedInto != 0
				? w.Runs("WIKI_FATE_MERGED_INTO", "Merged into the $UNIT$, $DATE$", ("UNIT", Unit(r, mergedInto)), ("DATE", Plain(w.Date(goneAt))))
				: Plain(lostAt > 0
				? w.Text("WIKI_FATE", "$WHY$ at $PLACE$, $DATE$", ("WHY", Why(w, reason)), ("PLACE", r.Province(lostAt)), ("DATE", w.Date(goneAt)))
				: w.Text("WIKI_FATE_NOWHERE", "$WHY$, $DATE$", ("WHY", Why(w, reason)), ("DATE", w.Date(goneAt)))) });
		}
		if (parent != 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_PART_OF", "Part of"), Value = Unit(r, parent) });
		}
		if (commanders.Count > 0)
		{
			var value = commanders.Take(3).Select((l, i) => i == 0 ? Leader(r, l) : Join(Plain("\n"), Leader(r, l))).SelectMany(x => x).ToList();
			if (commanders.Count > 3)
			{
				value.Add(new CWikiRun(w.Text("WIKI_PLUS_N", "\n+$N$", ("N", (commanders.Count - 3).ToString())), Muted: true));
			}
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_COMMANDERS_SHORT", "Commanders"), Value = value });
		}
		// Its record, as a commander's: its battles, won and lost by its camp; and the wars they were fought in.
		AddRecord(r, page, byBattle.ToDictionary(p => p.Key, p => p.Value.Camp));
		// The enemy ships its fire hit, and those it sank (a record from before ships hit were kept has the sunk alone).
		long shipsHit = ShipsHit(r, id);
		if (shipsHit > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_SHIPS_HIT", "Ships hit"), Value = Plain(CWikiWords.Figure(shipsHit)) });
		}
		if (kills.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_SANK", "Ships sunk"), Value = Plain(CWikiWords.Figure(kills.Count)) });
		}
		if (ConvoyShips(r, raids) is > 0 and long convoyShips)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_CONVOY_SHIPS_SUNK", "Convoy ships sunk"), Value = Plain(CWikiWords.Figure(convoyShips)) });
		}
		if (taken.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_PROVINCES_TAKEN", "Provinces taken"), Value = Plain(CWikiWords.Figure(taken.Select(t => t.Province).Distinct().Count())) });
		}
		if (dealt && inflictedShown > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_INFLICTED", "Inflicted"), Value = Plain(CWikiWords.Capital(r.Ratio(inflictedShown, landLost) is { } ratio
				? w.Text("WIKI_INFLICTED_RATIO", "$N$, $RATIO$", ("N", CWikiWarPage.MenText(w, inflictedShown)), ("RATIO", ratio))
				: CWikiWarPage.MenText(w, inflictedShown))) });
		}

		string adjective = r.Adjective(owner);
		page.Lead.AddRange(w.Runs(gone < 0 ? "WIKI_UNIT_LEAD" : "WIKI_UNIT_LEAD_WAS", gone < 0 ? "The $NAME$ is $A$ $ADJ$ $KIND$. " : "The $NAME$ was $A$ $ADJ$ $KIND$. ",
			("NAME", Bold(name)), ("A", Plain(w.A(adjective))), ("ADJ", Plain(adjective)), ("KIND", Plain(kindName))));
		// Its losses by cause, the record's month rows: in battle, to attrition, to air attack...
		CPlaythroughTable lossRows = r.T("losses");
		var byCause = lossRows.Where(CWikiRecord.C(lossRows, "unit"), id)
			.GroupBy(row => (ELossCause)lossRows[row, CWikiRecord.C(lossRows, "cause")])
			.ToDictionary(g => g.Key, g => g.Sum(row => (long)lossRows[row, CWikiRecord.C(lossRows, "strength")]));
		long totalShown = byBattle.Values.Sum(b => Shown(b.Lost));
		if (byBattle.Count > 0 && air)
		{
			// A wing's battles by their kind: "It flew in 47 battles: 31 attacks on troops, four on shipping and 12 air battles."
			page.Lead.AddRange(Plain(Flown(r, byBattle.Keys)));
		}
		else if (byBattle.Count > 0)
		{
			string foughtIn = w.Counted(byBattle.Count, "WIKI_N_BATTLES", "battle", "battles");
			// What it sank, in battle or out of one; what it lost, its own ships sunk while in it.
			int sankAll = kills.Count, lostAll = stays.Count(s => s.Sunk);
			// Men only for an army's units: a fleet's and a wing's strength is not men; a fleet's ships sunk and lost instead.
			page.Lead.AddRange(Plain(men && totalShown > 0
				? w.Text(byBattle.Count == 1 ? "WIKI_UNIT_FOUGHT_ONE" : "WIKI_UNIT_FOUGHT_N", byBattle.Count == 1 ? "It fought in $N$, losing $M$ in it. " : "It fought in $N$, losing $M$ in them. ",
					("N", foughtIn), ("M", w.Counted(totalShown, "WIKI_N_MEN", "man", "men")))
				: fleet && sankAll + lostAll + shipsHit > 0
					? w.Text("WIKI_FLEET_FOUGHT", "It fought in $N$, $WHAT$. ", ("N", foughtIn), ("WHAT", ListOf(w,
						// "hitting 41 ships, sinking five and losing two of its own": the ships named once.
						new[] { shipsHit > 0 ? w.Text("WIKI_HITTING", "hitting $N$", ("N", w.Counted(shipsHit, "WIKI_N_SHIPS", "ship", "ships"))) : "",
							sankAll > 0 ? shipsHit > 0 ? w.Text("WIKI_SINKING_COUNT", "sinking $N$", ("N", w.Count(sankAll)))
								: w.Text("WIKI_SINKING", "sinking $N$", ("N", w.Counted(sankAll, "WIKI_N_SHIPS", "ship", "ships"))) : "",
							lostAll > 0 ? w.Text("WIKI_LOSING_OF_ITS_OWN", "losing $N$ of its own", ("N", w.Count(lostAll))) : "" }.Where(x => x.Length > 0).ToList())))
					: w.Text("WIKI_UNIT_FOUGHT_ONLY", "It fought in $N$. ", ("N", foughtIn))));
		}
		// A wing's sinkings, and a fleet's that fought no battle - a fleet's in battle are its battles' sentence.
		if (air && shipsHit > 0)
		{
			// The ships its attacks hit, with those it sank: "Its fire hit 23 ships and sank two."
			page.Lead.AddRange(HitAndSank(r, shipsHit, kills, gone < 0));
		}
		else if ((air || byBattle.Count == 0) && kills.Count > 0)
		{
			page.Lead.AddRange(Sank(r, kills, gone < 0));
		}
		// As a raider: its strikes at convoys, the convoy ships it sank, how often the escorts beat it off.
		page.Lead.AddRange(Plain(Raider(r, raids, gone < 0)));
		if (dealt && inflictedShown > 0)
		{
			// "On land it cost the enemy 3,450 men, 3.2 times what it lost there."
			page.Lead.AddRange(Plain(r.Ratio(inflictedShown, landLost) is { } ratio
				? w.Text("WIKI_UNIT_INFLICTED_RATIO", "On land it cost the enemy $N$, $RATIO$ there. ", ("N", w.Counted(inflictedShown, "WIKI_N_MEN", "man", "men")), ("RATIO", ratio))
				: w.Text("WIKI_UNIT_INFLICTED", "On land it cost the enemy $N$. ", ("N", w.Counted(inflictedShown, "WIKI_N_MEN", "man", "men")))));
			page.Lead.AddRange(Plain(Organisation(r, id)));
		}
		long attrition = byCause.GetValueOrDefault(ELossCause.Attrition);
		if (men && CWikiRecord.Men(attrition) > 0)
		{
			// "Another" only after the men it lost in battle; a headquarters that never fought lost its men to attrition alone.
			page.Lead.AddRange(Plain(byBattle.Count > 0 && totalShown > 0
				? w.Text("WIKI_UNIT_ATTRITION_MEN", "Attrition cost it another $N$. ", ("N", w.Counted(CWikiRecord.Men(attrition), "WIKI_N_MEN", "man", "men")))
				: w.Text("WIKI_UNIT_ATTRITION_ONLY", "Attrition cost it $N$. ", ("N", w.Counted(CWikiRecord.Men(attrition), "WIKI_N_MEN", "man", "men")))));
		}
		page.Lead.AddRange(gone < 0 ? Plain(w.Text("WIKI_STILL_IN_SERVICE", "It is still in service."))
			: Ended(r, id, reason, lostAt, goneAt, mergedInto));

		// Its history: where it began, what it was made of, who led it.
		// What served in it: made in it, or moved into it after. A wing's are groups, a land unit's brigades.
		var types = served.Select(b => r.Brigade(b).Type).Where(t => t.Length > 0).Select(t => w.Game(t))
			.GroupBy(t => t).Select(g => air
				? (g.Count() == 1 ? w.Text("WIKI_A_GROUP", "$A$ $TYPE$ group", ("A", w.A(g.Key)), ("TYPE", g.Key))
					: w.Text("WIKI_N_GROUPS", "$N$ $TYPE$ groups", ("N", w.Count(g.Count())), ("TYPE", g.Key)))
				: (g.Count() == 1 ? w.Text("WIKI_A_BRIGADE", "$A$ $TYPE$ brigade", ("A", w.A(g.Key)), ("TYPE", g.Key))
					: w.Text("WIKI_N_BRIGADES", "$N$ $TYPE$ brigades", ("N", w.Count(g.Count())), ("TYPE", g.Key)))).ToList();
		var history = new CWikiSection(w.Text("WIKI_SECTION_HISTORY", "History"));
		string place = r.Province(created[c, CWikiRecord.C(created, "province")]);
		string began = atStart
			? w.Text("WIKI_UNIT_AT_START", "The $NAME$ was in service when the game began, at $PLACE$", ("NAME", name), ("PLACE", place))
			: w.Text("WIKI_UNIT_RAISED", "The $NAME$ was raised on $DATE$ at $PLACE$", ("NAME", name), ("DATE", w.Date(madeAt)), ("PLACE", place));
		string list = types.Count == 0 ? "" : string.Join(", ", types.Take(types.Count - 1)) + (types.Count > 1 ? w.Text("WIKI_LIST_AND", " and ") : "") + types[^1];
		// Made up of what it was made with; where brigades came later - made in it after its first day, or moved in - what it
		// held over its service.
		bool changed = served.Count > brigades.Where(CWikiRecord.C(brigades, "unit"), id, 0, madeAt + OpenHOI3.Sim.CGameState.HoursPerDay).Count;
		// A fleet's ships are a table after: here, only how many.
		string madeOf = types.Count == 0 ? ""
			: fleet ? w.Text(changed ? "WIKI_FLEET_HELD" : "WIKI_FLEET_MADE", changed ? ", and over its service held $N$" : ", with $N$",
				("N", w.Counted(served.Count, "WIKI_N_SHIPS", "ship", "ships")))
			: changed ? w.Text("WIKI_HELD_OVER_SERVICE", ", and over its service held $LIST$", ("LIST", list))
			: w.Text("WIKI_MADE_UP_OF", ", made up of $LIST$", ("LIST", list));
		// Two commanders are told, with their dates; more are a table. Its former names after.
		history.Text(Join(Plain(began + madeOf + ". "),
			commanders.Count is > 0 and <= 2 ? LedBy(r, id, madeAt, goneAt) : new(), Plain(Names(r, id, madeAt))));
		// Hands it passed through: given or captured, one paragraph.
		var passed = new List<CWikiRun>();
		foreach (int row in owners.Where(CWikiRecord.C(owners, "unit"), id))
		{
			passed.AddRange(w.Runs("WIKI_UNIT_PASSED", "On $DATE$ it passed from $FROM$ to $TO$. ", ("DATE", Plain(w.Date(owners.Hours[row]))),
				("FROM", Prose(r, r.Text(owners[row, CWikiRecord.C(owners, "from")]))), ("TO", Prose(r, r.Text(owners[row, CWikiRecord.C(owners, "to")])))));
		}
		if (passed.Count > 0)
		{
			history.Text(passed);
		}
		// Its road: how often it moved, through how many provinces and countries, how far; where it first and last fought.
		var road = r.Road(id);
		if (road.Count > 1 && !air)
		{
			var provinces = road.Select(x => x.Province).Where(p => p > 0).Distinct().ToList();
			int countries = provinces.Select(p => r.State.Province(p).Owner?.Value).Where(t => t is not null).Distinct().Count();
			double km = r.RoadKm(road);
			var foughtAt = byBattle.OrderBy(p => p.Value.First).Select(p => r.Eng(p.Key).Province).ToList();
			history.Text(Join(Plain(w.Text(fleet ? "WIKI_FLEET_ROAD" : "WIKI_UNIT_ROAD",
					fleet ? "Over its service it sailed some $KM$ km, through $P$ sea zones and waters off $C$. "
						: "Over its service it moved $N$, through $P$ provinces in $C$, some $KM$ km in all. ",
					("N", w.Times(road.Count - 1)), ("P", provinces.Count.ToString()), ("C", w.Counted(countries, "WIKI_N_COUNTRIES", "country", "countries")),
					("KM", CWikiWords.Figure((long)Math.Round(km / 10) * 10)))),
				foughtAt.Count > 1 && foughtAt[0] != foughtAt[^1]
					? w.Runs("WIKI_UNIT_FOUGHT_FROM_TO", "It fought from $FROM$ to $TO$. ", ("FROM", Province(r, foughtAt[0])), ("TO", Province(r, foughtAt[^1])))
					: new(),
				fleet ? Ports(r, road, goneAt) : new()));
		}
		// The provinces it took, as a paragraph: how many, the first and the last.
		if (taken.Count > 0)
		{
			history.Text(Took(r, taken, gone < 0));
		}
		// Its commanders, when more than two: each from when he was given it until the next, or still.
		if (commanders.Count > 2)
		{
			var table = new CWikiTable { Cap = 15, Fit = true };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_COMMANDER", "Commander"), false), (w.Text("WIKI_COL_FROM", "From"), false), (w.Text("WIKI_COL_TO", "To"), false) });
			var rows = leaders.Where(CWikiRecord.C(leaders, "unit"), id);
			for (int i = 0; i < rows.Count; i++)
			{
				int leader = leaders[rows[i], CWikiRecord.C(leaders, "to")];
				if (leader == 0)
				{
					continue;
				}
				long to = i + 1 < rows.Count ? leaders.Hours[rows[i + 1]] : goneAt;
				if (Passing(r, leaders.Hours[rows[i]], to))
				{
					continue;
				}
				table.Rows.Add((new List<List<CWikiRun>> { Leader(r, leader), Plain(Begun(r, leaders.Hours[rows[i]])),
					Plain(to >= 0 ? w.ShortDate(to) : w.Text("WIKI_PRESENT", "present")) }, false));
			}
			history.Blocks.Add(new CWikiBlock { Subheading = w.Text("WIKI_SUB_COMMANDERS", "Commanders") });
			history.Blocks.Add(new CWikiBlock { Table = table });
		}
		page.Sections.Add(history);

		// A fleet's ships, each stay a row: when it joined and how it left.
		var listed = stays.Where(s => !Passing(r, s.From, s.To)).ToList();
		if (listed.Count > 0)
		{
			var table = new CWikiTable { Sortable = true, Cap = 15 };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_SHIP", "Ship"), false), (w.Text("WIKI_COL_TYPE", "Type"), false), (w.Text("WIKI_COL_JOINED", "Joined"), false),
				(w.Text("WIKI_COL_LEFT", "Left"), false) });
			foreach (var stay in listed.OrderBy(s => s.From).ThenBy(s => s.Ship))
			{
				string type = r.Brigade(stay.Ship).Type is { Length: > 0 } t ? w.Game(t) : "–";
				List<CWikiRun> left = stay.To < 0 ? Plain("–")
					: stay.Sunk ? Plain(w.Text("WIKI_SUNK_CELL", "Sunk $DATE$", ("DATE", w.ShortDate(stay.To))))
					: stay.MovedTo != 0 ? Join(Plain(w.ShortDate(stay.To) + " → "), Unit(r, stay.MovedTo))
					: Plain(w.ShortDate(stay.To));
				table.Rows.Add((new List<List<CWikiRun>> { Ship(r, stay.Ship), Plain(type), Plain(Begun(r, stay.From)), left }, false));
				table.Keys.Add(new IComparable[] { r.ShipName(stay.Ship), type, stay.From, stay.To < 0 ? long.MaxValue : stay.To });
			}
			var section = new CWikiSection(w.Text("WIKI_SECTION_SHIPS", "Ships"));
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}
		AddBrigades(r, page, id, kind, madeAt, goneAt, served);
		AddBases(r, page, id, kind, goneAt);
		AddTheatres(r, page, id, kind, owner, goneAt);
		// The units under it at some time, each stay a row: a stay of a week or more, its returns within a week one stay.
		var under = Subordinates(r, id);
		if (under.Count > 0)
		{
			var table = new CWikiTable { Sortable = true, Cap = 15 };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_UNIT", "Unit"), false), (w.Text("WIKI_COL_TYPE", "Type"), false), (w.Text("WIKI_COL_FROM", "From"), false),
				(w.Text("WIKI_COL_TO", "To"), false) });
			foreach ((int unit, long from, long to) in under)
			{
				string type = CWikiWords.Capital(KindName(w, r.UnitKind(unit)));
				table.Rows.Add((new List<List<CWikiRun>> { Unit(r, unit), Plain(type), Plain(Begun(r, from)), Plain(to >= 0 ? w.ShortDate(to) : w.Text("WIKI_PRESENT", "present")) }, false));
				table.Keys.Add(new IComparable[] { r.UnitName(unit), type, from, to < 0 ? long.MaxValue : to });
			}
			var section = new CWikiSection(w.Text("WIKI_SECTION_SUBORDINATE", "Subordinate units"));
			section.Blocks.Add(new CWikiBlock { Table = table, Note = w.Text("WIKI_NOTE_SUBORDINATE",
				"Each stay of a week or more under it; a unit back within a week is one stay.") });
			page.Sections.Add(section);
		}
		AddCommand(r, page, id, headquarters);
		AddTheatre(r, page, id);
		AddConvoyRaiding(r, page, raids);
		AddShipsSunk(r, page, kills);

		// Its battles, the latest first - what a reader of a unit still fighting looks for - with what it lost in each - a
		// fleet's ships sunk and lost, and its damage - and a total.
		if (byBattle.Count > 0)
		{
			var table = new CWikiTable { Sortable = true, Cap = 15 };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_BATTLE", "Battle"), false), (w.Text("WIKI_COL_DATES", "Dates"), false), (w.Text("WIKI_COL_SIDE", "Side"), false),
				(w.Text("WIKI_COL_RESULT", "Result"), false) });
			if (fleet)
			{
				table.Columns.AddRange(new[] { (w.Text("WIKI_COL_SHIPS_SUNK", "Ships sunk"), true), (w.Text("WIKI_COL_SHIPS_LOST", "Ships lost"), true),
					(w.Text("WIKI_COL_DAMAGE", "Damage"), true) });
			}
			else
			{
				if (dealt)
				{
					table.Columns.Add((w.Text("WIKI_COL_INFLICTED", "Inflicted"), true));
				}
				if (air)
				{
					table.Columns.Add((w.Text("WIKI_COL_ENEMY_LOSSES", "Enemy losses"), true));
				}
				table.Columns.Add((men ? w.Text("WIKI_COL_MEN_LOST", "Men lost") : w.Text("WIKI_COL_STRENGTH_LOST", "Strength lost"), true));
			}
			foreach (var pair in byBattle.OrderByDescending(p => r.Eng(p.Key).Start).ThenByDescending(p => p.Key))
			{
				string result = Result(r, pair.Key, pair.Value.Camp);
				string side = Side(w, pair.Value.Camp);
				long shown = Shown(pair.Value.Lost);
				var cells = new List<List<CWikiRun>> { Battle(r, pair.Key), Plain(Dates(r, pair.Key)), Plain(side), Plain(result) };
				var keys = new List<IComparable> { r.BattleName(pair.Key), r.Eng(pair.Key).Start, side, result };
				if (fleet)
				{
					(int sank, int lostShips) = sankLost[pair.Key];
					cells.Add(Plain(sank > 0 ? CWikiWords.Figure(sank) : "–"));
					cells.Add(Plain(lostShips > 0 ? CWikiWords.Figure(lostShips) : "–"));
					keys.Add(sank);
					keys.Add(lostShips);
				}
				if (dealt)
				{
					// A battle of another kind than land - an air attack on it - has nothing it could inflict: a dash.
					long given = InflictedIn(pair.Key);
					cells.Add(Plain(Figure(given)));
					keys.Add(given);
				}
				if (air)
				{
					(string text, long figure) = EnemyLosses(r, pair.Key, pair.Value.Camp);
					cells.Add(Plain(text));
					keys.Add(figure);
				}
				cells.Add(Plain(Figure(shown)));
				keys.Add(shown);
				table.Rows.Add((cells, false));
				table.Keys.Add(keys.ToArray());
			}
			var total = new List<List<CWikiRun>> { Plain(w.Text("WIKI_TOTAL", "Total")), Plain(""), Plain(""), Plain("") };
			if (fleet)
			{
				total.Add(Plain(CWikiWords.Figure(sankLost.Values.Sum(s => s.Sank))));
				total.Add(Plain(CWikiWords.Figure(sankLost.Values.Sum(s => s.Lost))));
			}
			if (dealt)
			{
				total.Add(Plain(Figure(inflictedShown)));
			}
			if (air)
			{
				// Figures of different kinds, men, strength and ships: no total.
				total.Add(Plain(""));
			}
			total.Add(Plain(Figure(totalShown)));
			table.Rows.Add((total, true));
			// A total row is drawn last however the table is sorted: its keys only need to be of its columns' kinds.
			table.Keys.Add(table.Keys[0]);
			var section = new CWikiSection(w.Text("WIKI_SECTION_BATTLES", "Battles"));
			section.Blocks.Add(new CWikiBlock { Table = table, Note = dealt
				? w.Text("WIKI_NOTE_INFLICTED", "Inflicted: the men the enemy lost to its fire, in land battles alone, as the game keeps it; a point of a brigade's strength is a hundred men.")
				: air ? w.Text("WIKI_NOTE_ENEMY_LOSSES", "Enemy losses: what the whole other side lost in the battle - men on the ground, air strength in the air, ships at sea - to every unit that fought it, not to this wing alone.")
				: null });
			page.Sections.Add(section);
		}

		// Its strength, month by month, and what it lost over its service, by cause - in battle as the battles' table adds it.
		var stat = new CWikiSection(w.Text("WIKI_STAT_STRENGTH_AND_LOSSES", "Strength and losses"));
		var monthRows = months.Where(CWikiRecord.C(months, "unit"), id);
		if (monthRows.Count > 1 && !headquarters)
		{
			var chart = new CWikiChart { Unit = men ? w.Text("WIKI_CHART_MEN", "Men") : w.Text("WIKI_CHART_STRENGTH", "Strength") };
			chart.Lines.Add((name, 0));
			foreach (int row in monthRows)
			{
				long strength = months[row, CWikiRecord.C(months, "strength")];
				chart.Points.Add(((int)(months.Hours[row] / OpenHOI3.Sim.CGameState.HoursPerDay), new[] { men ? strength / 10 : strength / 1000 }));
			}
			stat.Blocks.Add(new CWikiBlock { Chart = chart, Note = kind == EUnitKind.Division
				? w.Text("WIKI_NOTE_STRENGTH", "On the first of each month. A reserve division is held at half strength until mobilised.")
				: w.Text("WIKI_NOTE_STRENGTH_ONLY", "On the first of each month.") });
		}
		var shownByCause = byCause.ToDictionary(p => p.Key, p => Shown(p.Value));
		// The month rows round once a month, the battles' once a battle: in battle is the battles' own sum, air attacks aside.
		var fights = byBattle.Where(p => r.Eng(p.Key).Kind is not (ECombatKind.LandBombing or ECombatKind.NavalBombing or ECombatKind.GroundBombing)).ToList();
		if (fights.Count > 0)
		{
			shownByCause[ELossCause.Combat] = fights.Sum(p => Shown(p.Value.Lost));
		}
		var causes = shownByCause.Where(p => p.Value > 0).OrderByDescending(p => p.Value).ToList();
		if (causes.Count > 0)
		{
			var table = new CWikiTable { Fit = true };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_CAUSE", "Cause"), false), (men ? w.Text("WIKI_COL_MEN", "Men") : w.Text("WIKI_COL_STRENGTH", "Strength"), true) });
			foreach (var pair in causes)
			{
				table.Rows.Add((new List<List<CWikiRun>> { Plain(CWikiWords.Capital(r.UnitCausePhrase(pair.Key, kind))), Plain(Figure(pair.Value)) }, false));
			}
			if (causes.Count > 1)
			{
				table.Rows.Add((new List<List<CWikiRun>> { Plain(w.Text("WIKI_TOTAL", "Total")), Plain(Figure(causes.Sum(p => p.Value))) }, true));
			}
			stat.Blocks.Add(new CWikiBlock { Table = table, Note = w.Text("WIKI_NOTE_LOSSES_OVER_SERVICE", "Losses over its service, by cause.") });
		}
		if (stat.Blocks.Count > 0)
		{
			page.Statistics.Add(stat);
		}
		AddCommandStatistics(r, page, id, headquarters);
		AddTheatreStatistics(r, page, id);
		AddConvoyStatistics(r, page, raids, name, goneAt);
		DamageDealt(r, page, id, kind);
		Missions(r, page, id, goneAt);
		Bombing(r, page, id);
		Carried(r, page, id, kind);
		Readiness(r, page, id);
		return page;
	}

	/// <summary>
	/// Each stay of a ship in a fleet: the ship, from when, until when (-1 still), the fleet it moved to, or whether it was
	/// sunk - from the record's ships made in it, moved in and out, and sunk.
	/// </summary>
	public static List<(int Ship, long From, long To, int MovedTo, bool Sunk)> Stays(CWikiRecord r, int fleet, IEnumerable<int> ships)
	{
		CPlaythroughTable made = r.T("brigade_created"), moved = r.T("brigade_moved"), sunk = r.T("ship_sunk");
		var stays = new List<(int Ship, long From, long To, int MovedTo, bool Sunk)>();
		foreach (int ship in ships)
		{
			long joined = -1;
			int row = made.Where(CWikiRecord.C(made, "brigade"), ship).FirstOrDefault(-1);
			if (row >= 0 && made[row, CWikiRecord.C(made, "unit")] == fleet)
			{
				joined = made.Hours[row];
			}
			foreach (int move in moved.Where(CWikiRecord.C(moved, "brigade"), ship))
			{
				if (moved[move, CWikiRecord.C(moved, "to")] == fleet)
				{
					joined = moved.Hours[move];
				}
				else if (moved[move, CWikiRecord.C(moved, "from")] == fleet && joined >= 0)
				{
					stays.Add((ship, joined, moved.Hours[move], moved[move, CWikiRecord.C(moved, "to")], false));
					joined = -1;
				}
			}
			if (joined >= 0)
			{
				int lost = sunk.Where(CWikiRecord.C(sunk, "brigade"), ship).FirstOrDefault(-1);
				stays.Add(lost >= 0 && sunk.Hours[lost] >= joined ? (ship, joined, sunk.Hours[lost], 0, true) : (ship, joined, -1, 0, false));
			}
		}
		return stays;
	}

	/// <summary>
	/// The units under a headquarters at some time, each stay: made under it or moved under it, until moved away or gone (-1
	/// still), in the order they came.
	/// </summary>
	public static List<(int Unit, long From, long To)> Under(CWikiRecord r, int id)
	{
		CPlaythroughTable created = r.T("unit_created"), parents = r.T("unit_parent"), removed = r.T("unit_removed");
		var events = new List<(long Hour, int Unit, bool In)>();
		foreach (int row in created.Where(CWikiRecord.C(created, "parent"), id))
		{
			events.Add((created.Hours[row], created[row, CWikiRecord.C(created, "unit")], true));
		}
		foreach (int row in parents.Where(CWikiRecord.C(parents, "to"), id))
		{
			events.Add((parents.Hours[row], parents[row, CWikiRecord.C(parents, "unit")], true));
		}
		foreach (int row in parents.Where(CWikiRecord.C(parents, "from"), id))
		{
			events.Add((parents.Hours[row], parents[row, CWikiRecord.C(parents, "unit")], false));
		}
		var open = new Dictionary<int, long>();
		var stays = new List<(int Unit, long From, long To)>();
		foreach ((long hour, int unit, bool into) in events.OrderBy(e => e.Hour).ThenBy(e => e.In))
		{
			if (into)
			{
				open.TryAdd(unit, hour);
			}
			else if (open.Remove(unit, out long from))
			{
				stays.Add((unit, from, hour));
			}
		}
		foreach ((int unit, long from) in open)
		{
			int gone = removed.Where(CWikiRecord.C(removed, "unit"), unit).FirstOrDefault(-1);
			stays.Add((unit, from, gone >= 0 ? removed.Hours[gone] : -1));
		}
		return stays.OrderBy(s => s.From).ThenBy(s => s.Unit).ToList();
	}

	/// <summary>A battle's result for one of its camps: Victory, Defeat, Inconclusive or Ongoing.</summary>
	public static string Result(CWikiRecord r, int battle, int camp)
	{
		int victor = r.Victor(battle);
		return victor == camp ? r.Words.Text("WIKI_VICTORY_WORD", "Victory") : victor != 0 ? r.Words.Text("WIKI_DEFEAT_WORD", "Defeat")
			: r.BattleOver(battle) ? r.Words.Text("WIKI_INCONCLUSIVE", "Inconclusive") : r.Words.Text("WIKI_ONGOING_CAP", "Ongoing");
	}

	/// <summary>What a unit is, in words: "division", "army group", "fleet".</summary>
	public static string KindName(CWikiWords w, EUnitKind kind) => kind switch
	{
		EUnitKind.Theatre => w.Text("WIKI_UNIT_THEATRE", "theatre command"),
		EUnitKind.ArmyGroup => w.Text("WIKI_UNIT_ARMYGROUP", "army group"),
		EUnitKind.Army => w.Text("WIKI_UNIT_ARMY", "army"),
		EUnitKind.Corps => w.Text("WIKI_UNIT_CORPS", "corps"),
		EUnitKind.Division => w.Text("WIKI_UNIT_DIVISION", "division"),
		EUnitKind.Navy => w.Text("WIKI_UNIT_NAVY", "fleet"),
		_ => w.Text("WIKI_UNIT_AIR", "air wing"),
	};

	/// <summary>How a unit's story ends, a sentence for each way: "It was shattered at Warszawa on 3 September 1939."</summary>
	public static string End(CWikiWords w, EUnitRemoval reason, string place, string date)
	{
		string at = place.Length > 0 ? w.Text("WIKI_END_AT", " at $PLACE$", ("PLACE", place)) : "";
		(string key, string english) = reason switch
		{
			EUnitRemoval.Merged => ("WIKI_END_MERGED", "It was merged into another unit$AT$ on $DATE$."),
			EUnitRemoval.Disbanded => ("WIKI_END_DISBANDED", "It was disbanded$AT$ on $DATE$."),
			EUnitRemoval.NoRetreat => ("WIKI_END_NO_RETREAT", "It was destroyed$AT$ on $DATE$, with no way to retreat."),
			EUnitRemoval.Shattered => ("WIKI_END_SHATTERED", "It was shattered$AT$ on $DATE$."),
			EUnitRemoval.Sunk => ("WIKI_END_SUNK", "It was sunk$AT$ on $DATE$."),
			EUnitRemoval.CutOff => ("WIKI_END_CUT_OFF", "It was cut off and lost$AT$ on $DATE$."),
			EUnitRemoval.Annexed => ("WIKI_END_ANNEXED", "It was lost when its country was annexed, on $DATE$."),
			EUnitRemoval.Exiled => ("WIKI_END_EXILED", "It was lost when its government went into exile, on $DATE$."),
			EUnitRemoval.Stranded => ("WIKI_END_STRANDED", "It was lost stranded at sea$AT$ on $DATE$, with nothing to carry it."),
			EUnitRemoval.PassengerLost => ("WIKI_END_PASSENGER", "It was lost$AT$ on $DATE$ with the ships or aircraft carrying it."),
			EUnitRemoval.Landless => ("WIKI_END_LANDLESS", "It was lost$AT$ on $DATE$, its country holding no ground left for it."),
			EUnitRemoval.BaseLost => ("WIKI_END_BASE_LOST", "It was lost with its base$AT$ on $DATE$."),
			EUnitRemoval.AirLostAwayFromBase => ("WIKI_END_AWAY", "It was lost away from any base$AT$ on $DATE$."),
			EUnitRemoval.RebelsGone => ("WIKI_END_REBELS", "It dispersed$AT$ on $DATE$, as its rising ended."),
			EUnitRemoval.Script => ("WIKI_END_SCRIPT", "It was removed by an event$AT$ on $DATE$."),
			_ => ("WIKI_END_OTHER", "Its service ended$AT$ on $DATE$."),
		};
		return w.Text(key, english, ("AT", at), ("DATE", date));
	}

	/// <summary>Why a unit's service ended, in words - every reason its own, the unknown one "Out of service", never the game's.</summary>
	public static string Why(CWikiWords w, EUnitRemoval reason) => reason switch
	{
		EUnitRemoval.Merged => w.Text("WIKI_WHY_MERGED", "Merged"),
		EUnitRemoval.Disbanded => w.Text("WIKI_WHY_DISBANDED", "Disbanded"),
		EUnitRemoval.NoRetreat => w.Text("WIKI_WHY_NO_RETREAT", "Destroyed with no way to retreat"),
		EUnitRemoval.Shattered => w.Text("WIKI_WHY_SHATTERED", "Shattered"),
		EUnitRemoval.Sunk => w.Text("WIKI_WHY_SUNK", "Sunk"),
		EUnitRemoval.CutOff => w.Text("WIKI_WHY_CUT_OFF", "Cut off and lost"),
		EUnitRemoval.Annexed => w.Text("WIKI_WHY_ANNEXED", "Lost when its country was annexed"),
		EUnitRemoval.Exiled => w.Text("WIKI_WHY_EXILED", "Lost when its government went into exile"),
		EUnitRemoval.Stranded => w.Text("WIKI_WHY_STRANDED", "Lost stranded at sea"),
		EUnitRemoval.PassengerLost => w.Text("WIKI_WHY_PASSENGER", "Lost with the ships or aircraft carrying it"),
		EUnitRemoval.Landless => w.Text("WIKI_WHY_LANDLESS", "Lost, its country holding no ground left for it"),
		EUnitRemoval.BaseLost => w.Text("WIKI_WHY_BASE_LOST", "Lost with its base"),
		EUnitRemoval.AirLostAwayFromBase => w.Text("WIKI_WHY_AWAY", "Lost away from any base"),
		EUnitRemoval.RebelsGone => w.Text("WIKI_WHY_REBELS", "Dispersed as its rising ended"),
		EUnitRemoval.Script => w.Text("WIKI_WHY_SCRIPT", "Removed by an event"),
		_ => w.Text("WIKI_WHY_OTHER", "Out of service"),
	};

	/// <summary>A battle's dates as a table's cell gives them: "2–17 Sep 1939", or "1 Jan 1936 – present" for one still fought.</summary>
	public static string Dates(CWikiRecord r, int battle) => r.BattleOver(battle)
		? r.Words.ShortSpan(r.Eng(battle).Start, r.BattleEnd(battle)) : r.Words.OpenSpan(r.Eng(battle).Start, cell: true);

	/// <summary>When something began, as a table's cell gives it: "At the start" for what the record found as it began, else the day.</summary>
	public static string Begun(CWikiRecord r, long hour) => hour < 0 || r.AtStart(hour) ? r.Words.Text("WIKI_AT_THE_START_CELL", "At the start") : r.Words.ShortDate(hour);

	/// <summary>
	/// Whether a stay - a ship's in a fleet, a unit's under another, a leader's in a command - began at the start and ended
	/// in the record's first week, as the AI's first days shape its forces: not worth a row.
	/// </summary>
	public static bool Passing(CWikiRecord r, long from, long to) => to >= 0 && r.AtStart(from) && to < r.Began + 7 * OpenHOI3.Sim.CGameState.HoursPerDay;

	/// <summary>Phrases as English lists them: "a", "a and b", "a, b and c".</summary>
	private static string ListOf(CWikiWords w, List<string> parts) => parts.Count == 0 ? ""
		: string.Join(", ", parts.Take(parts.Count - 1)) + (parts.Count > 1 ? w.Text("WIKI_LIST_AND", " and ") : "") + parts[^1];

	/// <summary>
	/// The different enemy ships a unit's fire hit (<c>ship_hit</c>, from 2026-12-04): each ship once, however often and in
	/// however many battles it was hit - over the engagements given, or over its whole service. Nought for a record from
	/// before, which has none of its rows.
	/// </summary>
	public static long ShipsHit(CWikiRecord r, int id, ICollection<int>? engagements = null)
	{
		CPlaythroughTable hit = r.T("ship_hit");
		return hit.Where(CWikiRecord.C(hit, "unit"), id)
			.Where(row => engagements is null || engagements.Contains(hit[row, CWikiRecord.C(hit, "battle")]))
			.Select(row => hit[row, CWikiRecord.C(hit, "ship")]).Distinct().Count();
	}

	/// <summary>
	/// A wing's ships hit and sunk in its lead: "Its fire hit 23 ships and sank two." - one sunk named, "and sank one,
	/// 'Thor' HSK-4, on 26 December 1942"; still in service, "has hit".
	/// </summary>
	public static List<CWikiRun> HitAndSank(CWikiRecord r, long shipsHit, List<int> kills, bool still)
	{
		CWikiWords w = r.Words;
		string hit = w.Counted(shipsHit, "WIKI_N_SHIPS", "ship", "ships");
		if (kills.Count == 0)
		{
			return Plain(still ? w.Text("WIKI_WING_HAS_HIT", "Its fire has hit $N$. ", ("N", hit)) : w.Text("WIKI_WING_HIT", "Its fire hit $N$. ", ("N", hit)));
		}
		if (kills.Count == 1)
		{
			CPlaythroughTable sunk = r.T("ship_sunk");
			return w.Runs("WIKI_WING_HIT_SANK_ONE", "Its fire hit $N$ and sank one, $SHIP$, on $DATE$. ", ("N", Plain(hit)),
				("SHIP", Ship(r, sunk[kills[0], CWikiRecord.C(sunk, "brigade")])), ("DATE", Plain(w.Date(sunk.Hours[kills[0]]))));
		}
		return Plain(still ? w.Text("WIKI_WING_HAS_HIT_SUNK", "Its fire has hit $N$ and sunk $M$. ", ("N", hit), ("M", w.Count(kills.Count)))
			: w.Text("WIKI_WING_HIT_SANK", "Its fire hit $N$ and sank $M$. ", ("N", hit), ("M", w.Count(kills.Count))));
	}

	/// <summary>A camp's side in a battle, as a table's cell gives it: those who attacked first, or those attacked.</summary>
	public static string Side(CWikiWords w, int camp) => camp == 1 ? w.Text("WIKI_ATTACKING", "Attacking") : w.Text("WIKI_DEFENDING", "Defending");

	// ---- What it sank, raided, took and commanded ----------------------------------------------------------------------

	/// <summary>
	/// The <c>ship_sunk</c> rows of the warships a unit's ships or groups sank while they were in it, in battle or out of
	/// one, in the order they were sunk - each stay's sinkings by the ship or group of the stay. A convoy's ships, made for
	/// a raid, are left out: the raids tell them (<see cref="Raids"/>).
	/// </summary>
	public static List<int> Sinkings(CWikiRecord r, List<(int Ship, long From, long To, int MovedTo, bool Sunk)> stays)
	{
		CPlaythroughTable sunk = r.T("ship_sunk");
		int by = CWikiRecord.C(sunk, "by"), brigade = CWikiRecord.C(sunk, "brigade");
		var rows = new SortedSet<int>();
		foreach (var stay in stays)
		{
			foreach (int row in sunk.Where(by, stay.Ship, stay.From, stay.To < 0 ? long.MaxValue : stay.To + 1))
			{
				if (!r.IsConvoyShip(sunk[row, brigade]))
				{
					rows.Add(row);
				}
			}
		}
		return rows.ToList();
	}

	/// <summary>A unit's raids on convoys, its <c>convoy_raid</c> rows in their order: struck, or beaten off by the escorts.</summary>
	public static List<int> Raids(CWikiRecord r, int id)
	{
		CPlaythroughTable raids = r.T("convoy_raid");
		return raids.Where(CWikiRecord.C(raids, "unit"), id);
	}

	/// <summary>The convoy ships a raid's rows sank, escorts and transports, as the game counts them before and after.</summary>
	public static long ConvoyShips(CWikiRecord r, IEnumerable<int> rows) => rows.Sum(row => (long)Escorts(r, row) + Transports(r, row));

	private static int Escorts(CWikiRecord r, int row)
	{
		CPlaythroughTable raids = r.T("convoy_raid");
		return raids[row, CWikiRecord.C(raids, "escorts_before")] - raids[row, CWikiRecord.C(raids, "escorts_after")];
	}

	private static int Transports(CWikiRecord r, int row)
	{
		CPlaythroughTable raids = r.T("convoy_raid");
		return raids[row, CWikiRecord.C(raids, "transports_before")] - raids[row, CWikiRecord.C(raids, "transports_after")];
	}

	private static bool BeatenOff(CWikiRecord r, int row)
	{
		CPlaythroughTable raids = r.T("convoy_raid");
		return raids[row, CWikiRecord.C(raids, "beaten_off")] == 1;
	}

	/// <summary>
	/// What a fleet or a wing is made of now, as the order of battle gives it, after its kind: " (Convoy Raider ×3)", " (Heavy
	/// Cruiser, Destroyer ×4)" - three types at most; nothing for another kind of unit, or one that holds nothing.
	/// </summary>
	public static string Role(CWikiRecord r, int id, EUnitKind kind)
	{
		if (kind is not (EUnitKind.Navy or EUnitKind.Air))
		{
			return "";
		}
		CWikiWords w = r.Words;
		List<string> keys = r.LiveUnit(id) is { } live
			? live.SubUnits.Select(s => s.Type.Key).ToList()
			: r.Holding(id).Select(b => r.Brigade(b).Type).Where(t => t.Length > 0).ToList();
		var parts = keys.GroupBy(k => k).Select(g => g.Count() == 1 ? w.Game(g.Key) : $"{w.Game(g.Key)} ×{g.Count()}").ToList();
		return parts.Count == 0 ? "" : " (" + string.Join(", ", parts.Take(3)) + (parts.Count > 3 ? ", …" : "") + ")";
	}

	/// <summary>
	/// A unit's record in its infobox, as a commander's: "15 battles: 1 won, 0 lost, 14 undecided", by the camp it fought
	/// for in each; and the wars its battles were fought in, a line each.
	/// </summary>
	public static void AddRecord(CWikiRecord r, CWikiPage page, Dictionary<int, int> camps)
	{
		if (camps.Count == 0)
		{
			return;
		}
		CWikiWords w = r.Words;
		int won = camps.Count(p => r.Victor(p.Key) == p.Value);
		int lost = camps.Count(p => r.Victor(p.Key) is int victor && victor != 0 && victor != p.Value);
		int undecided = camps.Count - won - lost;
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_RECORD", "Record"), Value = Plain(w.Text("WIKI_LEADER_RECORD", "$N$: $W$ won, $L$ lost",
			("N", w.Counted(camps.Count, "WIKI_N_BATTLES", "battle", "battles")), ("W", CWikiWords.Figure(won)), ("L", CWikiWords.Figure(lost)))
			+ (undecided > 0 ? w.Text("WIKI_LEADER_RECORD_UNDECIDED", ", $N$ undecided", ("N", CWikiWords.Figure(undecided))) : "")) });
		var wars = camps.Keys.Select(b => r.Eng(b).War).Where(x => x != 0).Distinct().OrderBy(x => x).ToList();
		if (wars.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_UNIT_WARS", "Wars"),
				Value = wars.Select((war, i) => i == 0 ? War(r, war) : Join(Plain("\n"), War(r, war))).SelectMany(x => x).ToList() });
		}
	}

	/// <summary>A wing's battles by their kind: "It flew in 47 battles: 31 attacks on troops, four attacks on shipping and 12 air battles."</summary>
	public static string Flown(CWikiRecord r, IEnumerable<int> battles)
	{
		CWikiWords w = r.Words;
		var all = battles.ToList();
		var parts = all.GroupBy(b => r.Eng(b).Kind).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => g.Key switch
		{
			ECombatKind.LandBombing => w.Counted(g.Count(), "WIKI_N_TROOP_ATTACKS", "attack on troops", "attacks on troops"),
			ECombatKind.NavalBombing => w.Counted(g.Count(), "WIKI_N_SHIPPING_ATTACKS", "attack on shipping", "attacks on shipping"),
			ECombatKind.GroundBombing => w.Counted(g.Count(), "WIKI_N_BOMBING_RAIDS", "bombing raid", "bombing raids"),
			ECombatKind.Air => w.Counted(g.Count(), "WIKI_N_AIR_BATTLES", "air battle", "air battles"),
			ECombatKind.Naval => w.Counted(g.Count(), "WIKI_N_SEA_BATTLES", "battle at sea", "battles at sea"),
			_ => w.Counted(g.Count(), "WIKI_N_LAND_BATTLES", "battle on land", "battles on land"),
		}).ToList();
		string list = string.Join(", ", parts.Take(parts.Count - 1)) + (parts.Count > 1 ? w.Text("WIKI_LIST_AND", " and ") : "") + parts[^1];
		return parts.Count == 1
			? w.Text("WIKI_WING_FLEW_ONE_KIND", "It flew in $LIST$. ", ("LIST", list))
			: w.Text("WIKI_WING_FLEW", "It flew in $N$: $LIST$. ", ("N", w.Counted(all.Count, "WIKI_N_BATTLES", "battle", "battles")), ("LIST", list));
	}

	/// <summary>What a wing sank: "It sank one ship, 'Thor' HSK-4, on 26 December 1942." - more than one counted.</summary>
	public static List<CWikiRun> Sank(CWikiRecord r, List<int> kills, bool still)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable sunk = r.T("ship_sunk");
		if (kills.Count == 1)
		{
			return w.Runs("WIKI_WING_SANK_ONE", "It sank one ship, $SHIP$, on $DATE$. ", ("SHIP", Ship(r, sunk[kills[0], CWikiRecord.C(sunk, "brigade")])),
				("DATE", Plain(w.Date(sunk.Hours[kills[0]]))));
		}
		return Plain(still ? w.Text("WIKI_WING_HAS_SUNK", "It has sunk $N$. ", ("N", w.Counted(kills.Count, "WIKI_N_SHIPS", "ship", "ships")))
			: w.Text("WIKI_WING_SANK", "It sank $N$. ", ("N", w.Counted(kills.Count, "WIKI_N_SHIPS", "ship", "ships"))));
	}

	/// <summary>
	/// A raider's raids in its lead: "As a raider it has struck at convoys 1,280 times, sinking 1,116 convoy ships: 266
	/// escorts and 850 transports. The escorts have beaten it off twice." - the convoy ships, which the game counts and
	/// does not name, are no warships sunk. Nothing for a unit that never found a convoy.
	/// </summary>
	public static string Raider(CWikiRecord r, List<int> raids, bool still)
	{
		if (raids.Count == 0)
		{
			return "";
		}
		CWikiWords w = r.Words;
		var struck = raids.Where(row => !BeatenOff(r, row)).ToList();
		int beaten = raids.Count - struck.Count;
		long escorts = struck.Sum(row => (long)Escorts(r, row)), transports = struck.Sum(row => (long)Transports(r, row));
		string text = "";
		if (struck.Count > 0)
		{
			string ships = escorts + transports == 0 ? w.Text("WIKI_RAIDS_NONE_SUNK", "none of their ships")
				: escorts > 0 && transports > 0 ? w.Text("WIKI_RAIDS_SHIPS", "$N$: $E$ and $T$", ("N", w.Counted(escorts + transports, "WIKI_N_CONVOY_SHIPS", "convoy ship", "convoy ships")),
					("E", w.Counted(escorts, "WIKI_N_ESCORTS", "escort", "escorts")), ("T", w.Counted(transports, "WIKI_N_TRANSPORTS", "transport", "transports")))
				: escorts > 0 ? w.Counted(escorts, "WIKI_N_CONVOY_ESCORTS", "convoy escort", "convoy escorts")
				: w.Counted(transports, "WIKI_N_CONVOY_TRANSPORTS", "convoy transport", "convoy transports");
			text += still
				? w.Text("WIKI_UNIT_HAS_RAIDED", "As a raider it has struck at convoys $N$, sinking $SHIPS$. ", ("N", w.Times(struck.Count)), ("SHIPS", ships))
				: w.Text("WIKI_UNIT_RAIDED", "As a raider it struck at convoys $N$, sinking $SHIPS$. ", ("N", w.Times(struck.Count)), ("SHIPS", ships));
		}
		if (beaten > 0)
		{
			text += still
				? w.Text("WIKI_UNIT_HAS_BEEN_BEATEN_OFF", "Convoys' escorts have beaten it off $N$. ", ("N", w.Times(beaten)))
				: w.Text("WIKI_UNIT_BEATEN_OFF", "Convoys' escorts beat it off $N$. ", ("N", w.Times(beaten)));
		}
		return text;
	}

	/// <summary>
	/// The organisation its fire took off the units it fought on land, as the game keeps it - their units' averages
	/// (<c>battle_unit.organisation_dealt</c>, <see cref="CBattleDamage.Fine"/> times finer than thousandths) - in points.
	/// </summary>
	public static string Organisation(CWikiRecord r, int id)
	{
		CPlaythroughTable units = r.T("battle_unit");
		long dealt = 0;
		foreach (int row in units.Where(CWikiRecord.C(units, "unit"), id))
		{
			int engagement = units[row, CWikiRecord.C(units, "battle")];
			if (r.IsEngagement(engagement) && r.Eng(engagement).Kind == ECombatKind.Land)
			{
				dealt += units[row, CWikiRecord.C(units, "organisation_dealt")];
			}
		}
		long points = CWikiRecord.Dealt(dealt) / 1000;
		return points < 1 ? "" : r.Words.Text("WIKI_UNIT_ORGANISATION_DEALT", "Its fire took $N$ off the units it fought. ",
			("N", r.Words.Counted(points, "WIKI_N_ORGANISATION_POINTS", "point of organisation", "points of organisation")));
	}

	/// <summary>
	/// How a unit's story ends in its lead: merged into a unit the record names, lost in an encirclement, else as
	/// <see cref="End"/> says it.
	/// </summary>
	public static List<CWikiRun> Ended(CWikiRecord r, int id, EUnitRemoval reason, int lostAt, long goneAt, int mergedInto)
	{
		CWikiWords w = r.Words;
		string at = lostAt > 0 ? w.Text("WIKI_END_AT", " at $PLACE$", ("PLACE", r.Province(lostAt))) : "";
		if (mergedInto != 0)
		{
			return w.Runs("WIKI_END_MERGED_INTO", "It was merged into the $UNIT$$AT$ on $DATE$.", ("UNIT", Unit(r, mergedInto)), ("AT", Plain(at)), ("DATE", Plain(w.Date(goneAt))));
		}
		CPlaythroughTable pockets = r.T("pocket_unit"), started = r.T("pocket_started");
		int pocket = pockets.Where(CWikiRecord.C(pockets, "unit"), id).Select(row => pockets[row, CWikiRecord.C(pockets, "pocket")]).FirstOrDefault();
		int pocketRow = pocket == 0 ? -1 : started.Where(CWikiRecord.C(started, "pocket"), pocket).FirstOrDefault(-1);
		if (pocketRow >= 0 && CWikiCategories.IsLoss(reason))
		{
			string why = Why(w, reason);
			return w.Runs("WIKI_END_IN_POCKET", "It was $WHY$ in the $POCKET$ on $DATE$.", ("WHY", Plain(why.Length > 0 ? char.ToLowerInvariant(why[0]) + why[1..] : why)),
				("POCKET", new List<CWikiRun> { new(CWikiPocketPage.Name(r, pocketRow), new CWikiAddress(EWikiKind.Pocket, pocket.ToString())) }), ("DATE", Plain(w.Date(goneAt))));
		}
		return Plain(End(w, reason, lostAt > 0 ? r.Province(lostAt) : "", w.Date(goneAt)));
	}

	/// <summary>
	/// Who led a unit of one or two commanders, with their dates: "It was led by Sigel, W. until 12 March 1939, then by von
	/// Richthofen." - one given it after it was made "from" a day, one still leading a unit in service "since" it.
	/// </summary>
	public static List<CWikiRun> LedBy(CWikiRecord r, int id, long madeAt, long goneAt)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable leaders = r.T("unit_leader");
		var rows = leaders.Where(CWikiRecord.C(leaders, "unit"), id);
		var spans = new List<(int Leader, long From, long To)>();
		for (int i = 0; i < rows.Count; i++)
		{
			int leader = leaders[rows[i], CWikiRecord.C(leaders, "to")];
			if (leader != 0)
			{
				spans.Add((leader, leaders.Hours[rows[i]], i + 1 < rows.Count ? leaders.Hours[rows[i + 1]] : goneAt));
			}
		}
		// From its first day - for a unit of the start, its first week, as the AI's first days hand out commands.
		bool fromTheFirst = spans.Count > 0 && (spans[0].From < madeAt + OpenHOI3.Sim.CGameState.HoursPerDay
			|| (r.AtStart(madeAt) && spans[0].From < r.Began + 7 * OpenHOI3.Sim.CGameState.HoursPerDay));
		bool toTheLast = spans.Count > 0 && (spans[^1].To < 0 || spans[^1].To >= goneAt - OpenHOI3.Sim.CGameState.HoursPerDay);
		if (spans.Count == 1 && !fromTheFirst)
		{
			var (leader, from, to) = spans[0];
			return to < 0
				? w.Runs("WIKI_LED_BY_SINCE", "It has been led by $LEADER$ since $DATE$. ", ("LEADER", Leader(r, leader)), ("DATE", Plain(w.Date(from))))
				: toTheLast ? w.Runs("WIKI_LED_BY_FROM", "It was led by $LEADER$ from $DATE$. ", ("LEADER", Leader(r, leader)), ("DATE", Plain(w.Date(from))))
				: w.Runs("WIKI_LED_BY_FROM_TO", "It was led by $LEADER$ from $FROM$ to $TO$. ", ("LEADER", Leader(r, leader)), ("FROM", Plain(w.Date(from))), ("TO", Plain(w.Date(to))));
		}
		if (spans.Count == 2 && spans[0].Leader != spans[1].Leader && fromTheFirst && toTheLast)
		{
			return w.Runs("WIKI_LED_BY_THEN", "It was led by $FIRST$ until $DATE$, then by $SECOND$. ", ("FIRST", Leader(r, spans[0].Leader)),
				("DATE", Plain(w.Date(spans[1].From))), ("SECOND", Leader(r, spans[1].Leader)));
		}
		return Join(Plain(w.Text("WIKI_LED_BY", "It was led by ")), List(w, spans.Select(s => s.Leader).Distinct().Select(l => Leader(r, l))), Plain(". "));
	}

	/// <summary>A unit's former names: "It was formerly the 255th Brigade (until 3 May 1941)." - nothing for one never renamed.</summary>
	public static string Names(CWikiRecord r, int id, long madeAt)
	{
		CPlaythroughTable created = r.T("unit_created"), renamed = r.T("unit_renamed");
		var rows = renamed.Where(CWikiRecord.C(renamed, "unit"), id);
		if (rows.Count == 0)
		{
			return "";
		}
		CWikiWords w = r.Words;
		int made = created.Where(CWikiRecord.C(created, "unit"), id).FirstOrDefault(-1);
		var names = new List<(string Name, long Until)>();
		string current = made >= 0 ? r.Text(created[made, CWikiRecord.C(created, "name")]) : "";
		foreach (int row in rows)
		{
			string next = r.Text(renamed[row, CWikiRecord.C(renamed, "name")]);
			if (current.Length > 0 && current != next)
			{
				names.Add((current.Contains('§') ? CWikiRecord.Clean(current) : current, renamed.Hours[row]));
			}
			current = next;
		}
		string now = r.UnitName(id);
		var former = names.Where(n => n.Name != now).Select(n => w.Text("WIKI_FORMER_NAME", "the $NAME$ (until $DATE$)", ("NAME", n.Name), ("DATE", w.Date(n.Until)))).ToList();
		return former.Count == 0 ? "" : w.Text("WIKI_UNIT_FORMERLY", "It was formerly $LIST$. ",
			("LIST", string.Join(", ", former.Take(former.Count - 1)) + (former.Count > 1 ? w.Text("WIKI_LIST_AND", " and ") : "") + former[^1]));
	}

	/// <summary>
	/// A fleet's home ports, by the time it lay in each: "Its home ports were Wilhelmshaven, Brest and Kiel." - the three it
	/// lay in longest, a week at least each.
	/// </summary>
	public static List<CWikiRun> Ports(CWikiRecord r, List<(long Hour, int Province)> road, long goneAt)
	{
		long end = goneAt >= 0 ? goneAt : r.State.TotalHours;
		var time = new Dictionary<int, long>();
		for (int i = 0; i < road.Count; i++)
		{
			int province = road[i].Province;
			if (province > 0 && province < r.State.Provinces.Count && !r.State.Province(province).IsSea)
			{
				time[province] = time.GetValueOrDefault(province) + (i + 1 < road.Count ? road[i + 1].Hour : end) - road[i].Hour;
			}
		}
		var ports = time.Where(p => p.Value >= 7 * OpenHOI3.Sim.CGameState.HoursPerDay).OrderByDescending(p => p.Value).ThenBy(p => p.Key).Take(3).Select(p => p.Key).ToList();
		CWikiWords w = r.Words;
		return ports.Count switch
		{
			0 => new(),
			1 => w.Runs("WIKI_FLEET_PORT", "Its home port was $PORT$.", ("PORT", Province(r, ports[0]))),
			_ => w.Runs("WIKI_FLEET_PORTS", "Its home ports were $PORTS$.", ("PORTS", List(w, ports.Select(p => Province(r, p))))),
		};
	}

	/// <summary>
	/// The provinces a division took, a paragraph: "It took 46 provinces from the United Kingdom, the first Tobruk on 3 May
	/// 1941 and the last Sollum on 12 June 1942." (<see cref="CWikiRecord.ProvincesTaken"/>).
	/// </summary>
	public static List<CWikiRun> Took(CWikiRecord r, List<(long Hour, int Province, string From)> taken, bool still)
	{
		CWikiWords w = r.Words;
		int count = taken.Select(t => t.Province).Distinct().Count();
		var from = taken.GroupBy(t => t.From).Where(g => g.Key.Length > 0).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => g.Key).ToList();
		var countries = from.Count == 0 ? new List<CWikiRun>()
			: Join(Plain(w.Text("WIKI_FROM_COUNTRIES", " from ")), List(w, from.Take(3).Select(t => Prose(r, t))),
				from.Count > 3 ? Plain(w.Text("WIKI_AND_OTHERS", " and others")) : new());
		if (count == 1)
		{
			return w.Runs("WIKI_UNIT_TOOK_ONE", "It took one province$FROM$, $PROVINCE$, on $DATE$.", ("FROM", countries), ("PROVINCE", Province(r, taken[0].Province)),
				("DATE", Plain(w.Date(taken[0].Hour))));
		}
		return w.Runs(still ? "WIKI_UNIT_HAS_TAKEN" : "WIKI_UNIT_TOOK", still
				? "It has taken $N$$FROM$, the first $FIRST$ on $DATE$ and the latest $LAST$ on $LATEST$."
				: "It took $N$$FROM$, the first $FIRST$ on $DATE$ and the last $LAST$ on $LATEST$.",
			("N", Plain(w.Counted(count, "WIKI_N_PROVINCES", "province", "provinces"))), ("FROM", countries),
			("FIRST", Province(r, taken[0].Province)), ("DATE", Plain(w.Date(taken[0].Hour))),
			("LAST", Province(r, taken[^1].Province)), ("LATEST", Plain(w.Date(taken[^1].Hour))));
	}

	/// <summary>
	/// A division's brigades or a wing's groups where they changed after it was made, each stay a row: its name, type, when
	/// it joined and where it left for - the record keeps no brigade's loss, so one gone with its unit has no end.
	/// </summary>
	public static void AddBrigades(CWikiRecord r, CWikiPage page, int id, EUnitKind kind, long madeAt, long goneAt, List<int> served)
	{
		if (kind is not (EUnitKind.Division or EUnitKind.Air))
		{
			return;
		}
		// A stay of less than a day - a brigade made and handed on at once, as the AI splits what it builds - is no row.
		var stays = Stays(r, id, served).Where(s => !Passing(r, s.From, s.To) && (s.To < 0 || s.To - s.From >= OpenHOI3.Sim.CGameState.HoursPerDay)).ToList();
		if (!stays.Any(s => s.From >= madeAt + OpenHOI3.Sim.CGameState.HoursPerDay || s.To >= 0))
		{
			return;
		}
		CWikiWords w = r.Words;
		bool air = kind == EUnitKind.Air;
		var table = new CWikiTable { Sortable = true, Cap = 15 };
		table.Columns.AddRange(new[] { (air ? w.Text("WIKI_COL_GROUP", "Group") : w.Text("WIKI_COL_BRIGADE", "Brigade"), false), (w.Text("WIKI_COL_TYPE", "Type"), false),
			(w.Text("WIKI_COL_JOINED", "Joined"), false), (w.Text("WIKI_COL_LEFT", "Left"), false) });
		foreach (var stay in stays.OrderBy(s => s.From).ThenBy(s => s.Ship))
		{
			(string brigadeName, string typeKey) = r.Brigade(stay.Ship);
			string type = typeKey.Length > 0 ? w.Game(typeKey) : "–";
			string label = brigadeName.Length > 0 ? (brigadeName.Contains('§') ? CWikiRecord.Clean(brigadeName) : brigadeName) : type;
			List<CWikiRun> left = stay.To < 0 ? Plain("–")
				: stay.MovedTo != 0 ? Join(Plain(w.ShortDate(stay.To) + " → "), Unit(r, stay.MovedTo))
				: Plain(w.ShortDate(stay.To));
			table.Rows.Add((new List<List<CWikiRun>> { Plain(label), Plain(type), Plain(Begun(r, stay.From)), left }, false));
			table.Keys.Add(new IComparable[] { label, type, stay.From, stay.To < 0 ? long.MaxValue : stay.To });
		}
		var section = new CWikiSection(air ? w.Text("WIKI_SECTION_GROUPS", "Groups") : w.Text("WIKI_SECTION_BRIGADES", "Brigades"));
		section.Blocks.Add(new CWikiBlock { Table = table, Note = w.Text("WIKI_NOTE_BRIGADES", "Each stay in it; the record keeps no brigade's loss, so one gone with the unit has no end.") });
		page.Sections.Add(section);
	}

	/// <summary>
	/// A wing's bases, each stay a row: where it stood a day or more at a time, its flights through other provinces on
	/// its missions left out, a return to the same base one stay.
	/// </summary>
	public static void AddBases(CWikiRecord r, CWikiPage page, int id, EUnitKind kind, long goneAt)
	{
		if (kind != EUnitKind.Air)
		{
			return;
		}
		var road = r.Road(id);
		long end = goneAt >= 0 ? goneAt : r.State.TotalHours;
		var bases = new List<(int Province, long From, long To)>();
		for (int i = 0; i < road.Count; i++)
		{
			long to = i + 1 < road.Count ? road[i + 1].Hour : end;
			if (to - road[i].Hour < OpenHOI3.Sim.CGameState.HoursPerDay || road[i].Province <= 0)
			{
				continue;
			}
			if (bases.Count > 0 && bases[^1].Province == road[i].Province)
			{
				bases[^1] = (bases[^1].Province, bases[^1].From, to);
			}
			else
			{
				bases.Add((road[i].Province, road[i].Hour, to));
			}
		}
		if (bases.Count < 2)
		{
			return;
		}
		// A base a row: when it first came, when it last left - present for the one it stands at - and its days there, the
		// longest first; a wing the AI moves back and forth between two bases is two rows, not a hundred.
		CWikiWords w = r.Words;
		var table = new CWikiTable { Sortable = true, Cap = 15, Fit = true };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_BASE", "Base"), false), (w.Text("WIKI_COL_FIRST", "First"), false), (w.Text("WIKI_COL_LAST", "Last"), false),
			(w.Text("WIKI_COL_DAYS", "Days"), true) });
		int now = goneAt < 0 ? bases[^1].Province : 0;
		foreach (var group in bases.GroupBy(b => b.Province).Select(g => (Province: g.Key, From: g.Min(b => b.From), To: g.Max(b => b.To),
			Days: g.Sum(b => b.To - b.From) / OpenHOI3.Sim.CGameState.HoursPerDay)).OrderByDescending(g => g.Days).ThenBy(g => g.From))
		{
			string to = group.Province == now ? w.Text("WIKI_PRESENT", "present") : w.ShortDate(group.To);
			table.Rows.Add((new List<List<CWikiRun>> { Province(r, group.Province), Plain(Begun(r, group.From)), Plain(to), Plain(CWikiWords.Figure(group.Days)) }, false));
			table.Keys.Add(new IComparable[] { r.Province(group.Province), group.From, group.Province == now ? long.MaxValue : group.To, group.Days });
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_BASES", "Bases"));
		section.Blocks.Add(new CWikiBlock { Table = table, Note = w.Text("WIKI_NOTE_BASES",
			"Each base it stood at a day or more at a time - its flights on missions left out - with when it first came and last left, and its days there in all.") });
		page.Sections.Add(section);
	}

	/// <summary>
	/// A division's service by theatre and front, from its rows on the first of each month (<c>unit_month</c>): the
	/// headquarters of the theatre it stood in and the enemy its front faced, months alike one row - a month off the front
	/// in the same theatre part of the row it is in; a month in a theatre of no command of its country's and on no front
	/// is left out.
	/// </summary>
	public static void AddTheatres(CWikiRecord r, CWikiPage page, int id, EUnitKind kind, string owner, long goneAt)
	{
		if (kind != EUnitKind.Division)
		{
			return;
		}
		CPlaythroughTable months = r.T("unit_month");
		var rows = months.Where(CWikiRecord.C(months, "unit"), id);
		var spans = new List<(int Headquarters, int Enemy, long From, long To)>();
		for (int i = 0; i < rows.Count; i++)
		{
			int row = rows[i];
			long hour = months.Hours[row];
			int country = months[row, CWikiRecord.C(months, "owner")], theatre = months[row, CWikiRecord.C(months, "theatre")], front = months[row, CWikiRecord.C(months, "front")];
			int hq = r.TheatreHeadquarters(hour, country, theatre);
			int enemy = front >= 0 ? r.FrontEnemy(hour, country, theatre, front) : 0;
			long to = i + 1 < rows.Count ? months.Hours[rows[i + 1]] : goneAt;
			if (hq == 0 && enemy == 0)
			{
				continue;
			}
			// A month off the front in the same theatre - the line moving past it - is no new row: its span goes on.
			if (spans.Count > 0 && spans[^1].Headquarters == hq && (spans[^1].Enemy == enemy || enemy == 0 || spans[^1].Enemy == 0))
			{
				spans[^1] = (hq, spans[^1].Enemy != 0 ? spans[^1].Enemy : enemy, spans[^1].From, to);
			}
			else
			{
				spans.Add((hq, enemy, hour, to));
			}
		}
		if (spans.Count == 0)
		{
			return;
		}
		CWikiWords w = r.Words;
		var table = new CWikiTable { Cap = 15, Fit = true };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_THEATRE", "Theatre"), false), (w.Text("WIKI_COL_FRONT_AGAINST", "Front against"), false),
			(w.Text("WIKI_COL_FROM", "From"), false), (w.Text("WIKI_COL_TO", "To"), false) });
		foreach (var span in spans)
		{
			table.Rows.Add((new List<List<CWikiRun>> { span.Headquarters != 0 ? Unit(r, span.Headquarters) : Plain("–"),
				span.Enemy != 0 ? Country(r, r.Text(span.Enemy)) : Plain("–"), Plain(Begun(r, span.From)),
				Plain(span.To >= 0 ? w.ShortDate(span.To) : w.Text("WIKI_PRESENT", "present")) }, false));
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_THEATRES", "Theatres and fronts"));
		section.Blocks.Add(new CWikiBlock { Table = table, Note = w.Text("WIKI_NOTE_THEATRES",
			"Where it stood on the first of each month: the command of its theatre, and the enemy across its front.") });
		page.Sections.Add(section);
	}

	/// <summary>
	/// The units under a headquarters a week or more, each stay a row (<see cref="Under"/>): a unit back within a week one
	/// stay, the AI moving its units in and out from day to day; a unit that never held anything left out.
	/// </summary>
	public static List<(int Unit, long From, long To)> Subordinates(CWikiRecord r, int id)
	{
		const long Week = 7 * OpenHOI3.Sim.CGameState.HoursPerDay;
		var stays = new List<(int Unit, long From, long To)>();
		foreach (var group in Under(r, id).Where(u => r.HeldAny(u.Unit)).GroupBy(u => u.Unit))
		{
			var joined = new List<(int Unit, long From, long To)>();
			foreach (var stay in group.OrderBy(s => s.From))
			{
				if (joined.Count > 0 && joined[^1].To >= 0 && stay.From - joined[^1].To < Week)
				{
					joined[^1] = (stay.Unit, joined[^1].From, stay.To);
				}
				else
				{
					joined.Add(stay);
				}
			}
			stays.AddRange(joined.Where(s => (s.To < 0 || s.To - s.From >= Week) && !Passing(r, s.From, s.To)));
		}
		return stays.OrderBy(s => s.From).ThenBy(s => s.Unit).ToList();
	}

	/// <summary>
	/// A headquarters' battles under its command: what the divisions under it - at any depth, when each fought - fought on
	/// land, lost and cost the enemy, and its largest battles as a table (<see cref="CWikiRecord.CommandRows"/>).
	/// </summary>
	public static void AddCommand(CWikiRecord r, CWikiPage page, int id, bool headquarters)
	{
		if (!headquarters)
		{
			return;
		}
		CPlaythroughTable units = r.T("battle_unit");
		int battleColumn = CWikiRecord.C(units, "battle"), unitColumn = CWikiRecord.C(units, "unit"), sideColumn = CWikiRecord.C(units, "side");
		int lostColumn = CWikiRecord.C(units, "strength_lost"), dealtColumn = CWikiRecord.C(units, "strength_dealt");
		var byBattle = new Dictionary<int, (int Camp, HashSet<int> Divisions, long Lost, long Dealt)>();
		foreach (int row in r.CommandRows(id))
		{
			int engagement = units[row, battleColumn];
			if (!r.IsEngagement(engagement) || r.Eng(engagement).Kind != ECombatKind.Land)
			{
				continue;
			}
			int battle = r.BattleOf(engagement);
			if (!byBattle.TryGetValue(battle, out var was))
			{
				was = (r.Camp(engagement, units[row, sideColumn]), new HashSet<int>(), 0, 0);
			}
			was.Divisions.Add(units[row, unitColumn]);
			byBattle[battle] = (was.Camp, was.Divisions, was.Lost + units[row, lostColumn], was.Dealt + units[row, dealtColumn]);
		}
		if (byBattle.Count == 0)
		{
			return;
		}
		CWikiWords w = r.Words;
		bool still = r.LiveUnit(id) is not null;
		int divisions = byBattle.Values.SelectMany(b => b.Divisions).Distinct().Count();
		long lost = byBattle.Values.Sum(b => CWikiRecord.Men(b.Lost)), inflicted = byBattle.Values.Sum(b => CWikiRecord.Men(CWikiRecord.Dealt(b.Dealt)));
		var section = new CWikiSection(w.Text("WIKI_SECTION_UNDER_COMMAND", "Under its command"));
		// "Under its command 23 divisions have fought 212 battles on land, losing 31,000 men and costing the enemy 28,000." - the
		// verb by how many and whether it still commands, a figure of none left out.
		string d = w.Counted(divisions, "WIKI_N_DIVISIONS", "division", "divisions"), b = w.Counted(byBattle.Count, "WIKI_N_BATTLES", "battle", "battles");
		string verb = !still ? w.Text("WIKI_COMMAND_FOUGHT", "fought") : divisions == 1 ? w.Text("WIKI_COMMAND_HAS_FOUGHT", "has fought") : w.Text("WIKI_COMMAND_HAVE_FOUGHT", "have fought");
		var figures = new List<string>();
		if (lost > 0)
		{
			figures.Add(w.Text("WIKI_COMMAND_LOSING", "losing $N$", ("N", w.Counted(lost, "WIKI_N_MEN", "man", "men"))));
		}
		if (inflicted > 0)
		{
			figures.Add(w.Text("WIKI_COMMAND_COSTING", "costing the enemy $N$", ("N", w.Counted(inflicted, "WIKI_N_MEN", "man", "men"))));
		}
		section.Text(Plain(w.Text("WIKI_COMMAND_FOUGHT_LAND", "Under its command $D$ $VERB$ $B$ on land$FIGURES$.", ("D", d), ("VERB", verb), ("B", b),
			("FIGURES", figures.Count == 0 ? "" : ", " + string.Join(w.Text("WIKI_LIST_AND", " and "), figures)))));
		const int Most = 100;
		var largest = byBattle.OrderByDescending(p => r.LandMenLost(p.Key)).ThenBy(p => p.Key).Take(Most).ToList();
		var table = new CWikiTable { Sortable = true, Cap = 15 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_BATTLE", "Battle"), false), (w.Text("WIKI_COL_DATES", "Dates"), false), (w.Text("WIKI_COL_RESULT", "Result"), false),
			(w.Text("WIKI_COL_DIVISIONS", "Divisions"), true), (w.Text("WIKI_COL_INFLICTED", "Inflicted"), true), (w.Text("WIKI_COL_MEN_LOST", "Men lost"), true) });
		foreach ((int battle, var x) in largest)
		{
			string result = Result(r, battle, x.Camp);
			long given = CWikiRecord.Men(CWikiRecord.Dealt(x.Dealt)), men = CWikiRecord.Men(x.Lost);
			table.Rows.Add((new List<List<CWikiRun>> { Battle(r, battle), Plain(Dates(r, battle)), Plain(result), Plain(CWikiWords.Figure(x.Divisions.Count)),
				Plain(given > 0 ? CWikiWords.Figure(given) : "–"), Plain(men > 0 ? CWikiWords.Figure(men) : "–") }, false));
			table.Keys.Add(new IComparable[] { r.BattleName(battle), r.Eng(battle).Start, result, x.Divisions.Count, given, men });
		}
		section.Blocks.Add(new CWikiBlock { Subheading = w.Text("WIKI_SUB_LARGEST_BATTLES", "Largest battles"), Table = table, Note = byBattle.Count > Most
			? w.Text("WIKI_NOTE_LARGEST_OF", "The $N$ largest of its battles, by the men both sides lost in them; the figures its divisions'.", ("N", w.Count(Most)))
			: w.Text("WIKI_NOTE_LARGEST", "Its battles, the largest first by the men both sides lost in them; the figures its divisions'.") });
		page.Sections.Add(section);
	}

	/// <summary>The men under a headquarters' command on the first of each month, its divisions at any depth (<see cref="CWikiRecord.CommandStrength"/>).</summary>
	public static void AddCommandStatistics(CWikiRecord r, CWikiPage page, int id, bool headquarters)
	{
		if (!headquarters || r.CommandStrength(id) is not { Count: > 1 } months)
		{
			return;
		}
		CWikiWords w = r.Words;
		var chart = new CWikiChart { Unit = w.Text("WIKI_CHART_MEN", "Men") };
		chart.Lines.Add((w.Text("WIKI_LINE_UNDER_COMMAND", "Under its command"), 0));
		foreach ((long hour, long strength) in months)
		{
			chart.Points.Add(((int)(hour / OpenHOI3.Sim.CGameState.HoursPerDay), new[] { strength / 10 }));
		}
		var section = new CWikiSection(w.Text("WIKI_STAT_UNDER_COMMAND", "Men under its command"));
		section.Blocks.Add(new CWikiBlock { Chart = chart, Note = w.Text("WIKI_NOTE_UNDER_COMMAND", "The divisions under it at any depth, on the first of each month.") });
		page.Statistics.Add(section);
	}

	/// <summary>
	/// A theatre's headquarters: the land of its theatre and its fronts, from the record's month rows
	/// (<c>theatre_month</c>, <c>front_month</c>) - how many provinces at the last count and at its largest, around which
	/// province, and the enemies its fronts faced then.
	/// </summary>
	public static void AddTheatre(CWikiRecord r, CWikiPage page, int id)
	{
		CPlaythroughTable months = r.T("theatre_month");
		var rows = months.Where(CWikiRecord.C(months, "headquarters"), id);
		if (rows.Count == 0)
		{
			return;
		}
		CWikiWords w = r.Words;
		int last = rows[^1];
		int Provinces(int row) => months[row, CWikiRecord.C(months, "provinces")];
		int largest = rows.OrderByDescending(Provinces).ThenBy(row => row).First();
		bool now = months.Hours[last] == months.Hours[months.Count - 1] && r.LiveUnit(id) is not null;
		var runs = now
			? w.Runs("WIKI_THEATRE_HOLDS", "Its theatre holds $N$, around $PLACE$", ("N", Plain(w.Counted(Provinces(last), "WIKI_N_PROVINCES", "province", "provinces"))),
				("PLACE", Province(r, months[last, CWikiRecord.C(months, "province")])))
			: w.Runs("WIKI_THEATRE_HELD", "Its theatre held $N$, around $PLACE$, at the last count, in $MONTH$", ("N", Plain(w.Counted(Provinces(last), "WIKI_N_PROVINCES", "province", "provinces"))),
				("PLACE", Province(r, months[last, CWikiRecord.C(months, "province")])), ("MONTH", Plain(CWikiWords.MonthYear(w, months.Hours[last]))));
		runs.AddRange(Plain(Provinces(largest) > Provinces(last)
			? w.Text("WIKI_THEATRE_LARGEST", "; at its largest, in $MONTH$, $N$. ", ("MONTH", CWikiWords.MonthYear(w, months.Hours[largest])), ("N", CWikiWords.Figure(Provinces(largest))))
			: ". "));
		CPlaythroughTable fronts = r.T("front_month");
		int country = months[last, CWikiRecord.C(months, "country")], theatre = months[last, CWikiRecord.C(months, "theatre")];
		(int first, int end) = fronts.Between(months.Hours[last], months.Hours[last] + 1);
		var enemies = new List<string>();
		for (int row = first; row < end; row++)
		{
			// A front facing an enemy: one along a neighbour at peace faces nobody.
			if (fronts[row, CWikiRecord.C(fronts, "country")] == country && fronts[row, CWikiRecord.C(fronts, "theatre")] == theatre
				&& fronts[row, CWikiRecord.C(fronts, "hot")] != 0
				&& r.Text(fronts[row, CWikiRecord.C(fronts, "enemy")]) is { Length: > 0 } enemy && !enemies.Contains(enemy))
			{
				enemies.Add(enemy);
			}
		}
		if (enemies.Count > 0)
		{
			runs.AddRange(w.Runs(now ? "WIKI_THEATRE_FRONTS_FACE" : "WIKI_THEATRE_FRONTS_FACED", now ? "Its fronts face $LIST$." : "Its fronts then faced $LIST$.",
				("LIST", List(w, enemies.Select(e => Prose(r, e))))));
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_THEATRE", "Theatre"));
		section.Text(runs);
		page.Sections.Add(section);
	}

	/// <summary>The provinces of a theatre's headquarters' theatre on the first of each month.</summary>
	public static void AddTheatreStatistics(CWikiRecord r, CWikiPage page, int id)
	{
		CPlaythroughTable months = r.T("theatre_month");
		var rows = months.Where(CWikiRecord.C(months, "headquarters"), id);
		if (rows.Count < 2)
		{
			return;
		}
		CWikiWords w = r.Words;
		var chart = new CWikiChart { Unit = w.Text("WIKI_CHART_PROVINCES", "Provinces") };
		chart.Lines.Add((w.Text("WIKI_LINE_THEATRE", "Its theatre"), 0));
		foreach (int row in rows)
		{
			chart.Points.Add(((int)(months.Hours[row] / OpenHOI3.Sim.CGameState.HoursPerDay), new long[] { months[row, CWikiRecord.C(months, "provinces")] }));
		}
		var section = new CWikiSection(w.Text("WIKI_STAT_THEATRE", "Its theatre"));
		section.Blocks.Add(new CWikiBlock { Chart = chart, Note = w.Text("WIKI_NOTE_THEATRE", "The provinces of its theatre on the first of each month.") });
		page.Statistics.Add(section);
	}

	/// <summary>
	/// A raider's raids by the convoy's country: its raids on each, the escorts and transports it sank of each - the game
	/// counts a convoy's ships and names none.
	/// </summary>
	public static void AddConvoyRaiding(CWikiRecord r, CWikiPage page, List<int> raids)
	{
		if (raids.Count == 0)
		{
			return;
		}
		CWikiWords w = r.Words;
		CPlaythroughTable table = r.T("convoy_raid");
		var byCountry = raids.GroupBy(row => r.Text(table[row, CWikiRecord.C(table, "convoy")]))
			.Select(g => (Country: g.Key, Raids: g.Count(row => !BeatenOff(r, row)), Beaten: g.Count(row => BeatenOff(r, row)),
				Escorts: g.Sum(row => (long)Escorts(r, row)), Transports: g.Sum(row => (long)Transports(r, row))))
			.OrderByDescending(x => x.Escorts + x.Transports).ThenByDescending(x => x.Raids).ThenBy(x => x.Country, StringComparer.Ordinal).ToList();
		bool beaten = byCountry.Any(x => x.Beaten > 0);
		var grid = new CWikiTable { Sortable = true, Cap = 15, Fit = true };
		grid.Columns.AddRange(new[] { (w.Text("WIKI_COL_CONVOYS_OF", "Convoys of"), false), (w.Text("WIKI_COL_RAIDS", "Raids"), true),
			(w.Text("WIKI_COL_ESCORTS_SUNK", "Escorts sunk"), true), (w.Text("WIKI_COL_TRANSPORTS_SUNK", "Transports sunk"), true) });
		if (beaten)
		{
			grid.Columns.Add((w.Text("WIKI_COL_BEATEN_OFF", "Beaten off"), true));
		}
		string Cell(long n) => n > 0 ? CWikiWords.Figure(n) : "–";
		foreach (var x in byCountry)
		{
			var cells = new List<List<CWikiRun>> { Country(r, x.Country), Plain(Cell(x.Raids)), Plain(Cell(x.Escorts)), Plain(Cell(x.Transports)) };
			var keys = new List<IComparable> { r.Country(x.Country), x.Raids, x.Escorts, x.Transports };
			if (beaten)
			{
				cells.Add(Plain(Cell(x.Beaten)));
				keys.Add(x.Beaten);
			}
			grid.Rows.Add((cells, false));
			grid.Keys.Add(keys.ToArray());
		}
		if (byCountry.Count > 1)
		{
			var total = new List<List<CWikiRun>> { Plain(w.Text("WIKI_TOTAL", "Total")), Plain(CWikiWords.Figure(byCountry.Sum(x => x.Raids))),
				Plain(CWikiWords.Figure(byCountry.Sum(x => x.Escorts))), Plain(CWikiWords.Figure(byCountry.Sum(x => x.Transports))) };
			if (beaten)
			{
				total.Add(Plain(CWikiWords.Figure(byCountry.Sum(x => x.Beaten))));
			}
			grid.Rows.Add((total, true));
			grid.Keys.Add(grid.Keys[0]);
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_CONVOY_RAIDING", "Convoy raiding"));
		section.Blocks.Add(new CWikiBlock { Table = grid, Note = w.Text("WIKI_NOTE_CONVOY_RAIDING",
			"A convoy's escorts and transports as the game counts them for each raid - it names none of them; its raids by the country whose convoys they were.") });
		page.Sections.Add(section);
	}

	/// <summary>The convoy ships a raider sank, month by month, from its first raid's month to its last.</summary>
	public static void AddConvoyStatistics(CWikiRecord r, CWikiPage page, List<int> raids, string name, long goneAt)
	{
		if (raids.Count == 0)
		{
			return;
		}
		CPlaythroughTable table = r.T("convoy_raid");
		static int MonthOf(long hour)
		{
			var d = CWikiRecord.DateOf(hour);
			return new OpenHOI3.Sim.CDate(d.Year, d.Month, 1).DayNumber;
		}
		var monthly = new SortedDictionary<int, long>();
		foreach (int row in raids)
		{
			int month = MonthOf(table.Hours[row]);
			monthly[month] = monthly.GetValueOrDefault(month) + Escorts(r, row) + Transports(r, row);
		}
		if (monthly.Count < 2)
		{
			return;
		}
		// Every month between its first raid and its last, those of none a zero.
		var first = OpenHOI3.Sim.CDate.FromDayNumber(monthly.Keys.First());
		int lastMonth = monthly.Keys.Last();
		CWikiWords w = r.Words;
		var chart = new CWikiChart { Unit = w.Text("WIKI_CHART_SHIPS", "Ships") };
		chart.Lines.Add((name, 0));
		for (var d = first; d.DayNumber <= lastMonth; d = d.Month == 12 ? new OpenHOI3.Sim.CDate(d.Year + 1, 1, 1) : new OpenHOI3.Sim.CDate(d.Year, d.Month + 1, 1))
		{
			chart.Points.Add((d.DayNumber, new[] { monthly.GetValueOrDefault(d.DayNumber) }));
		}
		var section = new CWikiSection(w.Text("WIKI_STAT_CONVOY_SHIPS_SUNK", "Convoy ships sunk"));
		section.Blocks.Add(new CWikiBlock { Chart = chart, Note = w.Text("WIKI_NOTE_CONVOY_SHIPS_SUNK", "Escorts and transports it sank of convoys, by the month of the raid.") });
		page.Statistics.Add(section);
	}

	/// <summary>
	/// The warships a fleet's ships or a wing's groups sank, a row each: the ship, its country, type, date, battle - a dash
	/// for one sunk out of a battle - and which of its own sank it (<see cref="Sinkings"/>).
	/// </summary>
	public static void AddShipsSunk(CWikiRecord r, CWikiPage page, List<int> kills)
	{
		if (kills.Count == 0)
		{
			return;
		}
		CWikiWords w = r.Words;
		CPlaythroughTable sunk = r.T("ship_sunk");
		var table = new CWikiTable { Sortable = true, Cap = 15 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_SHIP", "Ship"), false), (w.Text("WIKI_COL_COUNTRY", "Country"), false), (w.Text("WIKI_COL_TYPE", "Type"), false),
			(w.Text("WIKI_COL_DATE", "Date"), false), (w.Text("WIKI_COL_BATTLE", "Battle"), false), (w.Text("WIKI_COL_SUNK_BY", "Sunk by"), false) });
		foreach (int row in kills)
		{
			int victim = sunk[row, CWikiRecord.C(sunk, "brigade")], by = sunk[row, CWikiRecord.C(sunk, "by")];
			string tag = r.Text(sunk[row, CWikiRecord.C(sunk, "owner")]);
			string type = w.Game(r.Text(sunk[row, CWikiRecord.C(sunk, "type")]));
			int battle = sunk[row, CWikiRecord.C(sunk, "battle")];
			bool inBattle = battle != 0 && r.IsEngagement(battle);
			bool ship = r.UnitKind(r.UnitOfBrigadeAt(by, sunk.Hours[row])) == EUnitKind.Navy;
			string byName = ship ? r.ShipName(by) : r.Brigade(by).Name is { Length: > 0 } group ? group : r.ShipName(by);
			table.Rows.Add((new List<List<CWikiRun>> { Ship(r, victim), CWikiWarPage.FlagCell(r, tag), Plain(type), Plain(w.ShortDate(sunk.Hours[row])),
				inBattle ? Battle(r, battle) : Plain("–"), ship ? Ship(r, by) : Plain(byName) }, false));
			table.Keys.Add(new IComparable[] { r.ShipName(victim), r.Country(tag), type, (long)sunk.Hours[row], inBattle ? r.BattleName(battle) : "", byName });
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_SHIPS_SUNK", "Ships sunk"));
		section.Blocks.Add(new CWikiBlock { Table = table });
		page.Sections.Add(section);
	}

	/// <summary>
	/// What the other camp lost in a battle, as a wing's table gives it: men on the ground, air strength to a tenth in the
	/// air, ships sunk at sea - each where any - and a figure to sort by; a dash for nothing.
	/// </summary>
	public static (string Text, long Figure) EnemyLosses(CWikiRecord r, int battle, int camp)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable units = r.T("battle_unit"), sunk = r.T("ship_sunk");
		long men = 0, air = 0;
		int ships = 0;
		var enemies = r.CampCountries(battle, camp == 1 ? 2 : 1);
		foreach (int engagement in r.EngagementsOf(battle))
		{
			foreach (int row in units.Where(CWikiRecord.C(units, "battle"), engagement))
			{
				if (r.Camp(engagement, units[row, CWikiRecord.C(units, "side")]) == camp)
				{
					continue;
				}
				long lost = units[row, CWikiRecord.C(units, "strength_lost")];
				switch (r.UnitKind(units[row, CWikiRecord.C(units, "unit")]))
				{
					case EUnitKind.Air:
						air += lost;
						break;
					case EUnitKind.Navy:
						break;
					default:
						men += CWikiRecord.Men(lost);
						break;
				}
			}
			ships += sunk.Where(CWikiRecord.C(sunk, "battle"), engagement).Count(row => enemies.Contains(r.Text(sunk[row, CWikiRecord.C(sunk, "owner")])));
		}
		long tenths = air / 100;
		var parts = new List<string>();
		if (men > 0)
		{
			parts.Add(w.Counted(men, "WIKI_N_MEN", "man", "men"));
		}
		if (tenths > 0)
		{
			parts.Add(w.Text("WIKI_AIR_STRENGTH_CELL", "$N$ air strength", ("N", $"{CWikiWords.Figure(tenths / 10)}.{tenths % 10}")));
		}
		if (ships > 0)
		{
			parts.Add(w.Counted(ships, "WIKI_N_SHIPS", "ship", "ships"));
		}
		return (parts.Count == 0 ? "–" : string.Join(", ", parts), men + tenths + ships * 1000);
	}

	// ---- Fire beyond land, missions, bombing, passengers, readiness (2026-12-03; wiki.md, section 4) ----------------

	/// <summary>What a unit's fire hit in a fight of another kind than land: aircraft, troops or ships.</summary>
	private enum EDealtOn
	{
		Aircraft,
		Troops,
		Ships,

		/// <summary>Nothing the record says: a raid on a province's ground in which the other side lost nothing.</summary>
		Unknown,
	}

	/// <summary>
	/// What a fight of another kind than land was for the unit, by the kind of battle, its side and what its fire hit there
	/// (<see cref="HitIn"/>): an air battle; a naval battle; a bombing's attack on troops, on ships at sea, on ships in port
	/// or on aircraft at their base - a raid on a province's ground takes the fleets in its port where the mission goes for
	/// ships (<c>CBombing.Start</c>) - and the guns below firing at the bombers. Null for a land battle.
	/// </summary>
	private static string? FightOf(CWikiWords w, ECombatKind kind, int side, EDealtOn on) => (kind, side, on) switch
	{
		(ECombatKind.Land, _, _) => null,
		(ECombatKind.Air, _, _) => w.Text("WIKI_FIGHT_AIR", "Air battles"),
		(ECombatKind.Naval, _, _) => w.Text("WIKI_FIGHT_NAVAL", "Naval battles"),
		(_, 2, _) => w.Text("WIKI_FIGHT_AIR_DEFENCE", "Air defence"),
		(_, _, EDealtOn.Troops) => w.Text("WIKI_FIGHT_GROUND_ATTACK", "Attacks on troops"),
		(ECombatKind.GroundBombing, _, EDealtOn.Ships) => w.Text("WIKI_FIGHT_PORT_STRIKE", "Attacks on ships in port"),
		(_, _, EDealtOn.Ships) => w.Text("WIKI_FIGHT_NAVAL_STRIKE", "Attacks on ships"),
		(_, _, EDealtOn.Aircraft) => w.Text("WIKI_FIGHT_GROUND_BOMBING", "Attacks on aircraft on the ground"),
		_ => w.Text("WIKI_FIGHT_GROUND_RAID", "Raids on the ground"),
	};

	/// <summary>
	/// What fire usually hits in a fight where the other side's losses do not say, by its kind and side; a raid on a
	/// province's ground none - its mission may go for ships in port or aircraft at their base.
	/// </summary>
	private static EDealtOn Usual(ECombatKind kind, int side) => (kind, side) switch
	{
		(ECombatKind.Naval, _) => EDealtOn.Ships,
		(ECombatKind.LandBombing, 1) => EDealtOn.Troops,
		(ECombatKind.NavalBombing, 1) => EDealtOn.Ships,
		(ECombatKind.GroundBombing, 1) => EDealtOn.Unknown,
		_ => EDealtOn.Aircraft,
	};

	/// <summary>What a unit of a kind is when hit: a fleet ships, an air unit aircraft, anything else troops.</summary>
	private static EDealtOn Hit(EUnitKind kind) => kind switch
	{
		EUnitKind.Navy => EDealtOn.Ships,
		EUnitKind.Air => EDealtOn.Aircraft,
		_ => EDealtOn.Troops,
	};

	/// <summary>
	/// What the fire of one side of an engagement hit, by kind and in thousandths of strength: what the other side's units
	/// took in it (<c>battle_unit.strength_taken</c>, the record's own beyond land), by each unit's kind - only the side's
	/// fire takes strength off the other side, so its fire's share of each kind is the other side's loss of it. Empty where
	/// the other side took nothing the record kept.
	/// </summary>
	private static Dictionary<EDealtOn, long> HitIn(CWikiRecord r, int engagement, int side)
	{
		CPlaythroughTable units = r.T("battle_unit");
		var hit = new Dictionary<EDealtOn, long>();
		foreach (int row in units.Where(CWikiRecord.C(units, "battle"), engagement))
		{
			long taken = units[row, CWikiRecord.C(units, "strength_taken")];
			if (units[row, CWikiRecord.C(units, "side")] != side && taken > 0)
			{
				EDealtOn on = Hit(r.UnitKind(units[row, CWikiRecord.C(units, "unit")]));
				hit[on] = hit.GetValueOrDefault(on) + taken;
			}
		}
		return hit;
	}

	/// <summary>
	/// Strength dealt as the page shows it - men for troops, a hundred a point; tenths of a point for aircraft and ships - or
	/// null where that comes to nothing (under a man, under a tenth): such a figure is left out, not said as nought.
	/// </summary>
	private static string? DealtText(CWikiWords w, EDealtOn on, long strength) => on switch
	{
		EDealtOn.Troops => CWikiRecord.Men(strength) > 0 ? w.Counted(CWikiRecord.Men(strength), "WIKI_N_MEN", "man", "men") : null,
		EDealtOn.Unknown => null,
		_ when strength < 100 => null,
		EDealtOn.Aircraft => w.Text("WIKI_N_AIR_STRENGTH", "$N$ air strength", ("N", Tenths(strength))),
		_ => w.Text("WIKI_N_SHIP_POINTS", "$N$ points", ("N", Tenths(strength))),
	};

	/// <summary>Strength dealt as a table's cell gives it, a dash where it comes to nothing.</summary>
	private static string DealtCell(EDealtOn on, long strength) => on == EDealtOn.Troops
		? CWikiRecord.Men(strength) > 0 ? CWikiWords.Figure(CWikiRecord.Men(strength)) : "–"
		: strength >= 100 ? Tenths(strength) : "–";

	/// <summary>Thousandths of a point to a tenth of one: "212.4".</summary>
	private static string Tenths(long thousandths) => $"{CWikiWords.Figure(thousandths / 1000)}.{thousandths % 1000 / 100}";

	/// <summary>
	/// What the unit's fire took off the enemy in air battles, bombings and naval battles (<c>battle_unit</c>'s dealt, which the
	/// record keeps for those since 2026-12-03; a land battle's is its "Inflicted"): a paragraph - "It shot down 212.4 air
	/// strength in 31 air battles" - and a narrow table by fight, battles, damage dealt and its own strength lost there; the
	/// infobox's "Shot down" for aircraft. Nothing for a unit that dealt none, an older record's.
	/// </summary>
	public static void DamageDealt(CWikiRecord r, CWikiPage page, int id, EUnitKind kind)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable units = r.T("battle_unit");
		// Each fight: what its fire hit, its battles, what it dealt, and what it lost there by battle - shown a battle at a
		// time and added up, as the battles' table shows them, so that the two agree.
		var fights = new Dictionary<string, (EDealtOn On, HashSet<int> Battles, long Dealt, Dictionary<int, long> Lost, HashSet<int> ShipEngagements)>();
		var order = new List<string>();
		foreach (int row in units.Where(CWikiRecord.C(units, "unit"), id))
		{
			int engagement = units[row, CWikiRecord.C(units, "battle")];
			if (!r.IsEngagement(engagement) || r.Eng(engagement).Kind == ECombatKind.Land)
			{
				continue;
			}
			ECombatKind battleKind = r.Eng(engagement).Kind;
			int side = units[row, CWikiRecord.C(units, "side")];
			long dealt = units[row, CWikiRecord.C(units, "strength_dealt")], lost = units[row, CWikiRecord.C(units, "strength_lost")];
			// Its dealt shared by what the other side lost of each kind: a port strike's is ships, a raid on an airfield's aircraft.
			var hit = HitIn(r, engagement, side);
			long all = hit.Values.Sum();
			var shares = all > 0 ? hit.OrderByDescending(p => p.Value).ThenBy(p => p.Key).Select(p => (On: p.Key, Dealt: dealt * p.Value / all)).ToList()
				: new List<(EDealtOn On, long Dealt)> { (Usual(battleKind, side), dealt) };
			// The ships it hit in the engagement (ship_hit, from 2026-12-04) go with its share on ships.
			int shipsShare = Math.Max(0, shares.FindIndex(s => s.On == EDealtOn.Ships));
			for (int i = 0; i < shares.Count; i++)
			{
				string fight = FightOf(w, battleKind, side, shares[i].On)!;
				if (!fights.TryGetValue(fight, out var was))
				{
					was = (shares[i].On, new HashSet<int>(), 0, new Dictionary<int, long>(), new HashSet<int>());
					order.Add(fight);
				}
				if (i == shipsShare)
				{
					was.ShipEngagements.Add(engagement);
				}
				int battle = r.BattleOf(engagement);
				was.Battles.Add(battle);
				// Its own loss goes with what it hit most.
				if (i == 0)
				{
					was.Lost[battle] = was.Lost.GetValueOrDefault(battle) + lost;
				}
				fights[fight] = (was.On, was.Battles, was.Dealt + shares[i].Dealt, was.Lost, was.ShipEngagements);
			}
		}
		if (!fights.Values.Any(f => DealtText(w, f.On, f.Dealt) is not null))
		{
			return;
		}
		var on = fights.Values.GroupBy(f => f.On).ToDictionary(g => g.Key, g => (Dealt: g.Sum(f => f.Dealt), Battles: g.SelectMany(f => f.Battles).Distinct().Count()));
		var said = new List<string>();
		if (on.TryGetValue(EDealtOn.Aircraft, out var air) && DealtText(w, EDealtOn.Aircraft, air.Dealt) is { } shotDown)
		{
			said.Add(w.Text("WIKI_DEALT_AIRCRAFT", "shot down $N$ in $B$", ("N", shotDown), ("B", w.Counted(air.Battles, "WIKI_N_FIGHTS", "fight", "fights"))));
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_SHOT_DOWN", "Shot down"), Value = Plain(shotDown) });
		}
		if (on.TryGetValue(EDealtOn.Troops, out var troops) && DealtText(w, EDealtOn.Troops, troops.Dealt) is { } men)
		{
			said.Add(w.Text("WIKI_DEALT_TROOPS", "cost the enemy's troops $N$ in $B$", ("N", men), ("B", w.Counted(troops.Battles, "WIKI_N_ATTACKS", "attack", "attacks"))));
		}
		// Ships are told as ships hit, a ship's strength being a pool of its type's that no count of points turns into ships;
		// an older record, which kept no ships hit, tells none here - its sinkings are the lead's - its points the table's.
		long shipsHitAll = ShipsHit(r, id);
		if (shipsHitAll > 0)
		{
			said.Add(w.Text("WIKI_DEALT_SHIPS_HIT", "hit $N$ in $B$", ("N", w.Counted(shipsHitAll, "WIKI_N_SHIPS", "ship", "ships")),
				("B", w.Counted(on.TryGetValue(EDealtOn.Ships, out var ships) ? ships.Battles : 0, "WIKI_N_FIGHTS", "fight", "fights"))));
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_DAMAGE_DEALT", "Damage dealt"));
		if (said.Count > 0)
		{
			string list = string.Join(", ", said.Take(said.Count - 1)) + (said.Count > 1 ? w.Text("WIKI_LIST_AND", " and ") : "") + said[^1];
			section.Text(Plain(w.Text("WIKI_DEALT_LEAD", "Its fire $LIST$.", ("LIST", list))));
		}
		// Its own losses as the battles' table shows them, a battle at a time: men for an army's unit, tenths of a point for a
		// wing, whole points for a fleet.
		bool wing = kind == EUnitKind.Air, fleet = kind == EUnitKind.Navy;
		long ShownLost(Dictionary<int, long> lost) => lost.Values.Sum(s => fleet ? s / 1000 : wing ? s / 100 : CWikiRecord.Men(s));
		string LostCell(long shown) => shown == 0 ? "–" : wing ? $"{CWikiWords.Figure(shown / 10)}.{shown % 10}" : CWikiWords.Figure(shown);
		var table = new CWikiTable { Fit = true };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_FIGHT", "Fight"), false), (w.Text("WIKI_COL_BATTLES", "Battles"), true) });
		if (shipsHitAll > 0)
		{
			table.Columns.Add((w.Text("WIKI_COL_SHIPS_HIT", "Ships hit"), true));
		}
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_DAMAGE", "Damage"), true),
			(fleet || wing ? w.Text("WIKI_COL_STRENGTH_LOST", "Strength lost") : w.Text("WIKI_COL_MEN_LOST", "Men lost"), true) });
		foreach (string fight in order)
		{
			var f = fights[fight];
			var cells = new List<List<CWikiRun>> { Plain(fight), Plain(CWikiWords.Figure(f.Battles.Count)) };
			if (shipsHitAll > 0)
			{
				// The different ships it hit in the fight's engagements, each once.
				long ships = f.ShipEngagements.Count > 0 ? ShipsHit(r, id, f.ShipEngagements) : 0;
				cells.Add(Plain(ships > 0 ? CWikiWords.Figure(ships) : "–"));
			}
			cells.Add(Plain(DealtCell(f.On, f.Dealt)));
			cells.Add(Plain(LostCell(ShownLost(f.Lost))));
			table.Rows.Add((cells, false));
		}
		section.Blocks.Add(new CWikiBlock { Table = table, Note = w.Text("WIKI_NOTE_DAMAGE",
			"Damage: what the enemy lost to its fire, as the record shares out each hour's losses by the shots that caused them - men against troops, a hundred to a point of strength; points of the strength of the aircraft and ships it hit, which their types hold in pools of their own and no count of ships.") });
		page.Sections.Add(section);
	}

	/// <summary>An order's name, as the missions' table gives it: "Air superiority", "Convoy raiding".</summary>
	public static string OrderName(CWikiWords w, EUnitOrder order) => w.Text("WIKI_ORDER_" + order.ToString().ToUpperInvariant(), order switch
	{
		EUnitOrder.Move => "Moving",
		EUnitOrder.Rebase or EUnitOrder.RebaseAir or EUnitOrder.RebaseCarrier => "Changing base",
		EUnitOrder.Reserve => "Reserve",
		EUnitOrder.Patrol => "Patrol",
		EUnitOrder.Intercept or EUnitOrder.AirIntercept => "Interception",
		EUnitOrder.Sortie => "Sortie",
		EUnitOrder.ConvoyEscort => "Convoy escort",
		EUnitOrder.ConvoyRaid or EUnitOrder.AirConvoyRaid => "Convoy raiding",
		EUnitOrder.Transport => "Transport",
		EUnitOrder.Invasion => "Invasion",
		EUnitOrder.AirSuperiority => "Air superiority",
		EUnitOrder.GroundAttack => "Ground attack",
		EUnitOrder.Interdiction => "Interdiction",
		EUnitOrder.NavalStrike => "Naval strike",
		EUnitOrder.StrategicBombing => "Strategic bombing",
		EUnitOrder.LogisticalStrike => "Logistical strike",
		EUnitOrder.RunwayCratering => "Runway cratering",
		EUnitOrder.InstallationStrike => "Installation strike",
		EUnitOrder.PortStrike => "Port strike",
		EUnitOrder.CarrierProtection => "Carrier cover",
		EUnitOrder.Paradrop => "Paradrop",
		EUnitOrder.AirSupply => "Air supply",
		EUnitOrder.JoinFleet or EUnitOrder.JoinAir => "Joining another unit",
		EUnitOrder.Nuke => "Nuclear strike",
		EUnitOrder.AirReserve => "Air reserve",
		_ => order.ToString(),
	});

	/// <summary>Whether an order is only a way somewhere - a move, a change of base, a join - and no mission.</summary>
	private static bool IsPassage(EUnitOrder order) => order is EUnitOrder.Move or EUnitOrder.Rebase or EUnitOrder.RebaseAir
		or EUnitOrder.RebaseCarrier or EUnitOrder.JoinFleet or EUnitOrder.JoinAir;

	/// <summary>
	/// An air unit's or a fleet's orders (<c>unit_mission</c>, from 2026-12-03): "It flew 41 missions, most often air
	/// superiority (18) and ground attack (12)." and every order as a row - the mission, where, from, to and its days, the
	/// latest first - a move or change of base among them but not counted as a mission.
	/// </summary>
	public static void Missions(CWikiRecord r, CWikiPage page, int id, long goneAt)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable missions = r.T("unit_mission");
		var rows = missions.Where(CWikiRecord.C(missions, "unit"), id);
		var stays = new List<(EUnitOrder Order, int Province, long From, long To)>();
		for (int i = 0; i < rows.Count; i++)
		{
			var order = (EUnitOrder)missions[rows[i], CWikiRecord.C(missions, "order")];
			if (order == EUnitOrder.None)
			{
				continue;
			}
			long to = i + 1 < rows.Count ? missions.Hours[rows[i + 1]] : goneAt;
			long from = missions.Hours[rows[i]];
			int province = missions[rows[i], CWikiRecord.C(missions, "province")];
			// The same order given again within a day of its end - the AI renews an interception every few days - is one stay.
			if (stays.Count > 0 && stays[^1] is var last && last.Order == order && last.Province == province && last.To >= 0
				&& from - last.To < OpenHOI3.Sim.CGameState.HoursPerDay)
			{
				stays[^1] = (order, province, last.From, to);
				continue;
			}
			stays.Add((order, province, from, to));
		}
		if (stays.Count == 0)
		{
			return;
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_MISSIONS", "Missions"));
		var counted = stays.Where(s => !IsPassage(s.Order)).GroupBy(s => OrderName(w, s.Order)).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).ToList();
		if (counted.Count > 0)
		{
			var most = counted.Take(3).Select(g => w.Text("WIKI_MISSION_TIMES", "$NAME$ ($N$)", ("NAME", g.Key.ToLowerInvariant()), ("N", CWikiWords.Figure(g.Count())))).ToList();
			string list = string.Join(", ", most.Take(most.Count - 1)) + (most.Count > 1 ? w.Text("WIKI_LIST_AND", " and ") : "") + most[^1];
			int all = counted.Sum(g => g.Count());
			string named = counted[0].Key.ToLowerInvariant();
			section.Text(Plain(all == 1 ? w.Text("WIKI_MISSIONS_ONE", "It was sent on one mission, $NAME$.", ("NAME", named))
				: counted.Count == 1
				? w.Text("WIKI_MISSIONS_ONE_KIND", "It was sent on $N$, all of them $NAME$.", ("N", w.Counted(all, "WIKI_N_MISSIONS", "mission", "missions")), ("NAME", named))
				: w.Text("WIKI_MISSIONS_LEAD", "It was sent on $N$, most often $LIST$.", ("N", w.Counted(all, "WIKI_N_MISSIONS", "mission", "missions")), ("LIST", list))));
		}
		var table = new CWikiTable { Sortable = true, Cap = 15 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_MISSION", "Mission"), false), (w.Text("WIKI_COL_WHERE", "Where"), false),
			(w.Text("WIKI_COL_FROM", "From"), false), (w.Text("WIKI_COL_TO", "To"), false), (w.Text("WIKI_COL_DAYS", "Days"), true) });
		long now = r.State.TotalHours;
		foreach (var stay in stays.OrderByDescending(s => s.From))
		{
			string name = OrderName(w, stay.Order);
			long days = ((stay.To >= 0 ? stay.To : now) - stay.From + OpenHOI3.Sim.CGameState.HoursPerDay - 1) / OpenHOI3.Sim.CGameState.HoursPerDay;
			// "At the start" only for an order the record found as it began: one given in its first hours has its day.
			table.Rows.Add((new List<List<CWikiRun>> { Plain(name), stay.Province > 0 ? Province(r, stay.Province) : Plain("–"),
				Plain(stay.From <= r.Began ? Begun(r, stay.From) : w.ShortDate(stay.From)),
				Plain(stay.To >= 0 ? w.ShortDate(stay.To) : w.Text("WIKI_PRESENT", "present")), Plain(CWikiWords.Figure(days)) }, false));
			table.Keys.Add(new IComparable[] { name, stay.Province > 0 ? r.Province(stay.Province) : "", stay.From, stay.To < 0 ? long.MaxValue : stay.To, days });
		}
		section.Blocks.Add(new CWikiBlock { Table = table });
		page.Sections.Add(section);
	}

	/// <summary>What a bombing took, as the page names it: a building's name, or goods lying in a province or made there.</summary>
	private static string TargetName(CWikiWords w, EBombingDamage kind, string target)
	{
		// The localisation's name - a building's by its key, goods by theirs or the key in capitals - else the key as it is,
		// so that a name the localisation lacks shows as the bug it is.
		string name = w.Has(target) ? w.Game(target) : w.Has(target.ToUpperInvariant()) ? w.Game(target.ToUpperInvariant()) : target;
		return kind switch
		{
			EBombingDamage.Stockpile => w.Text("WIKI_BOMBED_STOCKPILE", "$NAME$ stockpiled", ("NAME", name)),
			EBombingDamage.Production => w.Text("WIKI_BOMBED_PRODUCTION", "$NAME$ production", ("NAME", name)),
			_ => name,
		};
	}

	/// <summary>
	/// What an air unit's bombs took off provinces (<c>bombing</c>, from 2026-12-03): "Its bombs struck 14 provinces in 23
	/// raids." with what they took by target - a building's levels to a tenth, goods in whole units - and the provinces
	/// struck, each with its raids, first and last.
	/// </summary>
	public static void Bombing(CWikiRecord r, CWikiPage page, int id)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable bombing = r.T("bombing");
		var rows = bombing.Where(CWikiRecord.C(bombing, "unit"), id);
		if (rows.Count == 0)
		{
			return;
		}
		var byTarget = rows.GroupBy(row => ((EBombingDamage)bombing[row, CWikiRecord.C(bombing, "kind")], r.Text(bombing[row, CWikiRecord.C(bombing, "target")])))
			.Select(g => (Kind: g.Key.Item1, Target: g.Key.Item2, Damage: g.Sum(row => (long)bombing[row, CWikiRecord.C(bombing, "damage")])))
			.OrderBy(t => t.Kind).ThenByDescending(t => t.Damage).ToList();
		// A raid is a battle as the Wiki counts them (CWikiRecord.BattleOf), not each of the bombing's engagements - as the lead's
		// "bombing raids" and the damage dealt count them.
		int Raid(int row) => bombing[row, CWikiRecord.C(bombing, "battle")] is int engagement && r.IsEngagement(engagement) ? r.BattleOf(engagement) : -engagement;
		var byProvince = rows.GroupBy(row => bombing[row, CWikiRecord.C(bombing, "province")])
			.Select(g => (Province: g.Key, Raids: g.Select(Raid).Distinct().Count(),
				First: g.Min(row => (long)bombing.Hours[row]), Last: g.Max(row => (long)bombing.Hours[row]))).ToList();
		int raids = rows.Select(Raid).Distinct().Count();
		// What comes to nothing as shown - under a tenth of a level, under a whole unit of goods - is left out.
		byTarget = byTarget.Where(t => t.Kind == EBombingDamage.Building ? t.Damage >= 100 : t.Damage >= 1000).ToList();
		var section = new CWikiSection(w.Text("WIKI_SECTION_BOMBING", "Strategic bombing"));
		section.Text(Plain(w.Text("WIKI_BOMBING_LEAD", "Its bombs struck $P$ in $N$.", ("P", w.Counted(byProvince.Count, "WIKI_N_PROVINCES", "province", "provinces")),
			("N", w.Counted(raids, "WIKI_N_RAIDS", "raid", "raids")))));
		var targets = new CWikiTable { Fit = true };
		targets.Columns.AddRange(new[] { (w.Text("WIKI_COL_TARGET", "Target"), false), (w.Text("WIKI_COL_DESTROYED", "Destroyed"), true) });
		foreach (var t in byTarget)
		{
			string amount = t.Kind == EBombingDamage.Building
				? w.Text("WIKI_N_LEVELS", "$N$ levels", ("N", Tenths(t.Damage)))
				: CWikiWords.Figure(t.Damage / 1000);
			targets.Rows.Add((new List<List<CWikiRun>> { Plain(CWikiWords.Capital(TargetName(w, t.Kind, t.Target))), Plain(amount) }, false));
		}
		if (targets.Rows.Count > 0)
		{
			section.Blocks.Add(new CWikiBlock { Table = targets, Note = w.Text("WIKI_NOTE_BOMBED", "A building's levels to a tenth; goods in whole units.") });
		}
		var provinces = new CWikiTable { Sortable = true, Cap = 15 };
		provinces.Columns.AddRange(new[] { (w.Text("WIKI_COL_PROVINCE", "Province"), false), (w.Text("WIKI_COL_RAIDS", "Raids"), true),
			(w.Text("WIKI_COL_FIRST", "First"), false), (w.Text("WIKI_COL_LAST", "Last"), false) });
		foreach (var p in byProvince.OrderByDescending(p => p.Raids).ThenBy(p => p.First))
		{
			provinces.Rows.Add((new List<List<CWikiRun>> { Province(r, p.Province), Plain(CWikiWords.Figure(p.Raids)), Plain(w.ShortDate(p.First)), Plain(w.ShortDate(p.Last)) }, false));
			provinces.Keys.Add(new IComparable[] { r.Province(p.Province), p.Raids, p.First, p.Last });
		}
		section.Blocks.Add(new CWikiBlock { Subheading = w.Text("WIKI_SUB_PROVINCES_BOMBED", "Provinces bombed") });
		section.Blocks.Add(new CWikiBlock { Table = provinces });
		page.Sections.Add(section);
	}

	/// <summary>
	/// Land units carried by sea and air (<c>unit_carried</c>, from 2026-12-03): for a land unit each passage - by whom, when
	/// it boarded and got off, where it came ashore and whether that was a landing on an enemy's ground; for a fleet or an
	/// air unit each unit it carried the same. "It was carried three times, landing on an enemy's shore once, at Bergen on
	/// 9 April 1940." A passage begun before the record has no boarding.
	/// </summary>
	public static void Carried(CWikiRecord r, CWikiPage page, int id, EUnitKind kind)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable carried = r.T("unit_carried");
		bool carrier = kind is EUnitKind.Navy or EUnitKind.Air;
		var rows = carried.Where(CWikiRecord.C(carried, carrier ? "carrier" : "unit"), id);
		if (rows.Count == 0)
		{
			return;
		}
		var passages = Passages(r, rows.Select(row => carried[row, CWikiRecord.C(carried, "unit")]).Distinct())
			.Where(p => carrier ? p.Carrier == id : p.Unit == id).ToList();
		if (passages.Count == 0)
		{
			return;
		}
		var landings = passages.Where(p => p.Landing).OrderBy(p => p.Off).ToList();
		var section = new CWikiSection(carrier ? w.Text("WIKI_SECTION_PASSENGERS", "Units carried") : w.Text("WIKI_SECTION_CARRIED", "Carried by sea and air"));
		string times = carrier
			? w.Text("WIKI_CARRIED_UNITS", "It carried $N$ on $M$", ("N", w.Counted(passages.Select(p => p.Unit).Distinct().Count(), "WIKI_N_UNITS", "unit", "units")),
				("M", w.Counted(passages.Count, "WIKI_N_PASSAGES", "passage", "passages")))
			// A passage handed on to another carrier goes on as one.
			: w.Text("WIKI_CARRIED_TIMES", "It was carried $N$", ("N", w.Times(passages.Count(p => p.End != EPassageEnd.Moved))));
		var lead = Plain(times);
		if (landings.Count == 1)
		{
			lead.AddRange(w.Runs("WIKI_CARRIED_LANDING", ", landing on an enemy's ground once, at $PLACE$ on $DATE$", ("PLACE", Province(r, landings[0].Ashore)), ("DATE", Plain(w.Date(landings[0].Off)))));
		}
		else if (landings.Count > 1)
		{
			lead.AddRange(w.Runs("WIKI_CARRIED_LANDINGS", ", landing on an enemy's ground $N$, first at $PLACE$ on $DATE$", ("N", Plain(w.Times(landings.Count))),
				("PLACE", Province(r, landings[0].Ashore)), ("DATE", Plain(w.Date(landings[0].Off)))));
		}
		lead.Add(CWikiRun.Plain("."));
		section.Text(lead);
		var table = new CWikiTable { Sortable = true, Cap = 15 };
		table.Columns.AddRange(new[] { (carrier ? w.Text("WIKI_COL_UNIT", "Unit") : w.Text("WIKI_COL_CARRIED_BY", "Carried by"), false),
			(w.Text("WIKI_COL_BOARDED", "Boarded"), false), (w.Text("WIKI_COL_GOT_OFF", "Got off"), false), (w.Text("WIKI_COL_ASHORE_AT", "At"), false),
			(w.Text("WIKI_COL_LANDING", "Landing"), false) });
		// The latest first; a passage handed on, or ended untold, ends in the hour the next is told, and comes after it.
		foreach (var p in passages.OrderByDescending(p => p.Off < 0 ? long.MaxValue : p.Off).ThenBy(p => p.End is EPassageEnd.Moved or EPassageEnd.Untold ? 1 : 0))
		{
			int other = carrier ? p.Unit : p.Carrier;
			string boarded = p.Boarded >= 0 ? w.ShortDate(p.Boarded) : "–";
			string off = p.Off < 0 ? w.Text("WIKI_ABOARD", "aboard")
				: p.End == EPassageEnd.Lost ? w.Text("WIKI_PASSAGE_LOST", "Lost aboard $DATE$", ("DATE", w.ShortDate(p.Off)))
				: p.End == EPassageEnd.Moved ? w.Text("WIKI_PASSAGE_MOVED", "To another carrier $DATE$", ("DATE", w.ShortDate(p.Off)))
				: p.End == EPassageEnd.Untold ? w.Text("WIKI_PASSAGE_UNTOLD", "By $DATE$, not told", ("DATE", w.ShortDate(p.Off)))
				: w.ShortDate(p.Off);
			string landing = p.Landing ? w.Text("WIKI_YES", "Yes") : "–";
			table.Rows.Add((new List<List<CWikiRun>> { Unit(r, other), Plain(boarded), Plain(off), p.Ashore > 0 ? Province(r, p.Ashore) : Plain("–"), Plain(landing) }, false));
			table.Keys.Add(new IComparable[] { r.UnitName(other), p.Boarded, p.Off < 0 ? long.MaxValue : p.Off, p.Ashore > 0 ? r.Province(p.Ashore) : "", landing });
		}
		section.Blocks.Add(new CWikiBlock { Table = table });
		page.Sections.Add(section);
	}

	/// <summary>How a passage ended: got off, lost aboard, handed to another carrier - its own merged into another - or not yet.</summary>
	private enum EPassageEnd
	{
		Off,
		Lost,
		Moved,
		Aboard,
		Untold,
	}

	/// <summary>
	/// Each passage of the passengers given (<c>unit_carried</c>): a boarding and what ended it - getting off the same
	/// carrier; the passenger lost while aboard (<c>unit_removed</c>), sunk with its ship or its fleet; its carrier gone
	/// from the game with it still in it - a fleet merged into another takes its passengers along untold, whose getting
	/// off names the fleet they ended in, boarded as the first was left; or, the first carrier still in the game, the
	/// passenger next told with another - put off untold (a country gone into exile), ended by then, the next boarding not
	/// known. A passage begun before the record has no boarding (-1); one still going ends at -1.
	/// </summary>
	private static List<(int Unit, int Carrier, long Boarded, long Off, int Ashore, bool Landing, EPassageEnd End)> Passages(CWikiRecord r, IEnumerable<int> passengers)
	{
		CPlaythroughTable carried = r.T("unit_carried"), removed = r.T("unit_removed");
		long Removed(int unit) => removed.Where(CWikiRecord.C(removed, "unit"), unit) is { Count: > 0 } gone ? removed.Hours[gone[0]] : -1;
		var passages = new List<(int, int, long, long, int, bool, EPassageEnd)>();
		foreach (int unit in passengers)
		{
			(int Carrier, long Boarded)? open = null;
			foreach (int row in carried.Where(CWikiRecord.C(carried, "unit"), unit))
			{
				int by = carried[row, CWikiRecord.C(carried, "carrier")];
				long hour = carried.Hours[row];
				bool boarding = carried[row, CWikiRecord.C(carried, "boarded")] == 1;
				long boarded = -1;
				if (open is { } was)
				{
					if (!boarding && was.Carrier == by)
					{
						boarded = was.Boarded;
					}
					else if (Removed(was.Carrier) is var merged && merged >= was.Boarded && merged <= hour)
					{
						// Told with another carrier after the first left the game with it aboard: a fleet merged into
						// another takes its passengers along untold - handed over then.
						passages.Add((unit, was.Carrier, was.Boarded, merged, 0, false, EPassageEnd.Moved));
						boarded = merged;
					}
					else
					{
						// Told with another carrier while the first is still in the game: it left the first untold - put
						// off as its country went into exile, say - by then, and when it boarded the second is not known.
						passages.Add((unit, was.Carrier, was.Boarded, hour, 0, false, EPassageEnd.Untold));
					}
					open = null;
				}
				if (boarding)
				{
					open = (by, hour);
					continue;
				}
				passages.Add((unit, by, boarded, hour, carried[row, CWikiRecord.C(carried, "province")], carried[row, CWikiRecord.C(carried, "landing")] == 1, EPassageEnd.Off));
			}
			if (open is { } still)
			{
				// Still aboard as the record ends - unless it, or its carrier, left the game since it boarded.
				long lost = Removed(unit), carrierGone = Removed(still.Carrier);
				passages.Add(lost >= still.Boarded && (carrierGone < still.Boarded || lost <= carrierGone)
					? (unit, still.Carrier, still.Boarded, lost, 0, false, EPassageEnd.Lost)
					: carrierGone >= still.Boarded ? (unit, still.Carrier, still.Boarded, carrierGone, 0, false, EPassageEnd.Moved)
					: (unit, still.Carrier, still.Boarded, -1L, 0, false, EPassageEnd.Aboard));
			}
		}
		return passages;
	}

	/// <summary>
	/// A unit's organisation and experience on the first of each month (<c>unit_month</c>'s last two columns, from
	/// 2026-12-03), in points, as a chart in its statistics; months an older record kept without them, nought in both, left out.
	/// </summary>
	public static void Readiness(CWikiRecord r, CWikiPage page, int id)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable months = r.T("unit_month");
		var rows = months.Where(CWikiRecord.C(months, "unit"), id)
			.Where(row => months[row, CWikiRecord.C(months, "organisation")] != 0 || months[row, CWikiRecord.C(months, "experience")] != 0).ToList();
		if (rows.Count < 2)
		{
			return;
		}
		var chart = new CWikiChart { Unit = w.Text("WIKI_CHART_POINTS", "Points") };
		chart.Lines.Add((w.Text("WIKI_LINE_ORGANISATION", "Organisation"), 0));
		chart.Lines.Add((w.Text("WIKI_LINE_EXPERIENCE", "Experience"), 1));
		foreach (int row in rows)
		{
			chart.Points.Add(((int)(months.Hours[row] / OpenHOI3.Sim.CGameState.HoursPerDay),
				new[] { (long)months[row, CWikiRecord.C(months, "organisation")] / 1000, (long)months[row, CWikiRecord.C(months, "experience")] / 1000 }));
		}
		var section = new CWikiSection(w.Text("WIKI_STAT_READINESS", "Organisation and experience"));
		section.Blocks.Add(new CWikiBlock { Chart = chart, Note = w.Text("WIKI_NOTE_READINESS", "On the first of each month, its brigades' averages.") });
		page.Statistics.Add(section);
	}
}
