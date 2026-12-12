using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The neutrals (<c>docs/mechanics/wiki.md</c>, section 4, <i>Topics</i>), <c>wiki://topic/neutrals</c>: of the countries that
/// have held land, those never at war - in no war's sides, as the record told them joining and the game holds them - with
/// their alliance and their neutrality in the first and last month counted; the last still at peace; and the day each of the
/// others first went to war. A country with no government (<see cref="CWikiRanking"/>) is not counted, and the note says
/// which was left out and why.
/// </summary>
public static class CWikiNeutralsPage
{
	public static string Title(CWikiWords w) => w.Text("WIKI_TOPIC_NEUTRALS", "Neutral countries");

	public static CWikiPage Build(CWikiRecord r)
	{
		CWikiWords w = r.Words;
		var page = new CWikiPage(CWikiTopics.Address("neutrals"), Title(w))
		{
			Kind = w.Text("WIKI_KIND_TOPIC", "Article"),		};
		CPlaythroughTable months = r.T("country_month");
		// Each country that held land in a month counted: its first and last month's rows.
		var span = new Dictionary<string, (int First, int Last)>(StringComparer.Ordinal);
		var unranked = new SortedSet<string>(StringComparer.Ordinal);
		for (int row = 0; row < months.Count; row++)
		{
			string tag = r.Text(months[row, CWikiRecord.C(months, "country")]);
			if (!CWikiRanking.Ranked(r, tag))
			{
				unranked.Add(tag);
				continue;
			}
			span[tag] = span.TryGetValue(tag, out var s) ? (s.First, row) : (row, row);
		}
		// Who was left out, and why.
		string leftOut = CWikiRanking.NotCounted(r, unranked);
		var peace = new List<string>();
		var entered = new List<(string Tag, long Hour, int War)>();
		foreach (string tag in span.Keys)
		{
			var wars = r.CountryWars(tag);
			if (wars.Count == 0)
			{
				peace.Add(tag);
			}
			else
			{
				var firstWar = wars.OrderBy(x => x.Joined).ThenBy(x => x.War).First();
				entered.Add((tag, firstWar.Joined, firstWar.War));
			}
		}
		// Its land and its alliance as the record read holds them: now, or as of a past day the Wiki's fog of war shows the
		// page at (wiki.md, section 10) - never the game's of today under a dated page.
		bool Holds(string tag) => CWikiAsOf.HoldsLand(r, tag);
		peace = peace.OrderBy(t => Holds(t) ? 0 : 1).ThenBy(t => r.Country(t), StringComparer.Ordinal).ToList();
		entered = entered.OrderBy(e => e.Hour).ThenBy(e => r.Country(e.Tag), StringComparer.Ordinal).ToList();
		var standing = peace.Where(Holds).ToList();

		// The lead: how many have kept out of every war, and the last at peace.
		var lead = new List<CWikiRun>();
		lead.AddRange(Plain(w.Text(unranked.Count == 0 ? "WIKI_NEUTRALS_LEAD_SINCE" : "WIKI_NEUTRALS_LEAD_GOVERNED_SINCE", unranked.Count == 0
				? "Of the $N$ that have held land since $START$, $P$ never been at war. "
				: "Of the $N$ that have held land and had a government since $START$, $P$ never been at war. ",
			("START", w.Date(r.Began)),
			("N", w.Counted(span.Count, "WIKI_N_COUNTRIES", "country", "countries")),
			("P", peace.Count == 1 ? w.Text("WIKI_NEUTRALS_ONE_HAS", "one has") : w.Text("WIKI_NEUTRALS_N_HAVE", "$N$ have", ("N", w.CountNone(peace.Count)))))));
		if (standing.Count == 1)
		{
			lead.AddRange(w.Runs("WIKI_NEUTRALS_LAST_ONE", "$C$ is the last country still holding land that has never gone to war.", ("C", Prose(r, standing[0]))));
		}
		else if (standing.Count == 0 && entered.Count > 0 && entered[^1].Hour >= 0)
		{
			var last = entered[^1];
			lead.AddRange(w.Runs("WIKI_NEUTRALS_LAST_FELL", "The last to keep out of war was $C$, until $DATE$, when it entered the $WAR$.", ("C", Prose(r, last.Tag)),
				("DATE", Plain(w.Date(last.Hour))), ("WAR", War(r, last.War))));
		}
		page.Lead.AddRange(lead);

		// Those at peace: alliance, neutrality in the first and last month counted, and whether they hold land now.
		if (peace.Count > 0)
		{
			// Thousandths of a point to the nearest tenth, a half up.
			var table = new CWikiTable { Sortable = true, Cap = 25 };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_COUNTRY", "Country"), false), (w.Text("WIKI_COL_ALLIANCE", "Alliance"), false),
				(w.Text("WIKI_COL_NEUTRALITY_FROM", "Neutrality, $DATE$", ("DATE", CWikiWords.MonthYear(w, months.Hours[0]))), true),
				(w.Text("WIKI_COL_NEUTRALITY_LAST", "Neutrality, last month"), true), (w.Text("WIKI_COL_STATUS", "Status"), false) });
			foreach (string tag in peace)
			{
				var country = r.State.Country(new CCountryTag(tag));
				string faction = country is null ? "" : CWikiAsOf.Faction(r, country);
				string alliance = faction.Length > 0 ? w.Game(faction) : "–";
				(int first, int last) = span[tag];
				bool fromFirst = months.Hours[first] == months.Hours[0];
				long n0 = months[first, CWikiRecord.C(months, "neutrality")], n1 = months[last, CWikiRecord.C(months, "neutrality")];
				string status = Holds(tag) ? w.Text("WIKI_STATUS_HOLDS_LAND", "Holds land") : w.Text("WIKI_STATUS_GONE", "Holds no land");
				table.Rows.Add((new List<List<CWikiRun>> { Country(r, tag), Plain(alliance), Plain(fromFirst ? CWikiWords.Tenths(n0) : "–"),
					Plain(CWikiWords.Tenths(n1) + " (" + CWikiWords.MonthYear(w, months.Hours[last]) + ")"), Plain(status) }, false));
				table.Keys.Add(new IComparable[] { r.Country(tag), alliance, fromFirst ? n0 : -1, n1, status });
			}
			var section = new CWikiSection(w.Text("WIKI_SECTION_NEVER_AT_WAR", "Never at war"));
			// How it is counted, behind a "[?]"; a country left out, printed.
			section.Blocks.Add(new CWikiBlock
			{
				Table = table,
				Hint = w.Text("WIKI_NOTE_NEUTRALS", "Never at war: in no war's sides, as the record told countries joining and the game holds them. Neutrality on the first of the month, to a tenth of a point."),
				Note = leftOut.Length > 0 ? leftOut.TrimStart() : null,
			});
			page.Sections.Add(section);
		}

		// The others: the day each first went to war, in order.
		if (entered.Count > 0)
		{
			var table = new CWikiTable { Sortable = true, Cap = 25 };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_COUNTRY", "Country"), false), (w.Text("WIKI_COL_FIRST_WAR", "First war"), false),
				(w.Text("WIKI_COL_WAR", "War"), false) });
			foreach (var (tag, hour, war) in entered)
			{
				table.Rows.Add((new List<List<CWikiRun>> { Country(r, tag), Plain(hour < 0 ? w.Text("WIKI_AT_WAR_AT_START", "At war at the start") : w.ShortDate(hour)), War(r, war) }, false));
				table.Keys.Add(new IComparable[] { r.Country(tag), hour, r.WarName(war) });
			}
			var section = new CWikiSection(w.Text("WIKI_SECTION_ENDS_OF_NEUTRALITY", "Into the war"));
			section.Text(Plain(w.Text("WIKI_ENDS_OF_NEUTRALITY", "The day each of the others first went to war, the earliest first.")));
			section.Blocks.Add(new CWikiBlock { Table = table, Note = peace.Count == 0 && leftOut.Length > 0 ? leftOut.TrimStart() : null });
			page.Sections.Add(section);
		}
		return page;
	}
}
