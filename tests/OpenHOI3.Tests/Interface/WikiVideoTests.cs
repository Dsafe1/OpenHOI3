using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;
using OpenHOI3.Tests.Content;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A video of the war (<c>docs/mechanics/video.md</c>): each day's holders and front from the record, the armies' men
/// interpolated between the months, the captions from the record's events and their turns, the factions' colours and the
/// lines between provinces cut from the raster.
/// </summary>
public sealed class WikiVideoTests : IDisposable
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"GER_ADJ" => "German",
		"POL_ADJ" => "Polish",
		_ => key,
	};

	private readonly string _root = Path.Combine(Path.GetTempPath(), "openhoi3-wikivideo-" + Guid.NewGuid().ToString("N"));

	public void Dispose()
	{
		if (Directory.Exists(_root))
		{
			Directory.Delete(_root, recursive: true);
		}
	}

	/// <summary>Three land provinces in a row, two pixels wide each: Soldau (2) in the west, Mlawa (1) in the middle, Ciechanow (3) in the east.</summary>
	private CMap Map()
	{
		void Write(string relative, byte[] content)
		{
			string path = Path.Combine(_root, relative.Replace('/', Path.DirectorySeparatorChar));
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllBytes(path, content);
		}
		Write("map/default.map", Encoding.Latin1.GetBytes("max_provinces = 4\ndefinitions = \"definition.csv\"\nprovinces = \"provinces.bmp\"\n"));
		Write("map/definition.csv", Encoding.Latin1.GetBytes("province;red;green;blue;x;x\n1;10;0;0;Mlawa;x\n2;20;0;0;Soldau;x\n3;30;0;0;Ciechanow;x\n"));
		Write("map/adjacencies.csv", Encoding.Latin1.GetBytes("From;To;Type;Through;Comment\n-1;-1;;-1;-1\n"));
		(byte, byte, byte) a = (10, 0, 0), b = (20, 0, 0), c = (30, 0, 0);
		var row = new[] { b, b, a, a, c, c };
		Write("map/provinces.bmp", TestBitmap.Rgb24(6, new[] { row, row, row, row }));
		return CMap.Load(CDirectorySettings.At(_root), _ => { });
	}

	private static long Day(int day) => (long)new CDate(1939, 9, day).DayNumber * CGameState.HoursPerDay;

	/// <summary>
	/// The game on 10 September 1939, as its record tells it: a German division in Soldau and a Polish one in Mlawa from the
	/// 1st, their months' strengths on the 1st and the 9th; Germany declaring war on Poland on the 2nd at noon; Mlawa,
	/// Poland's capital, taken by Germany on the 4th at ten; the Polish division losing 100,000 points in a land battle ended on the 5th.
	/// </summary>
	private static CWikiRecord Record(CMap map)
	{
		var state = new CGameState(new CDate(1939, 9, 10),
			new[]
			{
				new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false) { Owner = Pol, Controller = Ger },
				new CProvince(2, "Soldau", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(3, "Ciechanow", isSea: false) { Owner = Pol, Controller = Pol },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 2, Color = new CColor(0.4f, 0.4f, 0.4f, 1f) },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 1, Color = new CColor(0.8f, 0.3f, 0.3f, 1f) },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		CPlaythrough record = state.Playthrough;
		int ger = record.Texts.Of("GER"), pol = record.Texts.Of("POL");
		record.TableNamed("unit_created")!.Add(Day(1), 7, ger, (int)EUnitKind.Division, 2, 0, 0, 0);
		record.TableNamed("unit_created")!.Add(Day(1), 8, pol, (int)EUnitKind.Division, 1, 0, 0, 0);
		record.TableNamed("unit_month")!.Add(Day(1), 7, ger, 400_000, 2, 0, -1);
		record.TableNamed("unit_month")!.Add(Day(1), 8, pol, 500_000, 1, 0, -1);
		record.TableNamed("war_started")!.Add(Day(2) + 12, 1, ger, pol);
		record.TableNamed("war_side")!.Add(Day(2) + 12, 1, ger, 1, 1, 0, 0);
		record.TableNamed("war_side")!.Add(Day(2) + 12, 1, pol, 0, 1, 0, 0);
		record.TableNamed("province_controller")!.Add(Day(4) + 10, 1, pol, ger);
		record.TableNamed("unit_moved")!.Add(Day(4) + 11, 8, 3);
		record.TableNamed("battle_ended")!.Add(Day(5), 1, 0, 1);
		record.TableNamed("battle_unit")!.Add(Day(5), 1, 8, pol, 2, 0, 0, 0, 0, 0, 100_000);
		record.TableNamed("unit_month")!.Add(Day(9), 7, ger, 400_000, 2, 0, -1);
		record.TableNamed("unit_month")!.Add(Day(9), 8, pol, 440_000, 3, 0, -1);
		return new CWikiRecord(state, new CWikiWords(Localise)) { Map = map };
	}

	private static List<CWikiVideoFrame> Walk(CWikiRecord r, CMap map, int fps = 2) => WalkWithArmies(r, map, fps).Frames;

	/// <summary>The frames, and each frame's armies' men before they are placed: in a view six pixels wide no two figures fit.</summary>
	private static (List<CWikiVideoFrame> Frames, List<List<string>> Armies) WalkWithArmies(CWikiRecord r, CMap map, int fps = 2)
	{
		var video = new CWikiWarVideo(r, map, new CWikiMapView(0, 0, 6, 4), Day(1), Day(8) + 23, fps, captionSeconds: 1);
		var frames = new List<CWikiVideoFrame>();
		var armies = new List<List<string>>();
		while (video.Next() is { } frame)
		{
			frames.Add(frame);
			armies.Add(video.Armies.Select(a => CWikiWords.Figure(a.Men)).ToList());
		}
		return (frames, armies);
	}

	private static CWikiMapBorders Borders(CWikiVideoFrame frame) => frame.Moment.Layers.OfType<CWikiMapBorders>().Single();

	private static List<string> Labels(CWikiVideoFrame frame) =>
		frame.Moment.Layers.OfType<CWikiMapItems<CWikiMapLabel>>().SelectMany(l => l.Items).Select(l => l.Text).ToList();

	[Fact]
	public void Each_day_shows_who_held_each_province_at_its_end_the_records_later_changes_undone()
	{
		CMap map = Map();
		List<CWikiVideoFrame> frames = Walk(Record(map), map);
		Assert.Equal(8, frames.Count);
		Assert.Equal("1 September 1939", frames[0].Date);
		Assert.Equal("POL", Borders(frames[0]).Holders[1]);
		Assert.Equal("POL", Borders(frames[2]).Holders[1]);
		Assert.Equal("GER", Borders(frames[3]).Holders[1]);
		Assert.Equal("GER", Borders(frames[7]).Holders[2]);
	}

	[Fact]
	public void The_front_is_stressed_only_where_enemies_land_meets()
	{
		CMap map = Map();
		List<CWikiVideoFrame> frames = Walk(Record(map), map);
		Assert.Empty(Borders(frames[0]).Stressed);
		Assert.True(Borders(frames[1]).IsStressed(1, 2));
		Assert.False(Borders(frames[1]).IsStressed(1, 3));
		Assert.True(Borders(frames[3]).IsStressed(1, 3));
		Assert.False(Borders(frames[3]).IsStressed(1, 2));
	}

	[Fact]
	public void The_captions_tell_the_war_declared_and_the_capital_taken_with_the_day_each_tells_of()
	{
		CMap map = Map();
		List<CWikiVideoFrame> frames = Walk(Record(map), map);
		Assert.Equal("", frames[0].Caption);
		Assert.Equal("Germany declares war on Poland", frames[1].Caption);
		Assert.Equal("2 September 1939", frames[1].CaptionDate);
		Assert.Contains(frames, f => f.Caption == "Germany takes Mlawa" && f.CaptionDate == "4 September 1939");
	}

	[Fact]
	public void An_armys_men_are_written_over_its_land_falling_at_its_battle_and_between_the_months_evenly()
	{
		CMap map = Map();
		(List<CWikiVideoFrame> frames, List<List<string>> armies) = WalkWithArmies(Record(map), map);
		// The 1st, at peace: an army facing no enemy is written only from 250,000 men.
		Assert.Empty(armies[0]);
		Assert.Empty(Labels(frames[0]));
		// The 3rd, at war: the German division at its months' 400,000 points, a point a hundred men; the Polish one between its
		// months' 500,000 and 440,000, the 40,000 its battle's 100,000 leave given back spread over the eight days - 71 hours of 192.
		Assert.Equal(new[] { "51,479", "40,000" }, armies[2]);
		// In a view six pixels wide no figure fits clear of the legend's corner: left out rather than written over it.
		Assert.Empty(Labels(frames[2]));
		// The 5th: the battle has taken its 100,000 off, and 119 hours of the 40,000 are given back.
		Assert.Contains("42,479", armies[4]);
	}

	[Fact]
	public void A_divisions_strength_steps_down_at_each_battle_and_the_rest_of_the_month_is_spread()
	{
		var division = new CWikiVideoArmies.CDivision { Id = 1 };
		division.Months.Add((0, 1000));
		division.Months.Add((100, 900));
		division.Losses.Add((50, 300));
		Assert.Equal(1000, CWikiVideoArmies.Strength(division, 0));
		// Half way: the battle's 300 off, and half of the 200 given back over the month.
		Assert.Equal(1000 - 300 + 100, CWikiVideoArmies.Strength(division, 50));
		Assert.Equal(900, CWikiVideoArmies.Strength(division, 100));
		Assert.Equal(900, CWikiVideoArmies.Strength(division, 500));
	}

	[Fact]
	public void A_caption_is_held_and_the_weightiest_waiting_comes_next_and_a_stale_one_is_dropped()
	{
		var captioner = new CWikiVideoCaptioner(hold: 4, least: 2, stale: 4);
		captioner.Add(new CWikiVideoCaption(0, 1, "small"), 0);
		captioner.Add(new CWikiVideoCaption(0, 5, "big"), 0);
		Assert.Equal("big", captioner.At(0)?.Text);
		Assert.Equal("big", captioner.At(3)?.Text);
		Assert.Equal("small", captioner.At(4)?.Text);
		// Half again as weighty, once the shown has been held its least: it gives way.
		captioner.Add(new CWikiVideoCaption(0, 2, "late"), 5);
		Assert.Equal("small", captioner.At(5)?.Text);
		Assert.Equal("late", captioner.At(6)?.Text);
		Assert.Equal("late", captioner.At(8)?.Text);
		// Waiting longer than four frames: dropped.
		captioner.Add(new CWikiVideoCaption(0, 1, "old"), 9);
		captioner.Add(new CWikiVideoCaption(0, 9, "heavy"), 10);
		Assert.Equal("heavy", captioner.At(10)?.Text);
		Assert.Null(captioner.At(20));
	}

	[Fact]
	public void The_factions_mode_colours_a_side_its_factions_colour_tinted_and_the_land_of_none_pale()
	{
		var scene = new CWikiMapScene { View = new CWikiMapView(0, 0, 4, 4) };
		scene.Sides.Add((CWikiMapShade.Colour(100, 100, 100), "Axis"));
		scene.Countries["GER"] = CWikiMapShade.Colour(200, 100, 0);
		scene.Countries["SWE"] = CWikiMapShade.Colour(0, 0, 200);
		var moment = new CWikiMapMoment();
		var borders = new CWikiMapBorders();
		borders.Holders[1] = "GER";
		borders.Sides[1] = 1;
		borders.Holders[2] = "SWE";
		moment.Layers.Add(borders);
		CWikiMapColouring colouring = CWikiMapColouring.Of(scene, moment, EWikiMapMode.Factions);
		Assert.Equal(((byte)118, (byte)100, (byte)82), colouring.Colour(1));
		Assert.Equal(((byte)170, (byte)167, (byte)216), colouring.Colour(2));
	}

	[Fact]
	public void The_lines_between_provinces_are_cut_from_the_raster_runs_joined()
	{
		int[,] ids = { { 1, 1, 2 }, { 1, 1, 2 }, { 3, 3, 3 } };
		CWikiMapRaster raster = CWikiMapRaster.Of((x, y) => x is >= 0 and < 3 && y is >= 0 and < 3 ? ids[2 - y, x] : 0, new CWikiMapView(0, 0, 3, 3));
		CWikiVideoEdges edges = CWikiVideoEdges.Of(raster);
		Assert.Equal(new[] { (2, 0, 2, 2) }, edges.Between(1, 2));
		Assert.Equal(new[] { (0, 2, 2, 2) }, edges.Between(3, 1));
		Assert.Equal(new[] { (2, 2, 3, 2) }, edges.Between(2, 3));
	}

	[Fact]
	public void A_view_is_widened_to_the_pictures_shape_about_its_middle()
	{
		CWikiMapView view = CWikiVideoArea.Shape(100, 100, 200, 300, 16.0 / 9, 2000);
		Assert.Equal(new CWikiMapView(-28, 100, 356, 200), view);
	}

	[Fact]
	public void A_view_past_the_worlds_rows_is_cut_to_them()
	{
		// The base game's map, 5,616 by 2,160: its whole width at 16:9 would be 3,159 rows, from -467, past both edges. A war's
		// view as large is cut to the world's rows, 10% to 93% - 216 to 2,009 - and its sides with them about its middle.
		const int width = 5616, height = 2160;
		CWikiMapView shaped = CWikiVideoArea.Shape(0, height * CWikiVideoArea.WorldSouth, width, height * CWikiVideoArea.WorldNorth, 16.0 / 9, height);
		Assert.Equal(new CWikiMapView(0, -467, 5616, 3159), shaped);
		CWikiMapView kept = CWikiVideoArea.KeptToRows(shaped, 16.0 / 9, height);
		Assert.Equal(new CWikiMapView(1214, 216, 3187, 1793), kept);
		// A view inside the rows is left as it is.
		var europe = new CWikiMapView(1800, 1200, 1600, 900);
		Assert.Equal(europe, CWikiVideoArea.KeptToRows(europe, 16.0 / 9, height));
	}

	[Fact]
	public void The_world_keeps_its_whole_width_letterboxed_on_its_rows()
	{
		// The world preset's view is the whole width shaped to 16:9, not cut: the rows outside 216 to 2,008.8 - 683 above
		// and as many below, of 3,159 - are the film's bands, some 234 rows of 1,080 each.
		const int width = 5616, height = 2160;
		var world = new CWikiMapView(0, -467, 5616, 3159);
		Assert.Equal(world, CWikiVideoArea.Shape(0, height * CWikiVideoArea.WorldSouth, width, height * CWikiVideoArea.WorldNorth, 16.0 / 9, height));
		CWikiVideoBands bands = CWikiVideoArea.Bands("world", world, height);
		Assert.True(bands.Any);
		Assert.Equal(683.2 / 3159, bands.Top, 6);
		Assert.Equal(683.0 / 3159, bands.Bottom, 6);
		Assert.Equal(234, Math.Round(bands.Top * 1080));
		Assert.Equal(bands, CWikiVideoArea.Bands("WORLD", world, height));
		// Any other area has none, a box typed past the rows too.
		Assert.False(CWikiVideoArea.Bands("europe", new CWikiMapView(1800, 1200, 1600, 900), height).Any);
		Assert.False(CWikiVideoArea.Bands("0,-467,5616,3159", world, height).Any);
		// A view inside the rows would have none.
		Assert.Equal(CWikiVideoBands.None, CWikiVideoBands.Outside(new CWikiMapView(1800, 1200, 1600, 600), 216, 2008.8));
	}

	[Fact]
	public void The_world_preset_is_the_maps_whole_width_and_a_country_preset_is_still_cut_to_the_rows()
	{
		CMap map = Map();
		CWikiRecord r = Record(map);
		// The map of three provinces is 6 by 4: the world is its 6 columns, 3 or 4 rows high at 16:9, past the map's rows.
		CWikiMapView world = CWikiVideoArea.View("world", r.State, map, 16.0 / 9)!.Value;
		Assert.Equal((0, 6), (world.X, world.Width));
		CWikiVideoBands bands = CWikiVideoArea.Bands("world", world, map.Height);
		Assert.True(bands.Any);
		// A preset grown past the rows is cut to them as before: no band, never taller than the rows.
		CWikiMapView east = CWikiVideoArea.View("east", r.State, map, 16.0 / 9)!.Value;
		Assert.True(east.Height <= map.Height * (CWikiVideoArea.WorldNorth - CWikiVideoArea.WorldSouth) + 1, east.ToString());
		Assert.False(CWikiVideoArea.Bands("east", east, map.Height).Any);
	}
}
