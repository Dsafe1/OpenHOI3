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
			foreach (int row in ministers.Where(CPediaRecord.C(ministers, "country"), code))
			{
				int id = ministers[row, CPediaRecord.C(ministers, "minister")];
				string who = country.Ministers.TryGetValue(id, out var minister) ? minister.Name : $"#{id}";
				history.Add((ministers.Hours[row], w.Text("OHP_ENTRY_GOVERNMENT", "Government"), Plain(w.Text("OHP_BECAME", "$WHO$ became $POST$",
					("WHO", who), ("POST", w.Game(r.Text(ministers[row, CPediaRecord.C(ministers, "post")])))))));
			}
		}

		var monthly = code == 0 ? new List<int>() : months.Where(CPediaRecord.C(months, "country"), code);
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
		};
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_CAPITAL", "Capital"), Value = Province(r, country.Capital) });
		if (!exists)
		{
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_FATE", "Fate"), Value = annexedRow >= 0
				? Join(Plain(w.Text("OHP_ANNEXED_BY_ON", "Annexed by ")), Country(r, r.Text(annexed[annexedRow, CPediaRecord.C(annexed, "by")])),
					Plain(", " + w.Date(annexed.Hours[annexedRow])))
				: Plain(w.Text("OHP_NO_LONGER", "No longer exists")) });
		}
		string head = exists ? Screens.CLobbyText.HeadOfState(country) : "";
		if (head.Length > 0)
		{
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_HEAD", "Head of state"), Value = Plain(head) });
		}
		if (exists)
		{
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_ALLIANCE", "Alliance"), Value = Plain(country.Faction.Length > 0 ? w.Game(country.Faction) : w.Text("OHP_NONE_CAP", "None")) });
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_INDUSTRY", "Industry"), Value = Plain(w.Text("OHP_N_IC", "$N$ IC", ("N", country.TotalIc.ToString()))) });
		}
		if (exists && army.Count > 0)
		{
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_ARMY", "Army"), Value = Plain(w.Text("OHP_N_MEN", "$N$ men", ("N", CPediaWords.Short(army[^1].Men)))) });
		}

		if (!exists)
		{
			page.Lead.AddRange(annexedRow >= 0
				? w.Runs("OHP_COUNTRY_WAS_ANNEXED", "$NAME$ was a country of this playthrough, governed from $CAPITAL$, until $DATE$, when it was annexed by $BY$.",
					("NAME", Bold(name)), ("CAPITAL", Province(r, country.Capital)), ("DATE", Plain(w.Date(annexed.Hours[annexedRow]))),
					("BY", Country(r, r.Text(annexed[annexedRow, CPediaRecord.C(annexed, "by")]))))
				: w.Runs("OHP_COUNTRY_WAS", "$NAME$ was a country of this playthrough, governed from $CAPITAL$; it holds no land now.",
					("NAME", Bold(name)), ("CAPITAL", Province(r, country.Capital))));
		}
		else
		page.Lead.AddRange(w.Runs("OHP_COUNTRY_LEAD", "$NAME$$FACTION$ is governed from $CAPITAL$$HEAD$. ",
			("NAME", Bold(name)), ("FACTION", Plain(country.Faction.Length > 0 ? w.Text("OHP_A_MEMBER_OF", ", a member of the $F$,", ("F", w.Game(country.Faction))) : "")),
			("CAPITAL", Province(r, country.Capital)), ("HEAD", Plain(head.Length > 0 ? w.Text("OHP_WITH_HEAD", " with $HEAD$ as head of state", ("HEAD", head)) : ""))));
		if (exists && monthly.Count > 0 && army.Count > 0)
		{
			page.Lead.AddRange(Plain(w.Text("OHP_COUNTRY_GREW", "It began the game with $IC$ IC and $MEN$ men under arms; by $DATE$ it had $IC2$ IC and $MEN2$ men.",
				("IC", months[monthly[0], CPediaRecord.C(months, "ic")].ToString()), ("MEN", CPediaWords.Short(army[0].Men)), ("DATE", w.Date(r.State.Date)),
				("IC2", country.TotalIc.ToString()), ("MEN2", CPediaWords.Short(army[^1].Men)))));
		}

		// The history, a year a table.
		var section = new CPediaSection(w.Text("OHP_SECTION_HISTORY", "History"));
		foreach (var year in history.OrderBy(h => h.Hour).GroupBy(h => OpenHOI3.Sim.CDate.FromDayNumber((int)(h.Hour / OpenHOI3.Sim.CGameState.HoursPerDay)).Year))
		{
			var table = new CPediaTable();
			table.Columns.AddRange(new[] { ("", false), ("", false), ("", false) });
			foreach (var entry in year)
			{
				var d = OpenHOI3.Sim.CDate.FromDayNumber((int)(entry.Hour / OpenHOI3.Sim.CGameState.HoursPerDay));
				table.Rows.Add((new List<List<CPediaRun>> { Plain($"{d.Day} {w.Month(d.Month)}"), Plain(entry.Kind), entry.Runs }, false));
			}
			section.Blocks.Add(new CPediaBlock { Subheading = year.Key.ToString(), Table = table });
		}
		if (history.Count > 0)
		{
			section.Blocks.Add(new CPediaBlock { Note = w.Text("OHP_NOTE_EVENTS", "An event opens to its text, as its window told it.") });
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
		if (code != 0)
		{
			var tech = technology.Where(CPediaRecord.C(technology, "country"), code)
				.GroupBy(row => OpenHOI3.Sim.CDate.FromDayNumber((int)(technology.Hours[row] / 24)).Year).OrderBy(g => g.Key).ToList();
			if (tech.Count > 0)
			{
				page.Statistics.Add(new CPediaSection(w.Text("OHP_STAT_TECH", "Technologies researched"))
					.Text(Plain(string.Join(", ", tech.Select(g => w.Text("OHP_N_IN_YEAR", "$N$ in $YEAR$", ("N", g.Count().ToString()), ("YEAR", g.Key.ToString())))))));
			}
		}
		return page;
	}

	/// <summary>The game's colour escapes and written line breaks taken out of an event's words.</summary>
	private static string Clean(string text) => System.Text.RegularExpressions.Regex.Replace(text, "§.", "").Replace("\\n", "\n").Trim();
}
