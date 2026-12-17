using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Frontend;

namespace OpenHOI3.Gui;

/// <summary>
/// A mod's view over part of a window (<c>docs/mechanics/frontendlook.md</c>, section 8.1): the elements its look names,
/// taken out of the window into a rectangle of it, drawn larger by the look's scale, clipped to the rectangle, and scrolled
/// by the wheel - across with Shift - or dragged with the right or middle button. Thin bars on its edges say where it
/// stands. The elements keep their names and their places relative to one another, so a screen finds and fills them as
/// before; what stood at the rectangle's corner stands at the view's.
/// </summary>
public sealed partial class CWindowView : Control
{
	private const float BarWidth = 4f;
	private const float WheelStep = 60f;

	private readonly Control _content = new() { Name = "Content", MouseFilter = MouseFilterEnum.Ignore };
	private readonly float _scale;
	private Vector2 _scroll;
	private bool _dragging;

	private CWindowView(CWindowViewLook look)
	{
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
		_content.Position = -_scroll;
		QueueRedraw();
	}

	public override void _Input(InputEvent @event)
	{
		if (!IsVisibleInTree())
		{
			return;
		}
		if (@event is InputEventMouseButton button)
		{
			bool inside = GetGlobalRect().HasPoint(GetGlobalMousePosition());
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
				_dragging = button.Pressed && inside;
				if (_dragging)
				{
					GetViewport().SetInputAsHandled();
				}
			}
		}
		else if (@event is InputEventMouseMotion motion && _dragging)
		{
			_scroll -= motion.Relative / GetGlobalTransformWithCanvas().Scale;
			Apply();
			GetViewport().SetInputAsHandled();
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
