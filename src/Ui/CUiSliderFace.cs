using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>
/// The face of a declared <c>scrollbar</c> or <c>slider</c> (<c>docs/mechanics/uilanguage.md</c>, sections 10.2 and 10.3), over the bar and taking no
/// pointer: its track, the part of it up to the thumb, the thumb, its two end keys and the value its screen marks on it, each in a style of the theme's and in
/// its own states - the pointer is on it, it is held, the bar is locked or greyed - eased from one to another in the one
/// animator's turn, and drawn only as something of it changes.
/// </summary>
public partial class CUiSliderFace : Control, IUiMoving
{
	private sealed class Part
	{
		public required CUiTreeNode Node { get; init; }
		public string Style { get; set; } = "";
		public CUiStyleTween? Tween { get; set; }
		public IReadOnlySet<string> Aimed { get; set; } = NoStates;
	}

	private static readonly IReadOnlySet<string> NoStates = new HashSet<string>();

	private readonly CUiClient _client;
	private readonly IUiBar _bar;
	private readonly CUiTreeNode _root;
	private readonly CUiTree _tree;
	private readonly Part _track, _fill, _less, _more, _mark, _thumb;
	private CUiCanvasPainter? _painter;
	private double _thick, _inset, _markWidth;

	public CUiSliderFace(CUiClient client, IUiBar bar)
	{
		_client = client;
		_bar = bar;
		Name = "UiSliderFace";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_root = Node();
		_track = Made();
		_fill = Made();
		_less = Made();
		_more = Made();
		_mark = Made();
		_thumb = Made();
		_tree = CUiTree.Of("slider", _root);
		bar.Changed += Follow;
		TreeExiting += () =>
		{
			_painter?.Free();
			_painter = null;
		};

		CUiTreeNode Node() => new(client.Set.Registry.Kinds["free"], CUiProps.Empty, "", 0, Array.Empty<CUiWhen>());
		Part Made()
		{
			CUiTreeNode node = Node();
			_root.Children.Add(node);
			return new Part { Node = node };
		}
	}

	/// <summary>The theme's ground it stands on (section 8.6), told by the surface it belongs to; empty for the theme's own.</summary>
	public string Ground { get; set; } = "";

	/// <summary>Its parts as the declaration has them, taken again under the look; the bar told how long each is.</summary>
	public void Style(CUiProps props)
	{
		(_less.Style, double less) = Part_("less");
		(_more.Style, double more) = Part_("more");
		(_thumb.Style, double thumb) = Part_("thumb");
		(_mark.Style, _markWidth) = Part_("mark");
		_track.Style = props.Text("style");
		_fill.Style = props.Text("fill");
		_thick = props.Get("thick") is { } thick ? _client.Look.On(Ground).NumberOf(thick) : 0;
		_inset = props.Get("inset") is { } inset ? _client.Look.On(Ground).NumberOf(inset) : 0;
		foreach (Part part in new[] { _track, _fill, _less, _more, _mark, _thumb })
		{
			part.Tween = null;
		}
		_bar.DrawnByStyle((float)less, (float)thumb, (float)more);
		Follow();

		(string, double) Part_(string key) => props.Get(key)?.Block is { } block
			? (block.Text("style"), block.Get("width") is { } width ? _client.Look.On(Ground).NumberOf(width) : 0) : ("", 0);
	}

	/// <summary>Taken off a bar that is drawn by its own pictures now.</summary>
	public void LetGo()
	{
		_bar.Changed -= Follow;
		GetParent()?.RemoveChild(this);
		QueueFree();
	}

	private void Follow()
	{
		if (IsInsideTree())
		{
			_client.Animator(this).Want(this);
		}
	}

	public override void _EnterTree() => _client.Animator(this).Want(this);

	public override void _Notification(int what)
	{
		if (what == NotificationResized || (what == NotificationVisibilityChanged && IsInsideTree() && IsVisibleInTree()))
		{
			Follow();
		}
	}

	public bool Resolve(double now)
	{
		if (!IsVisibleInTree())
		{
			return false;                                   // drawn as it is next seen (_Notification)
		}
		_painter ??= new CUiCanvasPainter(_client, GetCanvasItem());
		float scale = GetViewport().GetFinalTransform().Scale.X;
		_painter.Pixel = scale > 0 ? 1 / scale : 1;
		var sheet = new CUiStyleSheet(_client.Look.On(Ground), null, _client.StyleChains);
		var styles = new Dictionary<int, CUiComputedStyle> { [_root.Id] = CUiComputedStyle.None };
		bool easing = false;
		double along = _bar.Across ? Size.X : Size.Y, deep = _bar.Across ? Size.Y : Size.X;
		double less = _bar.LessButtonLength, more = _bar.MoreButtonLength, thumb = _bar.ThumbLength, at = _bar.ThumbStart;
		double from = less + _inset, to = Math.Max(from, along - more - _inset);
		double thick = _thick > 0 ? Math.Min(_thick, deep) : deep;
		var root = new CUiBox { Kind = EUiBoxKind.Free, Node = _root.Id, Width = CUiLength.Units(Size.X), Height = CUiLength.Units(Size.Y) };
		Lay(_track, from, to - from, thick, EScrollbarPart.None);
		Lay(_fill, from, Math.Clamp(at + thumb / 2, from, to) - from, thick, EScrollbarPart.None);
		Lay(_less, 0, less, deep, EScrollbarPart.Less);
		Lay(_more, along - more, more, deep, EScrollbarPart.More);
		if (_bar.MarkOffset is { } mark)
		{
			// Where the thumb's middle would stand at that value.
			Lay(_mark, less + mark + (thumb - _markWidth) / 2, _markWidth, deep, EScrollbarPart.None);
		}
		Lay(_thumb, at, thumb, deep, EScrollbarPart.Thumb);
		CUiLayout.Run(root, new CUiLayoutOptions(_client.Measure) { Scale = scale > 0 ? scale : 1 }, Size.X, Size.Y);
		var drawer = new CUiDrawListBuilder(_tree, root, styles, _client.Look.On(Ground)) { Pictures = _client.Pictures };
		_painter.Paint(CUiCanvasPlan.Build(drawer.Build().Commands));
		return easing;

		void Lay(Part part, double start, double length, double breadth, EScrollbarPart own)
		{
			if (part.Style.Length == 0 || length <= 0 || (part == _thumb && !_bar.HasRange))
			{
				return;
			}
			IReadOnlySet<string> states = StatesOf(own);
			if (part.Tween is null || !part.Aimed.SetEquals(states))
			{
				// Aimed once for each change of state: aimed again each frame it would never arrive.
				bool first = part.Tween is null;
				part.Tween ??= new CUiStyleTween(sheet.Compute(part.Style, states, null, part.Node));
				if (!first)
				{
					part.Tween.Aim(sheet.Compute(part.Style, states, null, part.Node), states, now);
				}
				part.Aimed = states;
			}
			styles[part.Node.Id] = part.Tween.At(now);
			easing |= !part.Tween.Done(now);
			double across = (deep - breadth) / 2;
			// Across, the least value is at the left; down, at the foot.
			root.Children.Add(new CUiBox
			{
				Kind = EUiBoxKind.Free, Node = part.Node.Id,
				At = _bar.Across ? (start, across) : (across, along - start - length),
				Width = CUiLength.Units(_bar.Across ? length : breadth), Height = CUiLength.Units(_bar.Across ? breadth : length),
			});
		}
	}

	/// <summary>
	/// A part's states: an end key's its own; the thumb's, the track's and its fill's the bar's - lit with the pointer anywhere on
	/// it - and every part greyed where the bar is locked or greyed.
	/// </summary>
	private HashSet<string> StatesOf(EScrollbarPart part)
	{
		var states = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		bool end = part is EScrollbarPart.Less or EScrollbarPart.More;
		bool held = _bar.HeldPart == EScrollbarPart.Thumb;
		if (end ? _bar.Pointed == part : _bar.Pointed != EScrollbarPart.None || held)
		{
			states.Add("hover");
		}
		if (end ? _bar.HeldPart == part : held)
		{
			states.Add("held");
		}
		if (_bar.IsOff)
		{
			states.Add("disabled");
		}
		return states;
	}
}
