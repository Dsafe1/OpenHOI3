using System;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Interface.Tooltips;

namespace OpenHOI3.Gui;

/// <summary>
/// Each frame, the tooltip of what is under the mouse into the tooltip box: an element's own,
/// with a button's shortcut, or over the map the province's; its second half once the mouse
/// has been still; the box placed and kept inside the screen. See
/// <c>docs/mechanics/tooltips.md</c>.
///
/// A layer of its own above every other, so that the box is drawn over whatever it is about.
/// </summary>
public partial class CTooltips : CanvasLayer
{
	/// <summary>Above every other layer of the interface.</summary>
	private const int TopLayer = 100;

	private CTooltipBox? _box;
	private readonly CTooltipStill _still = new();
	private string _shortcutLabel = "";
	private ulong _entered;
	private Vector2 _mouse;

	/// <summary>Where the pointer stood the frame before.</summary>
	private Vector2 _mouseBefore;

	/// <summary>
	/// The tooltip of the province under a point of the map, or null for none. Not given
	/// yet: what a province's tooltip says is a reading of its own.
	/// </summary>
	public Func<Vector2, CTooltip?>? MapTooltip { get; set; }

	/// <summary>The minimap's upper left corner on the screen, which a province's tooltip stands over; null where there is none.</summary>
	public Func<Vector2?>? MapTooltipAnchor { get; set; }

	/// <summary>Whether the box is kept off the left and the top of the screen too: an enhanced game's fix.</summary>
	public System.Func<bool>? KeepOnScreen { get; set; }

	/// <summary>Whether a tooltip taller than the screen is scrolled: an enhanced game's fix (<see cref="CTooltipScroll"/>).</summary>
	public System.Func<bool>? Scrolls { get; set; }

	/// <summary>Scrolled by that fix, or because a mod's look has a tooltip less high than the screen.</summary>
	private bool Scrolling => _box?.Tallest(1f) is not null || Scrolls?.Invoke() == true;

	private readonly CTooltipScroll _scroll = new();
	private readonly CTooltipUnder _under = new();
	private string _moreAbove = CTooltipScroll.NoWords;
	private string _moreBelow = CTooltipScroll.NoWords;

	public void Setup(CGuiContext context)
	{
		Name = "Tooltips";
		Layer = TopLayer;
		_box = CTooltipBox.Create(context);
		if (_box is not null)
		{
			AddChild(_box);
		}
		// Rendered once and kept, as the original keeps it.
		_shortcutLabel = context.Localisation.Localise("SHORTCUT");
		// The two lines that stand for what a scrolled tooltip leaves out, the mod's words where it has any.
		_moreAbove = context.Localisation.Find(CTooltipScroll.AboveKey) ?? CTooltipScroll.NoWords;
		_moreBelow = context.Localisation.Find(CTooltipScroll.BelowKey) ?? CTooltipScroll.NoWords;
		// The clock counts from the game being entered.
		_entered = Time.GetTicksUsec();
	}

	/// <summary>
	/// The mouse is followed by its own events, so that a pointer moved by the developer
	/// switches counts as one moved by hand.
	/// </summary>
	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventMouse mouse)
		{
			_mouse = mouse.Position;
		}
		if (@event is not InputEventMouseMotion)
		{
			_touched++;
		}
		// With Alt held the wheel is a scrollable tooltip's, and is kept from the list or the map under it.
		if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel
			&& _box is { Visible: true } && _scroll.Scrollable && Scrolling && Input.IsKeyPressed(Key.Alt))
		{
			_scroll.Wheel(wheel.ButtonIndex == MouseButton.WheelDown ? 1 : -1);
			GetViewport().SetInputAsHandled();
		}
	}

	private static readonly int FrameSection = Debug.CFrameSections.Register("tooltips");

	public override void _Process(double delta)
	{
		var started = Debug.CFrameSections.Start();
		ProcessFrame(delta);
		Debug.CFrameSections.Stop(FrameSection, started);
	}

	private void ProcessFrame(double delta)
	{
		if (_box is null)
		{
			return;
		}
		double seconds = (Time.GetTicksUsec() - _entered) / 1_000_000.0;
		bool still = _still.Update(_mouse.X, _mouse.Y, seconds);
		Vector2 screen = GetViewport().GetVisibleRect().Size;

		CTooltip tooltip = Aside(Ask((int)screen.Y));
		string text = Composed(tooltip, still);
		// What has opened over a pointer at rest is not hovered until that moves: nothing is said of what lies under it. In the
		// frame the mouse has moved in, what is hovered is what is there.
		bool moved = _mouseBefore != _mouse;
		_mouseBefore = _mouse;
		if (text.Length > 0 && !moved && CTooltipCover.Covers(this, GetViewport().GuiGetHoveredControl(), _mouse))
		{
			text = "";
		}
		CTooltipRoom? beside = text.Length == 0 ? null : Beside(text, screen);
		_box.KeepWithin(beside?.Width);
		_box.Show(text);
		if (beside is { IsBeside: true } side && _box.Size.X > side.Width)
		{
			// A table, which is not broken, is wider than the room there: these words stand over the window from now on.
			_tooWide = (text, side.Width);
			beside = Beside(text, screen);
			_box.KeepWithin(beside?.Width);
			_box.Show(text);
		}
		if (text.Length == 0)
		{
			_scroll.Forget();                               // shown again, it is read from its top
			return;
		}
		if (Scrolling)
		{
			bool alt = Input.IsKeyPressed(Key.Alt);
			_scroll.Keys(alt && Input.IsKeyPressed(Key.Up), alt && Input.IsKeyPressed(Key.Down), delta);
			CTooltipWindow window = _scroll.Window(text, _box.LineCount, _box.Room(beside?.Height ?? _box.Tallest(screen.Y) ?? screen.Y));
			_box.ShowLines(window, More(_moreAbove, window.Above), More(_moreBelow, window.Below));
		}
		if (beside is { } room)
		{
			(int left, int top) = CTooltipBeside.Place(room, (int)_box.Size.X, (int)_box.Size.Y, (int)screen.X, (int)screen.Y);
			_box.Position = new Vector2(left, top);
			return;
		}
		(int x, int y) = CTooltipPlacement.Place(tooltip, (int)_box.Size.X, (int)_box.Size.Y, (int)screen.X, (int)screen.Y,
			KeepOnScreen?.Invoke() == true);
		_box.Position = new Vector2(x, y);
	}

	/// <summary>The last words that would not go into the room beside a window, and how wide that was.</summary>
	private (string Text, int Width) _tooWide = ("", 0);

	/// <summary>
	/// The room of a button's tooltip in a declared window that says <c>tooltips = beside</c> (uilanguage.md, section 11.3): beside the
	/// window and off its choices, which are the buttons of one kind with the hovered one. Null for every other tooltip.
	/// </summary>
	private CTooltipRoom? Beside(string text, Vector2 screen)
	{
		if (GetViewport().GuiGetHoveredControl() is not { } hovered || hovered is Ui.IUiTips { Tip: not null } || Element(hovered) is not CGuiButton button)
		{
			return null;
		}
		for (Node? node = button.GetParent(); node is not null; node = node.GetParent())
		{
			if (node is not CGuiWindow { OwnSurface: { } surface } declared)
			{
				continue;
			}
			if (!surface.TipsBeside)
			{
				return null;
			}
			Rect2 choices = button.GetGlobalRect();
			foreach (Node child in button.GetParent().GetChildren())
			{
				if (child is CGuiButton other && ReferenceEquals(other.GuiType, button.GuiType) && other.IsVisibleInTree())
				{
					choices = choices.Merge(other.GetGlobalRect());
				}
			}
			CTooltipRect window = Whole(declared.GetGlobalRect()), all = Whole(choices), pointed = Whole(button.GetGlobalRect());
			CTooltipRoom room = CTooltipBeside.Of(window, all, pointed, (int)screen.X, (int)screen.Y);
			return room.IsBeside && _tooWide == (text, room.Width) ? CTooltipBeside.Over(window, all, pointed, (int)screen.X, (int)screen.Y) : room;
		}
		return null;

		static CTooltipRect Whole(Rect2 rect) => new((int)rect.Position.X, (int)rect.Position.Y, (int)rect.Size.X, (int)rect.Size.Y);
	}

	private (string Text, string Delayed, string Extra, bool Still) _composedOf = ("", "", "", false);
	private string _composed = "";

	/// <summary>The text the box shows, put together again only of other words.</summary>
	private string Composed(CTooltip tooltip, bool still)
	{
		var of = (tooltip.Text, tooltip.Delayed, tooltip.DelayedExtra, still);
		if (of != _composedOf)
		{
			_composedOf = of;
			_composed = CTooltipText.Compose(tooltip, still);
		}
		return _composed;
	}

	/// <summary>The line that stands for so many left out; nothing for none.</summary>
	private static string More(string words, int count) => count == 0 ? ""
		: OpenHOI3.Interface.Text.CTextTemplate.Fill(words, ("COUNT", count.ToString(System.Globalization.CultureInfo.InvariantCulture)));

	/// <summary>The console's <c>debug tooltips</c>: none at all where off.</summary>
	public bool Enabled { get; set; } = true;

	/// <summary>
	/// The tooltip of whatever is hovered in a declared window that says its tooltips stand aside - <c>tooltips = aside</c>
	/// (uilanguage.md, section 11.3) - where a province's stands: over the minimap's corner, at the screen's lower right, over
	/// the blurred map beside a country screen. With no minimap it stands beside the window, level with the hovered control.
	/// </summary>
	private CTooltip Aside(CTooltip tooltip)
	{
		if (tooltip.Text.Length == 0 || GetViewport().GuiGetHoveredControl() is not { } hovered)
		{
			return tooltip;
		}
		for (Node? node = hovered; node is not null; node = node.GetParent())
		{
			if (node is CGuiWindow { OwnSurface.TipsAside: true } declared)
			{
				return MapTooltipAnchor?.Invoke() is { } anchor
					? CTooltipPlacement.AtMinimap(tooltip, (int)anchor.X, (int)anchor.Y)
					: tooltip with { X = (int)declared.GetGlobalRect().End.X, Y = (int)hovered.GetGlobalRect().Position.Y, Below = true };
			}
		}
		return tooltip;
	}

	/// <summary>
	/// The tooltip of what is under the mouse, with its point: an element's, from its corner; else the map's, from the
	/// mouse. A part of a declared window with words of its own says them where it lies over what is hovered or that says
	/// nothing; and over whatever is said, or by itself, stands the whole of words drawn cut there (<see cref="CTooltipCut"/>).
	/// </summary>
	private CTooltip Ask(int screenHeight)
	{
		CTooltip tooltip = Said(screenHeight);
		if (!Enabled)
		{
			return tooltip;
		}
		if (_under.Part(GetViewport(), _mouse, tooltip.Text.Length > 0 || tooltip.Delayed.Length > 0) is { } part)
		{
			tooltip = At(new CTooltip { Text = part.Words, DelayedExtra = tooltip.DelayedExtra }, part.At, screenHeight);
		}
		if (_under.Cut(GetViewport(), _mouse) is not { } cut)
		{
			return tooltip;
		}
		var asked = (tooltip, cut.Words, cut.At, screenHeight);
		if (_cutAsked != asked)
		{
			_cutAsked = asked;
			bool alone = tooltip.Text.Length == 0 && tooltip.Delayed.Length == 0;
			tooltip = CTooltipCut.Over(tooltip, cut.Words);
			_cutSaid = alone ? At(tooltip with { X = 0, Y = 0, Below = true }, cut.At, screenHeight) : tooltip;
		}
		return _cutSaid;

		static CTooltip At(CTooltip said, Vector2 at, int screenHeight) => CTooltipPlacement.AtElement(said, (int)at.X, (int)at.Y, screenHeight);
	}

	/// <summary>What was put together last, and of what: nothing is made again while the pointer rests on the same words.</summary>
	private (CTooltip, string, Vector2, int) _cutAsked;
	private CTooltip _cutSaid = CTooltip.Empty;

	private CTooltip Said(int screenHeight)
	{
		if (!Enabled)
		{
			return CTooltip.Empty;
		}
		if (GetViewport().GuiGetHoveredControl() is { } hovered)
		{
			// A part of a declared window on a leaning plane: what is hovered there (uilanguage.md, section 15.3).
			hovered = hovered is Ui.CUiLeanPane ? Ui.CUiLeanPane.Under(GetViewport()) ?? hovered : hovered;
			// A part of a declared window's own, a key with words of the mod's (uilanguage.md, section 16) - before the window it
			// is drawn in, which is an element too and says nothing.
			if (hovered is Ui.IUiTips { Tip: { } tip })
			{
				return CTooltipPlacement.AtElement(new CTooltip { Text = tip.Text }, (int)tip.At.X, (int)tip.At.Y, screenHeight);
			}
			if (hovered is Ui.CUiVeil)
			{
				return CTooltip.Empty;                      // nothing stands on it, and its window is not looked through for what might
			}
			if (Element(hovered) is not { } element)
			{
				return CTooltip.Empty;
			}
			(CTooltip said, CGuiObject of, bool answered) = SaidOf(element);
			Vector2 corner = answered ? of.GetGlobalRect().Position : Ui.CUiLeanPane.Seen(of, Vector2.Zero);
			return CTooltipPlacement.AtElement(said, (int)corner.X, (int)corner.Y, screenHeight);
		}
		CTooltip province = MapTooltip?.Invoke(_mouse) ?? CTooltip.Empty;
		// It stands over the minimap's corner wherever the mouse is; with no minimap - the front end - over the mouse.
		Vector2 anchor = MapTooltipAnchor?.Invoke() ?? _mouse;
		return CTooltipPlacement.AtMinimap(province, (int)anchor.X, (int)anchor.Y);
	}

	/// <summary>How many commands the game has run, asked by a game's tooltips: another count, and what is said may be another. Null in the front end.</summary>
	public Func<long>? Ran { get; set; }

	/// <summary>How long words are kept with nothing touched and nothing run, in milliseconds: what else they may tell of - the time, another player - is no older.</summary>
	public const ulong Kept = 100;

	/// <summary>The keys pressed, the buttons and the wheel turned so far: any of them may be answered in other words.</summary>
	private int _touched;

	private (ulong Element, Vector2 Mouse, int Touched, long Ran) _saidFor;
	private ulong _saidUntil;
	private (CTooltip Words, CGuiObject Of, bool Answered)? _said;

	/// <summary>
	/// What is said of a hovered element, the element whose words they are - it, or one drawn over it - and whether a node over it
	/// answered. A pointer at rest is told what it was told as long as nothing is touched and no command has run (docs/performance.md, 49).
	/// </summary>
	private (CTooltip Words, CGuiObject Of, bool Answered) SaidOf(CGuiObject element)
	{
		var asked = (element.GetInstanceId(), _mouse, _touched, Ran?.Invoke() ?? 0);
		ulong now = Time.GetTicksMsec();
		if (_said is { } kept && asked == _saidFor && now < _saidUntil && IsInstanceValid(kept.Of))
		{
			return kept;
		}
		(_saidFor, _saidUntil) = (asked, now + Kept);
		_said = AskNow(element);
		return _said.Value;
	}

	private (CTooltip Words, CGuiObject Of, bool Answered) AskNow(CGuiObject element)
	{
		// A node above it may answer for it first.
		if (AnsweredFor(element) is { } answer)
		{
			return (WithDeclared(answer, element), element, true);
		}
		CTooltip tooltip;
		if (Above(element) is { } passive)
		{
			element = passive;
			tooltip = passive.PassiveTooltip!.Invoke();
		}
		else
		{
			tooltip = element.Tooltip?.Invoke() ?? CTooltip.Empty;
		}
		tooltip = WithDeclared(tooltip, element);
		if (element is CGuiButton button)
		{
			tooltip = CTooltipText.WithShortcut(tooltip, button.ShortcutText, _shortcutLabel);
		}
		return (tooltip, element, false);
	}

	/// <summary>What a node over an element answers for it.</summary>
	private static CTooltip? AnsweredFor(CGuiObject element)
	{
		for (Node? node = element; node is not null; node = node.GetParent())
		{
			if (node is ITooltipOwner owner && owner.Answer(element) is { } answer)
			{
				return answer;
			}
		}
		return null;
	}

	/// <summary>What is said of an element with what the mod's window declares on it.</summary>
	private static CTooltip WithDeclared(CTooltip tooltip, CGuiObject element) => element.Declared?.Invoke() is not { } declared ? tooltip
		: CTooltipText.WithDeclared(tooltip, declared.Words, element.IsOff ? declared.WhyOff : "");

	/// <summary>All an element would say with the pointer on it, its shortcut apart: for a script's <c>tips</c>.</summary>
	public string Words(CGuiObject element)
	{
		CTooltip tooltip = AnsweredFor(element) ?? Above(element)?.PassiveTooltip?.Invoke() ?? element.Tooltip?.Invoke() ?? element.PassiveTooltip?.Invoke()
			?? CTooltip.Empty;
		tooltip = WithDeclared(tooltip, element);
		return CTooltipText.Trim(tooltip.Text + "\n" + tooltip.Delayed);
	}

	/// <summary>What the box shows now: for a script's <c>tip</c>.</summary>
	public string Shown => _box is { Visible: true } box ? box.Words : "";

	/// <summary>
	/// The topmost element beside the hovered one, drawn over it, that lets the mouse through
	/// and still has something to say where the mouse is - a text box over a button.
	/// </summary>
	private CGuiObject? Above(CGuiObject hovered)
	{
		// Its own elements are drawn over it, and then those beside it that come after it.
		if (Topmost(hovered, 0) is { } inside)
		{
			return inside;
		}
		return hovered.GetParent() is { } parent ? Topmost(parent, hovered.GetIndex() + 1) : null;
	}

	/// <summary>
	/// Among a node's children from one on, at any depth - a list's rows are windows in a
	/// window - the topmost that answers passively where the mouse is: a later child before an
	/// earlier, and what is in a child before the child.
	/// </summary>
	private CGuiObject? Topmost(Node parent, int from)
	{
		for (int index = parent.GetChildCount() - 1; index >= from; index--)
		{
			if (parent.GetChild(index) is not Control { Visible: true } child)
			{
				continue;
			}
			if (Topmost(child, 0) is { } inside)
			{
				return inside;
			}
			if (child is CGuiObject { PassiveTooltip: not null } element && Contains(element, _mouse))
			{
				return element;
			}
		}
		return null;
	}

	/// <summary>
	/// Whether a point of the screen is on an element, turned as it is drawn: a turned bar's
	/// rectangle on the screen is not the box it was laid out in.
	/// </summary>
	private static bool Contains(Control element, Vector2 point)
	{
		Vector2 local = element.GetGlobalTransform().AffineInverse() * point;
		return new Rect2(Vector2.Zero, element.Size).HasPoint(local);
	}

	/// <summary>
	/// The element a control under the mouse belongs to: itself, or the nearest it is part
	/// of - a window's background is its window's.
	/// </summary>
	private static CGuiObject? Element(Control control)
	{
		for (Node? node = control; node is not null; node = node.GetParent())
		{
			if (node is CGuiObject element)
			{
				return element;
			}
		}
		return null;
	}
}
