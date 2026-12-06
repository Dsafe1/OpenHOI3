using System;

namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>
/// A shape of a laid-out chart (<see cref="CWikiChartLayout"/>), in the chart's own units - its width as it was laid out,
/// y counting down - which a renderer scales to the screen or writes as SVG. Its colour is a role (<see cref="EWikiInk"/>);
/// what it says on hover and the page it opens go with it. The words on it are the page's, already written.
/// </summary>
public sealed class CWikiShape
{
	public EWikiShapeKind Kind { get; init; }

	/// <summary>x and y by turns; a rectangle's left, top, width and height; a text's point.</summary>
	public double[] Points { get; init; } = Array.Empty<double>();

	public EWikiInk Ink { get; init; }

	/// <summary>The palette's place for a side's ink, <c>0xRRGGBB</c> for a colour of its own, the step for a level.</summary>
	public int Colour { get; init; }

	/// <summary>A line's width in the chart's units.</summary>
	public double Stroke { get; init; } = 1;

	/// <summary>How opaque a fill or a line is, nought to one; for a shade, how many times its light wash.</summary>
	public double Alpha { get; init; } = 1;

	public bool Dashed { get; init; }

	/// <summary>
	/// A polygon that is a band: its first half of points one edge from end to end, its second half the other edge back,
	/// as many - so a renderer that fills only convex shapes may fill it a four-sided piece at a time.
	/// </summary>
	public bool Strip { get; init; }

	public string? Text { get; init; }

	public EWikiAnchor Anchor { get; init; }

	/// <summary>A text in the page's bold.</summary>
	public bool Bold { get; init; }

	/// <summary>What the shape says on hover: every figure in it exact, as the page states its figures.</summary>
	public string? Tip { get; init; }

	public CWikiAddress? Link { get; init; }

	/// <summary>A tree's box or mark that opens or shuts what hangs under it, by its key (<see cref="CWikiTreeNode.Key"/>); null for none.</summary>
	public int? Toggle { get; init; }

	/// <summary>Whether a click on a <see cref="Toggle"/> opens what hangs there, being shut, rather than shutting it.</summary>
	public bool Opens { get; init; }

	/// <summary>Whether a point lies in a filled or hit shape: inside its rectangle, or its polygon by the even-odd rule.</summary>
	public bool Contains(double x, double y)
	{
		if (Kind == EWikiShapeKind.Rect)
		{
			return Points.Length >= 4 && x >= Points[0] && x <= Points[0] + Points[2] && y >= Points[1] && y <= Points[1] + Points[3];
		}
		if (Kind is not (EWikiShapeKind.Polygon or EWikiShapeKind.Hit) || Points.Length < 6)
		{
			return false;
		}
		bool inside = false;
		int n = Points.Length / 2;
		for (int i = 0, j = n - 1; i < n; j = i++)
		{
			double xi = Points[2 * i], yi = Points[2 * i + 1], xj = Points[2 * j], yj = Points[2 * j + 1];
			if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi)
			{
				inside = !inside;
			}
		}
		return inside;
	}

	/// <summary>A rectangle as a shape of its kind.</summary>
	public static double[] Box(double left, double top, double width, double height) => new[] { left, top, width, height };

	/// <summary>A rectangle as a polygon's points: a hit region.</summary>
	public static double[] Corners(double left, double top, double width, double height) =>
		new[] { left, top, left + width, top, left + width, top + height, left, top + height };
}
