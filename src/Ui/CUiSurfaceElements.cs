using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>Of a declared window's surface (<see cref="CUiSurface"/>), the engine's elements put where layout has them: their size, a picture's fit, a list's and a box's rail.</summary>
public partial class CUiSurface
{
	/// <summary>
	/// Every element where layout puts it, in the coordinates of the window that holds it; one the variant on screen does
	/// not place hidden, and shown again when it does. Drawn by its style (<c>draw = face</c>) it is made bare - built and
	/// pressed, its picture and its words not drawn - and a button takes the pointer where its hit area is.
	/// </summary>
	private void PlaceElements()
	{
		_placing = true;
		foreach (CUiSeat seat in _seats)
		{
			if (!IsInstanceValid(seat.Control))
			{
				continue;
			}
			CUiTreeNode? node = NodeOf(seat);
			if (seat.Control is CGuiWindow put_)
			{
				put_.UnderPanel = node is not null && _layout.Wide?.Hides(node) == true;
			}
			if (node is null || !_layout.Boxes.TryGetValue(node.Id, out CUiBox? box))
			{
				// Not placed by the variant on screen, or hidden by its screen: the first hidden by the surface.
				if ((node is null || !IsThere(node)) && seat.Control.Visible)
				{
					seat.HiddenByVariant = true;
					seat.Control.Visible = false;
				}
				continue;
			}
			if (seat.HiddenByVariant)
			{
				seat.HiddenByVariant = false;
				seat.Control.Visible = true;
			}
			CUiRect rect = box.Rect;
			seat.Rect = rect;
			seat.CarriedBy = seat.SwayedBy = Vector2.Zero;
			Control control = seat.Control;
			if (control is CGuiWindow { OwnSurface: { StandsByItself: true } alone })
			{
				seat.PutSize = alone.LaidSize;
				seat.PutKeys = alone.OwnKeys;
				continue;
			}
			CUiProps props = node.EffectiveProps(_conditions);
			if (control is CGuiIcon turnable)
			{
				// Before it is fitted to its box: how it is turned, and how large it is of its own, the look before may have changed.
				if (turnable.PlainFlag && props.Text("as") != "flag")
				{
					turnable.LetPlainFlag();
				}
				if (seat.Bare && Draws(props) != "face")
				{
					turnable.TurnAsFile();
				}
			}
			// Drawn by its own picture where the look before drew it by a style: made and shown before it is fitted to its box, which goes by its size.
			bool shownAgain = seat.Bare && control is not CGuiScrollbar && Draws(props) is "own" or "both";
			if (shownAgain)
			{
				seat.Bare = false;
				control.Modulate = Colors.White;
				CGuiObject.UnmarkBare(control);
			}
			if (control is CGuiObject { Faced: true } left && Draws(props) != "face")
			{
				left.MakePicture();
			}
			(Control into, Vector2 origin) = StandsIn(node, control);
			if (control.GetParent() != into && control.GetParent() is not null)
			{
				control.Reparent(into, false);
				if (into == _window)
				{
					UnderLaterWindows(control, node);       // out of a panel this look has not: a choice laid over the page stays over it
				}
			}
			control.AnchorLeft = control.AnchorTop = control.AnchorRight = control.AnchorBottom = 0f;
			if (control is CGuiTextBox text)
			{
				text.LaidOutWidth = (float)rect.W;
				text.CentresLine = text.GuiType is CGuiTextBoxType { IsEdit: true };
			}
			control.OffsetLeft = (float)rect.X - origin.X;
			control.OffsetTop = (float)rect.Y - origin.Y;
			control.OffsetRight = (float)rect.Right - origin.X;
			control.OffsetBottom = (float)rect.Bottom - origin.Y;
			Vector2 fitted = Vector2.One;
			if (control is CGuiIcon own)
			{
				seat.Natural = own.NaturalSize;
				fitted = Fit(own, props, rect);
			}
			else if (control is CGuiButton pressed && !seat.Bare)
			{
				seat.Natural = pressed.NaturalSize;
				Fit(pressed, props, rect);
			}
			if (control is CGuiListBox list)
			{
				PlaceList(list, props, new Rect2(control.OffsetLeft, control.OffsetTop, (float)rect.W, (float)rect.H));
			}
			else if (control is CGuiOverlappingBox box_)
			{
				box_.Down = props.Text("axis") == "down";
				PlaceBox(box_, props, new Rect2(control.OffsetLeft, control.OffsetTop, (float)rect.W, (float)rect.H));
				if (props.Has("from"))
				{
					box_.Format = props.Text("from") switch
					{
						"right" => EGuiTextFormat.Right, "centre" => EGuiTextFormat.Centre, _ => EGuiTextFormat.Left,
					};
				}
				else
				{
					box_.FormatAsFile();
				}
			}
			else if (control is CGuiWindow { OwnSurface: { } put })
			{
				// What this window was laid out by: given its width it may come out another height, and tells that - laid out again by it then.
				seat.PutSize = put.LaidSize;
				seat.PutKeys = put.OwnKeys;
				// As wide as it asked to be, it is left to ask again: given that, it could never come narrower.
				bool sized = props.Has("width") || props.Has("height");
				bool wide = props.Has("width");
				if ((!sized && seat.Sized) || (!wide && seat.SizedWide))
				{
					put.AskAgain();
				}
				// On whole pixels a width is up to one off what was asked, in a small window a unit and a third: that is no width given.
				else if (put._given is not null || sized || Math.Abs(rect.W - put.LaidSize.X) > 1.01 / Math.Max(0.01, PixelScale()))
				{
					put.Give(rect.W, props.Has("height") ? rect.H : null, box.WholeW - rect.W);
				}
				(seat.Sized, seat.SizedWide) = (sized, wide);
				control.Position += put._motionDelta;       // coming or going meanwhile, it goes on from where it is
			}
			else if (control is CGuiTextBox { Editor: not null } edit)
			{
				bool styled = props.Text("style").Length > 0;
				edit.DrawsPicture = !styled;                // its style draws what lies behind the line typed
				seat.OwnFont ??= edit.Font;
				if (((styled && props.Text("typed_in") is { Length: > 0 } named ? _client.Context.Fonts.Find(named) : null) ?? seat.OwnFont) is { } font
					&& !ReferenceEquals(font, edit.Font))
				{
					edit.ChangeFont(font);
				}
				// What is typed is in the .gui font's own colour, but where the style says one: a theme whose fields are light.
				Color? ink = styled && _layout.Styles.GetValueOrDefault(node.Id) is { } typed && (typed.From.ContainsKey("text.colour") || typed.From.ContainsKey("text.as"))
					? new Color((float)typed.Text.Colour.R, (float)typed.Text.Colour.G, (float)typed.Text.Colour.B, (float)typed.Text.Colour.A) : null;
				if (ink != seat.Ink)
				{
					edit.Colour = seat.Ink = ink;
				}
			}
			if (control is CGuiScrollbar bar)
			{
				CUiSliderFace? face = null;
				foreach (Node child in bar.GetChildren())
				{
					face ??= child as CUiSliderFace;
				}
				if (props.Text("style").Length > 0)
				{
					if (face is null)
					{
						face = new CUiSliderFace(_client, bar);
						bar.AddChild(face);
					}
					face.Ground = GroundOf(node);
					face.Style(props);
				}
				else if (face is not null)
				{
					face.LetGo();                           // the look before drew it by a style
					bar.DrawnByFile();
				}
			}
			else if (shownAgain)
			{
				(control as CGuiButton)?.TurnShield();      // as its file has it again, about the middle of the box it has now
			}
			else if (!seat.Bare && Draws(props) == "face"
				&& control is not CGuiWindow and not CGuiListBox)
			{
				seat.Bare = true;
				control.Modulate = new Color(1f, 1f, 1f, 0f);
				CGuiObject.MarkBare(control);
				(control as CGuiButton)?.TurnShield();      // upright: what turned it is not drawn
				(control as CGuiIcon)?.StandUpright();
			}
			if (control is CGuiIcon ring)
			{
				ring.ClosesRing = props.Text("as") == "ring";
			}
			if (control is CGuiIcon flag && props.Text("as") == "flag")
			{
				flag.PlainFlag = true;
				flag.StandUpright();
				if (props.Text("material") is { Length: > 0 } cloth)
				{
					(double w, double h, double pixel) = (rect.W, rect.H, 1 / PixelScale());
					flag.FlagShown = (picture, shown) => _client.Materials.Apply(picture, cloth, shown, w, h, pixel);
				}
				else if (flag.FlagShown is not null)
				{
					flag.FlagShown = null;                  // the look before drew it through a material
				}
			}
			if (control is CGuiObject element)
			{
				int id = node.Id;
				Vector2 at = new Vector2(control.OffsetLeft, control.OffsetTop) + origin;
				CUiTreeNode stands = node;
				// A flag its type turns by a quarter is seen in the box it is given, not across it.
				bool turned = !seat.Bare && control is CGuiButton { TurnsAside: true };
				if (turned && control is CGuiButton banner)
				{
					banner.StandTurned(new Rect2(control.OffsetLeft, control.OffsetTop, control.OffsetRight - control.OffsetLeft, control.OffsetBottom - control.OffsetTop));
				}
				if (element.Declared is null && (Gives(node, "tooltip") || Gives(node, "off_tooltip")))
				{
					element.Declared = () => WordsOn(seat);
				}
				element.HitShape = point => HitBy(id, DrawnAt(stands, turned ? control.GetTransform() * point + origin : point * fitted + at));
			}
		}
		_placing = false;
	}

	/// <summary>Whether the variant on screen has a node: it and everything it stands in.</summary>
	private bool IsThere(CUiTreeNode node)
	{
		if (_layout.Wide?.Hides(node) == true)
		{
			return false;                                   // under a panel made wide
		}
		for (CUiTreeNode? at = node; at is not null; at = at.Parent)
		{
			if (!at.IsPlacedNow(_conditions))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// An icon drawn by its own picture fitted to the box layout gives it (section 10.3): <c>contain</c> as large as fits,
	/// in the middle, its ratio kept; <c>none</c> its own size there, <c>scale_down</c> whichever of the two is smaller; <c>stretch</c> filling it - scaled as a whole, whatever it draws. As its files have it
	/// where no <c>fit</c> is given. Answers the scale.
	/// </summary>
	private Vector2 Fit(CGuiIcon icon, CUiProps props, CUiRect rect)
	{
		string fit = props.Text("fit", "as_declared");
		Vector2 natural = icon.NaturalSize;
		if (icon.PlainFlag || props.Text("as").Length > 0 || fit == "as_declared" || natural.X <= 0f || natural.Y <= 0f)
		{
			icon.Scale = Vector2.One;
			return Vector2.One;
		}
		if (fit == "cover")
		{
			_client.NotBuilt("icon cover", "an icon's own picture fitted `cover`: it is fitted `contain`");
		}
		// A picture its files turn in its place - the end screen's shield, a quarter round - takes the room it does as it is turned.
		Rect2 turned = new Transform2D(icon.Rotation, Vector2.Zero) * new Rect2(Vector2.Zero, natural);
		var scale = new Vector2((float)rect.W / turned.Size.X, (float)rect.H / turned.Size.Y);
		if (fit != "stretch" || icon.Rotation != 0f)
		{
			float contain = Math.Min(scale.X, scale.Y);
			scale = Vector2.One * (fit switch { "none" => 1f, "scale_down" => Math.Min(1f, contain), _ => contain });
		}
		Vector2 drawn = turned.Size * scale;
		icon.OffsetLeft += ((float)rect.W - drawn.X) / 2f - turned.Position.X * scale.X;
		icon.OffsetTop += ((float)rect.H - drawn.Y) / 2f - turned.Position.Y * scale.Y;
		icon.OffsetRight = icon.OffsetLeft + natural.X;
		icon.OffsetBottom = icon.OffsetTop + natural.Y;
		icon.PivotOffset = Vector2.Zero;
		icon.Scale = scale;
		return scale;
	}

	/// <summary>
	/// Whether the declaration draws the face of an element that is about to be made, by what it says of it outright; a <c>when</c>
	/// that says otherwise has its picture made as it is placed (<see cref="PlaceElements"/>).
	/// </summary>
	internal bool DrawsFaceOf(string window, string element)
	{
		foreach (CUiTreeNode node in _tree.Nodes)
		{
			if (node.IsElement && node.Name.Equals(element, StringComparison.OrdinalIgnoreCase)
				&& (node.Window.Length == 0 ? _type.Name : node.Window).Equals(window, StringComparison.OrdinalIgnoreCase))
			{
				return Draws(node.Props) == "face";
			}
		}
		return false;
	}

	/// <summary>
	/// What draws an element: its own picture, the face its declaration gives it, or both - the face where it has a style or is shown as something
	/// else, its own picture where nothing is said. One theme may draw by a face what the next leaves to the element.
	/// </summary>
	private static string Draws(CUiProps props) =>
		props.Text("draw", props.Text("style").Length > 0 || props.Has("as") && props.Text("as") != "flag" ? "face" : "own");

	/// <summary>
	/// A button drawn by its own picture, which fills it: with <c>fit = contain</c> as large as fits in the box in the
	/// picture's own ratio, in the middle - a round flag stays round - and otherwise the whole box.
	/// </summary>
	private static void Fit(CGuiButton button, CUiProps props, CUiRect rect)
	{
		Vector2 natural = button.NaturalSize;
		if (props.Text("fit") != "contain" || natural.X <= 0f || natural.Y <= 0f)
		{
			return;
		}
		Vector2 drawn = natural * Math.Min((float)rect.W / natural.X, (float)rect.H / natural.Y);
		button.OffsetLeft += ((float)rect.W - drawn.X) / 2f;
		button.OffsetTop += ((float)rect.H - drawn.Y) / 2f;
		button.OffsetRight = button.OffsetLeft + drawn.X;
		button.OffsetBottom = button.OffsetTop + drawn.Y;
	}

	private readonly Dictionary<CGuiListBox, CUiRail> _rails = new();

	/// <summary>
	/// A list where layout puts it (section 16): with <c>scroll = glide</c> moved by the pixel, and with a <c>rail</c> a strip
	/// at its right kept free of its rows for it, the list's own bar let go; its declared rows as wide as what is left.
	/// </summary>
	private void PlaceList(CGuiListBox list, CUiProps props, Rect2 room)
	{
		// The height it was laid out by: what it wants later is compared with this one, not with what it wanted under another look.
		if (list.WantedHeight is { } laid && _seatOf.TryGetValue(list, out CUiSeat? its))
		{
			its.Natural = new Vector2(0f, laid);
		}
		list.ShowGround(props.Text("draw", props.Text("style").Length > 0 ? "face" : "own") != "face");
		string scroll = props.Text("scroll", "rows");
		bool glides = scroll == "glide";
		if (scroll == "none")
		{
			list.DropBar();
		}
		if (list.AsHighAsItsRows || scroll == "none")
		{
			list.AsHighAsItsRows = scroll == "none";
		}
		if (props.Has("pin"))
		{
			list.ScrollFrom(props.Text("pin"));             // the rows over the first of that window stay
		}
		else if (props.Get("uneven")?.IsTrue == true)
		{
			list.ScrollFrom("");                            // every one scrolls, by its own height
		}
		else
		{
			list.ScrollByRows();
		}
		list.Space(props.Get("gap") is { } between ? (float)Look.NumberOf(between) : 0f,
			props.Get("border") is { } border ? (float)Look.NumberOf(border) : null);
		list.Share = props.Get("share")?.Block is { } share
			? (share.Get("least") is { } least ? (float)Look.NumberOf(least) : 0f, share.Get("most") is { } most ? (float)Look.NumberOf(most) : float.MaxValue) : null;
		CUiValue? rail = props.Get("rail");
		float strip = 0f;
		list.Glides = glides;
		if (!(glides && rail is not null))
		{
			if (_rails.Remove(list, out CUiRail? gone) && IsInstanceValid(gone))
			{
				gone.LetGo();                               // the look before had one beside it: it stood on over the rows of this
			}
			_strips.Remove(list);
			if (scroll != "none")
			{
				list.TakeBar();
			}
		}
		if (glides && rail is not null)
		{
			CUiRailRoom written = CUiRailRoom.Of(rail, Look);
			float width = (float)written.Width;
			strip = (float)written.Strip;
			if (!_rails.TryGetValue(list, out CUiRail? made))
			{
				list.DropBar();
				made = new CUiRail(_client, list);
				_rails[list] = made;
				ShownWith(made, list);
				// Beside the list, in the window it stands in - one inside this window goes and comes with its rails.
				(list.GetParent() ?? _window).AddChild(made);
				if (_seatOf.TryGetValue(list, out CUiSeat? listed) && NodeOf(listed) is { } railed)
				{
					UnderLaterWindows(made, railed);
				}
			}
			StandBeside(made, list);
			made.Ground = _seatOf.TryGetValue(list, out CUiSeat? on) && NodeOf(on) is { } stood ? GroundOf(stood) : _ground;
			made.Style(written.Track, written.Thumb);
			made.Stand(new Rect2(room.End.X - width, room.Position.Y, width, room.Size.Y));
			made.Visible = list.Visible;
			made.First = () => Settled(list);
			made.Follow();
		}
		else if (rail is not null)
		{
			_client.NotBuilt("rail", "a rail for a list scrolled by the row: with `scroll = glide` alone");
		}
		// Rows side by side share the width, the gap between them; a list scrolled by the row, or with rows that stay, has one.
		int across = glides && !props.Has("pin") && props.Get("across") is { } beside
			? Math.Max(1, (int)Look.NumberOf(beside)) : 1;
		if (strip > 0f)
		{
			bool before = list.ScrollsBesideRail;
			CUiStrip kept = new(!_strips.TryGetValue(list, out CUiStrip? was) || was.Kept, () => list.Count > 0, () => list.Scrolls, Widen);
			_strips[list] = kept;
			kept.Lay();
			if (list.ScrollsBesideRail != before && _seatOf.TryGetValue(list, out CUiSeat? asked) && _watched.ContainsKey(asked.Name))
			{
				Told(asked);                                // laid out by what it was: looked at again once this layout is done
			}
			return;
		}
		Widen(false);

		void Widen(bool kept)
		{
			float beside = kept ? strip : 0f;
			list.ScrollsBesideRail = kept;
			list.OffsetRight = list.OffsetLeft + room.Size.X - beside;
			list.Resize(new Vector2(room.Size.X - beside, room.Size.Y));
			list.StayWider = props.Has("pin") ? beside : 0f;
			list.Across = across;
			list.WidensLater = _way is not null && !_wayLaid;
			list.SeenWait = _way is { Out: true };
			list.RowWidth = Mathf.Floor((room.Size.X - beside - 2f * list.Border - (across - 1) * list.Gap) / across);
			list.WidensLater = false;
			list.Relayout();                                // cut to its new height, which its offsets may have set already
		}
	}

	/// <summary>The strips of the lists and the boxes with a rail: each kept free only while there is more than shows (<see cref="CUiStrip"/>).</summary>
	private readonly Dictionary<Control, CUiStrip> _strips = new();

	/// <summary>
	/// A list's strip kept or let go as its rows came or went, before its rail is drawn; whatever stands in the window by whether
	/// it scrolls - the head over its columns - laid out again.
	/// </summary>
	private void Settled(Control beside)
	{
		if (IsInstanceValid(beside) && _strips.TryGetValue(beside, out CUiStrip? strip) && strip.Settle() && _seatOf.TryGetValue(beside, out CUiSeat? seat)
			&& _watched.ContainsKey(seat.Name))
		{
			Told(seat);
		}
	}

	/// <summary>A rail put in what holds its list or its box now: another look may have that in a scroll, on a leaning plane or in neither.</summary>
	private void StandBeside(CUiRail rail, Control beside)
	{
		Node holder = beside.GetParent() ?? _window;
		if (rail.GetParent() == holder)
		{
			return;
		}
		rail.Reparent(holder, false);
		if (_seatOf.TryGetValue(beside, out CUiSeat? seat) && NodeOf(seat) is { } node)
		{
			UnderLaterWindows(rail, node);
		}
	}

	/// <summary>A rail hidden and shown with what it stands beside: its screen hides a list without a layout after it.</summary>
	private static void ShownWith(CUiRail rail, Control beside)
	{
		beside.VisibilityChanged += () =>
		{
			if (IsInstanceValid(rail) && !rail.IsQueuedForDeletion() && IsInstanceValid(beside) && rail.Visible != beside.Visible)
			{
				rail.Visible = beside.Visible;
			}
		};
	}

	private readonly Dictionary<CGuiOverlappingBox, CUiRail> _boxRails = new();

	/// <summary>Whether a box is said to be as wide as what it holds: <c>width = fit</c>, written - with none it has its file's.</summary>
	private static bool FitsAcross(CUiProps props) => props.Get("width") is { Form: EUiValueForm.Fit };

	/// <summary>
	/// A box where layout puts it (section 10.3): with <c>scroll = glide</c> its elements whole beside one another and moved along
	/// it, and with a <c>rail</c> a strip at its foot - at its right where it runs down - kept free for it.
	/// </summary>
	private void PlaceBox(CGuiOverlappingBox box, CUiProps props, Rect2 room)
	{
		bool glides = props.Text("scroll") == "glide";
		box.Fits = !glides && FitsAcross(props);
		if (_seatOf.TryGetValue(box, out CUiSeat? fitted))
		{
			fitted.Natural = new Vector2(box.WholeWidth, 0f);
		}
		box.Gap = glides && props.Get("gap") is { } gap ? (float)Look.NumberOf(gap) : 0f;
		box.Glides = glides;
		CUiProps? keys = glides ? props.Get("rail")?.Block : null;
		if (_boxRails.TryGetValue(box, out CUiRail? made) && (keys is null || made.Across == box.Down))
		{
			made.LetGo();                                   // it has none under this look, or runs the other way
			_boxRails.Remove(box);
			made = null;
		}
		if (keys is null)
		{
			return;
		}
		CUiRailRoom rail = CUiRailRoom.Of(props.Get("rail")!, Look);
		(float width, float strip) = ((float)rail.Width, (float)rail.Strip);
		if (made is null)
		{
			_boxRails[box] = made = new CUiRail(_client, box) { Across = !box.Down };
			ShownWith(made, box);
			(box.GetParent() ?? _window).AddChild(made);
			if (_seatOf.TryGetValue(box, out CUiSeat? listed) && NodeOf(listed) is { } railed)
			{
				UnderLaterWindows(made, railed);
			}
		}
		StandBeside(made, box);
		made.Ground = _seatOf.TryGetValue(box, out CUiSeat? on) && NodeOf(on) is { } stood ? GroundOf(stood) : _ground;
		made.Style(rail.Track, rail.Thumb);
		if (box.Down)
		{
			var kept = new CUiStrip(!_strips.TryGetValue(box, out CUiStrip? was) || was.Kept, () => box.Count > 0, () => box.Scrolls,
				beside => box.OffsetRight = box.OffsetLeft + room.Size.X - (beside ? strip : 0f));
			_strips[box] = kept;
			kept.Lay();
			made.First = () => Settled(box);
			made.Stand(new Rect2(room.End.X - width, room.Position.Y, width, room.Size.Y));
		}
		else
		{
			box.OffsetBottom = box.OffsetTop + room.Size.Y - strip;
			made.Stand(new Rect2(room.Position.X, room.End.Y - width, room.Size.X, width));
		}
		made.Visible = box.Visible;
		made.Follow();
	}

	/// <summary>The rail beside a list or a box of this window's; null where it has none.</summary>
	private CUiRail? RailOf(Control element) => element switch
	{
		CGuiListBox list => _rails.GetValueOrDefault(list),
		CGuiOverlappingBox box => _boxRails.GetValueOrDefault(box),
		_ => null,
	};
}
