using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Saves;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;

/// <summary>
/// <c>OpenHOI3.SaveCheck wiki &lt;install&gt; &lt;save.hoi3&gt; [address ...] [search=TEXT]</c>: the Wiki's pages from an
/// enhanced save, written out as plain text - each page given by its address (<c>wiki://battle/2206</c>), or the player's
/// country's where none is - with the time each took; and a search. What the window shows, without the window
/// (<c>docs/mechanics/wiki.md</c>).
/// </summary>
internal static class CWikiCheck
{
	public static int Run(string[] args)
	{
		if (args.Length < 3)
		{
			Console.Error.WriteLine("usage: OpenHOI3.SaveCheck wiki <install folder> <save.hoi3> [address ...] [search=TEXT]");
			return 2;
		}
		var warnings = new List<string>();
		CDirectorySettings directories = CToolDirectories.At(args[1]);
		CLocalisation localisation = CLocalisation.Load(directories, warn: warnings.Add);
		CMap map = CMap.Load(directories, warnings.Add);
		(CGameState state, _) = CSaveLoader.Load(directories, map, localisation, CCountries.Load(directories, localisation, warnings.Add), args[2], null, null, warnings.Add);
		var wiki = new CWiki(localisation.Localise);
		var addresses = args.Skip(3).Where(a => !a.StartsWith("search=", StringComparison.Ordinal)).Select(CWikiAddress.Parse).Where(a => a is not null).Select(a => a!.Value).ToList();
		if (addresses.Count == 0)
		{
			addresses.Add(CWiki.Home);
		}
		foreach (CWikiAddress address in addresses)
		{
			var clock = Stopwatch.StartNew();
			CWikiPage? page = wiki.Page(state, address, state.Played.FirstOrDefault().Value ?? "GER");
			Console.WriteLine($"==== {address} ({clock.ElapsedMilliseconds} ms)");
			Console.WriteLine(page is null ? "(no such page)" : Write(page));
		}
		if (args.FirstOrDefault(a => a.StartsWith("search=", StringComparison.Ordinal)) is { } search)
		{
			var clock = Stopwatch.StartNew();
			var found = wiki.Search(state, search["search=".Length..]);
			Console.WriteLine($"==== search '{search["search=".Length..]}' ({clock.ElapsedMilliseconds} ms)");
			foreach ((CWikiAddress address, string name, string kind) in found)
			{
				Console.WriteLine($"  {address}  {name}  ({kind})");
			}
		}
		return 0;
	}

	private static string Runs(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r =>
		(r.Flag is not null ? "[" + r.Flag + "] " : "") + (r.Link is not null ? "<" + r.Text + ">" : r.Bold ? "**" + r.Text + "**" : r.Text)
		+ (r.Detail is not null ? " {" + r.Detail.Replace("\n", " ")[..Math.Min(80, r.Detail.Length)] + "...}" : "")));

	public static string Write(CWikiPage page)
	{
		var text = new StringBuilder();
		text.AppendLine($"{page.Kind}\n# {page.Title}\n{Runs(page.From)}");
		text.AppendLine($"[infobox: {page.InfoboxTitle}{(page.Picture is null ? "" : " / picture " + page.Picture + (page.PictureSymbol ? " (symbol)" : ""))}]");
		foreach (CWikiInfoRow row in page.Infobox)
		{
			text.AppendLine(row.Band ? $"  -- {row.Label} --" : row.Left is not null ? $"  {Runs(row.Left).Replace("\n", ", ")} | {Runs(row.Right!).Replace("\n", ", ")}"
				: $"  {row.Label}: {Runs(row.Value!).Replace("\n", ", ")}");
		}
		text.AppendLine().AppendLine(Runs(page.Lead));
		foreach ((string chapter, List<CWikiSection> sections) in new[] { ("", page.Sections), ("STATISTICS", page.Statistics) })
		{
			if (chapter.Length > 0 && sections.Count > 0)
			{
				text.AppendLine($"\n=== {chapter} ===");
			}
			foreach (CWikiSection section in sections)
			{
				text.AppendLine($"\n## {section.Heading}");
				foreach (CWikiBlock block in section.Blocks)
				{
					if (block.Subheading is not null)
					{
						text.AppendLine($"### {block.Subheading}");
					}
					if (block.Paragraph is not null)
					{
						text.AppendLine(Runs(block.Paragraph));
					}
					if (block.Table is { } table)
					{
						text.AppendLine("  | " + string.Join(" | ", table.Columns.Select(c => c.Header)) + " |");
						foreach (var (cells, total) in table.Rows.Take(12))
						{
							text.AppendLine((total ? "  |*" : "  | ") + string.Join(" | ", cells.Select(Runs)) + " |");
						}
						if (table.Rows.Count > 12)
						{
							text.AppendLine($"  ... {table.Rows.Count - 12} more rows");
						}
					}
					if (block.Chart is { } chart)
					{
						text.AppendLine($"  [chart: {chart.Unit}; {string.Join(", ", chart.Lines.Select(l => l.Label))}; {chart.Points.Count} points, " +
							$"first {string.Join("/", chart.Points[0].Values)}, last {string.Join("/", chart.Points[^1].Values)}]");
					}
					if (block.Note is not null)
					{
						text.AppendLine($"  ({block.Note})");
					}
				}
			}
		}
		return text.ToString();
	}
}
