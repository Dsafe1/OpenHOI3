using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A table drawn as a gallery (<c>docs/mechanics/wiki.md</c>, section 4, <i>Government</i> and <i>Laws</i>; section 5,
/// <i>Galleries</i>): a box a row, each as wide as the others, packed in rows centred in the width each row has - beside the
/// infobox the narrow width, below it the page's. A box is a small officeholder's infobox: its row's cell in a band, a
/// picture or a row of pips, then lines, each a cell of its row or words of its own. The rows stay the table's, so what
/// reads a table - find in page, the dated links of a past page, the page's text a comparison reads, SaveCheck's dump -
/// reads a gallery unchanged; and the window's switch draws the table instead, which keeps what a box leaves out.
/// </summary>
public sealed class CWikiGallery
{
	/// <summary>A box's width, in the Wiki's units of the text's size, so that it grows with the text.</summary>
	public const float BoxWidth = 160f;

	/// <summary>The gap between two boxes, across and down, in the same units.</summary>
	public const float Gap = 8f;

	/// <summary>A picture's height, in the same units: a portrait of the files' 36 by 50 at twice its size. Its width is by the picture's own shape.</summary>
	public const float PictureHeight = 100f;

	/// <summary>The column whose cell is a box's band, at its top.</summary>
	public int Band { get; init; }

	/// <summary>The column whose cell's first link a box's picture leads to; -1 for none.</summary>
	public int PictureLink { get; init; } = -1;

	/// <summary>
	/// The picture of a box with none of its own, or whose own is not there: a path below the install or a sprite's name;
	/// null for none, and the box then has no picture.
	/// </summary>
	public string? Placeholder { get; init; }

	/// <summary>Each row's box, in the rows' order: one a row.</summary>
	public List<CWikiGalleryBox> Boxes { get; } = new();

	/// <summary>The rows in the order the gallery shows them; all of them, in the rows' own order, where it is empty.</summary>
	public List<int> Order { get; } = new();

	/// <summary>The rows in the order shown, never a row the table does not have.</summary>
	public IEnumerable<int> Shown(CWikiTable table) =>
		(Order.Count > 0 ? Order : Enumerable.Range(0, table.Rows.Count)).Where(i => i >= 0 && i < table.Rows.Count && i < Boxes.Count);

	/// <summary>
	/// The rows ordered by a figure each, the smallest first, those of one figure in the rows' own order: by when each
	/// took office or came into force, -1 for the start, oldest first.
	/// </summary>
	public void OrderBy(IReadOnlyList<long> keys)
	{
		Order.Clear();
		Order.AddRange(Enumerable.Range(0, keys.Count).OrderBy(i => keys[i]));
	}

	/// <summary>How many boxes stand in a row of a width: as many as fit with their gaps, one at least.</summary>
	public static int Across(float width, float box, float gap) => Math.Max(1, (int)Math.Floor((width + gap) / (box + gap)));

	/// <summary>Where a row of so many boxes starts, from the left of its width, to stand centred in it; never left of it.</summary>
	public static float Left(float width, int count, float box, float gap) => Math.Max(0, (width - (count * box + Math.Max(0, count - 1) * gap)) / 2);
}
