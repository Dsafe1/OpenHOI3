using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>
/// A Sankey diagram (<see cref="EWikiChartStyle.Flow"/>): the nodes in their columns, each as tall as the larger of what
/// flows into it and out of it, in the order the chart lists them; between them bands as wide as their values, curved,
/// in the colour of the node they flow into. A node's label and figure beside it - the first column's at its left, the
/// others' at their right. A node and a band answer the mouse with their words.
/// </summary>
public static class CWikiFlowLayout
{
	public static CWikiChartDrawing Lay(CWikiChart chart, double width, CWikiWords w)
	{
		const double Height = 320, Pad = 10, Bar = 12, Top = 6;
		int columns = chart.Nodes.Max(n => n.Column) + 1;
		var into = new long[chart.Nodes.Count];
		var outOf = new long[chart.Nodes.Count];
		foreach (CWikiChartFlow flow in chart.Flows.Where(f => f.Value > 0))
		{
			outOf[flow.From] += flow.Value;
			into[flow.To] += flow.Value;
		}
		long Size(int node) => Math.Max(into[node], outOf[node]);
		string Label(int node) => chart.Nodes[node].Label + " (" + CWikiWords.Figure(Size(node)) + ")";
		var shown = Enumerable.Range(0, chart.Nodes.Count).Where(n => Size(n) > 0).ToList();
		double leftRoom = Math.Min(190, shown.Where(n => chart.Nodes[n].Column == 0).Select(n => CWikiChartLayout.Wide(Label(n)) + 8).DefaultIfEmpty(0).Max());
		double rightRoom = Math.Min(190, shown.Where(n => chart.Nodes[n].Column == columns - 1).Select(n => CWikiChartLayout.Wide(Label(n)) + 8).DefaultIfEmpty(0).Max());
		double X(int column) => leftRoom + (width - leftRoom - rightRoom - Bar) * column / Math.Max(1, columns - 1);
		double scale = double.MaxValue;
		for (int c = 0; c < columns; c++)
		{
			var nodes = shown.Where(n => chart.Nodes[n].Column == c).ToList();
			if (nodes.Count > 0)
			{
				scale = Math.Min(scale, (Height - Pad * (nodes.Count - 1)) / Math.Max(1, nodes.Sum(Size)));
			}
		}
		// Each column's nodes from the top, the column centred in the height.
		var top = new double[chart.Nodes.Count];
		for (int c = 0; c < columns; c++)
		{
			var nodes = shown.Where(n => chart.Nodes[n].Column == c).ToList();
			double used = nodes.Sum(n => Size(n) * scale) + Pad * Math.Max(0, nodes.Count - 1), y = Top + (Height - used) / 2;
			foreach (int n in nodes)
			{
				top[n] = y;
				y += Size(n) * scale + Pad;
			}
		}
		var d = new CWikiChartDrawing(width, Top + Height + 8);
		// The bands, each node's out from its top in the order of their ends, and in likewise.
		var outAt = (double[])top.Clone();
		var inAt = (double[])top.Clone();
		var flows = chart.Flows.Where(f => f.Value > 0).ToList();
		foreach (CWikiChartFlow flow in flows.OrderBy(f => f.From).ThenBy(f => top[f.To]).ThenBy(f => f.To))
		{
			double thick = flow.Value * scale;
			double ys = outAt[flow.From], yt = inAt[flow.To];
			outAt[flow.From] += thick;
			inAt[flow.To] += thick;
			double xs = X(chart.Nodes[flow.From].Column) + Bar, xt = X(chart.Nodes[flow.To].Column);
			var points = new List<double>();
			const int Steps = 24;
			for (int i = 0; i <= Steps; i++)
			{
				(double x, double y) = Curve(xs, ys, xt, yt, i / (double)Steps);
				points.Add(x);
				points.Add(y);
			}
			for (int i = Steps; i >= 0; i--)
			{
				(double x, double y) = Curve(xs, ys + thick, xt, yt + thick, i / (double)Steps);
				points.Add(x);
				points.Add(y);
			}
			d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Polygon, Strip = true, Points = points.ToArray(), Ink = EWikiInk.Side, Colour = chart.Nodes[flow.To].Colour, Alpha = 0.38,
				Tip = flow.Tip });
		}
		foreach (int n in shown)
		{
			CWikiChartNode node = chart.Nodes[n];
			double x = X(node.Column), h = Math.Max(1, Size(n) * scale);
			d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Rect, Points = CWikiShape.Box(x, top[n], Bar, h), Ink = EWikiInk.Side, Colour = node.Colour,
				Tip = node.Tip ?? Label(n), Link = node.Link });
			bool first = node.Column == 0;
			d.Text(first ? x - 6 : x + Bar + 6, top[n] + h / 2 + 4, Label(n), EWikiInk.Ink, first ? EWikiAnchor.End : EWikiAnchor.Start);
		}
		return d;
	}

	/// <summary>A point of a band's edge: a cubic curve level at both ends, its handles halfway across.</summary>
	private static (double X, double Y) Curve(double x0, double y0, double x1, double y1, double t)
	{
		double mid = (x0 + x1) / 2, u = 1 - t;
		double x = u * u * u * x0 + 3 * u * u * t * mid + 3 * u * t * t * mid + t * t * t * x1;
		double y = u * u * u * y0 + 3 * u * u * t * y0 + 3 * u * t * t * y1 + t * t * t * y1;
		return (x, y);
	}
}
