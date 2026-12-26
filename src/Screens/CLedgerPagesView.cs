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
using OpenHOI3.Interface.Ui.Tables;

namespace OpenHOI3.Screens;

/// <summary>
/// The statistics as a mod declares them in the interface language (<c>docs/mechanics/statistics.md</c>, *Ours*): the page's
/// table given to the window's <c>table</c> of the name <see cref="Table"/>, without the columns that say nothing, its pies each a window of the
/// mod's put at one place, and an index of every page at another, and of their groups at a third; what else the window shows of the page
/// is published as facts.
/// </summary>
public sealed class CLedgerPagesView
{
	/// <summary>The table a declaration takes the pages by: without it the screen makes its own, as the original's files say.</summary>
	public const string Table = "openhoi_ledger_table";
	private const string IndexPlace = "openhoi_ledger_pages";
	private const string PiesPlace = "openhoi_ledger_pies";
	private const string GroupWindow = "openhoi_ledger_group";
	private const string PageWindow = "openhoi_ledger_page";

	/// <summary>A group's tab, and where they stand: for a declaration that shows the pages of one group at a time.</summary>
	private const string TabWindow = "openhoi_ledger_tab";
	private const string TabsPlace = "openhoi_ledger_tabs";

	/// <summary>The mod's words on a column, or on what a row is of, the key of either after them; and on what a press of a head does.</summary>
	private const string TipPrefix = "OPENHOI_LED_TIP_";
	private const string SortKey = "OPENHOI_LED_SORT_TIP";
	private const string PieWindow = "openhoi_ledger_pie";
	private const string SliceWindow = "openhoi_ledger_slice";

	private readonly CGuiContext _context;
	private readonly CGuiWindow _window;
	private readonly List<(CGuiWindow Row, string Group)> _index = new();
	private readonly List<(CGuiWindow Tab, string Group)> _tabs = new();
	private readonly List<(CGuiWindow Window, CGuiIcon? Icon, Dictionary<CGuiWindow, int> Rows, IReadOnlyList<CLedgerSlice> Slices)> _pies = new();
	private (int Pie, int Slice) _pointed = (-1, -1);

	public CLedgerPagesView(CGuiContext context, CGuiWindow window)
	{
		_context = context;
		_window = window;
	}

	/// <summary>A page chosen in the index.</summary>
	public event Action<int>? PageChosen;

	/// <summary>A row of the table for each page, under its group's, made once.</summary>
	public void MakeIndex(IReadOnlyList<string> titles)
	{
		if (_index.Count > 0 || !_window.HasPlace(IndexPlace))
		{
			return;
		}
		string group = "";
		for (int page = 0; page < titles.Count; page++)
		{
			if (CLedgerPages.GroupFrom(page) is { } begun)
			{
				group = begun;
				MakeTab(group, page);
				if (CGuiWindow.CreateEntry(_context, GroupWindow) is { } head)
				{
					head.Publish("group", group);
					_window.AddBeside(head, IndexPlace);
				}
			}
			if (CGuiWindow.CreateEntry(_context, PageWindow) is not { } row)
			{
				return;
			}
			int chosen = page;
			row.Publish("number", Number(page));
			if (row.FindTextBox("title") is { } title)
			{
				title.Text = titles[page];
			}
			if (row.FindButton("page") is { } button)
			{
				button.Pressed += () => PageChosen?.Invoke(chosen);
			}
			_index.Add((row, group));
			_window.AddBeside(row, IndexPlace);
		}
	}

	/// <summary>A group's tab, which turns to its first page, where the mod declares one.</summary>
	private void MakeTab(string group, int first)
	{
		if (_context.Types.FindWindow(TabWindow) is null || CGuiWindow.CreateEntry(_context, TabWindow) is not { } tab)
		{
			return;
		}
		tab.Publish("group", group);
		if (tab.FindButton("group") is { } button)
		{
			button.Pressed += () => PageChosen?.Invoke(first);
		}
		_tabs.Add((tab, group));
		_window.AddBeside(tab, TabsPlace);
	}

	private string? Words(string key) => _context.Localisation.Find(key);

	/// <summary>The columns a page is shown with: not one that is empty in every row - what the original writes there was not read -, and not a kind of which there is none anywhere.</summary>
	private static List<int> Telling(CLedgerPage shown, int page) => Enumerable.Range(0, shown.Columns.Count).Where(column => column == 0 || shown.Rows.Count == 0
		|| shown.Rows.Any(row => column < row.Cells.Count && row.Cells[column].Text.Length > 0
			&& (!CLedgerPages.CountsKinds(page) || column == shown.Columns.Count - 1 && shown.Columns[column].Icon is null || row.Cells[column].SortInt is not 0))).ToList();

	/// <summary>A row's words in the columns shown, read off the page's own row as they are asked for: an army of the late war has thirteen thousand rows.</summary>
	/// <param name="unknown">What stands where the game knows nothing, by the page's column; null where an empty cell says all there is.</param>
	private sealed class CTold(CLedgerRow row, List<int> telling, Func<int, string>? unknown) : IReadOnlyList<string>
	{
		public int Count => telling.Count;

		/// <summary>A name the files begin with a blank stands in line with the others.</summary>
		public string this[int index] => telling[index] < row.Cells.Count && row.Cells[telling[index]].Text.TrimStart() is { Length: > 0 } text ? text
			: unknown?.Invoke(telling[index]) ?? "";

		public IEnumerator<string> GetEnumerator()
		{
			for (int index = 0; index < Count; index++)
			{
				yield return this[index];
			}
		}

		System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
	}

	private static string Number(int page) => (page + 1).ToString("00", CultureInfo.InvariantCulture);

	/// <param name="page">Which of them it is.</param>
	/// <param name="title">Its title, told from another page's of the same.</param>
	/// <param name="fromTop">Whether it is newly shown, and not the same page in another order.</param>
	public void Show(CLedgerPage shown, int page, string title, string player, (int Column, bool Ascending)? sort, bool fromTop, Action<int> sortBy, Action<int> choose)
	{
		_window.Publish("page", Number(page));
		_window.Publish("page_count", CLedgerPages.Count.ToString(CultureInfo.InvariantCulture));
		_window.Publish("page_title", title);
		_window.Publish("page_kind", shown.Pies is null ? "table" : "pies");
		_window.Publish("rows", shown.Rows.Count.ToString(CultureInfo.InvariantCulture));
		string group = page < _index.Count ? _index[page].Group : "";
		for (int i = 0; i < _index.Count; i++)
		{
			_index[i].Row.Publish("chosen", i == page ? "yes" : "no");
			_index[i].Row.Publish("open", _index[i].Group == group ? "yes" : "no");
		}
		foreach ((CGuiWindow tab, string of) in _tabs)
		{
			tab.Publish("chosen", of == group ? "yes" : "no");
		}
		ClearPies();
		if (shown.Pies is { } pies)
		{
			MakePies(pies);
			return;
		}
		List<int> telling = Telling(shown, page);
		var columns = new List<CUiTableColumn>();
		foreach (int at in telling)
		{
			bool figures = shown.Rows.Count > 0 && shown.Rows.All(row => at >= row.Cells.Count || row.Cells[at].Text.Length == 0
				|| row.Cells[at].SortInt is not null || row.Cells[at].SortFloat is not null);
			CLedgerColumn head = shown.Columns[at];
			string name = string.Join("\n", new[] { head.Name, head.Key.Length > 0 ? Words(TipPrefix + head.Key) : null, Words(SortKey) }.Where(line => !string.IsNullOrEmpty(line)));
			columns.Add(head.Icon is { } icon && _context.Types.Find(icon) is CGuiIconType type
				? new CUiTableColumn(head.Header, figures, type.Sprite, Math.Max(1, type.Frame), name) : new CUiTableColumn(head.Header, figures, Name: name));
		}
		var rows = new List<CUiTableRow>(shown.Rows.Count);
		// A ship whose sinker was forgotten says so once, in its name's place; its type and its country are but dashes.
		string notKnown = Words("OPENHOI_LED_NOT_KNOWN") ?? "";
		Func<int, string>? unknown = page == CLedgerPages.ShipsSunk && notKnown.Length > 0
			? column => column == CLedgerPages.SinkerColumn ? notKnown : column > CLedgerPages.SinkerColumn ? "-" : "" : null;
		foreach (CLedgerRow row in shown.Rows)
		{
			rows.Add(new CUiTableRow(new CTold(row, telling, unknown), row.Cells.Count > 0 && row.Cells[0].Text == player || row.Cells.Count > 1 && row.Cells[1].Text == player,
				row.Unit is not null));
		}
		_window.ShowTable(Table, new CUiTableData(columns, rows)
		{
			SortedBy = sort is { } by ? telling.IndexOf(by.Column) : -1,
			Ascending = sort?.Ascending ?? false,
			FromTop = fromTop,
			FirstNames = !CLedgerPages.ListsPlaces(page),
			Sort = column => sortBy(telling[column]),
			Press = choose,
			Tip = (row, column) => row < shown.Rows.Count && column < telling.Count && telling[column] < shown.Rows[row].Cells.Count
				? shown.Rows[row].Cells[telling[column]] is { } cell ? cell.Tooltip ?? (cell.Key.Length > 0 ? Words(TipPrefix + cell.Key) : null) : null : null,
		});
	}

	private void ClearPies()
	{
		foreach ((CGuiWindow window, _, _, _) in _pies)
		{
			window.Visible = false;
			window.QueueFree();
		}
		_pies.Clear();
		_pointed = (-1, -1);
	}

	private void MakePies(IReadOnlyList<CLedgerPie> pies)
	{
		foreach (CLedgerPie pie in pies)
		{
			if (CGuiWindow.CreateEntry(_context, PieWindow) is not { } window)
			{
				return;
			}
			window.Publish("slices", pie.Slices.Count.ToString(CultureInfo.InvariantCulture));
			window.Publish("pie", pie.Kind);
			if (window.FindTextBox("heading") is { } heading)
			{
				heading.Text = pie.Heading;
			}
			int place = _pies.Count;
			CGuiIcon? icon = window.FindIcon("pie");
			icon?.SetShares(pie.Slices.Select(slice => (slice.Share, slice.Colour.ToGodot())).ToList());
			if (icon is not null)
			{
				icon.Tooltip = () => Tip(place, _pointed.Pie == place ? _pointed.Slice : -1);
			}
			var rows = new Dictionary<CGuiWindow, int>();
			if (window.FindListBox("legend") is { } legend)
			{
				FillLegend(legend, pie.Slices, place, rows);
			}
			_pies.Add((window, icon, rows, pie.Slices));
			_window.AddBeside(window, PiesPlace);
		}
	}

	/// <summary>A pie's legend, a row for each slice, made as it comes near what the list shows: an army has a hundred kinds of brigade.</summary>
	private void FillLegend(CGuiListBox legend, IReadOnlyList<CLedgerSlice> slices, int place, Dictionary<CGuiWindow, int> rows)
	{
		CGuiWindow? Make(int at)
		{
			if (CGuiWindow.CreateEntry(_context, SliceWindow) is not { } row)
			{
				return null;
			}
			CLedgerSlice slice = slices[at];
			row.Publish("slice", (at + 1).ToString(CultureInfo.InvariantCulture));
			row.Publish("name", slice.Name);
			row.Publish("figure", slice.FigureText);
			if (row.FindTextBox("label") is { } label)
			{
				label.Text = slice.Label;
			}
			if (row.FindTextBox("share") is { } share)
			{
				share.Text = slice.ShareText;
			}
			row.SetTooltips(_ => Tip(place, at));
			rows[row] = at;
			return row;
		}
		legend.Fill(() =>
		{
			float height = 0f;
			for (int i = 0; i < slices.Count; i++)
			{
				int at = i;
				if (i > 0)
				{
					legend.AddLater(height, () => Make(at));
				}
				else if (Make(at) is { } first)
				{
					legend.Add(first);
					height = first.Size.Y;
				}
				else
				{
					return;
				}
			}
		});
	}

	private CTooltip Tip(int pie, int slice) => pie < _pies.Count && slice >= 0 && slice < _pies[pie].Slices.Count
		? new CTooltip { Text = $"{_pies[pie].Slices[slice].Name}: {_pies[pie].Slices[slice].FigureText} ({_pies[pie].Slices[slice].ShareText})" } : CTooltip.Empty;

	/// <summary>The slice under the pointer lit in its ring and in the legend, each frame the pies are up.</summary>
	public void Follow(Control? hovered)
	{
		if (_pies.Count == 0)
		{
			return;
		}
		(int Pie, int Slice) pointed = (-1, -1);
		for (Node? at = hovered; at is not null && at != _window && pointed.Slice < 0; at = at.GetParent())
		{
			for (int i = 0; i < _pies.Count; i++)
			{
				int slice = at == _pies[i].Icon ? _pies[i].Icon!.SliceAt(_pies[i].Icon!.MouseAt) : at is CGuiWindow row && _pies[i].Rows.TryGetValue(row, out int place) ? place : -1;
				if (slice >= 0)
				{
					pointed = (i, slice);
				}
			}
		}
		if (pointed == _pointed)
		{
			return;
		}
		_pointed = pointed;
		for (int i = 0; i < _pies.Count; i++)
		{
			(CGuiWindow window, CGuiIcon? icon, Dictionary<CGuiWindow, int> rows, IReadOnlyList<CLedgerSlice> slices) = _pies[i];
			int slice = i == pointed.Pie && pointed.Slice < slices.Count ? pointed.Slice : -1;
			if (icon is not null)
			{
				icon.ChosenSlice = slice;
			}
			window.Publish("pointed", slice < 0 ? "" : slices[slice].ShareText);
			foreach ((CGuiWindow row, int at) in rows)
			{
				row.Publish("pointed", at == slice ? "yes" : "no");
			}
		}
	}
}
