using System.Collections.Generic;
using System.Linq;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A war's memorial wall, <c>wiki://wall/5</c> (<c>docs/mechanics/wiki.md</c>, section 4, *The memorial*): every
/// division, air wing and ship both sides lost in it, in the order they fell - each country's count first, then a month at
/// a time, a table each - as sober as a list of names is.
/// </summary>
public static class CWikiWallPage
{
	/// <summary>A wall of more losses than this is a fold a month, only the latest open; one of fewer a single table.</summary>
	public const int OneTableAtMost = 40;

	public static CWikiAddress Address(int war) => new(EWikiKind.Wall, war.ToString(System.Globalization.CultureInfo.InvariantCulture));

	public static string Title(CWikiRecord r, int war) =>
		r.Words.Text("WIKI_WALL_TITLE", "Memorial wall of the $WAR$", ("WAR", r.WarName(war)));

	public static CWikiPage? Build(CWikiRecord r, int war, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		if (war < 1 || war > r.State.Wars.Count || !CWikiAsOf.WarBegun(r, war))
		{
			return null;
		}
		CWikiFallen fallen = r.Fallen;
		var losses = access is null || access.FullAccess || access.IsWarEnded(war)
			? fallen.OfWar(war)
			: fallen.OfWar(war).Where(l => CWikiMemorialPage.IsLossVisible(access, l)).ToList();
		var page = new CWikiPage(Address(war), Title(r, war))
		{
			Kind = w.Text("WIKI_KIND_MEMORIAL", "Memorial"),		};
		if (losses.Count == 0)
		{
			page.Lead.AddRange(w.Runs("WIKI_WALL_NONE", "No division, air wing or ship has been lost in the $WAR$.", ("WAR", War(r, war))));
			return page;
		}
		var sides = r.WarSides(war);
		page.Lead.AddRange(w.Runs("WIKI_WALL_LEAD", "The memorial wall of the $WAR$ lists every division, air wing and ship either side lost in it, in the order they fell: $COUNTS$. ",
			("WAR", War(r, war)), ("COUNTS", Plain(fallen.Counts(losses)))));
		page.Lead.AddRange(w.Runs("WIKI_WALL_FIRST_LAST", losses.Count == 1 ? "It was lost on $FIRST$." : "The first was lost on $FIRST$, the latest on $LAST$.",
			("FIRST", Plain(w.Date(losses[0].Hour))), ("LAST", Plain(w.Date(losses[^1].Hour)))));

		// Each country's losses, a side at a time, the side that attacked first first, the most lost first.
		var byCountry = new CWikiTable { Sortable = true, Fit = true };
		byCountry.Columns.AddRange(new[] { (w.Text("WIKI_COL_COUNTRY", "Country"), false), (w.Text("WIKI_COL_SIDE", "Side"), false),
			(w.Text("WIKI_COL_DIVISIONS", "Divisions"), true), (w.Text("WIKI_COL_AIR_WINGS", "Air wings"), true),
			(w.Text("WIKI_COL_SHIPS", "Ships"), true), (w.Text("WIKI_TOTAL", "Total"), true) });
		// Each loss on the side its country was on as it fell: a country that changed sides a row on each.
		int SideOf(CWikiLoss loss) => sides.ContainsKey(loss.Owner) ? r.SideAt(war, loss.Owner, loss.Hour) : 0;
		foreach (var country in losses.GroupBy(l => (l.Owner, Side: SideOf(l))).OrderBy(g => g.Key.Side == 0 ? 3 : g.Key.Side).ThenByDescending(g => g.Count()).ThenBy(g => g.Key.Owner))
		{
			int side = country.Key.Side;
			string sideName = side == 1 ? w.Text("WIKI_ATTACKERS", "Attackers") : side == 2 ? w.Text("WIKI_DEFENDERS", "Defenders") : "–";
			long Of(EWikiLossKind kind) => country.Count(l => l.Kind == kind);
			string Cell(long n) => n > 0 ? CWikiWords.Figure(n) : "–";
			byCountry.Rows.Add((new List<List<CWikiRun>> { Country(r, country.Key.Owner), Plain(sideName), Plain(Cell(Of(EWikiLossKind.Division))), Plain(Cell(Of(EWikiLossKind.AirWing))),
				Plain(Cell(Of(EWikiLossKind.Ship))), Plain(CWikiWords.Figure(country.Count())) }, false));
			byCountry.Keys.Add(new System.IComparable[] { r.Country(country.Key.Owner), sideName, Of(EWikiLossKind.Division), Of(EWikiLossKind.AirWing),
				Of(EWikiLossKind.Ship), (long)country.Count() });
		}
		var summary = new CWikiSection(w.Text("WIKI_WALL_BY_COUNTRY", "By country"));
		summary.Blocks.Add(new CWikiBlock { Table = byCountry, Hint = fallen.WarRule() });
		page.Sections.Add(summary);

		var wall = new CWikiSection(w.Text("WIKI_WALL_SECTION", "The wall"));
		if (losses.Count <= OneTableAtMost)
		{
			wall.Blocks.Add(new CWikiBlock { Table = fallen.Table(losses, country: true, cap: 0), Hint = fallen.Note() });
		}
		else
		{
			// A month a fold, in the order they fell; the latest open.
			var months = losses.GroupBy(l => (CWikiRecord.DateOf(l.Hour).Year, CWikiRecord.DateOf(l.Hour).Month)).ToList();
			for (int i = 0; i < months.Count; i++)
			{
				var month = months[i].ToList();
				var fold = new CWikiFold
				{
					Label = CWikiWords.MonthYear(w, month[0].Hour),
					Count = w.Counted(month.Count, "WIKI_N_LOSSES", "loss", "losses"),
					Open = i == months.Count - 1,
				};
				fold.Blocks.Add(new CWikiBlock { Table = fallen.Table(month, country: true, cap: 25) });
				wall.Blocks.Add(new CWikiBlock { Fold = fold });
			}
			wall.Explain(fallen.Note());
		}
		page.Sections.Add(wall);
		return page;
	}

	/// <summary>
	/// The war page's line to its wall, where it lost anything: "Main article: Memorial wall of the …" at the head of its
	/// casualties, else a section of its own.
	/// </summary>
	public static void AddLink(CWikiRecord r, CWikiPage page, int war, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		int count = access is null || access.FullAccess || access.IsWarEnded(war)
			? r.Fallen.OfWar(war).Count
			: r.Fallen.OfWar(war).Count(l => CWikiMemorialPage.IsLossVisible(access, l));
		if (count == 0)
		{
			return;
		}
		var line = new CWikiBlock { Paragraph = new List<CWikiRun> { new(w.Text("WIKI_MAIN_ARTICLE", "Main article: "), Muted: true), new(Title(r, war), Address(war)) } };
		string heading = w.Text("WIKI_SECTION_CASUALTIES", "Casualties");
		if (page.Sections.FirstOrDefault(s => s.Heading == heading) is { } casualties)
		{
			casualties.Blocks.Insert(0, line);
			return;
		}
		var section = new CWikiSection(heading);
		section.Blocks.Add(line);
		page.Sections.Add(section);
	}
}
