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
/// comes over an element of the window or leaves one, or moves over the plate itself - never each frame. What says
/// <c>states_of</c> such a container by its name is lit with it: a row's words, wherever on the row the pointer is.
/// </summary>
public partial class CUiSurface
{
	private readonly List<CUiTreeNode> _plates = new();
	private readonly HashSet<Control> _plateHooks = new();
	private bool _platesAsked;

	/// <summary>
	/// Where a run a script drives has its pointer, on the canvas: a pushed event moves no pointer of the system's, which is
	/// what is asked otherwise (<c>Debug/CClickScript.cs</c>). Null in play.
	/// </summary>
	public static Vector2? DrivenPointer { get; set; }

	/// <summary>The containers with a face under the pointer, found as the tree is.</summary>
	private void FindPlates()
	{
		_plates.Clear();
		foreach (CUiTreeNode node in _tree.Nodes)
		{
			// An icon that is pressed, a figure with a tooltip: the engine tells of the pointer over a button alone.
			bool quiet = node.IsElement && node.Kind.Name is not ("button" or "checkbox" or "list" or "window" or "place");
			if ((node.Kind.Family == EUiKindFamily.Container || quiet) && !node.Props.Has("states_of")
				&& (IsFollowed(node) || StyleChainOf(node).Any(style => style.States.Any(block => block.State.Equals("hover", StringComparison.OrdinalIgnoreCase)))))
			{
				_plates.Add(node);
			}
		}
	}

	/// <summary>Whether it is a container others take their states from by its name (<c>states_of</c>).</summary>
	private bool IsFollowed(CUiTreeNode node) => !node.IsElement && node.Name.Length > 0 && _following.ContainsKey(node.Name);

	/// <summary>The states a node that follows another is in: an element's as its screen has it, a container's as the pointer does.</summary>
	private HashSet<string> FollowedStates(string name, CUiTreeNode follower)
	{
		if (SeatNamed(name, follower.Window) is null
			&& _tree.Nodes.FirstOrDefault(node => node.Name.Equals(name, StringComparison.OrdinalIgnoreCase) && Leads(node, follower)) is { } part)
		{
			return new HashSet<string>(LifeOf(part.Id).States, StringComparer.OrdinalIgnoreCase);
		}
		return new HashSet<string>(StatesOf(name, follower.Window), StringComparer.OrdinalIgnoreCase);
	}

	/// <summary>Whether a part of the mod's is the one a node that names it means: its window's, and inside an <c>each</c> its own entry's.</summary>
	private static bool Leads(CUiTreeNode part, CUiTreeNode follower) => !part.IsElement && part.Window == follower.Window
		&& (part.Entry.Length == 0 || follower.Entry.StartsWith(part.Entry, StringComparison.Ordinal));

	/// <summary>What follows a container or a key by its name sent to its states with it.</summary>
	private bool AimFollowers(CUiTreeNode part, HashSet<string> states)
	{
		bool aimed = false;
		if (part.Name.Length > 0 && !part.IsElement && _following.TryGetValue(part.Name, out List<CUiTreeNode>? followers))
		{
			foreach (CUiTreeNode follower in followers.Where(follower => Leads(part, follower)))
			{
				aimed |= Aim(follower, new HashSet<string>(states, StringComparer.OrdinalIgnoreCase));
			}
		}
		return aimed;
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
	internal void AskPlates()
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
		Vector2 pointer = DrivenPointer is { } driven ? CUiLeanPane.Local(this, driven) : GetLocalMousePosition();
		bool here = GetViewport().GuiGetHoveredControl() is { } over && (over == this || _window.IsAncestorOf(over));
		bool aimed = false;
		foreach (CUiTreeNode plate in _plates)
		{
			// While the keyboard has its choice in a container, a plate there is lit by that alone: the one it stands on.
			bool walks = _walked is { } walked && IsUnder(plate, walked.In);
			bool lit = !walks && here && PointerOn(plate.Id, pointer) is { } at && HitBy(plate.Id, at);
			bool chosen = walks && IsUnder(_walked!.Value.Node, plate);
			if (lit != LifeOf(plate.Id).States.Contains("hover") || chosen != LifeOf(plate.Id).States.Contains("focus"))
			{
				var states = new HashSet<string>(LifeOf(plate.Id).States, StringComparer.OrdinalIgnoreCase);
				states.Remove("hover");
				states.Remove("focus");
				if (lit || chosen)
				{
					states.Add(lit ? "hover" : "focus");
				}
				aimed |= Aim(plate, states);
				aimed |= AimFollowers(plate, states);
			}
		}
		if (aimed)
		{
			_client.Animator(this).Want(this);
		}
	}
}
