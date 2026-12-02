using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Pedia.CPediaLinks;

namespace OpenHOI3.Interface.Pedia;

/// <summary>
/// A member of a government's page (<c>docs/mechanics/pedia.md</c>, section 4), <c>ohp://minister/GER-1001</c> - a
/// minister's number is his country's alone: his portrait, country, party, the posts he held with their dates and what
/// he was in each, as the record told him taking them (<c>minister</c>) and the government holds him now.
/// </summary>
public static class CPediaMinisterPage
{
	/// <summary>The address of a minister's page.</summary>
	public static CPediaAddress Address(string tag, int id) => new(EPediaKind.Minister, $"{tag}-{id}");

	/// <summary>A minister by his page's id, "GER-1001": his country's tag and the minister; null where none is.</summary>
	public static (CCountry Country, CMinister Minister)? Find(CPediaRecord r, string id)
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
	public static List<(string Post, long From, long To)> Offices(CPediaRecord r, CCountry country, CMinister minister)
	{
		CPlaythroughTable ministers = r.T("minister");
		int code = r.Record.Texts.Find(country.Tag.Value);
		var rows = code == 0 ? new List<int>() : ministers.Where(CPediaRecord.C(ministers, "country"), code);
		var held = new List<(string Post, long From, long To)>();
		foreach (int row in rows.Where(row => ministers[row, CPediaRecord.C(ministers, "minister")] == minister.Id))
		{
			string post = r.Text(ministers[row, CPediaRecord.C(ministers, "post")]);
			// Until the next taking of the same post, or still.
			int next = rows.FirstOrDefault(other => other > row && r.Text(ministers[other, CPediaRecord.C(ministers, "post")]) == post, -1);
			held.Add((post, ministers.Hours[row], next >= 0 ? ministers.Hours[next] : -1));
		}
		// A post he holds that the record never told him taking: he held it as the record began.
		foreach ((string post, CMinister holder) in country.Government)
		{
			if (holder == minister && !held.Any(h => h.Post == post && h.To < 0))
			{
				bool takenLater = rows.Any(row => r.Text(ministers[row, CPediaRecord.C(ministers, "post")]) == post);
				if (!takenLater)
				{
					held.Insert(0, (post, -1, -1));
				}
			}
		}
		return held.OrderBy(h => h.From).ToList();
	}

	public static CPediaPage? Build(CPediaRecord r, string id)
	{
		if (Find(r, id) is not { } found)
		{
			return null;
		}
		(CCountry country, CMinister minister) = found;
		CPediaWords w = r.Words;
		string tag = country.Tag.Value;
		var offices = Offices(r, country, minister);
		string party = minister.Ideology.Length > 0 ? w.Game(minister.Ideology) : "";
		string Span(long from, long to) => (from < 0 ? w.Text("OHP_BEFORE_DATE", "before $DATE$", ("DATE", w.Date(r.Began))) : w.Date(from)) + " – "
			+ (to < 0 ? w.Text("OHP_PRESENT", "present") : w.Date(to));

		var page = new CPediaPage(Address(tag, minister.Id), minister.Name)
		{
			Kind = w.Text("OHP_KIND_MINISTER", "Politician"),
			From = Join(Plain(w.Text("OHP_POLITICIAN_OF", "A politician of ")), Country(r, tag)),
			InfoboxTitle = minister.Name,
			Picture = minister.Picture.Length > 0 ? Screens.CUnitPanelText.PortraitFolder + minister.Picture + ".tga" : null,
		};
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_COUNTRY", "Country"), Value = Country(r, tag) });
		if (party.Length > 0)
		{
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_PARTY", "Party"), Value = Plain(party) });
		}
		foreach ((string post, long from, long to) in offices)
		{
			page.Infobox.Add(new CPediaInfoRow { Label = w.Game(post), Band = true });
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_IN_OFFICE", "In office"), Value = Plain(Span(from, to)) });
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_PERSONALITY", "Personality"),
				Value = Plain(Screens.CPoliticsScreenText.Personality(w.Game, minister, post)) });
			// Who held it before him and after, as an office-holder's infobox has it.
			if (Holder(r, country, post, from, before: true) is { } before && before[0].Link is not null)
			{
				page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_PRECEDED_BY", "Preceded by"), Value = before });
			}
			if (Holder(r, country, post, to, before: false) is { } after && after[0].Link is not null)
			{
				page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_SUCCEEDED_BY", "Succeeded by"), Value = after });
			}
		}

		var now = offices.Where(o => o.To < 0).ToList();
		string NowPhrase((string Post, long From, long To) o) => w.Text("OHP_POST_SINCE", "its $POST$ since $DATE$", ("POST", w.Game(o.Post).ToLowerInvariant()),
			("DATE", o.From < 0 ? w.Text("OHP_BEFORE_DATE", "before $DATE$", ("DATE", w.Date(r.Began))) : w.Date(o.From)));
		// A party's name is an adjective in the game's words: "a National Socialist politician".
		page.Lead.AddRange(party.Length > 0
			? w.Runs("OHP_MINISTER_LEAD_PARTY", "$NAME$ is $A$ $PARTY$ politician of $C$. ", ("NAME", Bold(minister.Name)), ("A", Plain(w.A(party))),
				("PARTY", Plain(party)), ("C", Country(r, tag)))
			: w.Runs("OHP_MINISTER_LEAD", "$NAME$ is a politician of $C$. ", ("NAME", Bold(minister.Name)), ("C", Country(r, tag))));
		page.Lead.AddRange(Plain(now.Count > 0
			? w.Text("OHP_MINISTER_NOW", "$NAME$ has been $POSTS$.", ("NAME", minister.Name), ("POSTS", string.Join(w.Text("OHP_LIST_AND", " and "), now.Select(NowPhrase))))
			: offices.Count > 0
				? w.Text("OHP_MINISTER_WAS", "$NAME$ last served as $POST$, until $DATE$.", ("NAME", minister.Name), ("POST", w.Game(offices[^1].Post)), ("DATE", w.Date(offices[^1].To)))
				: w.Text("OHP_MINISTER_NEVER", "$NAME$ has held no post in this playthrough.", ("NAME", minister.Name))));

		// A table of offices only for more than one: one is the infobox's.
		if (offices.Count > 1)
		{
			var table = new CPediaTable();
			table.Columns.AddRange(new[] { (w.Text("OHP_COL_POST", "Post"), false), (w.Text("OHP_COL_IN_OFFICE", "In office"), false),
				(w.Text("OHP_COL_PERSONALITY", "Personality"), false), (w.Text("OHP_COL_PRECEDED_BY", "Preceded by"), false), (w.Text("OHP_COL_SUCCEEDED_BY", "Succeeded by"), false) });
			foreach ((string post, long from, long to) in offices)
			{
				table.Rows.Add((new List<List<CPediaRun>> { Plain(w.Game(post)), Plain(Span(from, to)), Plain(Screens.CPoliticsScreenText.Personality(w.Game, minister, post)),
					Holder(r, country, post, from, before: true), Holder(r, country, post, to, before: false) }, false));
			}
			var section = new CPediaSection(w.Text("OHP_SECTION_OFFICES", "Offices"));
			section.Blocks.Add(new CPediaBlock { Table = table });
			page.Sections.Add(section);
		}
		return page;
	}

	/// <summary>Who held a post just before an hour (the one he followed) or took it at that hour (the one after him): a link, or a dash.</summary>
	private static List<CPediaRun> Holder(CPediaRecord r, CCountry country, string post, long hour, bool before)
	{
		if (hour < 0)
		{
			return Plain("–");
		}
		CPlaythroughTable ministers = r.T("minister");
		int code = r.Record.Texts.Find(country.Tag.Value);
		var rows = ministers.Where(CPediaRecord.C(ministers, "country"), code).Where(row => r.Text(ministers[row, CPediaRecord.C(ministers, "post")]) == post).ToList();
		int at = before ? rows.LastOrDefault(row => ministers.Hours[row] < hour, -1) : rows.FirstOrDefault(row => ministers.Hours[row] >= hour, -1);
		return at < 0 ? Plain("–") : Minister(r, country.Tag.Value, ministers[at, CPediaRecord.C(ministers, "minister")]);
	}
}
