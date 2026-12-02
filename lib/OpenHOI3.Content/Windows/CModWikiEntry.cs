namespace OpenHOI3.Content.Windows;

/// <summary>
/// An article a mod writes for the Wiki (<c>docs/mechanics/wiki.md</c>, section 6): a file of <c>script/openhoi/wiki/</c>,
/// named by its path below that folder without <c>.lua</c>; its title's and its category's localisation keys; its place
/// in its category; and, where it adds sections to the Wiki's own pages rather than being a page itself, the kind of
/// page it adds to - <c>country</c>, <c>battle</c>, <c>leader</c>... as the addresses name them.
/// </summary>
public sealed record CModWikiEntry(string Name, string Title, string Category, int Order, string Extends)
{
	/// <summary>Whether it is a page of its own, at <c>wiki://article/</c> and its name.</summary>
	public bool IsArticle => Extends.Length == 0;
}
