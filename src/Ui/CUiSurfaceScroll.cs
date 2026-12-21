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
			if (props.Get("rail") is { } rail)
			{
				LayRail(pane, rail, box.Rect);
			}
			pane.Moved();
		}
	}

	private void LayRail(CUiScrollPane pane, CUiValue rail, CUiRect rect)
	{
		CUiProps keys = rail.Block ?? CUiProps.Empty;
		double width = keys.Get("width") is { } w ? Look.NumberOf(w) : 8, gap = keys.Get("gap") is { } g ? Look.NumberOf(g) : 0;
		if (pane.Rail is null)
		{
			pane.Rail = new CUiRail(_client, pane);
			_window.AddChild(pane.Rail);
		}
		pane.Rail.Style(keys.Text("style"), rail.Block is null ? rail.Text : keys.Text("thumb"));
		pane.Rail.Position = new Vector2((float)(rect.Right - gap - width), (float)(rect.Y + gap));
		pane.Rail.Size = new Vector2((float)width, (float)Math.Max(0, rect.H - 2 * gap));
		pane.Rail.Visible = true;
	}

	/// <summary>A scroll's rail let go with the state its node held: the window restyled, its nodes' lives begun again.</summary>
	private void DropRails()
	{
		foreach (CUiNodeLife life in _life.Values)
		{
			life.Pane?.Rail?.QueueFree();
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
			pane.Place.Step(now - (pane.Since ?? now - 1.0 / 60));
			bool arrived = pane.Place.Arrived;
			pane.Since = arrived ? null : now;
			pane.Dirty = false;
			gliding |= !arrived;
			_drawer.Repaint(_list, id);
			pane.Moved();
			TakeHits();
			if (_seats.Any(seat => NodeOf(seat) is { } held && In(held, id) && seat.Control is not Gui.CGuiTextBox { Editor: null }))
			{
				PlaceElements();
			}
		}
		return gliding;
	}

	private static bool In(CUiTreeNode node, int holder)
	{
		for (CUiTreeNode? at = node.Parent; at is not null; at = at.Parent)
		{
			if (at.Id == holder)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>How far up what stands in a scroll is drawn from where layout put it.</summary>
	private double ScrolledUp(CUiTreeNode node)
	{
		double by = 0;
		for (CUiTreeNode? at = node.Parent; at is not null; at = at.Parent)
		{
			by += at.Kind.Name == "scroll" ? ScrolledBy(at.Id) : 0;
		}
		return by;
	}

	/// <summary>A notch of the wheel at a point: the innermost scroll there that has more to show takes it.</summary>
	private void Wheel(Vector2 point, int notches)
	{
		if (_hits?.At(point.X, point.Y) is not { } area)
		{
			return;
		}
		for (CUiTreeNode? node = _tree.Nodes[area.Node]; node is not null; node = node.Parent)
		{
			if (node.Kind.Name == "scroll" && _life.TryGetValue(node.Id, out CUiNodeLife? life) && life.Pane is { Scrolls: true } pane)
			{
				pane.GlideNotches(notches);
				return;
			}
		}
	}
}
