using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// A story the sifter found in the record (<c>docs/mechanics/wiki.md</c>, section 4b): one match of a pattern - its
/// title, the hook a "Did you know" item is made of, the telling, and the pages it belongs to. Every figure in it is
/// one the record holds, by the pattern's rule, which its page prints.
/// </summary>
public sealed class CWikiStory
{
	public CWikiStory(CWikiStoryPattern pattern, string key, string title)
	{
		Pattern = pattern;
		Key = key;
		Title = title;
	}

	public CWikiStoryPattern Pattern { get; }

	/// <summary>What tells it from the pattern's other stories, made of the roles it binds (a unit, a province, a day), so its address holds as the record grows.</summary>
	public string Key { get; }

	public string Title { get; }

	/// <summary>The hour it came to its point - a recovery, a return, a sinking - or, still open, the hour it began; what the lists sort by.</summary>
	public long Hour { get; init; }

	/// <summary>Still open: a pocket still holding, an unbeaten run, a ship still afloat - told in the present, and shown among the developing stories.</summary>
	public bool Open { get; init; }

	/// <summary>The words after "… that " and before the question mark: "the 7th Division, driven out of Kiev …, took it back 559 days later".</summary>
	public List<CWikiRun> Hook { get; } = new();

	/// <summary>The story told, a paragraph a list of runs.</summary>
	public List<List<CWikiRun>> Telling { get; } = new();

	/// <summary>What else its page shows after the telling, under headings: a timeline of changes of hands, a list of battles.</summary>
	public List<CWikiSection> Sections { get; } = new();

	/// <summary>Its figure where stories of a pattern are ranked - a pocket's days, a run's battles - the greatest first; 0 for none.</summary>
	public long Weight { get; init; }

	/// <summary>Its line in the developing stories' box, for one still open: "Kiev pocket: 5 divisions cut off for 19 days".</summary>
	public List<CWikiRun>? Developing { get; init; }

	/// <summary>The pages it is part of - its unit's, its province's, its battle's - each of which tells it in a section of its own.</summary>
	public List<CWikiAddress> Subjects { get; } = new();

	/// <summary>The rows of its page's infobox.</summary>
	public List<CWikiInfoRow> Infobox { get; } = new();

	/// <summary>The province its page's "Show on map" centres on, 0 for none.</summary>
	public int Province { get; init; }

	/// <summary>
	/// The page its hook and its developing line lead to: its own (<c>wiki://story/&lt;pattern&gt;/&lt;key&gt;</c>), or, for a
	/// story with no page - a pocket still holding, a mod's - the page it is about.
	/// </summary>
	public CWikiAddress? Link { get; init; }

	/// <summary>Its own page's address.</summary>
	public CWikiAddress Address => new(EWikiKind.Story, Pattern.Key + "/" + Key);

	/// <summary>Where a reader is sent from a hook or a line: its own page, else the page it is about.</summary>
	public CWikiAddress Target => Link ?? Address;

	/// <summary>Whether it has a page of its own.</summary>
	public bool HasPage => Link is null;
}
