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
	/// With <paramref name="secondGerman"/>, a second German division in Ciechanow from the 1st.
	/// </summary>
	private static CWikiRecord Record(CMap map, bool secondGerman = false)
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
		if (secondGerman)
		{
			record.TableNamed("unit_created")!.Add(Day(1), 9, ger, (int)EUnitKind.Division, 3, 0, 0, 0);
			record.TableNamed("unit_month")!.Add(Day(1), 9, ger, 300_000, 3, 0, -1);
		}
		record.TableNamed("war_started")!.Add(Day(2) + 12, 1, ger, pol);
		record.TableNamed("war_side")!.Add(Day(2) + 12, 1, ger, 1, 1, 0, 0);
		record.TableNamed("war_side")!.Add(Day(2) + 12, 1, pol, 0, 1, 0, 0);
		record.TableNamed("province_controller")!.Add(Day(4) + 10, 1, pol, ger);
		record.TableNamed("unit_moved")!.Add(Day(4) + 11, 8, 3);
		record.TableNamed("battle_ended")!.Add(Day(5), 1, 0, 1);
		record.TableNamed("battle_unit")!.Add(Day(5), 1, 8, pol, 2, 0, 0, 0, 0, 0, 100_000);
		record.TableNamed("unit_month")!.Add(Day(9), 7, ger, 400_000, 2, 0, -1);
		record.TableNamed("unit_month")!.Add(Day(9), 8, pol, 440_000, 3, 0, -1);
		if (secondGerman)
		{
			record.TableNamed("unit_month")!.Add(Day(9), 9, ger, 300_000, 3, 0, -1);
		}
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
	public void As_many_frames_a_second_as_days_gives_the_frames_every_video_gave_a_day_each_at_its_last_hour()
	{
		CMap map = Map();
		var view = new CWikiMapView(0, 0, 6, 4);
		foreach (int speed in new[] { 1, 2, 8 })
		{
			var video = new CWikiWarVideo(Record(map), map, view, Day(1), Day(8) + 23, speed, captionSeconds: 1, daysPerSecond: speed);
			var frames = new List<CWikiVideoFrame>();
			while (video.Next() is { } frame)
			{
				frames.Add(frame);
			}
			Assert.Equal(Enumerable.Range(1, 8).Select(d => Day(d) + 23), frames.Select(f => f.Hour));
			// The same frames as with the days a second left out, as every caller gave them before they were their own.
			List<CWikiVideoFrame> before = Walk(Record(map), map, speed);
			Assert.Equal(before.Select(f => (f.Hour, f.Date, f.Caption, f.CaptionDate)), frames.Select(f => (f.Hour, f.Date, f.Caption, f.CaptionDate)));
			Assert.Equal(before.Select(f => string.Join(" ", Borders(f).Holders.OrderBy(h => h.Key))), frames.Select(f => string.Join(" ", Borders(f).Holders.OrderBy(h => h.Key))));
		}
	}

	[Fact]
	public void A_frame_shorter_than_a_day_shows_the_war_at_its_own_hour()
	{
		CMap map = Map();
		// A day a second at eight frames: a frame every three hours, the last of each three.
		var video = new CWikiWarVideo(Record(map), map, new CWikiMapView(0, 0, 6, 4), Day(1), Day(8) + 23, 8, captionSeconds: 1, daysPerSecond: 1);
		Assert.Equal(64, video.Frames);
		var frames = new List<CWikiVideoFrame>();
		while (video.Next() is { } frame)
		{
			frames.Add(frame);
		}
		Assert.Equal(64, frames.Count);
		Assert.Equal(Day(1) + 2, frames[0].Hour);
		Assert.Equal(Day(1) + 5, frames[1].Hour);
		Assert.Equal("1 September 1939", frames[7].Date);
		Assert.Equal(Day(1) + 23, frames[7].Hour);
		Assert.Equal("2 September 1939", frames[8].Date);
		// Germany declares war on the 2nd at noon: no front at eleven, the front at two.
		CWikiVideoFrame eleven = frames.Single(f => f.Hour == Day(2) + 11), two = frames.Single(f => f.Hour == Day(2) + 14);
		Assert.Empty(Borders(eleven).Stressed);
		Assert.True(Borders(two).IsStressed(1, 2));
		Assert.Equal("Germany declares war on Poland", two.Caption);
		// Mlawa taken on the 4th at ten: Poland's at eight, Germany's at eleven.
		Assert.Equal("POL", Borders(frames.Single(f => f.Hour == Day(4) + 8)).Holders[1]);
		Assert.Equal("GER", Borders(frames.Single(f => f.Hour == Day(4) + 11)).Holders[1]);
		// Each day's last frame as a frame a day shows it.
		List<CWikiVideoFrame> daily = Walk(Record(map), map);
		Assert.Equal(daily.Select(f => string.Join(" ", Borders(f).Holders.OrderBy(h => h.Key))),
			frames.Where(f => f.Hour % CGameState.HoursPerDay == 23).Select(f => string.Join(" ", Borders(f).Holders.OrderBy(h => h.Key))));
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

	/// <summary>Every frame of the fixture's video in a shading and with an overlay, the video beside them.</summary>
	private static (CWikiWarVideo Video, List<CWikiVideoFrame> Frames) WalkIn(CWikiRecord r, CMap map, EWikiMapMode? shading = null, EWikiVideoOverlay? overlay = null)
	{
		var view = new CWikiMapView(0, 0, 6, 4);
		CWikiWarVideo video = shading is null && overlay is null
			? new CWikiWarVideo(r, map, view, Day(1), Day(8) + 23, 2, captionSeconds: 1)
			: new CWikiWarVideo(r, map, view, Day(1), Day(8) + 23, 2, captionSeconds: 1, shading ?? EWikiMapMode.Factions, overlay ?? EWikiVideoOverlay.Numbers);
		var frames = new List<CWikiVideoFrame>();
		while (video.Next() is { } frame)
		{
			frames.Add(frame);
		}
		return (video, frames);
	}

	private static (byte R, byte G, byte B) Mix((byte R, byte G, byte B) from, (byte R, byte G, byte B) to, double fade) =>
		((byte)Math.Round(from.R + (to.R - from.R) * fade), (byte)Math.Round(from.G + (to.G - from.G) * fade), (byte)Math.Round(from.B + (to.B - from.B) * fade));

	[Fact]
	public void By_default_a_video_is_in_the_factions_shading_with_the_armies_figures_and_the_sides_legend_as_it_always_was()
	{
		CMap map = Map();
		(CWikiWarVideo video, List<CWikiVideoFrame> frames) = WalkIn(Record(map), map);
		Assert.Equal(EWikiMapMode.Factions, video.Mode);
		Assert.Equal(EWikiMapMode.Factions, video.Scene.Mode);
		Assert.Equal(EWikiVideoOverlay.Numbers, video.Overlay);
		// Each frame's layers as before the choices: the borders, then the armies' figures - no fills of its own.
		Assert.All(frames, frame => Assert.Equal(new[] { typeof(CWikiMapBorders), typeof(CWikiMapItems<CWikiMapLabel>) },
			frame.Moment.Layers.Select(layer => layer.GetType())));
		// The legend: each side in its colour, then the neutrals' paper - Germany and Poland at war in no faction, the others at war.
		(byte ar, byte ag, byte ab) = CWikiVideoSides.OthersColour;
		(byte pr, byte pg, byte pb) = CWikiMapColouring.Pale;
		Assert.Equal(new[] { (CWikiMapShade.Colour(ar, ag, ab), "Others at war"), (CWikiMapShade.Colour(pr, pg, pb), "Neutral") }, video.Legend);
		// The factions' tint and fade the video's own.
		CWikiMapColouring colouring = CWikiMapColouring.Of(video.Scene, frames[2].Moment, video.Mode);
		(byte gr, byte gg, byte gb) = CWikiMapPainter.Colour(video.Scene.Countries["GER"]);
		Assert.Equal(Mix(CWikiVideoSides.OthersColour, (gr, gg, gb), CWikiWarVideo.FactionTint), colouring.Colour(2));
		// The same frames, asked for by name.
		(CWikiWarVideo named, List<CWikiVideoFrame> namedFrames) = WalkIn(Record(map), map, EWikiMapMode.Factions, EWikiVideoOverlay.Numbers);
		Assert.Equal(video.Legend, named.Legend);
		for (int i = 0; i < frames.Count; i++)
		{
			Assert.Equal(CWikiMapPainter.Paint(map.ProvinceAt, video.Scene, frames[i].Moment, video.Mode, 12, 8),
				CWikiMapPainter.Paint(map.ProvinceAt, named.Scene, namedFrames[i].Moment, named.Mode, 12, 8));
		}
	}

	[Fact]
	public void The_political_shading_colours_the_land_by_its_holder_and_has_no_legend_of_sides()
	{
		CMap map = Map();
		(CWikiWarVideo video, List<CWikiVideoFrame> frames) = WalkIn(Record(map), map, EWikiMapMode.Political);
		Assert.Equal(EWikiMapMode.Political, video.Scene.Mode);
		Assert.Empty(video.Legend);
		// The 5th: Mlawa, Poland's, held by Germany since the 4th - in Germany's colour; Ciechanow in Poland's.
		CWikiMapColouring colouring = CWikiMapColouring.Of(video.Scene, frames[4].Moment, video.Mode);
		Assert.Equal(CWikiMapPainter.Colour(video.Scene.Countries["GER"]), colouring.Colour(1));
		Assert.Equal(CWikiMapPainter.Colour(video.Scene.Countries["POL"]), colouring.Colour(3));
		// The 1st: Mlawa still Poland's.
		Assert.Equal(CWikiMapPainter.Colour(video.Scene.Countries["POL"]), CWikiMapColouring.Of(video.Scene, frames[0].Moment, video.Mode).Colour(1));
		// Not the factions': Germany's land in the others' amber.
		Assert.NotEqual(CWikiMapColouring.Of(video.Scene, frames[4].Moment, EWikiMapMode.Factions).Colour(2), colouring.Colour(2));
	}

	[Fact]
	public void The_mixed_shading_fades_a_side_a_little_and_a_neutral_more_and_has_no_legend_of_sides()
	{
		CMap map = Map();
		(CWikiWarVideo video, List<CWikiVideoFrame> frames) = WalkIn(Record(map), map, EWikiMapMode.Mixed);
		Assert.Empty(video.Legend);
		(byte gr, byte gg, byte gb) = CWikiMapPainter.Colour(video.Scene.Countries["GER"]);
		(byte, byte, byte) paper = CWikiMapPainter.Colour(EWikiMapRole.Other);
		// The 1st, at peace and in no faction: Germany's land a neutral's, faded the more.
		Assert.Equal(Mix((gr, gg, gb), paper, CWikiMapColouring.OtherFade), CWikiMapColouring.Of(video.Scene, frames[0].Moment, video.Mode).Colour(2));
		// The 3rd, at war: on a side, faded a little - the land of a side given a side's role.
		Assert.Equal(CWikiMapShade.Of(CWikiWarVideo.SideRole), frames[2].Moment.Layers.OfType<CWikiMapFills>().Single().Shades[2]);
		Assert.Equal(Mix((gr, gg, gb), paper, CWikiMapColouring.SideFade), CWikiMapColouring.Of(video.Scene, frames[2].Moment, video.Mode).Colour(2));
	}

	[Fact]
	public void Nothing_draws_nothing_over_the_land_and_the_counters_stand_where_the_divisions_do()
	{
		CMap map = Map();
		(_, List<CWikiVideoFrame> nothing) = WalkIn(Record(map), map, overlay: EWikiVideoOverlay.Nothing);
		Assert.All(nothing, frame => Assert.Equal(new[] { typeof(CWikiMapBorders) }, frame.Moment.Layers.Select(layer => layer.GetType())));

		(CWikiWarVideo video, List<CWikiVideoFrame> counted) = WalkIn(Record(map), map, overlay: EWikiVideoOverlay.Counters);
		static List<CWikiMapMarker> Counters(CWikiVideoFrame frame) => frame.Moment.Layers.OfType<CWikiMapItems<CWikiMapMarker>>().Single().Items;
		Assert.Empty(counted.SelectMany(frame => frame.Moment.Layers.OfType<CWikiMapItems<CWikiMapLabel>>()));
		// The 1st, at peace and in no faction: neither division is counted, as neither army's men are.
		Assert.Empty(Counters(counted[0]));
		// The 3rd: the German division in Soldau and the Polish one on its way from Mlawa to Ciechanow, where it arrives on the
		// 4th - the record keeps no setting out, so it is estimated as its arrival in Mlawa, the 1st, as that is less than four
		// days before - a division's counter each; the one standing first. Both others at war, in no faction, whose land is
		// all the others' amber: each counter in its owner's own colour, so that the two enemies are told apart.
		Assert.Equal(new[] { (2, 1, false), (1, 1, true) }, Counters(counted[2]).Select(c => (c.At.Province, c.Size, c.Between is not null)));
		// Each one division: drawn alone, no stack's plates and no figure.
		Assert.All(Counters(counted[2]), c => Assert.Equal(1, c.Count));
		Assert.Equal(new[] { video.Scene.Countries["GER"], video.Scene.Countries["POL"] }, Counters(counted[2]).Select(c => c.Shade));
		Assert.All(Counters(counted[2]), c => Assert.Equal("", c.Label));
		// The 5th: the Polish division moved to Ciechanow on the 4th.
		Assert.Equal(new[] { 2, 3 }, Counters(counted[4]).Select(c => c.At.Province));

		// In the political shading each in its owner's colour.
		(CWikiWarVideo political, List<CWikiVideoFrame> owned) = WalkIn(Record(map), map, EWikiMapMode.Political, EWikiVideoOverlay.Counters);
		Assert.Equal(new[] { political.Scene.Countries["GER"], political.Scene.Countries["POL"] }, Counters(owned[2]).Select(c => c.Shade));
	}

	[Fact]
	public void Two_others_at_war_standing_together_are_two_counters_never_one()
	{
		// A second German division in Ciechanow from the 1st: on the 5th it stands beside the Polish one that arrived there on
		// the 4th. Germany and Poland are both others at war, in no faction - one side by the legend, enemies all the same.
		CMap map = Map();
		foreach (EWikiMapMode shading in new[] { EWikiMapMode.Factions, EWikiMapMode.Political })
		{
			(CWikiWarVideo video, List<CWikiVideoFrame> frames) = WalkIn(Record(map, secondGerman: true), map, shading, EWikiVideoOverlay.Counters);
			List<CWikiMapMarker> counters = frames[4].Moment.Layers.OfType<CWikiMapItems<CWikiMapMarker>>().Single().Items;
			// In Ciechanow a German counter and a Polish one, a division each, in their owners' colours - not one of two
			// divisions in the others' amber.
			List<CWikiMapMarker> there = counters.Where(c => c.At.Province == 3).ToList();
			Assert.Equal(2, there.Count);
			Assert.All(there, c => Assert.Equal(1, c.Count));
			Assert.Equal(new[] { video.Scene.Countries["GER"], video.Scene.Countries["POL"] }.OrderBy(s => s.ToString()),
				there.Select(c => c.Shade).OrderBy(s => s.ToString()));
		}
	}

	[Fact]
	public void A_province_handed_over_never_shows_its_taker_before_its_sweep_begins()
	{
		// Mlawa changes hands on the 4th at ten with no division arriving: a handover, swept from that hour. At a day a second
		// and seven frames, a frame is 3.43 hours: the 24th's moment is 81.3 hours in, the 4th at 9:17, and its whole hour,
		// which the holders are walked to, the 4th at ten - the change's.
		CMap map = Map();
		var view = new CWikiMapView(0, 0, 6, 4);
		var video = new CWikiWarVideo(Record(map), map, view, Day(1), Day(8) + 23, 7, captionSeconds: 1, daysPerSecond: 1);
		CWikiMapRaster raster = CWikiMapRaster.Of(map.ProvinceAt, view);
		CWikiVideoEdges edges = CWikiVideoEdges.Of(raster);
		video.Sweep(raster, edges, new CWikiVideoChains(edges));
		var held = new List<(double Exact, long Hour, string Holder)>();
		while (video.Next() is { } frame)
		{
			held.Add((video.Exact, frame.Hour, Borders(frame).Holders[1]));
		}
		(double exact, long hour, string holder) = held[23];
		Assert.Equal(Day(4) + 10, hour);
		Assert.True(exact < hour, $"{exact}");
		// Poland's still, as the frame before: not Germany's for a frame and then Poland's again as its sweep begins.
		Assert.Equal("POL", holder);
		Assert.Equal("POL", held[24].Holder);
		// Once turned, Germany's for good.
		int turned = held.FindIndex(h => h.Holder == "GER");
		Assert.True(turned > 23);
		Assert.All(held.Skip(turned), h => Assert.Equal("GER", h.Holder));
		Assert.All(held.Take(turned), h => Assert.Equal("POL", h.Holder));
	}

	[Fact]
	public void Counters_and_numbers_draw_the_counters_and_letter_each_armys_men_onto_its_land()
	{
		CMap map = Map();
		(_, List<CWikiVideoFrame> counted) = WalkIn(Record(map), map, overlay: EWikiVideoOverlay.Counters);
		(_, List<CWikiVideoFrame> both) = WalkIn(Record(map), map, overlay: EWikiVideoOverlay.CountersAndNumbers);
		// The counters as the counters' overlay draws them, and no figure written over the land.
		Assert.Equal(counted.Select(f => string.Join(" ", f.Moment.Layers.OfType<CWikiMapItems<CWikiMapMarker>>().Single().Items.Select(c => c.At.Province))),
			both.Select(f => string.Join(" ", f.Moment.Layers.OfType<CWikiMapItems<CWikiMapMarker>>().Single().Items.Select(c => c.At.Province))));
		Assert.Empty(both.SelectMany(frame => frame.Moment.Layers.OfType<CWikiMapItems<CWikiMapLabel>>()));
		Assert.All(counted, frame => Assert.Empty(frame.Letters));
		// The 1st, at peace: no army large enough. The 3rd, at war: the German army's men and the Polish army's, rounded to
		// three figures, each on its own land in its holder's side's colour - the others' amber.
		Assert.Empty(both[0].Letters);
		Assert.Equal(new[] { "51,500", "40,000" }, both[2].Letters.Select(l => l.Text));
		Assert.All(both[2].Letters, l => Assert.Equal(CWikiVideoSides.OthersColour, l.Colour));
	}

	[Fact]
	public void A_counters_size_mark_grows_by_fives_from_a_division()
	{
		Assert.Equal(new[] { 1, 2, 2, 3, 3, 4, 4, 5, 5 },
			new[] { 1, 2, 5, 6, 25, 26, 125, 126, 1000 }.Select(CWikiWarVideo.CounterSize));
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
