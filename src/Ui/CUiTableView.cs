using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Motion;
using OpenHOI3.Interface.Ui.Shapes;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tables;
using OpenHOI3.Interface.Ui.Tokens;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>
/// A declared <c>table</c> on the client (<c>docs/mechanics/uilanguage.md</c>, section 10.2): the heads over the rows, each
/// drawn in the mod's styles, the columns laid by what they hold (<see cref="CUiTableColumns"/>). A row is drawn once as it
/// comes into view and moved after that; the wheel and the rail glide it. Where its declaration has it moved <c>across</c> and its columns
/// are wider than it, the first stays and the others go by under a rail of their own at its foot, or the wheel with Shift: each row is then
/// two lines, its ground with its name, and its cells, those in sight and some way past them. Rows are drawn for so long a frame
/// (<see cref="Budget"/>) and the rest in the next. It stands at rest while nothing is over it.
/// </summary>
public partial class CUiTableView : Control, IUiMoving, IUiTips
{
	private static readonly IReadOnlySet<string> NoStates = new HashSet<string>();

	private readonly CUiClient _client;
	private readonly CUiScrollPane _pane;
	private readonly Control _content = new() { Name = "content", MouseFilter = MouseFilterEnum.Ignore };
	private readonly Control _rows = new() { Name = "rows", ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
	private readonly CUiTableLine _heads = new() { Name = "heads" };
	private readonly List<CUiTableLine> _lines = new();
	private readonly CUiScrollPane _side;
	private readonly Control _cells = new() { Name = "cells", ClipContents = true, MouseFilter = MouseFilterEnum.Ignore, Visible = false };
	private readonly Control _cellHeads = new() { Name = "cell_heads", ClipContents = true, MouseFilter = MouseFilterEnum.Ignore, Visible = false };
	private readonly CUiTableLine _headLine = new() { Name = "heads" };
	private readonly List<CUiTableLine> _cellLines = new();
	private readonly CUiTreeNode _sheet;
	private readonly CUiTreeNode _ground;
	private readonly CUiTree _groundTree;
	private readonly Dictionary<(string Style, int States), CUiComputedStyle> _faces = new();
	private CUiTableData? _data;
	private CUiProps _props = CUiProps.Empty;
	private CUiRail? _rail;
	private CUiRail? _sideRail;
	private IReadOnlyList<CUiTableWants>? _wants;
	private IReadOnlyList<(double Left, double Right)> _spans = Array.Empty<(double, double)>();
	private bool _dense;
	private bool _stale = true;
	private bool _headsStale = true;
	/// <summary>From one row to the next, and what of it is kept between two.</summary>
	private double _row = 32;
	private double _gap;

	/// <summary>Where the columns that are moved across begin; nought where none are.</summary>
	private double _pinned;
	private double _head = 36;
	/// <summary>How long a frame draws rows, in milliseconds: a table newly shown comes in over some frames rather than holding one.</summary>
	private const double Budget = 4;

	/// <summary>The columns that are moved across are drawn from here to here, as far as their left edges go.</summary>
	private (double From, double To) _drawn;

	private int _overRow = -1;
	private int _overColumn = -1;
	private int _overHead = -1;
	private CUiAnimationPlay.Spec? _enter;
	private double _enterSince = -1;

	public CUiTableView(CUiClient client, string name)
	{
		_client = client;
		Name = "UiTable_" + name;
		MouseFilter = MouseFilterEnum.Stop;
		_pane = new CUiScrollPane(Wanted);
		_side = new CUiScrollPane(Wanted) { Notch = 160 };
		AddChild(_content);
		_content.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_content.AddChild(_rows);
		_content.AddChild(_cells);
		_content.AddChild(_heads);
		_content.AddChild(_cellHeads);
		_cellHeads.AddChild(_headLine);
		_ground = new CUiTreeNode(client.Set.Registry.Kinds["free"], CUiProps.Empty, "", 0, Array.Empty<Content.Ui.CUiWhen>());
		_sheet = new CUiTreeNode(client.Set.Registry.Kinds["free"], CUiProps.Empty, "", 0, Array.Empty<Content.Ui.CUiWhen>());
		_sheet.Children.Add(_ground);
		_groundTree = CUiTree.Of(name, _sheet);
	}

	private CUiLook Look => _client.Look.On(Ground);

	/// <summary>The theme's ground it stands on (section 8.6), told by the surface it belongs to; empty for the theme's own.</summary>
	public string Ground { get; set; } = "";

	/// <summary>What it shows from here on: laid out by what it holds, from its top where it is another table.</summary>
	public void Show(CUiTableData? data)
	{
		_data = data;
		_wants = null;
		_faces.Clear();                                     // which way it is sorted is in a head's face
		_stale = true;
		if (data is null || data.FromTop)
		{
			_pane.Place.To(0, eased: false);
			_side.Place.To(0, eased: false);
			_enterSince = CUiAnimator.Now;
		}
		(_overRow, _overColumn, _overHead) = (-1, -1, -1);
		Wanted();
	}

	/// <summary>Its declaration's keys, under the look as it is now.</summary>
	public void Style(CUiProps props)
	{
		_props = props;
		_gap = Length("gap", 0);
		_row = Math.Max(1, Length("row", 32)) + _gap;
		_head = Length("head", 36);
		_pane.Notch = _row * 3;
		_enter = CUiAnimationPlay.Read(props.Get("enter"), Look);
		_faces.Clear();
		_wants = null;
		_stale = true;
		if (_rail is not null)
		{
			_rail.Ground = _sideRail!.Ground = Ground;
		}
		if (props.Get("rail") is { } rail)
		{
			if (_rail is null)
			{
				_rail = new CUiRail(_client, _pane);
				_sideRail = new CUiRail(_client, _side) { Across = true };
				AddChild(_rail);
				AddChild(_sideRail);
			}
			CUiRailRoom written = CUiRailRoom.Of(rail, Look);
			_rail.Style(written.Track, written.Thumb);
			_sideRail!.Style(written.Track, written.Thumb);
		}
		else if (_rail is not null)
		{
			_rail.LetGo();                                  // the look before had one
			_sideRail!.LetGo();
			_rail = _sideRail = null;
		}
		Wanted();
	}

	private double Length(string key, double fallback) => _props.Get(key) is { } value ? Look.NumberOf(value) : fallback;

	private void Wanted()
	{
		if (IsInsideTree())
		{
			_client.Animator(this).Want(this);
		}
	}

	public override void _EnterTree()
	{
		_stale = true;                                      // its lines' painters went with the tree
		Wanted();
	}

	public override void _Notification(int what)
	{
		if (what == NotificationMouseExit)
		{
			Over(-1, -1, -1);
		}
		else if (what == NotificationResized || (what == NotificationVisibilityChanged && IsVisibleInTree()))
		{
			_stale |= what == NotificationResized;
			Wanted();
		}
	}

	// ---- drawn -----------------------------------------------------------------------------------------------------

	public bool Resolve(double now)
	{
		if (!IsVisibleInTree() || Size.X <= 0f || Size.Y <= 0f)
		{
			return false;
		}
		if (_stale)
		{
			LayOut();
		}
		bool moving = Glide(_pane, now);
		moving |= Glide(_side, now);
		float aside = _pinned > 0 ? (float)-_side.Place.At : 0f;
		if (_pinned > 0 && (_side.Place.At < _drawn.From || _side.Place.At + _cells.Size.X > _drawn.To))
		{
			_drawn = (_side.Place.At - _cells.Size.X / 2, _side.Place.At + _cells.Size.X * 1.5);
			_headsStale = true;
			foreach (CUiTableLine line in _lines)
			{
				line.Refresh = true;
			}
		}
		int count = _data?.Rows.Count ?? 0;
		int first = (int)Math.Floor(_pane.Place.At / _row);
		long began = System.Diagnostics.Stopwatch.GetTimestamp();
		bool any = false, waits = false;
		for (int row = first; row < first + _lines.Count; row++)
		{
			// A row keeps its line for as long as it is in view.
			int i = (row % _lines.Count + _lines.Count) % _lines.Count;
			CUiTableLine line = _lines[i], cells = _cellLines[i];
			if (row < 0 || row >= count)
			{
				line.Visible = cells.Visible = false;
				line.Row = -1;
				continue;
			}
			if (line.Row != row || line.Refresh)
			{
				if (any && System.Diagnostics.Stopwatch.GetElapsedTime(began).TotalMilliseconds > Budget)
				{
					waits = true;
					line.Visible = cells.Visible = line.Row == row;       // another row's words stand nowhere
				}
				else
				{
					any = true;
					(line.Row, line.Refresh) = (row, false);
					PaintRow(line, cells, row);
					line.Visible = cells.Visible = true;
				}
			}
			line.Position = new Vector2(0f, (float)(row * _row - _pane.Place.At));
			cells.Position = new Vector2(aside, line.Position.Y);
		}
		_headLine.Position = new Vector2(aside, 0f);
		if (_headsStale)
		{
			_headsStale = false;
			PaintHeads();
		}
		return Enter(now) || moving || waits;
	}

	private CUiTableLaid Columns(float room) => CUiTableColumns.Lay(_wants!, new CUiTableRoom(room, Length("least_names", 170), Length("least_words", 96))
	{
		MostNames = Length("most_names", double.PositiveInfinity), MostWords = Length("most_words", double.PositiveInfinity),
		MostFigures = Length("most_figures", 0), After = Length("after", 0), Across = _props.Get("across")?.IsTrue == true,
		Between = _props.Text("justify") == "between",
	});

	private void LayOut()
	{
		_stale = false;
		_headsStale = true;
		CUiRailRoom rail = _props.Get("rail") is { } written ? CUiRailRoom.Of(written, Look) : default;
		(double wide, double strip) = (rail.Width, rail.Strip);
		float high = (float)Math.Max(1, Size.Y - _head);
		double length = Math.Max(0, (_data?.Rows.Count ?? 0) * _row - _gap);
		// The rail's strip is kept free only where there are more rows than show; a rail at its foot may be what hides the last of them.
		float room = (float)Math.Max(1, Size.X - (length > high ? strip : 0));
		_wants ??= Measured();
		CUiTableLaid laid = Columns(room);
		if (laid.Width > room + 0.5 && length <= high && length > high - strip)
		{
			room = (float)Math.Max(1, Size.X - strip);
			laid = Columns(room);
		}
		(_spans, _dense) = (laid.Spans, laid.Dense);
		// Wider than its room, all but the first are moved across over a rail at its foot; narrower, its rows end where its columns do.
		bool across = laid.Width > room + 0.5 && _spans.Count > 1;
		_pinned = across ? _spans[0].Right : 0;
		high = across ? (float)Math.Max(1, high - strip) : high;
		float shown = across ? room : (float)Math.Min(room, Math.Ceiling(laid.Width));
		_rows.Position = new Vector2(0f, (float)_head);
		_rows.Size = new Vector2(shown, high);
		_heads.Size = new Vector2(shown, (float)_head);
		_cells.Visible = _cellHeads.Visible = across;
		_cells.Position = new Vector2((float)_pinned, (float)_head);
		_cells.Size = new Vector2((float)Math.Max(0, room - _pinned), high);
		_cellHeads.Position = new Vector2((float)_pinned, 0f);
		_cellHeads.Size = new Vector2(_cells.Size.X, (float)_head);
		_headLine.Size = new Vector2((float)Math.Max(0, laid.Width - _pinned), (float)_head);
		_rail?.Stand(new Rect2(shown + (float)(strip - wide), (float)_head, (float)wide, high));
		_sideRail?.Stand(new Rect2((float)_pinned, Size.Y - (float)wide, (float)Math.Max(1, room - _pinned), (float)wide));
		_pane.Place.Laid(high, length);
		_pane.Moved();
		_side.Place.Laid(across ? room - _pinned : 1, across ? laid.Width - _pinned : 1);
		_side.Moved();
		_drawn = (0, -1);
		int lines = (int)Math.Ceiling(high / _row) + 1;
		while (_lines.Count < lines)
		{
			var line = new CUiTableLine();
			_lines.Add(line);
			_rows.AddChild(line);
			var cells = new CUiTableLine();
			_cellLines.Add(cells);
			_cells.AddChild(cells);
		}
		while (_lines.Count > lines)
		{
			_lines[^1].QueueFree();
			_lines.RemoveAt(_lines.Count - 1);
			_cellLines[^1].QueueFree();
			_cellLines.RemoveAt(_cellLines.Count - 1);
		}
		for (int i = 0; i < _lines.Count; i++)
		{
			_lines[i].Row = -1;
			_lines[i].Size = new Vector2(shown, (float)(_row - _gap));
			_cellLines[i].Size = new Vector2(_headLine.Size.X, (float)(_row - _gap));
		}
	}

	private bool Glide(CUiScrollPane pane, double now)
	{
		if (pane.Place.Arrived && !pane.Dirty)
		{
			pane.Since = null;
			return false;
		}
		pane.Place.Step(Look.Still ? double.PositiveInfinity : now - (pane.Since ?? now - 1.0 / 60));
		bool arrived = pane.Place.Arrived;
		pane.Since = arrived ? null : now;
		pane.Dirty = false;
		pane.Moved();
		return !arrived;
	}

	/// <summary>A table newly given comes in as its <c>enter</c> says.</summary>
	private bool Enter(double now)
	{
		if (_enterSince < 0)
		{
			return false;
		}
		CUiAnimFrame frame = _enter is null ? CUiAnimFrame.Rest
			: CUiAnimationPlay.Sample(_enter, now - _enterSince, new CUiRect(0, 0, Size.X, Size.Y), Look);
		_content.Position = new Vector2((float)frame.Dx, (float)frame.Dy);
		_content.Modulate = new Color(1f, 1f, 1f, (float)frame.Opacity);
		if (_enter is null || frame.Ended)
		{
			_enterSince = -1;
			return false;
		}
		return true;
	}

	/// <summary>What each column wants: its longest cell's width - by its letters, one measured and not every row - and its head's.</summary>
	private IReadOnlyList<CUiTableWants> Measured()
	{
		if (_data is not { } data)
		{
			return Array.Empty<CUiTableWants>();
		}
		double pad = Length("cell_pad", 8), dense = Length("dense", 2), picture = Length("picture", 24);
		CUiTextStyle heads = Face("head_style", 0).Text;
		var wants = new CUiTableWants[data.Columns.Count];
		for (int column = 0; column < wants.Length; column++)
		{
			CUiTableColumn head = data.Columns[column];
			string longest = "";
			foreach (CUiTableRow row in data.Rows)
			{
				if (column < row.Cells.Count && row.Cells[column].Length > longest.Length)
				{
					longest = row.Cells[column];
				}
			}
			CUiTextStyle cells = Words(column, 0);
			double headWide = (head.Head.Length > 0 ? Wide(head.Head, heads, heads.Size) + 2 * pad : 0) + (head.Sprite.Length > 0 ? picture + pad : 0);
			wants[column] = new CUiTableWants(head.Figures, Wide(longest, cells, cells.Size) + 2 * pad,
				Wide(longest, cells, cells.Size - dense) + 1.5 * pad, Math.Max(headWide + (column == data.SortedBy ? WayWide : 0), 4 * pad));
		}
		return wants;
	}

	private double Wide(string text, CUiTextStyle style, double size)
	{
		string plain = CColouredText.Strip(text);
		return plain.Length == 0 ? 0 : _client.Measure.Measure(style.Upper ? plain.ToUpperInvariant() : plain, style, size, 0, EUiMeasureMode.Unbounded).Width;
	}

	/// <summary>The room at a head's right for the sign of which way the rows are sorted by it.</summary>
	private const double WayWide = 14;

	private const int Odd = 1, Hovered = 2, Chosen = 4;

	/// <summary>A style of its declaration's by the states of what is drawn in it, worked out once.</summary>
	private CUiComputedStyle Face(string key, int states, string fallback = "")
	{
		string name = _props.Text(key, fallback);
		if (!_faces.TryGetValue((name, states), out CUiComputedStyle? face))
		{
			var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			var conditions = new CUiConditionSet(Look);
			void In(int state, string word)
			{
				if ((states & state) != 0)
				{
					set.Add(word);
					conditions.With("", word);
				}
			}
			In(Odd, "odd");
			In(Hovered, "hover");
			In(Chosen, "chosen");
			conditions.Facts["sort_reversed"] = _data?.Ascending == true ? "no" : "yes";
			var sheet = new CUiStyleSheet(Look, null, _client.StyleChains);
			// A cell's words lie on its row, and on the ground its row's style begins.
			_ground.Ground = Look.HasGrounds && key is ("names" or "words" or "figures") && _props.Has("row_style") ? sheet.GroundOf(_props.Text("row_style")) : "";
			face = sheet.Compute(name, set, conditions, _ground);
			_faces[(name, states)] = face;
		}
		return face;
	}

	private CUiTextStyle Words(int column, int states) =>
		Face(_data!.Columns[column].Figures ? "figures" : column == 0 && _data.FirstNames ? "names" : "words", states).Text;

	/// <param name="cells">What the cells that are moved across are drawn in, where any are: all but the first then.</param>
	private void PaintRow(CUiTableLine line, CUiTableLine cells, int index)
	{
		CUiTableRow row = _data!.Rows[index];
		int states = (index % 2 == 0 ? Odd : 0) | (index == _overRow ? Hovered : 0) | (row.Marked ? Chosen : 0);
		List<CUiDrawCommand> commands = new(), moved = new();
		PaintPlate(commands, Face(row.Presses && _props.Has("press_style") ? "press_style" : "row_style", states & ~(index == _overRow ? 0 : Hovered)), new CUiRect(0, 0, line.Size.X, _row - _gap));
		double smaller = _dense ? Length("dense", 2) : 0;
		for (int column = 0; column < _spans.Count && column < row.Cells.Count; column++)
		{
			if (!IsDrawn(column))
			{
				continue;
			}
			Write(IsMoved(column) ? moved : commands, row.Cells[column], CellRoom(column), Words(column, states), smaller,
				_data.Columns[column].Figures);
		}
		line.Painter(_client).Paint(CUiCanvasPlan.Build(commands));
		if (_pinned > 0)
		{
			cells.Painter(_client).Paint(CUiCanvasPlan.Build(moved));
		}
	}

	private bool IsMoved(int column) => _pinned > 0 && column > 0;

	/// <summary>Whether a column is near enough to what shows to be drawn: of a hundred moved across the most are not.</summary>
	private bool IsDrawn(int column) => !IsMoved(column) || (_spans[column].Right - _pinned > _drawn.From && _spans[column].Left - _pinned < _drawn.To);

	/// <summary>How far left of its place on the table a column is drawn: on the line it stands in, that begins where the first ends.</summary>
	private double Moved(int column) => IsMoved(column) ? _pinned : 0;

	/// <summary>The same as it is seen, with how far the columns have been moved.</summary>
	private double SeenLeft(int column) => _spans[column].Left - (IsMoved(column) ? _side.Place.At : 0);

	private void PaintHeads()
	{
		List<CUiDrawCommand> fixedOnes = new(), moved = new();
		IReadOnlyList<CUiTableColumn> columns = _data?.Columns ?? Array.Empty<CUiTableColumn>();
		double pad = Length("cell_pad", 8), size = Length("picture", 24);
		for (int column = 0; column < _spans.Count && column < columns.Count; column++)
		{
			if (!IsDrawn(column))
			{
				continue;
			}
			CUiTableColumn head = columns[column];
			bool sorted = column == _data!.SortedBy;
			CUiComputedStyle face = Face("head_style", (column == _overHead ? Hovered : 0) | (sorted ? Chosen : 0));
			double left = _spans[column].Left - Moved(column), right = _spans[column].Right - Moved(column);
			List<CUiDrawCommand> commands = IsMoved(column) ? moved : fixedOnes;
			// Where the columns stand apart its ground runs on to the next one's: the heads are one strip.
			double ground = column + 1 < _spans.Count && column + 1 < columns.Count && IsMoved(column + 1) == IsMoved(column)
				? Math.Max(right, _spans[column + 1].Left - Moved(column + 1)) : right;
			PaintPlate(commands, face, new CUiRect(left, 0, ground - left, _head));
			// Which way it is sorted is drawn at a head's right.
			(double from, double to) = HeadRoom(head, column);
			if (head.Sprite.Length > 0)
			{
				var box = new CUiRect(head.Figures && head.Head.Length == 0 ? to - size : left + pad, (_head - size) / 2, size, size);
				if (Drawer(face, box).Picture(_ground.Id, head.Sprite, "", head.Frame, "contain", (head.Figures && head.Head.Length == 0 ? 1 : 0, 0.5), null, null, box,
					CUiShape.Rectangle, face.Text.Colour.A) is { } picture)
				{
					commands.Add(picture);
				}
			}
			bool toTheRight = head.Figures && head.Sprite.Length == 0;
			Write(commands, head.Head, new CUiRect(from, 0, Math.Max(0, to - from), _head), face.Text, 0, toTheRight);
			if (sorted && _props.Has("sort_style"))
			{
				// Right behind the words, wherever in the column those end: beside the next head it read as that one's.
				double ends = toTheRight ? to : Math.Min(to, from + Wide(head.Head, face.Text, face.Text.Size));
				PaintPlate(commands, Face("sort_style", Chosen), new CUiRect(ends + 2, 0, WayWide, _head));
			}
		}
		_heads.Painter(_client).Paint(CUiCanvasPlan.Build(fixedOnes));
		if (_pinned > 0)
		{
			_headLine.Painter(_client).Paint(CUiCanvasPlan.Build(moved));
		}
	}

	/// <summary>The room kept after a column of figures that one of words follows.</summary>
	private double After(int column) => _wants is { } wants && CUiTableColumns.FollowedByWords(wants, column) ? Length("after", 0) : 0;

	/// <summary>Where a column's cells write, in a row.</summary>
	private CUiRect CellRoom(int column)
	{
		double left = _spans[column].Left - Moved(column), right = _spans[column].Right - Moved(column) - After(column), pad = Length("cell_pad", 8);
		return new CUiRect(left + pad, 0, Math.Max(0, right - left - 1.5 * pad), _row - _gap);
	}

	/// <summary>Where a column's head writes: between its picture and the sign of which way the rows are sorted.</summary>
	private (double From, double To) HeadRoom(CUiTableColumn head, int column)
	{
		double left = _spans[column].Left - Moved(column), right = _spans[column].Right - Moved(column) - After(column);
		double pad = Length("cell_pad", 8), size = Length("picture", 24), to = right - (_props.Get("flush")?.IsTrue != true || !head.Figures ? pad : head.Sprite.Length > 0 && head.Head.Length == 0 ? 0 : pad / 2) - (column == _data!.SortedBy ? WayWide : 0);
		return (head.Sprite.Length == 0 ? left + pad : (head.Figures && head.Head.Length == 0 ? to : left + pad + size) + pad / 2, to);
	}

	/// <summary>Whether words are wider than their room as they are drawn there.</summary>
	private bool IsCut(string text, CUiTextStyle style, double smaller, double room) =>
		text.Length > 0 && room > 0 && Wide(text, style, Math.Max(1, style.Size - smaller)) > room + 0.5;

	private void Write(List<CUiDrawCommand> into, string text, CUiRect box, CUiTextStyle style, double smaller, bool toTheRight)
	{
		if (text.Length == 0 || box.W <= 0)
		{
			return;
		}
		double size = Math.Max(1, style.Size - smaller);
		CUiTextStyle written = style with { Align = toTheRight ? EUiTextAlign.Right : EUiTextAlign.Left, Fit = EUiTextFit.Ellipsis };
		into.Add(new CUiDrawText(_ground.Id, text, box, written, size, 1, style.Colour) { Cut = IsCut(text, style, smaller, box.W) });
	}

	private CUiDrawListBuilder Drawer(CUiComputedStyle face, CUiRect rect)
	{
		var root = new CUiBox { Kind = EUiBoxKind.Free, Node = _sheet.Id, Width = CUiLength.Units(rect.Right), Height = CUiLength.Units(rect.Bottom) };
		root.Children.Add(new CUiBox { Kind = EUiBoxKind.Free, Node = _ground.Id, At = (rect.X, rect.Y), Width = CUiLength.Units(rect.W), Height = CUiLength.Units(rect.H) });
		CUiLayout.Run(root, new CUiLayoutOptions(_client.Measure), rect.Right, rect.Bottom);
		return new CUiDrawListBuilder(_groundTree, root, new Dictionary<int, CUiComputedStyle> { [_sheet.Id] = CUiComputedStyle.None, [_ground.Id] = face }, Look)
		{
			Pictures = _client.Pictures,
		};
	}

	private void PaintPlate(List<CUiDrawCommand> into, CUiComputedStyle face, CUiRect rect)
	{
		if (face.Layers.Count > 0)
		{
			into.AddRange(Drawer(face, rect).Build().Commands);
		}
	}

	// ---- under the pointer -----------------------------------------------------------------------------------------

	private (int Row, int Column, int Head) At(Vector2 point)
	{
		int column = -1;
		for (int i = 0; i < _spans.Count; i++)
		{
			double left = SeenLeft(i);
			if (point.X >= (IsMoved(i) ? Math.Max(left, _pinned) : left) && point.X < left + _spans[i].Right - _spans[i].Left)
			{
				column = i;
			}
		}
		if (point.Y < _head)
		{
			return (-1, -1, column);
		}
		int row = (int)Math.Floor((point.Y - _head + _pane.Place.At) / _row);
		return point.X < _rows.Size.X && point.Y < _head + _rows.Size.Y && row >= 0 && row < (_data?.Rows.Count ?? 0) ? (row, column, -1) : (-1, -1, -1);
	}

	private void Over(int row, int column, int head)
	{
		_overColumn = column;
		if (row != _overRow)
		{
			foreach (CUiTableLine line in _lines)
			{
				if (line.Row >= 0 && (line.Row == row || line.Row == _overRow))
				{
					line.Refresh = true;
				}
			}
			_overRow = row;
			Wanted();
		}
		if (head != _overHead)
		{
			_overHead = head;
			_headsStale = true;
			Wanted();
		}
	}

	public override void _GuiInput(InputEvent @event)
	{
		switch (@event)
		{
			case InputEventMouseMotion motion:
				(int row, int column, int head) = At(motion.Position);
				Over(row, column, head);
				break;
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelLeft or MouseButton.WheelRight } wheel:
				_side.GlideNotches(wheel.ButtonIndex == MouseButton.WheelLeft ? -1 : 1);
				AcceptEvent();
				break;
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel:
				(wheel.ShiftPressed && _side.Scrolls ? _side : _pane).GlideNotches(wheel.ButtonIndex == MouseButton.WheelUp ? -1 : 1);
				AcceptEvent();
				break;
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } button:
				(int pressed, _, int by) = At(button.Position);
				if (by >= 0)
				{
					_data?.Sort?.Invoke(by);
				}
				else if (pressed >= 0 && _data!.Rows[pressed].Presses)
				{
					_data.Press?.Invoke(pressed);
				}
				AcceptEvent();
				break;
		}
	}

	private string _cutWords = "";
	private (CUiTableData? Data, object? Spans, int Row, int Column, int Head) _cutOf;

	/// <summary>A cell, or a head, that is drawn cut under the pointer: worked out as the pointer comes to it, or the table is another or laid otherwise.</summary>
	public (string Whole, Vector2 At)? Cut
	{
		get
		{
			if (_data is not { } data || _overColumn < 0 && _overHead < 0)
			{
				return null;
			}
			var of = (data, (object)_spans, _overRow, _overColumn, _overHead);
			if (_cutOf != of)
			{
				_cutOf = of;
				_cutWords = CutWords(data);
			}
			int column = _overHead >= 0 ? _overHead : _overColumn;
			return _cutWords.Length == 0 ? null
				: (_cutWords, GetGlobalTransform() * new Vector2((float)SeenLeft(column), _overHead >= 0 ? 0f : (float)(_head + _overRow * _row - _pane.Place.At)));
		}
	}

	private string CutWords(CUiTableData data)
	{
		if (_overHead >= 0 && _overHead < _spans.Count && _overHead < data.Columns.Count)
		{
			CUiTableColumn head = data.Columns[_overHead];
			(double from, double to) = HeadRoom(head, _overHead);
			return IsCut(head.Head, Face("head_style", Hovered | (_overHead == data.SortedBy ? Chosen : 0)).Text, 0, to - from) ? head.Head : "";
		}
		if (_overRow < 0 || _overRow >= data.Rows.Count || _overColumn < 0 || _overColumn >= _spans.Count || _overColumn >= data.Rows[_overRow].Cells.Count)
		{
			return "";
		}
		string cell = data.Rows[_overRow].Cells[_overColumn];
		return IsCut(cell, Words(_overColumn, 0), _dense ? Length("dense", 2) : 0, CellRoom(_overColumn).W) ? cell : "";
	}

	/// <summary>A head's name in full, or what a cell says.</summary>
	public (string Text, Vector2 At)? Tip => _overHead >= 0
		? _overHead < _spans.Count && _overHead < _data?.Columns.Count && _data.Columns[_overHead].Name is { Length: > 0 } name
			? (name, GetGlobalTransform() * new Vector2((float)SeenLeft(_overHead), 0f)) : null
		: _overRow >= 0 && _overColumn >= 0 && _overColumn < _spans.Count && _data?.Tip?.Invoke(_overRow, _overColumn) is { Length: > 0 } words
			? (words, GetGlobalTransform() * new Vector2((float)SeenLeft(_overColumn), (float)(_head + _overRow * _row - _pane.Place.At))) : null;
}
