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

	/// <summary>
	/// The pages a name may mean, where several are named it exactly: <c>wiki://disambiguation/</c> and the name
	/// (<c>wiki://disambiguation/Berlin</c>).
	/// </summary>
	Disambiguation,

	/// <summary>
	/// A page reached by a name it had before: <c>wiki://redirect/</c>, the page's kind and id, and the old name
	/// (<c>wiki://redirect/battle-2206/Battle of Pinerolo</c>) - the page itself, "(Redirected from …)" under its title.
	/// </summary>
	Redirect,

	/// <summary>A category, the pages that share a fact, by its key: <c>wiki://category/battles-1940</c>.</summary>
	Category,

	/// <summary>A list article, its members ranked by a figure: <c>wiki://list/bloodiest-battles</c>.</summary>
	List,

	/// <summary>Every list article: <c>wiki://lists</c>.</summary>
	Lists,

	/// <summary>A year of the playthrough: <c>wiki://year/1940</c>.</summary>
	Year,

	/// <summary>A country's commanders, a sortable table a service, by its tag: <c>wiki://leaders/GER</c>.</summary>
	Leaders,

	/// <summary>A leader's trait, by its key in <c>common/traits.txt</c>: <c>wiki://trait/desert_fox</c>.</summary>
	Trait,

	/// <summary>Every trait a commander may have, a sortable table: <c>wiki://traits</c>.</summary>
	Traits,

	/// <summary>
	/// An event the record saw fire, by its id: <c>wiki://event/1234</c> - its picture, text, options and the option chosen,
	/// and every time it fired. A hidden event, one whose window would show no words, has none.
	/// </summary>
	Event,

	/// <summary>An article the player wrote, by its name: <c>wiki://note/War plan</c> (section 8). The player's own, never the Wiki's.</summary>
	Note,

	/// <summary>The player's notes on a page, by the page's address: <c>wiki://talk/battle/2206</c> (section 8).</summary>
	Talk,

	/// <summary>
	/// A place of victory points held inside an encirclement for a month or more, by the pocket's number:
	/// <c>wiki://siege/12</c> - "Siege of Leningrad" (<see cref="CWikiSiegePage"/>).
	/// </summary>
	Siege,
	/// <summary>A country's roll of honour: every division, air wing and ship it lost, war by war, by its tag: <c>wiki://memorial/GER</c>.</summary>
	Memorial,

	/// <summary>A war's memorial wall: every loss of both sides in the order they fell, by the war's number: <c>wiki://wall/5</c>.</summary>
	Wall,

	/// <summary>The ships sunk in a month, a section a day: <c>wiki://shipwrecks/1941-05</c>; their index, <c>wiki://shipwrecks</c>.</summary>
	Shipwrecks,

	/// <summary>
	/// The record book: its index, <c>wiki://records</c>; a year's leaders, <c>wiki://records/1941</c>; a country's
	/// records, <c>wiki://records/GER</c>.
	/// </summary>
	Records,

	/// <summary>
	/// The battles between two commanders, units or countries, a list: <c>wiki://versus/leader-230-501</c>,
	/// <c>wiki://versus/unit-12-345</c>, <c>wiki://versus/country-GER-FRA</c>.
	/// </summary>
	Versus,

	/// <summary>A country's post and everyone who held it, by its tag and the post's key: <c>wiki://office/GER-armament_minister</c>.</summary>
	Office,

	/// <summary>A government, from one head of government's taking office to the next's, by its tag and number: <c>wiki://cabinet/GER-2</c>.</summary>
	Cabinet,

	/// <summary>
	/// An article on one subject across every country, by its key: <c>wiki://topic/mobilisation</c>, <c>wiki://topic/neutrals</c>,
	/// <c>wiki://topic/production</c>.
	/// </summary>
	Topic,

	/// <summary>A mod laid over the install, by its name as its <c>.mod</c> file gives it: <c>wiki://mod/BlackICE 15.1</c>.</summary>
	Mod,
	/// <summary>
	/// A country's weekly newspaper, an issue by its tag and the day it is dated: <c>wiki://paper/GER/1940-05-18</c> - any
	/// day opens the issue that covers it; the tag alone, the latest.
	/// </summary>
	Paper,
	/// <summary>A day of the playthrough, what happened on it, by its date: <c>wiki://day/1941-06-22</c>.</summary>
	Day,

	/// <summary>A story the sifter found in the record, by its pattern and key: <c>wiki://story/return/1204-3051-512</c>.</summary>
	Story,

	/// <summary>
	/// The stories: <c>wiki://stories</c> every pattern's, <c>wiki://stories/return</c> one pattern's, and
	/// <c>wiki://stories/unusual</c> the unusual articles.
	/// </summary>
	Stories,

	/// <summary>
	/// A page's history (section 9): <c>wiki://history/country/GER</c>, the months in which the record told something of its
	/// subject, each a link to the page as it read at the month's end and to what changed in it.
	/// </summary>
	History,

	/// <summary>
	/// A page compared between two days (section 9): <c>wiki://compare/1939-09-01/1940-09-01/country/GER</c>, the lines of the
	/// page as it read on the first that the second has not, and those the second has that the first had not.
	/// </summary>
	Compare,

	/// <summary>The Wiki's page about itself, <c>wiki://special</c>: what it runs on, the mods laid over the game, its credits (<see cref="CWikiSpecialPage"/>).</summary>
	Special,

	/// <summary>
	/// A command, not a page (section 5, <i>URL commands</i>): <c>wiki://export/table?page=country/GER&amp;n=3</c> saves what
	/// the menus save, asking where; its id is everything after <c>export/</c>, read by <see cref="CWikiCommands"/>. It has no
	/// page and is never kept in a tab's history.
	/// </summary>
	Export,

	/// <summary>
	/// A decision the record saw taken, by its name: <c>wiki://decision/anschluss</c> - its text, what it did, the events it
	/// fires and every time it was taken. One with no title in words has none (<see cref="CWikiDecisionPage"/>).
	/// </summary>
	Decision,

	/// <summary>Every decision with a title taken, a sortable table: <c>wiki://decisions</c>.</summary>
	Decisions,
}
