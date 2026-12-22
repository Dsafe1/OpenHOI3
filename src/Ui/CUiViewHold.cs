using System;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Ui.Layout;

namespace OpenHOI3.Ui;

/// <summary>
/// What holds the engine's elements that stand in a declared <c>view</c> (<c>docs/mechanics/uilanguage.md</c>, section 16):
/// cut at the view's rectangle, enlarged and moved with the content by one transform. The wheel and the pointer held move it
/// over whatever it holds: a press is an element's own until the pointer has gone a few pixels with the button down, and then
/// counts for nothing.
/// </summary>
public partial class CUiViewHold : Control
{
	/// <summary>How far the pointer goes, in the screen's pixels, before a press becomes a drag.</summary>
	private const float DragThreshold = 6f;

	private readonly CUiViewPane _pane;
	private readonly Control _surface;
	private readonly Control _cut;
	private bool _down;
	private bool _dragging;
	private Vector2 _from;
	private Vector2 _last;

	/// <param name="surface">The surface the view is of: the pointer over its ground is over the view.</param>
	public CUiViewHold(CUiViewPane pane, Control surface)
	{
		_pane = pane;
		_surface = surface;
		Name = "UiViewHold";
		MouseFilter = MouseFilterEnum.Ignore;
		_cut = new Control { Name = "Cut", ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
		Content = new Control { Name = "Content", MouseFilter = MouseFilterEnum.Ignore };
		AddChild(_cut);
		_cut.AddChild(Content);
	}

	/// <summary>What the elements stand in: their places are measured from the view's corner, as layout has them.</summary>
	public Control Content { get; }

	/// <summary>Over the view's rectangle, in the coordinates of what it stands in.</summary>
	public void Cover(Rect2 rect)
	{
		Position = rect.Position;
		Size = _cut.Size = Content.Size = rect.Size;
		PivotOffset = rect.Size / 2f;
	}

	/// <summary>The content where the view has it.</summary>
	public void Move(CUiViewed viewed)
	{
		Content.Position = new Vector2((float)viewed.X, (float)viewed.Y);
		Content.Scale = Vector2.One * (float)viewed.Zoom;
	}

	/// <summary>Drawn at the view's own opacity and scale; not there at all, for the pointer either, once it is seen through.</summary>
	public void Pose(double opacity, double scale)
	{
		Modulate = new Color(1f, 1f, 1f, (float)opacity);
		Scale = Vector2.One * (float)scale;
		Visible = opacity > 0.004;
	}

	/// <summary>Whether something stands in one, at any depth: its words are drawn enlarged.</summary>
	public static bool Holds(Node node)
	{
		for (Node? at = node.GetParent(); at is not null; at = at.GetParent())
		{
			if (at is CUiViewHold)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>Whether nothing else lies over the view where the pointer is: an event's window, a choice.</summary>
	private bool OnTop()
	{
		Control? hovered = GetViewport().GuiGetHoveredControl();
		return hovered is null || hovered == _surface || IsAncestorOf(hovered);
	}

	public override void _Input(InputEvent @event)
	{
		if (!IsVisibleInTree() || Modulate.A < 0.9f)
		{
			_down = _dragging = false;
			return;
		}
		if (@event is InputEventMouseButton button)
		{
			Vector2 local = GetGlobalTransformWithCanvas().AffineInverse() * button.Position;
			bool inside = new Rect2(Vector2.Zero, Size).HasPoint(local) && OnTop();
			if (button.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
			{
				if (button.Pressed && inside)
				{
					_pane.GlideNotches(button.ButtonIndex == MouseButton.WheelUp ? -1 : 1, across: button.ShiftPressed);
					GetViewport().SetInputAsHandled();
				}
			}
			else if (_pane.Drags && button.ButtonIndex is MouseButton.Left or MouseButton.Right or MouseButton.Middle)
			{
				_down = button.Pressed && inside;
				_from = _last = button.Position;
				// The left button is the elements' own until the pointer moves; the others drag at once.
				_dragging = _down && button.ButtonIndex != MouseButton.Left;
				if (_dragging)
				{
					GetViewport().SetInputAsHandled();
				}
			}
		}
		else if (@event is InputEventMouseMotion motion && _down)
		{
			if (!_dragging)
			{
				if (motion.Position.DistanceTo(_from) < DragThreshold)
				{
					return;
				}
				_dragging = true;
				CancelHolds(Content);
			}
			// From where the pointer last was, not the event's own relative motion, which a scripted drag leaves at nought.
			Vector2 moved = (motion.Position - _last) / GetGlobalTransformWithCanvas().Scale;
			_last = motion.Position;
			_pane.Drag(moved);
			GetViewport().SetInputAsHandled();
		}
	}

	private static void CancelHolds(Node node)
	{
		foreach (Node child in node.GetChildren())
		{
			(child as CGuiButton)?.CancelHold();
			CancelHolds(child);
		}
	}
}
