using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A member of a government's page (<c>docs/mechanics/wiki.md</c>, section 4), <c>wiki://minister/GER-1001</c> - a
/// minister's number is his country's alone: his portrait, country, ideology, the posts he held with their dates and what
/// he was in each, as the record told him taking them (<c>minister</c>) and the government holds him now; and the
/// government he sits in, or last sat in.
/// </summary>
public static class CWikiMinisterPage
{
	/// <summary>The address of a minister's page.</summary>
	public static CWikiAddress Address(string tag, int id) => new(EWikiKind.Minister, $"{tag}-{id}");

	/// <summary>A minister by his page's id, "GER-1001": his country's tag and the minister; null where none is.</summary>
	public static (CCountry Country, CMinister Minister)? Find(CWikiRecord r, string id)
	{
		int dash = id.LastIndexOf('-');
		if (dash <= 0 || !int.TryParse(id[(dash + 1)..], out int number) || r.State.Country(new CCountryTag(id[..dash].ToUpperInvariant())) is not { } country
			|| !country.Ministers.TryGetValue(number, out var minister))
		{
			return null;
		}
		return (country, minister);
	}

	/// <summary>The posts a minister held: each its post, from when, until when (-1 still), in order.</summary>
	public static List<(string Post, long From, long To)> Offices(CWikiRecord r, CCountry country, CMinister minister)
	{
		CPlaythroughTable ministers = r.T("minister");
		int code = r.Record.Texts.Find(country.Tag.Value);
		var rows = code == 0 ? new List<int>() : ministers.Where(CWikiRecord.C(ministers, "country"), code);
		var held = new List<(string Post, long From, long To)>();
		foreach (int row in rows.Where(row => ministers[row, CWikiRecord.C(ministers, "minister")] == minister.Id))
		{
			string post = r.Text(ministers[row, CWikiRecord.C(ministers, "post")]);
			// Until the next taking of the same post, or still.
			int next = rows.FirstOrDefault(other => other > row && r.Text(ministers[other, CWikiRecord.C(ministers, "post")]) == post, -1);
			held.Add((post, ministers.Hours[row], next >= 0 ? ministers.Hours[next] : -1));
		}
		// A post whose first taking was from him: he held it as the record began (the column from 4 December 2026).
		foreach (var first in rows.GroupBy(row => r.Text(ministers[row, CWikiRecord.C(ministers, "post")])).Select(g => g.First()))
		{
			if (ministers[first, CWikiRecord.C(ministers, "from")] == minister.Id && minister.Id != 0)
			{
				held.Add((r.Text(ministers[first, CWikiRecord.C(ministers, "post")]), -1, ministers.Hours[first]));
			}
		}
		// A post he holds that the record never told him taking: he held it as the record began.
		foreach ((string post, CMinister holder) in country.Government)
		{
			if (holder == minister && !held.Any(h => h.Post == post && h.To < 0))
			{
				bool takenLater = rows.Any(row => r.Text(ministers[row, CWikiRecord.C(ministers, "post")]) == post);
				if (!takenLater)
				{
					held.Insert(0, (post, -1, -1));
				}
			}
		}
		return held.OrderBy(h => h.From).ToList();
	}

	public static CWikiPage? Build(CWikiRecord r, string id)
	{
		if (Find(r, id) is not { } found)
		{
			return null;
		}
		(CCountry country, CMinister minister) = found;
		CWikiWords w = r.Words;
		string tag = country.Tag.Value;
		var offices = Offices(r, country, minister);
		// An ideology is a noun in some mods' words ("National Socialism") and an adjective in others': named, not described.
		string ideology = minister.Ideology.Length > 0 ? w.Game(minister.Ideology) : "";
		bool FromStart(long from) => from < 0 || r.AtStart(from);
		// A term in office, as the infobox gives it: "Since the start", "From the start to 9 May 1940", "3 May 1940 – present".
		string Term(long from, long to) => FromStart(from)
			? to < 0 ? w.Text("WIKI_SINCE_THE_START", "Since the start") : w.Text("WIKI_FROM_THE_START_TO", "From the start to $DATE$", ("DATE", w.Date(to)))
			: to < 0 ? w.OpenSpan(from) : w.Span(from, to);
		// The same in a table's cell.
		string Cell(long from, long to) => FromStart(from)
			? to < 0 ? w.Text("WIKI_SINCE_THE_START", "Since the start") : w.Text("WIKI_START_TO_CELL", "Start – $DATE$", ("DATE", w.ShortDate(to)))
			: to < 0 ? w.OpenSpan(from, cell: true) : w.ShortSpan(from, to);

		var page = new CWikiPage(Address(tag, minister.Id), minister.Name)
		{
			Kind = w.Text("WIKI_KIND_MINISTER", "Politician"),
			From = Join(Plain(w.Text("WIKI_POLITICIAN_OF", "A politician of ")), Country(r, tag)),
			InfoboxTitle = minister.Name,
			Picture = minister.Picture.Length > 0 ? Screens.CUnitPanelText.PortraitFolder + minister.Picture + ".tga" : null,
		};
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_COUNTRY", "Country"), Value = Country(r, tag) });
		if (ideology.Length > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_IDEOLOGY", "Ideology"), Value = Plain(ideology) });
		}
		foreach ((string post, long from, long to) in offices)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Game(post), Band = true });
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_IN_OFFICE", "In office"), Value = Plain(Term(from, to)) });
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_PERSONALITY", "Personality"),
				Value = Plain(Screens.CPoliticsScreenText.Personality(w.Game, minister, post)) });
			// Who held it before him and after, as an office-holder's infobox has it.
			if (Holder(r, country, post, from, before: true) is { } before && before[0].Link is not null)
			{
				page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_PRECEDED_BY", "Preceded by"), Value = before });
			}
			if (Holder(r, country, post, to, before: false) is { } after && after[0].Link is not null)
			{
				page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_SUCCEEDED_BY", "Succeeded by"), Value = after });
			}
		}

		// "Adolf Hitler (National Socialism) has been Germany's head of state since the start of the game."
		var name = new List<CWikiRun> { new(minister.Name, Bold: true) };
		if (ideology.Length > 0)
		{
			name.Add(CWikiRun.Plain(w.Text("WIKI_MINISTER_IDEOLOGY", " ($IDEOLOGY$)", ("IDEOLOGY", ideology))));
		}
		var whose = Join(Prose(r, tag), Plain(w.Text("WIKI_POSSESSIVE", "'s")));
		var now = offices.Where(o => o.To < 0).ToList();
		string Since((string Post, long From, long To) o) => w.Text("WIKI_POST_SINCE_WHEN", "$POST$ $SINCE$", ("POST", w.Game(o.Post).ToLowerInvariant()),
			("SINCE", FromStart(o.From) ? w.Text("WIKI_SINCE_THE_START_OF_THE_GAME", "since the start of the game") : w.Text("WIKI_SINCE_DATE", "since $DATE$", ("DATE", w.Date(o.From)))));
		if (now.Count > 0)
		{
			page.Lead.AddRange(w.Runs("WIKI_MINISTER_HAS_BEEN", "$NAME$ has been $WHOSE$ $POSTS$.", ("NAME", name), ("WHOSE", whose),
				("POSTS", List(w, now.Select(o => Plain(Since(o)))))));
		}
		else if (offices.Count > 0)
		{
			var last = offices.OrderBy(o => o.To).Last();
			page.Lead.AddRange(w.Runs("WIKI_MINISTER_LAST_SERVED", "$NAME$ is a politician of $C$, who last served as its $POST$ until $DATE$.", ("NAME", name), ("C", Prose(r, tag)),
				("POST", Plain(w.Game(last.Post).ToLowerInvariant())), ("DATE", Plain(w.Date(last.To)))));
		}
		else
		{
			page.Lead.AddRange(w.Runs("WIKI_MINISTER_NO_POST", "$NAME$ is a politician of $C$, who has held no post in this playthrough.", ("NAME", name), ("C", Prose(r, tag))));
		}

		// A table of offices only for more than one: one is the infobox's.
		if (offices.Count > 1)
		{
			var table = new CWikiTable();
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_POST", "Post"), false), (w.Text("WIKI_COL_IN_OFFICE", "In office"), false),
				(w.Text("WIKI_COL_PERSONALITY", "Personality"), false), (w.Text("WIKI_COL_PRECEDED_BY", "Preceded by"), false), (w.Text("WIKI_COL_SUCCEEDED_BY", "Succeeded by"), false) });
			foreach ((string post, long from, long to) in offices)
			{
				table.Rows.Add((new List<List<CWikiRun>> { Plain(w.Game(post)), Plain(Cell(from, to)), Plain(Screens.CPoliticsScreenText.Personality(w.Game, minister, post)),
					Holder(r, country, post, from, before: true), Holder(r, country, post, to, before: false) }, false));
			}
			var section = new CWikiSection(w.Text("WIKI_SECTION_OFFICES", "Offices"));
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}
		// The government now, his own post in bold: who he sits with.
		if (country.Government.Count > 1)
		{
			var table = new CWikiTable { Fit = true };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_POST", "Post"), false), (w.Text("WIKI_COL_HOLDER", "Holder"), false) });
			foreach ((string post, CMinister holder) in country.Government)
			{
				table.Rows.Add((new List<List<CWikiRun>> { Plain(w.Game(post)),
					holder == minister ? new List<CWikiRun> { new(holder.Name, Bold: true) } : Minister(r, tag, holder.Id) }, false));
			}
			var section = new CWikiSection(w.Text("WIKI_SECTION_GOVERNMENT", "Government"));
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}
		CWikiArmaments.AddToMinister(r, page, country, minister);
		CWikiSuccession.AddMinister(r, page, country, minister);
		return page;
	}

	/// <summary>Who held a post just before an hour (the one he followed) or took it at that hour (the one after him): a link, or a dash.</summary>
	private static List<CWikiRun> Holder(CWikiRecord r, CCountry country, string post, long hour, bool before)
	{
		if (hour < 0)
		{
			return Plain("–");
		}
		CPlaythroughTable ministers = r.T("minister");
		int code = r.Record.Texts.Find(country.Tag.Value);
		var rows = ministers.Where(CWikiRecord.C(ministers, "country"), code).Where(row => r.Text(ministers[row, CWikiRecord.C(ministers, "post")]) == post).ToList();
		int at = before ? rows.LastOrDefault(row => ministers.Hours[row] < hour, -1) : rows.FirstOrDefault(row => ministers.Hours[row] >= hour, -1);
		// Before the first taking: the one it was taken from, where the record says (from 4 December 2026).
		if (at < 0 && before && rows.Count > 0 && ministers.Hours[rows[0]] == hour && ministers[rows[0], CWikiRecord.C(ministers, "from")] is int was and not 0)
		{
			return Minister(r, country.Tag.Value, was);
		}
		return at < 0 ? Plain("–") : Minister(r, country.Tag.Value, ministers[at, CWikiRecord.C(ministers, "minister")]);
	}
}
