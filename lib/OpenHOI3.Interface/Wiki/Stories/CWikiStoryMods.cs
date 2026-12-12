using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Windows;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// The mods' story patterns (<c>docs/mechanics/wiki.md</c>, section 6.10): each article with <c>extends = "stories"</c>
/// built once for the record as last read - on the frame's thread, as a page is finished, its Lua being that thread's -
/// and its stories kept in the index beside the engine's. A page made before they were gathered for its record is given
/// them as it is finished: a hook in "Did you know", their lines among the developing stories, their sections on the
/// stories' index and on the pages they are about.
/// </summary>
public static class CWikiStoryMods
{
	/// <summary>What an article's <c>extends</c> says to be a story pattern.</summary>
	public const string Extends = "stories";

	/// <summary>The mods' stories gathered for the record, where they are not yet; whether they were gathered now.</summary>
	public static bool Gather(CWikiRecord r, IModWiki? wiki, string player)
	{
		if (r.Stories.Mods is not null)
		{
			return false;
		}
		var mods = new List<(CWikiStoryPattern Pattern, List<CWikiStory> Stories)>();
		foreach (CModWikiEntry entry in wiki?.Entries.Where(e => e.Extends == Extends) ?? Enumerable.Empty<CModWikiEntry>())
		{
			if (wiki!.Build(r.State, entry, player, "") is not { } content)
			{
				continue;
			}
			var pattern = new CWikiModStoryPattern(entry.Name, entry.Title.Length > 0 ? r.Words.Game(entry.Title) : entry.Name, content.Definition);
			mods.Add((pattern, content.Stories.Select(s => Story(r, pattern, s)).ToList()));
		}
		r.Stories.Mods = mods;
		return mods.Count > 0;
	}

	/// <summary>A mod's story as the Wiki keeps it: no page of its own, its hook and line leading to its subject, or to the stories' index.</summary>
	private static CWikiStory Story(CWikiRecord r, CWikiStoryPattern pattern, CModWikiStory given)
	{
		CWikiAddress? subject = given.Subject.Length > 0 ? CWikiAddress.Parse(given.Subject) : null;
		var story = new CWikiStory(pattern, given.Key, given.Title)
		{
			Open = given.Open,
			Developing = given.Open && given.Developing.Length > 0 ? CWikiMarkup.Runs(given.Developing, r) : null,
			Link = subject ?? new CWikiAddress(EWikiKind.Stories, ""),
		};
		if (given.Hook.Length > 0)
		{
			story.Hook.AddRange(CWikiMarkup.Runs(given.Hook, r));
		}
		if (given.Text.Length > 0)
		{
			story.Telling.Add(CWikiMarkup.Runs(given.Text, r));
		}
		if (subject is { } about)
		{
			story.Subjects.Add(about);
		}
		return story;
	}

	/// <summary>
	/// A page made being finished: the mods' stories gathered where they are not, and, where they were gathered now - so
	/// the page was made without them - added to it as the page would have had them.
	/// </summary>
	public static void Finish(CWikiRecord r, IModWiki? wiki, CWikiPage page, string player, CWikiAccess access)
	{
		if (!Gather(r, wiki, player))
		{
			return;
		}
		var mods = r.Stories.Mods!;
		CWikiWords w = r.Words;
		switch (page.Address.Kind)
		{
			case EWikiKind.Main:
			{
				var pools = mods.Select(m => m.Stories.Where(s => s.Hook.Count > 0).ToList()).Where(p => p.Count > 0).ToList();
				string heading = w.Text("WIKI_MAIN_DID_YOU_KNOW", "Did you know…");
				if (pools.Count > 0 && page.Sections.FirstOrDefault(s => s.Heading == heading)?.Blocks.FirstOrDefault(b => b.List is not null)?.List is { } know)
				{
					var pool = r.Rotation is { } draw ? pools[draw.Next(pools.Count)] : pools[0];
					var hook = r.Rotation is { } again ? pool[again.Next(pool.Count)] : pool[^1];
					know.Items.Insert(0, CWikiLinks.Join(CWikiLinks.Plain(w.Text("WIKI_DYK_THAT_LEAD", "… that ")), hook.Hook, CWikiLinks.Plain("?")));
				}
				var lines = mods.SelectMany(m => m.Stories.Where(s => s.Open && s.Developing is not null).Take(CWikiStoryBoxes.DevelopingOfOne)).Select(s => s.Developing!).ToList();
				if (lines.Count > 0)
				{
					string developing = w.Text("WIKI_MAIN_DEVELOPING", "Developing stories");
					var box = page.Sections.FirstOrDefault(s => s.Heading == developing);
					if (box is null)
					{
						box = new CWikiSection(developing);
						box.Blocks.Add(new CWikiBlock { List = new CWikiList() });
						int news = page.Sections.FindIndex(s => s.Heading == w.Text("WIKI_MAIN_NEWS", "In the news"));
						page.Sections.Insert(news >= 0 ? news + 1 : page.Sections.Count, box);
					}
					box.Blocks.First(b => b.List is not null).List!.Items.AddRange(lines);
				}
				break;
			}
			case EWikiKind.Stories when page.Address.Id.Length == 0:
				foreach ((CWikiStoryPattern pattern, List<CWikiStory> stories) in mods)
				{
					if (CWikiStoriesPage.Section(r, pattern, stories) is { } section)
					{
						page.Sections.Add(section);
					}
				}
				break;
			default:
				CWikiStoryBoxes.AddTo(r, page, mods.SelectMany(m => m.Stories), access);
				break;
		}
	}
}
