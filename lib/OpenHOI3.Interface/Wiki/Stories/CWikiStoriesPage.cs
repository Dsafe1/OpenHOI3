using System;
using System.Collections.Generic;
using System.Linq;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// The stories' lists (<c>docs/mechanics/wiki.md</c>, section 4b): <c>wiki://stories</c>, every pattern with its rule and
/// its stories, the developing ones first; <c>wiki://stories/&lt;pattern&gt;</c>, one pattern's in full; and
/// <c>wiki://stories/unusual</c>, the unusual articles.
/// </summary>
public static class CWikiStoriesPage
{
	/// <summary>How many of a pattern's stories the index shows before "Show all".</summary>
	private const int IndexCap = 10;

	public static CWikiPage? Build(CWikiRecord r, string id, CWikiAccess? access = null)
	{
		if (id.Length == 0)
		{
			return Index(r, access);
		}
		if (id == CWikiStories.UnusualKey)
		{
			return Unusual(r, access);
		}
		return r.Stories.Pattern(id) is { } pattern ? One(r, pattern, access) : null;
	}

	private static CWikiPage Index(CWikiRecord r, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		bool restricted = access is { FullAccess: false };
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Stories, ""), w.Text("WIKI_STORIES_TITLE", "Stories of the playthrough"))
		{
			Kind = w.Text("WIKI_KIND_STORIES", "Stories"),
		};
		var all = r.Stories.All
			.Select(p => (p.Pattern, Stories: restricted ? p.Stories.Where(access!.IsStoryVisible).ToList() : p.Stories))
			.ToList();
		int told = all.Sum(p => p.Stories.Count(s => s.HasPage));
		page.Lead.AddRange(w.Runs("WIKI_STORIES_LEAD",
			"The Wiki looks through the record for the kinds of thing people retell about a war: a division rebuilt from near destruction, a place retaken by the division that lost it, a capital that kept changing hands. Each kind is a pattern with a fixed rule, printed under its list, and every figure a story gives is the record's. $N$ match so far.",
			("N", Plain(CWikiWords.Capital(w.Counted(told, "WIKI_N_STORIES", "story", "stories", none: true))))));
		if (CWikiStoryBoxes.Developing(r, 0, access) is { } developing)
		{
			page.Sections.Add(developing);
		}
		foreach ((CWikiStoryPattern pattern, List<CWikiStory> stories) in all)
		{
			if (Section(r, pattern, stories) is { } section)
			{
				page.Sections.Add(section);
			}
		}
		int unusualCount = restricted ? r.Stories.Unusual.Count(u => access!.IsBattleVisible(u.Battle)) : r.Stories.Unusual.Count;
		if (unusualCount > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_STORIES_UNUSUAL", "Unusual articles"));
			section.Text(Join(w.Runs("WIKI_STORIES_UNUSUAL_LINE_SINCE", "$N$ set apart from every other battle fought since $START$ by what is told of them: ", ("START", Plain(w.Date(r.Began))),
				("N", Plain(CWikiWords.Capital(w.Counted(unusualCount, "WIKI_N_BATTLES", "battle", "battles"))))), UnusualLink(w)));
			page.Sections.Add(section);
		}
		return page;
	}

	private static CWikiPage One(CWikiRecord r, CWikiStoryPattern pattern, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		bool restricted = access is { FullAccess: false };
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Stories, pattern.Key), pattern.Name(w))
		{
			Kind = w.Text("WIKI_KIND_STORIES", "Stories"),
			From = new List<CWikiRun> { new(w.Text("WIKI_STORIES_ALL", "All the stories"), new CWikiAddress(EWikiKind.Stories, "")) },
		};
		var stories = restricted ? r.Stories.Of(pattern).Where(access!.IsStoryVisible).ToList() : r.Stories.Of(pattern);
		var shown = stories.Where(s => s.HasPage).ToList();
		page.Lead.AddRange(Plain(pattern.Definition(w)));
		if (shown.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_STORIES_LIST", "List"));
			section.Blocks.Add(new CWikiBlock { Table = Table(r, shown, 25, hooks: true) });
			page.Sections.Add(section);
		}
		var open = stories.Where(s => !s.HasPage && s.Developing is not null).OrderByDescending(s => s.Weight).ToList();
		if (open.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_MAIN_DEVELOPING", "Developing stories"));
			var list = new CWikiList { Cap = 15 };
			list.Items.AddRange(open.Select(s => s.Developing!));
			section.Blocks.Add(new CWikiBlock { List = list });
			page.Sections.Add(section);
		}
		if (shown.Count == 0 && open.Count == 0)
		{
			page.Sections.Add(new CWikiSection(w.Text("WIKI_STORIES_LIST", "List")).Text(Plain(w.Text("WIKI_STORIES_NONE", "The record holds none yet."))));
		}
		return page;
	}

	/// <summary>A sortable table of stories, the latest first: each linked, with its date, and with <paramref name="hooks"/> what it tells.</summary>
	private static CWikiTable Table(CWikiRecord r, List<CWikiStory> stories, int cap, bool hooks = false)
	{
		CWikiWords w = r.Words;
		var table = new CWikiTable { Sortable = true, Cap = cap, Fit = !hooks };
		table.Columns.Add((w.Text("WIKI_COL_STORY", "Story"), false));
		table.Columns.Add((w.Text("WIKI_COL_DATE", "Date"), false));
		if (hooks)
		{
			table.Columns.Add((w.Text("WIKI_COL_TOLD", "In short"), false));
		}
		foreach (CWikiStory s in stories.OrderByDescending(s => s.Hour))
		{
			var cells = new List<List<CWikiRun>> { new() { new CWikiRun(s.Title, s.Address) }, Plain(w.ShortDate(s.Hour)) };
			var keys = new List<IComparable> { s.Title, s.Hour };
			if (hooks)
			{
				cells.Add(Capitalised(s.Hook.Select(run => run with { Bold = false }).ToList()));
				keys.Add(string.Concat(s.Hook.Select(run => run.Text)));
			}
			table.Rows.Add((cells, false));
			table.Keys.Add(keys.ToArray());
		}
		return table;
	}

	private static CWikiPage Unusual(CWikiRecord r, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		bool restricted = access is { FullAccess: false };
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Stories, CWikiStories.UnusualKey), w.Text("WIKI_STORIES_UNUSUAL", "Unusual articles"))
		{
			Kind = w.Text("WIKI_KIND_STORIES", "Stories"),
			From = new List<CWikiRun> { new(w.Text("WIKI_STORIES_ALL", "All the stories"), new CWikiAddress(EWikiKind.Stories, "")) },
		};
		var unusual = restricted ? r.Stories.Unusual.Where(u => access!.IsBattleVisible(u.Battle)).ToList() : r.Stories.Unusual;
		int of = unusual.Count > 0 ? unusual[0].Of : 0;
		page.Lead.AddRange(unusual.Count == 0
			? Plain(w.Text("WIKI_STORIES_UNUSUAL_NONE_SINCE", "No battle fought since $START$ is yet set apart from all the others by what is told of it.", ("START", w.Date(r.Began))))
			: w.Runs("WIKI_STORIES_UNUSUAL_LEAD", "Of the $OF$ land battles fought to their end, these are the only ones of their kind: no other battle shares the facts given beside each. The battles set apart by the most ordinary facts come first.",
				("OF", Plain(CWikiWords.Figure(of)))));
		if (unusual.Count > 0)
		{
			var table = new CWikiTable { Sortable = true, Cap = 25 };
			table.Columns.Add((w.Text("WIKI_COL_BATTLE", "Battle"), false));
			table.Columns.Add((w.Text("WIKI_COL_DATE", "Date"), false));
			table.Columns.Add((w.Text("WIKI_COL_ALONE", "The only battle"), false));
			for (int i = 0; i < unusual.Count; i++)
			{
				(int battle, List<CWikiRun> words, _) = unusual[i];
				table.Rows.Add((new List<List<CWikiRun>> { Battle(r, battle), Plain(r.BattleDates(battle)), words }, false));
				table.Keys.Add(new IComparable[] { r.BattleName(battle), r.Eng(battle).Start, i });
			}
			var section = new CWikiSection(w.Text("WIKI_STORIES_LIST", "List"));
			section.Blocks.Add(new CWikiBlock { Table = table, Hint = w.Text("WIKI_STORIES_UNUSUAL_NOTE",
				"Told of each land battle fought to its end: who won, as the Wiki judges its victor; the ground of its province; rain, storm, snow or blizzard; and night - the weather and the hour as its first engagement began. Each battle is given by the fewest of those facts, two or more, that no other battle has together.") });
			page.Sections.Add(section);
		}
		return page;
	}

	/// <summary>
	/// A pattern's section of the index: its stories with pages in a table, those without - a mod's - a line each with what
	/// they tell, and its rule in a note; none for a pattern with no story to list.
	/// </summary>
	public static CWikiSection? Section(CWikiRecord r, CWikiStoryPattern pattern, List<CWikiStory> stories)
	{
		CWikiWords w = r.Words;
		var shown = stories.Where(s => s.HasPage).ToList();
		var told = stories.Where(s => !s.HasPage && s.Hook.Count > 0).ToList();
		if (shown.Count == 0 && told.Count == 0)
		{
			return null;
		}
		var section = new CWikiSection(pattern.Name(w));
		if (shown.Count > 0)
		{
			section.Blocks.Add(new CWikiBlock { Table = Table(r, shown, IndexCap) });
		}
		if (told.Count > 0)
		{
			var list = new CWikiList { Cap = IndexCap };
			list.Items.AddRange(told.Select(s => Join(new List<CWikiRun> { new(s.Title, s.Target) }, Plain(": "), s.Hook)));
			section.Blocks.Add(new CWikiBlock { List = list });
		}
		if (pattern.Definition(w).Length > 0)
		{
			section.Explain(pattern.Definition(w));
		}
		return section;
	}

	/// <summary>A link to the unusual articles.</summary>
	public static List<CWikiRun> UnusualLink(CWikiWords w) =>
		new() { new CWikiRun(w.Text("WIKI_STORIES_UNUSUAL", "Unusual articles"), new CWikiAddress(EWikiKind.Stories, CWikiStories.UnusualKey)) };
}
