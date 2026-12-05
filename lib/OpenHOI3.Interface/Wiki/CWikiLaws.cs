using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A country's laws over time (<c>docs/mechanics/wiki.md</c>, section 4, <i>Laws</i>): each group's laws in turn, from the
/// record's <c>law</c> rows - each an adoption, with the law it replaced - and the law in force now; and the country page's
/// section of them. The law in force as the record began is the one the first adoption replaced; a save recorded before 4
/// December 2026 keeps no such column, and there it is not known for a group whose law changed.
/// </summary>
public static class CWikiLaws
{
	/// <summary>A law in force: its key (empty where not known), from when (-1 the start), until when (-1 still).</summary>
	public sealed record CSpan(string Law, long From, long To);

	/// <summary>
	/// A group's laws in turn for a country, the first held from the start - or from its forming, for a country formed in
	/// play (<see cref="CWikiLifetime"/>) - then those it adopted while it stood; empty where it holds none of the group.
	/// What a country formed in play was formed with is its first law, not an adoption; and the game's changes of the tag's
	/// laws before its forming or after its annexation are none of its own.
	/// </summary>
	public static List<CSpan> Spans(CWikiRecord r, CCountry country, string group)
	{
		CPlaythroughTable laws = r.T("law");
		string tag = country.Tag.Value;
		int code = r.Record.Texts.Find(tag);
		var all = code == 0 ? new List<int>()
			: laws.Where(CWikiRecord.C(laws, "country"), code).Where(row => string.Equals(r.Text(laws[row, CWikiRecord.C(laws, "group")]), group, StringComparison.OrdinalIgnoreCase)).ToList();
		var rows = all.Where(row => CWikiLifetime.Own(r, tag, laws.Hours[row])).ToList();
		long formed = CWikiLifetime.Formed(r, tag), look = CWikiLifetime.FormingLook(r, tag);
		var spans = new List<CSpan>();
		// The first law: for a country formed in play, the one it was formed with - the last written by its forming's look;
		// else what its first adoption replaced; with none, what the first change after its annexation replaced; as of a past
		// day with no change by then, what the first change after it replaced, not known where it keeps none; else the law in
		// force.
		int formedWith = formed < 0 ? -1 : all.LastOrDefault(row => laws.Hours[row] <= look, -1);
		int after = all.FirstOrDefault(row => laws.Hours[row] > look && !CWikiLifetime.Own(r, tag, laws.Hours[row]), -1);
		int? first = formedWith >= 0 ? laws[formedWith, CWikiRecord.C(laws, "law")] : rows.Count > 0 ? laws[rows[0], CWikiRecord.C(laws, "from")]
			: after >= 0 ? laws[after, CWikiRecord.C(laws, "from")]
			: CWikiAsOf.Unchanged(r, "law", "country", code, "from",
				(t, row) => string.Equals(r.Text(t[row, CWikiRecord.C(t, "group")]), group, StringComparison.OrdinalIgnoreCase));
		long firstTo = rows.Count > 0 ? laws.Hours[rows[0]] : -1;
		if (first is { } then)
		{
			spans.Add(new CSpan(then != 0 ? r.Text(then) : "", formed, firstTo));
		}
		else if (country.Laws.TryGetValue(group, out CLaw? law))
		{
			spans.Add(new CSpan(law.Name, formed, firstTo));
		}
		for (int i = 0; i < rows.Count; i++)
		{
			spans.Add(new CSpan(r.Text(laws[rows[i], CWikiRecord.C(laws, "law")]), laws.Hours[rows[i]], i + 1 < rows.Count ? laws.Hours[rows[i + 1]] : -1));
		}
		return spans;
	}

	/// <summary>A law's place in its group, in the files' order; -1 for one the group does not hold or a key not known.</summary>
	public static int Step(CLawGroup group, string law) => group.Laws.FindIndex(l => string.Equals(l.Name, law, StringComparison.OrdinalIgnoreCase));

	/// <summary>
	/// The country page's section of laws: a row a group in the files' order - the law in force and since when, and those
	/// before it with the day each gave way - and a link to the mobilisation race. Nothing for a country that holds no law.
	/// </summary>
	public static void Add(CWikiRecord r, CWikiPage page, CCountry country)
	{
		CWikiWords w = r.Words;
		if (!HeldLand(r, country))
		{
			return;
		}
		// Drawn as a gallery: a box a group, the law longest in force first.
		CWikiGallery gallery = CWikiGalleries.Laws();
		var since = new List<long>();
		long ended = CWikiLifetime.Ended(r, country.Tag.Value);
		var table = new CWikiTable { Gallery = gallery };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_LAW_GROUP", "Group"), false), (w.Text("WIKI_COL_LAW_NOW", "In force"), false), (w.Text("WIKI_COL_SINCE", "Since"), false),
			(w.Text("WIKI_COL_LAW_BEFORE", "Before it"), false) });
		bool unknown = false;
		int changed = 0;
		foreach (CLawGroup group in r.State.LawGroups)
		{
			var spans = Spans(r, country, group.Name);
			if (spans.Count == 0)
			{
				continue;
			}
			CSpan now = spans[^1];
			changed += spans.Count - 1;
			var before = new List<CWikiRun>();
			for (int i = spans.Count - 2; i >= 0; i--)
			{
				if (before.Count > 0)
				{
					before.Add(CWikiRun.Plain("; "));
				}
				if (spans[i].Law.Length == 0)
				{
					unknown = true;
					before.Add(new CWikiRun(w.Text("WIKI_LAW_NOT_RECORDED", "not recorded"), Muted: true));
				}
				else
				{
					before.Add(CWikiRun.Plain(w.Game(spans[i].Law)));
				}
				before.Add(new CWikiRun(" " + w.Text("WIKI_LAW_UNTIL", "(to $DATE$)", ("DATE", w.ShortDate(spans[i].To))), Muted: true));
			}
			// As of a past day, the law in force before an adoption that kept none it replaced is not known.
			unknown |= now.Law.Length == 0;
			table.Rows.Add((new List<List<CWikiRun>> { Plain(w.Game(group.Name)),
				now.Law.Length == 0 ? new List<CWikiRun> { new(w.Text("WIKI_NOT_RECORDED", "Not recorded"), Muted: true) } : Plain(w.Game(now.Law)),
				Plain(CWikiOffices.FromCell(r, now.From)),
				before.Count > 0 ? before : Plain("–") }, false));
			gallery.Boxes.Add(CWikiGalleries.Law(r, group, spans, ended));
			since.Add(CWikiGalleries.Key(r, now.From));
		}
		if (table.Rows.Count == 0)
		{
			return;
		}
		gallery.OrderBy(since);
		string subject = r.TakesThe(country.Tag.Value) ? CWikiWords.Capital(w.Text("WIKI_THE", "the")) + " " + r.Country(country.Tag.Value) : r.Country(country.Tag.Value);
		var section = new CWikiSection(w.Text("WIKI_SECTION_LAWS", "Laws"));
		// Over the country's own life in the record, to the page's day: "Between 1 January 1936 and today, Germany has changed
		// its laws four times." From its forming, for one formed in play: "Between 26 March 1939 and today, Slovakia has not
		// changed the laws it was formed with." A country no longer in being, or a past day's page, is told in the past, to
		// its annexation where it was annexed: "Between 1 January 1936 and 25 June 1940, France changed its laws twice." The
		// count is of its adoptions while it stood, every group's together.
		long formedAt = CWikiLifetime.Formed(r, country.Tag.Value);
		bool exists = CWikiCountryPage.Exists(r, country.Tag.Value), formed = formedAt >= 0;
		bool present = exists && !r.Past;
		string began = w.Date(Math.Max(r.Began, formedAt)),
			until = ended >= 0 ? w.Date(ended) : r.Past ? w.Date(r.Now) : w.Text("WIKI_TODAY_LOWER", "today");
		(string Key, string English) lead = changed == 0
			? formed
				? present ? ("WIKI_LAWS_NONE_CHANGED_FORMED", "Between $FROM$ and $TO$, $NAME$ has not changed the laws it was formed with. ")
					: ("WIKI_LAWS_NONE_CHANGED_FORMED_PAST", "Between $FROM$ and $TO$, $NAME$ did not change the laws it was formed with. ")
				: present ? ("WIKI_LAWS_NONE_CHANGED", "Between $FROM$ and $TO$, $NAME$ has not changed its laws. ")
				: ("WIKI_LAWS_NONE_CHANGED_PAST", "Between $FROM$ and $TO$, $NAME$ did not change its laws. ")
			: present ? ("WIKI_LAWS_CHANGED", "Between $FROM$ and $TO$, $NAME$ has changed its laws $N$. ")
			: ("WIKI_LAWS_CHANGED_PAST", "Between $FROM$ and $TO$, $NAME$ changed its laws $N$. ");
		section.Text(Join(Plain(w.Text(lead.Key, lead.English, ("FROM", began), ("TO", until), ("NAME", subject), ("N", w.Times(changed)))),
			Plain(w.Text("WIKI_LAWS_SEE_RACE", "For how its economy's mobilisation stood beside the world's, see ")),
			new List<CWikiRun> { new(CWikiMobilisationPage.Title(w), CWikiTopics.Address("mobilisation")) }, Plain(".")));
		section.Blocks.Add(new CWikiBlock
		{
			Table = table,
			Note = unknown ? w.Text("WIKI_NOTE_LAWS_UNKNOWN", "A law in force as the record began is not in this record where it changed, the record having been begun before it kept which law an adoption replaced.") : null,
		});
		page.Sections.Add(section);
	}

	/// <summary>
	/// Whether a country holds land, or held some in a month the record counted: one never formed has no laws or cabinets to
	/// tell. As of a past day, from the record cut there alone: the land it owned on the day, or a month counted by then.
	/// </summary>
	public static bool HeldLand(CWikiRecord r, CCountry country)
	{
		if (r.Past ? CWikiAsOf.OwnedLand(r, country.Tag.Value) : CCountryLists.OwnedCount(r.State, country.Tag) > 0)
		{
			return true;
		}
		int code = r.Record.Texts.Find(country.Tag.Value);
		CPlaythroughTable months = r.T("country_month");
		return code != 0 && months.Where(CWikiRecord.C(months, "country"), code).Count > 0;
	}
}
