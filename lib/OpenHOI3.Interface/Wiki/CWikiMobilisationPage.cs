using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The mobilisation race (<c>docs/mechanics/wiki.md</c>, section 4, <i>Topics</i>), <c>wiki://topic/mobilisation</c>: when
/// each country's economy reached each law of the economic group beyond the first, in the files' order, and when it first
/// went to war. The group is the files' <c>economic_law</c>, the law it is told by <c>war_economy</c> where the group
/// holds it - the base game's keys - else the group's last. A country with no government (<see cref="CWikiRanking"/>) is
/// not in the race, and the note says which was left out and why.
/// </summary>
public static class CWikiMobilisationPage
{
	/// <summary>The group of laws the race is run in, by its key.</summary>
	public const string Group = "economic_law";

	/// <summary>The law the race is told by, where the group holds it.</summary>
	public const string Mark = "war_economy";

	public static string Title(CWikiWords w) => w.Text("WIKI_TOPIC_MOBILISATION", "Mobilisation race");

	public static CWikiPage? Build(CWikiRecord r, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		bool restricted = access is { FullAccess: false };
		var page = new CWikiPage(CWikiTopics.Address("mobilisation"), Title(w))
		{
			Kind = w.Text("WIKI_KIND_TOPIC", "Article"),		};
		CLawGroup? group = r.State.LawGroups.FirstOrDefault(g => string.Equals(g.Name, Group, StringComparison.OrdinalIgnoreCase));
		if (group is null || group.Laws.Count < 2)
		{
			page.Lead.AddRange(Plain(w.Text("WIKI_MOBILISATION_NO_GROUP", "This game's laws have no economic group ($KEY$), so there is no race to tell.", ("KEY", Group))));
			return page;
		}
		int mark = CWikiLaws.Step(group, Mark) is int m and > 0 ? m : group.Laws.Count - 1;
		string markName = w.Game(group.Laws[mark].Name);

		// Each country that has held land: the day it reached each step - -1 at the start, null never, long.MinValue not known.
		CPlaythroughTable months = r.T("country_month");
		var held = new HashSet<string>();
		var unranked = new SortedSet<string>(StringComparer.Ordinal);
		for (int row = 0; row < months.Count; row++)
		{
			string tag = r.Text(months[row, CWikiRecord.C(months, "country")]);
			if (CWikiRanking.Ranked(r, tag))
			{
				held.Add(tag);
			}
			else
			{
				unranked.Add(tag);
			}
		}
		string leftOut = CWikiRanking.NotCounted(r, unranked);
		var rows = new List<(string Tag, long?[] Reached, long? War)>();
		var forming = new Dictionary<string, long>();
		// Whether a country reached a step by being formed with it.
		bool AtForming(string tag, long? reached) => reached is long v && forming.TryGetValue(tag, out long at) && v == at;
		foreach (CCountry country in r.State.Countries.Where(c => held.Contains(c.Tag.Value)))
		{
			string tag = country.Tag.Value;
			bool full = !restricted || access!.HasFullCountryAccess(tag);
			long horizon = full ? long.MaxValue : access!.KnownUpToHour(tag);
			if (!full && horizon < 0)
			{
				continue;
			}
			var spans = CWikiLaws.Spans(r, country, group.Name);
			if (!full)
			{
				spans = spans.Where(s => s.From < 0 || s.From <= horizon).ToList();
			}
			if (spans.Count == 0)
			{
				continue;
			}
			var reached = new long?[group.Laws.Count];
			for (int step = 1; step < group.Laws.Count; step++)
			{
				// Where the law at the start is not known, it may have stood at this step already: when it was reached cannot be told.
				if (spans[0].Law.Length == 0)
				{
					reached[step] = long.MinValue;
					continue;
				}
				if (spans.FirstOrDefault(span => CWikiLaws.Step(group, span.Law) >= step) is { } span)
				{
					reached[step] = CWikiOffices.FromStart(r, span.From) ? -1 : span.From;
				}
			}
			// A country formed in play held its first law from its forming: one beyond the first it reached by being formed with
			// it, not by mobilising, nor from the start.
			if (CWikiLifetime.Formed(r, country.Tag.Value) is long formedAt and >= 0)
			{
				forming[country.Tag.Value] = formedAt;
			}
			var wars = r.CountryWars(country.Tag.Value);
			long? war = wars.Count == 0 ? null : wars.Min(x => x.Joined < 0 ? -1 : x.Joined);
			if (reached.Skip(1).Any(x => x is not null))
			{
				rows.Add((country.Tag.Value, reached, war));
			}
		}
		if (rows.Count == 0)
		{
			page.Lead.AddRange(Plain(w.Text("WIKI_MOBILISATION_NONE_SINCE", "No country has moved its economy beyond $LAW$ since $START$.", ("LAW", w.Game(group.Laws[0].Name)), ("START", w.Date(r.Began)))));
			return page;
		}
		// Order: by the day each reached the law the race is told by - the start first, never last - then by the steps before.
		long Key(long? x) => x is null ? long.MaxValue : x == long.MinValue ? long.MaxValue - 1 : x.Value;
		rows = rows.OrderBy(x => Key(x.Reached[mark])).ThenBy(x => Key(x.Reached.Skip(1).Where(v => v is not null && v != long.MinValue).DefaultIfEmpty(null).Min()))
			.ThenBy(x => x.Tag, StringComparer.Ordinal).ToList();

		// The lead: how many moved, who was first to the mark, and how many got there before going to war.
		var first = rows.Where(x => x.Reached[mark] is long v && v >= 0 && v != long.MinValue && !AtForming(x.Tag, v)).ToList();
		var atStart = rows.Where(x => x.Reached[mark] == -1).ToList();
		var lead = new List<CWikiRun>();
		lead.AddRange(Plain(w.Text("WIKI_MOBILISATION_LEAD", "This article sets the day each country's economy reached each of the economic laws beyond the first - $LAWS$ - beside the day it first went to war. ",
			("LAWS", List(w, group.Laws.Skip(1).Select(l => Plain(w.Game(l.Name)))).Aggregate("", (s, x) => s + x.Text)))));
		if (atStart.Count > 0)
		{
			lead.AddRange(Plain(w.Text("WIKI_MOBILISATION_AT_START", "$N$ at $LAW$ or beyond from the start. ",
				("N", CWikiWords.Capital(w.Counted(atStart.Count, "WIKI_N_COUNTRIES_WERE", "country was", "countries were"))), ("LAW", markName))));
		}
		if (first.Count > 0)
		{
			var (tag, reached, war) = first[0];
			long day = reached[mark]!.Value;
			lead.AddRange(w.Runs("WIKI_MOBILISATION_FIRST", "$C$ was the first to reach it, on $DATE$$WAR$. ", ("C", Capitalised(Prose(r, tag))), ("DATE", Plain(w.Date(day))),
				("WAR", Plain(Against(w, day, war, prose: true)))));
			// Before its first war, at war, or never at war at all - three counts, not the last counted as the first. Where the
			// day is not known for some, the whole is "at least".
			int never = first.Count(x => x.War is null);
			int beforeWar = first.Count(x => x.War is long wday && wday > x.Reached[mark]!.Value), afterWar = first.Count - beforeWar - never;
			int unknown = rows.Count(x => x.Reached[mark] == long.MinValue);
			string reachedIt = w.Counted(first.Count, "WIKI_N_COUNTRIES_HAVE", "country has", "countries have");
			if (unknown > 0)
			{
				reachedIt = w.Text("WIKI_AT_LEAST", "at least $N$", ("N", reachedIt));
			}
			lead.AddRange(Plain(never > 0
				? w.Text("WIKI_MOBILISATION_COUNT_NEVER_SINCE", "Since $START$, $N$ reached it: $B$ before going to war, $A$ at war, and $P$ without ever having been at war.",
					("START", w.Date(r.Began)), ("N", reachedIt), ("B", w.CountNone(beforeWar)), ("A", w.CountNone(afterWar)), ("P", w.CountNone(never)))
				: w.Text("WIKI_MOBILISATION_COUNT_SINCE", "Since $START$, $N$ reached it, $B$ before going to war and $A$ at war.",
					("START", w.Date(r.Began)), ("N", reachedIt), ("B", w.CountNone(beforeWar)), ("A", w.CountNone(afterWar)))));
		}
		page.Lead.AddRange(lead);

		var table = new CWikiTable { Sortable = true, Cap = 25 };
		table.Columns.Add((w.Text("WIKI_COL_COUNTRY", "Country"), false));
		for (int step = 1; step < group.Laws.Count; step++)
		{
			table.Columns.Add((w.Game(group.Laws[step].Name), false));
		}
		table.Columns.Add((w.Text("WIKI_COL_FIRST_WAR", "First war"), false));
		table.Columns.Add((w.Text("WIKI_COL_MARK_BEFORE_WAR", "$LAW$ and war", ("LAW", markName)), false));
		foreach (var (tag, reached, war) in rows)
		{
			var cells = new List<List<CWikiRun>> { Country(r, tag) };
			var keys = new List<IComparable> { r.Country(tag) };
			for (int step = 1; step < group.Laws.Count; step++)
			{
				cells.Add(Plain(AtForming(tag, reached[step]) ? w.Text("WIKI_MOBILISATION_FORMED_CELL", "Formed $DATE$", ("DATE", w.ShortDate(reached[step]!.Value))) : Cell(r, reached[step])));
				keys.Add(Key(reached[step]));
			}
			cells.Add(Plain(war is null ? "–" : war < 0 ? w.Text("WIKI_START_CAP", "Start") : w.ShortDate(war.Value)));
			keys.Add(war ?? long.MaxValue);
			string gap = reached[mark] is long v && v >= 0 && v != long.MinValue && !AtForming(tag, v) && war is long d && d >= 0 && !CWikiOffices.FromStart(r, d) ? Against(w, v, d, prose: false) : "–";
			cells.Add(Plain(gap));
			keys.Add(reached[mark] is long v2 && v2 >= 0 && v2 != long.MinValue && !AtForming(tag, v2) && war is long d2 && d2 >= 0 ? (d2 - v2) / OpenHOI3.Sim.CGameState.HoursPerDay : long.MinValue);
			table.Rows.Add((cells, false));
			table.Keys.Add(keys.ToArray());
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_MOBILISATION", "The race"));
		section.Blocks.Add(new CWikiBlock
		{
			Table = table,
			// How the table reads, behind a "[?]"; a country left out, printed.
			Hint = w.Text("WIKI_NOTE_MOBILISATION", "The day each country first held each law or one after it in the group's order; Start, held as the record began; Formed, held from the day a country formed in play came into being; a dash, never; \"?\", not known, the record having been begun before it kept which law an adoption replaced. The last column: how many days before its first war it reached $LAW$, or after it.", ("LAW", markName)),
			Note = leftOut.Length > 0 ? leftOut.TrimStart() : null,
		});
		page.Sections.Add(section);
		return page;
	}

	/// <summary>A day reached as a cell gives it: "Start", a day, "–" never, "?" not known.</summary>
	private static string Cell(CWikiRecord r, long? reached) => reached switch
	{
		null => "–",
		long.MinValue => "?",
		-1 => r.Words.Text("WIKI_START_CAP", "Start"),
		_ => r.Words.ShortDate(reached.Value),
	};

	/// <summary>How a day stands to the first war: ", 41 days before its first war", "the day its first war began", ", 12 days after"; empty for none.</summary>
	private static string Against(CWikiWords w, long day, long? war, bool prose)
	{
		if (war is not long d || d < 0)
		{
			return prose && war is null ? w.Text("WIKI_MOBILISATION_NO_WAR", ", though it has not been at war") : "";
		}
		long days = d / OpenHOI3.Sim.CGameState.HoursPerDay - day / OpenHOI3.Sim.CGameState.HoursPerDay;
		if (prose)
		{
			return days == 0 ? w.Text("WIKI_MOBILISATION_SAME_DAY", ", the day it first went to war")
				: days > 0 ? w.Text("WIKI_MOBILISATION_BEFORE", ", $N$ before its first war", ("N", w.Counted(days, "WIKI_N_DAYS", "day", "days")))
				: w.Text("WIKI_MOBILISATION_AFTER", ", $N$ after its first war began", ("N", w.Counted(-days, "WIKI_N_DAYS", "day", "days")));
		}
		return days == 0 ? w.Text("WIKI_SAME_DAY", "Same day")
			: days > 0 ? w.Text("WIKI_N_BEFORE", "$N$ before", ("N", w.Counted(days, "WIKI_N_DAYS", "day", "days")))
			: w.Text("WIKI_N_AFTER", "$N$ after", ("N", w.Counted(-days, "WIKI_N_DAYS", "day", "days")));
	}
}
