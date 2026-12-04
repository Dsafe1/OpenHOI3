using System;
using System.IO;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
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
	private static CWikiRecord Record(bool ended)
	{
		var state = new CGameState(new CDate(1939, 10, 10),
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
		CWikiVideoPlan plan = CWikiVideoPlan.For(Record(ended: true), WarPage(), 5000, 2000, 16.0 / 9);
		Assert.Equal(CWikiVideoPlan.PageRegion, plan.Region);
		Assert.Equal("Fall Weiss", plan.Title);
		Assert.Equal("1939-09-03", plan.From);
		Assert.Equal("1939-10-06", plan.To);
		Assert.Equal(34, plan.Frames);
		// 34 days: two a second, so that it lasts some seventeen seconds rather than four.
		Assert.Equal(2, plan.DaysPerSecond);
		Assert.Equal(new CWikiMapView(890, 435, 320, 180), plan.PageView);
	}

	[Fact]
	public void A_war_still_fought_is_filmed_to_today()
	{
		CWikiVideoPlan plan = CWikiVideoPlan.For(Record(ended: false), WarPage(), 5000, 2000, 16.0 / 9);
		Assert.Equal("1939-10-10", plan.To);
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
		CWikiVideoPlan plan = CWikiVideoPlan.For(Record(ended: true), page, 5000, 2000, 16.0 / 9);
		Assert.Equal("europe", plan.Region);
		Assert.Equal("1939-09-01", plan.From);
		Assert.Equal("1939-10-10", plan.To);
		Assert.Equal(CWikiVideoPlan.DefaultDaysPerSecond, plan.DaysPerSecond);
		Assert.Equal(new CWikiMapView(10, 20, 30, 40), CWikiVideoPlan.ViewOf(page));
		Assert.NotNull(plan.PageView);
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
		plan.DaysPerSecond = 8;
		plan.Region = CWikiVideoPlan.PageRegion;
		Assert.Contains("no map", plan.Fault(w));
		plan.Region = "east";
		plan.Output = " ";
		Assert.Contains("Name the file", plan.Fault(w));
	}

	[Fact]
	public void A_film_is_named_after_its_title_and_days_and_never_written_over_one_there()
	{
		Assert.Equal("Polish campaign 1939-09-01 to 1939-10-06", CWikiVideoPlan.FileStem("Polish campaign", "1939-09-01", "1939-10-06"));
		Assert.Equal("Fall _Weiss_ 1939-09-03 to 1939-10-06", CWikiVideoPlan.FileStem("Fall \"Weiss\"", "1939-09-03", "1939-10-06"));
		Directory.CreateDirectory(_root);
		string first = CWikiVideoPlan.OutputIn(_root, "Europe 1939-09-01 to 1945-05-08", film: true);
		Assert.Equal(Path.Combine(_root, "Europe 1939-09-01 to 1945-05-08.mp4"), first);
		File.WriteAllBytes(first, new byte[] { 0 });
		Assert.Equal(Path.Combine(_root, "Europe 1939-09-01 to 1945-05-08 (2).mp4"), CWikiVideoPlan.OutputIn(_root, "Europe 1939-09-01 to 1945-05-08", film: true));
		// Without ffmpeg, a folder for the frames.
		Assert.Equal(Path.Combine(_root, "Europe 1939-09-01 to 1945-05-08") + Path.DirectorySeparatorChar,
			CWikiVideoPlan.OutputIn(_root, "Europe 1939-09-01 to 1945-05-08", film: false));
		Assert.True(CWikiVideoPlan.IsFilm("a.MKV"));
		Assert.False(CWikiVideoPlan.IsFilm("frames/"));
		Assert.False(CWikiVideoPlan.IsFilm("frames"));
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
