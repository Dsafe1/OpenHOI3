using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Pedia.CPediaLinks;

namespace OpenHOI3.Interface.Pedia;

/// <summary>
/// A unit's page (<c>docs/mechanics/pedia.md</c>, section 4): whose and what, its history - raised or in service at the
/// start, its brigades, its commanders, its fate - and its battles as a table; in its statistics, its strength month by
/// month, its losses by battle and its brigades.
/// </summary>
public static class CPediaUnitPage
{
	public static CPediaPage? Build(CPediaRecord r, int id)
	{
		CPediaWords w = r.Words;
		CPlaythroughTable created = r.T("unit_created"), removed = r.T("unit_removed"), leaders = r.T("unit_leader"), parents = r.T("unit_parent");
		CPlaythroughTable battles = r.T("battle_unit"), months = r.T("unit_month"), brigades = r.T("brigade_created"), owners = r.T("unit_owner");
		int c = created.Where(CPediaRecord.C(created, "unit"), id).FirstOrDefault(-1);
		if (c < 0)
		{
			return null;
		}
		int gone = removed.Where(CPediaRecord.C(removed, "unit"), id).FirstOrDefault(-1);
		string name = r.UnitName(id);
		// Its owner now, or when it was lost: the last the record told it passing to, else its first.
		int handed = owners.Where(CPediaRecord.C(owners, "unit"), id).LastOrDefault(-1);
		string owner = handed >= 0 ? r.Text(owners[handed, CPediaRecord.C(owners, "to")]) : r.Text(created[c, CPediaRecord.C(created, "owner")]);
		var kind = (EUnitKind)created[c, CPediaRecord.C(created, "kind")];
		bool atStart = r.AtStart(created.Hours[c]);
		// A division's strength is men - a headquarters' own brigade's too; a fleet's and a wing's are not.
		bool men = kind is not (EUnitKind.Navy or EUnitKind.Air);
		bool headquarters = kind is EUnitKind.Corps or EUnitKind.Army or EUnitKind.ArmyGroup or EUnitKind.Theatre;
		string kindName = KindName(w, kind);

		// Its battles: by battle, its first hour in it, its losses over the engagements, how the battle ended for its camp.
		var byBattle = new Dictionary<int, (int Camp, long First, long Lost)>();
		foreach (int row in battles.Where(CPediaRecord.C(battles, "unit"), id))
		{
			int engagement = battles[row, CPediaRecord.C(battles, "battle")];
			if (!r.IsEngagement(engagement))
			{
				continue;
			}
			int battle = r.BattleOf(engagement);
			(int Camp, long First, long Lost) was = byBattle.GetValueOrDefault(battle, (r.Camp(engagement, battles[row, CPediaRecord.C(battles, "side")]), r.Eng(engagement).Start, 0L));
			byBattle[battle] = (was.Camp, System.Math.Min(was.First, r.Eng(engagement).Start), was.Lost + battles[row, CPediaRecord.C(battles, "strength_lost")]);
		}
		var commanders = leaders.Where(CPediaRecord.C(leaders, "unit"), id).Select(row => leaders[row, CPediaRecord.C(leaders, "to")]).Where(l => l != 0).Distinct().ToList();
		int parent = parents.Where(CPediaRecord.C(parents, "unit"), id).Select(row => parents[row, CPediaRecord.C(parents, "to")]).Where(p => p != 0).LastOrDefault();
		var reason = gone < 0 ? EUnitRemoval.Unknown : (EUnitRemoval)removed[gone, CPediaRecord.C(removed, "reason")];
		int lostAt = gone < 0 ? 0 : removed[gone, CPediaRecord.C(removed, "province")];
		string fate = gone < 0 ? w.Text("OHP_IN_SERVICE", "In service")
			: lostAt > 0 ? w.Text("OHP_FATE", "$WHY$ at $PLACE$, $DATE$", ("WHY", Why(w, reason)), ("PLACE", r.Province(lostAt)), ("DATE", w.Date(removed.Hours[gone])))
			: w.Text("OHP_FATE_NOWHERE", "$WHY$, $DATE$", ("WHY", Why(w, reason)), ("DATE", w.Date(removed.Hours[gone])));

		var page = new CPediaPage(new CPediaAddress(EPediaKind.Unit, id.ToString()), name)
		{
			Kind = w.Text("OHP_KIND_UNIT", "Military unit · $KIND$", ("KIND", kindName)),
			From = Plain(w.Text("OHP_FROM", "From OpenHOI3Pedia, the chronicle of this playthrough, as of $DATE$", ("DATE", w.Date(r.State.Date)))),
			InfoboxTitle = name,
			// Its counter's symbol, as the map draws it: the sprite of its first brigade's, ship's or wing's type.
			Picture = r.CounterType(id) is { Length: > 0 } counter ? "GFX_counter_" + counter : null,
			PictureSymbol = true,
			MapProvince = r.LastPlace(id),
		};
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_COUNTRY", "Country"), Value = Country(r, owner) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_TYPE", "Type"), Value = Plain(CPediaWords.Capital(kindName)) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_ACTIVE", "Active"),
			Value = Plain(atStart ? w.Text("OHP_AT_THE_START", "In service at the start") : w.Text("OHP_RAISED", "Raised $DATE$", ("DATE", w.Date(created.Hours[c])))) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_FATE", "Fate"), Value = Plain(fate) });
		if (parent != 0)
		{
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_PART_OF", "Part of"), Value = Unit(r, parent) });
		}
		if (commanders.Count > 0)
		{
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_COMMANDERS_SHORT", "Commanders"),
				Value = commanders.Select((l, i) => i == 0 ? Leader(r, l) : Join(Plain("\n"), Leader(r, l))).SelectMany(x => x).ToList() });
		}
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_BATTLES", "Battles"), Value = Plain(byBattle.Count.ToString()) });

		string adjective = r.Adjective(owner);
		page.Lead.AddRange(w.Runs(gone < 0 ? "OHP_UNIT_LEAD" : "OHP_UNIT_LEAD_WAS", gone < 0 ? "The $NAME$ is $A$ $ADJ$ $KIND$. " : "The $NAME$ was $A$ $ADJ$ $KIND$. ",
			("NAME", Bold(name)), ("A", Plain(w.A(adjective))), ("ADJ", Plain(adjective)), ("KIND", Plain(kindName))));
		// Its losses by cause, the record's month rows: in battle, to attrition, to air attack...
		long madeAt = created.Hours[c], until = gone >= 0 ? removed.Hours[gone] : r.State.TotalHours;
		CPlaythroughTable lossRows = r.T("losses");
		var byCause = lossRows.Where(CPediaRecord.C(lossRows, "unit"), id)
			.GroupBy(row => (OpenHOI3.Sim.Units.ELossCause)lossRows[row, CPediaRecord.C(lossRows, "cause")])
			.ToDictionary(g => g.Key, g => g.Sum(row => (long)lossRows[row, CPediaRecord.C(lossRows, "strength")]));
		if (byBattle.Count > 0)
		{
			// Men only for an army's units: a fleet's and a wing's strength is not men.
			string fought = w.Counted(byBattle.Count, "OHP_N_BATTLES", "battle", "battles");
			page.Lead.AddRange(Plain(men
				? w.Text("OHP_UNIT_FOUGHT", "It fought in $N$, losing $M$ men in them. ", ("N", fought), ("M", CPediaWords.Figure(byBattle.Sum(p => CPediaRecord.Men(p.Value.Lost)))))
				: w.Text("OHP_UNIT_FOUGHT_ONLY", "It fought in $N$. ", ("N", fought))));
		}
		long attrition = byCause.GetValueOrDefault(OpenHOI3.Sim.Units.ELossCause.Attrition);
		if (men && attrition > 0)
		{
			page.Lead.AddRange(Plain(w.Text("OHP_UNIT_ATTRITION", "Attrition cost it another $N$ men. ", ("N", CPediaWords.Figure(CPediaRecord.Men(attrition))))));
		}
		page.Lead.AddRange(Plain(gone < 0 ? w.Text("OHP_STILL_IN_SERVICE", "It is still in service.")
			: End(w, reason, lostAt > 0 ? r.Province(lostAt) : "", w.Date(removed.Hours[gone]))));

		// Its history: where it began, what it was made of, who led it.
		// What served in it: made in it, or moved into it after.
		var served = r.BrigadesOf(id);
		var types = served.Select(b => r.Brigade(b).Type).Where(t => t.Length > 0).Select(t => w.Game(t))
			.GroupBy(t => t).Select(g => kind == EUnitKind.Air
				? (g.Count() == 1 ? w.Text("OHP_A_WING", "$A$ $TYPE$ wing", ("A", w.A(g.Key)), ("TYPE", g.Key))
					: w.Text("OHP_N_WINGS", "$N$ $TYPE$ wings", ("N", w.Count(g.Count())), ("TYPE", g.Key)))
				: (g.Count() == 1 ? w.Text("OHP_A_BRIGADE", "$A$ $TYPE$ brigade", ("A", w.A(g.Key)), ("TYPE", g.Key))
					: w.Text("OHP_N_BRIGADES", "$N$ $TYPE$ brigades", ("N", w.Count(g.Count())), ("TYPE", g.Key)))).ToList();
		var history = new CPediaSection(w.Text("OHP_SECTION_HISTORY", "History"));
		string place = r.Province(created[c, CPediaRecord.C(created, "province")]);
		string began = atStart
			? w.Text("OHP_UNIT_AT_START", "The $NAME$ was in service when the game began, at $PLACE$", ("NAME", name), ("PLACE", place))
			: w.Text("OHP_UNIT_RAISED", "The $NAME$ was raised on $DATE$ at $PLACE$", ("NAME", name), ("DATE", w.Date(created.Hours[c])), ("PLACE", place));
		string list = types.Count == 0 ? "" : string.Join(", ", types.Take(types.Count - 1)) + (types.Count > 1 ? w.Text("OHP_LIST_AND", " and ") : "") + types[^1];
		// Made up of what it was made with; where brigades came later, what it held over its service.
		bool changed = served.Count > brigades.Where(CPediaRecord.C(brigades, "unit"), id).Count;
		// A fleet's ships are listed by name after: here, only how many.
		string madeOf = types.Count == 0 ? ""
			: kind == EUnitKind.Navy ? w.Text(changed ? "OHP_FLEET_HELD" : "OHP_FLEET_MADE", changed ? ", and over its service held $N$" : ", with $N$",
				("N", w.Counted(served.Count, "OHP_N_SHIPS", "ship", "ships")))
			: changed ? w.Text("OHP_HELD_OVER_SERVICE", ", and over its service held $LIST$", ("LIST", list))
			: w.Text("OHP_MADE_UP_OF", ", made up of $LIST$", ("LIST", list));
		history.Text(Join(Plain(began + madeOf + ". "),
			commanders.Count > 0 ? Join(Plain(w.Text("OHP_LED_BY", "It was led by ")), List(w, commanders.Select(l => Leader(r, l))), Plain(". ")) : new()));
		// A fleet's ships, each a link to its page; the units under it.
		if (kind == EUnitKind.Navy)
		{
			var ships = served;
			if (ships.Count > 0)
			{
				history.Text(Join(Plain(w.Text("OHP_FLEET_SHIPS", "Its ships: ")), List(w, ships.Select(ship => Ship(r, ship))), Plain(".")));
			}
		}
		var under = parents.Where(CPediaRecord.C(parents, "to"), id).Select(row => parents[row, CPediaRecord.C(parents, "unit")]).Distinct().ToList();
		if (under.Count > 0)
		{
			history.Text(Join(Plain(w.Text("OHP_UNITS_UNDER", "Units under it at some time: ")), List(w, under.Take(40).Select(u => Unit(r, u))),
				Plain(under.Count > 40 ? w.Text("OHP_AND_N_MORE", " and $N$ more.", ("N", (under.Count - 40).ToString())) : ".")));
		}
		// Hands it passed through: given or captured.
		foreach (int row in owners.Where(CPediaRecord.C(owners, "unit"), id))
		{
			history.Text(w.Runs("OHP_UNIT_PASSED", "On $DATE$ it passed from $FROM$ to $TO$. ", ("DATE", Plain(w.Date(owners.Hours[row]))),
				("FROM", Prose(r, r.Text(owners[row, CPediaRecord.C(owners, "from")]))), ("TO", Prose(r, r.Text(owners[row, CPediaRecord.C(owners, "to")])))));
		}
		// Its road: how often it moved, through how many provinces and countries, how far; where it first and last fought.
		var road = r.Road(id);
		if (road.Count > 1 && kind != EUnitKind.Air)
		{
			var provinces = road.Select(x => x.Province).Where(p => p > 0).Distinct().ToList();
			int countries = provinces.Select(p => r.State.Province(p).Owner?.Value).Where(t => t is not null).Distinct().Count();
			double km = r.RoadKm(road);
			var foughtAt = byBattle.OrderBy(p => p.Value.First).Select(p => r.Eng(p.Key).Province).ToList();
			history.Text(Join(Plain(w.Text(kind == EUnitKind.Navy ? "OHP_FLEET_ROAD" : "OHP_UNIT_ROAD",
					kind == EUnitKind.Navy ? "Over its service it sailed some $KM$ km, through $P$ sea zones and waters off $C$. "
						: "Over its service it moved $N$, through $P$ provinces in $C$, some $KM$ km in all. ",
					("N", w.Times(road.Count - 1)), ("P", provinces.Count.ToString()), ("C", w.Counted(countries, "OHP_N_COUNTRIES", "country", "countries")),
					("KM", CPediaWords.Figure((long)Math.Round(km / 10) * 10)))),
				foughtAt.Count > 1 && foughtAt[0] != foughtAt[^1]
					? w.Runs("OHP_UNIT_FOUGHT_FROM_TO", "It fought from $FROM$ to $TO$.", ("FROM", Province(r, foughtAt[0])), ("TO", Province(r, foughtAt[^1])))
					: new()));
		}
		page.Sections.Add(history);

		if (byBattle.Count > 0)
		{
			var table = new CPediaTable { Sortable = true };
			table.Columns.AddRange(new[] { (w.Text("OHP_COL_BATTLE", "Battle"), false), (w.Text("OHP_COL_DATES", "Dates"), false), (w.Text("OHP_COL_RESULT", "Result"), false),
				(men ? w.Text("OHP_COL_MEN_LOST", "Men lost") : w.Text("OHP_COL_STRENGTH_LOST", "Strength lost"), true) });
			foreach (var pair in byBattle.OrderBy(p => p.Value.First))
			{
				string result = Result(r, pair.Key, pair.Value.Camp);
				long lost = men ? CPediaRecord.Men(pair.Value.Lost) : pair.Value.Lost / 1000;
				table.Rows.Add((new List<List<CPediaRun>> { Battle(r, pair.Key), Plain(w.Span(r.Eng(pair.Key).Start, r.BattleEnd(pair.Key))), Plain(result),
					Plain(CPediaWords.Figure(lost)) }, false));
				table.Keys.Add(new IComparable[] { r.BattleName(pair.Key), r.Eng(pair.Key).Start, result, lost });
			}
			var section = new CPediaSection(w.Text("OHP_SECTION_BATTLES", "Battles"));
			section.Blocks.Add(new CPediaBlock { Table = table });
			page.Sections.Add(section);
		}
		if (byCause.Count > 0)
		{
			var causes = new CPediaTable();
			causes.Columns.AddRange(new[] { (w.Text("OHP_COL_CAUSE", "Cause"), false), (men ? w.Text("OHP_COL_MEN", "Men") : w.Text("OHP_COL_STRENGTH", "Strength"), true) });
			foreach (var pair in byCause.OrderByDescending(p => p.Value))
			{
				causes.Rows.Add((new List<List<CPediaRun>> { Plain(CPediaWords.Capital(r.CausePhrase(pair.Key))),
					Plain(CPediaWords.Figure(men ? CPediaRecord.Men(pair.Value) : pair.Value / 1000)) }, false));
			}
			causes.Rows.Add((new List<List<CPediaRun>> { Plain(w.Text("OHP_TOTAL", "Total")),
				Plain(CPediaWords.Figure(men ? byCause.Values.Sum(CPediaRecord.Men) : byCause.Values.Sum() / 1000)) }, true));
			var stat = new CPediaSection(w.Text("OHP_STAT_LOSSES_BY_CAUSE", "Losses by cause"));
			stat.Blocks.Add(new CPediaBlock { Table = causes, Note = w.Text("OHP_NOTE_LOSSES_BY_CAUSE", "Strength lost a month at a time, by what took it. In battle and to air attack together make the battles' losses above.") });
			page.Statistics.Add(stat);
		}

		// Its strength, month by month.
		var rows = months.Where(CPediaRecord.C(months, "unit"), id);
		if (rows.Count > 1 && !headquarters)
		{
			var chart = new CPediaChart { Unit = men ? w.Text("OHP_CHART_MEN", "Men") : w.Text("OHP_CHART_STRENGTH", "Strength") };
			chart.Lines.Add((name, 0));
			foreach (int row in rows)
			{
				long strength = months[row, CPediaRecord.C(months, "strength")];
				chart.Points.Add(((int)(months.Hours[row] / OpenHOI3.Sim.CGameState.HoursPerDay), new[] { men ? strength / 10 : strength / 1000 }));
			}
			var stat = new CPediaSection(w.Text("OHP_STAT_STRENGTH", "Strength"));
			stat.Blocks.Add(new CPediaBlock { Chart = chart, Note = kind == EUnitKind.Division
				? w.Text("OHP_NOTE_STRENGTH", "On the first of each month. A reserve division is held at half strength until mobilised.")
				: w.Text("OHP_NOTE_STRENGTH_ONLY", "On the first of each month.") });
			page.Statistics.Add(stat);
		}
		return page;
	}

	/// <summary>A battle's result for one of its camps: Victory, Defeat, Inconclusive or Ongoing.</summary>
	public static string Result(CPediaRecord r, int battle, int camp)
	{
		int victor = r.Victor(battle);
		return victor == camp ? r.Words.Text("OHP_VICTORY_WORD", "Victory") : victor != 0 ? r.Words.Text("OHP_DEFEAT_WORD", "Defeat")
			: r.BattleOver(battle) ? r.Words.Text("OHP_INCONCLUSIVE", "Inconclusive") : r.Words.Text("OHP_ONGOING_CAP", "Ongoing");
	}

	/// <summary>What a unit is, in words: "division", "army group", "fleet".</summary>
	public static string KindName(CPediaWords w, EUnitKind kind) => kind switch
	{
		EUnitKind.Theatre => w.Text("OHP_UNIT_THEATRE", "theatre command"),
		EUnitKind.ArmyGroup => w.Text("OHP_UNIT_ARMYGROUP", "army group"),
		EUnitKind.Army => w.Text("OHP_UNIT_ARMY", "army"),
		EUnitKind.Corps => w.Text("OHP_UNIT_CORPS", "corps"),
		EUnitKind.Division => w.Text("OHP_UNIT_DIVISION", "division"),
		EUnitKind.Navy => w.Text("OHP_UNIT_NAVY", "fleet"),
		_ => w.Text("OHP_UNIT_AIR", "air wing"),
	};

	/// <summary>How a unit's story ends, a sentence for each way: "It was shattered at Warszawa on 3 September 1939."</summary>
	public static string End(CPediaWords w, EUnitRemoval reason, string place, string date)
	{
		string at = place.Length > 0 ? w.Text("OHP_END_AT", " at $PLACE$", ("PLACE", place)) : "";
		(string key, string english) = reason switch
		{
			EUnitRemoval.Merged => ("OHP_END_MERGED", "It was merged into another unit$AT$ on $DATE$."),
			EUnitRemoval.Disbanded => ("OHP_END_DISBANDED", "It was disbanded$AT$ on $DATE$."),
			EUnitRemoval.NoRetreat => ("OHP_END_NO_RETREAT", "It was destroyed$AT$ on $DATE$, with no way to retreat."),
			EUnitRemoval.Shattered => ("OHP_END_SHATTERED", "It was shattered$AT$ on $DATE$."),
			EUnitRemoval.Sunk => ("OHP_END_SUNK", "It was sunk$AT$ on $DATE$."),
			EUnitRemoval.CutOff => ("OHP_END_CUT_OFF", "It was cut off and lost$AT$ on $DATE$."),
			EUnitRemoval.Annexed => ("OHP_END_ANNEXED", "It was lost when its country was annexed, on $DATE$."),
			EUnitRemoval.Exiled => ("OHP_END_EXILED", "It was lost when its government went into exile, on $DATE$."),
			_ => ("OHP_END_OTHER", "It left the game$AT$ on $DATE$."),
		};
		return w.Text(key, english, ("AT", at), ("DATE", date));
	}

	/// <summary>Why a unit left the game, in words.</summary>
	public static string Why(CPediaWords w, EUnitRemoval reason) => reason switch
	{
		EUnitRemoval.Merged => w.Text("OHP_WHY_MERGED", "Merged"),
		EUnitRemoval.Disbanded => w.Text("OHP_WHY_DISBANDED", "Disbanded"),
		EUnitRemoval.NoRetreat => w.Text("OHP_WHY_NO_RETREAT", "Destroyed with no way to retreat"),
		EUnitRemoval.Shattered => w.Text("OHP_WHY_SHATTERED", "Shattered"),
		EUnitRemoval.Sunk => w.Text("OHP_WHY_SUNK", "Sunk"),
		EUnitRemoval.CutOff => w.Text("OHP_WHY_CUT_OFF", "Cut off and lost"),
		EUnitRemoval.Annexed => w.Text("OHP_WHY_ANNEXED", "Lost when its country was annexed"),
		EUnitRemoval.Exiled => w.Text("OHP_WHY_EXILED", "Lost when its government went into exile"),
		_ => w.Text("OHP_WHY_OTHER", "Left the game"),
	};
}
