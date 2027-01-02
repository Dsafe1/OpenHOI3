using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Frontend;

namespace OpenHOI3.Gui;

/// <summary>
/// A mod's view over part of a window (<c>docs/mechanics/frontendlook.md</c>, section 8.1): the elements its look names,
/// taken out of the window into a rectangle of it, drawn larger by the look's scale, clipped to the rectangle, and scrolled
/// by the wheel - across with Shift - or dragged with any button, the left one once it has moved a few units, the press
/// it went down with then counting for nothing. Thin bars on its edges say where it stands. A screen may show and hide
/// it as a whole, zooming and fading as its look's way in and out say. The elements keep their names and their places relative to one another, so a screen finds and fills them as
/// before; what stood at the rectangle's corner stands at the view's.
/// </summary>
public sealed partial class CWindowView : Control
{
	private const float BarWidth = 4f;
	private const float WheelStep = 60f;

	/// <summary>How far the left button moves, in screen pixels, before a press becomes a drag.</summary>
	private const float DragThreshold = 6f;

	private readonly Control _content = new() { Name = "Content", MouseFilter = MouseFilterEnum.Ignore };
	private readonly float _scale;
	private readonly CWindowViewLook _look;
	private Vector2 _scroll;
	private bool _dragging;
	private bool _leftDown;
	private bool _leftDragging;
	private Vector2 _leftFrom;
	private Vector2 _lastAt;
	private float _zoom = 1f;
	private Tween? _tween;
	private bool _shown = true;

	private CWindowView(CWindowViewLook look)
	{
		_look = look;
		_scale = look.Scale;
		Name = "OpenhoiView";
		ClipContents = true;
		MouseFilter = MouseFilterEnum.Ignore;
		Position = new Vector2(look.At.X, look.At.Y);
		Size = new Vector2(look.Size.X, look.Size.Y);
		_content.Scale = new Vector2(_scale, _scale);
		AddChild(_content);
	}

	/// <summary>The window's elements the look names moved into a view of it, put where the first of them stood.</summary>
	public static CWindowView? Attach(CGuiWindow window, CWindowViewLook look)
	{
		var taken = new List<Control>();
		foreach (Node child in window.GetChildren())
		{
			if (child is Control control && look.Takes(control.Name))
			{
				taken.Add(control);
			}
		}
		if (taken.Count == 0)
		{
			return null;
		}
		var view = new CWindowView(look);
		int at = taken[0].GetIndex();
		window.AddChild(view);
		window.MoveChild(view, at);
		var corner = new Vector2(look.At.X, look.At.Y);
		foreach (Control control in taken)
		{
			Vector2 position = control.Position;
			window.RemoveChild(control);
			view._content.AddChild(control);
			control.Position = position - corner;
		}
		return view;
	}

	/// <summary>Whether the screen has the view shown: up, or coming up.</summary>
	public bool Shown => _shown;

	/// <summary>Where the view's rectangle ends, down its window, in the window's own units.</summary>
	public float Bottom => _look.At.Y + _look.Size.Y;

	/// <summary>
	/// The view shown or hidden as a whole, by a screen: coming up from its look's <c>in</c> zoom and fade, going to its
	/// <c>out</c> one and then hidden; at once where the look has none, or <paramref name="quietly"/>.
	/// </summary>
	public void Show(bool shown, bool quietly = false)
	{
		if (shown == _shown && !quietly)
		{
			return;
		}
		_shown = shown;
		_tween?.Kill();
		_tween = null;
		_leftDown = _leftDragging = _dragging = false;
		CWindowMoveLook? move = shown ? _look.In : _look.Out;
		if (quietly || !CInterfaceMotion.Animations || move is null || !IsVisibleInTree() && !shown || GetParent() is CanvasItem { } parent && !parent.IsVisibleInTree())
		{
			Step(1f, null, shown);
			Visible = shown;
			return;
		}
		Visible = true;
		Step(0f, move, shown);
		_tween = CWindowMotion.Unheld(CreateTween());
		_tween.TweenMethod(Callable.From<float>(t => Step(t, move, shown)), 0f, 1f, move.Time);
		_tween.TweenCallback(Callable.From(() =>
		{
			Step(1f, null, shown);
			Visible = shown;
			_tween = null;
		}));
	}

	/// <summary>The view at <paramref name="t"/> of its way in or out: zoomed about its middle, faded.</summary>
	private void Step(float t, CWindowMoveLook? move, bool shown)
	{
		if (move is null)
		{
			_zoom = 1f;
			Modulate = Colors.White;
			Apply();
			return;
		}
		// In: from the far end to rest, slowing as it comes; out: from rest to the far end, quickening as it goes.
		float e = shown ? 1f - Mathf.Pow(1f - t, 3f) : t * t;
		float far = shown ? 1f - e : e;
		_zoom = Mathf.Lerp(1f, move.Zoom, far);
		float alpha = move.Fade ? (shown ? Mathf.Clamp(t * 1.6f, 0f, 1f) : 1f - t) : 1f;
		Modulate = new Color(1f, 1f, 1f, alpha);
		Apply();
	}

	/// <summary>Back to the view's corner: for a screen that shows other things in it.</summary>
	public void Reset()
	{
		_scroll = Vector2.Zero;
		Apply();
	}

	/// <summary>How far the view may scroll: what it shows that is up, less the view, never below nought.</summary>
	private Vector2 Room()
	{
		var bounds = new Rect2();
		bool any = false;
		foreach (Node child in _content.GetChildren())
		{
			if (child is not Control control || !control.Visible)
			{
				continue;
			}
			Rect2 rect = Extent(control);
			bounds = any ? bounds.Merge(rect) : rect;
			any = true;
		}
		if (!any)
		{
			return Vector2.Zero;
		}
		Vector2 end = bounds.End * _scale;
		return new Vector2(Mathf.Max(0f, end.X - Size.X), Mathf.Max(0f, end.Y - Size.Y));
	}

	/// <summary>An element's rectangle in the content's units, grown by what it holds that is up.</summary>
	private Rect2 Extent(Control control)
	{
		Transform2D toContent = _content.GetGlobalTransform().AffineInverse();
		Rect2 rect = toContent * control.GetGlobalRect();
		if (control is CGuiTextBox text)
		{
			// A text reaches as far as the lines it draws, not the most its file lets it have: a description scrolled in
			// a view goes no further than its last line.
			var drawn = new Rect2(Vector2.Zero, new Vector2(control.Size.X, Mathf.Min(control.Size.Y, text.DrawnHeight)));
			rect = toContent * control.GetGlobalTransform() * drawn;
		}
		foreach (Node child in control.GetChildren())
		{
			if (child is Control inner && inner.Visible && inner.Size.X > 0f && !control.ClipContents)
			{
				rect = rect.Merge(Extent(inner));
			}
		}
		return rect;
	}

	private void Apply()
	{
		Vector2 room = Room();
		_scroll = new Vector2(Mathf.Clamp(_scroll.X, 0f, room.X), Mathf.Clamp(_scroll.Y, 0f, room.Y));
		// Zoomed about the view's middle, which stays where it is.
		Vector2 middle = Size / 2f;
		_content.Scale = new Vector2(_scale, _scale) * _zoom;
		_content.Position = middle - (middle + _scroll) * _zoom;
		QueueRedraw();
	}

	/// <summary>
	/// Whether nothing else lies over the view where the mouse is: the control under it is the view's, or a window the view
	/// is part of - not another window over it, such as an event over the technology tree.
	/// </summary>
	private bool OnTop()
	{
		Control? hovered = GetViewport().GuiGetHoveredControl();
		return hovered is null || hovered == this || IsAncestorOf(hovered) || hovered.IsAncestorOf(this);
	}

	public override void _Input(InputEvent @event)
	{
		if (!IsVisibleInTree())
		{
			return;
		}
		if (@event is InputEventMouseButton button)
		{
			// Where the event itself says the mouse is - a scripted click's too - in the view's own units.
			Vector2 local = GetGlobalTransformWithCanvas().AffineInverse() * button.Position;
			bool inside = new Rect2(Vector2.Zero, Size).HasPoint(local) && OnTop();
			if (button.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown && button.Pressed && inside)
			{
				float step = button.ButtonIndex == MouseButton.WheelUp ? -WheelStep : WheelStep;
				if (button.ShiftPressed)
				{
					_scroll.X += step;
				}
				else
				{
					_scroll.Y += step;
				}
				Apply();
				GetViewport().SetInputAsHandled();
			}
			else if (button.ButtonIndex is MouseButton.Right or MouseButton.Middle)
			{
				_dragging = button.Pressed && inside && _shown;
				_lastAt = button.Position;
				if (_dragging)
				{
					GetViewport().SetInputAsHandled();
				}
			}
			else if (button.ButtonIndex == MouseButton.Left)
			{
				// Left alone it is the elements' own: a press, a double press. Only once the mouse has moved with it held does
				// it drag the view, the press it went down with then counting for nothing.
				_leftDown = button.Pressed && inside && _shown;
				_leftFrom = button.Position;
				_lastAt = button.Position;
				if (!button.Pressed)
				{
					_leftDragging = false;
				}
			}
		}
		else if (@event is InputEventMouseMotion motion && (_dragging || _leftDown))
		{
			if (_leftDown && !_dragging && !_leftDragging)
			{
				if (motion.Position.DistanceTo(_leftFrom) < DragThreshold)
				{
					return;
				}
				_leftDragging = true;
				CancelHolds(_content);
			}
			// From where the mouse last was, not the event's own relative motion, which a scripted drag leaves at nought.
			Vector2 moved = motion.Position - _lastAt;
			_lastAt = motion.Position;
			_scroll -= moved / GetGlobalTransformWithCanvas().Scale;
			Apply();
			GetViewport().SetInputAsHandled();
		}
	}

	private static void CancelHolds(Node node)
	{
		foreach (Node child in node.GetChildren())
		{
			if (child is CGuiButton button)
			{
				button.CancelHold();
			}
			CancelHolds(child);
		}
	}

	public override void _Process(double delta)
	{
		// What the view shows comes and goes as the screen fills it: kept within it.
		Apply();
	}

	public override void _Draw()
	{
		Vector2 room = Room();
		var bar = new Color(1f, 1f, 1f, 0.28f);
		if (room.Y > 0f)
		{
			float length = Size.Y * Size.Y / (Size.Y + room.Y);
			float y = (Size.Y - length) * _scroll.Y / room.Y;
			DrawRect(new Rect2(Size.X - BarWidth - 2f, y, BarWidth, length), bar);
		}
		if (room.X > 0f)
		{
			float length = Size.X * Size.X / (Size.X + room.X);
			float x = (Size.X - length) * _scroll.X / room.X;
			DrawRect(new Rect2(x, Size.Y - BarWidth - 2f, length, BarWidth), bar);
		}
	}
}
