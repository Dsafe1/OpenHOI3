using System;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// One army's land as the cells of a <see cref="CWikiVideoLetterGrid"/> hold it in a frame (<c>docs/mechanics/video.md</c>,
/// section 4, <i>Lettered</i>): its cells, their box, their middle and the direction they are longest in. In cells, y
/// counting down from the view's northern edge.
/// </summary>
public sealed class CWikiVideoLetterShape
{
	private readonly CWikiVideoLetterGrid _grid;
	private double _sx, _sy, _sxx, _syy, _sxy;

	public CWikiVideoLetterShape(CWikiVideoLetterGrid grid, int index)
	{
		_grid = grid;
		Index = index;
	}

	public int Index { get; }

	public int Cells { get; private set; }

	public int MinX { get; private set; } = int.MaxValue;

	public int MinY { get; private set; } = int.MaxValue;

	public int MaxX { get; private set; } = int.MinValue;

	public int MaxY { get; private set; } = int.MinValue;

	internal void Add(int x, int y)
	{
		Cells++;
		MinX = Math.Min(MinX, x);
		MinY = Math.Min(MinY, y);
		MaxX = Math.Max(MaxX, x);
		MaxY = Math.Max(MaxY, y);
		double cx = x + 0.5, cy = y + 0.5;
		_sx += cx;
		_sy += cy;
		_sxx += cx * cx;
		_syy += cy * cy;
		_sxy += cx * cy;
	}

	/// <summary>Whether a point, in cells, lies in a cell of the shape.</summary>
	public bool Holds(double x, double y) => x >= 0 && y >= 0 && _grid.AreaAt((int)x, (int)y) == Index;

	/// <summary>The middle of its cells.</summary>
	public (double X, double Y) Middle => Cells == 0 ? (0, 0) : (_sx / Cells, _sy / Cells);

	/// <summary>
	/// The direction its cells are longest in (their principal axis), in degrees turned counter-clockwise from level, from
	/// -90 to 90; 0 for a shape as long every way.
	/// </summary>
	public double Axis
	{
		get
		{
			if (Cells < 2)
			{
				return 0;
			}
			(double mx, double my) = Middle;
			double xx = _sxx / Cells - mx * mx, yy = _syy / Cells - my * my, xy = _sxy / Cells - mx * my;
			if (Math.Abs(xx - yy) < 1e-9 && Math.Abs(xy) < 1e-9)
			{
				return 0;
			}
			// The axis in the picture's terms, y down; turned counter-clockwise as seen, y up.
			double down = 0.5 * Math.Atan2(2 * xy, xx - yy) * 180 / Math.PI;
			return -down;
		}
	}
}
