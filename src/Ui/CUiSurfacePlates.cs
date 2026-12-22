using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Kinds;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>
/// The hover of a container, and of an element that is no button (<c>docs/mechanics/uilanguage.md</c>, section 9.3): a well, a plate whose style has a face for
/// it is lit while the pointer is anywhere over its shape, whatever element in it takes the pointer. Asked as the pointer
/// comes over an element of the window or leaves one, or moves over the plate itself - never each frame.
/// </summary>
public partial class CUiSurface
{
	private readonly List<CUiTreeNode> _plates = new();
	private readonly HashSet<Control> _plateHooks = new();
	private bool _platesAsked;

	/// <summary>The containers with a face under the pointer, found as the tree is.</summary>
	private void FindPlates()
	{
		_plates.Clear();
		foreach (CUiTreeNode node in _tree.Nodes)
		{
			// An icon that is pressed, a figure with a tooltip: the engine tells of the pointer over a button alone.
			bool quiet = node.IsElement && node.Kind.Name is not ("button" or "checkbox" or "list" or "window" or "place");
			if ((node.Kind.Family == EUiKindFamily.Container || quiet) && !node.Props.Has("states_of")
				&& StyleChainOf(node).Any(style => style.States.Any(block => block.State.Equals("hover", StringComparison.OrdinalIgnoreCase))))
			{
				_plates.Add(node);
			}
		}
	}

	/// <summary>The elements that tell of the pointer over a plate listened to, once each.</summary>
	private void HookPlates()
	{
		if (_plates.Count == 0)
		{
			return;
		}
		foreach (CUiSeat seat in _seats)
		{
			if (IsInstanceValid(seat.Control) && _plateHooks.Add(seat.Control))
			{
				seat.Control.MouseEntered += AskPlates;
				seat.Control.MouseExited += AskPlates;
			}
		}
	}

	/// <summary>Once for all an event brings: the pointer leaves one element and comes over the next in one move.</summary>
	private void AskPlates()
	{
		if (_plates.Count > 0 && !_platesAsked && IsInsideTree())
		{
			_platesAsked = true;
			Callable.From(LightPlates).CallDeferred();
		}
	}

	private void LightPlates()
	{
		_platesAsked = false;
		if (!IsInstanceValid(this) || !IsInsideTree())
		{
			return;
		}
		Vector2 at = GetLocalMousePosition();
		bool here = GetViewport().GuiGetHoveredControl() is { } over && (over == this || _window.IsAncestorOf(over));
		bool aimed = false;
		foreach (CUiTreeNode plate in _plates)
		{
			bool lit = here && HitBy(plate.Id, at);
			if (lit != LifeOf(plate.Id).States.Contains("hover"))
			{
				var states = new HashSet<string>(LifeOf(plate.Id).States, StringComparer.OrdinalIgnoreCase);
				if (!states.Remove("hover"))
				{
					states.Add("hover");
				}
				aimed |= Aim(plate, states);
			}
		}
		if (aimed)
		{
			_client.Animator(this).Want(this);
		}
	}
}
