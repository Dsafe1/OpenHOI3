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
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Sim;

/// <summary>
/// <c>OpenHOI3.SaveCheck wiki &lt;install&gt; &lt;save.hoi3&gt; [address ...] [search=TEXT] [maps=FOLDER]</c>: the Wiki's pages
/// from an enhanced save, written out as plain text - each page given by its address (<c>wiki://battle/2206</c>), or the
/// player's country's where none is - with the time each took; and a search. What the window shows, without the window
/// (<c>docs/mechanics/wiki.md</c>). With <c>maps=</c>, each map's frames painted as PNGs into the folder, one in each mode.
/// </summary>
internal static class CWikiCheck
{
	public static int Run(string[] args)
	{
		if (args.Length < 3)
		{
			Console.Error.WriteLine("usage: OpenHOI3.SaveCheck wiki <install folder> <save.hoi3> [address ...] [search=TEXT] [links] [details] [all] [events] [maps=FOLDER]");
			return 2;
		}
		var warnings = new List<string>();
		CDirectorySettings directories = CToolDirectories.At(args[1]);
		CLocalisation localisation = CLocalisation.Load(directories, warn: warnings.Add);
		CMap map = CMap.Load(directories, warnings.Add);
		(CGameState state, _) = CSaveLoader.Load(directories, map, localisation, CCountries.Load(directories, localisation, warnings.Add), args[2], null, null, warnings.Add);
		var wiki = new CWiki(localisation.Localise) { Map = map };
		ShowLinks = args.Contains("links");
		ShowDetails = args.Contains("details");
		ShowAll = args.Contains("all");
		string? maps = args.FirstOrDefault(a => a.StartsWith("maps=", StringComparison.Ordinal))?["maps=".Length..];
		var addresses = args.Skip(3).Where(a => !a.StartsWith("search=", StringComparison.Ordinal) && !a.StartsWith("maps=", StringComparison.Ordinal) && a != "links" && a != "details" && a != "all" && a != "events").Select(CWikiAddress.Parse).Where(a => a is not null).Select(a => a!.Value).ToList();
		if (addresses.Count == 0 && !args.Contains("events"))
		{
			addresses.Add(CWiki.Home);
		}
		foreach (CWikiAddress address in addresses)
		{
			var clock = Stopwatch.StartNew();
			CWikiPage? page = wiki.Page(state, address, state.Played.FirstOrDefault().Value ?? "GER");
			Console.WriteLine($"==== {address} ({clock.ElapsedMilliseconds} ms)");
			Console.WriteLine(page is null ? "(no such page)" : Write(page));
			if (page is not null && maps is not null)
			{
				WriteMaps(map, page, address, maps);
			}
		}
		if (args.Contains("events"))
		{
			Events(new CWikiRecord(state, wiki.Words));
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

	/// <summary>
	/// With <c>events</c> given: the record's events fired, by whether each has a page of its own (<c>wiki.md</c>, section
	/// 4, <i>Event</i>) - how many events and firings are left out, and the most fired of each.
	/// </summary>
	private static void Events(CWikiRecord r)
	{
		if (r.Record.TableNamed("event") is not { } table)
		{
			Console.WriteLine("==== events: the record has none");
			return;
		}
		int column = CWikiRecord.C(table, "event");
		int countryColumn = CWikiRecord.C(table, "country");
		var fired = new Dictionary<int, int>();
		var by = new Dictionary<int, Dictionary<string, int>>();
		for (int row = 0; row < table.Count; row++)
		{
			int id = table[row, column];
			fired[id] = fired.GetValueOrDefault(id) + 1;
			var countries = by.TryGetValue(id, out var c) ? c : by[id] = new Dictionary<string, int>();
			string tag = r.Text(table[row, countryColumn]);
			countries[tag] = countries.GetValueOrDefault(tag) + 1;
		}
		static string Short(string text) => text.Length > 40 ? text[..40] : text;
		string For(int id) => string.Join(" ", by[id].OrderByDescending(p => p.Value).Take(4).Select(p => $"{p.Key}:{p.Value}"));
		var byId = r.State.Events.GroupBy(e => e.Id).ToDictionary(g => g.Key, g => g.First());
		var shown = fired.Where(p => CWikiEventPage.HasPage(r, p.Key)).OrderByDescending(p => p.Value).ToList();
		var hidden = fired.Where(p => !CWikiEventPage.HasPage(r, p.Key)).OrderByDescending(p => p.Value).ToList();
		Console.WriteLine($"==== events: {fired.Count} fired {table.Count} times; with a page {shown.Count} ({shown.Sum(p => p.Value)} firings), left out {hidden.Count} ({hidden.Sum(p => p.Value)} firings)");
		string Said(KeyValuePair<int, int> p) => byId.TryGetValue(p.Key, out var e)
			? $"  {p.Key,8} x{p.Value,-7} title '{e.Title}' -> '{r.Words.Game(e.Title)}', desc '{Short(e.Description.Length == 0 ? "" : r.Words.Game(e.Description))}', options {e.Options.Count}, triggered only {e.IsTriggeredOnly}, picture '{e.Picture}', {System.IO.Path.GetFileName(e.File)}, for {For(p.Key)}"
			: $"  {p.Key,8} x{p.Value,-7} (the game declares no such event)";
		Console.WriteLine("  -- with a page, the most fired --");
		foreach (var p in shown.Take(ShowAll ? int.MaxValue : 30))
		{
			Console.WriteLine(Said(p));
		}
		Console.WriteLine("  -- left out, the most fired --");
		foreach (var p in hidden.Take(ShowAll ? int.MaxValue : 30))
		{
			Console.WriteLine(Said(p));
		}
	}

	/// <summary>With <c>links</c> given, each link is written with its address, <c>&lt;words|wiki://...&gt;</c>.</summary>
	/// <summary>A page's map frames painted as the export paints them, at its size, a PNG a frame in each mode: <c>pocket-12-1-political.png</c>.</summary>
	private static void WriteMaps(CMap map, CWikiPage page, CWikiAddress address, string folder)
	{
		System.IO.Directory.CreateDirectory(folder);
		string stem = address.ToString().Replace(CWikiAddress.Scheme, "").Replace('/', '-').Trim('-');
		int strip = 0;
		foreach (CWikiMapStrip found in page.Sections.SelectMany(section => Strips(section.Blocks)))
		{
			strip++;
			for (int frame = 0; frame < found.Frames.Count; frame++)
			{
				foreach (EWikiMapMode mode in Enum.GetValues<EWikiMapMode>())
				{
					string path = System.IO.Path.Combine(folder, $"{stem}{(strip > 1 ? "-" + strip : "")}-{frame + 1}-{mode.ToString().ToLowerInvariant()}.png");
					CPngFile.Write(path, CWikiMapPainter.Paint(map, found, found.Frames[frame], mode, CWikiHtml.MapWidth, CWikiHtml.MapHeight),
						CWikiHtml.MapWidth, CWikiHtml.MapHeight);
					Console.WriteLine($"  [painted {path}]");
				}
			}
		}
	}

	private static IEnumerable<CWikiMapStrip> Strips(IEnumerable<CWikiBlock> blocks)
	{
		foreach (CWikiBlock block in blocks)
		{
			if (block.MapStrip is { } strip)
			{
				yield return strip;
			}
			if (block.Fold is { } fold)
			{
				foreach (CWikiMapStrip inner in Strips(fold.Blocks))
				{
					yield return inner;
				}
			}
		}
	}

	private static bool ShowLinks;

	/// <summary>With <c>details</c> given, an entry's text to open is written whole, not its first words.</summary>
	private static bool ShowDetails;

	/// <summary>With <c>all</c> given, a table's every row is written, not as many as its cap shows.</summary>
	private static bool ShowAll;

	private static string Runs(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r =>
		r.FlagOnly ? "[" + r.Flag + (ShowLinks && r.Link is not null ? "|" + r.Link : "") + "]" :
		r.Muted ? "(" + r.Text + ")" :
		(r.Flag is not null ? "[" + r.Flag + "] " : "") + (r.Link is not null ? "<" + r.Text + (ShowLinks ? "|" + r.Link : "") + ">" : r.Bold ? "**" + r.Text + "**" : r.Text)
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
				Blocks(text, section.Blocks, "");
			}
		}
		if (page.Categories.Count > 0)
		{
			text.AppendLine($"\n[categories: {Runs(page.Categories)}]");
		}
		return text.ToString();
	}

	/// <summary>A section's blocks; a fold's are written under its label, indented, whether it opens shut or not.</summary>
	private static void Blocks(StringBuilder text, IEnumerable<CWikiBlock> blocks, string indent)
	{
		foreach (CWikiBlock block in blocks)
		{
			if (block.Subheading is not null)
			{
				text.AppendLine($"{indent}### {block.Subheading}");
			}
			if (block.Paragraph is not null)
			{
				text.AppendLine(indent + Runs(block.Paragraph));
			}
			if (block.Table is { } table)
			{
				int shown = ShowAll ? int.MaxValue : table.Cap > 0 ? table.Cap : 12;
				text.AppendLine($"{indent}  | " + string.Join(" | ", table.Columns.Select(c => c.Header)) + " |" + (table.Cap > 0 ? $"  [cap {table.Cap}]" : "") + (table.Fit ? "  [fit]" : ""));
				foreach (var (cells, total) in table.Rows.Where(r => !r.Total).Take(shown).Concat(table.Rows.Where(r => r.Total)))
				{
					text.AppendLine((total ? $"{indent}  |*" : $"{indent}  | ") + string.Join(" | ", cells.Select(Runs)) + " |");
				}
				int more = table.Rows.Count(r => !r.Total) - shown;
				if (more > 0)
				{
					text.AppendLine($"{indent}  ... {more} more rows");
				}
			}
			if (block.Timeline is { } timeline)
			{
				string last = "";
				foreach (CWikiEntry entry in timeline.Entries.Take(timeline.Cap > 0 ? timeline.Cap : 40))
				{
					string when = entry.When == last ? "" : entry.When + (ShowLinks && entry.WhenLink is { } whenLink ? "|" + whenLink : "");
					text.AppendLine($"{indent}  {when,-16} {Runs(entry.Runs)}" + (entry.Detail is null ? "" : ShowDetails ? "\n" + indent + "      {" + entry.Detail.Replace("\n", " / ") + "}" : " {" + entry.Detail.Replace("\n", " ")[..Math.Min(60, entry.Detail.Length)] + "...}"));
					last = entry.When;
				}
				int more = timeline.Entries.Count - (timeline.Cap > 0 ? timeline.Cap : 40);
				if (more > 0)
				{
					text.AppendLine($"{indent}  ... {more} more entries" + (timeline.Cap > 0 ? $"  [cap {timeline.Cap}]" : ""));
				}
			}
			if (block.List is { } list)
			{
				int shown = list.Cap > 0 ? list.Cap : 40;
				if (list.Inline)
				{
					text.AppendLine(indent + string.Join(", ", list.Items.Take(shown).Select(Runs)) + (list.Items.Count > shown ? $" … and {list.Items.Count - shown} more" : ""));
				}
				else
				{
					foreach (var item in list.Items.Take(shown))
					{
						text.AppendLine($"{indent}  • {Runs(item)}");
					}
					if (list.Items.Count > shown)
					{
						text.AppendLine($"{indent}  ... {list.Items.Count - shown} more items");
					}
				}
			}
			if (block.Fold is { } fold)
			{
				text.AppendLine($"{indent}{(fold.Open ? "▾" : "▸")} {fold.Label}" + (ShowLinks && fold.Link is { } foldLink ? "|" + foldLink : "") + (fold.Count.Length > 0 ? $" ({fold.Count})" : ""));
				Blocks(text, fold.Blocks, indent + "    ");
			}
			if (block.Chart is { } chart)
			{
				text.AppendLine($"{indent}  [chart: {chart.Unit}; {string.Join(", ", chart.Lines.Select(l => l.Label))}; {chart.Points.Count} points, " +
					$"first {string.Join("/", chart.Points[0].Values)}, last {string.Join("/", chart.Points[^1].Values)}]");
			}
			if (block.Note is not null)
			{
				text.AppendLine($"{indent}  ({block.Note})");
			}
			if (block.MapStrip is { } strip)
			{
				// Each frame: its caption, how many provinces of each role its view holds - its moment's fills where it has one -
				// and the view.
				CWikiMapView v = strip.View;
				foreach (CWikiMapFrame frame in strip.Frames)
				{
					IEnumerable<EWikiMapRole> roles = frame.Roles.Values;
					if (strip.Scene is { } scene && frame.Moment is { } moment)
					{
						var shades = new Dictionary<int, CWikiMapShade>();
						foreach (CWikiMapFills fills in scene.LayersOf(moment).OfType<CWikiMapFills>())
						{
							foreach ((int province, CWikiMapShade shade) in fills.Shades)
							{
								shades[province] = shade;
							}
						}
						roles = shades.Values.Where(shade => !shade.Own).Select(shade => shade.Role);
					}
					var counts = roles.GroupBy(role => role).ToDictionary(g => g.Key, g => g.Count());
					text.AppendLine($"{indent}  [map: {frame.Caption}; " + string.Join(", ", Enum.GetValues<EWikiMapRole>().Where(counts.ContainsKey)
						.Select(role => $"{role} {counts[role]}")) + $"; view {v.X},{v.Y} {v.Width}x{v.Height}]");
				}
				text.AppendLine($"{indent}  [key: " + string.Join(" · ", strip.Legend.Select(l => l.Label)) + "]");
				if (strip.Scene is { } shown)
				{
					// What the political and mixed modes colour by: the sides, and the holders' colours.
					text.AppendLine($"{indent}  [sides: " + string.Join(" · ", shown.Sides.Select(side => side.Label)) + "; colours: " +
						string.Join(", ", shown.Countries.OrderBy(c => c.Key, StringComparer.Ordinal).Select(c => $"{c.Key} #{c.Value.R:x2}{c.Value.G:x2}{c.Value.B:x2}")) + "]");
				}
			}
		}
	}
}
