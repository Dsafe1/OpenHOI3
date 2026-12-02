using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A unit's page (<c>docs/mechanics/wiki.md</c>, section 4): whose and what, its history - raised or in service at the
/// start, its brigades, its commanders, its fate - and its battles as a table; in its statistics, its strength month by
/// month, its losses by battle and its brigades.
/// </summary>
public static class CWikiUnitPage
{
	public static CWikiPage? Build(CWikiRecord r, int id)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable created = r.T("unit_created"), removed = r.T("unit_removed"), leaders = r.T("unit_leader"), parents = r.T("unit_parent");
		CPlaythroughTable battles = r.T("battle_unit"), months = r.T("unit_month"), brigades = r.T("brigade_created"), owners = r.T("unit_owner");
		int c = created.Where(CWikiRecord.C(created, "unit"), id).FirstOrDefault(-1);
		if (c < 0)
		{
			return null;
		}
		int gone = removed.Where(CWikiRecord.C(removed, "unit"), id).FirstOrDefault(-1);
		string name = r.UnitName(id);
		// Its owner now, or when it was lost: the last the record told it passing to, else its first.
		int handed = owners.Where(CWikiRecord.C(owners, "unit"), id).LastOrDefault(-1);
		string owner = handed >= 0 ? r.Text(owners[handed, CWikiRecord.C(owners, "to")]) : r.Text(created[c, CWikiRecord.C(created, "owner")]);
		var kind = (EUnitKind)created[c, CWikiRecord.C(created, "kind")];
		bool atStart = r.AtStart(created.Hours[c]);
		// A division's strength is men - a headquarters' own brigade's too; a fleet's and a wing's are not.
		bool men = kind is not (EUnitKind.Navy or EUnitKind.Air);
		bool headquarters = kind is EUnitKind.Corps or EUnitKind.Army or EUnitKind.ArmyGroup or EUnitKind.Theatre;
		string kindName = KindName(w, kind);

		// Its battles: by battle, its first hour in it, its losses over the engagements, how the battle ended for its camp.
		var byBattle = new Dictionary<int, (int Camp, long First, long Lost)>();
		foreach (int row in battles.Where(CWikiRecord.C(battles, "unit"), id))
		{
			int engagement = battles[row, CWikiRecord.C(battles, "battle")];
			if (!r.IsEngagement(engagement))
			{
				continue;
			}
			int battle = r.BattleOf(engagement);
			(int Camp, long First, long Lost) was = byBattle.GetValueOrDefault(battle, (r.Camp(engagement, battles[row, CWikiRecord.C(battles, "side")]), r.Eng(engagement).Start, 0L));
			byBattle[battle] = (was.Camp, System.Math.Min(was.First, r.Eng(engagement).Start), was.Lost + battles[row, CWikiRecord.C(battles, "strength_lost")]);
		}
		var commanders = leaders.Where(CWikiRecord.C(leaders, "unit"), id).Select(row => leaders[row, CWikiRecord.C(leaders, "to")]).Where(l => l != 0).Distinct().ToList();
		int parent = parents.Where(CWikiRecord.C(parents, "unit"), id).Select(row => parents[row, CWikiRecord.C(parents, "to")]).Where(p => p != 0).LastOrDefault();
		var reason = gone < 0 ? EUnitRemoval.Unknown : (EUnitRemoval)removed[gone, CWikiRecord.C(removed, "reason")];
		int lostAt = gone < 0 ? 0 : removed[gone, CWikiRecord.C(removed, "province")];
		string fate = gone < 0 ? w.Text("WIKI_IN_SERVICE", "In service")
			: lostAt > 0 ? w.Text("WIKI_FATE", "$WHY$ at $PLACE$, $DATE$", ("WHY", Why(w, reason)), ("PLACE", r.Province(lostAt)), ("DATE", w.Date(removed.Hours[gone])))
			: w.Text("WIKI_FATE_NOWHERE", "$WHY$, $DATE$", ("WHY", Why(w, reason)), ("DATE", w.Date(removed.Hours[gone])));

		var page = new CWikiPage(new CWikiAddress(EWikiKind.Unit, id.ToString()), name)
		{
			Kind = w.Text("WIKI_KIND_UNIT", "Military unit · $KIND$", ("KIND", kindName)),
			From = Plain(w.Text("WIKI_FROM", "From the Wiki, the chronicle of this playthrough, as of $DATE$", ("DATE", w.Date(r.State.Date)))),
			InfoboxTitle = name,
			// Its counter's symbol, as the map draws it: the sprite of its first brigade's, ship's or wing's type.
			Picture = r.CounterType(id) is { Length: > 0 } counter ? "GFX_counter_" + counter : null,
			PictureSymbol = true,
			MapProvince = r.LastPlace(id),
		};
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_COUNTRY", "Country"), Value = Country(r, owner) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_TYPE", "Type"), Value = Plain(CWikiWords.Capital(kindName)) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_ACTIVE", "Active"),
			Value = Plain(atStart ? w.Text("WIKI_AT_THE_START", "In service at the start") : w.Text("WIKI_RAISED", "Raised $DATE$", ("DATE", w.Date(created.Hours[c])))) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_FATE", "Fate"), Value = Plain(fate) });
		if (parent != 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_PART_OF", "Part of"), Value = Unit(r, parent) });
		}
		if (commanders.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_COMMANDERS_SHORT", "Commanders"),
				Value = commanders.Select((l, i) => i == 0 ? Leader(r, l) : Join(Plain("\n"), Leader(r, l))).SelectMany(x => x).ToList() });
		}
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BATTLES", "Battles"), Value = Plain(byBattle.Count.ToString()) });

		string adjective = r.Adjective(owner);
		page.Lead.AddRange(w.Runs(gone < 0 ? "WIKI_UNIT_LEAD" : "WIKI_UNIT_LEAD_WAS", gone < 0 ? "The $NAME$ is $A$ $ADJ$ $KIND$. " : "The $NAME$ was $A$ $ADJ$ $KIND$. ",
			("NAME", Bold(name)), ("A", Plain(w.A(adjective))), ("ADJ", Plain(adjective)), ("KIND", Plain(kindName))));
		// Its losses by cause, the record's month rows: in battle, to attrition, to air attack...
		long madeAt = created.Hours[c], until = gone >= 0 ? removed.Hours[gone] : r.State.TotalHours;
		CPlaythroughTable lossRows = r.T("losses");
		var byCause = lossRows.Where(CWikiRecord.C(lossRows, "unit"), id)
			.GroupBy(row => (OpenHOI3.Sim.Units.ELossCause)lossRows[row, CWikiRecord.C(lossRows, "cause")])
			.ToDictionary(g => g.Key, g => g.Sum(row => (long)lossRows[row, CWikiRecord.C(lossRows, "strength")]));
		if (byBattle.Count > 0)
		{
			// Men only for an army's units: a fleet's and a wing's strength is not men.
			string fought = w.Counted(byBattle.Count, "WIKI_N_BATTLES", "battle", "battles");
			page.Lead.AddRange(Plain(men
				? w.Text("WIKI_UNIT_FOUGHT", "It fought in $N$, losing $M$ men in them. ", ("N", fought), ("M", CWikiWords.Figure(byBattle.Sum(p => CWikiRecord.Men(p.Value.Lost)))))
				: w.Text("WIKI_UNIT_FOUGHT_ONLY", "It fought in $N$. ", ("N", fought))));
		}
		long attrition = byCause.GetValueOrDefault(OpenHOI3.Sim.Units.ELossCause.Attrition);
		if (men && attrition > 0)
		{
			page.Lead.AddRange(Plain(w.Text("WIKI_UNIT_ATTRITION", "Attrition cost it another $N$ men. ", ("N", CWikiWords.Figure(CWikiRecord.Men(attrition))))));
		}
		page.Lead.AddRange(Plain(gone < 0 ? w.Text("WIKI_STILL_IN_SERVICE", "It is still in service.")
			: End(w, reason, lostAt > 0 ? r.Province(lostAt) : "", w.Date(removed.Hours[gone]))));

		// Its history: where it began, what it was made of, who led it.
		// What served in it: made in it, or moved into it after.
		var served = r.BrigadesOf(id);
		var types = served.Select(b => r.Brigade(b).Type).Where(t => t.Length > 0).Select(t => w.Game(t))
			.GroupBy(t => t).Select(g => kind == EUnitKind.Air
				? (g.Count() == 1 ? w.Text("WIKI_A_WING", "$A$ $TYPE$ wing", ("A", w.A(g.Key)), ("TYPE", g.Key))
					: w.Text("WIKI_N_WINGS", "$N$ $TYPE$ wings", ("N", w.Count(g.Count())), ("TYPE", g.Key)))
				: (g.Count() == 1 ? w.Text("WIKI_A_BRIGADE", "$A$ $TYPE$ brigade", ("A", w.A(g.Key)), ("TYPE", g.Key))
					: w.Text("WIKI_N_BRIGADES", "$N$ $TYPE$ brigades", ("N", w.Count(g.Count())), ("TYPE", g.Key)))).ToList();
		var history = new CWikiSection(w.Text("WIKI_SECTION_HISTORY", "History"));
		string place = r.Province(created[c, CWikiRecord.C(created, "province")]);
		string began = atStart
			? w.Text("WIKI_UNIT_AT_START", "The $NAME$ was in service when the game began, at $PLACE$", ("NAME", name), ("PLACE", place))
			: w.Text("WIKI_UNIT_RAISED", "The $NAME$ was raised on $DATE$ at $PLACE$", ("NAME", name), ("DATE", w.Date(created.Hours[c])), ("PLACE", place));
		string list = types.Count == 0 ? "" : string.Join(", ", types.Take(types.Count - 1)) + (types.Count > 1 ? w.Text("WIKI_LIST_AND", " and ") : "") + types[^1];
		// Made up of what it was made with; where brigades came later, what it held over its service.
		bool changed = served.Count > brigades.Where(CWikiRecord.C(brigades, "unit"), id).Count;
		// A fleet's ships are listed by name after: here, only how many.
		string madeOf = types.Count == 0 ? ""
			: kind == EUnitKind.Navy ? w.Text(changed ? "WIKI_FLEET_HELD" : "WIKI_FLEET_MADE", changed ? ", and over its service held $N$" : ", with $N$",
				("N", w.Counted(served.Count, "WIKI_N_SHIPS", "ship", "ships")))
			: changed ? w.Text("WIKI_HELD_OVER_SERVICE", ", and over its service held $LIST$", ("LIST", list))
			: w.Text("WIKI_MADE_UP_OF", ", made up of $LIST$", ("LIST", list));
		history.Text(Join(Plain(began + madeOf + ". "),
			commanders.Count > 0 ? Join(Plain(w.Text("WIKI_LED_BY", "It was led by ")), List(w, commanders.Select(l => Leader(r, l))), Plain(". ")) : new()));
		// A fleet's ships, each a link to its page; the units under it.
		if (kind == EUnitKind.Navy)
		{
			var ships = served;
			if (ships.Count > 0)
			{
				history.Text(Join(Plain(w.Text("WIKI_FLEET_SHIPS", "Its ships: ")), List(w, ships.Select(ship => Ship(r, ship))), Plain(".")));
			}
		}
		var under = parents.Where(CWikiRecord.C(parents, "to"), id).Select(row => parents[row, CWikiRecord.C(parents, "unit")]).Distinct().ToList();
		if (under.Count > 0)
		{
			history.Text(Join(Plain(w.Text("WIKI_UNITS_UNDER", "Units under it at some time: ")), List(w, under.Take(40).Select(u => Unit(r, u))),
				Plain(under.Count > 40 ? w.Text("WIKI_AND_N_MORE", " and $N$ more.", ("N", (under.Count - 40).ToString())) : ".")));
		}
		// Hands it passed through: given or captured.
		foreach (int row in owners.Where(CWikiRecord.C(owners, "unit"), id))
		{
			history.Text(w.Runs("WIKI_UNIT_PASSED", "On $DATE$ it passed from $FROM$ to $TO$. ", ("DATE", Plain(w.Date(owners.Hours[row]))),
				("FROM", Prose(r, r.Text(owners[row, CWikiRecord.C(owners, "from")]))), ("TO", Prose(r, r.Text(owners[row, CWikiRecord.C(owners, "to")])))));
		}
		// Its road: how often it moved, through how many provinces and countries, how far; where it first and last fought.
		var road = r.Road(id);
		if (road.Count > 1 && kind != EUnitKind.Air)
		{
			var provinces = road.Select(x => x.Province).Where(p => p > 0).Distinct().ToList();
			int countries = provinces.Select(p => r.State.Province(p).Owner?.Value).Where(t => t is not null).Distinct().Count();
			double km = r.RoadKm(road);
			var foughtAt = byBattle.OrderBy(p => p.Value.First).Select(p => r.Eng(p.Key).Province).ToList();
			history.Text(Join(Plain(w.Text(kind == EUnitKind.Navy ? "WIKI_FLEET_ROAD" : "WIKI_UNIT_ROAD",
					kind == EUnitKind.Navy ? "Over its service it sailed some $KM$ km, through $P$ sea zones and waters off $C$. "
						: "Over its service it moved $N$, through $P$ provinces in $C$, some $KM$ km in all. ",
					("N", w.Times(road.Count - 1)), ("P", provinces.Count.ToString()), ("C", w.Counted(countries, "WIKI_N_COUNTRIES", "country", "countries")),
					("KM", CWikiWords.Figure((long)Math.Round(km / 10) * 10)))),
				foughtAt.Count > 1 && foughtAt[0] != foughtAt[^1]
					? w.Runs("WIKI_UNIT_FOUGHT_FROM_TO", "It fought from $FROM$ to $TO$.", ("FROM", Province(r, foughtAt[0])), ("TO", Province(r, foughtAt[^1])))
					: new()));
		}
		page.Sections.Add(history);

		if (byBattle.Count > 0)
		{
			var table = new CWikiTable { Sortable = true };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_BATTLE", "Battle"), false), (w.Text("WIKI_COL_DATES", "Dates"), false), (w.Text("WIKI_COL_RESULT", "Result"), false),
				(men ? w.Text("WIKI_COL_MEN_LOST", "Men lost") : w.Text("WIKI_COL_STRENGTH_LOST", "Strength lost"), true) });
			foreach (var pair in byBattle.OrderBy(p => p.Value.First))
			{
				string result = Result(r, pair.Key, pair.Value.Camp);
				long lost = men ? CWikiRecord.Men(pair.Value.Lost) : pair.Value.Lost / 1000;
				table.Rows.Add((new List<List<CWikiRun>> { Battle(r, pair.Key), Plain(w.Span(r.Eng(pair.Key).Start, r.BattleEnd(pair.Key))), Plain(result),
					Plain(CWikiWords.Figure(lost)) }, false));
				table.Keys.Add(new IComparable[] { r.BattleName(pair.Key), r.Eng(pair.Key).Start, result, lost });
			}
			var section = new CWikiSection(w.Text("WIKI_SECTION_BATTLES", "Battles"));
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}
		if (byCause.Count > 0)
		{
			var causes = new CWikiTable();
			causes.Columns.AddRange(new[] { (w.Text("WIKI_COL_CAUSE", "Cause"), false), (men ? w.Text("WIKI_COL_MEN", "Men") : w.Text("WIKI_COL_STRENGTH", "Strength"), true) });
			foreach (var pair in byCause.OrderByDescending(p => p.Value))
			{
				causes.Rows.Add((new List<List<CWikiRun>> { Plain(CWikiWords.Capital(r.CausePhrase(pair.Key))),
					Plain(CWikiWords.Figure(men ? CWikiRecord.Men(pair.Value) : pair.Value / 1000)) }, false));
			}
			causes.Rows.Add((new List<List<CWikiRun>> { Plain(w.Text("WIKI_TOTAL", "Total")),
				Plain(CWikiWords.Figure(men ? byCause.Values.Sum(CWikiRecord.Men) : byCause.Values.Sum() / 1000)) }, true));
			var stat = new CWikiSection(w.Text("WIKI_STAT_LOSSES_BY_CAUSE", "Losses by cause"));
			stat.Blocks.Add(new CWikiBlock { Table = causes, Note = w.Text("WIKI_NOTE_LOSSES_BY_CAUSE", "Strength lost a month at a time, by what took it. In battle and to air attack together make the battles' losses above.") });
			page.Statistics.Add(stat);
		}

		// Its strength, month by month.
		var rows = months.Where(CWikiRecord.C(months, "unit"), id);
		if (rows.Count > 1 && !headquarters)
		{
			var chart = new CWikiChart { Unit = men ? w.Text("WIKI_CHART_MEN", "Men") : w.Text("WIKI_CHART_STRENGTH", "Strength") };
			chart.Lines.Add((name, 0));
			foreach (int row in rows)
			{
				long strength = months[row, CWikiRecord.C(months, "strength")];
				chart.Points.Add(((int)(months.Hours[row] / OpenHOI3.Sim.CGameState.HoursPerDay), new[] { men ? strength / 10 : strength / 1000 }));
			}
			var stat = new CWikiSection(w.Text("WIKI_STAT_STRENGTH", "Strength"));
			stat.Blocks.Add(new CWikiBlock { Chart = chart, Note = kind == EUnitKind.Division
				? w.Text("WIKI_NOTE_STRENGTH", "On the first of each month. A reserve division is held at half strength until mobilised.")
				: w.Text("WIKI_NOTE_STRENGTH_ONLY", "On the first of each month.") });
			page.Statistics.Add(stat);
		}
		return page;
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
			_ => ("WIKI_END_OTHER", "It left the game$AT$ on $DATE$."),
		};
		return w.Text(key, english, ("AT", at), ("DATE", date));
	}

	/// <summary>Why a unit left the game, in words.</summary>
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
		_ => w.Text("WIKI_WHY_OTHER", "Left the game"),
	};
}
