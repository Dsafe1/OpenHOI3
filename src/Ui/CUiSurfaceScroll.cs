using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>
/// The <c>scroll</c> containers of a declared window (<c>docs/mechanics/uilanguage.md</c>, section 16): each keeps where it
/// was scrolled to as the window is laid out again, is sent on by the wheel anywhere over it and by its rail, and glides
/// there with nothing in it drawn again - its content's group is moved.
/// </summary>
public partial class CUiSurface
{
	/// <summary>The tree's scrolls: those of the tree on screen, taken again with it.</summary>
	private readonly List<CUiTreeNode> _scrolls = new();

	private double ScrolledBy(int node) => _life.TryGetValue(node, out CUiNodeLife? life) && life.Pane is { } pane ? pane.Place.At : 0;

	/// <summary>Every scroll laid out: its room taken, its rail beside it; one no longer laid out loses its rail.</summary>
	private void LayScrolls()
	{
		foreach (CUiTreeNode node in _scrolls)
		{
			if (!_layout.Boxes.TryGetValue(node.Id, out CUiBox? box))
			{
				if (_life.TryGetValue(node.Id, out CUiNodeLife? gone) && gone.Pane?.Rail is { } hidden)
				{
					hidden.Visible = false;
				}
				continue;
			}
			CUiNodeLife life = LifeOf(node.Id);
			CUiScrollPane pane = life.Pane ??= new CUiScrollPane(Wanted);
			CUiProps props = node.EffectiveProps(_conditions);
			pane.Notch = props.Get("wheel") is { } wheel ? Look.NumberOf(wheel) : 72;
			pane.Place.Laid(box);
			pane.Stripped = box.Stripped;
			if (props.Text("restart") is { Length: > 0 } shows)
			{
				string now = shows.Contains('[') ? Interface.Ui.Bindings.CUiBindingEval.Text(shows, _sources.Within(node.Window), Look) : shows;
				if (pane.Showing is { } was && was != now)
				{
					pane.GlideTo(0f, eased: false);
				}
				pane.Showing = now;
			}
			CoverHold(node, box, pane);
			if (props.Get("rail") is { } rail)
			{
				LayRail(node, pane, CUiRailRoom.Of(rail, Look), box);
			}
			pane.Moved();
		}
	}

	/// <summary>
	/// A scroll's rail: in the strip kept free for it at the right of what scrolls, its pad past it; or, where the pad has room
	/// for it - a text's well -, in that, its gap off the scroll's edges.
	/// </summary>
	private void LayRail(CUiTreeNode node, CUiScrollPane pane, CUiRailRoom rail, CUiBox box)
	{
		CUiRect rect = box.Rect;
		(double width, double right, double end) = box.Strip > 0 ? (rail.Width, box.Pad.Right, 0) : (rail.Width, rail.Gap, rail.Gap);
		if (pane.Rail is null)
		{
			pane.Rail = new CUiRail(_client, pane);
			StandsIn(node, null).Into.AddChild(pane.Rail);
			UnderLaterWindows(pane.Rail, node);
		}
		Vector2 origin = StandsIn(node, null).Origin;
		pane.Rail.Ground = GroundOf(node);
		pane.Rail.Style(rail.Track, rail.Thumb);
		pane.Rail.Position = new Vector2((float)(rect.Right - right - width), (float)(rect.Y + end)) - origin;
		pane.Rail.Size = new Vector2((float)width, (float)Math.Max(0, rect.H - 2 * end));
		pane.Rail.Visible = true;
	}

	/// <summary>
	/// A control put in after the elements were made - a window its screen makes, a rail, a scroll's hold - under every window
	/// the declaration places after it: the order is the file's (section 16), a choice laid over a page over all of the page.
	/// </summary>
	private void UnderLaterWindows(Control put, CUiTreeNode node)
	{
		if (put.GetParent() is not { } parent)
		{
			return;
		}
		int at = put.GetIndex();
		foreach (CUiSeat seat in _seats)
		{
			if (seat.Control is Gui.CGuiWindow && IsInstanceValid(seat.Control) && seat.Control != put && seat.Control.GetParent() == parent
				&& seat.Control.GetIndex() < at && NodeOf(seat) is { } later && later.Id > node.Id)
			{
				at = seat.Control.GetIndex();
			}
		}
		if (at != put.GetIndex())
		{
			parent.MoveChild(put, at);
		}
	}

	/// <summary>A scroll's rail let go with the state its node held: the window restyled, its nodes' lives begun again.</summary>
	private void DropRails()
	{
		foreach (CUiNodeLife life in _life.Values)
		{
			life.Pane?.Rail?.QueueFree();
			life.View?.RailDown?.QueueFree();
			life.View?.RailAcross?.QueueFree();
		}
	}

	/// <summary>Each scroll on its way moved on by the wall's clock: answers whether any still moves.</summary>
	private bool Glide(double now)
	{
		bool gliding = false;
		foreach (CUiTreeNode node in _scrolls)
		{
			int id = node.Id;
			if (!_life.TryGetValue(id, out CUiNodeLife? life) || life.Pane is not { } pane || (pane.Place.Arrived && pane.Since is null && !pane.Dirty))
			{
				continue;
			}
			pane.Place.Step(Look.Still ? double.PositiveInfinity : now - (pane.Since ?? now - 1.0 / 60));
			bool arrived = pane.Place.Arrived;
			pane.Since = arrived ? null : now;
			pane.Dirty = false;
			gliding |= !arrived;
			_drawer.Repaint(_list, id);
			pane.Moved();
			TakeHits();
		}
		return gliding;
	}

	/// <summary>
	/// What an element stands in and where that is in the window's own coordinates: the innermost <c>scroll</c>'s hold, the
	/// window placed in this one that holds it, or this one.
	/// </summary>
	/// <param name="first">The element asking: a hold is made just under it, so that what the file puts after a scroll stays over it.</param>
	private (Control Into, Vector2 Origin) StandsIn(CUiTreeNode node, Control? first)
	{
		for (CUiTreeNode? at = node.Parent; at is not null; at = at.Parent)
		{
			if (!_layout.Boxes.TryGetValue(at.Id, out CUiBox? box))
			{
				continue;
			}
			var corner = new Vector2((float)box.Rect.X, (float)box.Rect.Y);
			if (at.Kind.Name == "scroll" && LifeOf(at.Id).Pane is { } pane)
			{
				if (pane.Hold is null)
				{
					(Control into, _) = StandsIn(at, null);
					pane.Hold = new CUiScrollHold(pane);
					into.AddChild(pane.Hold);
					if (first is not null && first.GetParent() == into)
					{
						into.MoveChild(pane.Hold, first.GetIndex());
					}
					UnderLaterWindows(pane.Hold, at);
					CoverHold(at, box, pane);
				}
				return (pane.Hold.Content, corner);
			}
			if (at.Kind.Name == "view")
			{
				CUiViewPane pane_ = PaneOf(at);
				if (pane_.Hold is null)
				{
					(Control into, _) = StandsIn(at, null);
					pane_.Hold = new CUiViewHold(pane_, this);
					into.AddChild(pane_.Hold);
					if (first is not null && first.GetParent() == into)
					{
						into.MoveChild(pane_.Hold, first.GetIndex());
					}
					UnderLaterWindows(pane_.Hold, at);
					CoverHold(at, box, pane_);
				}
				return (pane_.Hold.Content, corner);
			}
			if (IsLean(at))
			{
				return (LeanOf(at, box, first).Content, Vector2.Zero);
			}
			if (CUiWide.Widens(at))
			{
				return (WideOf(at, first).Content, Vector2.Zero);
			}
			if (at.IsElement && at.Kind.Name == "window" && at.Children.Count > 0 && SeatOf(at)?.Control is Gui.CGuiWindow inside)
			{
				return (inside, corner);
			}
		}
		return (_window, Vector2.Zero);
	}

	private void CoverHold(CUiTreeNode scroll, CUiBox box, CUiScrollPane pane)
	{
		(_, Vector2 origin) = StandsIn(scroll, null);
		pane.Hold?.Cover(new Rect2((float)box.Rect.X - origin.X, (float)box.Rect.Y - origin.Y, (float)box.Rect.W, (float)box.Rect.H));
		pane.Hold?.Move(pane.Place.At);
	}

	/// <summary>Every hold emptied, each element back in what it stood in as it was made, and let go: the window restyled.</summary>
	private void DropHolds()
	{
		foreach (CUiSeat seat in _seats)
		{
			if (IsInstanceValid(seat.Control) && seat.Home is { } home && IsInstanceValid(home) && seat.Control.GetParent() is { } parent && parent != home
				&& !IsKept(parent))
			{
				_placing = true;
				seat.Control.Reparent(home, false);
				if (NodeOf(seat) is { } node)
				{
					UnderLaterWindows(seat.Control, node);
				}
				_placing = false;
			}
		}
		foreach (CUiNodeLife life in _life.Values)
		{
			if (life.Pane is { Hold: { } hold } pane)
			{
				TakeOut(hold.Content);
				hold.QueueFree();
				pane.Hold = null;
			}
			if (life.View is { Hold: { } held } view)
			{
				TakeOut(held.Content);
				held.QueueFree();
				view.Hold = null;
			}
		}
	}

	/// <summary>
	/// What the window keeps by name or by list through a switch of look - a list's rail, a table, a slider, a field - taken out of what is
	/// let go, which would be freed with it and still be asked for: laid out again, each goes where the new look has it.
	/// </summary>
	private void TakeOut(Control content)
	{
		foreach (Node child in content.GetChildren())
		{
			if (child is CUiRail or CUiTableView or CUiBar or CUiTyped)
			{
				child.Reparent(_window, false);
			}
		}
	}

	/// <summary>A notch of the wheel at a point: the innermost scroll there that has more to show takes it; whether one did.</summary>
	private bool Wheel(Vector2 point, int notches, int group)
	{
		if (_hits?.Within(group, point.X, point.Y) is not { } area)
		{
			return false;
		}
		for (CUiTreeNode? node = _tree.Nodes[area.Node]; node is not null; node = node.Parent)
		{
			if (node.Kind.Name == "scroll" && _life.TryGetValue(node.Id, out CUiNodeLife? life) && life.Pane is { Scrolls: true } pane)
			{
				pane.GlideNotches(notches);
				return true;
			}
		}
		return false;
	}
}
