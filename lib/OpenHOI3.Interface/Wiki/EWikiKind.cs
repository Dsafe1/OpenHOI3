namespace OpenHOI3.Interface.Wiki;

/// <summary>What an the Wiki page is of (<c>docs/mechanics/wiki.md</c>): its address's first word.</summary>
public enum EWikiKind
{
	War,
	Battle,
	Leader,
	Unit,
	Country,

	/// <summary>The main page, <c>wiki://main</c>.</summary>
	Main,

	/// <summary>A war's campaign, by its id: its first battle's number.</summary>
	Campaign,

	/// <summary>A sortable list of battles: <c>wiki://battles/war-5</c>, <c>wiki://battles/campaign-2206</c>.</summary>
	Battles,

	Province,

	/// <summary>A ship, by its id as a brigade of its fleet.</summary>
	Ship,

	/// <summary>An encirclement, by its number.</summary>
	Pocket,

	/// <summary>A member of a government, by his country's tag and his number: <c>wiki://minister/GER-1001</c>.</summary>
	Minister,

	/// <summary>Every country of the playthrough, a sortable list: <c>wiki://countries</c>.</summary>
	Countries,

	/// <summary>A page of a mod's window, drawn by its own Lua: <c>wiki://page/country_info/conversion</c>.</summary>
	Page,

	/// <summary>The mod's pages and articles by their tab or category: <c>wiki://pages</c>, or one of them by its key.</summary>
	Pages,

	/// <summary>An article a mod writes for the Wiki: <c>wiki://article/</c> and its file's name.</summary>
	Article,

	/// <summary>
	/// The pages a search finds, a section of each kind: <c>wiki://search/</c> and the text as typed, spaces and all
	/// (<c>wiki://search/battle of berlin</c>); one escaped as a link escapes it (<c>%20</c>) is read the same.
	/// </summary>
	Search,

	/// <summary>A country's order of battle, its units now and those gone, by its tag: <c>wiki://oob/GER</c>.</summary>
	Oob,
}
