using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using ImGuiGodot;
using ImGuiNET;
using OpenHOI3.Content.Windows;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.Screens;

/// <summary>
/// A page's tables in the Wiki's window: their rows, their sort, their columns' widths, and the rows drawn - those out of
/// sight estimated, not laid out.
/// </summary>
public sealed partial class CWikiWindow
{
	/// <summary>A table's rows that are no total, in its order: the rows shown first, and sorted.</summary>
	private int[] Body(CWikiTable table) =>
		_bodies.GetValue(table, t => Enumerable.Range(0, t.Rows.Count).Where(i => !t.Rows[i].Total).ToArray());

	/// <summary>
	/// Where a table's sort is kept: the page, the table's place on it and its headings - so that a sort left on one table
	/// is not taken up by another that comes to stand in its place, as when the page gains a part before it.
	/// </summary>
	private string SortKey(CWikiTable table, string what) =>
		(_drawing is { } page ? page.Address + "#" : "") + what + "#" + _headings.GetValue(table, t => string.Join("|", t.Columns.Select(c => c.Header)));

	/// <summary>Each sortable table's headings joined, made once a table and not at each frame's draw.</summary>
	private readonly System.Runtime.CompilerServices.ConditionalWeakTable<CWikiTable, string> _headings = new();

	/// <summary>A table's body rows in the order shown: as its reader sorted it, kept by the page and the table's place, else as made.</summary>
	private int[] Order(CWikiTable table, string key)
	{
		int[] body = Body(table);
		bool sortable = table.Sortable && table.Keys.Count == table.Rows.Count;
		if (!sortable || _drawing is null || !Tab.Sorted.TryGetValue(SortKey(table, key), out var sorted))
		{
			return body;
		}
		if (_orders.TryGetValue(table, out Tuple<int, bool, int[]>? kept) && kept.Item1 == sorted.Column && kept.Item2 == sorted.Down)
		{
			return kept.Item3;
		}
		int column = sorted.Column;
		// A kept sort by a column the table does not have sorts nothing: never a key read past a row's end.
		if (column < 0 || column >= table.Columns.Count || body.Any(i => column >= table.Keys[i].Length))
		{
			return body;
		}
		int[] order = body
			.OrderBy(i => table.Keys[i][column], Comparer<IComparable>.Create((a, b) => a is string x && b is string y
				? string.Compare(x, y, StringComparison.CurrentCultureIgnoreCase) : a.CompareTo(b))).ToArray();
		if (sorted.Down)
		{
			Array.Reverse(order);
		}
		_orders.AddOrUpdate(table, Tuple.Create(sorted.Column, sorted.Down, order));
		return order;
	}

	/// <summary>A cell's text as one string, made once a page: a figure's.</summary>
	private string CellText(List<CWikiRun> cell) => _cellTexts.GetValue(cell, c => string.Concat(c.Select(r => r.Text)));

	private unsafe void DrawTable(CWikiTable table, float width)
	{
		// A table with no rows says nothing: not drawn, not even its headings. One of no columns is not drawn either: the
		// library stops the program on a table of none, as on one of 512. Neither is counted among the page's tables.
		int columns = Drawn(table);
		if (!table.Drawn || columns == 0)
		{
			return;
		}
		bool headers = table.Columns.Any(c => c.Header.Length > 0);
		string what = PartKey(table);
		ImGui.PushID(_id++);
		int[] body = Body(table);
		bool capped = table.Cap > 0 && body.Length > table.Cap;
		bool all = !capped || Expanded(what);
		int count = all ? body.Length : Math.Min(body.Length, table.Cap);
		// A long table draws only the rows in sight (below), striped by its own hand so that a row keeps its shade.
		bool clipped = count > ClipRowsOver;
		ImGuiTableFlags flags = ImGuiTableFlags.BordersOuterH | ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.PadOuterX | ImGuiTableFlags.SizingFixedFit
			| (clipped ? ImGuiTableFlags.None : ImGuiTableFlags.RowBg) | (table.Fit ? ImGuiTableFlags.NoHostExtendX : ImGuiTableFlags.None);
		if (ImGui.BeginTable("t", columns, flags, new Vec2(table.Fit ? 0 : width, 0)))
		{
			// Every column's width worked out here from every row, and set fixed each frame - a fixed column of a table that
			// cannot be resized keeps the width asked - not left to the library, which fits a column to the rows drawn: a
			// long table's columns moved as it scrolled, and a table took the widths of the one drawn in its place before.
			// Figures as wide as their widest; words as wide as theirs while the page has room, else sharing what is left
			// and wrapping; a table not fitted fills the page.
			if (!_widths.TryGetValue(table, out float[]? natural))
			{
				natural = NaturalWidths(table);
				_widths.AddOrUpdate(table, natural);
			}
			float[] widths = ColumnWidths(table, natural, width);
			for (int c = 0; c < columns; c++)
			{
				ImGui.TableSetupColumn(table.Columns[c].Header, ImGuiTableColumnFlags.WidthFixed, widths[c]);
			}
			float bodyTop = ImGui.GetCursorPosY() + (headers ? RowEstimate : 0);
			bool sortable = table.Sortable && table.Keys.Count == table.Rows.Count;
			string sortKey = SortKey(table, what);
			// A URL command's table: its sort kept first, as a click would keep it (CWikiWindowCommands).
			bool commanded = TableCommanded(table, sortKey);
			(int Column, bool Down) sorted = Tab.Sorted.TryGetValue(sortKey, out var chosen) ? chosen : (-1, false);
			if (headers)
			{
				// The headings drawn here, so that a column of figures has its heading at its right as its figures are; each of
				// a sortable table's has its mark after it (SortMark). A click sorts by its column, a second the other way.
				ImGui.TableNextRow(ImGuiTableRowFlags.Headers);
				for (int c = 0; c < columns; c++)
				{
					ImGui.TableSetColumnIndex(c);
					(string header, bool figure) = table.Columns[c];
					float textWide = ImGui.CalcTextSize(header).X;
					float labelWide = textWide + (sortable ? SortMarkRoom : 0);
					if (figure)
					{
						ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(0, ImGui.GetContentRegionAvail().X - labelWide));
					}
					Vec2 at = ImGui.GetCursorScreenPos();
					float right = at.X + ImGui.GetContentRegionAvail().X;
					ImGui.TableHeader(header + "##h" + c);
					if (sortable)
					{
						// After the heading, kept inside its cell where the column is narrower than the heading asks.
						float markAt = Math.Min(at.X + labelWide - SortMarkWide, right - SortMarkWide);
						SortMark(new Vec2(Math.Max(at.X, markAt), at.Y), sorted.Column != c ? 0 : sorted.Down ? 1 : -1);
					}
					if (sortable && ImGui.IsItemClicked())
					{
						bool down = sorted.Column == c ? !sorted.Down : figure;
						sorted = (c, down);
						Tab.Sorted[sortKey] = sorted;
					}
				}
			}
			int[] order = Order(table, what);
			if (clipped)
			{
				// A long table shown in full - a war's every battle - draws only the rows in sight, wrapped as any other: a
				// row's height as last drawn is kept (one line's where it has not been drawn yet), and the rows out of sight
				// above and below stand as one empty row each of their heights together. The row of the place found gone to
				// is drawn wherever it is, for the page to scroll to it.
				int found = _findScroll && _match >= 0 && ReferenceEquals(_matches[_match].Opens.LastOrDefault(), table)
					? Array.IndexOf(order, _matches[_match].Row, 0, count) : -1;
				float[] heights = RowHeights(table, width);
				float[][] cellWide = _cellWidths.GetValue(table, t => MeasureCells(t).Cells);
				float seenTop = ImGui.GetScrollY() - RowEstimate * 3, seenBottom = ImGui.GetScrollY() + ImGui.GetWindowHeight() + RowEstimate * 3;
				float at = bodyTop, gap = 0, lastTop = 0;
				int last = -1;
				uint stripe = ImGui.GetColorU32(ImGuiCol.TableRowBgAlt);
				for (int i = 0; i < count; i++)
				{
					int row = order[i];
					float high = heights[row] > 0 ? heights[row] : EstimateRow(table, cellWide[row], widths);
					if (at + high >= seenTop && at <= seenBottom || i == found)
					{
						// A row drawn is as high as from its top to the top of what follows it, a row or a gap.
						if (gap > 0)
						{
							float gapTop = Gap(gap);
							if (last >= 0)
							{
								heights[last] = gapTop - lastTop;
							}
							last = -1;
							gap = 0;
						}
						float top = DrawRow(table, row, oneLine: false, i % 2 == 1 ? stripe : 0);
						if (last >= 0)
						{
							heights[last] = top - lastTop;
						}
						(last, lastTop) = (row, top);
					}
					else
					{
						gap += high;
					}
					at += high;
				}
				if (gap > 0)
				{
					float gapTop = Gap(gap);
					if (last >= 0)
					{
						heights[last] = gapTop - lastTop;
					}
				}
			}
			else
			{
				for (int i = 0; i < count; i++)
				{
					DrawRow(table, order[i], oneLine: false);
				}
			}
			for (int r = 0; r < table.Rows.Count; r++)
			{
				if (table.Rows[r].Total)
				{
					DrawRow(table, r, oneLine: false);
				}
			}
			ImGui.EndTable();
			_tableWidths.GetValue(table, _ => new StrongBox<float>()).Value = ImGui.GetItemRectSize().X;
			// A right click anywhere on it - a link in it too, which answers no right click of its own - offers the table's
			// menu, with its rows in the order shown now.
			if (!_carding && _drawing is { } page && ImGui.IsMouseClicked(ImGuiMouseButton.Right)
				&& ImGui.IsMouseHoveringRect(ImGui.GetItemRectMin(), ImGui.GetItemRectMax())
				&& ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem))
			{
				_tableMenuWanted = (page, table, order, MadeOn(Tab));
			}
			if (commanded && _drawing is { } shown)
			{
				TakeCommandedTable(shown, table, order);
			}
		}
		ImGui.PopID();
		if (capped)
		{
			ShowMore(what, body.Length, all);
		}
	}

	/// <summary>
	/// How many of a table's columns are drawn: all, up to <see cref="CWikiTable.MostColumns"/>. Whatever made the page, no
	/// table reaches the library's 512, at which it stops the program.
	/// </summary>
	private static int Drawn(CWikiTable table) => Math.Min(table.Columns.Count, CWikiTable.MostColumns);

	/// <summary>A table shown with more rows than this draws only those in sight.</summary>
	private const int ClipRowsOver = 100;

	/// <summary>A sortable table's mark after a heading: as wide as half the text is high, and the gap before it.</summary>
	private static float SortMarkWide => ImGui.GetTextLineHeight() * 0.5f;

	private static float SortMarkRoom => SortMarkWide + ImGui.GetTextLineHeight() * 0.3f;

	/// <summary>
	/// The mark after a sortable table's heading, drawn - the typeface has no glyph for either: a short bar in the muted ink
	/// where the table is not sorted by the column (━), a solid arrow in the heading's ink where it is, up for ascending
	/// (🡅, <paramref name="way"/> -1) and down for descending (🡇, 1). <paramref name="at"/> is the line's top left.
	/// </summary>
	private void SortMark(Vec2 at, int way)
	{
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		float high = ImGui.GetTextLineHeight(), wide = SortMarkWide;
		if (way == 0)
		{
			float thick = Math.Max(1, MathF.Round(high * 0.12f)), middle = at.Y + MathF.Round(high * 0.5f);
			draw.AddRectFilled(new Vec2(at.X, middle - thick / 2), new Vec2(at.X + wide, middle + thick / 2), ImGui.GetColorU32(Muted));
			return;
		}
		// A head as wide as the mark over a shaft two fifths of it, from a sixth of the line to a sixth from its foot.
		uint ink = ImGui.GetColorU32(ImGuiCol.Text);
		float top = at.Y + high / 6, foot = at.Y + high * 5 / 6, head = wide * 0.6f, shaft = MathF.Max(1, MathF.Round(wide * 0.4f));
		float centre = at.X + wide / 2;
		if (way < 0)
		{
			draw.AddTriangleFilled(new Vec2(centre, top), new Vec2(at.X + wide, top + head), new Vec2(at.X, top + head), ink);
			draw.AddRectFilled(new Vec2(centre - shaft / 2, top + head - 0.5f), new Vec2(centre + shaft / 2, foot), ink);
		}
		else
		{
			draw.AddTriangleFilled(new Vec2(at.X, foot - head), new Vec2(at.X + wide, foot - head), new Vec2(centre, foot), ink);
			draw.AddRectFilled(new Vec2(centre - shaft / 2, top), new Vec2(centre + shaft / 2, foot - head + 0.5f), ink);
		}
	}

	/// <summary>A table right-clicked: its page, the table, its body rows in the order shown and the day the page is of; for <see cref="DrawTableMenu"/>.</summary>
	private (CWikiPage Page, CWikiTable Table, int[] Order, CDate Day)? _tableMenuWanted, _tableMenuOf;

	/// <summary>
	/// The menu a right click on a table opens, at the window's level as the card's is: "Share", and under it the table
	/// saved as comma-separated values. Kept to this file and named so; the charts' and the maps' share their own.
	/// </summary>
	private void DrawTableMenu()
	{
		if (_tableMenuWanted is { } wanted)
		{
			_tableMenuWanted = null;
			_tableMenuOf = wanted;
			ImGui.OpenPopup("ohp_table_menu");
		}
		(int, int) chrome = PushChromeFor("ohp_table_menu");
		try
		{
			if (BeginChromePopup("ohp_table_menu"))
			{
				CWikiWords w = _wiki.Words;
				(int, int) items = PushMenuItems();
				try
				{
					if (BeginBarMenu(w.Text("WIKI_MENU_SHARE", "Share") + "##tableshare"))
					{
						if (ImGui.Selectable(w.Text("WIKI_TABLE_CSV", "as CSV") + "##tablecsv") && _tableMenuOf is { } of)
						{
							SaveTableCsv(of.Page, of.Table, of.Order, of.Day);
						}
						ImGui.EndMenu();
					}
				}
				finally
				{
					Pop(items);
				}
				ImGui.EndPopup();
			}
		}
		finally
		{
			Pop(chrome);
		}
	}

	/// <summary>
	/// A table saved as comma-separated values: its rows as shown, every one, beside the pages saved and named after the
	/// page's file and the table's caption (<see cref="CWikiTableCsv.Captions"/>); only where the save dialog asks for one a
	/// mod asked for (<paramref name="dialogOnly"/>).
	/// </summary>
	private void SaveTableCsv(CWikiPage page, CWikiTable table, int[] order, CDate day, bool dialogOnly = false)
	{
		CWikiWords w = _wiki.Words;
		Dictionary<CWikiTable, string> captions = CWikiTableCsv.Captions(page, CWikiCommandParts.TableNumbered(w));
		string caption = captions.TryGetValue(table, out string? named) ? named : w.Text("WIKI_TABLE", "table");
		Export.SaveTable(CWikiTableCsv.Write(table, order), CWikiTableCsv.FileStem(CWikiHtml.FileStem(page.Title, day, page.Address), caption),
			dialogOnly);
	}

	/// <summary>A row of one line, its padding with it, as a cell's runs end it: a line and its spacing.</summary>
	private static float RowEstimate => ImGui.GetTextLineHeightWithSpacing() + ImGui.GetStyle().CellPadding.Y * 2;

	/// <summary>
	/// A row not yet drawn, as high as its widest-wrapping cell's lines at its column's width: so that a long table's
	/// rows in sight stand where they will once drawn, and its height does not grow as it is scrolled.
	/// </summary>
	private static float EstimateRow(CWikiTable table, float[] cells, float[] widths)
	{
		int lines = 1;
		for (int c = 0; c < cells.Length && c < widths.Length; c++)
		{
			if (!table.Columns[c].Figure && widths[c] > 1)
			{
				lines = Math.Max(lines, (int)Math.Ceiling(cells[c] / widths[c]));
			}
		}
		return lines * ImGui.GetTextLineHeightWithSpacing() + ImGui.GetStyle().CellPadding.Y * 2;
	}

	/// <summary>An empty row standing for rows out of sight, <paramref name="height"/> high; its top, in the window's content.</summary>
	private static float Gap(float height)
	{
		// The row's least height is the whole row's, its padding in it.
		ImGui.TableNextRow(ImGuiTableRowFlags.None, Math.Max(0, height));
		ImGui.TableSetColumnIndex(0);
		return ImGui.GetCursorPosY();
	}

	/// <summary>A long table's rows' heights as last drawn, for a page's width: none known again at another.</summary>
	private float[] RowHeights(CWikiTable table, float width)
	{
		if (!_rowHeights.TryGetValue(table, out Tuple<float, float[]>? kept) || Math.Abs(kept.Item1 - width) > 0.5f
			|| kept.Item2.Length != table.Rows.Count)
		{
			kept = Tuple.Create(width, new float[table.Rows.Count]);
			_rowHeights.AddOrUpdate(table, kept);
		}
		return kept.Item2;
	}

	private ConditionalWeakTable<CWikiTable, Tuple<float, float[]>> _rowHeights = new();

	/// <summary>Each row's cells' widths on one line, once a page and a text size: a long table's rows not yet drawn are estimated by them.</summary>
	private ConditionalWeakTable<CWikiTable, float[][]> _cellWidths = new();

	/// <summary>
	/// Each column's width as its widest cell or its heading asks, from every row, once a page and a text size; and each
	/// cell's own (<see cref="MeasureCells"/>).
	/// </summary>
	private float[] NaturalWidths(CWikiTable table)
	{
		(float[] natural, float[][] cells) = MeasureCells(table);
		_cellWidths.AddOrUpdate(table, cells);
		return natural;
	}

	/// <summary>
	/// Every cell's width on one line as <see cref="DrawRuns"/> lays it: a run's words in its own face (bold where it is
	/// drawn bold), a flag's width where the flag's picture is there - a flag alone with none shows its name - and an
	/// entry's triangle; a figure as its text. And each column's widest, or its heading's - a sortable table's sort mark with it - with a little to spare.
	/// </summary>
	private (float[] Natural, float[][] Cells) MeasureCells(CWikiTable table)
	{
		float flag = 26 * Em, triangle = ImGui.GetTextLineHeight() + 2;
		bool HasFlag(string tag) => _texture($"gfx/flags/{tag}.tga") is not null;
		float Words(CWikiRun r)
		{
			if (r.Link is not null || r.Detail is not null || FaceOf(r) is not { } face)
			{
				return ImGui.CalcTextSize(r.Text).X;
			}
			PushFont(face);
			float wide = ImGui.CalcTextSize(r.Text).X;
			ImGui.PopFont();
			return wide;
		}
		float Run(CWikiRun r) => r.FlagOnly && r.Flag is { } only && HasFlag(only) ? flag
			: Words(r) + (r.Flag is { } tag && HasFlag(tag) ? flag : 0) + (r.Detail is not null ? triangle : 0);
		float[][] cells = table.Rows.Select(row => table.Columns.Select((c, i) => i >= row.Cells.Count ? 0
			: c.Figure ? ImGui.CalcTextSize(CellText(row.Cells[i])).X : row.Cells[i].Sum(Run)).ToArray()).ToArray();
		float mark = table.Sortable && table.Keys.Count == table.Rows.Count ? SortMarkRoom : 0;
		float[] natural = table.Columns.Select((c, i) => Math.Max(ImGui.CalcTextSize(c.Header).X + mark + (c.Figure ? 12 : 18),
			cells.Where((_, r) => !table.Rows[r].Total || c.Figure).Select(row => row[i]).DefaultIfEmpty(0).Max()) + (c.Figure ? 14 : 8)).ToArray();
		return (natural, cells);
	}

	/// <summary>
	/// The columns' widths at a page's width: figures as they ask; each word column but the widest its own width up to
	/// three tenths of the room, the widest what is left (a third of the room at least, the others giving way), wrapping
	/// where it must; a table not fitted then gives what is still left to its word columns by their widths.
	/// </summary>
	private static float[] ColumnWidths(CWikiTable table, float[] natural, float width)
	{
		int n = Drawn(table);
		float pad = ImGui.GetStyle().CellPadding.X * 2;
		float left = Math.Max(0, width - pad * (n + 1) - 4);
		var widths = new float[n];
		var words = new List<int>();
		for (int c = 0; c < n; c++)
		{
			if (table.Columns[c].Figure)
			{
				widths[c] = natural[c];
				left -= natural[c];
			}
			else
			{
				words.Add(c);
			}
		}
		left = Math.Max(0, left);
		words.Sort((a, b) => natural[a].CompareTo(natural[b]));
		// The widest word column - a trait's effects, an event's text - takes what the others leave; each other is as
		// wide as its words up to three tenths of the room, so that a name or a date does not wrap beside a column of
		// long text with room to spare. Where that would leave the widest less than a third of the room, the others give
		// way by their widths.
		if (words.Count > 0)
		{
			int widest = words[^1];
			var others = words.Take(words.Count - 1).ToList();
			foreach (int c in others)
			{
				widths[c] = Math.Max(1, Math.Min(natural[c], left * 0.3f));
			}
			float theirs = others.Sum(c => widths[c]);
			float least = Math.Min(natural[widest], left * 0.35f);
			if (others.Count > 0 && left - theirs < least && theirs > 0)
			{
				float scale = Math.Max(0, left - least) / theirs;
				foreach (int c in others)
				{
					widths[c] = Math.Max(1, widths[c] * scale);
				}
				theirs = others.Sum(c => widths[c]);
			}
			widths[widest] = Math.Max(1, Math.Min(natural[widest], left - theirs));
		}
		float room = Math.Max(0, left - words.Sum(c => widths[c]));
		float asked = words.Sum(c => widths[c]);
		if (!table.Fit && room > 0 && asked > 0)
		{
			foreach (int c in words)
			{
				widths[c] += room * widths[c] / asked;
			}
		}
		return widths;
	}

	/// <summary>
	/// A table's row: its figures at the right of their columns, its other cells as runs, wrapped unless
	/// <paramref name="oneLine"/>; shaded where <paramref name="shade"/> is given. Its top, in the window's content.
	/// </summary>
	private float DrawRow(CWikiTable table, int index, bool oneLine, uint shade = 0)
	{
		(List<List<CWikiRun>> cells, bool total) = table.Rows[index];
		ImGui.TableNextRow();
		ImGui.TableSetColumnIndex(0);
		float top = ImGui.GetCursorPosY();
		if (total)
		{
			ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg0, ImGui.GetColorU32(Look.Total));
		}
		else if (shade != 0)
		{
			ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg0, shade);
		}
		for (int i = 0; i < cells.Count && i < Drawn(table); i++)
		{
			ImGui.TableSetColumnIndex(i);
			if (table.Columns[i].Figure)
			{
				string text = CellText(cells[i]);
				ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize(text).X);
				MarkLine(cells[i], EWikiFindIn.Runs, text, ImGui.GetCursorScreenPos());
				if (total)
				{
					Coloured(HeadingInk, text);
				}
				else if (cells[i].All(r => r.Muted))
				{
					Coloured(Muted, text);
				}
				else
				{
					ImGui.TextUnformatted(text);
				}
			}
			else
			{
				// Wrapped at its column, whose width is set from every row (ColumnWidths): a fitted table's words wrap too
				// where the page has not the room for them.
				DrawRuns(cells[i], oneLine ? 4000f : ImGui.GetContentRegionAvail().X);
			}
		}
		return top;
	}
}
