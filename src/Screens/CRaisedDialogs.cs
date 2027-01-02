using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Gui;

namespace OpenHOI3.Screens;

/// <summary>
/// The dialogs that stand in front of every window, the last opened or pressed on top: any window declared with
/// <c>eu3dialogtype</c> that names a background, as the original's - a message's popup once its background is pressed. A dialog is made inside what asks it - a
/// panel, a screen, the menu - and leaves that place when it is raised, but <b>still belongs to it</b>: it is hidden while
/// that is hidden and goes when that goes. What is opened later goes over it (<see cref="Lower"/>). See
/// <c>docs/mechanics/interface.md</c>, section 3.
/// </summary>
public sealed partial class CRaisedDialogs : Control
{
	private CGuiContext _context = null!;

	/// <summary>What each raised dialog was made in.</summary>
	private readonly Dictionary<CGuiWindow, Node> _owners = new();

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CGuiContext context)
	{
		_context = context;
	}

	public override void _Ready()
	{
		Name = "RaisedDialogs";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_context.RaiseDialog = Raise;
		_context.RaiseHolders = RaiseHolders;
	}

	public override void _ExitTree()
	{
		// The interface's context outlives a game, and this does not.
		if (_context.RaiseDialog == Raise)
		{
			_context.RaiseDialog = null;
		}
		if (_context.RaiseHolders == RaiseHolders)
		{
			_context.RaiseHolders = null;
		}
	}

	private void Raise(CGuiWindow window)
	{
		// Over what was opened since the last was raised, too.
		MoveToFront();
		if (window.GetParent() == this)
		{
			window.MoveToFront();
			return;
		}
		if (!_owners.ContainsKey(window) && window.GetParent() is { } owner)
		{
			Belong(window, owner);
		}
		window.Reparent(this, keepGlobalTransform: true);
	}

	/// <summary>
	/// The cards of a deck of declared dialogs brought in front, by what holds each - a message's popup whole. They belong to nothing
	/// that could be hidden or go before them.
	/// </summary>
	private void RaiseHolders(IReadOnlyList<Control> holders)
	{
		MoveToFront();
		foreach (Control holder in holders)
		{
			if (holder.GetParent() == this)
			{
				holder.MoveToFront();
			}
			else
			{
				holder.Reparent(this, keepGlobalTransform: false);
			}
		}
	}

	private void Belong(CGuiWindow window, Node owner)
	{
		_owners[window] = owner;
		owner.TreeExiting += Gone;
		if (owner is CanvasItem item)
		{
			item.VisibilityChanged += Follow;
		}
		window.TreeExiting += Closed;

		void Part()
		{
			owner.TreeExiting -= Gone;
			if (owner is CanvasItem shown)
			{
				shown.VisibilityChanged -= Follow;
			}
			window.TreeExiting -= Closed;
			_owners.Remove(window);
		}

		void Gone()
		{
			Part();
			window.QueueFree();
		}

		// It leaves the tree as it is moved from place to place as well, and is not done with then.
		void Closed()
		{
			if (window.IsQueuedForDeletion())
			{
				Part();
			}
		}

		void Follow()
		{
			if (owner is CanvasItem shown)
			{
				window.Visible = shown.IsVisibleInTree();
			}
		}
	}

	/// <summary>
	/// Something has come up over every window: the dialogs go under it, on top of what stands in that place - but none goes
	/// under the window it belongs to, as the menu's own question would.
	/// </summary>
	public void Lower(Control to)
	{
		foreach (Control raised in GetChildren().OfType<Control>().ToList())
		{
			if (raised is not CGuiWindow window)
			{
				raised.Reparent(to, keepGlobalTransform: false);
				continue;
			}
			if (_owners.TryGetValue(window, out Node? owner) && PlaceInHud(owner) > to.GetIndex())
			{
				continue;
			}
			window.Reparent(to, keepGlobalTransform: true);
		}
	}

	/// <summary>Where in the HUD the node or what holds it stands, or -1.</summary>
	private int PlaceInHud(Node node)
	{
		for (Node? each = node; each is not null; each = each.GetParent())
		{
			if (each.GetParent() == GetParent())
			{
				return each.GetIndex();
			}
		}
		return -1;
	}
}
