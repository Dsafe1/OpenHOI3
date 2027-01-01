namespace OpenHOI3.Interface.Map;

/// <summary>
/// A tree the map plants: its pixel, x a column and y counted from the south; the province there, for the weather mode's
/// snow; its tree type; its kind, the row of the type's sheet, 0 to 3 - or whatever else a mod's <c>terrain.txt</c> makes of
/// it; and whether its province is land, which lifts it by 0.02 (<c>docs/mechanics/mapdraw.md</c>, section 4). Kept in
/// twelve bytes, where a whole number for each took twenty-four: there are a million (<c>docs/performance.md</c>, section 52).
/// </summary>
public readonly record struct CTreePoint
{
	// A pixel of the map and a province's number are sixteen bits wherever the map has them.
	private readonly ushort _x, _y, _province, _type;

	/// <summary>The kind, and in its lowest bit whether the province is land.</summary>
	private readonly int _kindAndLand;

	public CTreePoint(int x, int y, int province, int type, int kind, bool onLand)
	{
		_x = checked((ushort)x);
		_y = checked((ushort)y);
		_province = checked((ushort)province);
		_type = checked((ushort)type);
		_kindAndLand = kind * 2 + (onLand ? 1 : 0);
	}

	public int X => _x;
	public int Y => _y;
	public int Province => _province;
	public int Type => _type;
	public int Kind => _kindAndLand >> 1;
	public bool OnLand => (_kindAndLand & 1) != 0;
}
