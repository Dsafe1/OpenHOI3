using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// What a URL command names on a page by its place (<see cref="CWikiCommands"/>; <c>docs/mechanics/wiki.md</c>, section 5,
/// <i>URL commands</i>): the page's tables, charts and maps, each counted from 1 in the page's order - its sections, its
/// statistics, its trivia and its foot, a fold's inside where the fold stands - with the folds each stands in, which the
/// window opens to draw it, and what it is called. Only what a right click offers to save: a table that is no gallery, a
/// chart that can be drawn, a map of the page's body (not the infobox's). Where the page has no such one, what is wrong,
/// listing what it has.
/// </summary>
public static class CWikiCommandParts
{
	/// <summary>Every block of the page in its order, with the folds it stands in, the outermost first.</summary>
	private static IEnumerable<(CWikiBlock Block, List<CWikiFold> Folds)> Blocks(CWikiPage page)
	{
		IEnumerable<(CWikiBlock, List<CWikiFold>)> Walk(IEnumerable<CWikiBlock> blocks, List<CWikiFold> folds)
		{
			foreach (CWikiBlock block in blocks)
			{
				yield return (block, folds);
				if (block.Fold is { } fold)
				{
					foreach (var inner in Walk(fold.Blocks, folds.Append(fold).ToList()))
					{
						yield return inner;
					}
				}
			}
		}
		foreach (CWikiSection section in page.Sections.Concat(page.Statistics).Concat(page.Trivia))
		{
			foreach (var each in Walk(section.Blocks, new List<CWikiFold>()))
			{
				yield return each;
			}
		}
		foreach (var each in Walk(page.Footer, new List<CWikiFold>()))
		{
			yield return each;
		}
	}

	/// <summary>
	/// The page's tables in its order, each with its caption as its CSV file is named (<see cref="CWikiTableCsv.Captions"/>):
	/// those drawn, a gallery and a table with no rows being none (<see cref="CWikiTable.Drawn"/>).
	/// </summary>
	public static List<(CWikiTable Table, string Caption, List<CWikiFold> Folds)> Tables(CWikiPage page, CWikiWords w)
	{
		Dictionary<CWikiTable, string> captions = CWikiTableCsv.Captions(page, TableNumbered(w));
		return Blocks(page).Where(b => b.Block.Table is { Gallery: null, Drawn: true })
			.Select(b => (b.Block.Table!, captions.TryGetValue(b.Block.Table!, out string? caption) ? caption : w.Text("WIKI_TABLE", "table"), b.Folds))
			.ToList();
	}

	/// <summary>What a table with no heading over it is called by its place: "table 3", as the window names its file.</summary>
	public static System.Func<int, string> TableNumbered(CWikiWords w) =>
		n => w.Text("WIKI_TABLE_N", "table $N$", ("N", n.ToString(CultureInfo.InvariantCulture)));

	/// <summary>The page's charts that are drawn, in its order, each called by the heading over it, else "chart".</summary>
	public static List<(CWikiChart Chart, string Title, List<CWikiFold> Folds)> Charts(CWikiPage page, CWikiWords w) =>
		Blocks(page).Where(b => b.Block.Chart is { } chart && CWikiChartLayout.Drawable(chart))
			.Select(b => (b.Block.Chart!, Titled(page, b.Block.Chart!, w.Text("WIKI_PICTURE_CHART", "chart")), b.Folds))
			.ToList();

	/// <summary>
	/// The page's maps in its order: each as the window offers it - a scene stepped by a slider or switched by its moments'
	/// names is its scene, its steps its moments; a strip of frames, or a row of them, is the strip, its steps its frames;
	/// whether the step shown is the reader's (a slider's, a switch's) - and called by the heading over it, else "map".
	/// </summary>
	public static List<(object Part, int Steps, bool Stepped, string Title, List<CWikiFold> Folds)> Maps(CWikiPage page, CWikiWords w)
	{
		var maps = new List<(object, int, bool, string, List<CWikiFold>)>();
		string untitled = w.Text("WIKI_PICTURE_MAP", "map");
		foreach ((CWikiBlock block, List<CWikiFold> folds) in Blocks(page))
		{
			if (block.MapStrip is { Frames.Count: > 0 } strip)
			{
				bool stepped = strip.Scene is not null && strip.Layout is EWikiMapLayout.Slider or EWikiMapLayout.Switch
					&& strip.Frames.All(frame => frame.Moment is not null);
				maps.Add(stepped
					? (strip.Scene!, strip.Scene!.Moments.Count, true, Titled(page, strip.Scene!, untitled), folds)
					: (strip, strip.Frames.Count, false, Titled(page, strip, untitled), folds));
			}
			if (block.MapSlider is { Moments.Count: > 0 } slider)
			{
				maps.Add((slider, slider.Moments.Count, true, Titled(page, slider, untitled), folds));
			}
		}
		return maps;
	}

	private static string Titled(CWikiPage page, object part, string untitled) =>
		CWikiPictureName.HeadingOf(page, part) is { Length: > 0 } heading ? heading : untitled;

	/// <summary>What a page has of a kind, by place: <c>1 Battles, 2 Losses</c>.</summary>
	public static string Choices(IEnumerable<string> titles) =>
		string.Join(", ", titles.Select((title, i) => (i + 1).ToString(CultureInfo.InvariantCulture) + " " + title));

	/// <summary>
	/// The table a command names - by its place or its caption - with the column to sort it by and which way, where it gives
	/// one (the column from 0; <c>Down</c> null where the command leaves the way to a first click); null with what is wrong.
	/// </summary>
	public static (CWikiTable Table, string Caption, List<CWikiFold> Folds, int? Sort, bool? Down)? Table(CWikiPage page, CWikiCommand command,
		CWikiWords w, out string? fault)
	{
		fault = null;
		var tables = Tables(page, w);
		if (tables.Count == 0)
		{
			fault = w.Text("WIKI_CMD_NO_TABLES", "This page has no tables.");
			return null;
		}
		string choices = Choices(tables.Select(t => t.Caption));
		int index;
		if (command.Value("caption") is { } caption)
		{
			index = tables.FindIndex(t => string.Equals(t.Caption, caption, System.StringComparison.CurrentCultureIgnoreCase));
			if (index < 0)
			{
				fault = w.Text("WIKI_CMD_NO_CAPTION", "No table of this page is called \"$CAPTION$\". Its tables: $CHOICES$.",
					("CAPTION", caption), ("CHOICES", choices));
				return null;
			}
		}
		else
		{
			index = (command.Number("n") ?? 0) - 1;
			if (index < 0 || index >= tables.Count)
			{
				fault = w.Text("WIKI_CMD_NO_TABLE", "This page has no table $N$. Its tables: $CHOICES$.",
					("N", command.Value("n") ?? ""), ("CHOICES", choices));
				return null;
			}
		}
		(CWikiTable table, string named, List<CWikiFold> folds) = tables[index];
		if (command.Number("sort") is not { } sort)
		{
			return (table, named, folds, null, null);
		}
		int columns = System.Math.Min(table.Columns.Count, CWikiTable.MostColumns);
		if (!table.Sortable || table.Keys.Count != table.Rows.Count)
		{
			fault = w.Text("WIKI_CMD_UNSORTED", "The table \"$CAPTION$\" cannot be sorted: leave out sort=.", ("CAPTION", named));
			return null;
		}
		if (sort > columns)
		{
			fault = w.Text("WIKI_CMD_NO_COLUMN", "The table \"$CAPTION$\" has no column $N$. Its columns: $CHOICES$.",
				("CAPTION", named), ("N", sort.ToString(CultureInfo.InvariantCulture)),
				("CHOICES", Choices(table.Columns.Take(columns).Select(c => c.Header))));
			return null;
		}
		bool? down = command.Value("desc") is { } desc ? desc == "1" : null;
		return (table, named, folds, sort - 1, down);
	}

	/// <summary>The chart a command names by its place; null with what is wrong.</summary>
	public static (CWikiChart Chart, string Title, List<CWikiFold> Folds)? Chart(CWikiPage page, CWikiCommand command, CWikiWords w, out string? fault)
	{
		fault = null;
		var charts = Charts(page, w);
		int index = (command.Number("n") ?? 0) - 1;
		if (index >= 0 && index < charts.Count)
		{
			return charts[index];
		}
		fault = charts.Count == 0
			? w.Text("WIKI_CMD_NO_CHARTS", "This page has no charts.")
			: w.Text("WIKI_CMD_NO_CHART", "This page has no chart $N$. Its charts: $CHOICES$.",
				("N", command.Value("n") ?? ""), ("CHOICES", Choices(charts.Select(c => c.Title))));
		return null;
	}

	/// <summary>
	/// The map a command names by its place, and the step it asks for, from 0 - null for a slider's or a switch's where it
	/// asks for none, the step shown; a strip's first frame where it asks for none. Null with what is wrong.
	/// </summary>
	public static (object Part, int? Step, string Title, List<CWikiFold> Folds)? Map(CWikiPage page, CWikiCommand command, CWikiWords w, out string? fault)
	{
		fault = null;
		var maps = Maps(page, w);
		int index = (command.Number("n") ?? 0) - 1;
		if (index < 0 || index >= maps.Count)
		{
			fault = maps.Count == 0
				? w.Text("WIKI_CMD_NO_MAPS", "This page has no maps but its infobox's, which a card shows.")
				: w.Text("WIKI_CMD_NO_MAP", "This page has no map $N$. Its maps: $CHOICES$.",
					("N", command.Value("n") ?? ""), ("CHOICES", Choices(maps.Select(m => m.Title))));
			return null;
		}
		(object part, int steps, bool stepped, string title, List<CWikiFold> folds) = maps[index];
		int? step = command.Number("step") is { } asked ? asked - 1 : stepped ? null : 0;
		if (step >= steps)
		{
			fault = w.Text("WIKI_CMD_NO_STEP", "Map $N$, \"$TITLE$\", has $COUNT$ steps: step=1 to $COUNT$.",
				("N", (index + 1).ToString(CultureInfo.InvariantCulture)), ("TITLE", title), ("COUNT", steps.ToString(CultureInfo.InvariantCulture)));
			return null;
		}
		return (part, step, title, folds);
	}
}
