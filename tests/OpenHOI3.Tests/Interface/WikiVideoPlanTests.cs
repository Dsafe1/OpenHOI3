using System;
using System.IO;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Settings;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A video made in the game (<c>docs/mechanics/video.md</c>, section 8): the export dialog filled for a war's page and for
/// any other, a page's map framed for a film, the checks on what was typed, the file's name, and finding ffmpeg.
/// </summary>
public sealed class WikiVideoPlanTests : IDisposable
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private readonly string _root = Path.Combine(Path.GetTempPath(), "openhoi3-wikivideoplan-" + Guid.NewGuid().ToString("N"));

	public void Dispose()
	{
		if (Directory.Exists(_root))
		{
			Directory.Delete(_root, recursive: true);
		}
	}

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		_ => key,
	};

	private static long Day(int month, int day) => (long)new CDate(1939, month, day).DayNumber * CGameState.HoursPerDay;

	/// <summary>The game on 10 October 1939, its record begun on 1 September: Germany at war with Poland from the 3rd at noon, ended on 6 October.</summary>
	private static CWikiRecord Record(bool ended, CDate? today = null)
	{
		var state = new CGameState(today ?? new CDate(1939, 10, 10),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false) { Owner = Pol, Controller = Pol } },
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 1 },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		CPlaythrough record = state.Playthrough;
		int ger = record.Texts.Of("GER"), pol = record.Texts.Of("POL");
		record.TableNamed("unit_created")!.Add(Day(9, 1), 7, ger, 0, 1, 0, 0, 0);
		record.TableNamed("war_started")!.Add(Day(9, 3) + 12, 1, ger, pol);
		if (ended)
		{
			record.TableNamed("war_ended")!.Add(Day(10, 6) + 5, 1, 0, pol, ger);
		}
		return new CWikiRecord(state, new CWikiWords(Localise));
	}

	private static CWikiPage WarPage() => new(new CWikiAddress(EWikiKind.War, "1"), "Fall Weiss")
	{
		InfoboxMap = new CWikiMapScene { View = new CWikiMapView(1000, 500, 100, 50) },
	};

	[Fact]
	public void A_wars_page_is_filmed_over_its_own_map_from_its_declaration_to_its_end_slowed_as_it_is_short()
	{
		CWikiVideoPlan plan = CWikiVideoPlan.For(Record(ended: true), WarPage(), 5000, 2000, 16.0 / 9, until: null);
		Assert.Equal(CWikiVideoPlan.PageRegion, plan.Region);
		Assert.Equal("Fall Weiss", plan.Title);
		Assert.Equal("1939-09-03", plan.From);
		Assert.Equal("1939-10-06", plan.To);
		Assert.Equal(34, plan.Days);
		// 34 days: two a second, so that it lasts some seventeen seconds rather than four - at 30 frames a second, 510 of them.
		Assert.Equal(2, plan.DaysPerSecond);
		Assert.Equal(30, plan.FramesPerSecond);
		Assert.Equal(510, plan.Frames);
		Assert.Equal(17, plan.Seconds);
		Assert.Equal(new CWikiMapView(890, 435, 320, 180), plan.PageView);
		// Kept for the dialog's "This war's days", which puts them back.
		Assert.Equal(("1939-09-03", "1939-10-06", 2), plan.SubjectSpan);
	}

	[Fact]
	public void A_war_still_fought_is_filmed_to_today()
	{
		CWikiVideoPlan plan = CWikiVideoPlan.For(Record(ended: false), WarPage(), 5000, 2000, 16.0 / 9, until: null);
		Assert.Equal("1939-10-10", plan.To);
	}

	[Fact]
	public void Under_a_restricted_rule_a_film_ends_a_year_before_the_games_day_and_none_is_offered_before_the_record_is_a_year_old()
	{
		// 10 October 1940: a year back, of the game's 365 days, is 10 October 1939.
		CWikiRecord r = Record(ended: false, new CDate(1940, 10, 10));
		r.State.GamePlay.WikiIntel = EWikiIntelRule.Discovery;
		var reader = new CWikiAccess(r.State, r, "GER");
		long cut = CWikiRecord.HourOf(new CDate(1939, 10, 10)) + 23;
		Assert.Equal(cut, CWikiVideoPlan.LastHourFor(reader));
		Assert.True(CWikiVideoPlan.HasDays(reader));
		CWikiVideoPlan war = CWikiVideoPlan.For(r, WarPage(), 5000, 2000, 16.0 / 9, CWikiVideoPlan.LastHourFor(reader));
		Assert.Equal(cut, war.RecordTo);
		Assert.Equal(cut, war.Until);
		// The war still fought, filmed to the last day the reader may be shown, not today.
		Assert.Equal("1939-09-03", war.From);
		Assert.Equal("1939-10-10", war.To);
		CWikiVideoPlan other = CWikiVideoPlan.For(r, null, 5000, 2000, 16.0 / 9, CWikiVideoPlan.LastHourFor(reader));
		Assert.Equal("1939-10-10", other.To);
		// A day typed past it is cut to it, as a day past the record's end is.
		(int days, int frames) = (other.Days, other.Frames);
		other.To = "1940-10-10";
		Assert.Equal((days, frames), (other.Days, other.Frames));

		// Under the rule Open, to nobody's country, or from the end-of-game screen: the whole record.
		Assert.Null(CWikiVideoPlan.LastHourFor(new CWikiAccess(r.State, r, "")));
		Assert.Null(CWikiVideoPlan.LastHourFor(new CWikiAccess(r.State, r, "GER", endGame: true)));
		r.State.GamePlay.WikiIntel = EWikiIntelRule.Open;
		Assert.Null(CWikiVideoPlan.LastHourFor(new CWikiAccess(r.State, r, "GER")));

		// A record younger than a year has nothing to show: no film is offered.
		CWikiRecord young = Record(ended: true);
		young.State.GamePlay.WikiIntel = EWikiIntelRule.FogOfWar;
		Assert.False(CWikiVideoPlan.HasDays(new CWikiAccess(young.State, young, "GER")));
		Assert.True(CWikiVideoPlan.HasDays(new CWikiAccess(young.State, young, "")));
	}

	[Fact]
	public void Under_a_restricted_rule_a_war_begun_after_the_last_day_shown_is_filmed_as_any_other_page()
	{
		// 1 September 1940: a year back is 1 September 1939, two days before the war was declared.
		CWikiRecord r = Record(ended: true, new CDate(1940, 9, 1));
		r.State.GamePlay.WikiIntel = EWikiIntelRule.Discovery;
		CWikiVideoPlan plan = CWikiVideoPlan.For(r, WarPage(), 5000, 2000, 16.0 / 9, CWikiVideoPlan.LastHourFor(new CWikiAccess(r.State, r, "GER")));
		Assert.Equal("europe", plan.Region);
		Assert.Null(plan.SubjectSpan);
		Assert.Equal("1939-09-01", plan.From);
		Assert.Equal("1939-09-01", plan.To);
	}

	[Fact]
	public void Any_other_page_is_filmed_over_europe_for_the_whole_playthrough_its_map_offered()
	{
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Province, "1"), "Mlawa");
		var fold = new CWikiFold();
		fold.Blocks.Add(new CWikiBlock { MapStrip = new CWikiMapStrip { View = new CWikiMapView(10, 20, 30, 40) } });
		var section = new CWikiSection("History");
		section.Blocks.Add(new CWikiBlock { Fold = fold });
		page.Sections.Add(section);
		CWikiVideoPlan plan = CWikiVideoPlan.For(Record(ended: true), page, 5000, 2000, 16.0 / 9, until: null);
		Assert.Equal("europe", plan.Region);
		Assert.Equal("1939-09-01", plan.From);
		Assert.Equal("1939-10-10", plan.To);
		Assert.Equal(CWikiVideoPlan.DefaultDaysPerSecond, plan.DaysPerSecond);
		Assert.Equal(new CWikiMapView(10, 20, 30, 40), CWikiVideoPlan.ViewOf(page));
		Assert.NotNull(plan.PageView);
		// No days of its own to put back.
		Assert.Null(plan.SubjectSpan);
		// The factions' shading and the armies' figures, as every film was made before they could be chosen.
		Assert.Equal(EWikiMapMode.Factions, plan.Shading);
		Assert.Equal(EWikiVideoOverlay.Numbers, plan.Overlay);
	}

	[Fact]
	public void The_shading_is_one_of_the_wikis_map_modes_and_the_overlay_one_of_three_each_by_its_name()
	{
		Assert.Equal(CWikiMapColouring.Offered, new[] { "mixed", "POLITICAL", " factions " }.Select(name => CWikiVideoPlan.ShadingNamed(name)!.Value));
		// The roles' mode, which a player's notes may still name, is no film's.
		Assert.Null(CWikiVideoPlan.ShadingNamed("roles"));
		Assert.Null(CWikiVideoPlan.ShadingNamed(""));
		Assert.Null(CWikiVideoPlan.ShadingNamed("0"));
		Assert.Equal(new[] { EWikiVideoOverlay.Numbers, EWikiVideoOverlay.Counters, EWikiVideoOverlay.CountersAndNumbers, EWikiVideoOverlay.Nothing },
			CWikiVideoPlan.Overlays);
		Assert.Equal(CWikiVideoPlan.Overlays, new[] { "numbers", "Counters", "counters-and-numbers", "NOTHING" }.Select(name => CWikiVideoPlan.OverlayNamed(name)!.Value));
		Assert.Equal(EWikiVideoOverlay.CountersAndNumbers, CWikiVideoPlan.OverlayNamed("CountersAndNumbers"));
		Assert.Equal("counters-and-numbers", CWikiVideoPlan.NameOf(EWikiVideoOverlay.CountersAndNumbers));
		Assert.Null(CWikiVideoPlan.OverlayNamed("both"));
		Assert.Null(CWikiVideoPlan.OverlayNamed("1"));
		Assert.Equal("political", CWikiVideoPlan.NameOf(EWikiMapMode.Political));
		Assert.Equal("counters", CWikiVideoPlan.NameOf(EWikiVideoOverlay.Counters));
	}

	[Fact]
	public void A_pages_map_is_grown_by_a_quarter_of_its_larger_side_kept_on_the_map_and_shaped_to_the_picture()
	{
		// 150 by 100 after the margin, then at least 9% of the map's 2,000 rows high, then 16:9 about its middle.
		Assert.Equal(new CWikiMapView(890, 435, 320, 180), CWikiVideoPlan.Frame(new CWikiMapView(1000, 500, 100, 50), 5000, 2000, 16.0 / 9));
		// A view as large as the map, shaped to 16:9, would be 2,813 rows of a map of 2,000: it is cut to the world preset's
		// rows, 10% to 93% of the map, and its sides with them about its middle - no bands of no map above and below.
		Assert.Equal(new CWikiMapView(1024, 200, 2951, 1660), CWikiVideoPlan.Frame(new CWikiMapView(0, 0, 5000, 2000), 5000, 2000, 16.0 / 9));
	}

	/// <summary>A map of 5,000 by 2,000 pixels with two provinces drawn: one of 200 by 100 pixels, and one 600 further east and 300 north.</summary>
	private static CWikiMapPlaces Places() => new()
	{
		Shapes = new[]
		{
			default,
			new OpenHOI3.Content.Map.CProvinceShape(1000, 500, 1199, 599, 20000),
			new OpenHOI3.Content.Map.CProvinceShape(1700, 800, 1799, 899, 10000),
			default,
		},
		Width = 5000,
		Height = 2000,
	};

	[Fact]
	public void A_campaigns_or_a_wars_area_hugs_its_fighting_with_a_little_land_about_it()
	{
		// 200 by 100 pixels grown by 8% of 200 on each side, 232 by 132; at least 8% of the map's 2,000 rows, 160; then 16:9
		// about its middle - where a page's map grown by a quarter would be twice as wide.
		Assert.Equal(new CWikiMapView(958, 470, 284, 160), CWikiVideoFit.View(Places(), new[] { 1 }, 16.0 / 9));
		// Both, 800 by 400, grown by 64 on each side: 928 by 528, then widened to 16:9.
		Assert.Equal(new CWikiMapView(931, 436, 939, 528), CWikiVideoFit.View(Places(), new[] { 1, 2 }, 16.0 / 9));
		// A province not drawn is no fighting; none at all, no view.
		Assert.Equal(new CWikiMapView(958, 470, 284, 160), CWikiVideoFit.View(Places(), new[] { 1, 3 }, 16.0 / 9));
		Assert.Null(CWikiVideoFit.View(Places(), new[] { 3 }, 16.0 / 9));
	}

	[Fact]
	public void A_videos_region_is_zoomed_about_its_middle()
	{
		var view = new CWikiMapView(958, 470, 284, 160);
		Assert.Equal(view, CWikiVideoFit.Zoomed(view, 100, 16.0 / 9, 5000, 2000, keptToRows: true));
		// 200: half as wide and high, about the same middle; 50: twice.
		Assert.Equal(new CWikiMapView(1029, 510, 142, 80), CWikiVideoFit.Zoomed(view, 200, 16.0 / 9, 5000, 2000, keptToRows: true));
		Assert.Equal(new CWikiMapView(816, 390, 569, 320), CWikiVideoFit.Zoomed(view, 50, 16.0 / 9, 5000, 2000, keptToRows: true));
		// Widened past the map: no wider than it, and then cut to the world's rows as any region is.
		Assert.Equal(new CWikiMapView(1024, 200, 2951, 1660),
			CWikiVideoFit.Zoomed(new CWikiMapView(1000, 300, 3000, 1688), 50, 16.0 / 9, 5000, 2000, keptToRows: true));
	}

	[Fact]
	public void A_zoom_is_from_50_to_200_hundredths()
	{
		Assert.Equal(100, CWikiVideoFit.ZoomOf(null));
		Assert.Equal(150, CWikiVideoFit.ZoomOf("150"));
		Assert.Equal(150, CWikiVideoFit.ZoomOf(" 150% "));
		Assert.Equal(50, CWikiVideoFit.ZoomOf("50"));
		Assert.Equal(200, CWikiVideoFit.ZoomOf("200"));
		Assert.Null(CWikiVideoFit.ZoomOf("49"));
		Assert.Null(CWikiVideoFit.ZoomOf("201"));
		Assert.Null(CWikiVideoFit.ZoomOf("1.5"));
		Assert.Null(CWikiVideoFit.ZoomOf("-100"));
		CWikiVideoPlan plan = CWikiVideoPlan.For(Record(ended: true), WarPage(), 5000, 2000, 16.0 / 9, until: null);
		Assert.Equal(100, plan.Zoom);
		plan.Output = "war.webm";
		Assert.Null(plan.Fault(new CWikiWords(Localise)));
		plan.Zoom = 201;
		Assert.Contains("zoom is from 50% to 200%", plan.Fault(new CWikiWords(Localise)));
	}

	[Fact]
	public void An_area_names_a_campaign_or_a_war_by_its_number()
	{
		Assert.True(CWikiVideoFit.IsSubject("campaign:5336"));
		Assert.True(CWikiVideoFit.IsSubject("War:1"));
		Assert.False(CWikiVideoFit.IsSubject("europe"));
		// A record with no map frames none; a number of no war, none.
		Assert.Null(CWikiVideoFit.Subject(Record(ended: true), "war:1", 16.0 / 9));
		Assert.Null(CWikiVideoFit.Subject(Record(ended: true), "war:x", 16.0 / 9));
		Assert.Null(CWikiVideoFit.Subject(Record(ended: true), "campaign:9", 16.0 / 9));
	}

	[Fact]
	public void The_switchs_days_are_held_to_the_record_and_the_game()
	{
		long Hour(string day) => CWikiVideoPlan.Hour(day)!.Value;
		long began = Hour("1936-01-01"), war = Hour("1939-09-01");
		// A game past the war's start: 1 September 1939 to the game's hour.
		long late = Hour("1941-06-22") + 13;
		Assert.Equal((war, late), CWikiVideoPlan.SwitchSpan("", "", began, late));
		// A game from before it, with no first day given: the game's day, not "nothing between 1 September 1939 and ...".
		long early = Hour("1938-03-12") + 5;
		Assert.Equal((Hour("1938-03-12"), early), CWikiVideoPlan.SwitchSpan("", "", began, early));
		// The days given: a first day's first hour, a last day's last, held to the record and the game.
		Assert.Equal((Hour("1937-05-01"), Hour("1937-06-30") + 23), CWikiVideoPlan.SwitchSpan("1937-05-01", "1937.6.30", began, early));
		Assert.Equal((began, early), CWikiVideoPlan.SwitchSpan("1930-01-01", "1950-01-01", began, early));
		// A record begun after the default day: its first hour.
		Assert.Equal((Hour("1940-05-10") + 7, late), CWikiVideoPlan.SwitchSpan("", "", Hour("1940-05-10") + 7, late));
	}

	[Fact]
	public void What_was_typed_is_checked_before_a_video_is_made()
	{
		var w = new CWikiWords(Localise);
		var plan = new CWikiVideoPlan { RecordFrom = Day(9, 1), RecordTo = Day(10, 10), From = "1939-09-01", To = "1939-10-10", Output = "a.mp4" };
		Assert.Null(plan.Fault(w));
		Assert.Equal(40, plan.Days);
		// 8 days and 30 frames a second, 6.4 hours a frame: 39 days and the game's first hour of the 40th.
		Assert.Equal(147, plan.Frames);
		plan.FramesPerSecond = 8;
		Assert.Equal(40, plan.Frames);
		plan.From = "1939.9.5";
		Assert.Null(plan.Fault(w));
		plan.From = "the fifth";
		Assert.Contains("not a date", plan.Fault(w));
		plan.From = "1939-10-05";
		plan.To = "1939-10-01";
		Assert.Contains("before the first", plan.Fault(w));
		plan.From = "1940-01-01";
		plan.To = "1940-02-01";
		Assert.Contains("outside", plan.Fault(w));
		plan.From = "1939-09-01";
		plan.To = "1939-12-31";
		// Cut to the record: the days after the game's are no frames.
		Assert.Equal(40, plan.Frames);
		plan.DaysPerSecond = 0;
		Assert.Contains("days a second", plan.Fault(w));
		Assert.Equal(0, plan.Frames);
		plan.DaysPerSecond = 8;
		plan.FramesPerSecond = 0;
		Assert.Contains("frames a second are from 1 to 120", plan.Fault(w));
		plan.FramesPerSecond = 121;
		Assert.Contains("frames a second are from 1 to 120", plan.Fault(w));
		plan.FramesPerSecond = 120;
		Assert.Null(plan.Fault(w));
		plan.Region = CWikiVideoPlan.PageRegion;
		Assert.Contains("no map", plan.Fault(w));
		plan.Region = "east";
		plan.Output = " ";
		Assert.Contains("Name the file", plan.Fault(w));
	}

	[Fact]
	public void A_film_is_named_after_its_title_and_days_and_never_written_over_one_there()
	{
		Assert.Equal("Polish campaign 1939-09-01 to 1939-10-06", CWikiVideoPlan.FileStem("Polish campaign", "1939-09-01", "1939-10-06", "Video"));
		Assert.Equal("Fall _Weiss_ 1939-09-03 to 1939-10-06", CWikiVideoPlan.FileStem("Fall \"Weiss\"", "1939-09-03", "1939-10-06", "Video"));
		Assert.Equal("Film 1939-09-03 to 1939-10-06", CWikiVideoPlan.FileStem("", "1939-09-03", "1939-10-06", "Film"));
		Directory.CreateDirectory(_root);
		string first = CWikiVideoPlan.OutputIn(_root, "Europe 1939-09-01 to 1945-05-08", EWikiVideoFormat.Mp4);
		Assert.Equal(Path.Combine(_root, "Europe 1939-09-01 to 1945-05-08.mp4"), first);
		File.WriteAllBytes(first, new byte[] { 0 });
		Assert.Equal(Path.Combine(_root, "Europe 1939-09-01 to 1945-05-08 (2).mp4"), CWikiVideoPlan.OutputIn(_root, "Europe 1939-09-01 to 1945-05-08", EWikiVideoFormat.Mp4));
		// The WebM beside it is free under its own name.
		Assert.Equal(Path.Combine(_root, "Europe 1939-09-01 to 1945-05-08.webm"), CWikiVideoPlan.OutputIn(_root, "Europe 1939-09-01 to 1945-05-08", EWikiVideoFormat.Webm));
		// The pictures chosen: a folder for them.
		Assert.Equal(Path.Combine(_root, "Europe 1939-09-01 to 1945-05-08") + Path.DirectorySeparatorChar,
			CWikiVideoPlan.OutputIn(_root, "Europe 1939-09-01 to 1945-05-08", EWikiVideoFormat.Frames));
	}

	[Fact]
	public void The_format_is_the_extensions_and_a_folder_is_only_ever_chosen()
	{
		Assert.Equal(EWikiVideoFormat.Webm, CWikiVideoPlan.FormatOf("war.WEBM"));
		Assert.Equal(EWikiVideoFormat.Mp4, CWikiVideoPlan.FormatOf("war.mp4"));
		Assert.Equal(EWikiVideoFormat.Frames, CWikiVideoPlan.FormatOf("frames/"));
		// No longer films, and never a folder unasked: once, war.gif and a typed film's name with no ffmpeg became folders.
		Assert.Null(CWikiVideoPlan.FormatOf("war.mkv"));
		Assert.Null(CWikiVideoPlan.FormatOf("war.gif"));
		Assert.Null(CWikiVideoPlan.FormatOf("frames"));

		var w = new CWikiWords(Localise);
		var webmOnly = new CWikiVideoEncoders();
		var ffmpeg = new CWikiVideoEncoders { Ffmpeg = "/usr/bin/ffmpeg" };
		var windows = new CWikiVideoEncoders { MediaFoundation = true };

		// .webm always.
		Assert.Equal(("war.webm", EWikiVideoFormat.Webm), CWikiVideoPlan.Target("war.webm", EWikiVideoFormat.Mp4, webmOnly, w, out string? fault));
		Assert.Null(fault);
		// .mp4 with nothing to make it: refused, with the reason - never made a folder.
		Assert.Null(CWikiVideoPlan.Target("war.mp4", EWikiVideoFormat.Mp4, webmOnly, w, out fault));
		Assert.Equal("No MP4 encoder here: choose WebM, or install ffmpeg.", fault);
		Assert.Equal(("war.mp4", EWikiVideoFormat.Mp4), CWikiVideoPlan.Target("war.mp4", EWikiVideoFormat.Webm, ffmpeg, w, out _));
		Assert.Equal(("war.mp4", EWikiVideoFormat.Mp4), CWikiVideoPlan.Target("war.mp4", null, windows, w, out _));
		// Any other name is refused, whatever is chosen.
		Assert.Null(CWikiVideoPlan.Target("war.gif", EWikiVideoFormat.Webm, ffmpeg, w, out fault));
		Assert.Contains(".webm or .mp4", fault);
		Assert.Null(CWikiVideoPlan.Target("war", EWikiVideoFormat.Webm, ffmpeg, w, out _));
		// A name of no extension is a folder where the pictures are chosen, and made one; the switch takes a slash only.
		Assert.Equal(("frames" + Path.DirectorySeparatorChar, EWikiVideoFormat.Frames), CWikiVideoPlan.Target("frames", EWikiVideoFormat.Frames, webmOnly, w, out _));
		Assert.Null(CWikiVideoPlan.Target("frames", null, webmOnly, w, out _));
		Assert.Equal(("frames/", EWikiVideoFormat.Frames), CWikiVideoPlan.Target("frames/", null, webmOnly, w, out _));
		// A video's extension typed wins over the pictures chosen.
		Assert.Equal(("war.webm", EWikiVideoFormat.Webm), CWikiVideoPlan.Target("war.webm", EWikiVideoFormat.Frames, webmOnly, w, out _));

		// A typed path follows the format chosen after.
		Assert.Equal("war.mp4", CWikiVideoPlan.WithFormat("war.webm", EWikiVideoFormat.Mp4));
		Assert.Equal("war" + Path.DirectorySeparatorChar, CWikiVideoPlan.WithFormat("war.mp4", EWikiVideoFormat.Frames));
		Assert.Equal("war.webm", CWikiVideoPlan.WithFormat("war/", EWikiVideoFormat.Webm));
		Assert.Equal("St. Petersburg.webm", CWikiVideoPlan.WithFormat("St. Petersburg", EWikiVideoFormat.Webm));
	}

	[Fact]
	public void The_mp4_is_made_by_ffmpeg_where_found_else_by_windows_and_the_dialog_starts_with_what_ffmpeg_makes()
	{
		var none = new CWikiVideoEncoders();
		Assert.False(none.Mp4);
		Assert.True(none.Can(EWikiVideoFormat.Webm));
		Assert.True(none.Can(EWikiVideoFormat.Frames));
		Assert.False(none.Can(EWikiVideoFormat.Mp4));
		Assert.Equal(EWikiVideoFormat.Webm, none.Default);

		var windows = new CWikiVideoEncoders { MediaFoundation = true };
		Assert.True(windows.Can(EWikiVideoFormat.Mp4));
		Assert.False(windows.Mp4ByFfmpeg);
		// Windows' encoder is used where it is chosen, never by default.
		Assert.Equal(EWikiVideoFormat.Webm, windows.Default);

		var both = new CWikiVideoEncoders { Ffmpeg = "ffmpeg", MediaFoundation = true };
		Assert.True(both.Mp4ByFfmpeg);
		Assert.Equal(EWikiVideoFormat.Mp4, both.Default);
	}

	[Fact]
	public void Windows_encoder_is_estimated_by_its_bit_rate_and_sizes_are_written_in_two_figures()
	{
		// Windows' encoder by its bit rate: 250 seconds at 2 megabits. ffmpeg's is sampled (WikiVideoPresetTests).
		Assert.Equal(62_500_000, CWikiVideoEncoders.MediaFoundationEstimate(2_000, 8));

		Assert.Equal("850 KB", CWikiVideoEncoders.SizeText(850_000));
		Assert.Equal("3.4 MB", CWikiVideoEncoders.SizeText(3_400_000));
		Assert.Equal("48 MB", CWikiVideoEncoders.SizeText(48_400_000));
		Assert.Equal("230 MB", CWikiVideoEncoders.SizeText(233_000_000));
		Assert.Equal("1.2 GB", CWikiVideoEncoders.SizeText(1_240_000_000));
	}

	[Fact]
	public void A_webm_of_many_frames_is_warned_of_and_no_other_format_is()
	{
		var ffmpeg = new CWikiVideoEncoders { Ffmpeg = "ffmpeg" };
		// Past 7,800 frames: at the least a frame was measured at, 64 KB, half a gigabyte.
		Assert.False(ffmpeg.WarnsLarge(EWikiVideoFormat.Webm, 7_800));
		Assert.True(ffmpeg.WarnsLarge(EWikiVideoFormat.Webm, 7_801));
		// A whole war, 2,300 days at 8 days and 30 frames a second: 8,625 frames.
		Assert.True(ffmpeg.WarnsLarge(EWikiVideoFormat.Webm, 8_625));
		Assert.False(ffmpeg.WarnsLarge(EWikiVideoFormat.Mp4, 8_625));
		Assert.False(ffmpeg.WarnsLarge(EWikiVideoFormat.Frames, 8_625));
	}

	[Fact]
	public void The_dialog_says_how_much_of_the_war_a_frame_is_and_how_long_the_film_runs()
	{
		var w = new CWikiWords(Localise);
		Assert.Equal("one a day", CWikiVideoPlan.EveryText(w, 8, 8));
		Assert.Equal("one every 6.4 hours", CWikiVideoPlan.EveryText(w, 8, 30));
		Assert.Equal("one every 3.4 hours", CWikiVideoPlan.EveryText(w, 1, 7));
		Assert.Equal("one every 0.4 hours", CWikiVideoPlan.EveryText(w, 1, 60));
		Assert.Equal("one every 2 days", CWikiVideoPlan.EveryText(w, 60, 30));
		Assert.Equal("one every 1.5 days", CWikiVideoPlan.EveryText(w, 30, 20));
		var plan = new CWikiVideoPlan { RecordFrom = Day(9, 1), RecordTo = Day(10, 31) + 23, From = "1939-09-01", To = "1939-10-31", FramesPerSecond = 8 };
		Assert.Equal("61 frames, one a day: 0:08 of video, 1920 by 1080, without sound.", plan.LengthText(w, 1920, 1080));
		plan.FramesPerSecond = 30;
		Assert.Equal("229 frames, one every 6.4 hours: 0:08 of video, 1920 by 1080, without sound.", plan.LengthText(w, 1920, 1080));
		plan.Format = EWikiVideoFormat.Frames;
		Assert.Equal("229 pictures, one every 6.4 hours, 1920 by 1080.", plan.LengthText(w, 1920, 1080));
		plan.To = "the end";
		Assert.Equal("", plan.LengthText(w, 1920, 1080));
	}

	[Fact]
	public void A_switchs_days_or_frames_a_second_are_a_whole_number_in_bounds_or_refused()
	{
		Assert.Equal(30, CWikiVideoPlan.Rate(null, 30, 120));
		Assert.Equal(8, CWikiVideoPlan.Rate("8", 30, 120));
		Assert.Equal(120, CWikiVideoPlan.Rate("120", 30, 120));
		Assert.Null(CWikiVideoPlan.Rate("121", 30, 120));
		Assert.Null(CWikiVideoPlan.Rate("0", 30, 120));
		Assert.Null(CWikiVideoPlan.Rate("-4", 30, 120));
		Assert.Null(CWikiVideoPlan.Rate("7.5", 30, 120));
		Assert.Null(CWikiVideoPlan.Rate("", 30, 120));
	}

	[Fact]
	public void Ffmpeg_is_found_on_the_path_as_the_system_finds_it_and_the_install_is_never_written_into()
	{
		string bin = Path.Combine(_root, "bin");
		Directory.CreateDirectory(bin);
		File.WriteAllBytes(Path.Combine(bin, "ffmpeg"), Array.Empty<byte>());
		string path = Path.Combine(_root, "nothing") + Path.PathSeparator + bin;
		Assert.Equal(Path.Combine(bin, "ffmpeg"), CWikiVideoPlan.FindProgram("ffmpeg", path, windows: false));
		Assert.Null(CWikiVideoPlan.FindProgram("ffprobe", path, windows: false));
		Assert.Null(CWikiVideoPlan.FindProgram("ffmpeg", null, windows: false));

		string install = Path.Combine(_root, "Hearts of Iron 3");
		Assert.True(CWikiVideoPlan.Inside(Path.Combine(install, "tfh", "war.mp4"), install, windows: false));
		Assert.False(CWikiVideoPlan.Inside(Path.Combine(_root, "Hearts of Iron 3 videos", "war.mp4"), install, windows: false));
		Assert.False(CWikiVideoPlan.Inside(Path.Combine(_root, "war.mp4"), "", windows: false));
	}
}
