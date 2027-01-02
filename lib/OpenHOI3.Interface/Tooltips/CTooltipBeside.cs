using System;

namespace OpenHOI3.Interface.Tooltips;

/// <summary>
/// Where the tooltip of a window's choice stands so that the choices can be read under it: beside the window, on the side with
/// more room, level with the choice; broken to the room there. Where neither side has room for words, over the window's text and
/// off the choices. *Ours*, for a window declared with <c>tooltips = beside</c>. See <c>docs/mechanics/tooltips.md</c>, section 8.
/// </summary>
public static class CTooltipBeside
{
	/// <summary>Between the window, or the choices, and the box.</summary>
	public const int Gap = 12;

	/// <summary>What the box keeps from the screen's edges.</summary>
	public const int Edge = 8;

	/// <summary>A side with less room than this has none: the words would be a column of single ones.</summary>
	public const int LeastWidth = 280;

	/// <summary>Less room than this in height is not taken where there is another place.</summary>
	public const int LeastHeight = 160;

	/// <summary>The room for the tooltip of the choice pointed at.</summary>
	public static CTooltipRoom Of(CTooltipRect window, CTooltipRect choices, CTooltipRect pointed, int screenWidth, int screenHeight)
	{
		int left = window.X - Gap - Edge, right = screenWidth - Edge - window.Right - Gap;
		if (Math.Max(left, right) < LeastWidth)
		{
			return Over(window, choices, pointed, screenWidth, screenHeight);
		}
		int height = screenHeight - 2 * Edge;
		return left > right ? new CTooltipRoom(ETooltipSide.Left, window.X - Gap, pointed.Y, left, height)
			: new CTooltipRoom(ETooltipSide.Right, window.Right + Gap, pointed.Y, right, height);
	}

	/// <summary>
	/// The room where neither side has any, or none for what cannot be broken, a table: above all the choices, over the window's
	/// text; where the choices begin too high for that above the one pointed at, or below it, whichever has more.
	/// </summary>
	public static CTooltipRoom Over(CTooltipRect window, CTooltipRect choices, CTooltipRect pointed, int screenWidth, int screenHeight)
	{
		int width = screenWidth - 2 * Edge;
		int all = choices.Y - Gap - Edge, one = pointed.Y - Gap - Edge, under = screenHeight - Edge - pointed.Bottom - Gap;
		if (all >= LeastHeight)
		{
			return new CTooltipRoom(ETooltipSide.Above, window.X, choices.Y - Gap, width, all);
		}
		return one >= under ? new CTooltipRoom(ETooltipSide.Above, window.X, pointed.Y - Gap, width, one)
			: new CTooltipRoom(ETooltipSide.Below, window.X, pointed.Bottom + Gap, width, under);
	}

	/// <summary>The corner of a box so large in that room, the whole of it on the screen.</summary>
	public static (int X, int Y) Place(CTooltipRoom room, int width, int height, int screenWidth, int screenHeight)
	{
		int x = room.Side == ETooltipSide.Left ? room.EdgeX - width : room.EdgeX;
		int y = room.Side == ETooltipSide.Above ? room.LineY - height : room.LineY;
		return (Math.Max(Edge, Math.Min(x, screenWidth - Edge - width)), Math.Max(Edge, Math.Min(y, screenHeight - Edge - height)));
	}
}
