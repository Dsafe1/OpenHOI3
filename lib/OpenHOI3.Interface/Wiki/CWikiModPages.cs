using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Windows;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// What mods add to the Wiki (<c>docs/mechanics/wiki.md</c>, section 6): a mod window's pages, each a page of the Wiki
/// drawn by its own Lua; the articles a mod writes, each a page of the Wiki's own kind; the sections those add to the
/// Wiki's pages; and the index of them all, by the tab or category each names.
/// </summary>
public static class CWikiModPages
{
	/// <summary>The mod's pages and articles by tab or category key, the tabs' order first: what the index lists.</summary>
	public static List<(string Key, List<(string Title, CWikiAddress Address)> Items)> Groups(CWikiWords w, IModPages? pages, IModWiki? wiki)
	{
		var groups = new List<(string Key, List<(string Title, CWikiAddress Address)> Items)>();
		if (pages is not null)
		{
			foreach (CModPageGroup group in CModPageGroup.Of(pages.Pages.Where(page => !page.IsNative)))
			{
				groups.Add((group.Key, group.Pages.Select(page => (Title(w, page.Title, page.Name), new CWikiAddress(EWikiKind.Page, page.Name))).ToList()));
			}
		}
		if (wiki is not null)
		{
			foreach (var category in wiki.Entries.Where(e => e.IsArticle).GroupBy(e => e.Category))
			{
				var items = category.Select(e => (Title(w, e.Title, e.Name), new CWikiAddress(EWikiKind.Article, e.Name))).ToList();
				int at = groups.FindIndex(g => g.Key == category.Key);
				if (at >= 0)
				{
					groups[at].Items.AddRange(items);
				}
				else
				{
					groups.Add((category.Key, items));
				}
			}
		}
		return groups;
	}

	private static string Title(CWikiWords w, string key, string name) => key.Length > 0 ? w.Game(key) : name;

	private static string GroupName(CWikiWords w, string key) => key.Length > 0 ? w.Game(key) : w.Text("WIKI_MOD_UNGROUPED", "Other");

	/// <summary>The index, <c>wiki://pages</c>: every tab or category with its pages; or, given a key, that one's.</summary>
	public static CWikiPage? Index(CWikiRecord r, IModPages? pages, IModWiki? wiki, string key)
	{
		CWikiWords w = r.Words;
		var groups = Groups(w, pages, wiki);
		if (key.Length > 0)
		{
			groups = groups.Where(g => g.Key == key).ToList();
			if (groups.Count == 0)
			{
				return null;
			}
		}
		// An index: its lead says the counts, so it has no infobox; a group's page leads back to them all.
		string title = key.Length > 0 ? GroupName(w, key) : w.Text("WIKI_MOD_PAGES", "Mods' pages");
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Pages, key), title)
		{
			Kind = w.Text("WIKI_KIND_MOD_INDEX", "Index"),
			From = key.Length > 0
				? Join(Plain(w.Text("WIKI_MOD_GROUP_FROM", "One group of the mods' pages; ")),
					new List<CWikiRun> { new(w.Text("WIKI_MOD_ALL", "all of them"), new CWikiAddress(EWikiKind.Pages, "")) })
				: Plain(w.Text("WIKI_MOD_FROM", "Pages the mods played add to the Wiki")),
		};
		string count = w.Counted(groups.Sum(g => g.Items.Count), "WIKI_N_PAGES", "page", "pages");
		page.Lead.AddRange(Plain(groups.Count == 0 ? w.Text("WIKI_MOD_NONE", "The mods played add no pages to the Wiki.")
			: key.Length > 0 ? w.Text("WIKI_MOD_GROUP_LEAD", "The mods add $N$ under $GROUP$.", ("N", count), ("GROUP", title))
			: w.Text("WIKI_MOD_LEAD", "The mods add $N$ in $M$.", ("N", count), ("M", w.Counted(groups.Count, "WIKI_N_GROUPS", "group", "groups")))));
		foreach (var group in groups)
		{
			var table = new CWikiTable { Fit = true };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_TITLE", "Title"), false), (w.Text("WIKI_COL_KIND", "Kind"), false) });
			foreach ((string itemTitle, CWikiAddress address) in group.Items)
			{
				table.Rows.Add((new List<List<CWikiRun>>
				{
					new() { new(itemTitle, address) },
					Plain(address.Kind == EWikiKind.Page ? w.Text("WIKI_MOD_KIND_PAGE", "Window page") : w.Text("WIKI_MOD_KIND_ARTICLE", "Article")),
				}, false));
			}
			var section = new CWikiSection(GroupName(w, group.Key));
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}
		return page;
	}

	/// <summary>A mod window's page as a page of the Wiki, its body its own Lua's drawing.</summary>
	public static CWikiPage? Page(CWikiRecord r, IModPages? pages, string name)
	{
		CWikiWords w = r.Words;
		if (pages?.Pages.FirstOrDefault(p => p.Name == name && !p.IsNative) is not { } found)
		{
			return null;
		}
		string title = Title(w, found.Title, found.Name);
		return new CWikiPage(new CWikiAddress(EWikiKind.Page, name), title)
		{
			Kind = w.Text("WIKI_KIND_MOD_PAGE", "Mod page · $GROUP$", ("GROUP", GroupName(w, found.Group))),
			From = Join(Plain(w.Text("WIKI_MOD_PAGE_FROM", "One of the mods' pages; ")),
				new List<CWikiRun> { new(w.Text("WIKI_MOD_ALL", "all of them"), new CWikiAddress(EWikiKind.Pages, "")) }),
			ModPage = found,
		};
	}

	/// <summary>A mod's article built: its infobox, lead and sections, its texts' links made links.</summary>
	public static CWikiPage? Article(CWikiRecord r, IModWiki? wiki, string name, string player)
	{
		CWikiWords w = r.Words;
		if (wiki?.Entries.FirstOrDefault(e => e.Name == name && e.IsArticle) is not { } entry
			|| wiki.Build(r.State, entry, player, "") is not { } content)
		{
			return null;
		}
		string title = Title(w, entry.Title, entry.Name);
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Article, name), title)
		{
			Kind = w.Text("WIKI_KIND_ARTICLE", "Article · $CATEGORY$", ("CATEGORY", GroupName(w, entry.Category))),
			InfoboxTitle = title,
		};
		foreach ((string label, string value) in content.Infobox)
		{
			page.Infobox.Add(value.Length == 0 ? new CWikiInfoRow { Label = label, Band = true } : new CWikiInfoRow { Label = label, Value = CWikiMarkup.Runs(value, r) });
		}
		page.Lead.AddRange(CWikiMarkup.Runs(content.Lead, r));
		Add(r, page, content.Sections);
		return page;
	}

	/// <summary>
	/// What the mods' articles add to one of the Wiki's own pages - a country's, a battle's - each section after the
	/// page's own, or in its statistics where the article says so. The article is handed the page's own id, never a view's:
	/// <c>GER</c> on <c>wiki://oob/GER?kind=land</c> (<see cref="CWikiAddress.Identity"/>).
	/// </summary>
	public static void Extend(CWikiRecord r, IModWiki? wiki, CWikiPage page, string player)
	{
		if (wiki is null)
		{
			return;
		}
		CWikiAddress identity = page.Address.Identity;
		string kind = identity.Kind.ToString().ToLowerInvariant();
		// A story pattern (extends = "stories") is no addition to the stories' index: its stories are gathered once (section 6.10).
		foreach (CModWikiEntry entry in wiki.Entries.Where(e => e.Extends == kind && kind != Stories.CWikiStoryMods.Extends))
		{
			if (wiki.Build(r.State, entry, player, identity.Id) is { } content)
			{
				Add(r, page, content.Sections);
			}
		}
	}

	private static void Add(CWikiRecord r, CWikiPage page, IEnumerable<CModWikiSection> sections)
	{
		foreach (CModWikiSection given in sections)
		{
			var section = new CWikiSection(given.Heading);
			foreach (string paragraph in given.Paragraphs)
			{
				section.Text(CWikiMarkup.Runs(paragraph, r));
			}
			if (given.Columns.Count > 0)
			{
				var table = new CWikiTable();
				// A column of figures is right-aligned: one whose every cell reads as a number. A table shows its first
				// columns up to the most a table has, and no cell past them.
				for (int c = 0; c < Math.Min(given.Columns.Count, CWikiTable.MostColumns); c++)
				{
					int column = c;
					bool figure = given.Rows.Count > 0 && given.Rows.All(row => column < row.Count
						&& double.TryParse(row[column].Replace(",", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _));
					table.Columns.Add((given.Columns[c], figure));
				}
				foreach (List<string> row in given.Rows)
				{
					table.Rows.Add((row.Take(CWikiTable.MostColumns).Select(cell => CWikiMarkup.Runs(cell, r)).ToList(), false));
				}
				section.Blocks.Add(new CWikiBlock { Table = table });
			}
			(given.Statistics ? page.Statistics : page.Sections).Add(section);
		}
	}

	/// <summary>
	/// A mod's article's title as <see cref="Article"/> words it, from its entry alone - its Lua not run - or null where the
	/// mods have no such article: what its talk page is titled by, made where no Lua may run.
	/// </summary>
	public static string? ArticleTitle(CWikiWords w, IModWiki? wiki, string name) =>
		wiki?.Entries.FirstOrDefault(e => e.Name == name && e.IsArticle) is { } entry ? Title(w, entry.Title, entry.Name) : null;
}
