using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tokens;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// Makes a window's tree into boxes for layout (<c>docs/mechanics/uilanguage.md</c>, sections 10 and 11): each node there
/// under the conditions, with its computed style, a hole's children in its place. A <c>row</c>, <c>column</c>,
/// <c>grid</c>, <c>flow</c>, <c>stack</c> and <c>free</c> place their children as they say; a <c>scroll</c> is a column (or a
/// row, or a stack, by its <c>axis</c>) that clips; a window, a <c>group</c>, a <c>deck</c> and a <c>view</c> are stacks;
/// a <c>place</c> is the container its <c>as</c> names, a <c>free</c> where none. Everything else is a leaf: its words
/// measured, a picture its frame's size, an element its <c>.gui</c> declaration's size where layout gives it none.
/// <para>Where keys have several meanings (section 24): a node that writes words takes <c>align</c> for its words and
/// stands where its parent's <c>align</c> puts it; any other leaf stands where its own says; a container's is its
/// children's. <c>size = { w h }</c> is a box; <c>at</c> is a place only in a <c>free</c>, a picture's fit point elsewhere;
/// <c>shown = no</c> leaves a node out, and a deck's figure is the deck's.</para>
/// </summary>
public sealed class CUiLayoutBuilder
{
	private readonly CUiStyleSheet _sheet;
	private readonly IUiConditions _conditions;

	public CUiLayoutBuilder(CUiStyleSheet sheet, IUiConditions conditions)
	{
		_sheet = sheet;
		_conditions = conditions;
	}

	public IUiPictures? Pictures { get; init; }

	/// <summary>What a node writes: a label's words in the mod's language, what a screen wrote into a text; null for its own.</summary>
	public Func<CUiTreeNode, string?>? Words { get; init; }

	/// <summary>Where an element's <c>.gui</c> declaration puts it, in its parent's inner rectangle; null where none.</summary>
	public Func<CUiTreeNode, CUiRect?>? Declared { get; init; }

	/// <summary>
	/// The keys a window its screen put in this one declares for itself (section 11.4): where a <c>free</c> stands it -
	/// <c>at from left right top bottom</c> - and its <c>margin</c>, for whatever its placement does not say.
	/// </summary>
	public Func<CUiTreeNode, CUiProps?>? Own { get; init; }

	/// <summary>The keys of <see cref="Own"/>.</summary>
	public static IReadOnlyList<string> OwnKeys { get; } = new[] { "at", "from", "left", "right", "top", "bottom", "margin" };

	/// <summary>The states a node is in, for the face it is laid out in; at rest where not given.</summary>
	public Func<CUiTreeNode, IReadOnlySet<string>>? StatesOf { get; init; }

	public IUiAnchors? Anchors { get; init; }

	/// <summary>
	/// Whether the engine shows a node: an element its screen hid is left out of layout, as a node not there is
	/// (section 13.1: an element hidden or shown tells its surface, which lays out again). Shown where not given.
	/// </summary>
	public Func<CUiTreeNode, bool>? Shown { get; init; }

	/// <summary>Whether a scroll kept the strip of its rail free as it was last laid out; not where not given.</summary>
	public Func<CUiTreeNode, bool>? Stripped { get; init; }

	/// <summary>The panel that is wide, or on its way there (section 10.4); null for none.</summary>
	public CUiWide? Wide { get; init; }

	/// <summary>The panel's box and what keeps its place, while the page is still laid out under it.</summary>
	private (CUiBox Panel, CUiBox Place, CUiBox Holder)? _lifted;

	/// <summary>Each node's box, by the node's id.</summary>
	public Dictionary<int, CUiBox> Boxes { get; } = new();

	/// <summary>Each node's computed style, by the node's id.</summary>
	public Dictionary<int, CUiComputedStyle> Styles { get; } = new();

	private CUiLook Look => _sheet.Look;

	/// <summary>The window's box, every node there under it.</summary>
	public CUiBox Build(CUiTree tree) => Make(tree.Root, EUiSnap.Pixel, null);

	private CUiBox Make(CUiTreeNode node, EUiSnap inherited, CUiBox? parent)
	{
		IReadOnlySet<string> states = StatesOf?.Invoke(node) ?? CUiTreeNode.EmptyStates;
		CUiProps props = node.EffectiveProps(_conditions, states);
		if (node.Kind.Name == "window" && node.Children.Count == 0 && Own?.Invoke(node) is { Count: > 0 } own)
		{
			props = new CUiProps(own.All.Where(prop => !props.Has(prop.Key)).Concat(props.All).ToList());
		}
		CUiComputedStyle style = _sheet.Compute(props.Text("style"), states, _conditions, node);
		Styles[node.Id] = style;
		bool writes = node.Kind.Schema.Find("as")?.Types.Any(type => type.Type == Content.Ui.Schema.EUiType.TextStyle) == true;
		var box = new CUiBox
		{
			Node = node.Id,
			Kind = KindOf(node, props),
			Pad = style.Pad ?? CUiEdges.None,
			Snap = style.Snap ?? inherited,
			TextStyle = style.Text,
		};
		Boxes[node.Id] = box;
		Lengths(box, node, props);
		if (props.Get("margin") is { } margin)
		{
			box.Margin = Edges(margin);
		}
		if (props.Get("pad") is { } pad)
		{
			box.Pad = Edges(pad);                       // the node's own, which may know the screen; a style's has been taken
		}
		box.Grow = Figure(props.Get("grow"), 1);
		box.Yields = props.Get("yields")?.IsTrue == true;
		box.Gap = Figure(props.Get("gap"), 0);
		box.LineGap = Figure(props.Get("line_gap"), 0);
		box.PerLine = (int)Figure(props.Get("per_line"), 0);
		box.Down = box.Kind == EUiBoxKind.Flow && props.Text("axis") == "down";
		box.Justify = props.Text("justify") switch
		{
			"centre" => EUiJustify.Centre,
			"end" => EUiJustify.End,
			"between" => EUiJustify.Between,
			_ => EUiJustify.Start,
		};
		box.Reverse = props.Get("reverse")?.IsTrue == true;
		if (props.Get("clip") is { } clip && (clip.IsTrue || clip.Text == "shape"))
		{
			box.ClipX = box.ClipY = true;
		}
		if (node.Kind.Name == "scroll")
		{
			string axis = props.Text("axis", "down");
			box.ClipX |= axis is "across" or "both";
			box.ClipY |= axis is "down" or "both";
			if (axis == "down" && props.Get("rail") is { } rail && CUiRailRoom.Of(rail, Look) is var room && box.Pad.Right < room.Strip)
			{
				box.Strip = room.Strip;                 // a pad that has room for it holds the rail
				box.Stripped = Stripped?.Invoke(node) == true;
			}
		}
		else if (node.Kind.Name == "view")
		{
			box.ClipX = box.ClipY = true;
		}
		if (props.Get("align") is { } align)
		{
			if (box.Kind != EUiBoxKind.Leaf)
			{
				box.Align = Align(align.Text);
			}
			else if (!writes)
			{
				box.Self = Align(align.Text);
			}
		}
		if (props.Get("valign") is { } valign && box.Kind != EUiBoxKind.Leaf)
		{
			box.Valign = Align(valign.Text switch { "top" => "start", "bottom" => "end", var word => word });
		}
		box.Span = (int)Figure(props.Get("span"), 1);
		box.Col = props.Text("col");
		if (parent?.Kind == EUiBoxKind.Free)
		{
			Free(box, node, props, parent);
			if (node.Offset is { } offset && node.Parent is { } place)
			{
				Stand(box, offset, place.EffectiveProps(_conditions));
			}
		}
		if (box.Kind == EUiBoxKind.Grid)
		{
			Grid(box, props);
		}
		if (box.Kind == EUiBoxKind.Leaf)
		{
			Leaf(box, node, props, style, writes);
		}
		bool covered = Wide is { Covers: true } && Wide.IsOnTheWay(node);
		if (Wide is not null && node == Wide.Panel || covered)
		{
			Spread(box, node);
		}
		foreach (CUiTreeNode child in node.Laid())
		{
			if (covered && child != Wide!.Panel && !Wide.IsOnTheWay(child) || !child.IsPlacedNow(_conditions) || Shown?.Invoke(child) == false)
			{
				continue;
			}
			CUiBox made = Make(child, box.Snap, box);
			if (Wide is { Covers: false } && child == Wide.Panel)
			{
				var place = new CUiBox
				{
					Width = CUiLength.Units(Wide.Kept.W), Height = CUiLength.Units(Wide.Kept.H), Col = made.Col, Span = made.Span,
					At = made.At, From = made.From, Left = made.Left, Top = made.Top, Self = made.Self,
				};
				_lifted = (made, place, box);
				made = place;
			}
			box.Children.Add(made);
		}
		return box;
	}

	/// <summary>A wide panel, or what holds it once it covers the page, as large as its room; the area keeps its own size and its pad.</summary>
	private void Spread(CUiBox box, CUiTreeNode node)
	{
		if (node != Wide!.Panel)
		{
			box.Kind = EUiBoxKind.Stack;
			box.Align = box.Valign = EUiAlign.Start;
		}
		if (node == Wide.Area)
		{
			return;
		}
		if (node != Wide.Panel)
		{
			box.Pad = CUiEdges.None;
		}
		box.Margin = CUiEdges.None;
		box.Width = box.Height = CUiLength.Fill;
		box.LeastWidth = box.LeastHeight = 0;
		box.MostWidth = box.MostHeight = double.PositiveInfinity;
		box.Self = null;
	}

	/// <summary>
	/// Once the window is laid out: the panel on its way laid out in its room, over all of the page - the last of the window's
	/// boxes, so that it is drawn and pressed before what is under it.
	/// </summary>
	public void PlaceWide(CUiBox root, CUiLayoutOptions options)
	{
		if (_lifted is not var (panel, place, holder))
		{
			return;
		}
		holder.Children.Remove(place);
		CUiBox area = Boxes[Wide!.Area.Id];
		CUiRect room = area.Exact.Inside(area.Pad);
		CUiLayout.Run(panel, options, room.W, room.H, room.X, room.Y);
		root.Children.Add(panel);
		_lifted = null;
	}

	private static EUiBoxKind KindOf(CUiTreeNode node, CUiProps props)
	{
		string kind = node.Kind.Name == "place" ? props.Text("as", "free") : node.Kind.Name;
		switch (kind)
		{
			case "row":
				return EUiBoxKind.Row;
			case "column":
				return EUiBoxKind.Column;
			case "grid":
				return EUiBoxKind.Grid;
			case "flow":
				return EUiBoxKind.Flow;
			case "free":
			case "view":
				return EUiBoxKind.Free;
			case "scroll":
				return props.Text("axis", "down") switch { "across" => EUiBoxKind.Row, "both" => EUiBoxKind.Stack, _ => EUiBoxKind.Column };
			case "stack":
			case "group":
			case "deck":
				return EUiBoxKind.Stack;
			case "window":
				return node.Children.Count > 0 ? EUiBoxKind.Stack : EUiBoxKind.Leaf;
			default:
				return EUiBoxKind.Leaf;
		}
	}

	private void Lengths(CUiBox box, CUiTreeNode node, CUiProps props)
	{
		if (node.Kind.Name is "spacer")
		{
			box.Width = box.Height = CUiLength.Fill;
		}
		if (node.Kind.Name is "rule")
		{
			box.Width = CUiLength.Fill;
			box.Height = CUiLength.Units(1);
		}
		if (props.Get("size") is { Form: EUiValueForm.List, Items.Count: 2 } size)
		{
			box.Width = CUiLength.Units(Look.NumberOf(size.Items[0]));
			box.Height = CUiLength.Units(Look.NumberOf(size.Items[1]));
		}
		if (props.Get("width") is { } width)
		{
			box.Width = Look.LengthOf(width, Anchors);
		}
		if (props.Get("height") is { } height)
		{
			box.Height = Look.LengthOf(height, Anchors);
		}
		box.LeastWidth = Figure(props.Get("least_width"), 0);
		box.MostWidth = Figure(props.Get("most_width"), double.PositiveInfinity);
		box.LeastHeight = Figure(props.Get("least_height"), 0);
		box.MostHeight = Figure(props.Get("most_height"), double.PositiveInfinity);
	}

	/// <summary>A length of a <c>free</c>'s child: one that names a child beside it is worked out as those are laid out.</summary>
	private CUiLength Beside(CUiValue value, CUiTreeNode node, CUiBox free) =>
		Look.LengthOf(value, CUiLook.IsBeside(value) ? new CUiSiblings(node.Parent!, free, Boxes, Anchors) : Anchors);

	private void Free(CUiBox box, CUiTreeNode node, CUiProps props, CUiBox free)
	{
		if (props.Get("at") is { Items.Count: 2 } at)
		{
			box.At = (Look.NumberOf(at.Items[0]), Look.NumberOf(at.Items[1]));
		}
		box.From = props.Text("from", "upper_left");
		box.Left = props.Get("left") is { } left ? Beside(left, node, free) : null;
		box.Right = props.Get("right") is { } right ? Beside(right, node, free) : null;
		box.Top = props.Get("top") is { } top ? Beside(top, node, free) : null;
		box.Bottom = props.Get("bottom") is { } bottom ? Beside(bottom, node, free) : null;
		if (props.Get("width") is { } width && CUiLook.IsBeside(width))
		{
			box.Width = Beside(width, node, free);
		}
		if (props.Get("height") is { } height && CUiLook.IsBeside(height))
		{
			box.Height = Beside(height, node, free);
		}
		if (box.At is null && box.Left is null && box.Right is null && box.Top is null && box.Bottom is null)
		{
			box.Declared = Declared?.Invoke(node);
		}
	}

	/// <summary>
	/// What its screen puts so far from a place's point: the point is the place's <c>origin</c>, in its own box, and the
	/// distance the files' pixels times its <c>spread</c>, so a smaller triangle keeps its countries where they belong.
	/// </summary>
	private void Stand(CUiBox box, (double X, double Y) offset, CUiProps place)
	{
		(double x, double y) = place.Get("origin") is { Items.Count: 2 } origin
			? (Look.NumberOf(origin.Items[0]), Look.NumberOf(origin.Items[1])) : (0, 0);
		double spread = Figure(place.Get("spread"), 1);
		box.At = (x + offset.X * spread, y + offset.Y * spread);
	}

	private void Grid(CUiBox box, CUiProps props)
	{
		CUiValue? columns = props.Get("columns");
		if (columns is { Form: EUiValueForm.Number or EUiValueForm.Token or EUiValueForm.Expression })
		{
			// A count, a density's own among them, or worked out of a fact: an event's many short choices side by side.
			box.Columns = Enumerable.Range(0, Math.Max(1, (int)Figure(columns, 1))).Select(_ => new CUiTrack(CUiLength.Fill)).ToList();
		}
		else if (columns is { Form: EUiValueForm.List })
		{
			box.Columns = columns.Items.Select(item => new CUiTrack(Look.LengthOf(item, Anchors))).ToList();
		}
		else if (columns is { Form: EUiValueForm.Text } named && Look.Set.Columns.TryGetValue(named.Text, out CUiColumns? set))
		{
			box.Columns = set.Columns.Select(col => new CUiTrack(col.Props.Get("width") is { } width ? Look.LengthOf(width, Anchors) : CUiLength.Fit)
			{
				Name = col.Name,
				Least = Figure(col.Props.Get("least"), 0),
				Most = Figure(col.Props.Get("most"), double.PositiveInfinity),
				Align = col.Props.Text("align") switch { "centre" => EUiAlign.Centre, "right" => EUiAlign.End, _ => EUiAlign.Start },
			}).ToList();
		}
		CUiValue? rows = props.Get("rows");
		if (rows is { Form: EUiValueForm.List })
		{
			box.Rows = rows.Items.Select(item => new CUiTrack(Look.LengthOf(item, Anchors))).ToList();
		}
	}

	private void Leaf(CUiBox box, CUiTreeNode node, CUiProps props, CUiComputedStyle style, bool writes)
	{
		// A text its own element draws - its flags and signs in it - is as large as that draws it, not as a style would.
		bool ownText = node.IsElement && node.Kind.Name == "text" && props.Text("draw") == "own";
		if (writes && !ownText)
		{
			string? words = Words?.Invoke(node) ?? (props.Get("text") ?? props.Get("sample"))?.Text;
			if (!string.IsNullOrEmpty(words))
			{
				box.Text = style.Text.Upper ? words.ToUpperInvariant() : words;
				return;
			}
			// An element whose words its style draws shows nothing of its own picture: with no words yet it takes no room,
			// not its .gui box - a dialog's empty title is not 500 wide.
			if (node.IsElement && props.Text("draw", props.Text("style").Length > 0 ? "face" : "own") == "face")
			{
				return;
			}
		}
		string sprite = props.Text("sprite", props.Text("file"));
		if (sprite.Contains('['))
		{
			sprite = _sheet.Sources is { } sources ? Bindings.CUiBindingEval.Text(sprite, sources.Within(node.Window), Look) : "";
		}
		if (sprite.Length > 0 && Pictures is not null && Pictures.TryGet(sprite, out double w, out double h, out int frames))
		{
			box.IntrinsicWidth = w / Math.Max(1, props.Get("frames") is { } held ? (int)Look.NumberOf(held) : frames);
			box.IntrinsicHeight = h;
			return;
		}
		if (node.IsElement && Declared?.Invoke(node) is { } declared)
		{
			// On an axis the declaration sizes it is as large as that says, down to nothing: its file's size is what it is where
			// layout gives none, not the least it may be - a leader's traits' box, 570 wide in its file, filling a row of 600.
			box.IntrinsicWidth = box.Width.Kind == EUiLength.Fit ? declared.W : null;
			box.IntrinsicHeight = box.Height.Kind == EUiLength.Fit ? declared.H : null;
		}
	}

	private static EUiAlign Align(string word) => word switch
	{
		"centre" => EUiAlign.Centre,
		"end" or "right" => EUiAlign.End,
		"stretch" => EUiAlign.Stretch,
		_ => EUiAlign.Start,
	};

	/// <summary>A length or a count, measured from the screen and the windows about it as every length of the layout may be.</summary>
	/// <summary>Four lengths, each measured as every other: against the screen too.</summary>
	private CUiEdges Edges(CUiValue value) => value.Edges() is { } four
		? new CUiEdges(Figure(four[0], 0), Figure(four[1], 0), Figure(four[2], 0), Figure(four[3], 0)) : CUiEdges.None;

	private double Figure(CUiValue? value, double fallback) => value is null ? fallback : Look.NumberOf(value, new CUiEvalScope(0, Anchors));
}
