using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A page's filters (<c>docs/mechanics/wiki.md</c>, section 4, <i>Filters</i>), drawn under its lead: its filters a row of
/// choices each, a box to search its names, how much it shows of how much, and a way back to all of it. Every choice is
/// an address - the page's own with its query (<see cref="CWikiQuery"/>) set - so that choosing opens that page, Back
/// undoes it, a link or the savegame tool carries it, and the tab keeps it for as long as it shows that page; nothing of
/// it is the game's. What the page says, not how it is drawn: the window draws it.
/// </summary>
public sealed class CWikiFilterBar
{
	/// <summary>The page's address as filtered now: what a search typed is set into.</summary>
	public CWikiAddress Address { get; init; }

	public List<CWikiFilterGroup> Groups { get; } = new();

	/// <summary>The label of the box that searches names, and its key in the query; no box where the key is empty.</summary>
	public string SearchLabel { get; init; } = "";

	public string SearchKey { get; init; } = "";

	/// <summary>The words in the box before anything is typed: what it searches.</summary>
	public string SearchHint { get; init; } = "";

	/// <summary>What is searched for now, as the query holds it; empty for nothing.</summary>
	public string SearchText { get; init; } = "";

	/// <summary>How much the page shows of how much, "176 of 2,698 units in service and 9 of 5,113 gone shown"; empty where it is not filtered.</summary>
	public string Shown { get; init; } = "";

	/// <summary>The page unfiltered, and the words of the link to it; null where it is not filtered.</summary>
	public CWikiAddress? Reset { get; init; }

	public string ResetLabel { get; init; } = "";

	/// <summary>What of the query the page could not read, each a line: a filter it has not, a choice no filter offers.</summary>
	public List<string> Faults { get; } = new();

	/// <summary>The page's address searched for a text - the text set into its query, none for empty - the other filters kept.</summary>
	public CWikiAddress Searched(string text) => CWikiQuery.With(Address, SearchKey, text);

	/// <summary>
	/// The filters set, in words, for a page saved, where no bar is drawn: "Filtered - Kind: Land; Name: “patton”. 2 of
	/// 2,698 units in service and 0 of 5,113 gone shown."; empty where none is set.
	/// </summary>
	public string Summary(CWikiWords w)
	{
		var set = new List<string>();
		foreach (CWikiFilterGroup group in Groups)
		{
			if (group.Options.Count > 0 && group.Chosen is { } chosen && !ReferenceEquals(chosen, group.Options[0]))
			{
				set.Add(w.Text("WIKI_FILTER_SET", "$FILTER$: $CHOICE$", ("FILTER", group.Label), ("CHOICE", chosen.Label)));
			}
		}
		if (SearchText.Length > 0)
		{
			set.Add(w.Text("WIKI_FILTER_SET_TEXT", "$FILTER$: “$TEXT$”", ("FILTER", SearchLabel), ("TEXT", SearchText)));
		}
		return set.Count == 0 ? "" : w.Text("WIKI_FILTER_SUMMARY", "Filtered - $FILTERS$. $SHOWN$.", ("FILTERS", string.Join("; ", set)), ("SHOWN", CWikiWords.Capital(Shown)));
	}
}
