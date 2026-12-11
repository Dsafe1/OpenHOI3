using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The Wiki's URL commands (<c>docs/mechanics/wiki.md</c>, section 5, <i>URL commands</i>; <see cref="CWikiCommands"/>):
/// an address <c>wiki://export/...</c> read and checked, what is wrong with a bad one said with the right choices, what it
/// names on a page found by its place (<see cref="CWikiCommandParts"/>), and the path a save dialog answers made whole
/// (<see cref="CWikiFileType"/>).
/// </summary>
public class WikiCommandsTests
{
	private static readonly CWikiWords W = new(key => key);

	private static CWikiCommand Good(string text)
	{
		CWikiCommand? command = CWikiCommands.Parse(text, W, out string? fault);
		Assert.Null(fault);
		return command!;
	}

	private static string Bad(string text)
	{
		Assert.Null(CWikiCommands.Parse(text, W, out string? fault));
		return fault!;
	}

	[Fact]
	public void A_mods_command_saves_only_through_the_save_dialog_and_the_players_falls_back_on_the_folder()
	{
		CWikiCommand page = Good("wiki://export/page?page=country/GER&as=html");
		CWikiCommand video = Good("wiki://export/video?region=europe&format=webm");
		CWikiCommand squares = Good("wiki://export/card?page=war/5&style=SQUARES");
		// The player's own - typed, or a link of the Wiki's pages: the dialog where there is one, else the folder.
		Assert.Equal(EWikiCommandSaving.Asks, CWikiCommands.Saving(page, byMod: false, hasDialog: true));
		Assert.Equal(EWikiCommandSaving.Folder, CWikiCommands.Saving(page, byMod: false, hasDialog: false));
		Assert.Equal(EWikiCommandSaving.Folder, CWikiCommands.Saving(video, byMod: false, hasDialog: false));
		// A mod's - its Lua's, or a link in its text: the dialog, or nothing at all - no file, no video, no pause.
		Assert.Equal(EWikiCommandSaving.Asks, CWikiCommands.Saving(page, byMod: true, hasDialog: true));
		Assert.Equal(EWikiCommandSaving.Refused, CWikiCommands.Saving(page, byMod: true, hasDialog: false));
		Assert.Equal(EWikiCommandSaving.Refused, CWikiCommands.Saving(video, byMod: true, hasDialog: false));
		// The squares go to the clipboard unasked: the player's, never a mod's, dialog or none.
		Assert.Equal(EWikiCommandSaving.Clipboard, CWikiCommands.Saving(squares, byMod: false, hasDialog: true));
		Assert.Equal(EWikiCommandSaving.Clipboard, CWikiCommands.Saving(squares, byMod: false, hasDialog: false));
		Assert.Equal(EWikiCommandSaving.Refused, CWikiCommands.Saving(squares, byMod: true, hasDialog: true));
		// The link's preview says each as it is, a sentence of its own.
		var texts = new[] { EWikiCommandSaving.Asks, EWikiCommandSaving.Folder, EWikiCommandSaving.Clipboard, EWikiCommandSaving.Refused }
			.Select(s => CWikiCommands.SavingText(s, W)).ToList();
		Assert.Equal(4, texts.Distinct().Count());
		Assert.Contains("openhoi_wiki/", CWikiCommands.SavingText(EWikiCommandSaving.Folder, W));
		Assert.Contains("saves nothing", CWikiCommands.SavingText(EWikiCommandSaving.Refused, W));
	}

	[Fact]
	public void A_link_in_a_mods_text_is_marked_as_the_mods()
	{
		List<CWikiRun> runs = CWikiMarkup.Runs("Save [[wiki://export/page?page=country/GER|this page]] or read [[wiki://country/GER]].");
		Assert.Equal(2, runs.Count(r => r.Link is not null));
		Assert.All(runs.Where(r => r.Link is not null), r => Assert.True(r.ByMod));
		Assert.Equal(EWikiKind.Export, runs.First(r => r.Link is not null).Link!.Value.Kind);
		// The Wiki's own runs are not.
		Assert.False(new CWikiRun("Germany", CWikiAddress.Parse("wiki://country/GER")).ByMod);
	}

	[Fact]
	public void Every_commands_example_reads_and_every_parameter_has_a_meaning()
	{
		foreach (CWikiCommandInfo info in CWikiCommands.All)
		{
			CWikiCommand command = Good(info.Example);
			Assert.Equal(info.Name, command.Name);
			Assert.StartsWith(CWikiCommands.Prefix, info.Example);
			Assert.All(info.Parameters, p => Assert.NotEmpty(p.Meaning));
			Assert.Equal(EWikiKind.Export, CWikiAddress.Parse(info.Example)!.Value.Kind);
		}
		Assert.Equal(new[] { "page", "table", "chart", "map", "card", "video" }, CWikiCommands.All.Select(c => c.Name));
	}

	[Fact]
	public void A_command_reads_its_page_with_a_past_day_and_its_parameters_escaped_or_not()
	{
		CWikiCommand command = Good("wiki://export/table?page=country/GER@1940-05-10&n=3&sort=2&desc=1");
		Assert.Equal(new CWikiAddress(EWikiKind.Country, "GER") { AsOfDay = new OpenHOI3.Sim.CDate(1940, 5, 10).DayNumber }, command.Page);
		Assert.Equal(3, command.Number("n"));
		Assert.Equal(2, command.Number("sort"));
		Assert.Equal("1", command.Value("desc"));

		CWikiCommand escaped = Good("EXPORT/Table?Page=wiki%3A%2F%2Fwar%2F5&caption=Battles%20%282%29");
		Assert.Equal(new CWikiAddress(EWikiKind.War, "5"), escaped.Page);
		Assert.Equal("Battles (2)", escaped.Value("caption"));

		Assert.Equal("png", Good("wiki://export/page?page=battle/12&as=PNG").Value("as"));
		Assert.Null(Good("wiki://export/video").Page);
	}

	[Fact]
	public void A_commands_address_is_kept_whole_and_written_back_as_typed()
	{
		CWikiAddress address = CWikiAddress.Parse("wiki://export/map?page=war/5@1940-05-10&n=1&step=3")!.Value;
		Assert.Equal(EWikiKind.Export, address.Kind);
		Assert.Equal("map?page=war/5@1940-05-10&n=1&step=3", address.Id);
		Assert.Equal(0, address.AsOfDay);
		Assert.Equal("wiki://export/map?page=war/5@1940-05-10&n=1&step=3", address.ToString());
		Assert.Equal(3, CWikiCommands.Parse(address, W, out _)!.Number("step"));
		// Not a command: a page's address is read as before.
		Assert.Equal(EWikiKind.Country, CWikiAddress.Parse("wiki://country/GER")!.Value.Kind);
	}

	[Fact]
	public void A_bad_command_says_what_is_wrong_and_what_would_be_right()
	{
		Assert.Contains("page, table, chart, map, card, video", Bad("wiki://export/pdf?page=country/GER"));
		Assert.Contains("page, table, chart, map, card, video", Bad("wiki://export/"));
		Assert.Contains("page, n, caption, sort, desc", Bad("wiki://export/table?page=country/GER&n=1&colour=red"));
		Assert.Contains("html, png", Bad("wiki://export/page?page=country/GER&as=pdf"));
		Assert.Contains("card, nopictures, squares", Bad("wiki://export/card?page=country/GER&style=plain"));
		Assert.Contains("europe", Bad("wiki://export/video?region=mars"));
		Assert.Contains("webm, mp4", Bad("wiki://export/video?format=avi"));
		Assert.Contains("not a number", Bad("wiki://export/chart?page=country/GER&n=0"));
		Assert.Contains("not a number", Bad("wiki://export/chart?page=country/GER&n=two"));
		Assert.Contains("needs page=", Bad("wiki://export/chart?n=1"));
		Assert.Contains("needs n=", Bad("wiki://export/map?page=country/GER"));
		Assert.Contains("no page's address", Bad("wiki://export/page?page=nowhere"));
		Assert.Contains("no page's address", Bad("wiki://export/page?page=export/page"));
		Assert.Contains("given twice", Bad("wiki://export/chart?page=country/GER&n=1&n=2"));
		Assert.Contains("not both and not neither", Bad("wiki://export/table?page=country/GER"));
		Assert.Contains("not both and not neither", Bad("wiki://export/table?page=country/GER&n=1&caption=Battles"));
		Assert.Contains("sort=", Bad("wiki://export/table?page=country/GER&n=1&desc=1"));
		Assert.Contains("not a date", Bad("wiki://export/video?from=1940-13-01"));
		Assert.Contains("1 to 60", Bad("wiki://export/video?speed=61"));
		Assert.Contains("frames a second are from 1 to 120", Bad("wiki://export/video?fps=121"));
		Assert.Contains("frames a second are from 1 to 120", Bad("wiki://export/video?fps=0"));
		Assert.Contains("page=", Bad("wiki://export/video?region=page"));
		Assert.Contains("mixed, political, factions", Bad("wiki://export/video?shading=roles"));
		Assert.Contains("numbers, counters, counters-and-numbers, nothing", Bad("wiki://export/video?overlay=both"));
		Assert.Contains("zoom is from 50 to 200", Bad("wiki://export/video?zoom=49"));
		Assert.Contains("zoom is from 50 to 200", Bad("wiki://export/video?zoom=201"));
		Assert.Contains("zoom is from 50 to 200", Bad("wiki://export/video?zoom=x"));
	}

	[Fact]
	public void A_videos_command_zooms_its_region()
	{
		Assert.Equal(150, Good("wiki://export/video?zoom=150").Number("zoom"));
		Assert.Equal(50, Good("wiki://export/video?zoom=50").Number("zoom"));
		Assert.Null(Good("wiki://export/video").Number("zoom"));
		// Written as a share, as --video-zoom= and the dialog take it: a percent sign as typed or escaped.
		Assert.Equal(150, Good("wiki://export/video?zoom=150%").Number("zoom"));
		Assert.Equal(150, Good("wiki://export/video?zoom=150%25").Number("zoom"));
		Assert.Contains("zoom is from 50 to 200", Bad("wiki://export/video?zoom=250%"));
		Assert.Contains("zoom is from 50 to 200", Bad("wiki://export/video?zoom=%"));
	}

	[Fact]
	public void A_videos_command_names_its_shading_and_what_is_drawn_over_the_land()
	{
		CWikiCommand video = Good("wiki://export/video?shading=Political&overlay=counters");
		Assert.Equal(EWikiMapMode.Political, CWikiVideoPlan.ShadingNamed(video.Value("shading")!));
		Assert.Equal(EWikiVideoOverlay.Counters, CWikiVideoPlan.OverlayNamed(video.Value("overlay")!));
		Assert.Null(Good("wiki://export/video").Value("shading"));
		// The frames a second apart from the days: 120 the most.
		CWikiCommand fast = Good("wiki://export/video?speed=4&fps=120");
		Assert.Equal(4, fast.Number("speed"));
		Assert.Equal(120, fast.Number("fps"));
		Assert.Null(Good("wiki://export/video").Number("fps"));
	}

	[Fact]
	public void A_videos_command_names_its_preset()
	{
		Assert.Equal(EWikiVideoPreset.Discord, CWikiVideoPresets.Named(Good("wiki://export/video?format=mp4&preset=discord").Value("preset")!));
		Assert.Equal(EWikiVideoPreset.Quality, CWikiVideoPresets.Named(Good("wiki://export/video?preset=quality").Value("preset")!));
		Assert.Null(Good("wiki://export/video").Value("preset"));
		Assert.Contains("quality, normal, low, discord", Bad("wiki://export/video?preset=best"));
	}

	private static CWikiTable Table(bool sortable, params string[] headers)
	{
		var table = new CWikiTable { Sortable = sortable, Gallery = headers[0] == "Face" ? new CWikiGallery() : null };
		foreach (string header in headers)
		{
			table.Columns.Add((header, false));
		}
		table.Rows.Add((headers.Select(h => new List<CWikiRun> { CWikiRun.Plain(h) }).ToList(), false));
		if (sortable)
		{
			table.Keys.Add(headers.Select(h => (System.IComparable)h).ToArray());
		}
		return table;
	}

	/// <summary>
	/// A page of two sections: tables, a gallery, a table with no rows (not drawn, so not counted), charts, a fold holding a
	/// table and a chart, maps of each kind.
	/// </summary>
	private static (CWikiPage Page, CWikiTable[] Tables, CWikiChart[] Charts, object[] Maps, CWikiFold Fold) Page()
	{
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Country, "GER"), "Germany");
		CWikiTable battles = Table(true, "Battle", "Date"), losses = Table(false, "Year"), folded = Table(true, "Man"), gallery = Table(true, "Face");
		CWikiTable silent = Table(true, "Nobody");
		silent.Rows.Clear();
		var drawn = new CWikiChart();
		drawn.Points.Add((1, new long[] { 1 }));
		drawn.Points.Add((2, new long[] { 2 }));
		var empty = new CWikiChart();
		var inFold = new CWikiChart();
		inFold.Points.AddRange(drawn.Points);
		var scene = new CWikiMapScene();
		scene.Moments.Add(new CWikiMapMoment { Caption = "a" });
		scene.Moments.Add(new CWikiMapMoment { Caption = "b" });
		scene.Moments.Add(new CWikiMapMoment { Caption = "c" });
		CWikiMapStrip column = CWikiMapStrip.Of(scene), slid = CWikiMapStrip.Of(scene, EWikiMapLayout.Slider);
		var slider = new CWikiMapScene();
		slider.Moments.Add(new CWikiMapMoment());
		var fold = new CWikiFold { Label = "1941" };
		fold.Blocks.Add(new CWikiBlock { Table = folded });
		fold.Blocks.Add(new CWikiBlock { Chart = inFold });
		var war = new CWikiSection("War");
		war.Blocks.Add(new CWikiBlock { Table = battles });
		war.Blocks.Add(new CWikiBlock { Table = silent });
		war.Blocks.Add(new CWikiBlock { Table = gallery });
		war.Blocks.Add(new CWikiBlock { Chart = empty });
		war.Blocks.Add(new CWikiBlock { Subheading = "Losses", Table = losses, Chart = drawn });
		war.Blocks.Add(new CWikiBlock { Fold = fold });
		var territory = new CWikiSection("Territory");
		territory.Blocks.Add(new CWikiBlock { MapStrip = column });
		territory.Blocks.Add(new CWikiBlock { MapStrip = slid });
		territory.Blocks.Add(new CWikiBlock { Subheading = "Front", MapSlider = slider });
		territory.Blocks.Add(new CWikiBlock { MapStrip = new CWikiMapStrip() });
		page.Sections.Add(war);
		page.Sections.Add(territory);
		page.InfoboxMap = new CWikiMapScene();
		return (page, new[] { battles, losses, folded }, new[] { drawn, inFold }, new object[] { column, scene, slider }, fold);
	}

	[Fact]
	public void A_pages_tables_charts_and_maps_are_counted_in_its_order_with_the_folds_they_stand_in()
	{
		(CWikiPage page, CWikiTable[] tables, CWikiChart[] charts, object[] maps, CWikiFold fold) = Page();
		var foundTables = CWikiCommandParts.Tables(page, W);
		Assert.Equal(tables, foundTables.Select(t => t.Table));
		Assert.Equal(new[] { "War", "Losses", "1941" }, foundTables.Select(t => t.Caption));
		Assert.Equal(new[] { fold }, foundTables[2].Folds);
		Assert.Empty(foundTables[0].Folds);

		var foundCharts = CWikiCommandParts.Charts(page, W);
		Assert.Equal(charts, foundCharts.Select(c => c.Chart));
		Assert.Equal(new[] { "Losses", "1941" }, foundCharts.Select(c => c.Title));

		var foundMaps = CWikiCommandParts.Maps(page, W);
		Assert.Equal(maps, foundMaps.Select(m => m.Part));
		Assert.Equal(new[] { 3, 3, 1 }, foundMaps.Select(m => m.Steps));
		Assert.Equal(new[] { false, true, true }, foundMaps.Select(m => m.Stepped));
		Assert.Equal(new[] { "Territory", "Territory", "Front" }, foundMaps.Select(m => m.Title));
	}

	[Fact]
	public void What_a_command_names_is_found_or_the_page_says_what_it_has()
	{
		(CWikiPage page, CWikiTable[] tables, CWikiChart[] charts, object[] maps, _) = Page();
		string? fault;
		Assert.Same(tables[1], CWikiCommandParts.Table(page, Good("wiki://export/table?page=country/GER&n=2"), W, out fault)!.Value.Table);
		Assert.Same(tables[2], CWikiCommandParts.Table(page, Good("wiki://export/table?page=country/GER&caption=1941"), W, out fault)!.Value.Table);
		Assert.Null(CWikiCommandParts.Table(page, Good("wiki://export/table?page=country/GER&n=4"), W, out fault));
		Assert.Equal("This page has no table 4. Its tables: 1 War, 2 Losses, 3 1941.", fault);
		Assert.Null(CWikiCommandParts.Table(page, Good("wiki://export/table?page=country/GER&caption=Fronts"), W, out fault));
		Assert.Contains("1 War, 2 Losses, 3 1941", fault);

		var sorted = CWikiCommandParts.Table(page, Good("wiki://export/table?page=country/GER&n=1&sort=2&desc=0"), W, out fault)!.Value;
		Assert.Equal((1, false), (sorted.Sort!.Value, sorted.Down!.Value));
		Assert.Null(CWikiCommandParts.Table(page, Good("wiki://export/table?page=country/GER&n=1&sort=2"), W, out fault)!.Value.Down);
		Assert.Null(CWikiCommandParts.Table(page, Good("wiki://export/table?page=country/GER&n=1&sort=3"), W, out fault));
		Assert.Equal("The table \"War\" has no column 3. Its columns: 1 Battle, 2 Date.", fault);
		Assert.Null(CWikiCommandParts.Table(page, Good("wiki://export/table?page=country/GER&n=2&sort=1"), W, out fault));
		Assert.Contains("cannot be sorted", fault);

		Assert.Same(charts[1], CWikiCommandParts.Chart(page, Good("wiki://export/chart?page=country/GER&n=2"), W, out fault)!.Value.Chart);
		Assert.Null(CWikiCommandParts.Chart(page, Good("wiki://export/chart?page=country/GER&n=3"), W, out fault));
		Assert.Equal("This page has no chart 3. Its charts: 1 Losses, 2 1941.", fault);

		var strip = CWikiCommandParts.Map(page, Good("wiki://export/map?page=country/GER&n=1"), W, out fault)!.Value;
		Assert.Equal((maps[0], 0), (strip.Part, strip.Step!.Value));
		var shown = CWikiCommandParts.Map(page, Good("wiki://export/map?page=country/GER&n=2"), W, out fault)!.Value;
		Assert.Equal(maps[1], shown.Part);
		Assert.Null(shown.Step);
		Assert.Equal(2, CWikiCommandParts.Map(page, Good("wiki://export/map?page=country/GER&n=2&step=3"), W, out fault)!.Value.Step);
		Assert.Null(CWikiCommandParts.Map(page, Good("wiki://export/map?page=country/GER&n=2&step=4"), W, out fault));
		Assert.Equal("Map 2, \"Territory\", has 3 steps: step=1 to 3.", fault);
		Assert.Null(CWikiCommandParts.Map(page, Good("wiki://export/map?page=country/GER&n=4"), W, out fault));
		Assert.Equal("This page has no map 4. Its maps: 1 Territory, 2 Territory, 3 Front.", fault);

		var bare = new CWikiPage(new CWikiAddress(EWikiKind.Battle, "1"), "Kiev");
		Assert.Null(CWikiCommandParts.Table(bare, Good("wiki://export/table?page=battle/1&n=1"), W, out fault));
		Assert.Equal("This page has no tables.", fault);
		Assert.Null(CWikiCommandParts.Chart(bare, Good("wiki://export/chart?page=battle/1&n=1"), W, out fault));
		Assert.Equal("This page has no charts.", fault);
		Assert.Null(CWikiCommandParts.Map(bare, Good("wiki://export/map?page=battle/1&n=1"), W, out fault));
		Assert.Contains("no maps", fault);
	}

	[Fact]
	public void A_path_chosen_keeps_its_own_extension_else_takes_the_type_picked()
	{
		var video = new List<CWikiFileType> { CWikiFileType.Webm, CWikiFileType.Mp4 };
		Assert.Equal("/a/war.mp4", CWikiFileType.Chosen("/a/war.mp4", video, 0));
		Assert.Equal("/a/war.webm", CWikiFileType.Chosen("/a/war", video, 0));
		Assert.Equal("/a/war.mp4", CWikiFileType.Chosen("/a/war", video, 1));
		Assert.Equal("/a/war.webm", CWikiFileType.Chosen("/a/war.", video, 7));
		Assert.Equal("*.png;PNG picture;image/png", CWikiFileType.Png.Filter(W));
	}

	[Fact]
	public void Only_an_extension_the_dialog_listed_is_one_a_dot_of_the_name_is_not()
	{
		var png = new List<CWikiFileType> { CWikiFileType.Png };
		var video = new List<CWikiFileType> { CWikiFileType.Webm, CWikiFileType.Mp4 };
		// A unit's name, a version: the dot is the name's, and the type's extension goes after it.
		Assert.Equal("/a/3. Panzer-Division.png", CWikiFileType.Chosen("/a/3. Panzer-Division", png, 0));
		Assert.Equal("/a/Barbarossa v1.2.png", CWikiFileType.Chosen("/a/Barbarossa v1.2", png, 0));
		Assert.Equal("/a/a.b.c.png", CWikiFileType.Chosen("/a/a.b.c", png, 0));
		// The listed extension in another case is still the type's, kept as typed.
		Assert.Equal("/a/war.PNG", CWikiFileType.Chosen("/a/war.PNG", png, 0));
		// Another kind's extension is no extension of this saving.
		Assert.Equal("/a/war.mkv.png", CWikiFileType.Chosen("/a/war.mkv", png, 0));
		Assert.Equal("/a/war.mkv.webm", CWikiFileType.Chosen("/a/war.mkv", video, 0));
		Assert.Equal("/a/war.png.mp4", CWikiFileType.Chosen("/a/war.png", video, 1));
		// A folder with a dot does not count; only the file's own name does.
		Assert.Equal("/a.b/war.csv", CWikiFileType.Chosen("/a.b/war", new List<CWikiFileType> { CWikiFileType.Csv }, 0));
	}
}
