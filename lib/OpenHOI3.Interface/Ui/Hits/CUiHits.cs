using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenHOI3.Content.Ui.Kinds;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Shapes;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tree;
using OpenHOI3.Interface.Ui.Groups;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Hits;

/// <summary>
/// A window's hit table (<c>docs/mechanics/uilanguage.md</c>, section 16). **The hit area is the shape**: a node takes the
/// pointer where its shape is, after its layout and its lift, scale and turn, and nowhere else - not in its shadow or glow.
/// <c>hit = none</c> lets the pointer through; <c>hit = { grow = 4 }</c> takes it a little past the shape (the shape grown,
/// its cuts kept); <c>hit = parent</c> takes its parent's whole shape. Only an element, a <c>key</c> or a <c>field</c>
/// takes a press; a container with a style swallows the pointer over its shape, so the map is not clicked through a plate.
/// **Order is the file's**, a later node over an earlier, <c>order</c> moving one among its siblings; **two areas of
/// siblings that overlap are reported**, unless the later says <c>over = yes</c>.
/// </summary>
public sealed class CUiHits
{
	private readonly IReadOnlyDictionary<int, (CUiLean Lean, int Within)> _leans;

	private CUiHits(List<CUiHitArea> areas, IReadOnlyDictionary<int, (CUiLean, int)> leans)
	{
		Areas = areas;
		_leans = leans;
	}

	/// <summary>
	/// A point of the window as it lies on the flat plane of a <c>lean</c> group, as the group is declared to lean; null where
	/// that has nothing there. -1 is the window itself.
	/// </summary>
	private (double X, double Y)? OnPlane(int group, double x, double y)
	{
		if (group < 0)
		{
			return (x, y);
		}
		(CUiLean lean, int within) = _leans[group];
		return OnPlane(within, x, y) is { } at ? lean.Back(at.X, at.Y) : null;
	}

	/// <summary>Every area, in the order drawn: a later one over an earlier.</summary>
	public IReadOnlyList<CUiHitArea> Areas { get; }

	/// <param name="grip">The part the window is dragged by, which takes the pointer whether or not it is drawn as anything.</param>
	public static CUiHits Build(CUiTree tree, CUiBox root, IReadOnlyDictionary<int, CUiComputedStyle> styles,
		CUiLook look, Func<int, double>? scrolled = null, Func<int, Layout.CUiViewed>? viewed = null, Bindings.IUiSources? sources = null, string grip = "")
	{
		var areas = new List<CUiHitArea>();
		var parents = new Dictionary<int, int>();
		foreach (CUiBox box in CUiDrawOrder.Walk(root, tree))
		{
			foreach (CUiBox child in box.Children)
			{
				parents[child.Node] = box.Node;
			}
		}
		var boxes = CUiDrawOrder.Walk(root, tree).Where(box => box.Node >= 0).ToDictionary(box => box.Node);
		int order = 0;
		var leans = new Dictionary<int, (CUiLean, int)>();
		foreach (CUiBox box in boxes.Values)
		{
			if (CUiLean.Of(tree.Nodes[box.Node], box.Rect, look) is { } lean)
			{
				leans[box.Node] = (lean, LeantIn(box.Node));
			}
		}

		// The innermost group a node stands in, not itself.
		int LeantIn(int node)
		{
			while (parents.TryGetValue(node, out node) && node >= 0)
			{
				if (tree.Nodes[node].Kind.Name == "group" && tree.Nodes[node].Props.Text("effect") == "lean")
				{
					return node;
				}
			}
			return -1;
		}
		foreach (CUiBox box in CUiDrawOrder.Walk(root, tree))
		{
			if (box.Node < 0 || box == root)
			{
				continue;
			}
			CUiTreeNode node = tree.Nodes[box.Node];
			CUiComputedStyle style = styles.GetValueOrDefault(box.Node) ?? CUiComputedStyle.None;
			CUiValue? hit = node.Props.Get("hit");
			// A place is a container of what a screen makes there: nothing to press of its own.
			bool place = node.Kind.Name == "place";
			bool presses = (node.IsElement && !place) || node.Kind.Name is "key" or "field";
			bool swallows = (place || node.Kind.Family == EUiKindFamily.Container)
				&& (node.Props.Text("style").Length > 0 || node.Kind.Name is "scroll" or "view" || node.Answers(grip));
			if (hit?.Text == "none" || (!presses && !swallows))
			{
				continue;
			}
			int parent = parents.GetValueOrDefault(box.Node, -1);
			IReadOnlyList<Vector2> outline;
			bool declared = false;
			if (hit?.Text == "parent" && boxes.TryGetValue(parent, out CUiBox? parentBox))
			{
				CUiComputedStyle parentStyle = styles.GetValueOrDefault(parent) ?? CUiComputedStyle.None;
				outline = Placed(parentStyle.Shape.Outline(parentBox.Rect), parentBox.Rect, parentStyle);
				declared = true;
			}
			else
			{
				double grow = hit?.Block?.Get("grow") is { } by ? by.Number : 0;
				declared = grow != 0;
				outline = Placed(style.Shape.Grown(grow).Outline(box.Rect.Inflate(grow)), box.Rect, style, Bindings.CUiBindingEval.Turn(node, node.Props, sources, look));
			}
			// Through every scroll and view it stands in, the innermost first: where it is drawn is where it is pressed. On a lean
			// group's plane it is flat, as all in the group is: the pointer is brought to the plane, however that leans now.
			for (int at = box.Node; parents.TryGetValue(at, out int above); at = above)
			{
				if (above >= 0 && tree.Nodes[above].Kind.Name == "scroll" && boxes.TryGetValue(above, out CUiBox? view))
				{
					// Moved with what it stands in, and nothing outside the part that shows.
					float down = (float)(scrolled?.Invoke(above) ?? 0);
					outline = CUiPolygon.Within(outline.Select(point => point with { Y = point.Y - down }).ToList(), view.Rect);
				}
				else if (above >= 0 && tree.Nodes[above].Kind.Name == "view" && boxes.TryGetValue(above, out CUiBox? window))
				{
					Layout.CUiViewed shown = viewed?.Invoke(above) ?? new Layout.CUiViewed(0, 0, 1);
					outline = CUiPolygon.Within(outline.Select(point =>
					{
						(double x, double y) = shown.Drawn(window.Rect, point.X, point.Y);
						return new Vector2((float)x, (float)y);
					}).ToList(), window.Rect);
				}
			}
			if (outline.Count < 3)
			{
				continue;                                   // scrolled out of sight
			}
			areas.Add(new CUiHitArea(box.Node, node.Name, outline, order++)
			{
				Presses = presses, Parent = parent, Group = LeantIn(box.Node), Over = node.Props.Get("over")?.IsTrue == true, Declared = declared,
			});
		}
		return new CUiHits(areas, leans);
	}

	/// <summary>An outline moved as its node is drawn: raised by its lift, grown by its scale and turned about its middle.</summary>
	public static List<Vector2> Placed(IReadOnlyList<Vector2> outline, CUiRect rect, CUiComputedStyle style, double turn = 0)
	{
		double cx = rect.CentreX, cy = rect.CentreY;
		double angle = turn * Math.PI / 180, cos = Math.Cos(angle), sin = Math.Sin(angle);
		var placed = new List<Vector2>(outline.Count);
		foreach (Vector2 point in outline)
		{
			double x = (point.X - cx) * style.Scale, y = (point.Y - cy) * style.Scale;
			double turnedX = x * cos - y * sin, turnedY = x * sin + y * cos;
			placed.Add(new Vector2((float)(cx + turnedX + style.Shift.X), (float)(cy + turnedY + style.Shift.Y - style.Lift)));
		}
		return placed;
	}

	/// <summary>The uppermost area under a point; null where the pointer goes through to what is under the window.</summary>
	public CUiHitArea? At(double x, double y)
	{
		for (int i = Areas.Count - 1; i >= 0; i--)
		{
			if (OnPlane(Areas[i].Group, x, y) is { } at && CUiPolygon.Contains(Areas[i].Outline, at.X, at.Y))
			{
				return Areas[i];
			}
		}
		return null;
	}

	/// <summary>The uppermost area of a group's under a point of its own flat plane; of the window's outside any group with -1.</summary>
	public CUiHitArea? Within(int group, double x, double y)
	{
		for (int i = Areas.Count - 1; i >= 0; i--)
		{
			if (Areas[i].Group == group && CUiPolygon.Contains(Areas[i].Outline, x, y))
			{
				return Areas[i];
			}
		}
		return null;
	}

	/// <summary>Every pair of siblings' areas that overlap where the later does not say <c>over = yes</c>: what the check reports.</summary>
	public IEnumerable<(CUiHitArea Earlier, CUiHitArea Later)> Overlaps()
	{
		for (int i = 0; i < Areas.Count; i++)
		{
			for (int j = i + 1; j < Areas.Count; j++)
			{
				CUiHitArea a = Areas[i], b = Areas[j];
				if (a.Parent == b.Parent && !b.Over && a.Node != b.Node && CUiPolygon.Overlap(a.Outline, b.Outline))
				{
					yield return (a, b);
				}
			}
		}
	}
}
