using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A cabinet's page (<c>docs/mechanics/wiki.md</c>, section 4, <i>Offices and cabinets</i>): a government from one head of
/// government's taking office to the next's, <c>wiki://cabinet/GER-2</c> - numbered in its country's order, named after
/// its head as the game gives his name whole, with "(first)", "(second)" where he headed more than one. Its infobox, its
/// composition, the changes made in it, what it did in office - laws adopted, wars entered and left - and the country's
/// figures in its first and last month.
/// </summary>
public static class CWikiCabinetPage
{
	public static CWikiAddress Address(string tag, int number) => new(EWikiKind.Cabinet, $"{tag}-{number}");

	/// <summary>A country's cabinets, each a term of its head of government's post, in order.</summary>
	public static List<CWikiTerm> Cabinets(CWikiRecord r, CCountry country) => CWikiOffices.Holders(r, country, CWikiCountryPage.HeadOfGovernmentPost);

	/// <summary>How many cabinets a country has had in the record.</summary>
	public static int Count(CWikiRecord r, CCountry country) => Cabinets(r, country).Count;

	/// <summary>
	/// A cabinet's name: "Cabinet of Adolf Hitler" - the head's name as the game gives it whole, never a surname cut out of
	/// it - and "(second)" where he headed more than one.
	/// </summary>
	public static string Name(CWikiRecord r, CCountry country, int number)
	{
		CWikiWords w = r.Words;
		var cabinets = Cabinets(r, country);
		if (number < 1 || number > cabinets.Count)
		{
			return "";
		}
		int head = cabinets[number - 1].Minister;
		string name = country.Ministers.TryGetValue(head, out CMinister? m) ? m.Name : $"#{head}";
		int his = cabinets.Count(c => c.Minister == head);
		if (his < 2)
		{
			return w.Text("WIKI_CABINET_NAME", "Cabinet of $NAME$", ("NAME", name));
		}
		int which = cabinets.Take(number).Count(c => c.Minister == head);
		return w.Text("WIKI_CABINET_NAME_NTH", "Cabinet of $NAME$ ($NTH$)", ("NAME", name), ("NTH", w.Ordinal(which).ToLowerInvariant()));
	}

	/// <summary>A cabinet as a link, named.</summary>
	public static List<CWikiRun> Link(CWikiRecord r, CCountry country, int number) =>
		new() { new CWikiRun(Name(r, country, number), Address(country.Tag.Value, number)) };

	public static CWikiPage? Build(CWikiRecord r, string id, CWikiAccess? access = null)
	{
		int dash = id.LastIndexOf('-');
		if (dash <= 0 || !int.TryParse(id[(dash + 1)..], out int number) || r.State.Country(new CCountryTag(id[..dash].ToUpperInvariant())) is not { } country)
		{
			return null;
		}
		var cabinets = Cabinets(r, country);
		if (number < 1 || number > cabinets.Count)
		{
			return null;
		}
		CWikiWords w = r.Words;
		string tag = country.Tag.Value;
		if (access is { FullAccess: false } && !access.IsCabinetVisible(tag, number))
		{
			return null;
		}
		bool full = access is null || access.FullAccess || access.HasFullCountryAccess(tag);
		long horizon = full ? long.MaxValue : access!.KnownUpToHour(tag);
		CWikiTerm cabinet = cabinets[number - 1];
		long from = cabinet.From, to = cabinet.To;
		string title = Name(r, country, number);
		string countryName = (r.TakesThe(tag) ? w.Text("WIKI_THE", "the") + " " : "") + r.Country(tag);
		var page = new CWikiPage(Address(tag, number), title)
		{
			Kind = w.Text("WIKI_KIND_CABINET", "Cabinet"),
			From = Join(Plain(w.Text("WIKI_CABINET_OF", "The $NTH$ cabinet of this playthrough's ", ("NTH", w.Ordinal(number).ToLowerInvariant()))), Country(r, tag)),
			Flag = tag,
			InfoboxTitle = title,
		};
		// Whether a term overlaps the cabinet's: began before it ended, ended after it began.
		bool During(CWikiTerm t) => (to < 0 || t.From < to) && (t.To < 0 || from < 0 || t.To > from);

		// The infobox: the country, formed and dissolved, its heads, the ideologies in it, the cabinets before and after.
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_COUNTRY", "Country"), Value = Country(r, tag) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_FORMED", "Date formed"),
			Value = Plain(CWikiOffices.FromStart(r, from) ? w.Text("WIKI_AT_THE_START", "At the start") : w.Date(from)) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_DISSOLVED", "Date dissolved"),
			Value = Plain(to < 0 ? w.Text("WIKI_IN_OFFICE_NOW", "In office") : w.Date(to)) });
		var heads = CWikiOffices.Holders(r, country, Screens.CLobbyText.HeadOfStatePost).Where(During).Select(t => t.Minister).Distinct().ToList();
		if (heads.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_HEAD", "Head of state"),
				Value = heads.Select((h, i) => i == 0 ? Minister(r, tag, h) : Join(Plain("\n"), Minister(r, tag, h))).SelectMany(x => x).ToList() });
		}
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_HEAD_OF_GOVERNMENT", "Head of government"), Value = Minister(r, tag, cabinet.Minister) });
		// The composition: every post's holders while it sat.
		var composition = new List<(string Post, CWikiTerm Term)>();
		bool unknown = false;
		foreach (string post in CWikiOffices.Posts(r, country))
		{
			var terms = CWikiOffices.Holders(r, country, post);
			composition.AddRange(terms.Where(t => During(t) && (full || t.To < 0 || t.From < 0 || t.From <= horizon)).Select(t => (post, t)));
			// A post whose start is not known, in a cabinet that sat from before its first known holder.
			unknown |= terms.Count > 0 && terms[0].From >= 0 && (from < 0 || from < terms[0].From) && !CWikiOffices.FromStart(r, terms[0].From);
		}
		var ideologies = composition.Select(c => country.Ministers.TryGetValue(c.Term.Minister, out var m) ? m.Ideology : "").Where(i => i.Length > 0)
			.GroupBy(i => i).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => w.Game(g.Key)).ToList();
		if (ideologies.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_IDEOLOGIES", "Ideologies"), Value = Plain(string.Join("\n", ideologies)) });
		}
		bool hasPrev = number > 1 && (full || access!.IsCabinetVisible(tag, number - 1));
		bool hasNext = number < cabinets.Count && (full || access!.IsCabinetVisible(tag, number + 1));
		if (hasPrev)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_PREDECESSOR", "Predecessor"), Value = Link(r, country, number - 1) });
		}
		if (hasNext)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_SUCCESSOR", "Successor"), Value = Link(r, country, number + 1) });
		}

		// The lead: whose government, when, how long.
		string head = country.Ministers.TryGetValue(cabinet.Minister, out CMinister? headMinister) ? headMinister.Name : $"#{cabinet.Minister}";
		var name = Bold(title);
		long? days = CWikiOffices.Days(r, cabinet);
		if (to < 0)
		{
			page.Lead.AddRange(w.Runs("WIKI_CABINET_LEAD_NOW", "The $NAME$ has been the government of $COUNTRY$ $TERM$, with $HEAD$ at its head.", ("NAME", name),
				("COUNTRY", Prose(r, tag)), ("TERM", Plain(CWikiOffices.Term(r, from, to))), ("HEAD", Plain(head))));
		}
		else
		{
			page.Lead.AddRange(w.Runs("WIKI_CABINET_LEAD_WAS", "The $NAME$ was the government of $COUNTRY$ $TERM$, with $HEAD$ at its head.", ("NAME", name),
				("COUNTRY", Prose(r, tag)), ("TERM", Plain(CWikiOffices.Term(r, from, to))), ("HEAD", Plain(head))));
		}
		if (days is { } lasted)
		{
			page.Lead.Add(CWikiRun.Plain(" " + (to < 0
				? w.Text("WIKI_CABINET_HAS_LASTED", "It has sat for $N$.", ("N", w.Counted(lasted, "WIKI_N_DAYS", "day", "days")))
				: w.Text("WIKI_CABINET_LASTED", "It sat for $N$.", ("N", w.Counted(lasted, "WIKI_N_DAYS", "day", "days"))))));
		}
		int changes = composition.Count(c => !string.Equals(c.Post, CWikiCountryPage.HeadOfGovernmentPost, StringComparison.OrdinalIgnoreCase)
			&& c.Term.From >= 0 && (from < 0 || c.Term.From > from) && !CWikiOffices.FromStart(r, c.Term.From));
		if (changes > 0)
		{
			page.Lead.Add(CWikiRun.Plain(" " + w.Text("WIKI_CABINET_CHANGES", "Its posts changed hands $N$ while it sat.", ("N", w.Times(changes)))));
		}

		AddComposition(r, page, country, composition, unknown);
		AddChanges(r, page, country, from, to, horizon);
		AddInOffice(r, page, country, from, to, horizon);
		AddFigures(r, page, country, from, to, horizon);

		// At its foot, the cabinets before and after it, then the country's offices.
		page.Footer.Add(new CWikiBlock
		{
			Table = CWikiSuccession.Box(new[]
			{
				(CWikiSuccession.Before(w, hasPrev ? Link(r, country, number - 1) : null),
					CWikiSuccession.What(Plain(w.Text("WIKI_GOVERNMENT_OF", "Government of $COUNTRY$", ("COUNTRY", countryName))), CWikiSuccession.Term(r, from, to)),
					CWikiSuccession.After(w, hasNext ? Link(r, country, number + 1) : null, to < 0)),
			}),
		});
		CWikiOfficePage.AddNavbox(r, page, country, null, access);
		return page;
	}

	/// <summary>
	/// The country page's section of its cabinets, after its government: one told in a sentence, more a table - each cabinet,
	/// formed, dissolved and its days. Nothing for a country that has held no land.
	/// </summary>
	public static void AddToCountry(CWikiRecord r, CWikiPage page, CCountry country, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		if (!CWikiLaws.HeldLand(r, country))
		{
			return;
		}
		// One cabinet is the government the section before tells: it is linked from the box at the page's foot.
		var cabinets = Cabinets(r, country);
		string tag = country.Tag.Value;
		var shown = Enumerable.Range(0, cabinets.Count)
			.Where(i => access is null || access.FullAccess || access.IsCabinetVisible(tag, i + 1))
			.ToList();
		if (shown.Count < 2)
		{
			return;
		}
		string subject = r.TakesThe(tag) ? CWikiWords.Capital(w.Text("WIKI_THE", "the")) + " " + r.Country(tag) : r.Country(tag);
		var section = new CWikiSection(w.Text("WIKI_SECTION_CABINETS", "Cabinets"));
		// A country no longer in being is told in the past.
		section.Text(Plain(CWikiCountryPage.Exists(r, tag)
			? w.Text("WIKI_CABINETS_N_SINCE", "$NAME$ has had $N$ since $START$, one for each head of government's term; the posts of each are on its page.",
				("NAME", subject), ("N", w.Counted(shown.Count, "WIKI_N_CABINETS", "cabinet", "cabinets")), ("START", w.Date(r.Began)))
			: w.Text("WIKI_CABINETS_N_PAST_SINCE", "From $START$, $NAME$ had $N$, one for each head of government's term; the posts of each are on its page.",
				("NAME", subject), ("N", w.Counted(shown.Count, "WIKI_N_CABINETS", "cabinet", "cabinets")), ("START", w.Date(r.Began)))));
		var table = new CWikiTable { Cap = 15 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_CABINET", "Cabinet"), false), (w.Text("WIKI_COL_FORMED", "Formed"), false),
			(w.Text("WIKI_COL_DISSOLVED", "Dissolved"), false), (w.Text("WIKI_COL_DAYS", "Days"), true) });
		foreach (int i in shown)
		{
			long? days = CWikiOffices.Days(r, cabinets[i]);
			table.Rows.Add((new List<List<CWikiRun>> { Link(r, country, i + 1), Plain(CWikiOffices.FromCell(r, cabinets[i].From)),
				Plain(cabinets[i].To < 0 ? w.Text("WIKI_IN_OFFICE_NOW", "In office") : w.ShortDate(cabinets[i].To)), Plain(days is { } d ? CWikiWords.Figure(d) : "–") }, false));
		}
		section.Blocks.Add(new CWikiBlock { Table = table });
		page.Sections.Add(section);
	}

	/// <summary>Its members: each post's holders while it sat, with their own terms and ideologies.</summary>
	private static void AddComposition(CWikiRecord r, CWikiPage page, CCountry country, List<(string Post, CWikiTerm Term)> composition, bool unknown)
	{
		CWikiWords w = r.Words;
		string tag = country.Tag.Value;
		if (composition.Count == 0)
		{
			return;
		}
		var table = new CWikiTable();
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_PORTFOLIO", "Portfolio"), false), (w.Text("WIKI_COL_MINISTER", "Minister"), false),
			(w.Text("WIKI_COL_TOOK_OFFICE", "Took office"), false), (w.Text("WIKI_COL_LEFT_OFFICE", "Left office"), false), (w.Text("WIKI_COL_IDEOLOGY", "Ideology"), false) });
		string last = "";
		foreach ((string post, CWikiTerm term) in composition)
		{
			string ideology = country.Ministers.TryGetValue(term.Minister, out var m) && m.Ideology.Length > 0 ? w.Game(m.Ideology) : "–";
			table.Rows.Add((new List<List<CWikiRun>> { post == last ? Plain("") : CWikiOffices.Link(r, tag, post), Minister(r, tag, term.Minister),
				Plain(CWikiOffices.FromCell(r, term.From)), Plain(CWikiOffices.ToCell(r, term.To)), Plain(ideology) }, false));
			last = post;
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_COMPOSITION", "Composition"));
		section.Blocks.Add(new CWikiBlock
		{
			Table = table,
			Hint = w.Text("WIKI_NOTE_CABINET", "Each minister's own term in the post, which may begin before the cabinet or end after it."),
			Note = unknown ? w.Text("WIKI_NOTE_CABINET_UNKNOWN", "Who held a post as the record began is not in this record where the post changed hands, the record having been begun before it kept whom a post was taken from.") : null,
		});
		page.Sections.Add(section);
	}

	/// <summary>The posts that changed hands while it sat, a day an entry: "Franz Seldte succeeded Hjalmar Schacht as Armament Minister."</summary>
	private static void AddChanges(CWikiRecord r, CWikiPage page, CCountry country, long from, long to, long horizon)
	{
		CWikiWords w = r.Words;
		string tag = country.Tag.Value;
		CPlaythroughTable ministers = r.T("minister");
		int code = r.Record.Texts.Find(tag);
		if (code == 0 || horizon < 0)
		{
			return;
		}
		var rows = ministers.Where(CWikiRecord.C(ministers, "country"), code)
			.Where(row => ministers.Hours[row] > from && (to < 0 || ministers.Hours[row] < to) && ministers.Hours[row] <= horizon
				&& !CWikiOffices.FromStart(r, ministers.Hours[row])
				&& CWikiLifetime.Own(r, tag, ministers.Hours[row])
				&& !string.Equals(r.Text(ministers[row, CWikiRecord.C(ministers, "post")]), CWikiCountryPage.HeadOfGovernmentPost, StringComparison.OrdinalIgnoreCase)
				&& ministers[row, CWikiRecord.C(ministers, "minister")] != 0)
			.ToList();
		if (rows.Count == 0)
		{
			return;
		}
		var timeline = new CWikiTimeline { Cap = 40 };
		foreach (int row in rows)
		{
			string post = r.Text(ministers[row, CWikiRecord.C(ministers, "post")]);
			int now = ministers[row, CWikiRecord.C(ministers, "minister")];
			// Whom it was taken from: this row's column, else the holder before it in the record.
			int was = ministers[row, CWikiRecord.C(ministers, "from")];
			if (was == 0)
			{
				was = CWikiOffices.Holders(r, country, post).LastOrDefault(t => t.To == ministers.Hours[row])?.Minister ?? 0;
			}
			var runs = was != 0
				? w.Runs("WIKI_CABINET_REPLACED", "$NEW$ succeeded $OLD$ as $POST$.", ("NEW", Minister(r, tag, now)), ("OLD", Minister(r, tag, was)), ("POST", CWikiOffices.Link(r, tag, post)))
				: w.Runs("WIKI_CABINET_APPOINTED", "$NEW$ became $POST$.", ("NEW", Minister(r, tag, now)), ("POST", CWikiOffices.Link(r, tag, post)));
			timeline.Entries.Add(new CWikiEntry(w.Date(ministers.Hours[row]), runs));
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_CABINET_CHANGES", "Changes"));
		section.Blocks.Add(new CWikiBlock { Timeline = timeline });
		page.Sections.Add(section);
	}

	/// <summary>What happened while it sat: the laws adopted and the wars entered and left, by day.</summary>
	private static void AddInOffice(CWikiRecord r, CWikiPage page, CCountry country, long from, long to, long horizon)
	{
		CWikiWords w = r.Words;
		string tag = country.Tag.Value;
		int code = r.Record.Texts.Find(tag);
		if (code == 0)
		{
			return;
		}
		bool Within(long hour) => hour > from && (to < 0 || hour < to) && !CWikiOffices.FromStart(r, hour);
		var entries = new List<(long Hour, int Order, List<CWikiRun> Runs)>();
		foreach ((int war, int _, long joined, long left) in r.CountryWars(tag))
		{
			if (joined >= 0 && Within(joined))
			{
				entries.Add((joined, 0, Join(Plain(w.Text("WIKI_CABINET_ENTERED_WAR", "Entered the ")), War(r, war).Select(x => x with { Bold = true }).ToList(), Plain("."))));
			}
			if (left >= 0 && Within(left))
			{
				entries.Add((left, 0, Join(Plain(w.Text("WIKI_CABINET_LEFT_WAR", "Left the ")), War(r, war).Select(x => x with { Bold = true }).ToList(), Plain("."))));
			}
		}
		CPlaythroughTable laws = r.T("law");
		foreach (int row in laws.Where(CWikiRecord.C(laws, "country"), code).Where(row => Within(laws.Hours[row]) && laws.Hours[row] <= horizon && CWikiLifetime.Own(r, tag, laws.Hours[row])))
		{
			string law = w.Game(r.Text(laws[row, CWikiRecord.C(laws, "law")])), group = w.Game(r.Text(laws[row, CWikiRecord.C(laws, "group")]));
			int was = laws[row, CWikiRecord.C(laws, "from")];
			entries.Add((laws.Hours[row], 1, Plain(was != 0
				? w.Text("WIKI_CABINET_LAW_FROM", "Adopted $LAW$ ($GROUP$), in place of $OLD$.", ("LAW", law), ("GROUP", group), ("OLD", w.Game(r.Text(was))))
				: w.Text("WIKI_CABINET_LAW", "Adopted $LAW$ ($GROUP$).", ("LAW", law), ("GROUP", group)))));
		}
		if (entries.Count == 0)
		{
			return;
		}
		var timeline = new CWikiTimeline { Cap = 40 };
		foreach (var e in entries.OrderBy(e => e.Hour).ThenBy(e => e.Order))
		{
			timeline.Entries.Add(new CWikiEntry(w.Date(e.Hour), e.Runs));
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_IN_OFFICE", "In office"));
		section.Blocks.Add(new CWikiBlock { Timeline = timeline });
		page.Sections.Add(section);
	}

	/// <summary>
	/// The country's figures in the first and the last month counted while it sat - its industry, its men under arms and
	/// its manpower, as the record counted them on the first of those months; nothing for a cabinet that saw fewer than two.
	/// </summary>
	private static void AddFigures(CWikiRecord r, CWikiPage page, CCountry country, long from, long to, long horizon)
	{
		CWikiWords w = r.Words;
		string tag = country.Tag.Value;
		int code = r.Record.Texts.Find(tag);
		if (code == 0 || horizon < 0)
		{
			return;
		}
		CPlaythroughTable months = r.T("country_month"), unitMonths = r.T("unit_month");
		var rows = months.Where(CWikiRecord.C(months, "country"), code).Where(row => months.Hours[row] >= from && (to < 0 || months.Hours[row] <= to) && months.Hours[row] <= horizon).ToList();
		if (rows.Count < 2)
		{
			return;
		}
		int first = rows[0], last = rows[^1];
		long Men(long hour) => unitMonths.Where(CWikiRecord.C(unitMonths, "owner"), code).Where(row => unitMonths.Hours[row] == hour && r.IsDivision(unitMonths[row, CWikiRecord.C(unitMonths, "unit")]))
			.Sum(row => (long)unitMonths[row, CWikiRecord.C(unitMonths, "strength")]) / 10;
		var table = new CWikiTable { Fit = true };
		table.Columns.AddRange(new[] { ("", false), (w.ShortDate(months.Hours[first]), true), (w.ShortDate(months.Hours[last]), true) });
		table.Rows.Add((new List<List<CWikiRun>> { Plain(w.Text("WIKI_FIGURE_IC", "Industrial capacity")),
			Plain(CWikiWords.Figure(months[first, CWikiRecord.C(months, "ic")])), Plain(CWikiWords.Figure(months[last, CWikiRecord.C(months, "ic")])) }, false));
		table.Rows.Add((new List<List<CWikiRun>> { Plain(w.Text("WIKI_FIGURE_MEN", "Men under arms")),
			Plain(CWikiWords.Figure(Men(months.Hours[first]))), Plain(CWikiWords.Figure(Men(months.Hours[last]))) }, false));
		table.Rows.Add((new List<List<CWikiRun>> { Plain(w.Text("WIKI_FIGURE_MANPOWER", "Manpower pool")),
			Plain(CWikiWords.Figure(months[first, CWikiRecord.C(months, "manpower")])), Plain(CWikiWords.Figure(months[last, CWikiRecord.C(months, "manpower")])) }, false));
		var section = new CWikiSection(w.Text("WIKI_STAT_CABINET_FIGURES", "The country under it"));
		section.Blocks.Add(new CWikiBlock { Table = table,
			Hint = w.Text("WIKI_NOTE_CABINET_FIGURES", "On the first of the first and the last month counted while it sat; men under arms are its divisions' strength, a point of a brigade's strength a hundred men.") });
		page.Statistics.Add(section);
	}
}
