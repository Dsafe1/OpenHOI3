using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Gfx;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Ledger;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Screens;

/// <summary>
/// The Statistics screen, <c>ledger</c>: 26 pages of tables and pies made from the world when each is shown. It pauses a game for as long as it is up, and opens on
/// the page it was last left on. The file's graph section is drawn by nothing, in the original as here. See <c>docs/mechanics/statistics.md</c>.
/// </summary>
public sealed partial class CLedgerView : Control
{
	private const string WindowName = "ledger";
	private const string TopColourName = "topcolor_statistics";
	private const string SkinFolder = "gfx/interface/skins/country_bg_";

	/// <summary>Where the table starts in the window, the header's row and the rows' first, 30 apart, as the original's rectangles have them.</summary>
	private const float TableLeft = 66f;
	private const float TableTop = 139f;
	private const float RowsTop = 35f;
	private const float RowHeight = 30f;
	private const int VisibleRows = 16;
	private const float ScrollbarLeft = 1033f;
	private const float ScrollbarTop = 167f;

	private static readonly string[] PieOffsets = { "pie_one_offset", "pie_two_offset", "pie_three_offset", "pie_four_offset" };

	private readonly Dictionary<int, (int Column, bool Ascending)> _sorts = new();
	private CGuiContext _context = null!;
	private CSimulation _simulation = null!;
	private CCountry _player = null!;
	private CGuiWindow? _window;
	private CGuiWindow? _topColour;
	private CGuiTextBox? _header;
	private CGuiTextBox? _pageNumber;
	private CGuiIcon? _overlay;
	private CGuiScrollbar? _scrollbar;
	private Control? _content;
	private CLedgerPage? _shown;
	private int _page;
	private int _firstRow;
	private bool _pausedBefore;

	public void Setup(CGuiContext context, CSimulation simulation, CCountry player)
	{
		_context = context;
		_simulation = simulation;
		_player = player;
	}

	public bool IsOpen => _window is { Visible: true };

	/// <summary>Raised as it opens, which shuts any country screen up.</summary>
	public event Action? Opening;

	/// <summary>A leader's row chose the unit they command.</summary>
	public event Action<CUnit>? UnitChosen;

	public override void _Ready()
	{
		Name = "Statistics";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
	}

	private bool _made;

	/// <summary>The windows made, once, as the screen first opens rather than as the game is entered (CCountryView.Make).</summary>
	private void Make()
	{
		if (_made)
		{
			return;
		}
		_made = true;
		_topColour = CGuiWindow.Create(_context, TopColourName);
		if (_topColour is not null)
		{
			// At its declared size and place, as a country screen's: its tile sprite spreads itself (CTileSprite).
			AddChild(_topColour);
			_topColour.Visible = false;
		}
		_window = CGuiWindow.Create(_context, WindowName);
		if (_window is null)
		{
			return;
		}
		AddChild(_window);
		_header = _window.FindTextBox("header");
		_pageNumber = _window.FindTextBox("page_number");
		_overlay = _window.TryFindIcon("ledger_overlay");
		foreach (string hidden in new[] { "graph_background", "no_graph_data" })
		{
			if (_window.FindWindow(hidden) is { } dead)
			{
				dead.Visible = false;
			}
		}
		foreach (string hidden in new[] { "checkbox_autosend", "textbox_autosend" })
		{
			if (_window.TryFindElement(hidden) is { } dead)
			{
				dead.Visible = false;
			}
		}
		Bind("close_button", SetClosed);
		Bind("next_button", () => ShowPage(CLedgerPages.Step(_page, forward: true)));
		Bind("previous_button", () => ShowPage(CLedgerPages.Step(_page, forward: false)));
		Bind("ledger_overview", () => ShowPage(CLedgerPages.Overview));
		Bind("ledger_economy", () => ShowPage(CLedgerPages.Economy));
		Bind("ledger_misc", () => ShowPage(CLedgerPages.Misc));
		Bind("ledger_military", () => ShowPage(CLedgerPages.Military));
		_window.Visible = false;
	}

	private void Bind(string name, Action pressed)
	{
		if (_window?.TryFindButton(name) is { } button)
		{
			button.Pressed += pressed;
		}
	}

	public void Toggle()
	{
		if (IsOpen)
		{
			SetClosed();
		}
		else
		{
			SetOpen();
		}
	}

	/// <summary>Shut where it is up, as a country screen opening does.</summary>
	public void Shut()
	{
		if (IsOpen)
		{
			SetClosed();
		}
	}

	private void SetOpen()
	{
		Make();
		if (_window is null)
		{
			return;
		}
		Opening?.Invoke();
		// Not in a game between several players, where nothing pauses by itself (docs/multiplayer.md, section 2).
		_pausedBefore = !_simulation.Pace.PauseByItself();
		ShowSkin();
		_window.Visible = true;
		if (_topColour is not null)
		{
			_topColour.Visible = true;
		}
		ShowPage(_page);
	}

	private void SetClosed()
	{
		if (_window is null)
		{
			return;
		}
		_window.Visible = false;
		if (_topColour is not null)
		{
			_topColour.Visible = false;
		}
		_simulation.Pace.ResumeAfter(!_pausedBefore);
	}

	/// <summary>The wheel over the window moves the table, and goes no further: the map under it stays where it is.</summary>
	public override void _Input(InputEvent input)
	{
		if (!IsOpen || _window is null || SceneDraws || input is not InputEventMouseButton { Pressed: true } button
			|| button.ButtonIndex is not (MouseButton.WheelUp or MouseButton.WheelDown)
			|| !_window.GetGlobalRect().HasPoint(button.Position))
		{
			return;
		}
		Scroll(_firstRow + (button.ButtonIndex == MouseButton.WheelUp ? -1 : 1));
		GetViewport().SetInputAsHandled();
	}

	/// <summary>The window's picture is the country's own where the install has one.</summary>
	private void ShowSkin()
	{
		string file = SkinFolder + _player.Tag + ".dds";
		if (_window?.TryFindIcon("bg_countryskin") is { } icon && _context.Textures.Exists(file) && _context.Textures.LoadFromGamePath(file) is { } skin)
		{
			icon.ShowPicture(skin);
		}
	}

	private void ShowPage(int page)
	{
		_page = page;
		_firstRow = 0;
		_shown = new CLedgerPages(_simulation.State, _player, _context.Localisation.Localise).Build(page);
		if (_sorts.TryGetValue(page, out (int Column, bool Ascending) sort))
		{
			_shown.Sort(sort.Column, sort.Ascending);
		}
		if (_header is not null)
		{
			_header.Text = _shown.Title;
		}
		if (_pageNumber is not null)
		{
			_pageNumber.Text = (page + 1).ToString(CultureInfo.InvariantCulture);
		}
		if (_overlay is not null)
		{
			_overlay.Visible = _shown.Pies is null;
		}
		_version++;
		if (SceneDraws)
		{
			return;
		}
		MakeScrollbar();
		Redraw();
	}

	private void Redraw()
	{
		_content?.QueueFree();
		_content = null;
		if (_window is null || _shown is null)
		{
			return;
		}
		_content = new Control { MouseFilter = MouseFilterEnum.Ignore };
		_content.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_window.AddChild(_content);
		if (_scrollbar is not null)
		{
			_window.MoveChild(_scrollbar, -1);
		}
		if (_shown.Pies is { } pies)
		{
			DrawPies(pies);
		}
		else
		{
			DrawTable(_shown);
		}
	}

	private void DrawTable(CLedgerPage page)
	{
		for (int column = 0; column < page.Columns.Count; column++)
		{
			DrawHeader(page.Columns[column], column, page.Spans[column]);
		}
		int last = Math.Min(page.Rows.Count, _firstRow + VisibleRows);
		for (int row = _firstRow; row < last; row++)
		{
			DrawRow(page, page.Rows[row], TableTop + RowsTop + RowHeight * (row - _firstRow));
		}
	}

	/// <summary>A column's head: its icon, then its words after the icon, either of which may be missing.</summary>
	private void DrawHeader(CLedgerColumn column, int index, (int Left, int Right) span)
	{
		float width = span.Right - span.Left;
		var area = new Control { Position = new Vector2(TableLeft + span.Left, TableTop), Size = new Vector2(width, RowHeight), MouseFilter = MouseFilterEnum.Stop };
		_content!.AddChild(area);
		float after = 0f;
		if (column.Icon is { } icon && _context.Types.Find(icon) is CGuiIconType type)
		{
			var picture = new CGuiIcon();
			picture.Initialise(type, _context);
			// An icon takes the mouse itself: left so, a click on it would never reach the header under it.
			picture.MouseFilter = MouseFilterEnum.Ignore;
			area.AddChild(picture);
			picture.Position = Vector2.Zero;
			after = picture.Size.X;
		}
		if (column.Header.Length > 0 && Text("TableHeaderText", column.Header, width) is { } text)
		{
			area.AddChild(text);
			text.Position = new Vector2(after, 0f);
		}
		area.GuiInput += input =>
		{
			if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
			{
				SortBy(index);
			}
		};
	}

	private void DrawRow(CLedgerPage page, CLedgerRow row, float y)
	{
		float right = TableLeft;
		for (int column = 0; column < page.Columns.Count && column < row.Cells.Count; column++)
		{
			CLedgerCell cell = row.Cells[column];
			(int left, int end) = page.Spans[column];
			right = Math.Max(right, TableLeft + end);
			if (Text("TableItemText", cell.Text, end - left) is not { } text)
			{
				continue;
			}
			_content!.AddChild(text);
			text.Position = new Vector2(TableLeft + left, y);
			if (cell.Tooltip is { } tooltip)
			{
				text.MouseFilter = MouseFilterEnum.Pass;
				text.Tooltip = () => new CTooltip { Text = tooltip };
			}
		}
		if (row.Unit is { } unit)
		{
			var area = new Control { Position = new Vector2(TableLeft, y), Size = new Vector2(right - TableLeft, RowHeight), MouseFilter = MouseFilterEnum.Stop };
			_content!.AddChild(area);
			area.GuiInput += input =>
			{
				if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
				{
					UnitChosen?.Invoke(unit);
					SetClosed();
				}
			};
		}
	}

	private CGuiTextBox? Text(string typeName, string text, float width)
	{
		if (_context.Types.Find(typeName) is not CGuiTextBoxType type)
		{
			return null;
		}
		var box = new CGuiTextBox();
		box.Initialise(type, _context);
		box.Size = new Vector2(width, RowHeight);
		box.LaidOutWidth = width;
		box.Text = text;
		return box;
	}

	/// <summary>A click on a header sorts by that column, the second time the other way; each page keeps its own.</summary>
	private void SortBy(int column)
	{
		bool ascending = !_sorts.TryGetValue(_page, out (int Column, bool Ascending) sort) || sort.Column != column || !sort.Ascending;
		_sorts[_page] = (column, ascending);
		_shown?.Sort(column, ascending);
		_firstRow = 0;
		_version++;
		if (SceneDraws)
		{
			return;
		}
		ShowScrollbarAt();
		Redraw();
	}

	private int Unseen => _shown is null ? 0 : Math.Max(0, _shown.Rows.Count - VisibleRows);

	private void Scroll(int first)
	{
		int to = Math.Clamp(first, 0, Unseen);
		if (to != _firstRow)
		{
			_firstRow = to;
			ShowScrollbarAt();
			Redraw();
		}
	}

	/// <summary>The bar is made once for a page, so that dragging its knob outlives the rows being drawn again.</summary>
	private void MakeScrollbar()
	{
		_scrollbar?.QueueFree();
		_scrollbar = null;
		if (Unseen == 0 || _window is null || _context.Types.FindScrollbar("standardlistbox_slider") is not { } type)
		{
			return;
		}
		_scrollbar = new CGuiScrollbar();
		_scrollbar.Initialise(type, _context, RowHeight * VisibleRows);
		_window.AddChild(_scrollbar);
		_scrollbar.Position = new Vector2(ScrollbarLeft, ScrollbarTop);
		_scrollbar.Moved += value => Scroll(Mathf.RoundToInt((1f - value.Raw / (float)CFixedPoint.Scale) * Unseen));
		ShowScrollbarAt();
	}

	/// <summary>A bar that runs up and down has its greatest value at the top, as a list's has.</summary>
	private void ShowScrollbarAt()
	{
		if (_scrollbar is { Held: false } && Unseen > 0)
		{
			_scrollbar.Value = new CFixedPoint((long)((1f - _firstRow / (float)Unseen) * CFixedPoint.Scale));
		}
	}

	/// <summary>A position of the interface files by its name, or none where no file has it.</summary>
	private System.Numerics.Vector2? Place(string name) =>
		_context.Types.FindPosition(name) is { } type ? new System.Numerics.Vector2(type.Position.X, type.Position.Y) : null;

	/// <summary>
	/// The four pies, each measured from the screen's middle less its own offset, as the original places them - so they
	/// keep to the window wherever a mod's file stands it (<c>statistics.md</c>, section 4).
	/// </summary>
	private void DrawPies(IReadOnlyList<CLedgerPie> pies)
	{
		// The screen's middle in the window's own terms.
		Vector2 centre = (Size / 2f - _window!.Position) / _window.Scale;
		var middle = new System.Numerics.Vector2(centre.X, centre.Y);
		System.Numerics.Vector2 size = (Place("pie_LR") ?? new System.Numerics.Vector2(270f, 100f)) - (Place("pie_UL") ?? new System.Numerics.Vector2(200f, 30f));
		for (int index = 0; index < pies.Count && index < PieOffsets.Length; index++)
		{
			DrawPie(pies[index], CLedgerPiePlacement.Point(middle, Place(PieOffsets[index]) ?? System.Numerics.Vector2.Zero), size);
		}
	}

	private void DrawPie(CLedgerPie pie, System.Numerics.Vector2 point, System.Numerics.Vector2 size)
	{
		if (PieText("pie_heading", pie.Heading) is { } heading)
		{
			_content!.AddChild(heading);
			heading.Position = CLedgerPiePlacement.Heading(point, Place("pie_header_offset")).ToGodot();
		}
		if (pie.Slices.Count == 0)
		{
			if (CGuiWindow.CreateEntry(_context, "no_pie_data_window") is { } none)
			{
				_content!.AddChild(none);
				none.Position = point.ToGodot();
			}
			return;
		}
		var chart = new CLedgerPieChart { MouseFilter = MouseFilterEnum.Ignore };
		chart.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_content!.AddChild(chart);
		chart.Show(pie.Slices, CLedgerPiePlacement.Middle(point, size).ToGodot(), size.ToGodot());
		System.Numerics.Vector2? textOffset = Place("pie_text_offset");
		System.Numerics.Vector2? lineOffset = Place("pie_line_offset");
		System.Numerics.Vector2? lineOffsetTwo = Place("pie_line_offset_two");
		// Each label a line of the file's own height under the one before.
		float step = _context.Types.Find("pie_text") is CGuiTextBoxType { MaxHeight: > 0 } labelType ? labelType.MaxHeight : 0f;
		float run = 0f;
		foreach (CLedgerSlice slice in pie.Slices)
		{
			if (PieText("pie_text", slice.Label) is { } text)
			{
				_content!.AddChild(text);
				text.Position = CLedgerPiePlacement.Label(point, size, textOffset, run).ToGodot();
			}
			(System.Numerics.Vector2 from, System.Numerics.Vector2 to) = CLedgerPiePlacement.Bar(point, size, lineOffset, lineOffsetTwo, run);
			chart.AddBar(from.ToGodot(), to.ToGodot(), slice.Colour.ToGodot());
			run += step;
		}
	}

	/// <summary>A text of a pie in its file's type, as wide and as high as the type says.</summary>
	private CGuiTextBox? PieText(string typeName, string text)
	{
		if (_context.Types.Find(typeName) is not CGuiTextBoxType type)
		{
			return null;
		}
		var box = new CGuiTextBox();
		box.Initialise(type, _context);
		if (type.MaxWidth > 0)
		{
			box.Size = new Vector2(type.MaxWidth, type.MaxHeight > 0 ? type.MaxHeight : RowHeight);
			box.LaidOutWidth = type.MaxWidth;
		}
		box.Text = text;
		return box;
	}

	private const string DrawsMeta = "openhoi_draws";
	private int _version;
	private int _given = -1;
	private Godot.Collections.Dictionary? _data;
	private readonly Dictionary<string, Texture2D?> _icons = new();

	/// <summary>
	/// Whether the window's scene draws the pages itself - its root carrying the meta <c>openhoi_draws</c>, true - so the
	/// screen makes none of its tables' and pies' nodes and offers each page to the scene as data instead
	/// (<c>docs/mechanics/frontendlook.md</c>, section 10).
	/// </summary>
	private bool SceneDraws => _window?.Scene is Node scene && scene.HasMeta(DrawsMeta) && scene.GetMeta(DrawsMeta).AsBool();

	/// <summary>For a mod's scene: a count that moves on whenever the page shown or its order changes.</summary>
	public int PageVersion => _version;

	/// <summary>
	/// For a mod's scene: the page shown, as data - its <c>title</c>, <c>page</c>, <c>count</c> of pages, the player's
	/// <c>player</c> name; on a table its <c>columns</c> (each <c>header</c>, <c>left</c> and <c>right</c> of the file's
	/// spans, <c>numeric</c>, and its <c>icon</c> picture with <c>frames</c> and <c>frame</c> where it has one),
	/// <c>sort_column</c> and <c>sort_ascending</c> (-1 where unsorted), <c>rows</c> (each its cells' texts),
	/// <c>tips</c> (a cell's tooltip by row times 64 plus column) and <c>units</c> (1 for a row that chooses a unit); on a
	/// pie page its <c>pies</c>, each a <c>heading</c> and its <c>slices</c>, each <c>label</c>, <c>percent</c> and
	/// <c>colour</c>. Made once a page.
	/// </summary>
	public Godot.Collections.Dictionary Page()
	{
		if (_data is not null && _given == _version)
		{
			return _data;
		}
		_given = _version;
		var data = new Godot.Collections.Dictionary
		{
			["page"] = _page,
			["count"] = CLedgerPages.Count,
			["player"] = _player.Name,
		};
		_data = data;
		if (_shown is not { } page)
		{
			return data;
		}
		data["title"] = page.Title;
		if (page.Pies is { } pies)
		{
			var made = new Godot.Collections.Array();
			foreach (CLedgerPie pie in pies)
			{
				var slices = new Godot.Collections.Array();
				foreach (CLedgerSlice slice in pie.Slices)
				{
					slices.Add(new Godot.Collections.Dictionary { ["label"] = slice.Label, ["percent"] = slice.Percent, ["colour"] = slice.Colour.ToGodot() });
				}
				made.Add(new Godot.Collections.Dictionary { ["heading"] = pie.Heading, ["slices"] = slices });
			}
			data["pies"] = made;
			return data;
		}
		var columns = new Godot.Collections.Array();
		for (int column = 0; column < page.Columns.Count; column++)
		{
			CLedgerColumn head = page.Columns[column];
			(int left, int right) = column < page.Spans.Count ? page.Spans[column] : (0, 0);
			bool numeric = page.Rows.Count > 0 && page.Rows.All(row => column >= row.Cells.Count || row.Cells[column].Text.Length == 0
				|| row.Cells[column].SortInt is not null || row.Cells[column].SortFloat is not null);
			var made = new Godot.Collections.Dictionary { ["header"] = head.Header, ["left"] = left, ["right"] = right, ["numeric"] = numeric };
			if (head.Icon is { } icon && Icon(icon, out int frames, out int frame) is { } picture)
			{
				made["icon"] = picture;
				made["frames"] = frames;
				made["frame"] = frame;
			}
			columns.Add(made);
		}
		data["columns"] = columns;
		bool sorted = _sorts.TryGetValue(_page, out (int Column, bool Ascending) sort);
		data["sort_column"] = sorted ? sort.Column : -1;
		data["sort_ascending"] = sorted && sort.Ascending;
		var rows = new Godot.Collections.Array();
		var tips = new Godot.Collections.Dictionary();
		var units = new int[page.Rows.Count];
		for (int index = 0; index < page.Rows.Count; index++)
		{
			CLedgerRow row = page.Rows[index];
			var cells = new string[row.Cells.Count];
			for (int column = 0; column < row.Cells.Count; column++)
			{
				cells[column] = row.Cells[column].Text;
				if (row.Cells[column].Tooltip is { } tip)
				{
					tips[index * 64 + column] = tip;
				}
			}
			rows.Add(cells);
			units[index] = row.Unit is null ? 0 : 1;
		}
		data["rows"] = rows;
		data["tips"] = tips;
		data["units"] = units;
		return data;
	}

	/// <summary>A column's icon by its type's name: the picture of its sprite, its frames and the frame it shows.</summary>
	private Texture2D? Icon(string name, out int frames, out int frame)
	{
		frames = 1;
		frame = 1;
		if (_context.Types.Find(name) is not CGuiIconType type || _context.Sprites.Find(type.Sprite) is not { } sprite)
		{
			return null;
		}
		frames = Math.Max(1, sprite.FrameCount);
		frame = type.Frame < 1 ? 1 : type.Frame;
		if (!_icons.TryGetValue(name, out Texture2D? picture))
		{
			picture = _context.Textures.Load(sprite);
			_icons[name] = picture;
		}
		return picture;
	}

	/// <summary>For a mod's scene: every page's title, in order, without the pages being made.</summary>
	public Godot.Collections.Array Titles()
	{
		var pages = new CLedgerPages(_simulation.State, _player, _context.Localisation.Localise);
		var titles = new Godot.Collections.Array();
		for (int page = 0; page < CLedgerPages.Count; page++)
		{
			titles.Add(pages.Title(page));
		}
		return titles;
	}

	/// <summary>For a mod's scene: a page shown, as the page keys show one.</summary>
	public void Show(int page)
	{
		if (page >= 0 && page < CLedgerPages.Count && IsOpen)
		{
			ShowPage(page);
		}
	}

	/// <summary>For a mod's scene: the table sorted by a column, as a press of its header sorts it.</summary>
	public void Sort(int column) => SortBy(column);

	/// <summary>For a mod's scene: a row's unit chosen, as a press of a leader's row chooses it; nothing for a row with none.</summary>
	public void ChooseRow(int row)
	{
		if (_shown is { } page && row >= 0 && row < page.Rows.Count && page.Rows[row].Unit is { } unit)
		{
			UnitChosen?.Invoke(unit);
			SetClosed();
		}
	}

	/// <summary>For a mod's scene: the screen shut, as its close key shuts it.</summary>
	public void Close() => Shut();

	/// <summary>Whether a mod's scene draws the pages (made here, where they were not yet).</summary>
	public bool DrawnByScene
	{
		get
		{
			Make();
			return SceneDraws;
		}
	}

	/// <summary>
	/// The window shown at a page, quietly, behind the loading screen, so that its scene lays out and draws a table and the
	/// pies once before the player first opens it (<c>CSession.PrepareMapModes</c>); and hidden again, back at its first page,
	/// the game's pause not touched.
	/// </summary>
	public void DrawUnseen(bool shown, int page = 0)
	{
		if (_window is null)
		{
			return;
		}
		if (shown)
		{
			_window.ShowQuietly(true);
			ShowPage(page);
			return;
		}
		_window.ShowQuietly(false);
		_page = 0;
		_shown = null;
	}
}
