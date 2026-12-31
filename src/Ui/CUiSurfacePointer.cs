using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Bindings;
using OpenHOI3.Interface.Ui.Hits;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Shapes;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>Of a declared window's surface (<see cref="CUiSurface"/>), the pointer: where the window takes it, what it is over and what a press of it presses (section 16).</summary>
public partial class CUiSurface
{
	/// <summary>The middles of the <c>key</c>s of a name that can be pressed now, in the order they are drawn: what a script aims at (<c>CClickAims</c>).</summary>
	public IEnumerable<Vector2> KeysNamed(string name)
	{
		foreach (CUiHitArea area in _hits?.Areas ?? Array.Empty<CUiHitArea>())
		{
			if (area.Presses && area.Outline.Count > 0 && _tree.Nodes[area.Node] is { IsElement: false } node && node.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
			{
				yield return new Vector2((area.Outline.Min(point => point.X) + area.Outline.Max(point => point.X)) / 2f,
					(area.Outline.Min(point => point.Y) + area.Outline.Max(point => point.Y)) / 2f);
			}
		}
	}

	/// <summary>Whether a point of the window is in a node's hit area.</summary>
	private bool HitBy(int node, Vector2 point)
	{
		foreach (CUiHitArea area in _hits?.Areas ?? Array.Empty<CUiHitArea>())
		{
			if (area.Node == node)
			{
				return CUiPolygon.Contains(area.Outline, point.X, point.Y);
			}
		}
		return false;
	}

	/// <summary>
	/// Where the surface itself takes the pointer: over a <c>key</c> of the mod's, or a plate that swallows it - never over an
	/// element, which takes it itself, and nowhere else, so the map is clicked through the rest of the window.
	/// </summary>
	public override bool _HasPoint(Vector2 point) => TakesAt(-1, point);

	/// <summary>
	/// Whether another declared window drawn over this one takes the pointer at a point of the screen, or has a veil over the whole
	/// screen: what is there of this one cannot be seen, or not be pressed.
	/// </summary>
	public bool LiesUnder(Vector2 point) => _client.Surfaces.Any(other => other != this && IsInstanceValid(other) && other.IsVisibleInTree()
		&& !other._leaving && other.IsGreaterThan(this)
		&& (other.Veils || other._HasPoint(other.GetGlobalTransform().AffineInverse() * point)));

	/// <summary>The same on a <c>lean</c> group's flat plane (<see cref="CUiLeanFace"/>); -1 is the window's own.</summary>
	internal bool TakesAt(int group, Vector2 point)
	{
		if (_hits is null || Buried)
		{
			return false;
		}
		for (int i = _hits.Areas.Count - 1; i >= 0; i--)
		{
			CUiHitArea area = _hits.Areas[i];
			if (area.Group != group || _tree.Nodes[area.Node].IsElement || IsAway(_tree.Nodes[area.Node]) || (_declared.IsMarker && !area.Presses) || !CUiPolygon.Contains(area.Outline, point.X, point.Y))
			{
				continue;                                   // of a marker its keys alone: the map is pressed through its plate
			}
			return true;
		}
		return false;
	}

	public override void _GuiInput(InputEvent @event) => Input_(@event, -1, this);

	/// <summary>Whether the left button went down on it where nothing of it takes a press, and is still down.</summary>
	private bool _onGround;

	/// <summary>The pointer over a part of the mod's, on the window itself or on a <c>lean</c> group's flat plane.</summary>
	/// <param name="over">What the event came to, which takes it.</param>
	internal void Input_(InputEvent @event, int group, Control over)
	{
		switch (@event)
		{
			case InputEventMouseMotion motion when _gripped:
				DragBy(motion.GlobalPosition - _gripAt);
				_gripAt = motion.GlobalPosition;
				over.AcceptEvent();
				break;
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel:
				if (Wheel(wheel.Position, wheel.ButtonIndex == MouseButton.WheelUp ? -1 : 1, group) || !CUiScrollHold.Holds(this))
				{
					over.AcceptEvent();                          // else it goes up to the scroll this window stands in
				}
				break;
			case InputEventMouseMotion motion:
				Hover(PartAt(motion.Position, group));
				AskPlates();
				break;
			case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
				int at = PartAt(button.Position, group);
				if (!button.Pressed && _onGround && at < 0)
				{
					RaiseCards();
				}
				_onGround = button.Pressed && at < 0 && group < 0;
				_gripped = button.Pressed && at < 0 && group < 0 && GripsAt(button.Position);
				_gripAt = button.GlobalPosition;
				if (_gripped)
				{
					_deck?.Over(this);
				}
				if (button.Pressed && at >= 0)
				{
					_held = at;
					Stand(at);
				}
				else if (!button.Pressed && _held >= 0)
				{
					int was = _held;
					_held = -1;
					Stand(was);
					if (was == at)
					{
						Press(was);
					}
				}
				over.AcceptEvent();
				break;
		}
	}

	/// <summary>The pointer has left the surface, or a plane of its.</summary>
	internal void PointerGone()
	{
		Hover(-1);
		AskPlates();
	}

	public override void _Notification(int what)
	{
		if (what == NotificationMouseExit)
		{
			PointerGone();
		}
		else if (what == NotificationVisibilityChanged && _animated.Count > 0 && IsInsideTree() && _layout is not null)
		{
			ShownAgain();
		}
		if (what == NotificationVisibilityChanged && (_rebuild || _repaint || _factChanged || _follow || _grown || _told.Count > 0 || _painter is { Alive: > 0 })
			&& IsInsideTree() && IsVisibleInTree())
		{
			_client.Animator(this).Want(this);
		}
	}

	/// <summary>The mod's own pressable part under a point - a <c>key</c> or a <c>field</c> - or -1.</summary>
	private int PartAt(Vector2 point, int group)
	{
		CUiHitArea? area = _hits?.Within(group, point.X, point.Y);
		return area is { Presses: true } && !_tree.Nodes[area.Node].IsElement && !IsAway(_tree.Nodes[area.Node]) ? area.Node : -1;
	}

	/// <summary>
	/// The part the pointer is over and the one it holds, found again in the tree of another look, whose nodes have other
	/// numbers. One that is gone is left as the pointer leaves it, and a press begun on it presses nothing.
	/// </summary>
	private void PointAgain(CUiTree was)
	{
		int over = _hover;
		_hover = _tree.Again(was, _hover);
		_held = _tree.Again(was, _held);
		if (over >= 0 && over < was.Nodes.Count && _hover < 0)
		{
			Publish(was.Nodes[over].Props.Get("point")?.Block, was.Nodes[over], taken: false);
		}
	}

	private void LeaveDead()
	{
		if (IsInstanceValid(this) && _hover >= 0 && _hits?.Areas.Any(area => area.Node == _hover && area.Presses) == false)
		{
			Hover(-1);
		}
	}

	private void Hover(int node)
	{
		if (node == _hover)
		{
			return;
		}
		int was = _hover;
		_hover = node;
		if (was >= 0)
		{
			Stand(was);
			Publish(_tree.Nodes[was].Props.Get("point")?.Block, _tree.Nodes[was], taken: false);
		}
		if (node >= 0)
		{
			Stand(node);
			Publish(_tree.Nodes[node].Props.Get("point")?.Block, _tree.Nodes[node]);
		}
		Paint();
	}

	/// <summary>What a node's <c>tooltip</c> says now, in the mod's words; nothing where it has none.</summary>
	private string TipOf(CUiTreeNode node, string key = "tooltip")
	{
		string words = node.EffectiveProps(_conditions).Text(key);
		string text = words.Contains('[') ? CUiBindingEval.Text(words, _sources.Within(node.Window), Look) : words;
		return text.Length > 0 ? _client.Context.Localisation.Localise(text) : "";
	}

	/// <summary>What the part under the pointer says in a tooltip, and where it stands on the screen; null where it says nothing.</summary>
	public (string Text, Vector2 At)? Tip
	{
		get
		{
			if (_hover < 0 || _hover >= _tree.Nodes.Count || !_layout.Boxes.TryGetValue(_hover, out CUiBox? box)
				|| TipOf(_tree.Nodes[_hover]) is not { Length: > 0 } words)
			{
				return null;
			}
			var corner = new Vector2((float)box.Rect.X, (float)box.Rect.Y);
			return (words, LeanOver(_tree.Nodes[_hover]) is { } plane ? CUiLeanPane.Seen(plane.Face, corner) : CUiLeanPane.Seen(this, corner));
		}
	}

	/// <summary>A part's states as the pointer has them: <c>hover</c>, <c>held</c>.</summary>
	private void Stand(int node)
	{
		var states = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		if (node == _hover)
		{
			states.Add("hover");
		}
		if (node == _held)
		{
			states.Add("held");
		}
		Walked(node, states);
		if (Aim(_tree.Nodes[node], states) | AimFollowers(_tree.Nodes[node], states))
		{
			TakeHits();
			_client.Animator(this).Want(this);
		}
	}

	/// <summary>A part pressed: its style's press sound, then what its <c>press</c> or <c>on_press</c> does (section 13.5).</summary>
	private void Press(int node)
	{
		CUiTreeNode part = _tree.Nodes[node];
		if (_targets.GetValueOrDefault(node) is { } style && style.Sounds.TryGetValue("press", out string? sound))
		{
			Play(sound, Loudness(style));
		}
		CUiProps props = part.EffectiveProps(_conditions);
		if ((props.Get("press") ?? props.Get("on_press")) is { } action)
		{
			Act(action, part);
		}
	}
}
