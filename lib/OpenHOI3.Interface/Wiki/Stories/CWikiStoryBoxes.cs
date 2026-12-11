using System;
using System.Collections.Generic;
using System.Linq;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// Where the stories show outside their own pages (<c>docs/mechanics/wiki.md</c>, section 4b): the main page's "Did you
/// know" hooks, drawn by the window's own generator; its box of developing stories; and a section on each page a story is
/// about.
/// </summary>
public static class CWikiStoryBoxes
{
	/// <summary>How many developing stories the main page's box shows, and how many of one pattern.</summary>
	public const int DevelopingMost = 5, DevelopingOfOne = 2;

	/// <summary>How many developing stories of one pattern the stories' index shows: the rest are on the pattern's own list.</summary>
	private const int IndexOfOne = 5;

	/// <summary>
	/// Up to <paramref name="most"/> hooks for "Did you know", "… that …?", each of another pattern - the unusual battles one
	/// of them - the patterns and the story of each drawn by <see cref="CWikiRecord.Rotation"/>, or, with none, the first
	/// patterns' latest stories.
	/// </summary>
	public static List<List<CWikiRun>> Hooks(CWikiRecord r, int most, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		bool restricted = access is { FullAccess: false };
		Random? draw = r.Rotation;
		var pools = r.Stories.All
			.Select(p => p.Stories.Where(s => s.Hook.Count > 0 && (!restricted || access!.IsStoryVisible(s))).Select(s => s.Hook).ToList())
			.Where(p => p.Count > 0).ToList();
		if (Unusual(r, access) is { } odd)
		{
			pools.Add(new List<List<CWikiRun>> { odd });
		}
		if (draw is not null)
		{
			pools = pools.OrderBy(_ => draw.Next()).ToList();
		}
		var hooks = new List<List<CWikiRun>>();
		foreach (var pool in pools.Take(most))
		{
			var hook = draw is not null ? pool[draw.Next(pool.Count)] : pool[^1];
			hooks.Add(Join(Plain(w.Text("WIKI_DYK_THAT_LEAD", "… that ")), hook, Plain("?")));
		}
		return hooks;
	}

	/// <summary>One unusual battle's hook, the most unusual: "the Battle of X was the only one of the 1,528 land battles won by its attackers in the mountains, in snow".</summary>
	private static List<CWikiRun>? Unusual(CWikiRecord r, CWikiAccess? access = null)
	{
		var unusual = access is { FullAccess: false }
			? r.Stories.Unusual.Where(u => access.IsBattleVisible(u.Battle)).ToList()
			: r.Stories.Unusual;
		if (unusual.Count == 0)
		{
			return null;
		}
		(int battle, List<CWikiRun> words, int of) = unusual[0];
		string told = r.Words.Text("WIKI_STORY_UNUSUAL_TOLD", "the only one of the $N$ land battles $WHAT$", ("N", CWikiWords.Figure(of)), ("WHAT", string.Concat(words.Select(run => run.Text))));
		return Join(Plain(r.Words.Text("WIKI_STORY_THE", "the ")), Battle(r, battle), Plain(r.Words.Text("WIKI_STORY_UNUSUAL_WAS", " was ")),
			new List<CWikiRun> { new(told, new CWikiAddress(EWikiKind.Stories, CWikiStories.UnusualKey), Bold: true) });
	}

	/// <summary>
	/// The developing stories, a box: those still open with a line, of each pattern the greatest first, the encirclements
	/// and sieges first; at most <paramref name="most"/> (0 for every one); none where there is nothing open.
	/// </summary>
	public static CWikiSection? Developing(CWikiRecord r, int most = DevelopingMost, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		bool restricted = access is { FullAccess: false };
		string[] first = { "pockets", "sieges" };
		var open = r.Stories.All.OrderBy(p => Array.IndexOf(first, p.Pattern.Key) is int i && i >= 0 ? i : first.Length)
			.SelectMany(p => p.Stories.Where(s => s.Open && s.Developing is not null && (!restricted || access!.IsStoryVisible(s))).OrderByDescending(s => s.Weight).Take(most > 0 ? DevelopingOfOne : IndexOfOne))
			.ToList();
		if (open.Count == 0)
		{
			return null;
		}
		var section = new CWikiSection(w.Text("WIKI_MAIN_DEVELOPING", "Developing stories"));
		var list = new CWikiList { Cap = most > 0 ? 0 : 15 };
		list.Items.AddRange(open.Take(most > 0 ? most : int.MaxValue).Select(s => s.Developing!));
		section.Blocks.Add(new CWikiBlock { List = list });
		return section;
	}

	/// <summary>The line at the foot of "Did you know": the stories' index, the unusual articles and the lists.</summary>
	public static List<CWikiRun> More(CWikiWords w) => Join(new List<CWikiRun> { new(w.Text("WIKI_MAIN_MORE_STORIES", "More stories"), new CWikiAddress(EWikiKind.Stories, "")) },
		Plain(" · "), CWikiStoriesPage.UnusualLink(w),
		Plain(" · "), new List<CWikiRun> { new(w.Text("WIKI_LISTS_TITLE", "Lists"), new CWikiAddress(EWikiKind.Lists, "")) });

	/// <summary>
	/// The stories a page is about, a section each after its own, its heading the story's title: a line to the story's page
	/// where it has one, the story told, and its pattern's rule in a note.
	/// </summary>
	public static void AddTo(CWikiRecord r, CWikiPage page) => AddTo(r, page, (IEnumerable<CWikiStory>?)null, null);

	/// <summary>The stories a page is about, filtered by <paramref name="access"/>.</summary>
	public static void AddTo(CWikiRecord r, CWikiPage page, CWikiAccess? access) => AddTo(r, page, (IEnumerable<CWikiStory>?)null, access);

	/// <summary>A province's history section and the place of its owners' subheading in it; null where it has none.</summary>
	private static (CWikiSection Section, int At)? OwnersOf(CWikiPage page, CWikiWords w)
	{
		string owners = CWikiProvinceHistory.OwnersHeading(w);
		foreach (CWikiSection section in page.Sections)
		{
			int at = section.Blocks.FindIndex(b => b.Subheading == owners);
			if (at >= 0)
			{
				return (section, at);
			}
		}
		return null;
	}

	/// <summary>The stories a page is about, of <paramref name="among"/> alone where given: a mod's, gathered as the page is finished.</summary>
	public static void AddTo(CWikiRecord r, CWikiPage page, IEnumerable<CWikiStory>? among, CWikiAccess? access = null)
	{
		if (page.Address.Kind is not (EWikiKind.Unit or EWikiKind.Battle or EWikiKind.Province or EWikiKind.Ship or EWikiKind.Leader
			or EWikiKind.Country or EWikiKind.War or EWikiKind.Pocket or EWikiKind.Campaign))
		{
			return;
		}
		CWikiWords w = r.Words;
		// A view its filters make tells the page's own stories.
		CWikiAddress subject = page.Address.Identity;
		var about = among is null ? r.Stories.About(subject) : among.Where(s => s.Pattern.OnSubjectPages && s.Subjects.Contains(subject));
		if (access is { FullAccess: false })
		{
			about = about.Where(access.IsStoryVisible);
		}
		foreach (CWikiStory story in about.OrderBy(s => s.Hour))
		{
			// A province's changes of hands are told under its owners, over their table, not under a heading of their own.
			if (story.Pattern is CWikiCapitalPattern && page.Address.Kind == EWikiKind.Province && OwnersOf(page, w) is ({ } history, int at))
			{
				var told = new List<CWikiBlock>();
				if (story.HasPage)
				{
					told.Add(new CWikiBlock { Paragraph = new List<CWikiRun> { new(w.Text("WIKI_STORY_MAIN_ARTICLE", "Main article: "), Muted: true), new(story.Title, story.Address) } });
				}
				told.Add(new CWikiBlock { Paragraph = CWikiStoryPage.Paragraph(story), Hint = story.Pattern.Definition(w) });
				history.Blocks.InsertRange(at + 1, told);
				continue;
			}
			var section = new CWikiSection(story.Title);
			if (story.HasPage)
			{
				section.Text(new List<CWikiRun> { new(w.Text("WIKI_STORY_MAIN_ARTICLE", "Main article: "), Muted: true), new(story.Title, story.Address) });
			}
			section.Text(CWikiStoryPage.Paragraph(story));
			section.Explain(story.Pattern.Definition(w));
			// A streak is trivia: told in the page's Trivia chapter, not its body.
			if (story.Pattern.Trivia)
			{
				CWikiTrivia.Add(page, section);
			}
			else
			{
				page.Sections.Add(section);
			}
		}
	}
}
