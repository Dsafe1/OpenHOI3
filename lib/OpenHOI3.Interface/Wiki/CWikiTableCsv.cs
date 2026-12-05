using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OpenHOI3.Interface.Text;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A page's table written out as comma-separated values (<c>docs/mechanics/wiki.md</c>, section 5, "Saving a page"): as
/// the window shows it - its headings first, its rows in the order they are sorted, every row the model holds, those behind
/// a "Show all" too, and its totals last - each cell its words alone, a link's words and not its address, a country shown as
/// its flag alone by its name, a figure as it is printed ("1,234"). Quoted as RFC 4180 has it, lines ended CR LF.
/// </summary>
public static class CWikiTableCsv
{
	/// <summary>
	/// The table, its body rows in <paramref name="order"/> - the rows as the window sorted them, totals left out - or as
	/// made where null; its total rows after them, as they are drawn.
	/// </summary>
	public static string Write(CWikiTable table, IReadOnlyList<int>? order = null)
	{
		int columns = Math.Min(table.Columns.Count, CWikiTable.MostColumns);
		var csv = new StringBuilder();
		void Line(IEnumerable<string> cells)
		{
			csv.Append(string.Join(",", cells.Select(Escape)));
			csv.Append("\r\n");
		}
		if (table.Columns.Take(columns).Any(c => c.Header.Length > 0))
		{
			Line(table.Columns.Take(columns).Select(c => c.Header));
		}
		IEnumerable<int> body = order ?? Enumerable.Range(0, table.Rows.Count).Where(i => !table.Rows[i].Total);
		foreach (int row in body.Concat(Enumerable.Range(0, table.Rows.Count).Where(i => table.Rows[i].Total)))
		{
			List<List<CWikiRun>> cells = table.Rows[row].Cells;
			Line(Enumerable.Range(0, columns).Select(c => c < cells.Count ? Cell(cells[c]) : ""));
		}
		return csv.ToString();
	}

	/// <summary>A cell's text: its runs' words run together, as drawn - a sparkline or a "[?]" adds none.</summary>
	public static string Cell(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>
	/// A field as RFC 4180 has it: quoted where it holds a comma, a quote, a line's end or a space at either end, its
	/// quotes doubled; a name of the game's as it is drawn, its š a š.
	/// </summary>
	public static string Escape(string text)
	{
		string shown = CWindows1252.ToDisplay(text);
		bool quoted = shown.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0 || shown.Length > 0 && (shown[0] == ' ' || shown[^1] == ' ');
		return quoted ? "\"" + shown.Replace("\"", "\"\"") + "\"" : shown;
	}

	/// <summary>
	/// What each table drawn as one on a page is called, in a file's name: the subheading over it, else the fold it is in,
	/// else its section's heading; <paramref name="numbered"/> of its place among the page's tables (from 1) for one with
	/// none of those. A name two tables share has each one's place among them after it, " (2)". A gallery is no table here.
	/// </summary>
	public static Dictionary<CWikiTable, string> Captions(CWikiPage page, Func<int, string> numbered)
	{
		var found = new List<(CWikiTable Table, string Caption)>();
		void Blocks(IEnumerable<CWikiBlock> blocks, string? over)
		{
			string? heading = null;
			foreach (CWikiBlock block in blocks)
			{
				if (block.Subheading is { Length: > 0 } subheading)
				{
					heading = subheading;
				}
				if (block.Table is { Gallery: null } table)
				{
					found.Add((table, heading ?? over ?? numbered(found.Count + 1)));
				}
				if (block.Fold is { } fold)
				{
					Blocks(fold.Blocks, fold.Label.Length > 0 ? fold.Label : heading ?? over);
				}
			}
		}
		foreach (CWikiSection section in page.Sections.Concat(page.Statistics).Concat(page.Trivia))
		{
			Blocks(section.Blocks, section.Heading.Length > 0 ? section.Heading : null);
		}
		Blocks(page.Footer, null);
		var captions = new Dictionary<CWikiTable, string>(ReferenceEqualityComparer.Instance);
		var seen = new Dictionary<string, int>();
		foreach ((CWikiTable table, string caption) in found)
		{
			bool shared = found.Count(f => f.Caption == caption) > 1;
			int nth = seen[caption] = seen.GetValueOrDefault(caption) + 1;
			captions.TryAdd(table, shared ? $"{caption} ({nth})" : caption);
		}
		return captions;
	}

	/// <summary>A file's name for a table, without its ending: the page's (<see cref="CWikiHtml.FileStem(string, Sim.CDate, CWikiAddress)"/>) and the table's caption after " - ".</summary>
	public static string FileStem(string pageStem, string caption)
	{
		string safe = CWikiHtml.SafeName(caption, 80);
		return safe.Length == 0 ? pageStem : pageStem + " - " + safe;
	}
}
