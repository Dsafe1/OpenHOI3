using System;
using System.Collections.Generic;
using OpenHOI3.Content.Gui;

namespace OpenHOI3.Interface;

/// <summary>
/// Where an element goes. An interface file gives a position in whole units and names
/// the point of the parent it is measured from; the element's upper left corner is that
/// point plus the position. See <c>docs/mechanics/interface.md</c>, section 3.
/// </summary>
public static class CGuiLayout
{
	/// <summary>The width and height of the canvas an interface file's units are measured on.</summary>
	public const int ReferenceWidth = 1920;
	public const int ReferenceHeight = 1080;

	/// <summary>The point an orientation names, as fractions of the parent's width and height.</summary>
	public static (float X, float Y) Anchor(EGuiOrientation orientation)
	{
		return orientation switch
		{
			EGuiOrientation.UpperRight => (1f, 0f),
			EGuiOrientation.LowerLeft => (0f, 1f),
			EGuiOrientation.LowerRight => (1f, 1f),
			EGuiOrientation.Center => (0.5f, 0.5f),
			EGuiOrientation.CenterUp => (0.5f, 0f),
			EGuiOrientation.CenterDown => (0.5f, 1f),
			_ => (0f, 0f),
		};
	}

	/// <summary>Where an element's upper left corner is inside a parent of that size.</summary>
	public static (float X, float Y) UpperLeft(CGuiType type, float parentWidth, float parentHeight)
	{
		(float x, float y) = Anchor(type.Orientation);
		return (x * parentWidth + type.Position.X, y * parentHeight + type.Position.Y);
	}

	/// <summary>
	/// How far every glyph is drawn from where the numbers put it: one unit to the
	/// right and one up. The original adds half a pixel to both coordinates of every
	/// corner of a glyph, in a space whose second axis points up, and beside its
	/// pictures that comes out as a whole pixel each way.
	/// See <c>docs/mechanics/interface.md</c>, section 6.
	/// </summary>
	public const int GlyphShiftX = 1;
	public const int GlyphShiftY = -1;

	/// <summary>
	/// Where a line of text starts inside its box, from the box's left edge, as the
	/// original's font works it out. Set left it starts at the border. Centred it is
	/// centred in the whole of the box's width from the border - half the box less
	/// half the line, each half cut to a whole number. Set right it ends at the box's
	/// right edge, and the border plays no part. A box measured from the upper right
	/// has the border added once more, whichever way it is set. A box measured from the centre has an arithmetic of its own:
	/// centred, half the widest line is taken off as well, so that a single line ends at the middle of the box and not around it; set
	/// right it starts as set left. <paramref name="widest"/> is the block's widest line, the line's own where it is not given.
	/// </summary>
	public static float TextStart(EGuiTextFormat format, EGuiOrientation orientation, int border, int boxWidth,
		float textWidth, float? widest = null)
	{
		if (orientation == EGuiOrientation.Center)
		{
			return format == EGuiTextFormat.Centre
				? border - (int)((widest ?? textWidth) / 2f) + boxWidth / 2 - (int)(textWidth / 2f)
				: border;
		}
		int origin = orientation == EGuiOrientation.UpperRight ? border : 0;
		return format switch
		{
			EGuiTextFormat.Centre => origin + border + boxWidth / 2 - (int)(textWidth / 2f),
			EGuiTextFormat.Right => origin + boxWidth - textWidth,
			_ => origin + border,
		};
	}

	/// <summary>
	/// How many lines a list box shows at once: as many of that height as go whole into
	/// the box's, the rest cut off the count and not off the line. The build queue's box
	/// is 280 high and its lines 40, which is seven; the brigade builder's is 300 and
	/// its lines 24, which is twelve with half a line's room left empty.
	/// </summary>
	public static int ListRows(int boxHeight, float lineHeight)
	{
		return lineHeight > 0f && boxHeight > 0 ? (int)(boxHeight / lineHeight) : 0;
	}

	/// <summary>
	/// Ours: how high each row of a declared list is whose rows share its height (<c>docs/mechanics/uilanguage.md</c>, section 10.3,
	/// <c>share</c>) - an equal part of what the gaps between the lines leave, in whole units, held between the two figures: a list with
	/// more rows than have <paramref name="least"/> scrolls, one with few has no giant ones.
	/// </summary>
	public static float RowShare(float height, int rows, int across, float gap, float least, float most)
	{
		int lines = (rows + Math.Max(across, 1) - 1) / Math.Max(across, 1);
		return lines <= 0 ? least : Math.Max(least, Math.Min(most, MathF.Floor((height - (lines - 1) * gap) / lines)));
	}

	/// <summary>
	/// Where a list of entries' own heights puts each entry, as the original lays it out: none hidden, from the border
	/// down and touching, where they all fit the box's height less the border; otherwise from <paramref name="share"/> of
	/// what does not fit - nought with no bar - each entry beginning at or past it and before it and the box's height less
	/// both borders shown, the rest hidden whole, and one whose foot runs past that height hidden too. A hidden entry's
	/// place is nought. Single precision where the original's is. See <c>docs/mechanics/interface.md</c>, section 2.
	/// </summary>
	/// <returns>Whether the entries overflow the box, and each one's top, where it is shown.</returns>
	public static (bool Overflows, int?[] Tops) ByHeights(IReadOnlyList<int> heights, int boxHeight, int border, float share)
	{
		var tops = new int?[heights.Count];
		int total = 0;
		foreach (int height in heights)
		{
			total += height;
		}
		if (total <= boxHeight - border)
		{
			int down = border;
			for (int index = 0; index < heights.Count; index++)
			{
				tops[index] = down;
				down += heights[index];
			}
			return (false, tops);
		}
		float from = (float)((double)(float)(total + 2 * border - boxHeight) * share);
		int view = boxHeight - 2 * border;
		int above = 0;
		int shown = 0;
		int y = border;
		for (int index = 0; index < heights.Count; index++)
		{
			int tall = heights[index];
			if (!(from > (float)above) && (double)from + boxHeight - (float)(2 * border) > (double)(float)above)
			{
				int top = y;
				y += tall;
				shown += tall;
				if (shown <= view)
				{
					tops[index] = top;
				}
			}
			above += tall;
		}
		return (true, tops);
	}

	/// <summary>
	/// The part of a sprite sheet one frame takes, as fractions of the texture's width:
	/// where it starts and how wide it is. Frames are counted from one, as the original
	/// counts them; a number outside the sheet gets the nearest frame that is in it.
	/// </summary>
	public static (float Start, float Width) FrameRegion(int frame, int frameCount)
	{
		if (frameCount < 1)
		{
			frameCount = 1;
		}
		int index = frame < 1 ? 0 : frame > frameCount ? frameCount - 1 : frame - 1;
		return ((float)index / frameCount, 1f / frameCount);
	}
}
