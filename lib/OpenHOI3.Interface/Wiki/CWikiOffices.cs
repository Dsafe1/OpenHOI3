using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A country's posts and who held them (<c>docs/mechanics/wiki.md</c>, section 4, <i>Offices and cabinets</i>): each
/// post's terms in order, from the record's <c>minister</c> rows - each a taking of the post, with the one it was taken
/// from - and the government as it stands. Who held a post as the record began is the one the first taking was taken from;
/// a save recorded before 4 December 2026 keeps no such column, and there the start's holder of a post that changed hands
/// is not known and is left out.
/// </summary>
public static class CWikiOffices
{
	/// <summary>A post's page, <c>wiki://office/GER-armament_minister</c>.</summary>
	public static CWikiAddress Address(string tag, string post) => new(EWikiKind.Office, $"{tag}-{post}");

	/// <summary>A post as a link to its page, named as the game names it.</summary>
	public static List<CWikiRun> Link(CWikiRecord r, string tag, string post) => new() { new CWikiRun(r.Words.Game(post), Address(tag, post)) };

	/// <summary>The country and post an office page's id names, "GER-armament_minister"; null where it names none.</summary>
	public static (CCountry Country, string Post)? Find(CWikiRecord r, string id)
	{
		int dash = id.IndexOf('-');
		if (dash <= 0 || dash == id.Length - 1 || r.State.Country(new CCountryTag(id[..dash].ToUpperInvariant())) is not { } country)
		{
			return null;
		}
		string post = id[(dash + 1)..];
		string? known = Posts(r, country).FirstOrDefault(p => string.Equals(p, post, StringComparison.OrdinalIgnoreCase));
		return known is null ? null : (country, known);
	}

	/// <summary>
	/// A country's posts in the order the files declare them (<c>common/government_positions.txt</c>), each one it holds
	/// or the record saw filled; a post the files do not declare after them, in the order the record first saw it.
	/// </summary>
	public static List<string> Posts(CWikiRecord r, CCountry country)
	{
		var posts = new List<string>();
		foreach (var position in r.State.GovernmentPositions)
		{
			posts.Add(position.Name);
		}
		CPlaythroughTable ministers = r.T("minister");
		int code = r.Record.Texts.Find(country.Tag.Value);
		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string post in country.Government.Keys)
		{
			seen.Add(post);
		}
		if (code != 0)
		{
			foreach (int row in ministers.Where(CWikiRecord.C(ministers, "country"), code))
			{
				seen.Add(r.Text(ministers[row, CWikiRecord.C(ministers, "post")]));
			}
		}
		var known = posts.Where(seen.Contains).ToList();
		known.AddRange(seen.Where(post => !posts.Contains(post, StringComparer.OrdinalIgnoreCase)).OrderBy(post => post, StringComparer.Ordinal));
		return known;
	}

	/// <summary>
	/// A post's terms in order: the holder as the record began, where the record knows him, then each taking of it until the
	/// next, the last open while its holder holds it. A taking that left it empty is no term. A country formed in play begins
	/// its first term at its forming (<see cref="CWikiRecord.Formed"/>); a country annexed ends its last at its annexation,
	/// and a taking the game made of a post after that - it keeps a government for a country gone - is none of its terms.
	/// </summary>
	public static List<CWikiTerm> Holders(CWikiRecord r, CCountry country, string post)
	{
		CPlaythroughTable ministers = r.T("minister");
		int code = r.Record.Texts.Find(country.Tag.Value);
		var all = code == 0 ? new List<int>()
			: ministers.Where(CWikiRecord.C(ministers, "country"), code).Where(row => string.Equals(r.Text(ministers[row, CWikiRecord.C(ministers, "post")]), post,
				StringComparison.OrdinalIgnoreCase)).ToList();
		var terms = new List<CWikiTerm>();
		long end = Ended(r, country, code), formed = r.Formed(country.Tag.Value);
		// Only the takings while the country stood.
		var rows = all.Where(row => (formed < 0 || ministers.Hours[row] >= formed) && (end < 0 || ministers.Hours[row] < end)).ToList();
		int minister = CWikiRecord.C(ministers, "minister"), fromColumn = CWikiRecord.C(ministers, "from");
		if (rows.Count == 0)
		{
			// The holder through the whole of it: the last taken before it was formed, else the one the first taking after its
			// annexation replaced; as of a past day with no taking by then, the one the first taking after it replaced; else
			// the government's own, none where the record keeps none.
			int before = all.LastOrDefault(row => formed >= 0 && ministers.Hours[row] < formed, -1), after = all.FirstOrDefault(row => end >= 0 && ministers.Hours[row] >= end, -1);
			int? held = before >= 0 ? ministers[before, minister] : after >= 0 ? ministers[after, fromColumn]
				: CWikiAsOf.Unchanged(r, "minister", "country", code, "from",
					(t, row) => string.Equals(r.Text(t[row, CWikiRecord.C(t, "post")]), post, StringComparison.OrdinalIgnoreCase));
			if (held is { } then)
			{
				if (then != 0)
				{
					terms.Add(new CWikiTerm(then, formed, end));
				}
			}
			else if (country.Government.TryGetValue(post, out CMinister? holder))
			{
				terms.Add(new CWikiTerm(holder.Id, formed, end));
			}
			return terms;
		}
		int first = ministers[rows[0], fromColumn];
		if (first != 0 && (formed < 0 || ministers.Hours[rows[0]] > formed))
		{
			terms.Add(new CWikiTerm(first, formed, ministers.Hours[rows[0]]));
		}
		for (int i = 0; i < rows.Count; i++)
		{
			int taken = ministers[rows[i], minister];
			if (taken != 0)
			{
				terms.Add(new CWikiTerm(taken, ministers.Hours[rows[i]], i + 1 < rows.Count ? ministers.Hours[rows[i + 1]] : end));
			}
		}
		return terms;
	}

	/// <summary>
	/// Whether a term is its post's first known from the beginning: held as the record began, or from the day its country
	/// was formed - so that nobody is missing before it.
	/// </summary>
	public static bool FirstKnown(CWikiRecord r, CCountry country, CWikiTerm term) =>
		FromStart(r, term.From) || term.From == r.Formed(country.Tag.Value);

	/// <summary>Whether the record knows who held a post as it began: the post never changed hands, or its first taking says from whom.</summary>
	public static bool StartKnown(CWikiRecord r, CCountry country, string post)
	{
		var terms = Holders(r, country, post);
		return terms.Count > 0 && FirstKnown(r, country, terms[0]);
	}

	/// <summary>The hour a country's government ended - its annexation, where it is gone - or -1 while it goes on.</summary>
	public static long Ended(CWikiRecord r, CCountry country, int code)
	{
		if (code == 0 || CCountryLists.OwnedCount(r.State, country.Tag) > 0)
		{
			return -1;
		}
		CPlaythroughTable annexed = r.T("annexed");
		int row = annexed.Where(CWikiRecord.C(annexed, "country"), code).LastOrDefault(-1);
		return row >= 0 ? annexed.Hours[row] : -1;
	}

	/// <summary>Whether a term began as the record began, or in its first day, which the game's own first days fill.</summary>
	public static bool FromStart(CWikiRecord r, long from) => from < 0 || r.AtStart(from);

	/// <summary>A term's days, from the day it began to the day it ended or today; null for one held as the record began.</summary>
	public static long? Days(CWikiRecord r, CWikiTerm term) => FromStart(r, term.From) ? null
		: (term.To < 0 ? r.Now : term.To) / OpenHOI3.Sim.CGameState.HoursPerDay - term.From / OpenHOI3.Sim.CGameState.HoursPerDay;

	/// <summary>A term's start in a table's cell: "Start", or the day.</summary>
	public static string FromCell(CWikiRecord r, long from) => FromStart(r, from) ? r.Words.Text("WIKI_START_CAP", "Start") : r.Words.ShortDate(from);

	/// <summary>A term's end in a table's cell: "Incumbent", or the day.</summary>
	public static string ToCell(CWikiRecord r, long to) => to < 0 ? r.Words.Text("WIKI_INCUMBENT", "Incumbent") : r.Words.ShortDate(to);

	/// <summary>A term as running text gives it: "since the start", "since 3 May 1940", "from the start to 9 May 1940", "3 May 1940 – 9 May 1941".</summary>
	public static string Term(CWikiRecord r, long from, long to)
	{
		CWikiWords w = r.Words;
		return FromStart(r, from)
			? to < 0 ? w.Text("WIKI_SINCE_THE_START_LOWER", "since the start") : w.Text("WIKI_FROM_THE_START_TO_LOWER", "from the start to $DATE$", ("DATE", w.Date(to)))
			: to < 0 ? w.Text("WIKI_SINCE_DATE", "since $DATE$", ("DATE", w.Date(from)))
			: w.Text("WIKI_FROM_DATE_TO_DATE", "from $FROM$ to $TO$", ("FROM", w.Date(from)), ("TO", w.Date(to)));
	}

	/// <summary>A post's name with its country, as a title gives it: "Armament Minister of Germany", "Head of State of the United Kingdom".</summary>
	public static string Title(CWikiRecord r, string tag, string post) => r.Words.Text("WIKI_OFFICE_TITLE", "$POST$ of $COUNTRY$", ("POST", r.Words.Game(post)),
		("COUNTRY", (r.TakesThe(tag) ? r.Words.Text("WIKI_THE", "the") + " " : "") + r.Country(tag)));

	/// <summary>
	/// Whether a taking of a post at an hour was the country's own: made once it was formed and before it was annexed - the
	/// game goes on choosing a government for a country gone.
	/// </summary>
	public static bool Stood(CWikiRecord r, CCountry country, long hour)
	{
		long formed = r.Formed(country.Tag.Value), end = Ended(r, country, r.Record.Texts.Find(country.Tag.Value));
		return (formed < 0 || hour >= formed) && (end < 0 || hour < end);
	}
}
