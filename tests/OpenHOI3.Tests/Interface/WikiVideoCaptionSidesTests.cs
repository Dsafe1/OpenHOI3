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
using OpenHOI3.Sim.Wars;
using OpenHOI3.Tests.Content;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A video's captions of the sides (<c>docs/mechanics/video.md</c>, section 4): a country joining a war is said to join it
/// against the other side's leader at the hour - not one already gone from the war - and the last province of a country
/// taken, its capital, is told as taken.
/// </summary>
public sealed class WikiVideoCaptionSidesTests : IDisposable
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Fra = new("FRA");
	private static readonly CCountryTag Ita = new("ITA");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"FRA" => "France",
		"ITA" => "Italy",
		_ => key,
	};

	private readonly string _root = Path.Combine(Path.GetTempPath(), "openhoi3-wikivideosides-" + Guid.NewGuid().ToString("N"));

	public void Dispose()
	{
		if (Directory.Exists(_root))
		{
			Directory.Delete(_root, recursive: true);
		}
	}

	/// <summary>Four land provinces in a row, two pixels wide each: Berlin (1), Warszawa (2), Paris (3), Roma (4).</summary>
	private CMap Map()
	{
		void Write(string relative, byte[] content)
		{
			string path = Path.Combine(_root, relative.Replace('/', Path.DirectorySeparatorChar));
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllBytes(path, content);
		}
		Write("map/default.map", Encoding.Latin1.GetBytes("max_provinces = 5\ndefinitions = \"definition.csv\"\nprovinces = \"provinces.bmp\"\n"));
		Write("map/definition.csv", Encoding.Latin1.GetBytes("province;red;green;blue;x;x\n1;10;0;0;Berlin;x\n2;20;0;0;Warszawa;x\n3;30;0;0;Paris;x\n4;40;0;0;Roma;x\n"));
		Write("map/adjacencies.csv", Encoding.Latin1.GetBytes("From;To;Type;Through;Comment\n-1;-1;;-1;-1\n"));
		(byte, byte, byte) a = (10, 0, 0), b = (20, 0, 0), c = (30, 0, 0), d = (40, 0, 0);
		var row = new[] { a, a, b, b, c, c, d, d };
		Write("map/provinces.bmp", TestBitmap.Rgb24(8, new[] { row, row, row, row }));
		return CMap.Load(CDirectorySettings.At(_root), _ => { });
	}

	private static long Day(int day, int hour = 0) => (long)new CDate(1939, 9, day).DayNumber * CGameState.HoursPerDay + hour;

	/// <summary>
	/// Germany declaring war on Poland on the 2nd, France joining Poland on the 3rd; Warszawa, all Poland held, taken on the
	/// 4th, and Poland annexed and leaving the war on the 5th; Italy joining Germany on the 6th.
	/// </summary>
	private static CWikiRecord Record(CMap map)
	{
		var state = new CGameState(new CDate(1939, 9, 10),
			new[]
			{
				new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Warszawa", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(3, "Paris", isSea: false) { Owner = Fra, Controller = Fra },
				new CProvince(4, "Roma", isSea: false) { Owner = Ita, Controller = Ita },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1, Color = new CColor(0.4f, 0.4f, 0.4f, 1f) },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 2, Color = new CColor(0.8f, 0.3f, 0.3f, 1f) },
				new CCountry { Tag = Fra, Name = "France", DefinitionFile = "", Capital = 3, Color = new CColor(0.2f, 0.3f, 0.8f, 1f) },
				new CCountry { Tag = Ita, Name = "Italy", DefinitionFile = "", Capital = 4, Color = new CColor(0.3f, 0.7f, 0.3f, 1f) },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new CWar("Fall Weiss");
		war.Attackers.AddRange(new[] { Ger, Ita });
		war.Defenders.Add(Fra);
		state.Wars.Add(war);
		CPlaythrough record = state.Playthrough;
		int ger = record.Texts.Of("GER"), pol = record.Texts.Of("POL"), fra = record.Texts.Of("FRA"), ita = record.Texts.Of("ITA");
		record.TableNamed("war_started")!.Add(Day(2, 12), 1, ger, pol);
		record.TableNamed("war_side")!.Add(Day(2, 12), 1, ger, 1, 1, 0, 0);
		record.TableNamed("war_side")!.Add(Day(2, 12), 1, pol, 0, 1, 0, 0);
		record.TableNamed("war_side")!.Add(Day(3, 9), 1, fra, 0, 1, 0, 0);
		record.TableNamed("war_side")!.Add(Day(5, 10), 1, pol, 0, 0, (int)ESettlement.Annexation, ger);
		record.TableNamed("war_side")!.Add(Day(6, 9), 1, ita, 1, 1, 0, 0);
		record.TableNamed("province_controller")!.Add(Day(4, 10), 2, pol, ger);
		record.TableNamed("province_owner")!.Add(Day(5, 10), 2, pol, ger, (int)ESettlement.Annexation);
		record.TableNamed("annexed")!.Add(Day(5, 10), pol, ger);
		return new CWikiRecord(state, new CWikiWords(Localise)) { Map = map };
	}

	private List<CWikiVideoFrame> Walk(out CWikiRecord r)
	{
		CMap map = Map();
		r = Record(map);
		var video = new CWikiWarVideo(r, map, new CWikiMapView(0, 0, 8, 4), Day(1), Day(8) + 23, fps: 1, captionSeconds: 1);
		var frames = new List<CWikiVideoFrame>();
		while (video.Next() is { } frame)
		{
			frames.Add(frame);
		}
		return frames;
	}

	/// <summary>
	/// The dialog's map of the world (section 8, <i>The picker</i>) shows who held the land at the film's last hour, not what
	/// the record holds after it.
	/// </summary>
	[Fact]
	public void The_dialogs_map_shows_the_land_at_the_hour_asked()
	{
		CMap map = Map();
		CWikiRecord r = Record(map);
		string Held(long hour)
		{
			CWikiMapScene scene = CWikiVideoWorld.Scene(r, CWikiMapPlaces.Of(map), hour);
			Assert.Equal(new CWikiMapView(0, 0, 8, 4), scene.View);
			return CWikiMapColouring.Of(scene, scene.Moments[0], scene.Mode).Holder(2);
		}
		Assert.Equal("POL", Held(Day(3, 23)));
		Assert.Equal("GER", Held(Day(4, 23)));
	}

	/// <summary>The one framing the film and the dialog's map share: a box typed as it is, zoomed about its middle and, inside the map, kept inside it.</summary>
	[Fact]
	public void A_box_is_framed_as_typed_and_zoomed_out_it_stays_on_the_map()
	{
		CMap map = Map();
		CWikiMapView? Framed(string area, int zoom, CWikiMapView? given = null) => CWikiVideoFit.Framed(given, area, zoom, 2, State(map), map, null);
		Assert.Equal(new CWikiMapView(4, 2, 4, 2), Framed("4,2,4,2", 100));
		Assert.Equal(new CWikiMapView(0, 0, 8, 4), Framed("4,2,4,2", 50));
		Assert.Equal(new CWikiMapView(5, 2, 2, 1), Framed("4,2,4,2", 200));
		// Past the edge as typed, as the switch always took it.
		Assert.Equal(new CWikiMapView(6, 2, 4, 2), Framed("6,2,4,2", 100));
		// A page's view stands whatever the area says; an area of no name frames nothing.
		Assert.Equal(new CWikiMapView(1, 1, 2, 1), Framed("europe", 100, new CWikiMapView(1, 1, 2, 1)));
		Assert.Null(Framed("nowhere", 100));
	}

	private static CGameState State(CMap map) => Record(map).State;

	[Fact]
	public void A_country_joining_after_the_opener_left_joins_against_the_side_as_it_stood()
	{
		List<CWikiVideoFrame> frames = Walk(out _);
		Assert.Contains(frames, f => f.Caption == "France joins the war against Germany");
		Assert.Contains(frames, f => f.Caption == "Italy joins the war against France");
		Assert.DoesNotContain(frames, f => f.Caption.Contains("against Poland", StringComparison.Ordinal) && f.CaptionDate == "6 September 1939");
	}

	[Fact]
	public void The_last_province_of_a_country_its_capital_is_told_as_taken()
	{
		List<CWikiVideoFrame> frames = Walk(out _);
		Assert.Contains(frames, f => f.Caption == "Germany takes Warszawa" && f.CaptionDate == "4 September 1939");
	}
}
