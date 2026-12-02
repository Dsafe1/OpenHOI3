using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Events;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Script;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A country's page (<c>docs/mechanics/wiki.md</c>, section 4): who governs it and what it has, and its history as a
/// timeline a year at a time - events by their titles, each opening to its text as its window told it; decisions by
/// their titles; wars entered and left; countries annexed; alliances; laws and ministers - and in its statistics, its
/// industry, its men under arms and its manpower month by month, and its technologies a year.
/// </summary>
public static class CWikiCountryPage
{
	public static CWikiPage? Build(CWikiRecord r, string tag)
	{
		if (r.State.Country(new CCountryTag(tag)) is not { } country)
		{
			return null;
		}
		CWikiWords w = r.Words;
		int code = r.Record.Texts.Find(tag);
		CPlaythroughTable events = r.T("event"), decisions = r.T("decision"), sides = r.T("war_side"), annexed = r.T("annexed"), faction = r.T("faction");
		CPlaythroughTable laws = r.T("law"), ministers = r.T("minister"), technology = r.T("technology"), months = r.T("country_month"), unitMonths = r.T("unit_month");

		// The history: each entry its hour, its kind and its runs; an event's text to open.
		var history = new List<(long Hour, string Kind, List<CWikiRun> Runs)>();
		if (code != 0)
		{
			foreach (int row in events.Where(CWikiRecord.C(events, "country"), code))
			{
				(string title, string? body) = r.EventText(events[row, CWikiRecord.C(events, "event")], tag, events[row, CWikiRecord.C(events, "province")]);
				history.Add((events.Hours[row], w.Text("WIKI_ENTRY_EVENT", "Event"), new List<CWikiRun> { new CWikiRun(title, Detail: body) }));
			}
			foreach (int row in decisions.Where(CWikiRecord.C(decisions, "country"), code))
			{
				string decision = r.Text(decisions[row, CWikiRecord.C(decisions, "decision")]);
				history.Add((decisions.Hours[row], w.Text("WIKI_ENTRY_DECISION", "Decision"), Plain(w.Has(decision + "_title") ? w.Game(decision + "_title") : decision)));
			}
			foreach (int row in sides.Where(CWikiRecord.C(sides, "country"), code))
			{
				int war = sides[row, CWikiRecord.C(sides, "war")];
				bool joined = sides[row, CWikiRecord.C(sides, "joined")] == 1;
				history.Add((sides.Hours[row], w.Text("WIKI_ENTRY_WAR", "War"),
					Join(Plain(joined ? w.Text("WIKI_ENTERED_THE", "Entered the ") : w.Text("WIKI_LEFT_THE", "Left the ")), War(r, war))));
			}
			foreach (int row in annexed.Where(CWikiRecord.C(annexed, "by"), code))
			{
				history.Add((annexed.Hours[row], w.Text("WIKI_ENTRY_ANNEXATION", "Annexation"),
					Join(Plain(w.Text("WIKI_ANNEXED", "Annexed ")), Country(r, r.Text(annexed[row, CWikiRecord.C(annexed, "country")])))));
			}
			foreach (int row in annexed.Where(CWikiRecord.C(annexed, "country"), code))
			{
				history.Add((annexed.Hours[row], w.Text("WIKI_ENTRY_ANNEXATION", "Annexation"),
					Join(Plain(w.Text("WIKI_ANNEXED_BY", "Annexed by ")), Country(r, r.Text(annexed[row, CWikiRecord.C(annexed, "by")])))));
			}
			foreach (int row in faction.Where(CWikiRecord.C(faction, "country"), code))
			{
				string to = r.Text(faction[row, CWikiRecord.C(faction, "to")]), from = r.Text(faction[row, CWikiRecord.C(faction, "from")]);
				history.Add((faction.Hours[row], w.Text("WIKI_ENTRY_ALLIANCE", "Alliance"), Plain(to.Length > 0
					? w.Text("WIKI_JOINED_FACTION", "Joined the $F$", ("F", w.Game(to))) : w.Text("WIKI_LEFT_FACTION", "Left the $F$", ("F", w.Game(from))))));
			}
			foreach (int row in laws.Where(CWikiRecord.C(laws, "country"), code))
			{
				history.Add((laws.Hours[row], w.Text("WIKI_ENTRY_LAW", "Law"), Plain(w.Text("WIKI_ADOPTED_LAW", "$GROUP$: $LAW$",
					("GROUP", w.Game(r.Text(laws[row, CWikiRecord.C(laws, "group")]))), ("LAW", w.Game(r.Text(laws[row, CWikiRecord.C(laws, "law")])))))));
			}
			// A post that changed hands more than three times in a year is one line: who held it in turn, and how often.
			foreach (var postYear in ministers.Where(CWikiRecord.C(ministers, "country"), code)
				.GroupBy(row => (Post: r.Text(ministers[row, CWikiRecord.C(ministers, "post")]), CWikiRecord.DateOf(ministers.Hours[row]).Year)))
			{
				var rows = postYear.ToList();
				if (rows.Count > 3)
				{
					var who = rows.Select(row => ministers[row, CWikiRecord.C(ministers, "minister")]).Distinct().Select(id => Minister(r, tag, id)).ToList();
					history.Add((ministers.Hours[rows[0]], w.Text("WIKI_ENTRY_GOVERNMENT", "Government"), w.Runs("WIKI_ALTERNATED", "$WHO$ held $POST$ in turn, changing $N$ until $DATE$",
						("WHO", List(w, who)), ("POST", Plain(w.Game(postYear.Key.Post))), ("N", Plain(w.Times(rows.Count))),
						("DATE", Plain(CWikiWords.DayMonth(w, ministers.Hours[rows[^1]]))))));
					continue;
				}
				foreach (int row in rows)
				{
					int id = ministers[row, CWikiRecord.C(ministers, "minister")];
					history.Add((ministers.Hours[row], w.Text("WIKI_ENTRY_GOVERNMENT", "Government"), w.Runs("WIKI_BECAME", "$WHO$ became $POST$",
						("WHO", Minister(r, tag, id)), ("POST", Plain(w.Game(postYear.Key.Post))))));
				}
			}
			CPlaythroughTable overlords = r.T("overlord");
			foreach (int row in overlords.Where(CWikiRecord.C(overlords, "country"), code))
			{
				string from = r.Text(overlords[row, CWikiRecord.C(overlords, "from")]), to = r.Text(overlords[row, CWikiRecord.C(overlords, "to")]);
				history.Add((overlords.Hours[row], w.Text("WIKI_ENTRY_STATUS", "Status"), to.Length > 0
					? w.Runs("WIKI_BECAME_PUPPET", "Became a puppet of $C$", ("C", Prose(r, to)))
					: w.Runs("WIKI_RELEASED", "Freed from $C$", ("C", Prose(r, from)))));
			}
		}

		var monthly = code == 0 ? new List<int>() : months.Where(CWikiRecord.C(months, "country"), code);
		// An annexed country's months stop at its annexation, an older save's rows past it aside.
		int annexedAt = code == 0 ? -1 : annexed.Where(CWikiRecord.C(annexed, "country"), code).LastOrDefault(-1);
		if (annexedAt >= 0 && OpenHOI3.Sim.Countries.CCountryLists.OwnedCount(r.State, new CCountryTag(tag)) == 0)
		{
			monthly = monthly.Where(row => months.Hours[row] <= annexed.Hours[annexedAt]).ToList();
		}
		List<(long Hour, long Men, int Units)> army = code == 0 ? new List<(long Hour, long Men, int Units)>() : unitMonths.Where(CWikiRecord.C(unitMonths, "owner"), code)
			.Where(row => r.IsDivision(unitMonths[row, CWikiRecord.C(unitMonths, "unit")]))
			.GroupBy(row => (long)unitMonths.Hours[row]).OrderBy(g => g.Key)
			.Select(g => (g.Key, g.Sum(row => (long)unitMonths[row, CWikiRecord.C(unitMonths, "strength")]) / 10, g.Count())).ToList();

		string name = r.Country(tag);
		// A country is while it owns a province, as the game's own "exists" asks; one that no longer does is told in the
		// past, with its end - its annexation's day and by whom, where the record has it.
		bool exists = OpenHOI3.Sim.Countries.CCountryLists.OwnedCount(r.State, new CCountryTag(tag)) > 0;
		int annexedRow = code == 0 ? -1 : annexed.Where(CWikiRecord.C(annexed, "country"), code).LastOrDefault(-1);
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Country, tag), name)
		{
			Kind = w.Text("WIKI_KIND_COUNTRY", "Country"),
			From = Plain(w.Text("WIKI_FROM", "From the Wiki, the chronicle of this playthrough, as of $DATE$", ("DATE", w.Date(r.State.Date)))),
			Flag = tag,
			InfoboxTitle = name,
			InfoboxFlag = tag,
			MapProvince = country.Capital,
		};
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_CAPITAL", "Capital"), Value = Province(r, country.Capital) });
		if (!exists)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_FATE", "Fate"), Value = annexedRow >= 0
				? Join(Plain(w.Text("WIKI_ANNEXED_BY_ON", "Annexed by ")), Country(r, r.Text(annexed[annexedRow, CWikiRecord.C(annexed, "by")])),
					Plain(", " + w.Date(annexed.Hours[annexedRow])))
				: Plain(w.Text("WIKI_NO_LONGER", "No longer exists")) });
		}
		var headOfState = exists && country.Government.TryGetValue(Screens.CLobbyText.HeadOfStatePost, out var heading) ? heading : null;
		string head = headOfState?.Name ?? "";
		if (headOfState is not null)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_HEAD", "Head of state"), Value = Minister(r, tag, headOfState.Id) });
		}
		if (exists)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_ALLIANCE", "Alliance"), Value = Plain(country.Faction.Length > 0 ? w.Game(country.Faction) : w.Text("WIKI_NONE_CAP", "None")) });
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_INDUSTRY", "Industry"), Value = Plain(w.Text("WIKI_N_IC", "$N$ IC", ("N", country.TotalIc.ToString()))) });
		}
		// The army now is the last month's count, where that month is the record's last: none in it is no army.
		long lastMonth = unitMonths.Count > 0 ? unitMonths.Hours[unitMonths.Count - 1] : -1;
		long armyNow = army.Count > 0 && army[^1].Hour == lastMonth ? army[^1].Men : 0;
		if (exists)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_ARMY", "Army"), Value = Plain(w.Text("WIKI_N_MEN", "$N$ men", ("N", CWikiWords.Figure(armyNow)))) });
		}
		if (country.Overlord is { } overlord && exists)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_OVERLORD", "Overlord"), Value = Country(r, overlord.Value) });
		}
		if (!exists && annexedRow >= 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_SUCCEEDED_BY", "Succeeded by"), Value = Country(r, r.Text(annexed[annexedRow, CWikiRecord.C(annexed, "by")])) });
		}

		if (!exists)
		{
			page.Lead.AddRange(annexedRow >= 0
				? w.Runs("WIKI_COUNTRY_WAS_ANNEXED", "$NAME$ was a country of this playthrough, governed from $CAPITAL$, until $DATE$, when it was annexed by $BY$.",
					("NAME", Bold(name)), ("CAPITAL", Province(r, country.Capital)), ("DATE", Plain(w.Date(annexed.Hours[annexedRow]))),
					("BY", Prose(r, r.Text(annexed[annexedRow, CWikiRecord.C(annexed, "by")]))))
				: w.Runs("WIKI_COUNTRY_WAS", "$NAME$ was a country of this playthrough, governed from $CAPITAL$; it holds no land now.",
					("NAME", Bold(name)), ("CAPITAL", Province(r, country.Capital))));
		}
		else
		page.Lead.AddRange(w.Runs("WIKI_COUNTRY_LEAD", "$NAME$$FACTION$ is governed from $CAPITAL$$HEAD$. ",
			("NAME", Bold(name)), ("FACTION", Plain(country.Faction.Length > 0 ? w.Text("WIKI_A_MEMBER_OF", ", a member of the $F$,", ("F", w.Game(country.Faction))) : "")),
			("CAPITAL", Province(r, country.Capital)),
			("HEAD", headOfState is null ? new() : Join(Plain(w.Text("WIKI_WITH", " with ")), Minister(r, tag, headOfState.Id), Plain(w.Text("WIKI_AS_HEAD", " as head of state"))))));
		if (exists && monthly.Count > 1 && army.Count > 0)
		{
			// From the first month counted to the last, its industry and its army: grew or fell, each as it went.
			long ic0 = months[monthly[0], CWikiRecord.C(months, "ic")], ic1 = months[monthly[^1], CWikiRecord.C(months, "ic")];
			long men0 = army[0].Men;
			string Moved(long from, long to) => to >= from ? w.Text("WIKI_GREW", "grew") : w.Text("WIKI_FELL", "fell");
			page.Lead.AddRange(Plain(w.Text("WIKI_COUNTRY_GREW", "Between $FROM$ and $TO$ its industry $IC_MOVED$ from $IC$ to $IC2$ IC and its army $MEN_MOVED$ from $MEN$ to $MEN2$ men.",
				("FROM", w.Date(months.Hours[monthly[0]])), ("TO", w.Date(months.Hours[monthly[^1]])), ("IC_MOVED", Moved(ic0, ic1)), ("IC", ic0.ToString()),
				("IC2", ic1.ToString()), ("MEN_MOVED", Moved(men0, armyNow)), ("MEN", CWikiWords.Figure(men0)), ("MEN2", CWikiWords.Figure(armyNow)))));
		}

		// Its government now, each post its holder, a link.
		if (exists && country.Government.Count > 0)
		{
			var cabinet = new CWikiTable();
			cabinet.Columns.AddRange(new[] { (w.Text("WIKI_COL_POST", "Post"), false), (w.Text("WIKI_COL_HOLDER", "Holder"), false),
				(w.Text("WIKI_COL_PERSONALITY", "Personality"), false), (w.Text("WIKI_COL_SINCE", "Since"), false) });
			foreach ((string post, var holder) in country.Government)
			{
				long since = CWikiMinisterPage.Offices(r, country, holder).Where(o => o.Post == post && o.To < 0).Select(o => o.From).DefaultIfEmpty(-1).Last();
				cabinet.Rows.Add((new List<List<CWikiRun>> { Plain(w.Game(post)), Minister(r, tag, holder.Id),
					Plain(Screens.CPoliticsScreenText.Personality(w.Game, holder, post)),
					Plain(since < 0 ? w.Text("WIKI_BEFORE_DATE", "before $DATE$", ("DATE", w.Date(r.Began))) : w.Date(since)) }, false));
			}
			var government = new CWikiSection(w.Text("WIKI_SECTION_GOVERNMENT", "Government"));
			government.Blocks.Add(new CWikiBlock { Table = cabinet });
			page.Sections.Add(government);
		}

		// Its wars, each a link: its side, when it joined and left, and what it lost.
		var wars = r.CountryWars(tag);
		if (wars.Count > 0)
		{
			var table = new CWikiTable();
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_WAR", "War"), false), (w.Text("WIKI_COL_SIDE", "Side"), false), (w.Text("WIKI_COL_IN_WAR", "At war"), false),
				(w.Text("WIKI_COL_OUTCOME", "Outcome"), false) });
			CPlaythroughTable warEnds = r.T("war_ended");
			var losses = new CWikiTable();
			losses.Columns.AddRange(new[] { (w.Text("WIKI_COL_WAR", "War"), false), (w.Text("WIKI_COL_MEN", "Men"), true), (w.Text("WIKI_COL_SHIPS_SUNK", "Ships sunk"), true),
				(w.Text("WIKI_COL_CONVOY", "Convoy ships"), true), (w.Text("WIKI_COL_AIR", "Air strength"), true) });
			var all = new List<CWikiLosses>();
			foreach ((int war, int side, long joined, long left) in wars)
			{
				var game = r.State.Wars[war - 1];
				string leader = side == 1 ? game.Attackers.FirstOrDefault().Value ?? "" : game.Defenders.FirstOrDefault().Value ?? "";
				CWikiLosses lost = r.WarLosses(war).TryGetValue(tag, out var l) ? l : new CWikiLosses();
				all.Add(lost);
				string from = joined < 0 ? w.Text("WIKI_BEFORE_DATE", "before $DATE$", ("DATE", w.Date(r.Began))) : w.Date(joined);
				int warEnd = warEnds.Where(CWikiRecord.C(warEnds, "war"), war).FirstOrDefault(-1);
				string outcome = !exists && annexedRow >= 0 && (warEnd < 0 || annexed.Hours[annexedRow] <= warEnds.Hours[warEnd]) && (joined < 0 || annexed.Hours[annexedRow] >= joined)
					? w.Text("WIKI_OUTCOME_ANNEXED", "Annexed")
					: left >= 0 && (warEnd < 0 || left < warEnds.Hours[warEnd]) ? w.Text("WIKI_OUTCOME_LEFT", "Left the war")
					: warEnd >= 0 ? w.Text("WIKI_OUTCOME_ENDED", "War ended") : w.Text("WIKI_ONGOING_CAP", "Ongoing");
				string to = left >= 0 ? w.Date(left) : w.Text("WIKI_PRESENT", "present");
				table.Rows.Add((new List<List<CWikiRun>>
				{
					War(r, war), leader == tag || leader.Length == 0 ? Plain(side == 1 ? w.Text("WIKI_ATTACKER", "Attacker") : w.Text("WIKI_DEFENDER", "Defender"))
						: Join(Plain(w.Text("WIKI_WITH_SIDE", "With ")), Country(r, leader)),
					Plain(from + " – " + to), Plain(outcome),
				}, false));
				losses.Rows.Add((new List<List<CWikiRun>> { War(r, war), Plain(CWikiWords.Figure(lost.Men)), Plain(CWikiWords.Figure(lost.Ships)),
					Plain(CWikiWords.Figure(lost.Convoy)), Plain(CWikiWords.Figure(lost.Air / 1000)) }, false));
			}
			CWikiLosses total = CWikiLosses.Sum(all);
			if (wars.Count > 1)
			{
				losses.Rows.Add((new List<List<CWikiRun>> { Plain(w.Text("WIKI_TOTAL", "Total")), Plain(CWikiWords.Figure(total.Men)), Plain(CWikiWords.Figure(total.Ships)),
					Plain(CWikiWords.Figure(total.Convoy)), Plain(CWikiWords.Figure(total.Air / 1000)) }, true));
			}
			var warSection = new CWikiSection(w.Text("WIKI_SECTION_WARS", "Wars"));
			warSection.Text(Plain(w.Text("WIKI_COUNTRY_WARS", "$NAME$ fought in $N$, losing $MEN$ men in its battles on land, $SHIPS$ in battle and $CONVOY$ from its convoys.",
				("NAME", name), ("N", w.Counted(wars.Count, "WIKI_N_WARS", "war", "wars")), ("MEN", CWikiWords.Figure(total.Men)),
				("SHIPS", w.Counted(total.Ships, "WIKI_N_WARSHIPS", "warship", "warships", none: true)),
				("CONVOY", w.Counted(total.Convoy, "WIKI_N_SHIPS", "ship", "ships", none: true)))));
			warSection.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(warSection);
			var stat = new CWikiSection(w.Text("WIKI_STAT_CASUALTIES_BY_WAR", "Casualties by war"));
			stat.Blocks.Add(new CWikiBlock { Table = losses, Note = w.Text("WIKI_NOTE_MEN", "Men lost in land battles: a point of a brigade's strength is a hundred men, the game's own rule.") });
			page.Statistics.Add(stat);
		}

		// A decision whose event fired the same day under a title that begins with its own is that event's: one line, the event's.
		string Said(List<CWikiRun> runs) => string.Concat(runs.Select(x => x.Text));
		string decisionKind = w.Text("WIKI_ENTRY_DECISION", "Decision"), eventKind = w.Text("WIKI_ENTRY_EVENT", "Event");
		history.RemoveAll(h => h.Kind == decisionKind && history.Any(o => o.Kind == eventKind && o.Hour / 24 == h.Hour / 24
			&& Said(o.Runs).StartsWith(Said(h.Runs), StringComparison.Ordinal)));
		// The history as a timeline: a year a heading, an entry a line - "4 January – Franz Seldte became Armament Minister".
		var section = new CWikiSection(w.Text("WIKI_SECTION_HISTORY", "History"));
		foreach (var year in history.OrderBy(h => h.Hour).GroupBy(h => CWikiRecord.DateOf(h.Hour).Year))
		{
			section.Blocks.Add(new CWikiBlock { Subheading = year.Key.ToString() });
			foreach (var entry in year)
			{
				section.Text(Join(Plain(CWikiWords.DayMonth(w, entry.Hour) + " – "), entry.Runs));
			}
		}
		if (history.Count > 0)
		{
			section.Blocks.Add(new CWikiBlock { Note = w.Text("WIKI_NOTE_EVENTS", "Select an event to read its text.") });
		}
		page.Sections.Add(section);

		// Statistics: industry, men under arms, manpower, technologies.
		void Chart(string key, string english, string unit, IEnumerable<(int Day, long Value)> points, int colour)
		{
			var chart = new CWikiChart { Unit = unit };
			chart.Lines.Add((name, colour));
			chart.Points.AddRange(points.Select(p => (p.Day, new[] { p.Value })));
			if (chart.Points.Count > 1)
			{
				var stat = new CWikiSection(w.Text(key, english));
				stat.Blocks.Add(new CWikiBlock { Chart = chart });
				page.Statistics.Add(stat);
			}
		}
		Chart("WIKI_STAT_IC", "Industrial capacity", "IC", monthly.Select(row => ((int)(months.Hours[row] / 24), (long)months[row, CWikiRecord.C(months, "ic")])), 0);
		Chart("WIKI_STAT_ARMY", "Men under arms", w.Text("WIKI_CHART_MEN", "Men"), army.Select(a => ((int)(a.Hour / 24), a.Men)), 0);
		Chart("WIKI_STAT_MANPOWER", "Manpower pool", w.Text("WIKI_CHART_MEN_AVAILABLE", "Men available"),
			monthly.Select(row => ((int)(months.Hours[row] / 24), (long)months[row, CWikiRecord.C(months, "manpower")])), 1);

		// The economy: its stockpiles a month at a time - supplies, fuel, money - and its resources; when fuel ran out.
		long Goods(int row, string column) => months[row, CWikiRecord.C(months, column)];
		void Stock(string key, string english, params (string Column, string Label, int Colour)[] lines)
		{
			if (monthly.Count < 2)
			{
				return;
			}
			var chart = new CWikiChart { Unit = w.Text(key + "_UNIT", english) };
			foreach (var line in lines)
			{
				chart.Lines.Add((line.Label, line.Colour));
			}
			foreach (int row in monthly)
			{
				chart.Points.Add(((int)(months.Hours[row] / 24), lines.Select(l => Math.Max(0, Goods(row, l.Column))).ToArray()));
			}
			var stat = new CWikiSection(w.Text(key, english));
			stat.Blocks.Add(new CWikiBlock { Chart = chart });
			page.Statistics.Add(stat);
		}
		Stock("WIKI_STAT_STOCKS", "Stockpiles", ("supplies", w.Text("WIKI_GOODS_SUPPLIES", "Supplies"), 0), ("fuel", w.Text("WIKI_GOODS_FUEL", "Fuel"), 1),
			("money", w.Text("WIKI_GOODS_MONEY", "Money"), 2));
		Stock("WIKI_STAT_RESOURCES", "Resources", ("energy", w.Text("WIKI_GOODS_ENERGY", "Energy"), 0), ("metal", w.Text("WIKI_GOODS_METAL", "Metal"), 1),
			("rare_materials", w.Text("WIKI_GOODS_RARE", "Rare materials"), 2), ("crude_oil", w.Text("WIKI_GOODS_OIL", "Crude oil"), 3));
		int dry = monthly.Skip(1).FirstOrDefault(row => Goods(row, "fuel") <= 0 && monthly.TakeWhile(x => x != row).Any(x => Goods(x, "fuel") > 0), -1);
		if (dry >= 0)
		{
			page.Lead.AddRange(Plain(" " + w.Text("WIKI_FUEL_RAN_OUT", "Its fuel ran out in $MONTH$.", ("MONTH", CWikiWords.MonthYear(w, months.Hours[dry])))));
		}

		// Its losses by cause, its army's men, over the game.
		var byCause = r.LossesByCause(new[] { tag }, 0, r.State.TotalHours, r.IsDivision);
		if (byCause.Count > 0)
		{
			var causes = new CWikiTable();
			causes.Columns.AddRange(new[] { (w.Text("WIKI_COL_CAUSE", "Cause"), false), (w.Text("WIKI_COL_MEN", "Men"), true) });
			foreach (var pair in byCause.OrderByDescending(p => p.Value))
			{
				causes.Rows.Add((new List<List<CWikiRun>> { Plain(CWikiWords.Capital(r.CausePhrase(pair.Key))), Plain(CWikiWords.Figure(CWikiRecord.Men(pair.Value))) }, false));
			}
			causes.Rows.Add((new List<List<CWikiRun>> { Plain(w.Text("WIKI_TOTAL", "Total")), Plain(CWikiWords.Figure(byCause.Values.Sum(CWikiRecord.Men))) }, true));
			var stat = new CWikiSection(w.Text("WIKI_STAT_LOSSES_BY_CAUSE", "Losses by cause"));
			stat.Blocks.Add(new CWikiBlock { Table = causes, Note = w.Text("WIKI_NOTE_COUNTRY_CAUSES", "Its divisions' men, war and peace alike.") });
			page.Statistics.Add(stat);
		}
		if (code != 0)
		{
			var tech = technology.Where(CWikiRecord.C(technology, "country"), code)
				.GroupBy(row => OpenHOI3.Sim.CDate.FromDayNumber((int)(technology.Hours[row] / 24)).Year).OrderBy(g => g.Key).ToList();
			if (tech.Count > 0)
			{
				// Each year's research by name and level; and the technologies it was the first in the world to reach a level of.
				var research = new CWikiSection(w.Text("WIKI_STAT_TECH", "Research"));
				research.Text(Plain(string.Join(", ", tech.Select(g => w.Text("WIKI_N_IN_YEAR", "$N$ in $YEAR$", ("N", g.Count().ToString()), ("YEAR", g.Key.ToString())))) + "."));
				var firsts = r.FirstsOf(tag);
				if (firsts.Count > 0)
				{
					research.Text(Plain(w.Text("WIKI_TECH_FIRSTS", "It was the first in the world to research $N$: $LIST$.", ("N", w.Counted(firsts.Count, "WIKI_N_TECH_LEVELS", "technology level", "technology levels")),
						("LIST", string.Join(", ", firsts.Take(12).Select(f => $"{w.Game(f.Technology)} {f.Level}")) + (firsts.Count > 12 ? w.Text("WIKI_AND_MORE", " and more") : "")))));
				}
				foreach (var g in tech)
				{
					research.Blocks.Add(new CWikiBlock { Subheading = g.Key.ToString() });
					research.Text(Plain(string.Join(", ", g.Select(row => $"{w.Game(r.Text(technology[row, CWikiRecord.C(technology, "technology")]))} {technology[row, CWikiRecord.C(technology, "level")]}")) + "."));
				}
				page.Statistics.Add(research);
			}
		}
		return page;
	}

}
