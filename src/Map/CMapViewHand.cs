using System;
using Godot;
using OpenHOI3.Interface.Map;

namespace OpenHOI3.Map;

/// <summary>
/// The map dragged by the right button, ours (<see cref="CMapHand"/>; <c>docs/mechanics/map.md</c>, section 8): the ground taken
/// hold of stays under the pointer, however the camera leans or is zoomed meanwhile. It reads nothing of the game, so it goes on
/// while the game's hours run beside the frame.
/// </summary>
public partial class CMapView
{
	private readonly CMapHand _hand = new();

	/// <summary>The map's point the hand holds.</summary>
	private Vector2 _grabbed;

	/// <summary>Whether the pointer was let go of at the screen's edge and has not left it since: the edge does not scroll the map back.</summary>
	private bool _edgeWaits;

	/// <summary>Whether the right button drags the map; off, it does what it does in the original alone.</summary>
	public bool RightDrag { get; set; }

	/// <summary>Told as the right button begins to drag: its press is no order, and one still held for the game's hours is let go of.</summary>
	public Action? HandDragged { get; set; }

	/// <summary>Set while events that waited for the game's hours are given out: the hand has had them as they were made.</summary>
	public bool GivesOutHeld { get; set; }

	/// <summary>Whether the right button is dragging the map.</summary>
	public bool HandDrags => _hand.Drags;

	/// <summary>The right button down over the map, with nothing of the interface under it.</summary>
	public void HandDown(Vector2 at)
	{
		if (RightDrag)
		{
			_hand.Press(new System.Numerics.Vector2(at.X, at.Y));
		}
	}

	/// <summary>The right button let go; answers whether it had dragged the map, so that it is nobody else's.</summary>
	public bool HandUp()
	{
		if (!_hand.Release())
		{
			return false;
		}
		_edgeWaits = true;
		if (CameraSettings?.Invoke().Legacy == true)
		{
			_hand.Stop();
		}
		return true;
	}

	/// <summary>
	/// The hand's share of an event, before the interface's: once it has hold of the map, what the pointer passes over is not lit
	/// and the button's coming up is no click there. Answers whether the event is taken.
	/// </summary>
	private bool TakeHand(InputEvent @event)
	{
		if (GivesOutHeld || !_hand.IsDown)
		{
			return false;
		}
		switch (@event)
		{
			case InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: false }:
				return HandUp();
			case InputEventMouseMotion motion when (motion.ButtonMask & MouseButtonMask.Right) == 0:
				if (_hand.Drags)
				{
					HandUp();                               // let go where the window did not hear of it
				}
				return false;
			case InputEventMouseMotion motion:
				if (_hand.Move(new System.Numerics.Vector2(motion.Position.X, motion.Position.Y)) is { } taken)
				{
					_opening = null;
					StopEase(height: false);
					_scrolls = false;
					_rightPress = null;
					_grabbed = ScreenToMap(new Vector2(taken.X, taken.Y));
					HandDragged?.Invoke();
				}
				_mouse = motion.Position;
				return _hand.Drags;
			default:
				return false;
		}
	}

	/// <summary>The frame's share of the hand, after the camera's own: the held ground brought under the pointer, or the glide after it.</summary>
	private void StepHand(float seconds)
	{
		float zoom = _camera.Zoom.X;
		if (_hand.Drags)
		{
			Vector2 by = ToHeld();
			if (by != Vector2.Zero)
			{
				_camera.Position += by;
				ClampCamera();
				if (Math.Abs(ToHeld().Y) * zoom > 0.5f)
				{
					// The map's north or south end: held anew where the pointer is, so that it comes back as soon as the hand does.
					by.Y -= ToHeld().Y;
					_grabbed = ScreenToMap(new Vector2(_hand.At.X, _hand.At.Y));
				}
			}
			_hand.Moved(new System.Numerics.Vector2(by.X, by.Y) * zoom, seconds);
		}
		else if (_hand.Glides)
		{
			System.Numerics.Vector2 by = _hand.Glide(seconds) / zoom;
			_camera.Position += new Vector2(by.X, by.Y);
			ClampCamera();
		}
	}

	/// <summary>How far the camera has to go for the held ground to be under the pointer, the short way round the map.</summary>
	private Vector2 ToHeld()
	{
		Vector2 off = _grabbed - ScreenToMap(new Vector2(_hand.At.X, _hand.At.Y));
		off.X = Mathf.Wrap(off.X, -_map.Width / 2f, _map.Width / 2f);
		return off;
	}
}
