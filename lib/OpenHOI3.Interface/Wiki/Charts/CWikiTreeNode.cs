using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>
/// A box of an order of battle drawn as a tree (<see cref="EWikiChartStyle.Tree"/>; <c>wiki.md</c>, section 5b): a unit,
/// or the country at the top, with what it says - its words already the page's - and the units under it in the order
/// the game's browser keeps them. A headquarters' children hang under it in a row; the others under one in a column.
/// </summary>
public sealed class CWikiTreeNode
{
	/// <summary>
	/// What it is known by when it is opened or shut: its unit's number, nought for the country at the top. The units
	/// under no headquarters of one (<see cref="CWikiTreeLayout.LeavesKey"/>) are known by a key of their own.
	/// </summary>
	public int Key { get; init; }

	/// <summary>Its name as the box writes it, a colour escape taken out.</summary>
	public string Name { get; init; } = "";

	/// <summary>How many crosses over the box - its size, as the game's counter marks it - nought for none.</summary>
	public int Size { get; init; }

	/// <summary>Whether it commands: a headquarters, or the country at the top, whose children hang in a row under it.</summary>
	public bool Headquarters { get; init; }

	/// <summary>What kind of unit it is, which tints its box slightly: none for the country at the top.</summary>
	public EWikiUnitTint Tint { get; init; }

	/// <summary>Its commander's rank and name, empty where it has none; his page.</summary>
	public string Rank { get; init; } = "";

	public string Commander { get; init; } = "";

	public CWikiAddress? CommanderLink { get; init; }

	/// <summary>Where a headquarters stands, empty for none; the place's page.</summary>
	public string Place { get; init; } = "";

	public CWikiAddress? PlaceLink { get; init; }

	/// <summary>Its page, and what it says on hover.</summary>
	public CWikiAddress? Link { get; init; }

	public string Tip { get; init; } = "";

	/// <summary>Its footnote's number, where its name is too long for its box: nought for none.</summary>
	public int Note { get; set; }

	/// <summary>
	/// A headquarters': what is under it at every level, in words ("four divisions and one air wing"), beside it while
	/// shut; and the units directly under it that command nothing, a line a kind ("103 divisions"), the box that stands
	/// for them while they are shut.
	/// </summary>
	public string Under { get; init; } = "";

	public List<string> LeafWords { get; } = new();

	/// <summary>A headquarters': what is under it at every level, a line a kind, beside its plus while it is shut.</summary>
	public List<string> UnderWords { get; } = new();

	public List<CWikiTreeNode> Children { get; } = new();
}
