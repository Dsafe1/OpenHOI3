namespace OpenHOI3.Interface.Tooltips;

/// <summary>The room a tooltip has beside a window: the side, the edge and the line it stands at, and how wide and high it may be.</summary>
/// <param name="EdgeX">What it keeps to across: its right edge on the left of the window, its left edge otherwise.</param>
/// <param name="LineY">What it keeps to in height: its foot where it stands above, its top otherwise.</param>
public readonly record struct CTooltipRoom(ETooltipSide Side, int EdgeX, int LineY, int Width, int Height)
{
	public bool IsBeside => Side is ETooltipSide.Left or ETooltipSide.Right;
}
