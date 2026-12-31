using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>
/// Of a declared window's surface (<see cref="CUiSurface"/>), a panel made as large as the room it stands in
/// (<c>docs/mechanics/uilanguage.md</c>, section 10.4). Pressed wide, the window is laid out once with the panel over the page
/// in all of its room, and the panel uncovered from its place to there by one position and one size a frame; arrived, what it
/// covers is left out of the layout and hidden, and costs nothing until it is seen again. Back, the window is laid out as it
/// was, once, and the panel's plate closes on its place.
/// </summary>
public partial class CUiSurface
{
	/// <summary>The tree's panels that can be made wide: those of the tree on screen, taken again with it.</summary>
	private readonly List<CUiTreeNode> _wides = new();

	/// <summary>What each of them stands in, by <see cref="KeyOf"/>: kept through a switch of look.</summary>
	private readonly Dictionary<string, CUiWidePane> _panes = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>The one that is wide, on its way there or on its way back; null while all are in their places.</summary>
	private CUiWideWay? _way;

	/// <summary>How large that one is in its place.</summary>
	private (double W, double H) _inPlace;

	/// <summary>What was put over its neighbours for it, and what each stood after, the nearest first: a neighbour may be let go meanwhile, a scroll's hold with its look.</summary>
	private readonly List<(Control Moved, List<Node> After)> _raisedOver = new();

	private CUiTreeNode? PanelOf(CUiWideWay way) => CUiWide.Find(_wides, way.Name, way.Window) is { } found
		&& found.Window.Equals(way.Window, StringComparison.OrdinalIgnoreCase) ? found : null;

	private bool IsOnItsWay(CUiTreeNode panel) => _way is { } way && panel.Name.Equals(way.Name, StringComparison.OrdinalIgnoreCase)
		&& panel.Window.Equals(way.Window, StringComparison.OrdinalIgnoreCase);

	/// <summary>The fact that says which panel is wide, by its name, from the press until it is sent back (section 13.4).</summary>
	private const string WideFact = "wide";

	/// <summary>Whether an element is under a wide panel, not laid out and not looked at.</summary>
	private bool IsHidden(CUiSeat seat) => _layout?.Wide is { Covers: true } wide && NodeOf(seat) is { } node && wide.Hides(node);

	/// <summary>The panel of a name made wide, or put back where it is; <c>none</c> puts back whichever is.</summary>
	internal void Widen(string name, string window)
	{
		CUiTreeNode? panel = CUiWide.Find(_wides, name, window);
		if (_way is { Out: true } && (panel is null || IsOnItsWay(panel)))
		{
			Narrow();
			return;
		}
		if (panel is null || _layout is null || !_layout.Boxes.TryGetValue(panel.Id, out CUiBox? box))
		{
			if (name != "none")
			{
				CDiagnostics.Problem($"interface language: window {_type.Name} widens '{name}', which is no panel of it that `widens`");
			}
			return;
		}
		if (_way is not null && !IsOnItsWay(panel))
		{
			NarrowAtOnce();
		}
		// Sent on from wherever it is on its way back.
		CUiRect from = _way?.At(CUiAnimator.Now, box.Rect) ?? box.Rect;
		_inPlace = (box.Exact.W, box.Exact.H);
		KeepPlaces(panel);
		_way ??= new CUiWideWay(panel.Window, panel.Name);
		Send(panel, wide: true, from);
		Lift(panel);
	}

	/// <summary>Whichever panel is wide sent back to its place.</summary>
	private void Narrow()
	{
		if (_way is not { Out: true } way)
		{
			return;
		}
		if (PanelOf(way) is not { } panel || !_layout.Boxes.TryGetValue(panel.Id, out CUiBox? box))
		{
			NarrowAtOnce();
			return;
		}
		SeePlaces();
		Send(panel, wide: false, way.At(CUiAnimator.Now, box.Rect));
		_rebuild = true;                                    // all that was under it taken as it is now
	}

	/// <summary>Whether the window was laid out for the way it is on: it sets out in the frame after, so that the layout takes nothing of its time.</summary>
	private bool _wayLaid;

	private void Send(CUiTreeNode panel, bool wide, CUiRect from)
	{
		CUiAnimationPlay.Spec? spec = CUiAnimationPlay.Read(panel.EffectiveProps(_conditions).Get("widens"), Look);
		_way!.Send(wide, from, spec?.Motion ?? CUiMotionSpec.Instant);
		_wayLaid = false;
		if (spec is not null)
		{
			Sound(spec);
		}
		HearKeys();
		_window.Publish(WideFact, wide ? panel.Name : "");
		_client.Animator(this).Want(this);
	}

	/// <summary>Whichever panel is wide in its place again without a way back: the window is hidden, or another is made wide.</summary>
	private void NarrowAtOnce()
	{
		if (_way is null)
		{
			return;
		}
		if (_way.Out)
		{
			SeePlaces();
		}
		_way = null;
		Lower();
		HearKeys();
		_window.Publish(WideFact, "");
		_rebuild = true;
		_client.Animator(this).Later(this);                 // shut with a panel wide: laid out before it is next opened, in frames that have the time
	}

	/// <summary>
	/// An Escape while a panel is wide: it is put back before the page is shut, and what is laid over the page is called off before that.
	/// Answers whether either was.
	/// </summary>
	/// <param name="shuts">The button that has the key, where one has: one in the panel itself keeps it.</param>
	internal bool NarrowFirst(CGuiButton? shuts = null)
	{
		if (_way is not { Out: true } way || _leaving || !IsVisibleInTree() || PanelOf(way) is not { } panel
			|| (shuts is not null && _seatOf.TryGetValue(shuts, out CUiSeat? seat) && NodeOf(seat) is { } node && IsUnder(node, panel)))
		{
			return false;
		}
		// A choice laid over the page is what an Escape is for while it is up: as a press on its veil.
		if (_client.Surfaces.LastOrDefault(other => other != this && !other._leaving && other._veil?.Pressed is not null && other._window.IsVisibleInTree()
			&& _window.IsAncestorOf(other._window)) is { } choice)
		{
			choice._veil!.Pressed!();
			return true;
		}
		Narrow();
		return true;
	}

	// ---- laid out ---------------------------------------------------------------------------------------------------

	/// <summary>How the window is to be laid out for the panel that is wide.</summary>
	private CUiWide? TakeWide(double now)
	{
		if (_wides.Count == 0)
		{
			return null;
		}
		CUiTreeNode? wide = _way is null ? null : PanelOf(_way);
		if (wide is null || !wide.IsPlacedNow(_conditions))
		{
			if (_way is not null)
			{
				_way = null;                                // the look, or its screen, has it no longer
				_window.Publish(WideFact, "");
				Lower();
			}
			wide = null;
		}
		return wide is null || !_way!.Out ? null : new CUiWide(wide) { Covers = _way.Arrived(now), Kept = _inPlace };
	}

	/// <summary>What a panel stands in, made where it stands in the window as its first element is put there, or as it is first laid out.</summary>
	private CUiWidePane WideOf(CUiTreeNode panel, Control? first)
	{
		if (!_panes.TryGetValue(KeyOf(panel), out CUiWidePane? pane))
		{
			_panes[KeyOf(panel)] = pane = new CUiWidePane();
			(Control into, _) = StandsIn(panel, null);
			into.AddChild(pane);
			if (first is not null && first.GetParent() == into)
			{
				into.MoveChild(pane, first.GetIndex());
			}
			UnderLaterWindows(pane, panel);
		}
		return pane;
	}

	/// <summary>The panels stood where layout has them, once their elements are in them.</summary>
	private void LayWide()
	{
		foreach (CUiTreeNode panel in _wides)
		{
			bool there = _layout.Boxes.ContainsKey(panel.Id);
			if (there)
			{
				WideOf(panel, null);
			}
			if (_panes.TryGetValue(KeyOf(panel), out CUiWidePane? pane) && pane.Visible != there)
			{
				pane.Visible = there;
			}
			if (there)
			{
				PoseWide(panel);
			}
		}
		GoToPlaces();
	}

	/// <summary>A panel drawn where it is now: moved from the corner it is laid out at, and cut to what it has uncovered.</summary>
	private void PoseWide(CUiTreeNode panel)
	{
		CUiRect at = _layout.Boxes[panel.Id].Rect;
		(_, Vector2 origin) = StandsIn(panel, null);
		if (!IsOnItsWay(panel) || _way!.Arrived(_now))
		{
			_panes[KeyOf(panel)].Stand(origin, Vector2.Zero, null);
			return;
		}
		CUiRect shown = _way.At(_now, at);
		_panes[KeyOf(panel)].Stand(origin, new Vector2((float)(shown.X - at.X), (float)(shown.Y - at.Y)),
			new Rect2((float)at.X, (float)at.Y, (float)shown.W, (float)shown.H));
	}

	private (double W, double H)? GrowingTo(int node) => _way is { } way && IsOnItsWay(_tree.Nodes[node]) && !way.Arrived(_now)
		&& way.At(_now, _layout.Boxes[node].Rect) is var shown ? (shown.W, shown.H) : null;

	/// <summary>The plate laid under a panel on its way, over what it passes (<c>wide_style</c>): arrived, there is nothing left under it.</summary>
	private CUiComputedStyle? PlateUnder(int node) => GrowingTo(node) is not null && _tree.Nodes[node].Props.Text("wide_style") is { Length: > 0 } style
		? new CUiStyleSheet(Look, _sources, _client.StyleChains).Compute(style, null, _conditions) : null;

	/// <summary>The panel on its way moved on by the wall's clock; arrived, the page under it let go, or the panel put back among it. Answers whether it still moves.</summary>
	private bool StepWide(double now)
	{
		if (_way is not { } way || PanelOf(way) is not { } panel || !_layout.Boxes.ContainsKey(panel.Id))
		{
			return false;
		}
		if (_wayLaid)
		{
			way.Begin(now);
		}
		_wayLaid = true;
		if (!way.Arrived(now))
		{
			_drawer.Repaint(_list, panel.Id);
			PoseWide(panel);
			return true;
		}
		if (way.Out)
		{
			if (_layout.Wide is not { Covers: true })
			{
				Relayout(now, restyled: false);
			}
			return false;
		}
		_way = null;
		_drawer.Repaint(_list, panel.Id);
		PoseWide(panel);
		Lower();
		TakeHits();
		return false;
	}

	/// <summary>The panel, and each window it stands in inside the area, put over what stands beside it: under what the page lays over all of the area.</summary>
	private void Lift(CUiTreeNode panel)
	{
		if (_raisedOver.Count > 0)
		{
			return;
		}
		var wide = new CUiWide(panel) { Covers = true };
		Over(_panes[KeyOf(panel)]);
		for (CUiTreeNode? at = panel.Parent; at is not null && at != wide.Area; at = at.Parent)
		{
			if (at.IsElement && SeatOf(at)?.Control is CGuiWindow window && IsInstanceValid(window))
			{
				Over(window);
			}
		}

		void Over(Control control)
		{
			if (control.GetParent() is not { } holder)
			{
				return;
			}
			List<CUiSeat> beside = _seats.Where(seat => IsInstanceValid(seat.Control) && seat.Control != control && seat.Control.GetParent() == holder).ToList();
			int from = control.GetIndex();
			int last = holder.GetChildCount() - 1;
			foreach (CUiSeat seat in beside)
			{
				if (seat.Control is CGuiWindow && seat.Control.GetIndex() > from && NodeOf(seat) is { } node && node.Id > panel.Id && !wide.Hides(node)
					&& !wide.IsOnTheWay(node))
				{
					last = Math.Min(last, seat.Control.GetIndex() - 1);
				}
			}
			// What its screen put at a place of the page since stands over those windows too: under them, where the file has it.
			foreach (CUiSeat seat in beside.Where(seat => seat.Control.GetIndex() > last && NodeOf(seat) is { } node && wide.Hides(node)).ToList())
			{
				holder.MoveChild(seat.Control, last + 1);
				last++;
			}
			if (last > from)
			{
				_raisedOver.Add((control, holder.GetChildren().Take(from).Reverse().ToList()));
				holder.MoveChild(control, last);
			}
		}
	}

	/// <summary>Whatever was put over its neighbours back where it stood among them.</summary>
	private void Lower()
	{
		foreach ((Control moved, List<Node> stoodAfter) in _raisedOver)
		{
			if (IsInstanceValid(moved) && moved.GetParent() is { } holder)
			{
				// What draws the page is among them, and is never let go: nothing is put back under it.
				Node? after = stoodAfter.FirstOrDefault(node => IsInstanceValid(node) && node.GetParent() == holder);
				int at = after is not null ? after.GetIndex() + 1 : 0;
				if (at < moved.GetIndex())
				{
					holder.MoveChild(moved, at);
				}
			}
		}
		_raisedOver.Clear();
	}

	// ---- where its lists stand --------------------------------------------------------------------------------------

	/// <summary>A list or a scroll of a panel made wide: where it stood in its place, where it was put in the wide panel, and where it stood there at last.</summary>
	private sealed class Place
	{
		public CUiSeat? List { get; init; }

		public CUiTreeNode? Scroll { get; init; }

		public (int Row, float Past) Narrow { get; init; }

		public (int Row, float Past)? Put { get; set; }

		public (int Row, float Past)? Left { get; set; }
	}

	private readonly List<Place> _places = new();

	/// <summary>Whether they are still to be put where they stood, by the layout that comes next.</summary>
	private bool _placesDue;

	private (int Row, float Past)? StandsAt(Place place) => place.List?.Control is CGuiListBox list && IsInstanceValid(list) ? list.Standing
		: place.Scroll is { } scroll && ReferenceEquals(_tree.Nodes.ElementAtOrDefault(scroll.Id), scroll) ? (0, (float)ScrolledBy(scroll.Id)) : null;

	/// <summary>Taken as the panel is made wide, unless it is on its way back and they have not moved since.</summary>
	private void KeepPlaces(CUiTreeNode panel)
	{
		_places.Clear();
		foreach (CUiSeat seat in _seats)
		{
			if (seat.Control is CGuiListBox list && IsInstanceValid(list) && NodeOf(seat) is { } node && IsUnder(node, panel))
			{
				_places.Add(new Place { List = seat, Narrow = list.Standing });
			}
		}
		foreach (CUiTreeNode scroll in _scrolls.Where(scroll => IsUnder(scroll, panel)))
		{
			_places.Add(new Place { Scroll = scroll, Narrow = (0, (float)ScrolledBy(scroll.Id)) });
		}
		_placesDue = true;
	}

	/// <summary>Where they stand in the wide panel as it is sent back, before the layout of its place moves them.</summary>
	private void SeePlaces()
	{
		foreach (Place place in _places)
		{
			place.Left = StandsAt(place);
		}
		_placesDue = true;
	}

	/// <summary>
	/// Each of them where it was: the row that stood at its top at its top again, in however many columns the rows are now - and
	/// back in its place exactly where it stood there, where it was not scrolled meanwhile, else at the row it was scrolled to.
	/// </summary>
	private void GoToPlaces()
	{
		if (!_placesDue)
		{
			return;
		}
		_placesDue = false;
		bool wide = _way is { Out: true };
		foreach (Place place in _places)
		{
			(int Row, float Past) to = wide || place.Left is null || place.Left == place.Put ? place.Narrow
				: place.List is null ? place.Left.Value : (place.Left.Value.Row, 0f);
			if (place.List?.Control is CGuiListBox list && IsInstanceValid(list))
			{
				list.StandAt(to.Row, wide ? 0f : to.Past);
			}
			else if (place.Scroll is { } scroll && _life.GetValueOrDefault(scroll.Id)?.Pane is { } pane && StandsAt(place) is not null)
			{
				pane.StandAt(to.Past);
			}
			place.Put = StandsAt(place);
		}
		if (!wide)
		{
			_places.Clear();
		}
	}
}
