using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Ui.Hits;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>
/// The keyboard in a container that has <c>walk = yes</c> (<c>docs/mechanics/uilanguage.md</c>, section 16): the arrows move a choice
/// among what is pressed in it, in the order it is drawn, from what the pointer is on where that is one of them; Enter and Space
/// press it. What is chosen is in the state <c>focus</c>, and nothing else of the container in <c>hover</c> meanwhile; the
/// pointer moved, the choice is its again. Nothing is taken while another window's veil covers the screen.
/// </summary>
public partial class CUiSurface
{
	private readonly List<CUiTreeNode> _walks = new();

	/// <summary>The node chosen by the keyboard, and the container it was chosen in; null where none is.</summary>
	private (CUiTreeNode Node, CUiTreeNode In)? _walked;

	/// <summary>Where the pointer rested as the keyboard last chose.</summary>
	private Vector2 _pointerAt;

	/// <summary>Whether its veil lies over the screen now.</summary>
	private bool Veils => CoversScreen && _window.IsUp && IsVisibleInTree();

	private static bool IsUnder(CUiTreeNode node, CUiTreeNode container)
	{
		for (CUiTreeNode? at = node; at is not null; at = at.Parent)
		{
			if (at == container)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// What the arrows go through in a container: its keys and elements that are pressed, seen and not greyed, each once - a
	/// window its screen put there by the first button in it that can be.
	/// </summary>
	private List<(CUiTreeNode Node, CGuiButton? Button)> Steps(CUiTreeNode container)
	{
		var steps = new List<(CUiTreeNode, CGuiButton?)>();
		foreach (CUiHitArea area in _hits?.Areas ?? Array.Empty<CUiHitArea>())
		{
			CUiTreeNode node = _tree.Nodes[area.Node];
			if (!area.Presses || !IsUnder(node, container))
			{
				continue;
			}
			if (!node.IsElement)
			{
				steps.Add((node, null));
				continue;
			}
			if (SeatOf(node) is not { } seat || !Shows(seat))
			{
				continue;
			}
			CGuiButton? button = seat.Control as CGuiButton
				?? (seat.Control as CGuiWindow)?.FindChildren("*", "", true, false).OfType<CGuiButton>().FirstOrDefault(Pressable);
			if (button is not null && Pressable(button))
			{
				steps.Add((node, button));
			}
		}
		return steps;
	}

	private static bool Pressable(CGuiButton button) => button.IsVisibleInTree() && !StatesOf(button).Contains("disabled");

	/// <summary>Asked of nothing where no container is walked: the renderer turns both on for a class that has them.</summary>
	public override void _Ready() => HearKeys();

	private void HearKeys()
	{
		SetProcessInput(_walks.Count > 0);
		SetProcessUnhandledKeyInput(_walks.Count > 0 || _way is { Out: true });
	}

	/// <summary>Whether a key is for this window's containers: it is seen, stays, lies under no veil and nothing is typed into.</summary>
	private bool Hears => !_leaving && _layout is not null && IsVisibleInTree() && _client.Context.KeyboardFocus is not { HasKeyboard: true }
		&& !_client.Surfaces.Any(other => other != this && other.Veils);

	/// <summary>
	/// The arrows, taken here and not as keys nobody took: the client stops them before those are asked for (<c>Main._Input</c>).
	/// And the pointer moved: what it is on is lit again, and the keyboard's choice let go.
	/// </summary>
	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventMouseMotion motion)
		{
			if (_walked is { } walked && motion.GlobalPosition.DistanceSquaredTo(_pointerAt) > 1f)
			{
				Walk(null, walked.In);
			}
			return;
		}
		if (@event is not InputEventKey { Pressed: true } key
			|| key.Keycode switch { Key.Left or Key.Up => -1, Key.Right or Key.Down => 1, _ => 0 } is not (not 0 and var step) || !Hears)
		{
			return;
		}
		if (Reached() is var (container, steps, at))
		{
			GetViewport().SetInputAsHandled();
			_pointerAt = GetViewport().GetMousePosition();
			Walk((steps[at < 0 ? (step < 0 ? steps.Count - 1 : 0) : Math.Clamp(at + step, 0, steps.Count - 1)].Node, container), container);
		}
	}

	/// <summary>Enter and Space press what is chosen, where nothing took them first.</summary>
	public override void _UnhandledKeyInput(InputEvent @event)
	{
		if (@event is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Enter or Key.KpEnter or Key.Space } || !Hears
			|| Reached() is not var (_, steps, at) || at < 0)
		{
			return;
		}
		GetViewport().SetInputAsHandled();
		Touched();
		if (steps[at].Button is { } button)
		{
			button.PressFrom();
		}
		else
		{
			Press(steps[at].Node.Id);
		}
	}

	/// <summary>The container on screen that is walked, what is gone through in it, and where the choice or the pointer is among that; -1 for neither.</summary>
	private (CUiTreeNode Container, List<(CUiTreeNode Node, CGuiButton? Button)> Steps, int At)? Reached()
	{
		foreach (CUiTreeNode container in _walks)
		{
			if (_layout.Boxes.ContainsKey(container.Id) && !IsAway(container) && Steps(container) is { Count: > 0 } steps)
			{
				return (container, steps, _walked is { } walked && walked.In == container ? steps.FindIndex(one => one.Node == walked.Node)
					: steps.FindIndex(one => IsLit(one.Node, container)));
			}
		}
		return null;
	}

	/// <summary>Whether the pointer is on a node, or on a plate it stands on inside the container.</summary>
	private bool IsLit(CUiTreeNode node, CUiTreeNode container)
	{
		for (CUiTreeNode? at = node; at is not null && at != container; at = at.Parent)
		{
			if (LifeOf(at.Id).States.Contains("hover"))
			{
				return true;
			}
		}
		return false;
	}

	private void Walk((CUiTreeNode Node, CUiTreeNode In)? to, CUiTreeNode container)
	{
		_walked = to;
		foreach ((CUiTreeNode node, CGuiButton? _) in Steps(container))
		{
			if (!node.IsElement)
			{
				Stand(node.Id);
			}
			else if (SeatOf(node) is { } seat)
			{
				Told(seat);
			}
		}
		AskPlates();
	}

	/// <summary>A node's states as the keyboard has them, over the pointer's.</summary>
	private void Walked(int node, HashSet<string> states)
	{
		if (_walked is not { } walked || !IsUnder(_tree.Nodes[node], walked.In))
		{
			return;
		}
		if (walked.Node.Id == node)
		{
			states.Add("focus");
		}
		else
		{
			states.Remove("hover");
		}
	}

	/// <summary>An element's states now, the keyboard's choice among them.</summary>
	private HashSet<string> StatesNow(CUiSeat seat, CUiTreeNode? node)
	{
		HashSet<string> states = StatesOf(seat.Control);
		if (node is not null)
		{
			Walked(node.Id, states);
		}
		return states;
	}
}
