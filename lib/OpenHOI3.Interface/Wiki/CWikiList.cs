using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Items of a kind: <see cref="Inline"/>, one flowing line - "A, B, C and 12 more", the rest opening on a click - or
/// else a bullet each, hanging, with no space between them. Every name in it is a link, countries with their flags.
/// </summary>
public sealed class CWikiList
{
	public List<List<CWikiRun>> Items { get; } = new();

	public bool Inline { get; init; }

	/// <summary>How many items are drawn before "and N more" (inline) or "Show all" (bullets); 0 for all of them.</summary>
	public int Cap { get; init; }

	/// <summary>
	/// Each item's depth, 0 the first, by its place in <see cref="Items"/>: a list of the player's notes, <c>**</c> a step in
	/// (<c>wiki.md</c>, section 8.1); none for a list of one depth.
	/// </summary>
	public List<int> Depths { get; } = new();

	/// <summary>Whether each item is numbered (<c>#</c>) rather than a bullet, by its place; none for a list of bullets.</summary>
	public List<bool> Numbers { get; } = new();

	/// <summary>
	/// What stands before an item: a bullet, or its number at its depth - counted from the first item of its depth after a
	/// shallower one, or one not numbered - and a stop: "3.".
	/// </summary>
	public string Marker(int item)
	{
		if (item >= Numbers.Count || !Numbers[item])
		{
			return "•";
		}
		int depth = DepthOf(item), count = 1;
		for (int i = item - 1; i >= 0; i--)
		{
			int d = DepthOf(i);
			if (d < depth || (d == depth && (i >= Numbers.Count || !Numbers[i])))
			{
				break;
			}
			if (d == depth)
			{
				count++;
			}
		}
		return count + ".";
	}

	/// <summary>An item's depth, 0 where none is given.</summary>
	public int DepthOf(int item) => item < Depths.Count ? Depths[item] : 0;
}
