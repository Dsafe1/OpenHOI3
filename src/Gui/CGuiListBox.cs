using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Gfx;
using OpenHOI3.Interface;
using OpenHOI3.Sim;

namespace OpenHOI3.Gui;

/// <summary>
/// A <c>listboxType</c>, laid out the way the original lays out all but two of its
/// lists: in rows. The box shows as many lines as go whole into its height, one
/// straight under the other with nothing between them, and a line that does not fit is
/// not drawn at all - nothing is cut off. When there are more lines than rows the
/// scrollbar the box names appears, and it and the wheel move the list a line at a
/// time. The box's <c>spacing</c> has no part in it. Nor is anything cut across: a line
/// wider than the box is drawn whole past its edge, as nothing in the original clips one
/// object to another - so the box leaves Godot's <c>ClipContents</c> off.
///
/// See <c>docs/mechanics/interface.md</c>, section 2, and
/// <c>reversing/findings/FINDINGS-listbox.md</c>.
/// </summary>
public partial class CGuiListBox : CGuiObject, Ui.IUiScrolled
{
	private readonly List<Control> _entries = new();
	private Control _content = null!;
	private CGuiScrollbar? _scrollbar;
	private CGuiListBoxType _type = null!;
	private int _rows;
	private int _first;
	private bool _byHeights;

	/// <summary>Whether its screen asked that, and not a declaration (<see cref="ScrollFrom"/>).</summary>
	private bool _heightsAsked;

	public void Initialise(CGuiListBoxType type, CGuiContext context)
	{
		_type = type;
		Place(type, new Vector2(type.Size.X, type.Size.Y));
		// The box takes no click itself, and neither does what holds its entries: only
		// the entries do. A box is often far larger than what is in it and lies over
		// other things - the builders' `stats_pos` is one line in a box 620 high that
		// covers the buttons that order and close - and those have to stay reachable.
		MouseFilter = MouseFilterEnum.Ignore;

		CSpriteType? background = context.Sprites.Find(type.Background);
		if (background is not null && context.Textures.Load(background) is { } texture)
		{
			Control behind = background.IsTiled && background.Border != Vector2.Zero
				? new NinePatchRect
				{
					Name = "Background",
					Texture = texture,
					PatchMarginLeft = (int)background.Border.X,
					PatchMarginRight = (int)background.Border.X,
					PatchMarginTop = (int)background.Border.Y,
					PatchMarginBottom = (int)background.Border.Y,
					AxisStretchHorizontal = NinePatchRect.AxisStretchMode.Tile,
					AxisStretchVertical = NinePatchRect.AxisStretchMode.Tile,
					MouseFilter = MouseFilterEnum.Ignore,
				}
				: new TextureRect
				{
					Name = "Background",
					Texture = texture,
					ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
					StretchMode = background.IsTiled ? TextureRect.StretchModeEnum.Tile : TextureRect.StretchModeEnum.Scale,
					MouseFilter = MouseFilterEnum.Ignore,
				};
			behind.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
			AddChild(behind);
		}

		// Nothing cuts the entries off: one that is not among the rows is hidden whole,
		// and one that is may be as wide as it likes. The files give lists 533 wide lines
		// whose columns run to 850 and beyond.
		_content = new Control { Name = "Entries", MouseFilter = MouseFilterEnum.Ignore };
		AddChild(_content);

		_context = context;
		MakeScrollbar(type.Size.Y);
	}

	/// <summary>
	/// Ours, for a declared window (uilanguage.md, section 10.3): whether the ground its file gives the list is drawn, which a
	/// declaration that says <c>draw = face</c> leaves to its own style.
	/// </summary>
	public void ShowGround(bool shown)
	{
		if (GetNodeOrNull<Control>("Background") is { } ground)
		{
			ground.Visible = shown;
		}
	}

	private CGuiContext? _context;

	private void MakeScrollbar(float length)
	{
		if (_noBar || _context?.Types.FindScrollbar(_type.Scrollbar) is not { } scrollbarType)
		{
			return;
		}
		_scrollbar = new CGuiScrollbar();
		_scrollbar.Initialise(scrollbarType, _context, length);
		// At the box's top right, moved by the file's `offset`, as the original places it (interface.md, section 2).
		_scrollbar.Position = new Vector2(Size.X + _type.Offset.X, _type.Offset.Y);
		_scrollbar.Visible = false;
		// Never greyed by what holds the list: the original's list hands whether to take the mouse to its rows alone, so
		// its bar - and the wheel - still move it where a screen's automation stops the rest (interface.md, section 2).
		_scrollbar.Greying = EGreying.Enabled;
		// A bar that runs up and down has its greatest value at the top, so the top
		// of the list is the bar's whole and the bottom its nothing.
		_scrollbar.Moved += value =>
		{
			if (_byHeights)
			{
				LayOutByHeights();
				return;
			}
			if (Glides)
			{
				// A press of the bar's ends eases there as the wheel does; a drag of its thumb follows the pointer.
				_aim = Math.Clamp((1f - value.Raw / (float)CFixedPoint.Scale) * GlideMost, 0f, GlideMost);
				if (_scrollbar is { Held: true })
				{
					_offset = _aim;
					Glide();
				}
				SetProcess(true);
				return;
			}
			ShowFrom(Mathf.RoundToInt((1f - value.Raw / (float)CFixedPoint.Scale) * Unseen));
		};
		AddChild(_scrollbar);
	}

	/// <summary>
	/// The height its screen wants of it, where a declared window lays it out: what it is as high as where the declaration gives
	/// it none (<c>docs/mechanics/uilanguage.md</c>, section 16); null where its screen has asked none.
	/// </summary>
	public float? WantedHeight { get; private set; }

	/// <summary>As high as its screen has it be: told to the declared window that lays it out, where one does, and else at once.</summary>
	public void SetHeight(float height)
	{
		if (!_asHigh)
		{
			Want(height);                                   // as high as its rows, whatever its screen would have it
		}
	}

	private void Want(float height)
	{
		if (Surface is null)
		{
			Heighten(height);
			return;
		}
		if (WantedHeight is not { } known || !Mathf.IsEqualApprox(known, height))
		{
			WantedHeight = height;
			TellSurface();
		}
	}

	private bool _asHigh;

	/// <summary>
	/// Ours, for a declared window (uilanguage.md, section 16, <c>scroll = none</c>): the box as high as all its rows, none of
	/// them out of view and the wheel not its own - what it stands in scrolls it with whatever else stands there.
	/// </summary>
	public bool AsHighAsItsRows
	{
		get => _asHigh;
		set
		{
			_asHigh = value;
			if (!value)
			{
				_outer?._inner.Remove(this);
				_outer = null;
				_span = null;
			}
			if (IsInsideTree())
			{
				FindOuter();
			}
			AskRoom();
		}
	}

	private void AskRoom()
	{
		if (_asHigh)
		{
			Want(RowsLength + 2f * Border);
		}
	}

	/// <summary>
	/// The box made this high, rows of the first entry's height counted again into it and its bar made as long: a list
	/// the code sizes to what is in it, as the outliner's (<c>docs/mechanics/outliner.md</c>, section 1).
	/// </summary>
	private void Heighten(float height)
	{
		if (Mathf.IsEqualApprox(Size.Y, height))
		{
			return;
		}
		Size = new Vector2(Size.X, height);
		float pitch = Pitch;
		_rows = pitch > 0f ? CGuiLayout.ListRows((int)(height + Gap), pitch) : 0;
		if (_scrollbar is not null)
		{
			RemoveChild(_scrollbar);
			_scrollbar.QueueFree();
			_scrollbar = null;
			MakeScrollbar(height);
		}
		Settle();
	}

	/// <summary>The first row in view.</summary>
	public int First => _first;

	/// <summary>
	/// Ours, for a declared window (uilanguage.md, section 16, <c>scroll = glide</c>): the list scrolled
	/// by the pixel, not the row - the wheel sends it a distance and it eases there, the bar's thumb drags it, and the rows
	/// in view are drawn wherever that puts them, cut at the box's top and foot, never at its sides. Never set for the
	/// original's windows. Another look may have the same list as high as its rows, or by the row: it is at its top again then, nothing
	/// of it cut.
	/// </summary>
	public bool Glides
	{
		get => _glides;
		set
		{
			if (_glides && !value)
			{
				_aim = _offset = 0f;
				if (_glideClip is { } clip)
				{
					clip.RemoveChild(_content);
					AddChild(_content);
					MoveChild(_content, clip.GetIndex());
					_content.Position = Vector2.Zero;
					clip.QueueFree();
					_glideClip = null;
				}
			}
			_glides = value;
		}
	}

	private bool _glides;

	private bool _noBar;

	/// <summary>The bar its file names again, where a look before had let it go (<see cref="DropBar"/>) and this one draws none of its own.</summary>
	public void TakeBar()
	{
		if (_noBar)
		{
			_noBar = false;
			MakeScrollbar(Size.Y);
		}
	}

	/// <summary>
	/// Ours, for a declared window (uilanguage.md, section 16): the list without the scrollbar its file names, its surface
	/// drawing a rail of its own from <see cref="ScrollShare"/> and <see cref="ViewShare"/> and moving the list by
	/// <see cref="GlideTo"/>.
	/// </summary>
	public void DropBar()
	{
		_noBar = true;
		_scrollbar?.QueueFree();
		_scrollbar = null;
	}

	/// <summary>The gliding list drawn somewhere else, or as long as it was not: what a rail beside it follows.</summary>
	public event Action? Glided;

	/// <summary>A gliding list sent to a share of how far it goes: eased there, or at once as a dragged thumb puts it.</summary>
	public void GlideTo(float share, bool eased)
	{
		if (InPart)
		{
			ScrollToOffset(Math.Clamp(share, 0f, 1f) * PartMost, eased);
			return;
		}
		_kept = -1;
		_aim = Math.Clamp(share, 0f, 1f) * GlideMost;
		if (!eased)
		{
			_offset = _aim;
			Glide();
			return;
		}
		SetProcess(true);
	}

	/// <summary>A gliding list sent a notch of the wheel up or down.</summary>
	public void GlideNotches(int notches)
	{
		if (InPart)
		{
			ScrollToOffset(_scrollTarget + notches * ScrollNotch, eased: true);
			return;
		}
		_aim = Math.Clamp(_aim + notches * GlideNotch, 0f, GlideMost);
		SetProcess(true);
	}

	/// <summary>
	/// How far in from the box its rows begin: the border its file gives it, or what a declared window says in its place
	/// (<see cref="Space"/>).
	/// </summary>
	public float Border => _border ?? _type.BorderSize.X;

	private float? _border;

	/// <summary>The room a declared window leaves between one row and the next; none in the original's lists, whose rows touch.</summary>
	public float Gap { get; private set; }

	/// <summary>
	/// Ours, for a declared window (uilanguage.md, section 10.3): the room between its rows, and how far in from the box they
	/// begin - null for the border of its file.
	/// </summary>
	public void Space(float gap, float? border)
	{
		if (Mathf.IsEqualApprox(gap, Gap) && border == _border)
		{
			return;
		}
		Gap = gap;
		_border = border;
		if (Pitch > 0f)
		{
			_rows = CGuiLayout.ListRows((int)(Size.Y + Gap), Pitch);
		}
		Settle();
	}

	/// <summary>
	/// Ours, for a declared window (uilanguage.md, section 10.3, <c>across</c>): how many of a gliding list's rows stand side by
	/// side, the next under them, <see cref="Gap"/> between them both ways. One in every other list.
	/// </summary>
	public int Across
	{
		get => _across;
		set
		{
			if (_across != value)
			{
				_across = value;
				Settle();
			}
		}
	}

	private int _across = 1;

	/// <summary>How many lines of rows there are.</summary>
	private int Lines => (_entries.Count + _across - 1) / _across;

	/// <summary>All its rows one under another, the room between them with them, each as high as the first.</summary>
	private float RowsLength => _entries.Count > 0 ? Lines * Pitch - Gap : 0f;

	private float? _rowWidth;

	/// <summary>
	/// The width a declared window gives the list's rows (uilanguage.md, section 11.2): each declared row laid out in it, as
	/// it is added and as the width changes. Null for the original's lists, whose rows are as wide as their files say.
	/// </summary>
	public float? RowWidth
	{
		get => _rowWidth;
		set
		{
			if (_rowWidth == value)
			{
				return;
			}
			_rowWidth = value;
			// Laid out once at the end: a row that comes out another height would have it laid out, and others made, on the way.
			Fill(WidenAll);
		}
	}

	/// <summary>
	/// Ours, for a declared window (uilanguage.md, section 10.3): its rows share its height between these two figures, as many as there
	/// are (<see cref="CGuiLayout.RowShare"/>); null for rows as high as they are of their own.
	/// </summary>
	public (float Least, float Most)? Share { get; set; }

	/// <summary>
	/// The rows' share worked out again, as rows came or went, the box changed or one needs another height; every row told where it is another. Those side
	/// by side are all as high as the one of them that needs the most: no hole beside a law that does much.
	/// </summary>
	private void ShareOut()
	{
		float shared = Share is { } between && _entries.Count > 0
			? CGuiLayout.RowShare(Size.Y - 2f * Border, _entries.Count, _across, Gap, between.Least, between.Most) : 0f;
		if (shared == 0f && !_shares)
		{
			return;
		}
		_shares = shared > 0f;
		_filling = true;                                    // laid out once done, by whoever asked
		for (int first = 0; first < _entries.Count; first += _across)
		{
			int end = Math.Min(first + _across, _entries.Count);
			for (int pass = 0; pass < 2; pass++)            // what a row needs is known once it has been laid out with a share
			{
				double line = shared;
				for (int index = first; _shares && index < end; index++)
				{
					line = Math.Max(line, (_entries[index] as CGuiWindow)?.OwnSurface?.Needed ?? 0);
				}
				for (int index = first; index < end; index++)
				{
					(_entries[index] as CGuiWindow)?.OwnSurface?.GiveLeast(line);
				}
			}
		}
		_filling = false;
	}

	/// <summary>Whether the rows have been given a share, which a look without one takes back.</summary>
	private bool _shares;

	private void Widen(Control entry)
	{
		if (_rowWidth is { } width && entry is CGuiWindow { OwnSurface: { } surface })
		{
			surface.Give(Stays(entry) ? width + StayWider : width);
		}
	}

	/// <summary>Whether a strip at its right is kept free of its rows for a rail, as a declared window laid it out: it holds more than it shows.</summary>
	public bool ScrollsBesideRail { get; set; }

	/// <summary>How much wider than the rest the entries that stay are: over the strip kept free for a rail beside the others alone.</summary>
	public float StayWider { get; set; }

	/// <summary>Whether an entry is one of those over the part that scrolls (<see cref="ScrollFrom"/>), itself in the list or about to be its last.</summary>
	private bool Stays(Control entry)
	{
		if (!InPart || string.IsNullOrEmpty(_scrollFrom))
		{
			return false;
		}
		foreach (Control before in _entries)
		{
			if (BeginsPart(before))
			{
				return false;
			}
			if (before == entry)
			{
				return true;
			}
		}
		return !BeginsPart(entry);
	}

	private bool BeginsPart(Control entry) => entry is CGuiObject { GuiType: { } type } && string.Equals(type.Name, _scrollFrom, StringComparison.OrdinalIgnoreCase);

	/// <summary>How far down the list is drawn, in the box's units (Glides).</summary>
	private float _offset;

	/// <summary>Where the wheel or the bar sent it; <see cref="_offset"/> eases to it (Glides).</summary>
	private float _aim;

	/// <summary>How far a notch of the wheel sends a gliding list.</summary>
	private const float GlideNotch = 72f;

	/// <summary>From the head of one row to the head of the next.</summary>
	private float Pitch => _entries.Count > 0 && _entries[0].Size.Y > 0f ? _entries[0].Size.Y + Gap : 0f;

	/// <summary>How far a gliding list can go down: what it holds less what the box shows.</summary>
	private float GlideMost => Math.Max(0f, RowsLength + 2f * Border - Size.Y);

	/// <summary>What cuts the rows of a gliding list at the box's top and foot: as tall as the box and far wider.</summary>
	private Control? _glideClip;

	/// <summary>How far the cut reaches past each side of the box: rows run wider than their box.</summary>
	private const float GlideReach = 4000f;

	/// <summary>How far down the list is scrolled, nought at its top and one at its foot; nought where it all shows.</summary>
	public float ScrollShare => InPart ? (PartMost > 0f ? Math.Clamp(ScrolledOffset / PartMost, 0f, 1f) : 0f) : Glides && !_byHeights ? (GlideMost > 0f ? Math.Clamp(_offset / GlideMost, 0f, 1f) : 0f)
		: Unseen > 0 ? _first / (float)Unseen : 0f;

	/// <summary>The share of the entries in view, one where they all show.</summary>
	public float ViewShare => InPart ? (ScrolledLength > 0f ? Math.Min(1f, ScrolledRoom / ScrolledLength) : 1f) : _byHeights || _entries.Count == 0 ? 1f
		: Glides ? Math.Min(1f, Size.Y / (RowsLength + 2f * Border))
		: Math.Min(1f, _rows / (float)_entries.Count);

	/// <summary>Whether there are more entries than rows, so the list scrolls.</summary>
	public bool Scrolls => InPart ? PartMost > Sliver : Glides && !_byHeights ? GlideMost > Sliver : Unseen > 0;

	/// <summary>
	/// How much may be out of the view and the whole of it still show: half a unit, or a pixel of the screen where that is more, by
	/// which a declared list's height is rounded in a small window.
	/// </summary>
	private float Sliver => IsInsideTree() && GetViewport().GetFinalTransform().Scale.X is > 0f and < 1f and var scale ? 1.01f / scale : 0.5f;

	/// <summary>Whether only a part of the list scrolls, under entries that stay (<see cref="ScrollFrom"/>).</summary>
	private bool InPart => _scrollFrom is not null && _scrolled is not null;

	private float PartMost => Math.Max(ScrolledLength - ScrolledRoom, 0f);

	/// <summary>Where its rail stands down the box, and how long it is: beside the part that scrolls, or all of it.</summary>
	public float RailStart => InPart ? ScrolledTop : 0f;

	public float? RailLength => InPart ? ScrolledRoom : null;

	/// <summary>
	/// Ours, for a declared window: the box made this wide and this high, its rows counted again
	/// into the height and its bar laid at its new right edge.
	/// </summary>
	public void Resize(Vector2 size)
	{
		Size = new Vector2(size.X, Size.Y);
		if (!Mathf.IsEqualApprox(Size.Y, size.Y))
		{
			Heighten(size.Y);
		}
		else if (_scrollbar is not null)
		{
			_scrollbar.Position = new Vector2(Size.X + _type.Offset.X, _type.Offset.Y);
		}
	}

	/// <summary>
	/// Ours: an entry brought to the top of the view, as far as the list goes, gliding where the list does; nothing where all of
	/// it is in view already, or on its way there.
	/// </summary>
	public void Reach(Control entry)
	{
		int row = _entries.IndexOf(entry);
		if (row < 0 || !Scrolls)
		{
			return;
		}
		if (InPart)
		{
			if (entry.GetParent() != _content && (entry.Position.Y < _scrollTarget || entry.Position.Y + entry.Size.Y > _scrollTarget + ScrolledRoom))
			{
				ScrollToOffset(entry.Position.Y, eased: true);
			}
			return;
		}
		if (Glides && !_byHeights)
		{
			float top = row / _across * Pitch;
			if (top < _aim || top + entry.Size.Y > _aim + Size.Y - 2f * Border)
			{
				_kept = -1;
				_aim = Math.Clamp(top, 0f, GlideMost);
				SetProcess(true);
			}
			return;
		}
		if (row < _first || row >= _first + _rows)
		{
			ScrollTo(row);
		}
	}

	/// <summary>Brings a row to the top of the view, as far as the list goes.</summary>
	public void ScrollTo(int first)
	{
		if (_scrollFrom is not null)
		{
			ScrollToOffset(first * Pitch, false);
			return;
		}
		_kept = -1;
		if (Glides && !_byHeights)
		{
			if (first == _first && _entries.Count > 0)
			{
				return;                                     // it is there already, part way down that row or on its way
			}
			_aim = _offset = Math.Clamp(first / _across * Pitch, 0f, GlideMost);
			Glide();
			return;
		}
		ShowFrom(first);
	}

	/// <summary>
	/// The first row a list of a declared window's shows any of, and how far past its head the list is scrolled: what it is brought
	/// back to in another width, or with other rows beside one another (<see cref="StandAt"/>).
	/// </summary>
	public (int Row, float Past) Standing
	{
		get
		{
			if (!InPart)
			{
				return Glides && Pitch > 0f ? (_first, Math.Max(0f, _aim - _first / _across * Pitch)) : (_first, 0f);
			}
			for (int index = 0; index < _entries.Count; index++)
			{
				Control entry = _entries[index];
				if (entry.GetParent() != _content && entry.Position.Y + entry.Size.Y > _scrollTarget)
				{
					return (index, Math.Max(0f, _scrollTarget - entry.Position.Y));
				}
			}
			return (0, 0f);
		}
	}

	/// <summary>The list at once at a row, so far past its head, as far as it goes.</summary>
	public void StandAt(int row, float past)
	{
		if (InPart)
		{
			if (row < _entries.Count)
			{
				ScrollToOffset(_entries[row].Position.Y + past, eased: false);
			}
			return;
		}
		if (!Glides || _byHeights)
		{
			ShowFrom(row);
			return;
		}
		_kept = -1;
		_aim = _offset = Math.Clamp(row / _across * Pitch + past, 0f, GlideMost);
		Glide();
	}

	/// <summary>
	/// The row that was first in view when the list was emptied by <see cref="ClearKeepingPlace"/> or
	/// <see cref="Detach"/>, until the frame is over: such a list, filled anew, comes back where it was scrolled to and
	/// not at its top. -1 for none. See <c>docs/mechanics/interface.md</c>, section 2.
	/// </summary>
	private int _kept = -1;

	/// <summary>
	/// The same for a list scrolled by its rows' own heights (<see cref="ScrollFrom"/>): the offset it was sent to as it was
	/// emptied, held until its new rows have had <see cref="FramesKept"/> frames to come out as high as they are. -1 for none.
	/// </summary>
	private float _keptOffset = -1f;
	private ulong _keptUntil;

	/// <summary>The frame a list is filled in, and the one its rows are laid out in.</summary>
	private const int FramesKept = 2;

	private void Keep()
	{
		if (InPart && _keptOffset < 0f && _entries.Count > 0)
		{
			_keptOffset = _scrollTarget;
			_keptUntil = Engine.GetProcessFrames() + FramesKept;
			SetProcess(true);
		}
		if (_kept < 0 && _entries.Count > 0 && !_byHeights)
		{
			_kept = _first;
			SetProcess(true);
		}
	}

	/// <summary>The frame after a list was emptied: whatever it was filled with since is what it holds, and nothing is kept.</summary>
	public override void _Process(double delta)
	{
		_kept = -1;
		if (_keptOffset >= 0f)
		{
			if (Engine.GetProcessFrames() < _keptUntil)
			{
				return;
			}
			_keptOffset = -1f;
		}
		if (Glides && !_byHeights)
		{
			// A list made again within the frame is held where it was until it is full; it is kept in its length now.
			_aim = Math.Clamp(_aim, 0f, GlideMost);
			_offset = Math.Abs(_aim - _offset) < 0.5f || !CInterfaceMotion.Animations ? _aim : _offset + (_aim - _offset) * Math.Min(1f, (float)CInterfaceMotion.Step(delta) * 14f);
			Glide();
			if (_offset != _aim || _owes)
			{
				return;
			}
		}
		// The part scrolled eases to where the wheel sent it (ScrollFrom).
		if (_scrolledEntries is not null && !Mathf.IsEqualApprox(ScrolledOffset, _scrollTarget))
		{
			float step = (_scrollTarget - ScrolledOffset) * Math.Min(1f, (float)CInterfaceMotion.Step(delta) * 14f);
			ScrolledOffset = Math.Abs(_scrollTarget - ScrolledOffset) < 0.5f || !CInterfaceMotion.Animations ? _scrollTarget : ScrolledOffset + step;
			_scrolledEntries.Position = new Vector2(0f, -ScrolledOffset);
			CullScrolled();
			Glided?.Invoke();
			return;
		}
		SetProcess(false);
	}

	/// <summary>The window of the first entry that scrolls, where the list scrolls in part (<see cref="ScrollFrom"/>).</summary>
	private string? _scrollFrom;

	/// <summary>The part scrolled: cut to the room under the entries above it, and what it holds, moved by the offset.</summary>
	private Control? _scrolled;
	private Control? _scrolledEntries;
	private float _scrollTarget;

	/// <summary>How far the part scrolled is scrolled down.</summary>
	public float ScrolledOffset { get; private set; }

	/// <summary>How far a notch of the wheel moves a part scrolled.</summary>
	private const float ScrollNotch = 72f;

	/// <summary>Where the part scrolled begins in the box: the height of the entries above it.</summary>
	public float ScrolledTop { get; private set; }

	/// <summary>How long what the part scrolled holds is.</summary>
	public float ScrolledLength { get; private set; }

	/// <summary>How much of it the box shows: its height under the entries above.</summary>
	public float ScrolledRoom { get; private set; }

	/// <summary>
	/// Ours, for a declared window: a list of entries' own heights whose entries from the first one
	/// made from the window of that name on scroll together under those above it, which stay - a unit panel's header kept
	/// in view over its brigades and the units under it. That part is cut to the box's height left under the entries
	/// above and moved by the wheel over it, eased; emptied, the list is at its top again. Every entry is shown whole,
	/// none hidden for not fitting, and the box's bar is not used.
	/// </summary>
	public void ScrollFrom(string window)
	{
		if (InPart && _scrollFrom == window)
		{
			return;
		}
		_scrollFrom = window;
		// An empty name scrolls every entry, a list of rows among them: laid out by their heights from here on.
		if (!_byHeights)
		{
			_byHeights = true;
			_kept = -1;
			if (Surface is not null)
			{
				foreach (Control entry in _entries)
				{
					Follow(entry);                          // those added before the list was laid out
				}
			}
		}
		if (_scrolled is null)
		{
			_scrolled = new Control { Name = "Scrolled", MouseFilter = MouseFilterEnum.Ignore, ClipContents = true };
			_scrolledEntries = new Control { Name = "ScrolledEntries", MouseFilter = MouseFilterEnum.Ignore };
			_scrolled.AddChild(_scrolledEntries);
			AddChild(_scrolled);
		}
		Settle();
	}

	/// <summary>No part of it scrolled by its entries' heights any more: another look has it by the row, by the pixel or as high as its rows. At its top again.</summary>
	public void ScrollByRows()
	{
		if (_scrollFrom is null)
		{
			return;
		}
		_scrollFrom = null;
		_scrollTarget = ScrolledOffset = 0f;
		_keptOffset = -1f;
		_atEnd = false;
		foreach (CGuiListBox inner in _inner)
		{
			(inner._outer, inner._span) = (null, null);
		}
		_inner.Clear();
		foreach (Control entry in _entries)
		{
			if (entry is not CGuiListSlot)
			{
				Hold(entry, _content);
			}
		}
		_scrolled?.QueueFree();
		_scrolled = _scrolledEntries = null;
		_byHeights = _heightsAsked;
	}

	private static void Hold(Control entry, Control into)
	{
		if (entry.GetParent() != into)
		{
			entry.GetParent()?.RemoveChild(entry);
			into.AddChild(entry);
		}
	}

	/// <summary>The entries above the part scrolled from the border down, and the rest in it (<see cref="ScrollFrom"/>).</summary>
	private void LayOutScrolled(Control scrolled, Control held)
	{
		int border = (int)Border;
		int split = string.IsNullOrEmpty(_scrollFrom) ? 0 : _entries.FindIndex(BeginsPart);
		if (split < 0)
		{
			split = _entries.Count;
		}
		float top = border;
		float below = 0f;
		// Side by side where all of it scrolls: each line of rows as high as the highest of them.
		int across = ScrollsWhole ? Math.Max(1, Across) : 1;
		float line = 0f;
		for (int index = 0; index < _entries.Count; index++)
		{
			Control entry = _entries[index];
			if (Surface is not null && entry is not CGuiListSlot)
			{
				Follow(entry);                              // added before the list was one that scrolls so, it is heard of from now on
			}
			// Those above shown; those in the part scrolled shown or hidden by where they lie (CullScrolled).
			if (index < split)
			{
				entry.Visible = true;
				Hold(entry, _content);
				entry.Position = new Vector2(border, top);
				top += entry.Size.Y + Gap;
			}
			else
			{
				if (entry is not CGuiListSlot)
				{
					Hold(entry, held);
				}
				int beside = (index - split) % across;
				entry.Position = new Vector2(border + beside * ((RowWidth ?? 0f) + Gap), below);
				line = beside == 0 ? entry.Size.Y : Math.Max(line, entry.Size.Y);
				if (beside == across - 1 || index == _entries.Count - 1)
				{
					below += line + Gap;
				}
			}
		}
		below -= below > 0f ? Gap : 0f;
		ScrolledTop = top;
		ScrolledLength = below;
		ScrolledRoom = Math.Max(Size.Y - top, 0f);
		scrolled.Position = new Vector2(0f, top);
		// As wide as what it holds may draw: nothing else in a list cuts an entry across.
		scrolled.Size = new Vector2(Size.X + 64f, ScrolledRoom);
		float most = Math.Max(ScrolledLength - ScrolledRoom, 0f);
		if (_atEnd)
		{
			_scrollTarget = ScrolledOffset = most;          // the last stays last as the rows near it come out higher than reckoned
		}
		else if (_keptOffset >= 0f)
		{
			_scrollTarget = ScrolledOffset = _keptOffset;   // made again: where it was, as near as its rows so far let it
		}
		_scrollTarget = Math.Clamp(_scrollTarget, 0f, most);
		ScrolledOffset = Math.Clamp(ScrolledOffset, 0f, most);
		held.Position = new Vector2(0f, -ScrolledOffset);
		if (_scrollbar is not null)
		{
			_scrollbar.Visible = false;
		}
		CullScrolled();
		if (Surface is not null)
		{
			Want(top + below + border);                     // as high as all it holds, no higher than its window lets it be
		}
		Glided?.Invoke();
	}

	/// <summary>The lists as high as their rows that stand in the part scrolled (<see cref="AsHighAsItsRows"/>).</summary>
	private readonly List<CGuiListBox> _inner = new();

	/// <summary>The list whose part scrolled this one stands in, all its rows shown.</summary>
	private CGuiListBox? _outer;

	/// <summary>What of this list the one it stands in shows, down it: a row well outside is hidden, and is laid out only once seen.</summary>
	private (float From, float To)? _span;

	public override void _EnterTree()
	{
		FindOuter();
		if (_slots > 0 && _outer is null)
		{
			Settle();
		}
	}

	private void FindOuter()
	{
		if (!_asHigh || _outer is not null)
		{
			return;
		}
		for (Node? at = GetParent(); at is not null; at = at.GetParent())
		{
			if (at is CGuiListBox { InPart: true } outer)
			{
				_outer = outer;
				outer._inner.Add(this);
				outer.CullInner(this);
				return;
			}
		}
	}

	public override void _ExitTree()
	{
		_outer?._inner.Remove(this);
		_outer = null;
	}

	/// <summary>The rows of a list in the part scrolled that lie well outside what it shows hidden, the rest shown.</summary>
	private void CullInner(CGuiListBox inner)
	{
		if (_scrolledEntries is null)
		{
			return;
		}
		float top = 0f;
		for (Node? at = inner; at is not null && at != _scrolledEntries; at = at.GetParent())
		{
			top += at is Control control ? control.Position.Y : 0f;
		}
		(float, float) span = (ScrolledOffset - ScrolledRoom * 0.5f - top, ScrolledOffset + ScrolledRoom * 1.5f - top);
		if (inner._span != span)
		{
			inner._span = span;
			inner.ShowFrom(0);
		}
	}

	/// <summary>
	/// The entries of the part scrolled that lie well outside what it shows hidden, the rest shown: a list of a hundred and
	/// fifty generals drew and processed every one of them, cut away or not.
	/// </summary>
	private void CullScrolled()
	{
		if (_scrolledEntries is null)
		{
			return;
		}
		float from = ScrolledOffset - ScrolledRoom * 0.5f;
		float to = ScrolledOffset + ScrolledRoom * 1.5f;
		if (MakeNear(from, to))
		{
			Settle();                                       // laid out again with their own heights, and what those bring near made too
			return;
		}
		// Those listed alone, not all it holds: a row a filter leaves out (Filter) stays hidden, wherever it last lay.
		foreach (Control entry in _entries)
		{
			if (entry.GetParent() == _scrolledEntries)
			{
				bool near = entry.Position.Y + entry.Size.Y >= from && entry.Position.Y <= to;
				if (entry.Visible != near)
				{
					entry.Visible = near;
				}
			}
		}
		foreach (CGuiListBox inner in _inner)
		{
			CullInner(inner);
		}
	}

	/// <summary>
	/// The rows of a list scrolled whole by their heights that are not made yet and lie near what it shows, made. What stands
	/// above the view keeps its place there: one made taller than was reckoned moves the offset with it.
	/// </summary>
	private bool MakeNear(float from, float to)
	{
		if (_slots == 0 || !ScrollsWhole)
		{
			return false;
		}
		bool made = false;
		float above = 0f;
		for (int index = 0; index < _entries.Count && _slots > 0; index++)
		{
			if (_entries[index] is not CGuiListSlot slot || slot.Position.Y + slot.Size.Y < from || slot.Position.Y > to)
			{
				continue;
			}
			(float foot, float reckoned) = (slot.Position.Y + slot.Size.Y, slot.Size.Y);
			Control row = Made(index);
			if (row is CGuiListSlot)
			{
				continue;                                   // it cannot be made, and stays empty
			}
			Follow(row);
			above += foot <= ScrolledOffset ? row.Size.Y - reckoned : 0f;
			made = true;
		}
		ScrolledOffset += above;
		_scrollTarget += above;
		_keptOffset += _keptOffset >= 0f ? above : 0f;
		return made;
	}

	/// <summary>A list scrolled by its rows' heights stands at its end (<see cref="ShowLast"/>), until it is moved or filled again.</summary>
	private bool _atEnd;

	/// <summary>A declared list as high as all it holds, by its rows' own heights and gaps: its screen has none to give it.</summary>
	public bool HasOwnHeight => ScrollsWhole && Surface is not null;

	/// <summary>Whether every entry scrolls, each by its own height (<see cref="ScrollFrom"/> of no window).</summary>
	private bool ScrollsWhole => InPart && _scrollFrom!.Length == 0;

	/// <summary>
	/// Ours, for a declared window: the part scrolled (<see cref="ScrollFrom"/>) sent to an offset
	/// from its top - eased as the wheel sends it, or at once, as a dragged rail does.
	/// </summary>
	public void ScrollToOffset(float offset, bool eased)
	{
		if (_scrolledEntries is null)
		{
			return;
		}
		float most = Math.Max(ScrolledLength - ScrolledRoom, 0f);
		_atEnd = false;
		_keptOffset = -1f;
		_scrollTarget = Math.Clamp(offset, 0f, most);
		if (!eased)
		{
			ScrolledOffset = _scrollTarget;
			_scrolledEntries.Position = new Vector2(0f, -ScrolledOffset);
			CullScrolled();
			Glided?.Invoke();
			return;
		}
		SetProcess(true);
	}

	/// <summary>Every entry in its order while a filter hides some (<see cref="Filter"/>); null with none.</summary>
	private List<Control>? _unfiltered;

	/// <summary>
	/// Ours: only the entries the callable answers true for are listed - each
	/// asked once, with the entry - the rest hidden and laid out as if not there, the list back at its top. Filled or emptied
	/// again, the list drops the filter. An empty callable shows them all again.
	/// </summary>
	public void Filter(Callable keep)
	{
		MakeAll();
		Fill(() =>
		{
			Unfilter();
			if (keep.Delegate is not null || keep.Target is not null)
			{
				var all = new List<Control>(_entries);
				_entries.Clear();
				foreach (Control entry in all)
				{
					if (keep.Call(entry).AsBool())
					{
						_entries.Add(entry);
					}
					else
					{
						entry.Visible = false;
					}
				}
				_unfiltered = all;
			}
			WidenAll();
			_kept = -1;
			_keptOffset = -1f;
			_first = 0;
		});
	}

	/// <summary>Every entry listed again, in its order (<see cref="Filter"/>).</summary>
	public void ClearFilter()
	{
		DropFilter();
		_kept = -1;
		Settle();
	}

	private void DropFilter()
	{
		if (_unfiltered is null)
		{
			return;
		}
		Unfilter();
		bool within = _filling;
		_filling = true;                                    // whoever drops it lays the list out once done
		WidenAll();
		_filling = within;
	}

	/// <summary>The rows listed as wide as the list's are now: one left out while that changed has the width it had.</summary>
	private void WidenAll()
	{
		int seen = WidensLater ? Standing.Row : 0;
		for (int index = 0; index < _entries.Count; index++)
		{
			// Laid out in its turn, those out of sight as they are next seen: what shows, and what lies over it, only where its height is known.
			if (!WidensLater || _entries[index] is not CGuiWindow { OwnSurface: { } surface } row || Stays(row)
				|| !surface.GiveLater(_rowWidth ?? 0f, sure: row.Visible || index < seen, wait: SeenWait))
			{
				Widen(_entries[index]);
			}
		}
	}

	/// <summary>
	/// Whether rows wait their turn to be laid out in another width: set as a declared window's panel is made as large as the page
	/// or put back (uilanguage.md, section 10.4), where a list of two hundred is given another width in the frame of a press.
	/// </summary>
	public bool WidensLater { get; set; }

	/// <summary>
	/// Whether those that show may wait a frame or two as well: as the panel sets out over the page, which uncovers them one after
	/// another - and not on its way back, where a row drawn for the wide panel would stand out past the list.
	/// </summary>
	public bool SeenWait { get; set; }

	private void Unfilter()
	{
		if (_unfiltered is null)
		{
			return;
		}
		_entries.Clear();
		foreach (Control entry in _unfiltered)
		{
			if (IsInstanceValid(entry) && !entry.IsQueuedForDeletion())
			{
				_entries.Add(entry);
			}
		}
		_unfiltered = null;
	}

	/// <summary>How many entries the list holds.</summary>
	public int Count => _entries.Count;

	public IReadOnlyList<Control> Entries => _entries;

	/// <summary>How many lines the box shows at once.</summary>
	public int Rows => _rows;

	/// <summary>
	/// Puts an entry at the end of the list. The rows the box has are counted again by
	/// this entry's height: as many as go whole into the box's.
	/// </summary>
	public void Add(Control entry)
	{
		DropFilter();
		Widen(entry);
		_content.AddChild(entry);
		_entries.Add(entry);
		if (InPart && Surface is not null)
		{
			Follow(entry);                                  // a declared entry is as high as what it holds, whenever that changes
		}
		_rows = CGuiLayout.ListRows(Mathf.RoundToInt(Size.Y + Gap), entry.Size.Y + Gap);
		Settle();
		if (_entries.Count == 1)
		{
			TellSurface();                                  // empty no longer
		}
	}

	/// <summary>
	/// A row put at the end of the list and made only once it comes near what the list shows: a theatre with hundreds of units
	/// under it made every one's row as it was chosen, a third of a second. For a list of rows alike, the first of them made
	/// and added as ever. A list scrolled whole by its rows' own heights takes the height as a reckoning until the row is
	/// made; any other list of entries' own heights makes it at once.
	/// </summary>
	/// <param name="like">The row of this list it will be as high as, for a list of rows alike filled before the first is laid out; the height is a first reckoning then.</param>
	public void AddLater(float height, Func<Control?> make, Control? like = null)
	{
		if (_byHeights && !ScrollsWhole)
		{
			if (make() is { } entry)
			{
				Add(entry);
			}
			return;
		}
		DropFilter();
		_entries.Add(new CGuiListSlot { Size = new Vector2(0f, height), Make = make, Like = like });
		_slots++;
		Settle();
	}

	/// <summary>The place of a row so high, made once it comes near what the list shows: for <see cref="Arrange"/>, as <see cref="AddLater"/> is for a list filled.</summary>
	public static Control Later(float height, Func<Control?> make, Control? like = null) => new CGuiListSlot { Size = new Vector2(0f, height), Make = make, Like = like };

	/// <summary>Every row made: for what looks at each, whatever is in view.</summary>
	public void MakeAll()
	{
		for (int index = 0; index < _entries.Count && _slots > 0; index++)
		{
			Made(index);
		}
	}

	public override void _Notification(int what)
	{
		if (what == NotificationPredelete)
		{
			foreach (Control entry in _entries)
			{
				if (entry is CGuiListSlot)
				{
					entry.Free();                           // in no tree, and freed with none
				}
			}
			_entries.Clear();
		}
	}

	/// <summary>How many of the rows are not made yet.</summary>
	private int _slots;

	/// <summary>The row at a place, made now where it was not yet.</summary>
	private Control Made(int index)
	{
		if (_entries[index] is not CGuiListSlot slot || slot.Make() is not { } entry)
		{
			return _entries[index];
		}
		_slots--;
		Widen(entry);
		_entries[index] = entry;
		(ScrollsWhole ? _scrolledEntries! : _content).AddChild(entry);
		slot.Free();
		(entry as CGuiWindow)?.OwnSurface?.Row(index);
		return entry;
	}

	private bool _filling;

	/// <summary>The list filled by what is done in it, and laid out once at the end, not at every row.</summary>
	public void Fill(Action fill)
	{
		bool within = _filling;
		_filling = true;
		try
		{
			fill();
		}
		finally
		{
			_filling = within;
			Settle();
		}
	}

	/// <summary>The entries whose change of height the list hears of. Each once: a row may be taken out and put in again, or into another list.</summary>
	private readonly Dictionary<Control, Action> _heard = new();

	private void Follow(Control entry)
	{
		if (!_heard.ContainsKey(entry))
		{
			_heard[entry] = () => EntryResized(entry);
			entry.Resized += _heard[entry];
			if (entry is CGuiWindow { OwnSurface: { } surface })
			{
				surface.NeedChanged += _heard[entry];
			}
		}
	}

	/// <summary>An entry that leaves the list is no longer heard of, whoever has it next.</summary>
	private void LeaveOff(Control entry)
	{
		if (_heard.Remove(entry, out Action? heard) && IsInstanceValid(entry))
		{
			entry.Resized -= heard;
			if (entry is CGuiWindow { OwnSurface: { } surface })
			{
				surface.NeedChanged -= heard;
			}
		}
	}

	private void EntryResized(Control entry)
	{
		for (int index = 0; index < _entries.Count && _slots > 0; index++)
		{
			if (_entries[index] is CGuiListSlot { Like: { } like } slot && ReferenceEquals(like, entry))
			{
				slot.Size = new Vector2(0f, entry.Size.Y);
			}
		}
		if (InPart || (Glides && !_byHeights))
		{
			Settle();
		}
	}

	/// <summary>
	/// Makes the list these entries, in this order, laid out once: an entry it already holds is kept and only given its new
	/// row, one it does not is added, and one it holds that is not among them is taken out and freed. It stays scrolled
	/// where it was, as near as the new length lets it - what <see cref="ClearKeepingPlace"/> and filling it again shows,
	/// without making a row that is still there anew. Ours, for a list that can run to hundreds of lines - the build
	/// queue's: made again whole, a move of one line in a queue of 268 took three quarters of a second. An entry may be the place of a
	/// row to be made as it comes near what the list shows (<see cref="Later"/>), kept as any other until then. A row not made yet that is not
	/// among them is never made: made only to be freed, its screen took it for one of its own (<c>CProductionView</c>'s lines, cancelled unseen).
	/// </summary>
	public void Arrange(IReadOnlyList<Control> entries)
	{
		if (_byHeights && !ScrollsWhole)
		{
			entries = entries.Select(entry =>
			{
				if (entry is not CGuiListSlot slot || slot.Make() is not { } made)
				{
					return entry;
				}
				if (!_entries.Contains(slot))
				{
					slot.Free();                            // in no tree and nobody's now; one held already goes below, not being wanted
				}
				return made;
			}).ToList();
		}
		DropFilter();
		var wanted = new HashSet<Control>(entries);
		foreach (Control entry in _entries)
		{
			if (!wanted.Contains(entry))
			{
				if (entry is CGuiListSlot)
				{
					entry.Free();                           // in no tree
					continue;
				}
				LeaveOff(entry);
				entry.GetParent()?.RemoveChild(entry);
				entry.QueueFree();
			}
		}
		_slots = entries.Count(entry => entry is CGuiListSlot);
		var held = new HashSet<Control>(_entries);
		bool wasEmpty = _entries.Count == 0;
		_entries.Clear();
		foreach (Control entry in entries)
		{
			if (!held.Contains(entry) && entry is not CGuiListSlot)
			{
				Widen(entry);
				_content.AddChild(entry);
				if (InPart && Surface is not null)
				{
					Follow(entry);
				}
			}
			_entries.Add(entry);
		}
		// A row of the original's may reach a little over the next - a flag's ring in the diplomacy screen's -, and a later one lies over
		// an earlier: a row kept is put in its place among them too. A declared list's stand clear of one another.
		for (int index = 0; Surface is null && index < _entries.Count; index++)
		{
			if (_entries[index].GetParent() == _content && _entries[index].GetIndex() != index)
			{
				_content.MoveChild(_entries[index], index);
			}
		}
		if (_entries.Count > 0)
		{
			_rows = CGuiLayout.ListRows(Mathf.RoundToInt(Size.Y + Gap), _entries[^1].Size.Y + Gap);
		}
		Settle();
		if (wasEmpty != (_entries.Count == 0))
		{
			TellSurface();                                  // a line may stand in it that says it is empty
		}
	}

	/// <summary>
	/// Takes every entry out and hands them back, not freed, for a list that keeps some of its rows when it is made again
	/// - the reorganise window's (<c>docs/mechanics/reorganise.md</c>, section 3) - and keeps its place, as the original's
	/// reorganise window puts its scrollbar back.
	/// </summary>
	public List<Control> Detach()
	{
		MakeAll();
		DropFilter();
		Keep();
		var entries = new List<Control>(_entries);
		foreach (Control entry in entries)
		{
			LeaveOff(entry);
			entry.GetParent()?.RemoveChild(entry);
		}
		_entries.Clear();
		Settle();
		return entries;
	}

	/// <summary>
	/// The entries of this list that are not among some taken out and not freed, for another list to hold: a row that goes from
	/// one list of a window to another stays the row it is. Laid out by whatever is arranged in it next (<see cref="Arrange"/>).
	/// </summary>
	public void LetGo(IReadOnlySet<Control> kept)
	{
		MakeAll();
		DropFilter();
		foreach (Control entry in _entries)
		{
			if (!kept.Contains(entry))
			{
				LeaveOff(entry);
				entry.GetParent()?.RemoveChild(entry);
			}
		}
		_entries.RemoveAll(entry => !kept.Contains(entry));
	}

	/// <summary>
	/// Every row handed to whoever frees them over some frames (<see cref="CFreeBySteps"/>), those a filter leaves out too, and none
	/// held any more: they stand where they stood until they are freed, but whatever lays the list out meanwhile - a switch of
	/// density does so to a hidden window - finds it empty, and never a row that is gone. Nothing is laid out or told here: the
	/// list goes too.
	/// </summary>
	public List<Control> HandOver()
	{
		var rows = new List<Control>();
		foreach (Control entry in _unfiltered ?? _entries)
		{
			if (entry is CGuiListSlot)
			{
				entry.Free();                               // in no tree, and nobody's but the list's
				continue;
			}
			LeaveOff(entry);
			rows.Add(entry);
		}
		_unfiltered = null;
		_entries.Clear();
		_slots = 0;
		return rows;
	}

	/// <summary>
	/// Empties the list, **and filled anew it starts at its top**, as the original's: emptying a list sets its scrollbar's
	/// greatest value to nought, which pulls the value down to it, and filling it again leaves it there
	/// (<c>docs/mechanics/interface.md</c>, section 2). A screen whose list the original puts back where it was uses
	/// <see cref="ClearKeepingPlace"/>.
	/// </summary>
	public void Clear()
	{
		_keptOffset = -1f;
		Empty();
	}

	/// <summary>
	/// Empties the list and, filled anew within the frame, brings it back where it was scrolled to: what the original does
	/// for the lists whose screens keep their scrollbar's value before emptying them and put it back after - the build
	/// queue, the research queue, the message log and the rest listed in <c>docs/mechanics/interface.md</c>, section 2.
	/// </summary>
	public void ClearKeepingPlace()
	{
		Keep();
		Empty();
	}

	private void Empty()
	{
		DropFilter();
		foreach (Control entry in _entries)
		{
			if (entry is CGuiListSlot)
			{
				entry.Free();
				continue;
			}
			LeaveOff(entry);
			entry.GetParent()?.RemoveChild(entry);
			entry.QueueFree();
		}
		_entries.Clear();
		_slots = 0;
		// A list of entries' own heights scrolled in part starts at its top again, as a list emptied does.
		ScrolledOffset = 0f;
		_scrollTarget = 0f;
		_atEnd = false;
		if (_kept < 0)
		{
			_offset = _aim = 0f;
		}
		Settle();
		TellSurface();                                      // emptied: a line may stand in it that says so
	}

	/// <summary>
	/// Switches the list from rows to its entries' own heights, its bar back at the top: each entry goes straight under
	/// the one before it, touching it. The original has this for two lists, the panel of a selected unit one of them.
	/// Where they do not all fit the bar the file names - none in the base game's panel or BlackICE's - is a share of what
	/// does not fit, a hundredth a press (<see cref="LayOutByHeights"/>).
	///
	/// That the entries touch is measured on a screenshot of the original's unit panel, whose list declares a
	/// <c>spacing</c> of 2 and shows none; the routine puts a gap before each entry that is taken to be the spacing, and so
	/// is not one here.
	/// </summary>
	public void UseEntryHeights()
	{
		MakeAll();
		_byHeights = _heightsAsked = true;
		if (_scrollbar is not null)
		{
			// The original gives the bar a range of a whole share in hundredths, at nought - which is its top.
			_scrollbar.PressStep = new CFixedPoint(CFixedPoint.Scale / HeightSteps);
			_scrollbar.Value = new CFixedPoint(CFixedPoint.Scale);
		}
		Settle();
	}

	/// <summary>The steps of a list of entries' own heights' bar.</summary>
	private const int HeightSteps = 100;

	/// <summary>
	/// The entries by their own heights, as the original lays them out: all of them, from the border down, where they
	/// fit the box; otherwise the bar shown, and from a share of what does not fit - the bar's - each entry that begins at
	/// or past it and before it and the box's height less both borders is shown, the rest hidden whole, and one whose foot
	/// runs past that height hidden too. With no bar the share is nought: the entries from the top that begin in the box.
	/// In single precision as the original's. See <c>docs/mechanics/interface.md</c>, section 2.
	/// </summary>
	private void LayOutByHeights()
	{
		if (_scrollFrom is not null && _scrolled is not null && _scrolledEntries is not null)
		{
			LayOutScrolled(_scrolled, _scrolledEntries);
			return;
		}
		float share = 0f;
		var heights = new List<int>(_entries.Count);
		foreach (Control entry in _entries)
		{
			heights.Add(Mathf.RoundToInt(entry.Size.Y));
		}
		if (_scrollbar is not null)
		{
			// A bar that runs up and down has its greatest value at the top, the original's nought; to its hundredths.
			share = Mathf.Round((1f - _scrollbar.Value.Raw / (float)CFixedPoint.Scale) * HeightSteps) / HeightSteps;
		}
		int border = (int)_type.BorderSize.X;
		(bool overflows, int?[] tops) = CGuiLayout.ByHeights(heights, Mathf.RoundToInt(Size.Y), border, share);
		if (_scrollbar is not null)
		{
			_scrollbar.Visible = overflows;
		}
		for (int index = 0; index < _entries.Count; index++)
		{
			Control entry = _entries[index];
			entry.Visible = tops[index] is not null;
			if (tops[index] is { } top)
			{
				Put(entry, new Vector2(border, top));
			}
		}
	}

	/// <summary>Shows the last entries - a log's newest, at its bottom.</summary>
	public void ShowLast()
	{
		_kept = -1;
		if (InPart)
		{
			_keptOffset = -1f;
			_atEnd = true;
			Settle();
			return;
		}
		ShowFrom(Unseen);
	}

	/// <summary>Lays the entries out again, after one of them has changed its height.</summary>
	public void Relayout()
	{
		Settle();
	}

	/// <summary>How many of the entries have no row.</summary>
	private int Unseen => _byHeights || _asHigh ? 0 : Math.Max(_entries.Count - _rows, 0);

	private void Settle()
	{
		if (_filling)
		{
			return;
		}
		ShareOut();
		AskRoom();
		for (int index = 0; index < _entries.Count; index++)
		{
			(_entries[index] as CGuiWindow)?.OwnSurface?.Row(index);
		}
		if (Glides && !_byHeights)
		{
			if (_scrollbar is not null)
			{
				_scrollbar.Visible = GlideMost > 0.5f;
				// An end button moves a row.
				if (GlideMost > 0.5f)
				{
					_scrollbar.PressStep = new CFixedPoint(Math.Max(1L, (long)(CFixedPoint.Scale * Math.Min(1f, Pitch / GlideMost))));
				}
			}
			if (_kept < 0)
			{
				_aim = Math.Clamp(_aim, 0f, GlideMost);
				_offset = Math.Clamp(_offset, 0f, GlideMost);
			}
			Glide();
			return;
		}
		if (_scrollbar is not null && !_byHeights)
		{
			_scrollbar.Visible = Unseen > 0;
			// An end button moves a line, as the original's does: its bar counts in lines.
			if (Unseen > 0)
			{
				_scrollbar.PressStep = new CFixedPoint(CFixedPoint.Scale / Unseen);
			}
		}
		if (_byHeights)
		{
			LayOutByHeights();
			return;
		}
		// A list being made again goes as near to where it was as it has entries for yet.
		ShowFrom(_kept >= 0 ? _kept : _first);
	}

	/// <summary>
	/// Puts an entry at its row, and where that moves it has it drawn again: a text stands on whole pixels of the screen
	/// only where it was when it was drawn (<see cref="Gfx.CGuiFont.Draw"/>), so one only moved is blurred. A declared list's
	/// rows are their surfaces' to draw, and are only moved.
	/// </summary>
	private void Put(Control entry, Vector2 place)
	{
		if (entry.Position == place)
		{
			return;
		}
		entry.Position = place;
		if (Surface is null)
		{
			DrawAgain(entry);
		}
	}

	private static void DrawAgain(Node node)
	{
		if (node is CanvasItem item)
		{
			item.QueueRedraw();
		}
		foreach (Node child in node.GetChildren())
		{
			DrawAgain(child);
		}
	}

	/// <summary>
	/// Shows a row's worth of entries from one of them on, each a first entry's height
	/// under the one before, and hides the rest.
	/// </summary>
	private void ShowFrom(int first)
	{
		if (Glides)
		{
			_aim = _offset = Math.Clamp(first / _across * Pitch, 0f, GlideMost);
			Glide();
			return;
		}
		_first = Math.Clamp(first, 0, Unseen);
		float pitch = Pitch;
		// The original starts both ways from the first of borderSize's two numbers.
		var place = new Vector2(Border, Border);
		for (int index = 0; index < _entries.Count; index++)
		{
			Control entry = _entries[index];
			bool shown = _asHigh ? _span is not { } span || (place.Y + pitch >= span.From && place.Y <= span.To)
				: index >= _first && index < _first + _rows;
			// Before it stands anywhere, a list as high as its rows cannot know which of them will be seen (FindOuter).
			if (shown && (!_asHigh || _span is not null || IsInsideTree()))
			{
				entry = Made(index);
			}
			if (entry is not CGuiListSlot)
			{
				entry.Visible = shown;
				if (shown)
				{
					Put(entry, place);
				}
			}
			if (shown || _asHigh)
			{
				place.Y += pitch;
			}
		}
		if (_scrollbar is not null && Unseen > 0 && !_scrollbar.Held)
		{
			_scrollbar.Value = new CFixedPoint((long)((1f - _first / (float)Unseen) * CFixedPoint.Scale));
		}
	}

	/// <summary>
	/// How many of the rows still to be made (<see cref="AddLater"/>) a declared list makes in one frame: a window that opens on
	/// a dozen of them held the frame some 35 ms. The rest come in the frames after, while the window is still coming in. A list
	/// emptied and filled again in place has all it shows at once, or its rows would blink.
	/// </summary>
	private const int RowsAFrame = 5;

	private ulong _madeIn;
	private int _madeNow;

	/// <summary>Whether rows in view wait for the next frame to be made.</summary>
	private bool _owes;

	private bool MayMake()
	{
		if (Surface is null || _kept >= 0)
		{
			return true;
		}
		ulong frame = Engine.GetProcessFrames();
		if (_madeIn != frame)
		{
			_madeIn = frame;
			_madeNow = 0;
		}
		if (_madeNow >= RowsAFrame)
		{
			_owes = true;
			return false;
		}
		_madeNow++;
		return true;
	}

	/// <summary>
	/// A gliding list drawn where it is scrolled to, by the pixel: each entry a first entry's height under the one before,
	/// from the border less the offset, those that show any of themselves in the box shown and the rest hidden, all cut at
	/// the box's top and foot (<see cref="Glides"/>).
	/// </summary>
	private void Glide()
	{
		_owes = false;
		if (Surface is not null && _entries.Count > 0 && _entries[0] is not CGuiListSlot)
		{
			Follow(_entries[0]);                            // the first of rows alike says how high all are, those not made yet too
		}
		if (_glideClip is null)
		{
			_glideClip = new Control { Name = "GlideCut", MouseFilter = MouseFilterEnum.Ignore, ClipContents = true };
			AddChild(_glideClip);
			MoveChild(_glideClip, _content.GetIndex());
			RemoveChild(_content);
			_glideClip.AddChild(_content);
		}
		// The cut reaches far past both sides of the box, so a row wider than it is whole; what holds the rows is the
		// box's own size.
		_glideClip.Position = new Vector2(-GlideReach, 0f);
		_glideClip.Size = new Vector2(Size.X + 2f * GlideReach, Size.Y);
		_content.Position = new Vector2(GlideReach, 0f);
		_content.Size = Size;
		float pitch = Pitch;
		float border = Border;
		_first = pitch > 0f ? Math.Clamp((int)(_offset / pitch) * _across, 0, Math.Max(_entries.Count - 1, 0)) : 0;
		float step = _across > 1 && RowWidth is { } wide ? wide + Gap : 0f;
		for (int index = 0; index < _entries.Count; index++)
		{
			Control entry = _entries[index];
			float top = border + index / _across * pitch - _offset;
			bool shown = top + pitch > 0f && top < Size.Y;
			if (shown && (entry is not CGuiListSlot || MayMake()))
			{
				entry = Made(index);
			}
			if (entry is CGuiListSlot)
			{
				continue;
			}
			entry.Visible = shown;
			if (shown)
			{
				entry.Position = new Vector2(border + index % _across * step, Mathf.Round(top));
			}
		}
		if (_owes)
		{
			SetProcess(true);
		}
		if (_scrollbar is not null && GlideMost > 0f && !_scrollbar.Held)
		{
			_scrollbar.Value = new CFixedPoint((long)((1f - _offset / GlideMost) * CFixedPoint.Scale));
		}
		Glided?.Invoke();
	}

	/// <summary>Whether what the pointer is on is no part of the list nor of a window the list stands in: another window lies over it there.</summary>
	private bool IsUnderAnother()
	{
		Node? over = GetViewport().GuiGetHoveredControl();
		if (over is null || over == this || IsAncestorOf(over))
		{
			return false;
		}
		while (over is not null and not CGuiWindow)
		{
			over = over.GetParent();
		}
		return over is not null && !over.IsAncestorOf(this);
	}

	/// <summary>
	/// The wheel scrolls the list the mouse is over, a line a notch, whatever of the
	/// list it is over - a line's button would otherwise keep the turn to itself.
	/// </summary>
	public override void _Input(InputEvent @event)
	{
		if (@event is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown })
		{
			return;
		}
		if (Surface is not null && IsUnderAnother())
		{
			return;                                         // the choice laid over the page has the wheel, not the page's list under it
		}
		if (_asHigh && (_outer is not null || Ui.CUiScrollHold.Scrolls(this)))
		{
			return;                                         // none of its rows is out of its view: what it stands in scrolls them
		}
		// The wheel over a part scrolled moves it, eased (ScrollFrom).
		if (_scrolled is not null && _scrollFrom is not null && @event is InputEventMouseButton { Pressed: true } turned
			&& turned.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown && IsVisibleInTree()
			&& (ScrolledLength > ScrolledRoom || Surface is not null)
			// In a declared window the wheel over any of the list is its own, over the entries that stay too: the map is not zoomed under it.
			&& (Surface is not null ? new Rect2(Vector2.Zero, Size).HasPoint(GetGlobalTransformWithCanvas().AffineInverse() * turned.Position)
				: new Rect2(Vector2.Zero, _scrolled.Size).HasPoint(_scrolled.GetGlobalTransformWithCanvas().AffineInverse() * turned.Position))
			&& !CGuiModalBlocker.IsUnderPointer(GetViewport()))
		{
			GetViewport().SetInputAsHandled();
			_atEnd = false;
			_keptOffset = -1f;
			_scrollTarget = Math.Clamp(_scrollTarget + (turned.ButtonIndex == MouseButton.WheelUp ? -ScrollNotch : ScrollNotch),
				0f, PartMost);
			SetProcess(true);
			return;
		}
		if (@event is not InputEventMouseButton { Pressed: true } wheel
			// A declared window's list keeps the wheel though all of it shows, as its plate keeps a press: the map is not zoomed under it.
			|| (_byHeights ? _scrollbar is not { Visible: true } : !Scrolls && !(Glides && Surface is not null))
			|| wheel.ButtonIndex is not (MouseButton.WheelUp or MouseButton.WheelDown)
			|| !IsVisibleInTree() || !new Rect2(Vector2.Zero, Size).HasPoint(GetGlobalTransformWithCanvas().AffineInverse() * wheel.Position)
			|| CGuiModalBlocker.IsUnderPointer(GetViewport()))
		{
			return;
		}
		GetViewport().SetInputAsHandled();
		if (_byHeights)
		{
			// Ours: a notch is a press of the bar's end button, a hundredth of what does not fit.
			long step = CFixedPoint.Scale / HeightSteps * (wheel.ButtonIndex == MouseButton.WheelUp ? 1 : -1);
			_scrollbar!.Value = new CFixedPoint(Math.Clamp(_scrollbar.Value.Raw + step, 0, CFixedPoint.Scale));
			LayOutByHeights();
			return;
		}
		if (Glides)
		{
			_aim = Math.Clamp(_aim + (wheel.ButtonIndex == MouseButton.WheelUp ? -GlideNotch : GlideNotch), 0f, GlideMost);
			SetProcess(true);
			return;
		}
		ShowFrom(_first + (wheel.ButtonIndex == MouseButton.WheelUp ? -1 : 1));
	}
}
