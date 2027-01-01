using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Interface.Input;

namespace OpenHOI3.Gui;

/// <summary>
/// Escape, where a mod declares its windows in the interface language: it puts away what lies on top, one thing a press
/// (<see cref="CEscapeOrder"/>; <c>docs/mechanics/uilanguage.md</c>, section 16). Asked before any button's shortcut and after
/// whatever is typed into, it names no window: each says itself how it is put away (<see cref="CGuiWindow.AnswerEscape"/>). With
/// nothing to put away the key goes on, to a selection on the map and then to the in-game menu.
/// </summary>
public sealed partial class CEscapeKey : Node
{
	private static readonly IReadOnlyList<Node> Nothing = Array.Empty<Node>();

	public override void _ShortcutInput(InputEvent @event)
	{
		if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape } key
			&& CEscapeOrder.Ask<Node>(GetTree().Root, Shown, node => Ask(node, key)) == EEscapeAnswer.Taken)
		{
			GetViewport().SetInputAsHandled();
		}
	}

	private static EEscapeAnswer Ask(Node node, InputEventKey key) => node switch
	{
		CGuiWindow window => window.AnswerEscape(key),
		CGuiModalBlocker => EEscapeAnswer.Held,             // the in-game menu: what is under it is out of the key's reach
		_ => EEscapeAnswer.Passed,
	};

	/// <summary>What stands in a node and is seen: a window on its way out is gone for the key, and a list's rows are no windows over it.</summary>
	private static IReadOnlyList<Node> Shown(Node node)
	{
		if (node is CGuiListBox or CGuiButton or CGuiIcon or CGuiTextBox or Ui.CUiUnseenView || node.GetChildCount() == 0)
		{
			return Nothing;
		}
		var shown = new List<Node>();
		foreach (Node child in node.GetChildren())
		{
			if (child is CanvasItem { Visible: false } or CanvasLayer { Visible: false } or CGuiWindow { GoingInPlace: true } or CGuiWindow { IsLeaving: true }
				|| child.IsQueuedForDeletion())
			{
				continue;
			}
			shown.Add(child);
		}
		return shown;
	}
}
