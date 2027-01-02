using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Content.Ui;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>
/// The <c>view</c> containers of a declared window (<c>docs/mechanics/uilanguage.md</c>, section 16): what stands in one -
/// drawn by the surface, the engine's elements, the windows a screen puts in those - is enlarged to the view's width and moved
/// by one transform, none of it laid out or drawn again.
/// </summary>
public partial class CUiSurface
{
	/// <summary>The tree's views: those of the tree on screen, taken again with it.</summary>
	private readonly List<CUiTreeNode> _views = new();

	private CUiViewed ViewedBy(int node) => _life.TryGetValue(node, out CUiNodeLife? life) && life.View is { } pane ? pane.Place.Viewed : new CUiViewed(0, 0, 1);

	/// <summary>
	/// The views of a window being restyled, by their names: a view is the same one under another look, so what stands in it - the
	/// technology tree's seven hundred cards - stays where it is and is not taken out of the renderer's tree and put back, which
	/// held a switch half a second.
	/// </summary>
	private readonly Dictionary<string, CUiViewPane> _kept = new(StringComparer.OrdinalIgnoreCase);

	private static string KeyOf(CUiTreeNode view) => view.Window + "/" + view.Name;

	private CUiViewPane PaneOf(CUiTreeNode node)
	{
		CUiNodeLife life = LifeOf(node.Id);
		if (life.View is null)
		{
			life.View = _kept.Remove(KeyOf(node), out CUiViewPane? pane) ? pane : new CUiViewPane(Wanted);
		}
		return life.View;
	}

	/// <summary>The views put by before the window's tree is taken again: what drops the rest leaves them alone.</summary>
	private void KeepViews()
	{
		foreach (CUiTreeNode node in _views)
		{
			if (node.Name.Length > 0 && _life.TryGetValue(node.Id, out CUiNodeLife? life) && life.View is { } pane && _kept.TryAdd(KeyOf(node), pane))
			{
				life.View = null;
			}
		}
	}

	private bool IsKept(Node holder) => _panes.Values.Any(pane => pane.Content == holder) || _kept.Values.Any(pane => pane.Hold?.Content == holder) || _keptLeans.Values.Any(pane => pane.Content == holder);

	/// <summary>Whatever view the window no longer has, its elements placed elsewhere by now, let go.</summary>
	private void LetGoViews()
	{
		if (_kept.Count == 0)
		{
			return;
		}
		foreach (CUiViewPane pane in _kept.Values)
		{
			foreach (CUiSeat seat in _seats)
			{
				if (pane.Hold is { } hold && IsInstanceValid(seat.Control) && seat.Control.GetParent() == hold.Content && seat.Home is { } home && IsInstanceValid(home))
				{
					seat.Control.Reparent(home, false);     // the variant on screen does not place it
				}
			}
			if (pane.Hold is { } empty)
			{
				TakeOut(empty.Content);
				empty.QueueFree();
			}
			pane.RailDown?.QueueFree();
			pane.RailAcross?.QueueFree();
		}
		_kept.Clear();
	}

	/// <summary>Every view laid out: what it holds measured, its zoom and its room taken, its rails beside it.</summary>
	private void LayViews()
	{
		foreach (CUiTreeNode node in _views)
		{
			if (!_layout.Boxes.TryGetValue(node.Id, out CUiBox? box))
			{
				if (_life.TryGetValue(node.Id, out CUiNodeLife? gone) && gone.View is { } unseen)
				{
					unseen.Hold?.Pose(0, 1);
					Hide(unseen.RailDown);
					Hide(unseen.RailAcross);
				}
				continue;
			}
			CUiViewPane pane = PaneOf(node);
			CUiProps props = node.EffectiveProps(_conditions);
			pane.Notch = props.Get("wheel") is { } wheel ? Look.NumberOf(wheel) : 72;
			pane.Drags = props.Get("drag") is not { } drag || drag.IsTrue;
			pane.RightPress = () => node.EffectiveProps(_conditions).Get("press_right") is { } press ? () => Act(press, node) : null;
			(double least, double most) = props.Get("zoom") is { Items.Count: 2 } zoom ? (Look.NumberOf(zoom.Items[0]), Look.NumberOf(zoom.Items[1])) : (1, 1);
			pane.Place.Laid(HeldBy(node, box), box.W, box.H, box.Pad, least, most);
			CoverHold(node, box, pane);
			CUiValue? rail = props.Get("rail");
			pane.RailDown = LayRail(node, pane.RailDown, pane.Down, rail, box.Rect, across: false);
			pane.RailAcross = LayRail(node, pane.RailAcross, pane.Across, props.Get("rail_across"), box.Rect, across: true);
			pane.Moved();
		}

		static void Hide(CUiRail? rail)
		{
			if (rail is not null)
			{
				rail.Visible = false;
			}
		}
	}

	/// <summary>
	/// What a view holds that is shown, from the view's corner as layout has it: its parts and elements where they stand, and of
	/// a window in it, whatever its screen has put there.
	/// </summary>
	private CUiRect HeldBy(CUiTreeNode view, CUiBox box)
	{
		CUiRect? held = null;
		Visit(view);
		return (held ?? new CUiRect(box.Rect.X, box.Rect.Y, 0, 0)).Offset(-box.Rect.X, -box.Rect.Y);

		void Visit(CUiTreeNode node)
		{
			foreach (CUiTreeNode child in node.Children)
			{
				if (!_layout.Boxes.TryGetValue(child.Id, out CUiBox? part))
				{
					continue;
				}
				if (child.IsElement && SeatOf(child)?.Control is Gui.CGuiWindow window)
				{
					foreach (Node put in window.GetChildren())
					{
						if (put is Control { Visible: true } control and not CUiSurface)
						{
							Vector2 size = put is Gui.CGuiWindow { OwnSurface: { } own } ? own.LaidSize : control.Size;
							Take(new CUiRect(part.Rect.X + control.Position.X, part.Rect.Y + control.Position.Y, size.X, size.Y));
						}
					}
				}
				else if (child.IsElement || child.Children.Count == 0 || _layout.Styles.GetValueOrDefault(child.Id) is { Layers.Count: > 0 })
				{
					Take(part.Rect);
				}
				Visit(child);
			}
		}

		void Take(CUiRect rect)
		{
			if (rect.W > 0 && rect.H > 0)
			{
				held = held is not { } all ? rect : CUiRect.FromEdges(Math.Min(all.Left, rect.Left), Math.Min(all.Top, rect.Top),
					Math.Max(all.Right, rect.Right), Math.Max(all.Bottom, rect.Bottom));
			}
		}
	}

	/// <summary>A view's rail at its right, or at its foot, where its declaration gives one; hidden where it no longer does.</summary>
	private CUiRail? LayRail(CUiTreeNode node, CUiRail? rail, CUiViewAxis axis, CUiValue? written, CUiRect rect, bool across)
	{
		if (written is null)
		{
			if (rail is not null)
			{
				rail.Visible = false;
			}
			return rail;
		}
		CUiProps keys = written.Block ?? CUiProps.Empty;
		double width = keys.Get("width") is { } w ? Look.NumberOf(w) : 8, gap = keys.Get("gap") is { } g ? Look.NumberOf(g) : 0;
		if (rail is null)
		{
			rail = new CUiRail(_client, axis) { Across = across };
			StandsIn(node, null).Into.AddChild(rail);
			UnderLaterWindows(rail, node);
		}
		Vector2 origin = StandsIn(node, null).Origin;
		rail.Ground = GroundOf(node);
		rail.Style(keys.Text("style"), written.Block is null ? written.Text : keys.Text("thumb"));
		rail.Position = (across ? new Vector2((float)(rect.X + gap), (float)(rect.Bottom - gap - width))
			: new Vector2((float)(rect.Right - gap - width), (float)(rect.Y + gap))) - origin;
		rail.Size = across ? new Vector2((float)Math.Max(0, rect.W - 2 * gap), (float)width) : new Vector2((float)width, (float)Math.Max(0, rect.H - 2 * gap));
		rail.Visible = true;
		return rail;
	}

	private void CoverHold(CUiTreeNode view, CUiBox box, CUiViewPane pane)
	{
		(_, Vector2 origin) = StandsIn(view, null);
		pane.Hold?.Cover(new Rect2((float)box.Rect.X - origin.X, (float)box.Rect.Y - origin.Y, (float)box.Rect.W, (float)box.Rect.H));
		pane.Hold?.Move(pane.Place.Viewed);
	}

	/// <summary>Each view on its way moved on by the wall's clock: answers whether any still moves.</summary>
	private bool GlideViews(double now)
	{
		bool gliding = false;
		foreach (CUiTreeNode node in _views)
		{
			if (!_life.TryGetValue(node.Id, out CUiNodeLife? life) || life.View is not { } pane || (pane.Place.Arrived && pane.Since is null && !pane.Dirty)
				|| !_layout.Boxes.ContainsKey(node.Id))
			{
				continue;
			}
			pane.Place.Step(Look.Still ? double.PositiveInfinity : now - (pane.Since ?? now - 1.0 / 60));
			bool arrived = pane.Place.Arrived;
			pane.Since = arrived ? null : now;
			pane.Dirty = false;
			gliding |= !arrived;
			_drawer.Repaint(_list, node.Id);
			pane.Moved();
			TakeHits();
		}
		return gliding;
	}

	/// <summary>The elements a view holds, and its rails, drawn at its opacity and its scale, as its style and its own animation have them now.</summary>
	private void PoseViews()
	{
		foreach (CUiTreeNode node in _views)
		{
			if (_life.TryGetValue(node.Id, out CUiNodeLife? life) && life.View is { } pane && _layout.Boxes.ContainsKey(node.Id))
			{
				CUiComputedStyle style = LiveStyle(node.Id) ?? _layout.Styles.GetValueOrDefault(node.Id) ?? CUiComputedStyle.None;
				CUiAnimFrame? play = MotionOf(node.Id);
				double opacity = style.Opacity * (play?.Opacity ?? 1);
				pane.Hold?.Pose(opacity, style.Scale * (play?.Scale ?? 1));
				CUiProps props = node.EffectiveProps(_conditions);
				Fade(pane.RailDown, props.Has("rail"), opacity);
				Fade(pane.RailAcross, props.Has("rail_across"), opacity);
			}
		}

		static void Fade(CUiRail? rail, bool there, double opacity)
		{
			if (rail is not null)
			{
				rail.Modulate = new Color(1f, 1f, 1f, (float)opacity);
				rail.Visible = there && opacity > 0.004;
			}
		}
	}

	/// <summary>
	/// A window shows something else (<see cref="Gui.CGuiWindow.ResetView"/>): each scroll and view its own declaration has, and
	/// not those of a window in it, back at its start.
	/// </summary>
	public void ResetScrolls(string window)
	{
		// A node bears the name of the window whose declaration placed it, this one's own among them.
		foreach (CUiTreeNode node in _views.Concat(_scrolls))
		{
			if (node.Window.Equals(window, StringComparison.OrdinalIgnoreCase) && _life.TryGetValue(node.Id, out CUiNodeLife? life))
			{
				life.View?.Reset();
				life.Pane?.GlideTo(0f, eased: false);
			}
		}
	}

	/// <summary>Where a point as layout has it is drawn, through every scroll and view a node stands in, the innermost first.</summary>
	private Vector2 DrawnAt(CUiTreeNode node, Vector2 point)
	{
		for (CUiTreeNode? at = node.Parent; at is not null; at = at.Parent)
		{
			if (IsLean(at))
			{
				break;                                      // on its own flat plane, where the pointer is brought to
			}
			if (at.Kind.Name == "scroll")
			{
				point.Y -= (float)ScrolledBy(at.Id);
			}
			else if (at.Kind.Name == "view" && _layout.Boxes.TryGetValue(at.Id, out CUiBox? box))
			{
				(double x, double y) = ViewedBy(at.Id).Drawn(box.Rect, point.X, point.Y);
				point = new Vector2((float)x, (float)y);
			}
		}
		return point;
	}

	/// <summary>Whether a node's words are drawn enlarged: it, or the whole window, stands in a view.</summary>
	private bool Enlarged(int id)
	{
		if (_inView)
		{
			return true;
		}
		for (CUiTreeNode? at = _views.Count == 0 ? null : _tree.Nodes[id].Parent; at is not null; at = at.Parent)
		{
			if (at.Kind.Name == "view")
			{
				return true;
			}
		}
		return false;
	}

	private bool _inView;
}
