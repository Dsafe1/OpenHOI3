using System;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Interface;
using OpenHOI3.Interface.Tooltips;

namespace OpenHOI3.Gui;

/// <summary>
/// The base of what is on screen. A <see cref="CGuiType"/> is what an interface file
/// said; one of these is an instance of it, placed.
/// </summary>
public partial class CGuiObject : Control
{
	/// <summary>
	/// The meta a declared window's bare element carries, and everything built in it (uilanguage.md, section 11.1): it is
	/// never seen - the window's surface draws its face - so it draws nothing. Drawing every text of a list's rows
	/// unseen held the frame a builder's table came up in by a tenth of a second.
	/// </summary>
	public static readonly StringName BareMeta = "openhoi_bare";

	/// <summary>Marks an element bare, and what it holds.</summary>
	public static void MarkBare(Node node)
	{
		if (node is CGuiObject element)
		{
			element.IsBare = true;
		}
		else
		{
			node.SetMeta(BareMeta, true);
		}
		// An icon's picture is a child it draws through: hidden, so that a screen tinting the icon - a party's colour swatch -
		// does not bring the picture back into sight over the window's own drawing.
		if (node is TextureRect picture)
		{
			picture.Visible = false;
		}
		foreach (Node child in node.GetChildren())
		{
			MarkBare(child);
		}
	}

	/// <summary>Its own picture and words drawn again: the theme taken now shows them (<c>draw = own</c>), the last did not.</summary>
	public static void UnmarkBare(Node node)
	{
		if (node is CGuiObject { IsBare: true } element)
		{
			element.IsBare = false;
			element.MakePicture();
		}
		else if (node.HasMeta(BareMeta))
		{
			node.RemoveMeta(BareMeta);
			if (node is TextureRect picture)
			{
				picture.Visible = true;
			}
		}
		foreach (Node child in node.GetChildren())
		{
			UnmarkBare(child);
		}
	}

	public CGuiType GuiType { get; private set; } = null!;

	/// <summary>
	/// The surface of a declared window that lays this element out and draws its face (<c>docs/mechanics/uilanguage.md</c>,
	/// sections 13.1 and 19.1), told whenever what the element shows or how it stands changes - pushed, never asked; null
	/// for an element of a window built from its <c>.gui</c> declaration, which tells nothing.
	/// </summary>
	public Ui.CUiSurface? Surface { get; set; }

	/// <summary>
	/// Whether its screen shows it. In a declared window a theme or a density may leave the element out, which hides it too: what the screen
	/// wished meanwhile is told all the same, or an element it put away would come back with the next look that has it - the arrow of a unit
	/// on its way, over one that stands.
	/// </summary>
	public new bool Visible
	{
		get => base.Visible;
		set
		{
			if (!value && !base.Visible)
			{
				Surface?.HiddenByScreen(this);
			}
			base.Visible = value;
		}
	}

	/// <summary><see cref="Visible"/> of an element known only as a control.</summary>
	public static void Show(Control element, bool shown)
	{
		if (element is CGuiObject own)
		{
			own.Visible = shown;
			return;
		}
		element.Visible = shown;
	}

	/// <summary>Whether the window's declaration draws its face, and none of its own picture shows (<see cref="MarkBare"/>).</summary>
	public bool IsBare { get; private set; }

	/// <summary>
	/// Told before it is made (<c>uilanguage.md</c>, section 11.1): the declaration draws its face, so the picture and the words of its
	/// own - nodes of their own, a button's with a material - are not made, but where another look wants them
	/// (<see cref="MakePicture"/>). They were a third of the nodes of BlackICE's screens, none of them ever seen
	/// (<c>docs/performance.md</c>, section 58).
	/// </summary>
	internal bool Faced { get; set; }

	/// <summary>What <see cref="Faced"/> left out made now, as it stands: a look draws the element by its own picture.</summary>
	internal virtual void MakePicture() => Faced = false;

	/// <summary>
	/// Puts the element where its screen wants it in its window - a marker beside the column it speaks of. In a declared window
	/// its declaration says where it stands, and this does nothing (<c>docs/mechanics/uilanguage.md</c>, section 11.1).
	/// </summary>
	public void PutAt(Vector2 position)
	{
		if (Surface is null)
		{
			Position = position;
		}
	}

	/// <summary>As <see cref="PutAt"/>, a place on the screen: a list brought up beside the row it is of.</summary>
	public void PutAtGlobal(Vector2 position)
	{
		if (Surface is null && this is not CGuiWindow { OwnSurface: not null })
		{
			GlobalPosition = position;
		}
	}

	/// <summary>
	/// Brightened by its screen under the pointer, as a button is, to say it may be pressed. In a declared window its style's
	/// <c>hover</c> says so, and this does nothing.
	/// </summary>
	public void Brighten(Color light)
	{
		if (Surface is null)
		{
			Modulate = light;
		}
	}

	/// <summary>
	/// Where a button or an icon of a declared window takes the pointer, in its own coordinates: the shape its surface draws and hits
	/// it by (<c>docs/mechanics/uilanguage.md</c>, section 16), a cut corner too. Null for every other element.
	/// </summary>
	public Func<Vector2, bool>? HitShape { get; set; }

	/// <summary>Tells the element's surface that it changed, where it has one: a comparison or two at most there.</summary>
	protected internal void TellSurface()
	{
		Surface?.ElementChanged(this);
	}

	private bool _urgent;

	/// <summary>
	/// Whether the element needs the player - a diplomatic offer about to lapse: the state <c>urgent</c> of a declared window's
	/// style (<c>docs/mechanics/uilanguage.md</c>, section 9.3). Its screen says so; nothing of the original's look changes with it.
	/// </summary>
	public bool Urgent
	{
		get => _urgent;
		set
		{
			if (_urgent != value)
			{
				_urgent = value;
				TellSurface();
			}
		}
	}

	private Func<CTooltip>? _tooltip;

	/// <summary>
	/// What the element says in a tooltip, asked each frame while the mouse is over it. Null
	/// where nothing answers for it, which is an empty tooltip - as in the original, where an
	/// element's screen answers for it or nothing does. Setting one makes an element that let
	/// the mouse through take it, so that it can be under the mouse.
	/// </summary>
	public Func<CTooltip>? Tooltip
	{
		get => _tooltip;
		set
		{
			_tooltip = value;
			if (value is not null && MouseFilter == MouseFilterEnum.Ignore)
			{
				MouseFilter = MouseFilterEnum.Pass;
			}
		}
	}

	/// <summary>
	/// What an element that lets the mouse through says in a tooltip: it keeps letting the
	/// mouse through, so what lies under it keeps its clicks, and the tooltip layer asks it
	/// before the element under it wherever the mouse is over it. In the original the topmost
	/// element under the mouse answers whatever it is; a text box over a button is the case.
	/// </summary>
	public Func<CTooltip>? PassiveTooltip { get; set; }

	private Func<(string Words, string WhyOff)>? _declared;

	/// <summary>
	/// What a mod's declared window says on the element (<c>docs/mechanics/uilanguage.md</c>, section 10.3): the words for where
	/// its screen says nothing, and those under whatever is said of it while it is off. Setting it makes an element that let the
	/// mouse through take it, as setting its tooltip does.
	/// </summary>
	public Func<(string Words, string WhyOff)>? Declared
	{
		get => _declared;
		set
		{
			_declared = value;
			if (value is not null && MouseFilter == MouseFilterEnum.Ignore)
			{
				MouseFilter = MouseFilterEnum.Pass;
			}
		}
	}

	/// <summary>Whether it is off: greyed, or a button that cannot be pressed.</summary>
	public bool IsOff => IsGreyed || this is CGuiButton { Disabled: true } or CGuiScrollbar { Locked: true };

	private EGreying _greying;

	/// <summary>
	/// Greys the element and everything in it, or enables them, where the original sets on an element whether it takes
	/// the mouse and hands that down to all it holds - a screen run by the AI stopped whole and then its arrows let take
	/// it again. The original's looks as before; this greys as well, by choice
	/// (<c>docs/mechanics/interface.md</c>, section 7; <c>docs/compatibility.md</c>, entry 19). The nearest element up the
	/// tree that says either decides, so a row added to a greyed list later is greyed too. A button greyed draws so and
	/// cannot be pressed; a scrollbar draws grey and cannot be moved.
	/// </summary>
	public EGreying Greying
	{
		get => _greying;
		set
		{
			if (_greying == value)
			{
				return;
			}
			_greying = value;
			RefreshGreying(this);
		}
	}

	/// <summary>Whether the element is greyed by itself or by what holds it.</summary>
	public bool IsGreyed
	{
		get
		{
			for (Node? node = this; node is not null; node = node.GetParent())
			{
				if (node is CGuiObject { _greying: not EGreying.Inherit } decides)
				{
					return decides._greying == EGreying.Greyed;
				}
			}
			return false;
		}
	}

	/// <summary>Drawn again for a change of greying: what an element that looks greyed does about it.</summary>
	internal virtual void ShowGreying()
	{
	}

	/// <summary>Every element in a part of the tree drawn again for a change of greying above it.</summary>
	private static void RefreshGreying(Node node)
	{
		if (node is CGuiObject element)
		{
			element.ShowGreying();
			element.TellSurface();
		}
		foreach (Node child in node.GetChildren())
		{
			RefreshGreying(child);
		}
	}

	/// <summary>The size its file, or the picture a screen gave it, makes it: what a declared window fits to the box it gives it.</summary>
	public Vector2 NaturalSize { get; private set; }

	/// <summary>
	/// Puts the control where its type says: its upper left corner at the type's
	/// position, measured from the point of the parent its orientation names. The point
	/// is an anchor and not a fixed place, so the element stays with that corner or
	/// centre when the screen is a different shape.
	/// </summary>
	protected void Place(CGuiType type, Vector2 size)
	{
		GuiType = type;
		if (Surface is not null)
		{
			// Laid out by a declared window (uilanguage.md, section 11.1): a picture given it later changes the size it has of
			// its own, never where it stands.
			if (NaturalSize != size)
			{
				NaturalSize = size;
				TellSurface();
			}
			return;
		}
		NaturalSize = size;
		Name = type.Name.Length == 0 ? type.Keyword : type.Name;

		(float x, float y) = CGuiLayout.Anchor(type.Orientation);
		AnchorLeft = x;
		AnchorRight = x;
		AnchorTop = y;
		AnchorBottom = y;

		OffsetLeft = type.Position.X;
		OffsetTop = type.Position.Y;
		OffsetRight = type.Position.X + size.X;
		OffsetBottom = type.Position.Y + size.Y;

		if (type.KeepsSize && !_followsScale)
		{
			// By the tree's own signals, which no subclass's _EnterTree stands in the way of.
			_followsScale = true;
			TreeEntered += FollowUiScale;
			TreeExiting += UnfollowUiScale;
		}
	}

	private bool _followsScale;
	private Vector2 _ownScale = Vector2.One;

	/// <summary>
	/// What an element that keeps its size (<see cref="CGuiType.KeepsSize"/>) is multiplied by to undo the interface's
	/// scale: one over it. One for every other element, and outside the tree.
	/// </summary>
	public float ScaleUndone => GuiType is { KeepsSize: true } && IsInsideTree() ? 1f / Mathf.Max(GetTree().Root.ContentScaleFactor, 0.01f) : 1f;

	/// <summary>
	/// The scale a screen gives the element itself, as the menu's picture is made to cover the screen. Set through
	/// here and not <c>Scale</c>, so that an element that keeps its size keeps it under the screen's own scale too.
	/// </summary>
	public Vector2 OwnScale
	{
		get => _ownScale;
		set
		{
			_ownScale = value;
			ShowUiScale();
		}
	}

	private void FollowUiScale()
	{
		GetTree().Root.SizeChanged += ShowUiScale;
		ShowUiScale();
	}

	private void UnfollowUiScale()
	{
		GetTree().Root.SizeChanged -= ShowUiScale;
	}

	/// <summary>
	/// An element that keeps its size, put where and as large as it stands with the interface's scale at 1: the canvas
	/// is one over the scale as large, so its place from its anchor and its size are multiplied by the same - its
	/// offsets moved, and the node itself scaled about its corner, so that what is in it goes with it.
	/// </summary>
	private void ShowUiScale()
	{
		if (this is CGuiWindow { OwnSurface: not null })
		{
			// A declared window stands where its declaration has it, whatever its file's own is listed for: put back here, one that
			// is as large as the screen lost its place with every change of the canvas (uilanguage.md, section 11.2).
			Scale = _ownScale;
			return;
		}
		float undone = ScaleUndone;
		Scale = _ownScale * undone;
		if (GuiType is not { KeepsSize: true } type)
		{
			return;
		}
		if (!Mathf.IsEqualApprox(AnchorLeft, AnchorRight) || !Mathf.IsEqualApprox(AnchorTop, AnchorBottom))
		{
			// A window that is the screen, whatever size its file gave it: the screen as it is at a scale of 1.
			AnchorRight = 1f / undone;
			AnchorBottom = 1f / undone;
			return;
		}
		Vector2 size = Size;
		OffsetLeft = type.Position.X * undone;
		OffsetTop = type.Position.Y * undone;
		OffsetRight = OffsetLeft + size.X;
		OffsetBottom = OffsetTop + size.Y;
	}

	/// <summary>The size of one frame of a sprite's texture.</summary>
	protected static Vector2 FrameSize(Texture2D texture, int frameCount)
	{
		return new Vector2(texture.GetWidth() / (float)Mathf.Max(frameCount, 1), texture.GetHeight());
	}

	/// <summary>One frame of a sprite sheet, counted from one, as a texture of its own.</summary>
	protected static Texture2D Frame(Texture2D texture, int frame, int frameCount)
	{
		if (frameCount <= 1)
		{
			return texture;
		}
		(float start, float width) = CGuiLayout.FrameRegion(frame, frameCount);
		return new AtlasTexture
		{
			Atlas = texture,
			Region = new Rect2(start * texture.GetWidth(), 0f, width * texture.GetWidth(), texture.GetHeight()),
		};
	}
}
