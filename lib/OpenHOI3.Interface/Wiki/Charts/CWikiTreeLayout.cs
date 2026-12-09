using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>
/// An order of battle drawn as a tree (<see cref="EWikiChartStyle.Tree"/>; <c>wiki.md</c>, section 5b), after
/// Niehorster's charts: the country's box at the top; under each headquarters a line across to its children, each a box
/// with its size marked over it in crosses as the game's counter marks it, its name inside, its ground tinted slightly by
/// the kind of unit it is (<see cref="CWikiTreeNode.Tint"/>; a key to the tints under the tree), its commander's rank and
/// name beneath, and where it stands beside a small headquarters flag on the line down to its children. The headquarters
/// under one hang in a row, a level a row across the whole tree; the units that command nothing hang under it in
/// columns of <see cref="LeafRows"/>, more than <see cref="LeavesShown"/> of them one box saying what they are until it is
/// opened. A name too long for two lines of its box is cut short and numbered (<see cref="CWikiTreeNode.Note"/>), its
/// whole in the page's footnotes. Laid out at its own width - wider than the page where the tree is - and only as far
/// down as is open: by default as many levels from the top as <see cref="Budget"/> boxes take, and whatever a reader has
/// opened or shut since (<paramref name="flipped"/> of <see cref="Lay"/>). Nothing here measures text: room is judged by
/// <see cref="CWikiChartLayout.Wide"/>.
/// </summary>
public static class CWikiTreeLayout
{
	/// <summary>A box's width, and the letters a line of it holds.</summary>
	public const double BoxWidth = 116;

	public const int LineChars = 17;

	/// <summary>The lines a name may take in its box before it is cut short and given a footnote.</summary>
	public const int MostLines = 2;

	/// <summary>The most units in a column under a headquarters; more make more columns.</summary>
	public const int LeafRows = 8;

	/// <summary>The most units that command nothing shown under a headquarters as they are; more stand as one box until opened.</summary>
	public const int LeavesShown = 6;

	/// <summary>About how many boxes the tree shows before anyone opens anything: whole levels from the top while they fit.</summary>
	public const int Budget = 40;

	private const double Pad = 4, Line = 13, Gap = 16, Margin = 8, MostText = 150, Toggle = 9;

	/// <summary>A level's top to its box's; a level's height, its line across and the drop to the next; a column's row.</summary>
	private const double BoxTop = 10, Pitch = 122, Bar = 110, RowPitch = 64;

	private static readonly double NameBox = BoxHeight(MostLines);

	private static double BoxHeight(int lines) => 2 * Pad + Math.Max(1, lines) * Line;

	/// <summary>The key the units under a headquarters that command nothing are opened and shut by.</summary>
	public static int LeavesKey(int key) => -key - 1;

	/// <summary>
	/// A name as its box writes it: words to a line of <see cref="LineChars"/> letters, a word longer cut across lines;
	/// past <see cref="MostLines"/> lines the last cut short with "…", and <paramref name="whole"/> false.
	/// </summary>
	public static List<string> Lines(string name, out bool whole)
	{
		var lines = new List<string>();
		string current = "";
		// Words, and a hyphened word's parts, each keeping its hyphen: "Infanterie-" and "Division" may part at a line's end.
		var parts = new List<(string Text, bool Joined)>();
		foreach (string spaced in name.Split(' ', StringSplitOptions.RemoveEmptyEntries))
		{
			int from = 0;
			for (int at = spaced.IndexOf('-', 1); at > 0 && at < spaced.Length - 1; at = spaced.IndexOf('-', at + 1))
			{
				parts.Add((spaced[from..(at + 1)], from > 0));
				from = at + 1;
			}
			parts.Add((spaced[from..], from > 0));
		}
		foreach ((string part, bool joined) in parts)
		{
			string word = part;
			string space = joined ? "" : " ";
			while (word.Length > LineChars)
			{
				if (current.Length > 0)
				{
					lines.Add(current);
					current = "";
				}
				lines.Add(word[..LineChars]);
				word = word[LineChars..];
			}
			if (current.Length == 0)
			{
				current = word;
			}
			else if (current.Length + space.Length + word.Length <= LineChars)
			{
				current += space + word;
			}
			else
			{
				lines.Add(current);
				current = word;
			}
		}
		if (current.Length > 0 || lines.Count == 0)
		{
			lines.Add(current);
		}
		whole = lines.Count <= MostLines;
		if (!whole)
		{
			lines.RemoveRange(MostLines, lines.Count - MostLines);
			string last = lines[^1];
			lines[^1] = (last.Length >= LineChars ? last[..(LineChars - 1)] : last) + "…";
		}
		return lines;
	}

	/// <summary>
	/// What is open before anyone opens or shuts anything: the top, then each level of headquarters whole while the boxes
	/// shown stay within <see cref="Budget"/> - a headquarters' many units that command nothing counting as their one box -
	/// then, top down, such units' boxes opened while they still fit.
	/// </summary>
	public static HashSet<int> OpenByDefault(CWikiTreeNode top)
	{
		var open = new HashSet<int>();
		int shown = 1;
		var level = new List<CWikiTreeNode> { top };
		while (level.Count > 0)
		{
			int cost = level.Sum(Cost);
			if (open.Count > 0 && shown + cost > Budget)
			{
				break;
			}
			foreach (CWikiTreeNode node in level)
			{
				open.Add(node.Key);
			}
			shown += cost;
			level = level.SelectMany(n => n.Children.Where(c => c.Headquarters && c.Children.Count > 0)).ToList();
		}
		var stack = new Stack<CWikiTreeNode>();
		stack.Push(top);
		var order = new List<CWikiTreeNode>();
		while (stack.Count > 0)
		{
			CWikiTreeNode node = stack.Pop();
			if (!open.Contains(node.Key))
			{
				continue;
			}
			order.Add(node);
			for (int i = node.Children.Count - 1; i >= 0; i--)
			{
				if (node.Children[i].Headquarters)
				{
					stack.Push(node.Children[i]);
				}
			}
		}
		foreach (CWikiTreeNode node in order)
		{
			int leaves = Leaves(node);
			if (leaves > LeavesShown && shown + leaves - 1 <= Budget)
			{
				open.Add(LeavesKey(node.Key));
				shown += leaves - 1;
			}
		}
		return open;
	}

	private static int Leaves(CWikiTreeNode node) => node.Children.Count(c => !c.Headquarters);

	/// <summary>The boxes opening a headquarters shows: its headquarters, and its other units or their one box.</summary>
	private static int Cost(CWikiTreeNode node)
	{
		int leaves = Leaves(node);
		return node.Children.Count - leaves + (leaves == 0 ? 0 : leaves <= LeavesShown ? leaves : 1);
	}

	/// <summary>What hangs under a headquarters: another headquarters, a column of units, or the one box that stands for them.</summary>
	private enum EItem { Node, Column, Stack }

	private readonly record struct Item(EItem Kind, CWikiTreeNode Node, List<CWikiTreeNode>? Column, bool First);

	/// <summary>One laying out: what is open, the widths worked out, the drawing.</summary>
	private sealed class Laying
	{
		public required HashSet<int> Open { get; init; }
		public required Func<int, bool?> Chosen { get; init; }
		public required CWikiWords Words { get; init; }
		public required CWikiChartDrawing Drawing { get; init; }
		public Dictionary<CWikiTreeNode, double> Widths { get; } = new(ReferenceEqualityComparer.Instance);
		public double Bottom { get; set; }

		public bool IsOpen(int key) => Chosen(key) ?? Open.Contains(key);
	}

	/// <summary>
	/// The tree laid out: open as by default, but for the keys <paramref name="chosen"/> answers for - true opened, false
	/// shut - as a reader left them. What a reader chose is kept as it is, never as a change from the default, which is
	/// worked out from the army as it stands and may move as the page is made again.
	/// </summary>
	public static CWikiChartDrawing Lay(CWikiChart chart, CWikiWords w, Func<int, bool?>? chosen = null)
	{
		CWikiTreeNode top = chart.Tree!;
		var d = new CWikiChartDrawing(0, 0);
		var l = new Laying { Open = OpenByDefault(top), Chosen = chosen ?? (_ => null), Words = w, Drawing = d };
		double width = Measure(l, top);
		double focus = Place(l, top, Margin, 0);
		width = Math.Max(width, TintKey(l, top, focus, width));
		var laid = new CWikiChartDrawing(width + 2 * Margin, l.Bottom + Margin) { Focus = focus };
		laid.Shapes.AddRange(d.Shapes);
		return laid;
	}

	/// <summary>The items under a headquarters, in its order: its units that command nothing first, then its headquarters.</summary>
	private static List<Item> Items(Laying l, CWikiTreeNode node)
	{
		var items = new List<Item>();
		if (!node.Headquarters || node.Children.Count == 0 || !l.IsOpen(node.Key))
		{
			return items;
		}
		var leaves = node.Children.Where(c => !c.Headquarters).ToList();
		if (leaves.Count > 0)
		{
			if (leaves.Count <= LeavesShown || l.IsOpen(LeavesKey(node.Key)))
			{
				for (int i = 0; i < leaves.Count; i += LeafRows)
				{
					items.Add(new Item(EItem.Column, node, leaves.GetRange(i, Math.Min(LeafRows, leaves.Count - i)), i == 0));
				}
			}
			else
			{
				items.Add(new Item(EItem.Stack, node, null, true));
			}
		}
		foreach (CWikiTreeNode child in node.Children.Where(c => c.Headquarters))
		{
			items.Add(new Item(EItem.Node, child, null, false));
		}
		return items;
	}

	private static double Wide(string text) => Math.Min(MostText, CWikiChartLayout.Wide(text));

	/// <summary>A text cut short with "…" to a width.</summary>
	private static string Clip(string text, double width)
	{
		if (CWikiChartLayout.Wide(text) <= width)
		{
			return text;
		}
		int letters = Math.Max(1, (int)(width / CWikiChartLayout.CharWidth) - 1);
		return text[..Math.Min(text.Length, letters)] + "…";
	}

	private static string NoteMark(CWikiTreeNode node) => node.Note > 0 ? "[" + node.Note + "]" : "";

	/// <summary>How far a headquarters' own words reach right of the line down from it: its box, its commander, its place, its count.</summary>
	private static double OwnRight(Laying l, CWikiTreeNode node)
	{
		double right = BoxWidth / 2 + (node.Note > 0 ? 3 + CWikiChartLayout.Wide(NoteMark(node)) : 0);
		right = Math.Max(right, -BoxWidth / 2 + Math.Max(Wide(node.Rank), Wide(node.Commander)));
		if (node.Place.Length > 0)
		{
			right = Math.Max(right, 24 + Wide(node.Place));
		}
		if (node.Children.Count > 0 && !l.IsOpen(node.Key))
		{
			right = Math.Max(right, Toggle + node.UnderWords.Select(Wide).DefaultIfEmpty(0).Max());
		}
		return right;
	}

	private const double ColumnWidth = 12 + BoxWidth + 28, StackWidth = BoxWidth + 6;

	private static double Width(Laying l, Item item) => item.Kind switch
	{
		EItem.Node => Measure(l, item.Node),
		EItem.Column => ColumnWidth,
		_ => StackWidth,
	};

	/// <summary>A headquarters' width with all that is open under it: its own, or its items' side by side, whichever is wider.</summary>
	private static double Measure(Laying l, CWikiTreeNode node)
	{
		if (l.Widths.TryGetValue(node, out double known))
		{
			return known;
		}
		List<Item> items = Items(l, node);
		double span = items.Sum(i => Width(l, i)) + Gap * Math.Max(0, items.Count - 1);
		double width = Math.Max(BoxWidth / 2 + OwnRight(l, node), span);
		l.Widths[node] = width;
		return width;
	}

	/// <summary>A headquarters and all that is open under it from a left edge, at a level: where its line down stands.</summary>
	private static double Place(Laying l, CWikiTreeNode node, double left, int depth)
	{
		double width = Measure(l, node);
		List<Item> items = Items(l, node);
		double top = Margin + depth * Pitch, bar = top + Bar;
		double at;
		var anchors = new List<double>();
		if (items.Count > 0)
		{
			double span = items.Sum(i => Width(l, i)) + Gap * (items.Count - 1);
			double x = left + (width - span) / 2;
			foreach (Item item in items)
			{
				anchors.Add(item.Kind switch
				{
					EItem.Node => Place(l, item.Node, x, depth + 1),
					EItem.Column => PlaceColumn(l, item, x, bar),
					_ => PlaceStack(l, item.Node, x, bar),
				});
				x += Width(l, item) + Gap;
			}
			// Not Math.Clamp: where its own words set its width the two ends are one in exact arithmetic, and rounding may
			// leave the right a hair left of the left - which Math.Clamp throws at. The left end wins.
			double least = left + BoxWidth / 2, most = left + width - OwnRight(l, node);
			at = Math.Max(least, Math.Min((anchors[0] + anchors[^1]) / 2, most));
		}
		else
		{
			at = left + BoxWidth / 2;
		}
		DrawHeadquarters(l, node, at, top, anchors, bar);
		return at;
	}

	/// <summary>A headquarters' box and what hangs from it: its marks, its commander, its flag and place, its toggle, its line across.</summary>
	private static void DrawHeadquarters(Laying l, CWikiTreeNode node, double at, double top, List<double> anchors, double bar)
	{
		CWikiChartDrawing d = l.Drawing;
		CWikiWords w = l.Words;
		double left = at - BoxWidth / 2, boxTop = top + BoxTop;
		Marks(d, at, top, node.Size);
		Box(d, node, left, boxTop, NameBox);
		bool led = node.Rank.Length > 0 || node.Commander.Length > 0;
		Commander(d, node, left, boxTop + NameBox, two: true);
		double spine = boxTop + NameBox + (led ? 30 : 0);
		bool children = node.Children.Count > 0, open = children && l.IsOpen(node.Key);
		double toggleTop = spine + 22;
		double lineTo = open && anchors.Count > 0 ? bar : children ? toggleTop : node.Place.Length > 0 ? spine + 9 : spine;
		if (lineTo > spine)
		{
			d.Line(EWikiInk.Heading, 1.2, at, spine, at, lineTo);
		}
		if (node.Place.Length > 0)
		{
			// The headquarters' flag on its staff, its place beside it.
			d.Line(EWikiInk.Heading, 1.2, at, spine + 9, at + 6, spine + 9);
			d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Rect, Points = CWikiShape.Box(at + 6, spine + 4, 15, 10), Ink = EWikiInk.Ground });
			d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Rect, Points = CWikiShape.Box(at + 6, spine + 4, 15, 3.5), Ink = EWikiInk.Heading });
			Outline(d, at + 6, spine + 4, 15, 10);
			string place = Clip(node.Place, MostText);
			d.Text(at + 25, spine + 13, place, EWikiInk.Axis);
			d.Hit(CWikiShape.Corners(at + 6, spine + 2, 19 + CWikiChartLayout.Wide(place), 14), node.Place, node.PlaceLink);
		}
		if (children)
		{
			ToggleMark(d, at, toggleTop, open, node.Key, open ? w.Text("WIKI_OOB_TREE_SHUT", "Hide what it commands")
				: w.Text("WIKI_OOB_TREE_OPEN", "Show what it commands: $UNDER$", ("UNDER", node.Under)));
			// Shut: what is under it beside the plus, a line a kind, hanging into the room its children would take.
			double under = toggleTop + Toggle;
			for (int i = 0; !open && i < node.UnderWords.Count; i++, under += Line)
			{
				d.Text(at + Toggle, under, Clip(node.UnderWords[i], MostText), EWikiInk.Axis);
			}
			l.Bottom = Math.Max(l.Bottom, under + 4);
		}
		if (open && anchors.Count > 0)
		{
			double from = Math.Min(at, anchors.Min()), to = Math.Max(at, anchors.Max());
			if (to > from)
			{
				d.Line(EWikiInk.Heading, 1.2, from, bar, to, bar);
			}
		}
		l.Bottom = Math.Max(l.Bottom, boxTop + NameBox + (led ? 30 : 4));
	}

	/// <summary>A column of units that command nothing: its line down from the headquarters' line across, a box a row off it.</summary>
	private static double PlaceColumn(Laying l, Item item, double x, double bar)
	{
		CWikiChartDrawing d = l.Drawing;
		List<CWikiTreeNode> units = item.Column!;
		double spine = x + 4, rows = bar + Pitch - Bar;
		double lastMiddle = rows + (units.Count - 1) * RowPitch + BoxTop + NameBox / 2;
		d.Line(EWikiInk.Heading, 1.2, spine, bar, spine, lastMiddle);
		for (int i = 0; i < units.Count; i++)
		{
			CWikiTreeNode unit = units[i];
			double rowTop = rows + i * RowPitch, left = x + 12, boxTop = rowTop + BoxTop;
			d.Line(EWikiInk.Heading, 1.2, spine, boxTop + NameBox / 2, left, boxTop + NameBox / 2);
			Marks(d, left + BoxWidth / 2, rowTop, unit.Size);
			Box(d, unit, left, boxTop, NameBox);
			Commander(d, unit, left, boxTop + NameBox, two: false);
			l.Bottom = Math.Max(l.Bottom, boxTop + NameBox + (unit.Commander.Length > 0 ? 16 : 4));
		}
		// Many, opened: the first column carries the mark that shuts them again.
		if (item.First && item.Node.Children.Count(c => !c.Headquarters) > LeavesShown)
		{
			ToggleMark(l.Drawing, spine, bar + 1.5, open: true, LeavesKey(item.Node.Key), l.Words.Text("WIKI_OOB_TREE_SHUT_UNITS", "Hide these units"));
		}
		return spine;
	}

	/// <summary>The one box standing for many units that command nothing, shut: what they are, a line a kind, as a stack of boxes.</summary>
	private static double PlaceStack(Laying l, CWikiTreeNode owner, double x, double bar)
	{
		CWikiChartDrawing d = l.Drawing;
		var lines = owner.LeafWords.Count > 0 ? owner.LeafWords : new List<string> { "" };
		double height = BoxHeight(lines.Count), boxTop = bar + Pitch - Bar + BoxTop, at = x + BoxWidth / 2;
		// Tinted by what they are where they are all of one kind; of several, left plain.
		var kinds = owner.Children.Where(c => !c.Headquarters).Select(c => c.Tint).Distinct().ToList();
		EWikiUnitTint tint = kinds.Count == 1 ? kinds[0] : EWikiUnitTint.None;
		d.Line(EWikiInk.Heading, 1.2, at, bar, at, boxTop);
		for (int back = 2; back >= 1; back--)
		{
			double off = 3 * back;
			Ground(d, x + off, boxTop + off, BoxWidth, height, tint);
			Outline(d, x + off, boxTop + off, BoxWidth, height);
		}
		Ground(d, x, boxTop, BoxWidth, height, tint);
		Outline(d, x, boxTop, BoxWidth, height);
		for (int i = 0; i < lines.Count; i++)
		{
			d.Text(at, boxTop + Pad + 10 + i * Line, Clip(lines[i], BoxWidth - 2 * Pad), EWikiInk.Ink, EWikiAnchor.Middle);
		}
		d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Hit, Points = CWikiShape.Corners(x, boxTop, BoxWidth + 6, height + 6),
			Tip = l.Words.Text("WIKI_OOB_TREE_OPEN_UNITS", "Show these units"), Toggle = LeavesKey(owner.Key), Opens = true });
		l.Bottom = Math.Max(l.Bottom, boxTop + height + 8);
		return at;
	}

	/// <summary>A unit's size over its box, a cross a step, centred.</summary>
	private static void Marks(CWikiChartDrawing d, double middle, double top, int size)
	{
		const double Cross = 6, Step = 8;
		double x = middle - (size * Step - (Step - Cross)) / 2;
		for (int i = 0; i < size; i++, x += Step)
		{
			d.Line(EWikiInk.Heading, 1.2, x, top + 1, x + Cross, top + 1 + Cross);
			d.Line(EWikiInk.Heading, 1.2, x, top + 1 + Cross, x + Cross, top + 1);
		}
	}

	/// <summary>A box with its shadow, its name inside in the links' colour, its footnote's number beside, opening its page.</summary>
	private static void Box(CWikiChartDrawing d, CWikiTreeNode node, double left, double top, double height)
	{
		d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Rect, Points = CWikiShape.Box(left + 2.5, top + 2.5, BoxWidth, height), Ink = EWikiInk.Heading, Alpha = 0.35 });
		Ground(d, left, top, BoxWidth, height, node.Tint);
		Outline(d, left, top, BoxWidth, height);
		List<string> lines = Lines(node.Name, out _);
		double first = top + (height - lines.Count * Line) / 2 + 10;
		for (int i = 0; i < lines.Count; i++)
		{
			d.Text(left + BoxWidth / 2, first + i * Line, lines[i], EWikiInk.Link, EWikiAnchor.Middle);
		}
		if (node.Note > 0)
		{
			d.Text(left + BoxWidth + 4, top + 10, NoteMark(node), EWikiInk.Axis);
		}
		d.Hit(CWikiShape.Corners(left, top, BoxWidth, height), node.Tip.Length > 0 ? node.Tip : node.Name, node.Link);
	}

	/// <summary>A commander under a box, at its left: a headquarters' rank and name on two lines, another's name alone.</summary>
	private static void Commander(CWikiChartDrawing d, CWikiTreeNode node, double left, double bottom, bool two)
	{
		if (node.Commander.Length == 0 && node.Rank.Length == 0)
		{
			return;
		}
		double room = two ? MostText : BoxWidth + 20;
		double y = bottom + 12;
		if (two && node.Rank.Length > 0)
		{
			d.Text(left, y, Clip(node.Rank, room), EWikiInk.Axis);
			y += Line;
		}
		if (node.Commander.Length > 0)
		{
			string name = Clip(node.Commander, room);
			d.Text(left, y, name, EWikiInk.Axis);
			d.Hit(CWikiShape.Corners(left, y - 10, CWikiChartLayout.Wide(name), 13), (node.Rank.Length > 0 ? node.Rank + " " : "") + node.Commander, node.CommanderLink);
		}
	}

	/// <summary>A small square on a line down, a plus to open what hangs there, a minus to shut it.</summary>
	private static void ToggleMark(CWikiChartDrawing d, double middle, double top, bool open, int key, string tip)
	{
		double left = middle - Toggle / 2;
		d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Rect, Points = CWikiShape.Box(left, top, Toggle, Toggle), Ink = EWikiInk.Ground });
		Outline(d, left, top, Toggle, Toggle);
		d.Line(EWikiInk.Heading, 1.2, left + 2, top + Toggle / 2, left + Toggle - 2, top + Toggle / 2);
		if (!open)
		{
			d.Line(EWikiInk.Heading, 1.2, middle, top + 2, middle, top + Toggle - 2);
		}
		// Answering the mouse a little round it: a small mark is hard to hit.
		d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Hit, Points = CWikiShape.Corners(left - 3, top - 3, Toggle + 6, Toggle + 6), Tip = tip, Toggle = key, Opens = !open });
	}

	/// <summary>A box's ground, and over it the slight tint of the kind of unit it stands for, where it has one.</summary>
	private static void Ground(CWikiChartDrawing d, double left, double top, double width, double height, EWikiUnitTint tint)
	{
		d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Rect, Points = CWikiShape.Box(left, top, width, height), Ink = EWikiInk.Ground });
		if (tint != EWikiUnitTint.None)
		{
			d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Rect, Points = CWikiShape.Box(left, top, width, height), Ink = EWikiInk.Tint, Colour = (int)tint });
		}
	}

	/// <summary>
	/// The key to the boxes' tints under the tree, as a map's legend: a small tinted box and its words for each kind of
	/// unit anywhere in the tree, open or shut - so that it does not change as boxes are opened - in the order
	/// headquarters, land, naval, air; centred under the top box where there is room. Its width, which may be wider than
	/// the tree's; nothing for a tree of no unit.
	/// </summary>
	private static double TintKey(Laying l, CWikiTreeNode top, double focus, double width)
	{
		var present = new HashSet<EWikiUnitTint>();
		var stack = new Stack<CWikiTreeNode>(top.Children);
		while (stack.Count > 0)
		{
			CWikiTreeNode node = stack.Pop();
			present.Add(node.Tint);
			node.Children.ForEach(stack.Push);
		}
		CWikiWords w = l.Words;
		var entries = new List<(EWikiUnitTint Tint, string Label)>();
		foreach ((EWikiUnitTint tint, string label) in new[]
		{
			(EWikiUnitTint.Headquarters, w.Text("WIKI_OOB_TREE_KEY_HEADQUARTERS", "Headquarters")),
			(EWikiUnitTint.Land, w.Text("WIKI_OOB_TREE_KEY_LAND", "Land")),
			(EWikiUnitTint.Naval, w.Text("WIKI_OOB_TREE_KEY_NAVAL", "Naval")),
			(EWikiUnitTint.Air, w.Text("WIKI_OOB_TREE_KEY_AIR", "Air")),
		})
		{
			if (present.Contains(tint))
			{
				entries.Add((tint, label));
			}
		}
		if (entries.Count == 0)
		{
			return 0;
		}
		const double Swatch = 14, SwatchHigh = 10, After = 4, Between = 14;
		double keyWidth = entries.Sum(e => Swatch + After + CWikiChartLayout.Wide(e.Label)) + Between * (entries.Count - 1);
		double x = Margin + Math.Max(0, Math.Min(focus - Margin - keyWidth / 2, width - keyWidth));
		double y = l.Bottom + 12;
		foreach ((EWikiUnitTint tint, string label) in entries)
		{
			Ground(l.Drawing, x, y, Swatch, SwatchHigh, tint);
			Outline(l.Drawing, x, y, Swatch, SwatchHigh);
			l.Drawing.Text(x + Swatch + After, y + 9, label, EWikiInk.Axis);
			x += Swatch + After + CWikiChartLayout.Wide(label) + Between;
		}
		l.Bottom = y + SwatchHigh + 4;
		return keyWidth;
	}

	private static void Outline(CWikiChartDrawing d, double left, double top, double width, double height) =>
		d.Line(EWikiInk.Heading, 1.2, left, top, left + width, top, left + width, top + height, left, top + height, left, top);
}
