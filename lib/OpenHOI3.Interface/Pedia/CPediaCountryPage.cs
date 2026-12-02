using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Events;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Script;
using static OpenHOI3.Interface.Pedia.CPediaLinks;

namespace OpenHOI3.Interface.Pedia;

/// <summary>
/// A country's page (<c>docs/mechanics/pedia.md</c>, section 4): who governs it and what it has, and its history as a
/// timeline a year at a time - events by their titles, each opening to its text as its window told it; decisions by
/// their titles; wars entered and left; countries annexed; alliances; laws and ministers - and in its statistics, its
/// industry, its men under arms and its manpower month by month, and its technologies a year.
/// </summary>
public static class CPediaCountryPage
{
	public static CPediaPage? Build(CPediaRecord r, string tag)
	{
		if (r.State.Country(new CCountryTag(tag)) is not { } country)
		{
			return null;
		}
		CPediaWords w = r.Words;
		int code = r.Record.Texts.Find(tag);
		CPlaythroughTable events = r.T("event"), decisions = r.T("decision"), sides = r.T("war_side"), annexed = r.T("annexed"), faction = r.T("faction");
		CPlaythroughTable laws = r.T("law"), ministers = r.T("minister"), technology = r.T("technology"), months = r.T("country_month"), unitMonths = r.T("unit_month");

		// The history: each entry its hour, its kind and its runs; an event's text to open.
		var history = new List<(long Hour, string Kind, List<CPediaRun> Runs)>();
		if (code != 0)
		{
			foreach (int row in events.Where(CPediaRecord.C(events, "country"), code))
			{
				(string title, string? body) = r.EventText(events[row, CPediaRecord.C(events, "event")], tag, events[row, CPediaRecord.C(events, "province")]);
				history.Add((events.Hours[row], w.Text("OHP_ENTRY_EVENT", "Event"), new List<CPediaRun> { new CPediaRun(title, Detail: body) }));
			}
			foreach (int row in decisions.Where(CPediaRecord.C(decisions, "country"), code))
			{
				string decision = r.Text(decisions[row, CPediaRecord.C(decisions, "decision")]);
				history.Add((decisions.Hours[row], w.Text("OHP_ENTRY_DECISION", "Decision"), Plain(w.Has(decision + "_title") ? w.Game(decision + "_title") : decision)));
			}
			foreach (int row in sides.Where(CPediaRecord.C(sides, "country"), code))
			{
				int war = sides[row, CPediaRecord.C(sides, "war")];
				bool joined = sides[row, CPediaRecord.C(sides, "joined")] == 1;
				history.Add((sides.Hours[row], w.Text("OHP_ENTRY_WAR", "War"),
					Join(Plain(joined ? w.Text("OHP_ENTERED_THE", "Entered the ") : w.Text("OHP_LEFT_THE", "Left the ")), War(r, war))));
			}
			foreach (int row in annexed.Where(CPediaRecord.C(annexed, "by"), code))
			{
				history.Add((annexed.Hours[row], w.Text("OHP_ENTRY_ANNEXATION", "Annexation"),
					Join(Plain(w.Text("OHP_ANNEXED", "Annexed ")), Country(r, r.Text(annexed[row, CPediaRecord.C(annexed, "country")])))));
			}
			foreach (int row in annexed.Where(CPediaRecord.C(annexed, "country"), code))
			{
				history.Add((annexed.Hours[row], w.Text("OHP_ENTRY_ANNEXATION", "Annexation"),
					Join(Plain(w.Text("OHP_ANNEXED_BY", "Annexed by ")), Country(r, r.Text(annexed[row, CPediaRecord.C(annexed, "by")])))));
			}
			foreach (int row in faction.Where(CPediaRecord.C(faction, "country"), code))
			{
				string to = r.Text(faction[row, CPediaRecord.C(faction, "to")]), from = r.Text(faction[row, CPediaRecord.C(faction, "from")]);
				history.Add((faction.Hours[row], w.Text("OHP_ENTRY_ALLIANCE", "Alliance"), Plain(to.Length > 0
					? w.Text("OHP_JOINED_FACTION", "Joined the $F$", ("F", w.Game(to))) : w.Text("OHP_LEFT_FACTION", "Left the $F$", ("F", w.Game(from))))));
			}
			foreach (int row in laws.Where(CPediaRecord.C(laws, "country"), code))
			{
				history.Add((laws.Hours[row], w.Text("OHP_ENTRY_LAW", "Law"), Plain(w.Text("OHP_ADOPTED_LAW", "$GROUP$: $LAW$",
					("GROUP", w.Game(r.Text(laws[row, CPediaRecord.C(laws, "group")]))), ("LAW", w.Game(r.Text(laws[row, CPediaRecord.C(laws, "law")])))))));
			}
			// A post that changed hands more than three times in a year is one line: who held it in turn, and how often.
			foreach (var postYear in ministers.Where(CPediaRecord.C(ministers, "country"), code)
				.GroupBy(row => (Post: r.Text(ministers[row, CPediaRecord.C(ministers, "post")]), CPediaRecord.DateOf(ministers.Hours[row]).Year)))
			{
				var rows = postYear.ToList();
				if (rows.Count > 3)
				{
					var who = rows.Select(row => ministers[row, CPediaRecord.C(ministers, "minister")]).Distinct().Select(id => Minister(r, tag, id)).ToList();
					history.Add((ministers.Hours[rows[0]], w.Text("OHP_ENTRY_GOVERNMENT", "Government"), w.Runs("OHP_ALTERNATED", "$WHO$ held $POST$ in turn, changing $N$ until $DATE$",
						("WHO", List(w, who)), ("POST", Plain(w.Game(postYear.Key.Post))), ("N", Plain(w.Times(rows.Count))),
						("DATE", Plain(CPediaWords.DayMonth(w, ministers.Hours[rows[^1]]))))));
					continue;
				}
				foreach (int row in rows)
				{
					int id = ministers[row, CPediaRecord.C(ministers, "minister")];
					history.Add((ministers.Hours[row], w.Text("OHP_ENTRY_GOVERNMENT", "Government"), w.Runs("OHP_BECAME", "$WHO$ became $POST$",
						("WHO", Minister(r, tag, id)), ("POST", Plain(w.Game(postYear.Key.Post))))));
				}
			}
			CPlaythroughTable overlords = r.T("overlord");
			foreach (int row in overlords.Where(CPediaRecord.C(overlords, "country"), code))
			{
				string from = r.Text(overlords[row, CPediaRecord.C(overlords, "from")]), to = r.Text(overlords[row, CPediaRecord.C(overlords, "to")]);
				history.Add((overlords.Hours[row], w.Text("OHP_ENTRY_STATUS", "Status"), to.Length > 0
					? w.Runs("OHP_BECAME_PUPPET", "Became a puppet of $C$", ("C", Prose(r, to)))
					: w.Runs("OHP_RELEASED", "Freed from $C$", ("C", Prose(r, from)))));
			}
		}

		var monthly = code == 0 ? new List<int>() : months.Where(CPediaRecord.C(months, "country"), code);
		// An annexed country's months stop at its annexation, an older save's rows past it aside.
		int annexedAt = code == 0 ? -1 : annexed.Where(CPediaRecord.C(annexed, "country"), code).LastOrDefault(-1);
		if (annexedAt >= 0 && OpenHOI3.Sim.Countries.CCountryLists.OwnedCount(r.State, new CCountryTag(tag)) == 0)
		{
			monthly = monthly.Where(row => months.Hours[row] <= annexed.Hours[annexedAt]).ToList();
		}
		List<(long Hour, long Men, int Units)> army = code == 0 ? new List<(long Hour, long Men, int Units)>() : unitMonths.Where(CPediaRecord.C(unitMonths, "owner"), code)
			.Where(row => r.IsDivision(unitMonths[row, CPediaRecord.C(unitMonths, "unit")]))
			.GroupBy(row => (long)unitMonths.Hours[row]).OrderBy(g => g.Key)
			.Select(g => (g.Key, g.Sum(row => (long)unitMonths[row, CPediaRecord.C(unitMonths, "strength")]) / 10, g.Count())).ToList();

		string name = r.Country(tag);
		// A country is while it owns a province, as the game's own "exists" asks; one that no longer does is told in the
		// past, with its end - its annexation's day and by whom, where the record has it.
		bool exists = OpenHOI3.Sim.Countries.CCountryLists.OwnedCount(r.State, new CCountryTag(tag)) > 0;
		int annexedRow = code == 0 ? -1 : annexed.Where(CPediaRecord.C(annexed, "country"), code).LastOrDefault(-1);
		var page = new CPediaPage(new CPediaAddress(EPediaKind.Country, tag), name)
		{
			Kind = w.Text("OHP_KIND_COUNTRY", "Country"),
			From = Plain(w.Text("OHP_FROM", "From OpenHOI3Pedia, the chronicle of this playthrough, as of $DATE$", ("DATE", w.Date(r.State.Date)))),
			Flag = tag,
			InfoboxTitle = name,
			InfoboxFlag = tag,
			MapProvince = country.Capital,
		};
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_CAPITAL", "Capital"), Value = Province(r, country.Capital) });
		if (!exists)
		{
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_FATE", "Fate"), Value = annexedRow >= 0
				? Join(Plain(w.Text("OHP_ANNEXED_BY_ON", "Annexed by ")), Country(r, r.Text(annexed[annexedRow, CPediaRecord.C(annexed, "by")])),
					Plain(", " + w.Date(annexed.Hours[annexedRow])))
				: Plain(w.Text("OHP_NO_LONGER", "No longer exists")) });
		}
		var headOfState = exists && country.Government.TryGetValue(Screens.CLobbyText.HeadOfStatePost, out var heading) ? heading : null;
		string head = headOfState?.Name ?? "";
		if (headOfState is not null)
		{
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_HEAD", "Head of state"), Value = Minister(r, tag, headOfState.Id) });
		}
		if (exists)
		{
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_ALLIANCE", "Alliance"), Value = Plain(country.Faction.Length > 0 ? w.Game(country.Faction) : w.Text("OHP_NONE_CAP", "None")) });
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_INDUSTRY", "Industry"), Value = Plain(w.Text("OHP_N_IC", "$N$ IC", ("N", country.TotalIc.ToString()))) });
		}
		// The army now is the last month's count, where that month is the record's last: none in it is no army.
		long lastMonth = unitMonths.Count > 0 ? unitMonths.Hours[unitMonths.Count - 1] : -1;
		long armyNow = army.Count > 0 && army[^1].Hour == lastMonth ? army[^1].Men : 0;
		if (exists)
		{
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_ARMY", "Army"), Value = Plain(w.Text("OHP_N_MEN", "$N$ men", ("N", CPediaWords.Figure(armyNow)))) });
		}
		if (country.Overlord is { } overlord && exists)
		{
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_OVERLORD", "Overlord"), Value = Country(r, overlord.Value) });
		}
		if (!exists && annexedRow >= 0)
		{
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_SUCCEEDED_BY", "Succeeded by"), Value = Country(r, r.Text(annexed[annexedRow, CPediaRecord.C(annexed, "by")])) });
		}

		if (!exists)
		{
			page.Lead.AddRange(annexedRow >= 0
				? w.Runs("OHP_COUNTRY_WAS_ANNEXED", "$NAME$ was a country of this playthrough, governed from $CAPITAL$, until $DATE$, when it was annexed by $BY$.",
					("NAME", Bold(name)), ("CAPITAL", Province(r, country.Capital)), ("DATE", Plain(w.Date(annexed.Hours[annexedRow]))),
					("BY", Prose(r, r.Text(annexed[annexedRow, CPediaRecord.C(annexed, "by")]))))
				: w.Runs("OHP_COUNTRY_WAS", "$NAME$ was a country of this playthrough, governed from $CAPITAL$; it holds no land now.",
					("NAME", Bold(name)), ("CAPITAL", Province(r, country.Capital))));
		}
		else
		page.Lead.AddRange(w.Runs("OHP_COUNTRY_LEAD", "$NAME$$FACTION$ is governed from $CAPITAL$$HEAD$. ",
			("NAME", Bold(name)), ("FACTION", Plain(country.Faction.Length > 0 ? w.Text("OHP_A_MEMBER_OF", ", a member of the $F$,", ("F", w.Game(country.Faction))) : "")),
			("CAPITAL", Province(r, country.Capital)),
			("HEAD", headOfState is null ? new() : Join(Plain(w.Text("OHP_WITH", " with ")), Minister(r, tag, headOfState.Id), Plain(w.Text("OHP_AS_HEAD", " as head of state"))))));
		if (exists && monthly.Count > 1 && army.Count > 0)
		{
			// From the first month counted to the last, its industry and its army: grew or fell, each as it went.
			long ic0 = months[monthly[0], CPediaRecord.C(months, "ic")], ic1 = months[monthly[^1], CPediaRecord.C(months, "ic")];
			long men0 = army[0].Men;
			string Moved(long from, long to) => to >= from ? w.Text("OHP_GREW", "grew") : w.Text("OHP_FELL", "fell");
			page.Lead.AddRange(Plain(w.Text("OHP_COUNTRY_GREW", "Between $FROM$ and $TO$ its industry $IC_MOVED$ from $IC$ to $IC2$ IC and its army $MEN_MOVED$ from $MEN$ to $MEN2$ men.",
				("FROM", w.Date(months.Hours[monthly[0]])), ("TO", w.Date(months.Hours[monthly[^1]])), ("IC_MOVED", Moved(ic0, ic1)), ("IC", ic0.ToString()),
				("IC2", ic1.ToString()), ("MEN_MOVED", Moved(men0, armyNow)), ("MEN", CPediaWords.Figure(men0)), ("MEN2", CPediaWords.Figure(armyNow)))));
		}

		// Its government now, each post its holder, a link.
		if (exists && country.Government.Count > 0)
		{
			var cabinet = new CPediaTable();
			cabinet.Columns.AddRange(new[] { (w.Text("OHP_COL_POST", "Post"), false), (w.Text("OHP_COL_HOLDER", "Holder"), false),
				(w.Text("OHP_COL_PERSONALITY", "Personality"), false), (w.Text("OHP_COL_SINCE", "Since"), false) });
			foreach ((string post, var holder) in country.Government)
			{
				long since = CPediaMinisterPage.Offices(r, country, holder).Where(o => o.Post == post && o.To < 0).Select(o => o.From).DefaultIfEmpty(-1).Last();
				cabinet.Rows.Add((new List<List<CPediaRun>> { Plain(w.Game(post)), Minister(r, tag, holder.Id),
					Plain(Screens.CPoliticsScreenText.Personality(w.Game, holder, post)),
					Plain(since < 0 ? w.Text("OHP_BEFORE_DATE", "before $DATE$", ("DATE", w.Date(r.Began))) : w.Date(since)) }, false));
			}
			var government = new CPediaSection(w.Text("OHP_SECTION_GOVERNMENT", "Government"));
			government.Blocks.Add(new CPediaBlock { Table = cabinet });
			page.Sections.Add(government);
		}

		// Its wars, each a link: its side, when it joined and left, and what it lost.
		var wars = r.CountryWars(tag);
		if (wars.Count > 0)
		{
			var table = new CPediaTable();
			table.Columns.AddRange(new[] { (w.Text("OHP_COL_WAR", "War"), false), (w.Text("OHP_COL_SIDE", "Side"), false), (w.Text("OHP_COL_IN_WAR", "At war"), false),
				(w.Text("OHP_COL_OUTCOME", "Outcome"), false) });
			CPlaythroughTable warEnds = r.T("war_ended");
			var losses = new CPediaTable();
			losses.Columns.AddRange(new[] { (w.Text("OHP_COL_WAR", "War"), false), (w.Text("OHP_COL_MEN", "Men"), true), (w.Text("OHP_COL_SHIPS_SUNK", "Ships sunk"), true),
				(w.Text("OHP_COL_CONVOY", "Convoy ships"), true), (w.Text("OHP_COL_AIR", "Air strength"), true) });
			var all = new List<CPediaLosses>();
			foreach ((int war, int side, long joined, long left) in wars)
			{
				var game = r.State.Wars[war - 1];
				string leader = side == 1 ? game.Attackers.FirstOrDefault().Value ?? "" : game.Defenders.FirstOrDefault().Value ?? "";
				CPediaLosses lost = r.WarLosses(war).TryGetValue(tag, out var l) ? l : new CPediaLosses();
				all.Add(lost);
				string from = joined < 0 ? w.Text("OHP_BEFORE_DATE", "before $DATE$", ("DATE", w.Date(r.Began))) : w.Date(joined);
				int warEnd = warEnds.Where(CPediaRecord.C(warEnds, "war"), war).FirstOrDefault(-1);
				string outcome = !exists && annexedRow >= 0 && (warEnd < 0 || annexed.Hours[annexedRow] <= warEnds.Hours[warEnd]) && (joined < 0 || annexed.Hours[annexedRow] >= joined)
					? w.Text("OHP_OUTCOME_ANNEXED", "Annexed")
					: left >= 0 && (warEnd < 0 || left < warEnds.Hours[warEnd]) ? w.Text("OHP_OUTCOME_LEFT", "Left the war")
					: warEnd >= 0 ? w.Text("OHP_OUTCOME_ENDED", "War ended") : w.Text("OHP_ONGOING_CAP", "Ongoing");
				string to = left >= 0 ? w.Date(left) : w.Text("OHP_PRESENT", "present");
				table.Rows.Add((new List<List<CPediaRun>>
				{
					War(r, war), leader == tag || leader.Length == 0 ? Plain(side == 1 ? w.Text("OHP_ATTACKER", "Attacker") : w.Text("OHP_DEFENDER", "Defender"))
						: Join(Plain(w.Text("OHP_WITH_SIDE", "With ")), Country(r, leader)),
					Plain(from + " – " + to), Plain(outcome),
				}, false));
				losses.Rows.Add((new List<List<CPediaRun>> { War(r, war), Plain(CPediaWords.Figure(lost.Men)), Plain(CPediaWords.Figure(lost.Ships)),
					Plain(CPediaWords.Figure(lost.Convoy)), Plain(CPediaWords.Figure(lost.Air / 1000)) }, false));
			}
			CPediaLosses total = CPediaLosses.Sum(all);
			if (wars.Count > 1)
			{
				losses.Rows.Add((new List<List<CPediaRun>> { Plain(w.Text("OHP_TOTAL", "Total")), Plain(CPediaWords.Figure(total.Men)), Plain(CPediaWords.Figure(total.Ships)),
					Plain(CPediaWords.Figure(total.Convoy)), Plain(CPediaWords.Figure(total.Air / 1000)) }, true));
			}
			var warSection = new CPediaSection(w.Text("OHP_SECTION_WARS", "Wars"));
			warSection.Text(Plain(w.Text("OHP_COUNTRY_WARS", "$NAME$ fought in $N$, losing $MEN$ men in its battles on land, $SHIPS$ in battle and $CONVOY$ from its convoys.",
				("NAME", name), ("N", w.Counted(wars.Count, "OHP_N_WARS", "war", "wars")), ("MEN", CPediaWords.Figure(total.Men)),
				("SHIPS", w.Counted(total.Ships, "OHP_N_WARSHIPS", "warship", "warships", none: true)),
				("CONVOY", w.Counted(total.Convoy, "OHP_N_SHIPS", "ship", "ships", none: true)))));
			warSection.Blocks.Add(new CPediaBlock { Table = table });
			page.Sections.Add(warSection);
			var stat = new CPediaSection(w.Text("OHP_STAT_CASUALTIES_BY_WAR", "Casualties by war"));
			stat.Blocks.Add(new CPediaBlock { Table = losses, Note = w.Text("OHP_NOTE_MEN", "Men lost in land battles: a point of a brigade's strength is a hundred men, the game's own rule.") });
			page.Statistics.Add(stat);
		}

		// A decision whose event fired the same day under a title that begins with its own is that event's: one line, the event's.
		string Said(List<CPediaRun> runs) => string.Concat(runs.Select(x => x.Text));
		string decisionKind = w.Text("OHP_ENTRY_DECISION", "Decision"), eventKind = w.Text("OHP_ENTRY_EVENT", "Event");
		history.RemoveAll(h => h.Kind == decisionKind && history.Any(o => o.Kind == eventKind && o.Hour / 24 == h.Hour / 24
			&& Said(o.Runs).StartsWith(Said(h.Runs), StringComparison.Ordinal)));
		// The history as a timeline: a year a heading, an entry a line - "4 January – Franz Seldte became Armament Minister".
		var section = new CPediaSection(w.Text("OHP_SECTION_HISTORY", "History"));
		foreach (var year in history.OrderBy(h => h.Hour).GroupBy(h => CPediaRecord.DateOf(h.Hour).Year))
		{
			section.Blocks.Add(new CPediaBlock { Subheading = year.Key.ToString() });
			foreach (var entry in year)
			{
				section.Text(Join(Plain(CPediaWords.DayMonth(w, entry.Hour) + " – "), entry.Runs));
			}
		}
		if (history.Count > 0)
		{
			section.Blocks.Add(new CPediaBlock { Note = w.Text("OHP_NOTE_EVENTS", "Select an event to read its text.") });
		}
		page.Sections.Add(section);

		// Statistics: industry, men under arms, manpower, technologies.
		void Chart(string key, string english, string unit, IEnumerable<(int Day, long Value)> points, int colour)
		{
			var chart = new CPediaChart { Unit = unit };
			chart.Lines.Add((name, colour));
			chart.Points.AddRange(points.Select(p => (p.Day, new[] { p.Value })));
			if (chart.Points.Count > 1)
			{
				var stat = new CPediaSection(w.Text(key, english));
				stat.Blocks.Add(new CPediaBlock { Chart = chart });
				page.Statistics.Add(stat);
			}
		}
		Chart("OHP_STAT_IC", "Industrial capacity", "IC", monthly.Select(row => ((int)(months.Hours[row] / 24), (long)months[row, CPediaRecord.C(months, "ic")])), 0);
		Chart("OHP_STAT_ARMY", "Men under arms", w.Text("OHP_CHART_MEN", "Men"), army.Select(a => ((int)(a.Hour / 24), a.Men)), 0);
		Chart("OHP_STAT_MANPOWER", "Manpower pool", w.Text("OHP_CHART_MEN_AVAILABLE", "Men available"),
			monthly.Select(row => ((int)(months.Hours[row] / 24), (long)months[row, CPediaRecord.C(months, "manpower")])), 1);

		// The economy: its stockpiles a month at a time - supplies, fuel, money - and its resources; when fuel ran out.
		long Goods(int row, string column) => months[row, CPediaRecord.C(months, column)];
		void Stock(string key, string english, params (string Column, string Label, int Colour)[] lines)
		{
			if (monthly.Count < 2)
			{
				return;
			}
			var chart = new CPediaChart { Unit = w.Text(key + "_UNIT", english) };
			foreach (var line in lines)
			{
				chart.Lines.Add((line.Label, line.Colour));
			}
			foreach (int row in monthly)
			{
				chart.Points.Add(((int)(months.Hours[row] / 24), lines.Select(l => Math.Max(0, Goods(row, l.Column))).ToArray()));
			}
			var stat = new CPediaSection(w.Text(key, english));
			stat.Blocks.Add(new CPediaBlock { Chart = chart });
			page.Statistics.Add(stat);
		}
		Stock("OHP_STAT_STOCKS", "Stockpiles", ("supplies", w.Text("OHP_GOODS_SUPPLIES", "Supplies"), 0), ("fuel", w.Text("OHP_GOODS_FUEL", "Fuel"), 1),
			("money", w.Text("OHP_GOODS_MONEY", "Money"), 2));
		Stock("OHP_STAT_RESOURCES", "Resources", ("energy", w.Text("OHP_GOODS_ENERGY", "Energy"), 0), ("metal", w.Text("OHP_GOODS_METAL", "Metal"), 1),
			("rare_materials", w.Text("OHP_GOODS_RARE", "Rare materials"), 2), ("crude_oil", w.Text("OHP_GOODS_OIL", "Crude oil"), 3));
		int dry = monthly.Skip(1).FirstOrDefault(row => Goods(row, "fuel") <= 0 && monthly.TakeWhile(x => x != row).Any(x => Goods(x, "fuel") > 0), -1);
		if (dry >= 0)
		{
			page.Lead.AddRange(Plain(" " + w.Text("OHP_FUEL_RAN_OUT", "Its fuel ran out in $MONTH$.", ("MONTH", CPediaWords.MonthYear(w, months.Hours[dry])))));
		}

		// Its losses by cause, its army's men, over the game.
		var byCause = r.LossesByCause(new[] { tag }, 0, r.State.TotalHours, r.IsDivision);
		if (byCause.Count > 0)
		{
			var causes = new CPediaTable();
			causes.Columns.AddRange(new[] { (w.Text("OHP_COL_CAUSE", "Cause"), false), (w.Text("OHP_COL_MEN", "Men"), true) });
			foreach (var pair in byCause.OrderByDescending(p => p.Value))
			{
				causes.Rows.Add((new List<List<CPediaRun>> { Plain(CPediaWords.Capital(r.CausePhrase(pair.Key))), Plain(CPediaWords.Figure(CPediaRecord.Men(pair.Value))) }, false));
			}
			causes.Rows.Add((new List<List<CPediaRun>> { Plain(w.Text("OHP_TOTAL", "Total")), Plain(CPediaWords.Figure(byCause.Values.Sum(CPediaRecord.Men))) }, true));
			var stat = new CPediaSection(w.Text("OHP_STAT_LOSSES_BY_CAUSE", "Losses by cause"));
			stat.Blocks.Add(new CPediaBlock { Table = causes, Note = w.Text("OHP_NOTE_COUNTRY_CAUSES", "Its divisions' men, war and peace alike.") });
			page.Statistics.Add(stat);
		}
		if (code != 0)
		{
			var tech = technology.Where(CPediaRecord.C(technology, "country"), code)
				.GroupBy(row => OpenHOI3.Sim.CDate.FromDayNumber((int)(technology.Hours[row] / 24)).Year).OrderBy(g => g.Key).ToList();
			if (tech.Count > 0)
			{
				// Each year's research by name and level; and the technologies it was the first in the world to reach a level of.
				var research = new CPediaSection(w.Text("OHP_STAT_TECH", "Research"));
				research.Text(Plain(string.Join(", ", tech.Select(g => w.Text("OHP_N_IN_YEAR", "$N$ in $YEAR$", ("N", g.Count().ToString()), ("YEAR", g.Key.ToString())))) + "."));
				var firsts = r.FirstsOf(tag);
				if (firsts.Count > 0)
				{
					research.Text(Plain(w.Text("OHP_TECH_FIRSTS", "It was the first in the world to research $N$: $LIST$.", ("N", w.Counted(firsts.Count, "OHP_N_TECH_LEVELS", "technology level", "technology levels")),
						("LIST", string.Join(", ", firsts.Take(12).Select(f => $"{w.Game(f.Technology)} {f.Level}")) + (firsts.Count > 12 ? w.Text("OHP_AND_MORE", " and more") : "")))));
				}
				foreach (var g in tech)
				{
					research.Blocks.Add(new CPediaBlock { Subheading = g.Key.ToString() });
					research.Text(Plain(string.Join(", ", g.Select(row => $"{w.Game(r.Text(technology[row, CPediaRecord.C(technology, "technology")]))} {technology[row, CPediaRecord.C(technology, "level")]}")) + "."));
				}
				page.Statistics.Add(research);
			}
		}
		return page;
	}

}
