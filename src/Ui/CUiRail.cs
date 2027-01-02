using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>
/// The rail of a gliding list, or of a <c>scroll</c> (<c>docs/mechanics/uilanguage.md</c>, section 16): the strip its surface keeps free at the list's
/// right, a track with a thumb as long as the share of the list in view, each drawn by a style of the mod's - a tree of two
/// nodes laid out and painted as any other. The thumb is dragged from where it is taken; pressed off it, its middle comes
/// under the pointer and is dragged from there; the wheel over it moves the list as over a row. The thumb is lit
/// (<c>hover</c>) with the pointer on the rail and <c>held</c> while it is dragged. Nothing of it runs while the list stands
/// still, and it is not there where the whole list shows.
/// </summary>
public partial class CUiRail : Control, IUiMoving
{
	/// <summary>The shortest a thumb gets, so that a long list's can still be taken.</summary>
	private const float LeastThumb = 28f;

	private static readonly IReadOnlySet<string> NoStates = new HashSet<string>();

	private readonly CUiClient _client;
	private readonly IUiScrolled _list;
	private readonly CUiTreeNode _thumb;
	private readonly CUiTreeNode _track;
	private readonly CUiTree _tree;
	private CUiCanvasPainter? _painter;
	private CUiStyleTween? _tween;
	private IReadOnlySet<string> _aimed = NoStates;
	private string _trackStyle = "";
	private string _thumbStyle = "";
	private bool _hover;
	private bool _held;
	private float _grab;

	public CUiRail(CUiClient client, IUiScrolled list)
	{
		_client = client;
		_list = list;
		Name = "UiRail";
		MouseFilter = MouseFilterEnum.Stop;
		_track = new CUiTreeNode(client.Set.Registry.Kinds["free"], CUiProps.Empty, "", 0, Array.Empty<Content.Ui.CUiWhen>());
		_thumb = new CUiTreeNode(client.Set.Registry.Kinds["key"], CUiProps.Empty, "", 0, Array.Empty<Content.Ui.CUiWhen>());
		_track.Children.Add(_thumb);
		_tree = CUiTree.Of("rail", _track);
		list.Glided += Follow;
		TreeExiting += () =>
		{
			_painter?.Free();
			_painter = null;
		};
	}

	/// <summary>The theme's ground it stands on (section 8.6), told by the surface it belongs to; empty for the theme's own.</summary>
	public string Ground { get; set; } = "";

	/// <summary>Taken away for good while what it stands beside stays: it hears of it no more, and is freed.</summary>
	public void LetGo()
	{
		_list.Glided -= Follow;
		QueueFree();
	}

	/// <summary>Whether it runs across, at the foot of a <c>view</c>, not down.</summary>
	public bool Across { get; init; }

	private float Along => Across ? Size.X : Size.Y;

	private float Of(Vector2 point) => Across ? point.X : point.Y;

	/// <summary>The styles it is drawn in, taken again under the look: the track's and the thumb's.</summary>
	public void Style(string track, string thumb)
	{
		_trackStyle = track;
		_thumbStyle = thumb;
		_tween = null;
	}

	/// <summary>Where the thumb stands down the rail, and how long it is.</summary>
	private (float Top, float Length) Thumb()
	{
		float length = Math.Min(Along, Math.Max(LeastThumb, Along * _list.ViewShare));
		return ((Along - length) * _list.ScrollShare, length);
	}

	/// <summary>The list moved, or is longer or shorter: drawn again.</summary>
	public void Follow()
	{
		if (IsInsideTree())
		{
			_client.Animator(this).Want(this);
		}
	}

	public override void _EnterTree()
	{
		_client.Animator(this).Want(this);
	}

	private Rect2 _strip;

	/// <summary>What is looked at before it is drawn: whether what it stands beside still wants a strip kept free for it.</summary>
	public Action? First { get; set; }

	/// <summary>The strip kept free for it, in what holds it: it stands in all of it, or beside the part that scrolls.</summary>
	public void Stand(Rect2 strip)
	{
		_strip = strip;
		StandNow();
	}

	private void StandNow()
	{
		if (_strip.Size == Vector2.Zero)
		{
			return;
		}
		var at = new Vector2(_strip.Position.X, _strip.Position.Y + _list.RailStart);
		var size = new Vector2(_strip.Size.X, Math.Min(_list.RailLength ?? _strip.Size.Y, _strip.Size.Y));
		if (Position != at)
		{
			Position = at;
		}
		if (Size != size)
		{
			Size = size;
		}
	}

	public bool Resolve(double now)
	{
		First?.Invoke();
		StandNow();
		_painter ??= new CUiCanvasPainter(_client, GetCanvasItem());
		bool scrolls = _list.Scrolls;
		MouseFilter = scrolls ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
		var sheet = new CUiStyleSheet(_client.Look.On(Ground), null, _client.StyleChains);
		IReadOnlySet<string> states = States();
		if (_tween is null || !_aimed.SetEquals(states))
		{
			// Aimed once for each change of state: aimed again each frame it would never arrive. The first face it has is there at once.
			CUiComputedStyle face = sheet.Compute(_thumbStyle, states, null, _thumb);
			if (_tween is null)
			{
				_tween = new CUiStyleTween(face);
			}
			else
			{
				_tween.Aim(face, states, now);
			}
			_aimed = states;
		}
		var styles = new Dictionary<int, CUiComputedStyle>
		{
			[_track.Id] = sheet.Compute(_trackStyle, NoStates, null, _track),
			[_thumb.Id] = _tween.At(now),
		};
		(float top, float length) = Thumb();
		var root = new CUiBox { Kind = EUiBoxKind.Free, Node = _track.Id, Width = CUiLength.Units(Size.X), Height = CUiLength.Units(Size.Y) };
		if (scrolls)
		{
			root.Children.Add(new CUiBox
			{
				Node = _thumb.Id, At = Across ? (top, 0) : (0, top), Width = CUiLength.Units(Across ? length : Size.X),
				Height = CUiLength.Units(Across ? Size.Y : length),
				Snap = EUiSnap.None,
			});
		}
		CUiLayout.Run(root, new CUiLayoutOptions(_client.Measure), Size.X, Size.Y);
		var drawer = new CUiDrawListBuilder(_tree, root, styles, _client.Look.On(Ground)) { Pictures = _client.Pictures, Fade = scrolls ? 1 : 0 };
		_painter.Paint(CUiCanvasPlan.Build(drawer.Build().Commands));
		return !_tween.Done(now);
	}

	private IReadOnlySet<string> States()
	{
		var states = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		if (_hover || _held)
		{
			states.Add("hover");
		}
		if (_held)
		{
			states.Add("held");
		}
		return states;
	}

	public override void _Notification(int what)
	{
		if (what == NotificationMouseEnter || what == NotificationMouseExit)
		{
			_hover = what == NotificationMouseEnter;
			Follow();
		}
		else if (what == NotificationVisibilityChanged && !IsVisibleInTree())
		{
			_hover = _held = false;
		}
	}

	/// <summary>How far to either side of it the rail takes the pointer: drawn thin, it is still easily caught.</summary>
	private const float Reach = 4f;

	public override bool _HasPoint(Vector2 point) => Across
		? point.X >= 0f && point.X <= Size.X && point.Y >= -Reach && point.Y <= Size.Y + Reach
		: point.Y >= 0f && point.Y <= Size.Y && point.X >= -Reach && point.X <= Size.X + Reach;

	public override void _GuiInput(InputEvent @event)
	{
		switch (@event)
		{
			case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
				_held = button.Pressed;
				if (button.Pressed)
				{
					(float top, float length) = Thumb();
					float at = Of(button.Position);
					bool taken = at >= top && at <= top + length;
					_grab = taken ? at - top : length / 2f;
					Drag(at);
				}
				Follow();
				AcceptEvent();
				break;
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel:
				_list.GlideNotches(wheel.ButtonIndex == MouseButton.WheelUp ? -1 : 1);
				AcceptEvent();
				break;
			case InputEventMouseMotion motion when _held:
				Drag(Of(motion.Position));
				AcceptEvent();
				break;
		}
	}

	private void Drag(float at)
	{
		(_, float length) = Thumb();
		float room = Along - length;
		if (room > 0f)
		{
			_list.GlideTo((at - _grab) / room, eased: false);
		}
	}
}
