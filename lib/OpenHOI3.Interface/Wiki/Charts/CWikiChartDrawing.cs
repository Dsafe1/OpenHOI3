using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>A chart laid out (<see cref="CWikiChartLayout"/>): its size in its own units, and its shapes, the first at the bottom.</summary>
public sealed class CWikiChartDrawing
{
	public CWikiChartDrawing(double width, double height)
	{
		Width = width;
		Height = height;
	}

	public double Width { get; }

	public double Height { get; set; }

	public List<CWikiShape> Shapes { get; } = new();

	/// <summary>Where across a reader's eye starts on a chart wider than the page, in its units: a tree's top; -1 for its left.</summary>
	public double Focus { get; set; } = -1;

	/// <summary>Shapes to go on top of all the rest as the chart is finished: the regions of its marked days.</summary>
	public List<CWikiShape> Over { get; } = new();

	/// <summary>
	/// What answers the mouse at a point: the last shape there with a tip, a link or a toggle - the one drawn on top - or null.
	/// </summary>
	public CWikiShape? At(double x, double y)
	{
		for (int i = Shapes.Count - 1; i >= 0; i--)
		{
			CWikiShape s = Shapes[i];
			if ((s.Tip is not null || s.Link is not null || s.Toggle is not null) && s.Contains(x, y))
			{
				return s;
			}
		}
		return null;
	}

	public void Line(EWikiInk ink, double stroke, params double[] points) => Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Line, Ink = ink, Stroke = stroke, Points = points });

	public void Text(double x, double y, string text, EWikiInk ink = EWikiInk.Axis, EWikiAnchor anchor = EWikiAnchor.Start, int colour = 0) =>
		Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Text, Points = new[] { x, y }, Text = text, Ink = ink, Anchor = anchor, Colour = colour });

	public void Hit(double[] corners, string? tip, CWikiAddress? link = null) =>
		Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Hit, Points = corners, Tip = tip, Link = link });
}
