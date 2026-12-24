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
/// table given to the window's <c>table</c> of the name <see cref="Table"/>, its pies each a window of the mod's put at one
/// place, and an index of every page at another; what else the window shows of the page is published as facts.
/// </summary>
public sealed class CLedgerPagesView
{
	/// <summary>The table a declaration takes the pages by: without it the screen makes its own, as the original's files say.</summary>
	public const string Table = "openhoi_ledger_table";
	private const string IndexPlace = "openhoi_ledger_pages";
	private const string PiesPlace = "openhoi_ledger_pies";
	private const string GroupWindow = "openhoi_ledger_group";
	private const string PageWindow = "openhoi_ledger_page";
	private const string PieWindow = "openhoi_ledger_pie";
	private const string SliceWindow = "openhoi_ledger_slice";

	private readonly CGuiContext _context;
	private readonly CGuiWindow _window;
	private readonly List<CGuiWindow> _index = new();
	private readonly List<(CGuiWindow Window, CGuiIcon? Icon, List<CGuiWindow> Rows, IReadOnlyList<CLedgerSlice> Slices)> _pies = new();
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
		for (int page = 0; page < titles.Count; page++)
		{
			if (CLedgerPages.GroupFrom(page) is { } group && CGuiWindow.CreateEntry(_context, GroupWindow) is { } head)
			{
				head.Publish("group", group);
				_window.AddBeside(head, IndexPlace);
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
			_index.Add(row);
			_window.AddBeside(row, IndexPlace);
		}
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
		for (int i = 0; i < _index.Count; i++)
		{
			_index[i].Publish("chosen", i == page ? "yes" : "no");
		}
		ClearPies();
		if (shown.Pies is { } pies)
		{
			MakePies(pies);
			return;
		}
		var columns = new List<CUiTableColumn>();
		for (int column = 0; column < shown.Columns.Count; column++)
		{
			int at = column;
			bool figures = shown.Rows.Count > 0 && shown.Rows.All(row => at >= row.Cells.Count || row.Cells[at].Text.Length == 0
				|| row.Cells[at].SortInt is not null || row.Cells[at].SortFloat is not null);
			CLedgerColumn head = shown.Columns[column];
			columns.Add(head.Icon is { } icon && _context.Types.Find(icon) is CGuiIconType type
				? new CUiTableColumn(head.Header, figures, type.Sprite, Math.Max(1, type.Frame), head.Name) : new CUiTableColumn(head.Header, figures, Name: head.Name));
		}
		List<CUiTableRow> rows = shown.Rows.Select(row => new CUiTableRow(row.Cells.Select(cell => cell.Text).ToArray(),
			row.Cells.Take(2).Any(cell => cell.Text == player), row.Unit is not null)).ToList();
		_window.ShowTable(Table, new CUiTableData(columns, rows)
		{
			SortedBy = sort?.Column ?? -1,
			Ascending = sort?.Ascending ?? false,
			FromTop = fromTop,
			Sort = sortBy,
			Press = choose,
			Tip = (row, column) => row < shown.Rows.Count && column < shown.Rows[row].Cells.Count ? shown.Rows[row].Cells[column].Tooltip : null,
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
			if (window.FindTextBox("heading") is { } heading)
			{
				heading.Text = pie.Heading;
			}
			int place = _pies.Count;
			CGuiIcon? icon = window.FindIcon("pie");
			icon?.SetSlices(pie.Slices.Select(slice => (slice.Percent, slice.Colour.ToGodot())).ToList());
			if (icon is not null)
			{
				icon.Tooltip = () => Tip(place, _pointed.Pie == place ? _pointed.Slice : -1);
			}
			var rows = new List<CGuiWindow>();
			CGuiListBox? legend = window.FindListBox("legend");
			for (int i = 0; i < pie.Slices.Count; i++)
			{
				if (CGuiWindow.CreateEntry(_context, SliceWindow) is not { } row)
				{
					break;
				}
				CLedgerSlice slice = pie.Slices[i];
				row.Publish("slice", (i + 1).ToString(CultureInfo.InvariantCulture));
				if (row.FindTextBox("label") is { } label)
				{
					label.Text = slice.Label;
				}
				if (row.FindTextBox("share") is { } share)
				{
					share.Text = slice.Percent.ToString(CultureInfo.InvariantCulture) + "%";
				}
				int at = i;
				row.SetTooltips(_ => Tip(place, at));
				rows.Add(row);
				legend?.Add(row);
			}
			_pies.Add((window, icon, rows, pie.Slices));
			_window.AddBeside(window, PiesPlace);
		}
	}

	private CTooltip Tip(int pie, int slice) => pie < _pies.Count && slice >= 0 && slice < _pies[pie].Slices.Count
		? new CTooltip { Text = $"{_pies[pie].Slices[slice].Label}: {_pies[pie].Slices[slice].Percent}%" } : CTooltip.Empty;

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
				int slice = at == _pies[i].Icon ? _pies[i].Icon!.SliceAt(_pies[i].Icon!.MouseAt) : at is CGuiWindow row ? _pies[i].Rows.IndexOf(row) : -1;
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
			(CGuiWindow window, CGuiIcon? icon, List<CGuiWindow> rows, IReadOnlyList<CLedgerSlice> slices) = _pies[i];
			int slice = i == pointed.Pie && pointed.Slice < slices.Count ? pointed.Slice : -1;
			if (icon is not null)
			{
				icon.ChosenSlice = slice;
			}
			window.Publish("pointed", slice < 0 ? "" : slices[slice].Percent.ToString(CultureInfo.InvariantCulture) + "%");
			for (int row = 0; row < rows.Count; row++)
			{
				rows[row].Publish("pointed", row == slice ? "yes" : "no");
			}
		}
	}
}
