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

	/// <summary>A group's laws in turn for a country, the first held from the start; empty where it holds none of the group.</summary>
	public static List<CSpan> Spans(CWikiRecord r, CCountry country, string group)
	{
		CPlaythroughTable laws = r.T("law");
		int code = r.Record.Texts.Find(country.Tag.Value);
		var rows = code == 0 ? new List<int>()
			: laws.Where(CWikiRecord.C(laws, "country"), code).Where(row => string.Equals(r.Text(laws[row, CWikiRecord.C(laws, "group")]), group, StringComparison.OrdinalIgnoreCase)).ToList();
		var spans = new List<CSpan>();
		if (rows.Count == 0)
		{
			// As of a past day with no adoption by then: what the first adoption after it replaced, not known where it keeps none.
			if (CWikiAsOf.Unchanged(r, "law", "country", code, "from",
				(t, row) => string.Equals(r.Text(t[row, CWikiRecord.C(t, "group")]), group, StringComparison.OrdinalIgnoreCase)) is { } then)
			{
				spans.Add(new CSpan(then != 0 ? r.Text(then) : "", -1, -1));
			}
			else if (country.Laws.TryGetValue(group, out CLaw? law))
			{
				spans.Add(new CSpan(law.Name, -1, -1));
			}
			return spans;
		}
		int before = laws[rows[0], CWikiRecord.C(laws, "from")];
		spans.Add(new CSpan(before != 0 ? r.Text(before) : "", -1, laws.Hours[rows[0]]));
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
		var table = new CWikiTable();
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
		}
		if (table.Rows.Count == 0)
		{
			return;
		}
		string subject = r.TakesThe(country.Tag.Value) ? CWikiWords.Capital(w.Text("WIKI_THE", "the")) + " " + r.Country(country.Tag.Value) : r.Country(country.Tag.Value);
		var section = new CWikiSection(w.Text("WIKI_SECTION_LAWS", "Laws"));
		// A country no longer in being is told in the past: "Poland changed its laws 20 times".
		bool exists = CWikiCountryPage.Exists(r, country.Tag.Value);
		section.Text(Join(Plain(changed == 0
				? exists ? w.Text("WIKI_LAWS_NONE_CHANGED", "$NAME$ has kept the laws it held at the start. ", ("NAME", subject))
					: w.Text("WIKI_LAWS_NONE_CHANGED_PAST", "$NAME$ kept the laws it held at the start. ", ("NAME", subject))
				: exists ? w.Text("WIKI_LAWS_CHANGED", "$NAME$ has changed its laws $N$ in this playthrough. ", ("NAME", subject), ("N", w.Times(changed)))
					: w.Text("WIKI_LAWS_CHANGED_PAST", "$NAME$ changed its laws $N$ in this playthrough. ", ("NAME", subject), ("N", w.Times(changed)))),
			Plain(w.Text("WIKI_LAWS_SEE_RACE", "How its economy's mobilisation stood beside the world's is in ")),
			new List<CWikiRun> { new(CWikiMobilisationPage.Title(w), CWikiTopics.Address("mobilisation")) }, Plain(".")));
		section.Blocks.Add(new CWikiBlock
		{
			Table = table,
			Note = unknown ? w.Text("WIKI_NOTE_LAWS_UNKNOWN", "A law in force as the record began is not in this record where it changed, the record having been begun before it kept which law an adoption replaced.") : null,
		});
		page.Sections.Add(section);
	}

	/// <summary>Whether a country holds land, or held some in a month the record counted: one never formed has no laws or cabinets to tell.</summary>
	public static bool HeldLand(CWikiRecord r, CCountry country)
	{
		if (CCountryLists.OwnedCount(r.State, country.Tag) > 0)
		{
			return true;
		}
		int code = r.Record.Texts.Find(country.Tag.Value);
		CPlaythroughTable months = r.T("country_month");
		return code != 0 && months.Where(CWikiRecord.C(months, "country"), code).Count > 0;
	}
}
