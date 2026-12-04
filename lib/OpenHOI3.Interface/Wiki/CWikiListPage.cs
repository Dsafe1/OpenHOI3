using System.Collections.Generic;
using System.Linq;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The list articles (<c>docs/mechanics/wiki.md</c>, section 4): a list, <c>wiki://list/&lt;key&gt;</c> - what it ranks
/// and by what, then its members in a sortable table, ranked, its figure last - and their index, <c>wiki://lists</c>.
/// Made from the same registry as the categories (<see cref="CWikiCategories"/>), their rows the categories' rows.
/// </summary>
public static class CWikiListPage
{
	public static CWikiPage? Build(CWikiCategories categories, string key)
	{
		CWikiRecord r = categories.Record;
		CWikiWords w = r.Words;
		if (CWikiPlaceLists.Build(categories, key) is { } places)
		{
			return places;
		}
		if (categories.ListTitle(key) is not { } title)
		{
			return null;
		}
		var ranked = categories.Ranked(key);
		var page = new CWikiPage(new CWikiAddress(EWikiKind.List, key), title)
		{
			Kind = w.Text("WIKI_KIND_LIST", "List"),
			From = Join(Plain(w.Text("WIKI_LIST_FROM", "From the Wiki, the chronicle of this playthrough, as of $DATE$ · ", ("DATE", w.Date(r.State.Date)))),
				new List<CWikiRun> { new(w.Text("WIKI_LISTS_ALL", "All lists"), new CWikiAddress(EWikiKind.Lists, "")) }),
		};
		page.Lead.AddRange(Plain(categories.ListSays(key) + " " + (ranked.Count switch
		{
			0 => w.Text("WIKI_LIST_NONE", "There is nothing to rank yet."),
			< CWikiCategories.Most => w.Text("WIKI_LIST_N", "$N$ are ranked.", ("N", CWikiWords.Capital(w.Count(ranked.Count)))),
			_ => w.Text("WIKI_LIST_MOST", "The first $N$ are ranked.", ("N", CWikiWords.Figure(ranked.Count))),
		})));
		if (ranked.Count > 0)
		{
			var section = new CWikiSection(title);
			section.Blocks.Add(new CWikiBlock
			{
				Table = CWikiCategoryPage.Table(categories, ranked.Select(x => x.Member).ToList(), slim: true, categories.ListFigure(key), ranked.Select(x => x.Figure).ToList()),
			});
			page.Sections.Add(section);
		}
		return page;
	}

	/// <summary>Every list, a line each: its title, what it ranks, and who leads it.</summary>
	public static CWikiPage Index(CWikiCategories categories)
	{
		CWikiRecord r = categories.Record;
		CWikiWords w = r.Words;
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Lists, ""), w.Text("WIKI_LISTS_TITLE", "Lists"))
		{
			Kind = w.Text("WIKI_KIND_LISTS", "Index"),
			From = Plain(w.Text("WIKI_FROM", "From the Wiki, the chronicle of this playthrough, as of $DATE$", ("DATE", w.Date(r.State.Date)))),
		};
		page.Lead.AddRange(Plain(w.Text("WIKI_LISTS_LEAD", "The record's superlatives, each a list ranked by one figure; and the years of the playthrough, each a page of its own.")));
		var list = new CWikiList();
		foreach (string key in CWikiCategories.ListKeys)
		{
			var ranked = categories.Ranked(key);
			var item = new List<CWikiRun> { new(categories.ListTitle(key)!, new CWikiAddress(EWikiKind.List, key)) };
			if (ranked.Count > 0)
			{
				item.Add(new CWikiRun(" — " + w.Text("WIKI_LISTS_LEADER", "led by $NAME$ ($N$)", ("NAME", Name(r, ranked[0].Member)), ("N", CWikiWords.Figure(ranked[0].Figure))), Muted: true));
			}
			list.Items.Add(item);
		}
		CWikiPlaceLists.AddToIndex(categories, list);
		var section = new CWikiSection(w.Text("WIKI_LISTS_SECTION", "Lists"));
		section.Blocks.Add(new CWikiBlock { List = list });
		page.Sections.Add(section);
		CWikiSeaAirLists.AddIndexSection(r, page);
		var years = new CWikiSection(w.Text("WIKI_LISTS_YEARS", "Years"));
		years.Text(CWikiYearPage.YearLinks(r));
		page.Sections.Add(years);
		// The other indexes of the Wiki that rank nothing: every trait a commander may have.
		var indexes = new CWikiSection(w.Text("WIKI_LISTS_INDEXES", "Other indexes"));
		var others = new CWikiList();
		others.Items.Add(new List<CWikiRun> { new(CWikiTraitsPage.Title(w), new CWikiAddress(EWikiKind.Traits, "")) });
		others.Items.AddRange(CWikiTopics.Links(w));
		indexes.Blocks.Add(new CWikiBlock { List = others });
		page.Sections.Add(indexes);
		return page;
	}

	/// <summary>A member's name as the lists' index says it.</summary>
	private static string Name(CWikiRecord r, CWikiAddress member)
	{
		int.TryParse(member.Id, out int id);
		return member.Kind switch
		{
			EWikiKind.Battle => r.BattleName(id),
			EWikiKind.Leader => r.Leader(id),
			EWikiKind.Unit => r.UnitName(id),
			EWikiKind.Country => r.Country(member.Id),
			EWikiKind.Pocket => r.T("pocket_started").Where(CWikiRecord.C(r.T("pocket_started"), "pocket"), id).FirstOrDefault(-1) is int row and >= 0
				? CWikiPocketPage.Name(r, row) : member.ToString(),
			_ => member.ToString(),
		};
	}
}
