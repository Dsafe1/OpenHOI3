namespace OpenHOI3.Interface.Tooltips;

/// <summary>A rectangle of the canvas a tooltip is placed by, in whole units.</summary>
public readonly record struct CTooltipRect(int X, int Y, int Width, int Height)
{
	public int Right => X + Width;
	public int Bottom => Y + Height;
}
