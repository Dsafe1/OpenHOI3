using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>
/// What a declared window has for the engine's tooltip beside its keys (<c>docs/mechanics/uilanguage.md</c>, section 16): the
/// <c>tooltip</c> of a part that is nothing to press - a picture, a text, a row - and the whole of the words that are drawn
/// cut, with an ellipsis, at the edge, or to so many lines. Both are known from the layout and asked for by the tooltips
/// alone (<see cref="Gui.CTooltipUnder"/>): neither takes the pointer, so what they lie on keeps its presses.
/// </summary>
public partial class CUiSurface
{
	private readonly List<int> _cut = new();

	private readonly List<CUiTreeNode> _worded = new();

	/// <summary>The boxes typed into: their text is the engine's to draw, and to cut.</summary>
	private readonly List<CUiTreeNode> _edits = new();

	/// <summary>Whether any of its words are cut, or may be, or a part of its has a tooltip.</summary>
	public bool HasWords => _cut.Count > 0 || _worded.Count > 0 || _edits.Count > 0;

	/// <summary>Whether a node is ever given one of its keys, by itself or by a <c>when</c>.</summary>
	private static bool Gives(CUiTreeNode node, string key)
	{
		if (node.Props.Has(key))
		{
			return true;
		}
		foreach (CUiWhen when in node.Whens)
		{
			if (when.Sets.Has(key))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>The parts with a tooltip that are nothing to press: a key's, a slider's and a field's come by their own way.</summary>
	private void FindWorded(CUiTreeNode node)
	{
		if (!node.IsElement && node.Kind.Name is not ("key" or "slider" or "field") && Gives(node, "tooltip"))
		{
			_worded.Add(node);
		}
		if (node.Kind.Name == "edit")
		{
			_edits.Add(node);
		}
	}

	/// <summary>What the uppermost part under a point of the canvas says, and where it stands on it; null where none says anything.</summary>
	/// <param name="over">A node's place in the order drawn: only a part drawn after it is asked.</param>
	public (string Words, Vector2 At)? WordsAt(Vector2 canvas, int over)
	{
		if (_worded.Count == 0 || _leaving || _layout is null)
		{
			return null;
		}
		Vector2 pointer = CUiLeanPane.Local(this, canvas);
		for (int index = _worded.Count - 1; index >= 0; index--)
		{
			CUiTreeNode node = _worded[index];
			if (node.Id > over && _layout.Boxes.TryGetValue(node.Id, out CUiBox? box) && CornerUnder(node, box, pointer) is { } corner
				&& TipOf(node) is { Length: > 0 } words)
			{
				return (words, OnCanvas(node, corner));
			}
		}
		return null;
	}

	/// <summary>Where in the order drawn what is hovered stands: an element of the window's, or its own part under the pointer; -1 for its ground.</summary>
	public int OrderOf(Control hovered)
	{
		for (Node? node = hovered; node is not null && node != _window; node = node.GetParent())
		{
			if (node is Control control && _seatOf.TryGetValue(control, out CUiSeat? seat))
			{
				return NodeOf(seat)?.Id ?? -1;
			}
		}
		return _hover;
	}

	/// <summary>What the mod says on an element: where its screen says nothing, and why it is off (<c>off_tooltip</c>).</summary>
	private (string Words, string WhyOff) WordsOn(CUiSeat seat) => NodeOf(seat) is { } node ? (TipOf(node), TipOf(node, "off_tooltip")) : ("", "");

	/// <summary>The window laid out again: which words are cut in it now.</summary>
	private void TakeCut()
	{
		_cut.Clear();
		foreach ((int node, CUiBox box) in _layout.Boxes)
		{
			if (IsSeenCut(box))
			{
				_cut.Add(node);
			}
		}
		_client.KeepWords(this);
	}

	/// <summary>One text fitted to its box again.</summary>
	private void TakeCut(int node, CUiBox box)
	{
		if (!IsSeenCut(box))
		{
			_cut.Remove(node);
		}
		else if (!_cut.Contains(node))
		{
			_cut.Add(node);
		}
		_client.KeepWords(this);
	}

	/// <summary>
	/// Whether any of a text is not drawn. One line that layout cuts is drawn in its box with the edges snapped outward, where
	/// a figure a hair too wide for the box itself has room after all.
	/// </summary>
	private bool IsSeenCut(CUiBox box) => box.TextCut && box.Text is { Length: > 0 } text
		&& (box.Lines != 1 || text.Contains('\n') || box.TextStyle.Lines is > 1 || box.TextStyle.Fit == EUiTextFit.Wrap
			|| _client.Measure.Measure(text, box.TextStyle, box.TextSize, 0, EUiMeasureMode.Unbounded).Width > box.Rect.W - box.Pad.Across + 1e-6);

	/// <summary>The whole of the words cut under a point of the canvas, and where they stand on it; null where none are.</summary>
	public (string Whole, Vector2 At)? CutAt(Vector2 canvas)
	{
		if (_leaving || _layout is null || _cut.Count == 0 && _edits.Count == 0)
		{
			return null;
		}
		Vector2 pointer = CUiLeanPane.Local(this, canvas);
		for (int index = _cut.Count - 1; index >= 0; index--)
		{
			int id = _cut[index];
			if (id < _tree.Nodes.Count && _layout.Boxes.TryGetValue(id, out CUiBox? box) && box.Text is { Length: > 0 }
				&& CornerUnder(_tree.Nodes[id], box, pointer) is { } corner && Words(_tree.Nodes[id], box) is { } whole)
			{
				return (whole, OnCanvas(_tree.Nodes[id], corner));
			}
		}
		foreach (CUiTreeNode node in _edits)
		{
			if (SeatOf(node)?.Control is CGuiTextBox { CutText: { } typed } && _layout.Boxes.TryGetValue(node.Id, out CUiBox? box)
				&& CornerUnder(node, box, pointer) is { } corner)
			{
				return (typed, OnCanvas(node, corner));
			}
		}
		return null;
	}

	/// <summary>The corner of what is drawn of a node, where the pointer is on it and in every scroll and view it stands in; null elsewhere.</summary>
	private Vector2? CornerUnder(CUiTreeNode node, CUiBox box, Vector2 pointer)
	{
		if (PointerOn(node.Id, pointer) is not { } point)
		{
			return null;
		}
		Vector2 corner = DrawnAt(node, new Vector2((float)box.Rect.X, (float)box.Rect.Y));
		Vector2 end = DrawnAt(node, new Vector2((float)box.Rect.Right, (float)box.Rect.Bottom));
		return point.X >= corner.X && point.X < end.X && point.Y >= corner.Y && point.Y < end.Y && InSight(node, point) ? corner : null;
	}

	/// <summary>A point as a node is drawn, on the canvas.</summary>
	private Vector2 OnCanvas(CUiTreeNode node, Vector2 point) => LeanOver(node) is { } plane ? CUiLeanPane.Seen(plane.Face, point) : CUiLeanPane.Seen(this, point);

	/// <summary>Every text of the window that is drawn cut and in sight, and where its middle is on the canvas: for a script's <c>cuts</c>.</summary>
	public IEnumerable<(string Whole, Vector2 At)> CutWords()
	{
		foreach (int id in _cut.Concat(_edits.Select(node => node.Id)))
		{
			if (_layout.Boxes.TryGetValue(id, out CUiBox? box))
			{
				CUiTreeNode node = _tree.Nodes[id];
				Vector2 middle = DrawnAt(node, new Vector2((float)box.Rect.CentreX, (float)box.Rect.CentreY));
				Vector2 seen = OnCanvas(node, middle);
				if (CutAt(seen) is { } cut)
				{
					yield return (cut.Whole, seen);
				}
			}
		}
	}

	/// <summary>
	/// Every text of the window in sight that is drawn smaller than its style asks, so that it has room: its words, the size it is
	/// drawn at and the one asked for, and where its middle is on the canvas. For a script's <c>small</c>.
	/// </summary>
	public IEnumerable<(string Words, double Drawn, double Asked, Vector2 At)> SmallWords()
	{
		if (_leaving || _layout is null)
		{
			yield break;
		}
		foreach ((int id, CUiBox box) in _layout.Boxes)
		{
			if (box.Text is not { Length: > 0 } text || id >= _tree.Nodes.Count || box.TextSize <= 0 || box.TextSize > box.TextStyle.Size - 0.01)
			{
				continue;
			}
			CUiTreeNode node = _tree.Nodes[id];
			Vector2 seen = OnCanvas(node, DrawnAt(node, new Vector2((float)box.Rect.CentreX, (float)box.Rect.CentreY)));
			if (CornerUnder(node, box, CUiLeanPane.Local(this, seen)) is not null)
			{
				yield return (text, box.TextSize, box.TextStyle.Size, seen);
			}
		}
	}

	/// <summary>The window's own parts to press that say nothing in a tooltip, by their names or their styles, and their words: for a script's <c>tips</c>.</summary>
	public IEnumerable<string> SilentKeys()
	{
		foreach (Interface.Ui.Hits.CUiHitArea area in _hits.Areas)
		{
			CUiTreeNode node = _tree.Nodes[area.Node];
			if (area.Presses && !node.IsElement && TipOf(node).Length == 0)
			{
				CUiProps props = node.EffectiveProps(_conditions);
				yield return $"{(node.Name.Length > 0 ? node.Name : "(" + props.Text("style") + ")")} words '{WordsFor(node)}'";
			}
		}
	}

	/// <summary>The words as they are written and not as <c>case = upper</c> draws them: an element's as it holds them.</summary>
	private string? Words(CUiTreeNode node, CUiBox box) => node.IsElement && !(SeatOf(node) is { } seat && Shows(seat)) ? null
		: box.TextStyle.Upper ? WordsFor(node) ?? box.Text : box.Text;

	/// <summary>Whether a point is in every scroll and view a node stands in: what is scrolled out of them is not there.</summary>
	private bool InSight(CUiTreeNode node, Vector2 point)
	{
		for (CUiTreeNode? at = node.Parent; at is not null && !IsLean(at); at = at.Parent)
		{
			if (at.Kind.Name is not ("scroll" or "view") || !_layout.Boxes.TryGetValue(at.Id, out CUiBox? box))
			{
				continue;
			}
			Vector2 corner = DrawnAt(at, new Vector2((float)box.Rect.X, (float)box.Rect.Y));
			Vector2 end = DrawnAt(at, new Vector2((float)box.Rect.Right, (float)box.Rect.Bottom));
			if (point.X < corner.X || point.X >= end.X || point.Y < corner.Y || point.Y >= end.Y)
			{
				return false;
			}
		}
		return true;
	}
}
