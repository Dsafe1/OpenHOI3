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
/// A video's counters on the move (<c>docs/mechanics/video.md</c>, section 4, <i>Moving</i>): each division's legs from the
/// record - set out as <c>unit_set_out</c> has it, straight on from an arrival, or estimated where the record keeps none -
/// a counter's place between two provinces at a frame's moment, eased from a stand and not through a province marched on
/// through; divisions on one leg one counter; a march stopped never leaving its province; a hop between provinces that do
/// not touch glided fast, a farther move jumped, and a division at sea not drawn.
/// </summary>
public sealed class WikiVideoMotionTests : IDisposable
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private readonly string _root = Path.Combine(Path.GetTempPath(), "openhoi3-wikimotion-" + Guid.NewGuid().ToString("N"));

	public void Dispose()
	{
		if (Directory.Exists(_root))
		{
			Directory.Delete(_root, recursive: true);
		}
	}

	/// <summary>
	/// A strip four pixels high: land 1, 2 and 3 ten pixels wide each, touching in a row; then the sea 6, forty wide; land 7,
	/// ten; the sea 9, a hundred and fifty; and land 8, ten. So 3 and 7 do not touch and stand fifty apart, 3 and 8 two hundred and ten.
	/// </summary>
	private CMap Map()
	{
		void Write(string relative, byte[] content)
		{
			string path = Path.Combine(_root, relative.Replace('/', Path.DirectorySeparatorChar));
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllBytes(path, content);
		}
		Write("map/default.map", Encoding.Latin1.GetBytes("max_provinces = 10\nsea_starts = { 6 9 }\ndefinitions = \"definition.csv\"\nprovinces = \"provinces.bmp\"\n"));
		var definitions = new StringBuilder("province;red;green;blue;x;x\n");
		for (int id = 1; id <= 9; id++)
		{
			definitions.Append($"{id};{id * 20};0;0;P{id};x\n");
		}
		Write("map/definition.csv", Encoding.Latin1.GetBytes(definitions.ToString()));
		Write("map/adjacencies.csv", Encoding.Latin1.GetBytes("From;To;Type;Through;Comment\n-1;-1;;-1;-1\n"));
		var row = new List<(byte, byte, byte)>();
		foreach ((int id, int width) in new[] { (1, 10), (2, 10), (3, 10), (6, 40), (7, 10), (9, 150), (8, 10) })
		{
			row.AddRange(Enumerable.Repeat(((byte)(id * 20), (byte)0, (byte)0), width));
		}
		(byte, byte, byte)[] pixels = row.ToArray();
		Write("map/provinces.bmp", TestBitmap.Rgb24(pixels.Length, new[] { pixels, pixels, pixels, pixels }));
		return CMap.Load(CDirectorySettings.At(_root), _ => { });
	}

	/// <summary>The first hour: midnight of 1 September 1939.</summary>
	private static readonly long H0 = (long)new CDate(1939, 9, 1).DayNumber * CGameState.HoursPerDay;

	/// <summary>
	/// Germany at war with Poland throughout, and its divisions, all made at the first hour:
	/// 11 and 12 in 1, setting out for 2 at +10, there at +30 and marching straight on to 3, there at +50;
	/// 13 in 1, setting out for 2 at +10 and there at +33;
	/// 14 in 2, setting out for 1 at +5 and stopped at +8, never arriving;
	/// 15 in 3, in 7 at +40 - a hop over the sea, which the record saw only the ends of;
	/// 16 in 3, in 8 at +40 - too far for a hop;
	/// 17 in 3, at sea in 6 at +20.
	/// With <paramref name="setOut"/> the record keeps the headings; without, it keeps none, as one from before it did.
	/// </summary>
	private static CWikiRecord Record(CMap map, bool setOut)
	{
		var provinces = new List<CProvince> { new(0, "", isSea: false) };
		for (int id = 1; id <= 9; id++)
		{
			provinces.Add(new CProvince(id, $"P{id}", isSea: map.IsSea(id)) { Owner = map.IsSea(id) ? null : Ger, Controller = map.IsSea(id) ? null : Ger });
		}
		var state = new CGameState(new CDate(1939, 9, 20), provinces,
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1, Color = new CColor(0.4f, 0.4f, 0.4f, 1f) },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 0, Color = new CColor(0.8f, 0.3f, 0.3f, 1f) },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		CPlaythrough record = state.Playthrough;
		int ger = record.Texts.Of("GER");
		CPlaythroughTable created = record.TableNamed("unit_created")!, months = record.TableNamed("unit_month")!;
		foreach ((int unit, int at) in new[] { (11, 1), (12, 1), (13, 1), (14, 2), (15, 3), (16, 3), (17, 3) })
		{
			created.Add(H0, unit, ger, (int)EUnitKind.Division, at, 0, 0, 0);
		}
		foreach ((int unit, int at) in new[] { (11, 1), (12, 1), (13, 1), (14, 2), (15, 3), (16, 3), (17, 3) })
		{
			months.Add(H0, unit, ger, 400_000, at, 0, -1);
		}
		if (setOut)
		{
			CPlaythroughTable headings = record.TableNamed("unit_set_out")!;
			headings.Add(H0 + 5, 14, 1);
			headings.Add(H0 + 8, 14, 0);
			headings.Add(H0 + 10, 11, 2);
			headings.Add(H0 + 10, 12, 2);
			headings.Add(H0 + 10, 13, 2);
		}
		CPlaythroughTable moved = record.TableNamed("unit_moved")!;
		moved.Add(H0 + 20, 17, 6);
		moved.Add(H0 + 30, 11, 2);
		moved.Add(H0 + 30, 12, 2);
		moved.Add(H0 + 33, 13, 2);
		moved.Add(H0 + 40, 15, 7);
		moved.Add(H0 + 40, 16, 8);
		moved.Add(H0 + 50, 11, 3);
		moved.Add(H0 + 50, 12, 3);
		return new CWikiRecord(state, new CWikiWords(key => key)) { Map = map };
	}

	[Fact]
	public void A_leg_sets_out_as_the_record_has_it_or_straight_on_from_its_arrival()
	{
		CMap map = Map();
		var motion = new CWikiVideoMotion(Record(map, setOut: true), map, H0, H0 + 100);
		Assert.Equal(H0 + 5, motion.SetOutKeptFrom);
		// Set out at +10 as the record has it; then straight on from its arrival, which no row tells. A march going on
		// through 2 is not eased there: only from its first stand and into its last.
		Assert.Equal(new[]
		{
			new CWikiVideoLeg(1, 2, H0, H0 + 10, H0 + 30, EWikiVideoLeg.Glide, true) { EaseIn = true, EaseOut = false },
			new CWikiVideoLeg(2, 3, H0 + 30, H0 + 30, H0 + 50, EWikiVideoLeg.Glide, true) { EaseIn = false, EaseOut = true },
		}, motion.LegsOf(11));
		Assert.Equal(H0 + 10, Assert.Single(motion.LegsOf(13)).SetOut);
		// Stopped before it arrived anywhere: no leg, so it never leaves 2.
		Assert.Empty(motion.LegsOf(14));
		Assert.Null(motion.MovingAt(14, H0 + 6.5));
	}

	[Fact]
	public void Without_the_headings_a_leg_is_estimated_four_days_at_most_before_its_arrival()
	{
		CMap map = Map();
		var motion = new CWikiVideoMotion(Record(map, setOut: false), map, H0, H0 + 100);
		Assert.Equal(long.MaxValue, motion.SetOutKeptFrom);
		// Its arrival in 1 later than 96 hours before: from there.
		CWikiVideoLeg first = motion.LegsOf(11)[0];
		Assert.Equal((H0, false), (first.SetOut, first.SetOutRecorded));
		Assert.Equal((H0 + 30, false), (motion.LegsOf(11)[1].SetOut, motion.LegsOf(11)[1].SetOutRecorded));
		// The estimate itself: the later of the arrival before and 96 hours before this arrival.
		Assert.Equal((H0 + 104, false), CWikiVideoMotion.SetOutOf(null, 2, H0 + 30, H0 + 200, long.MaxValue));
		// Where the record keeps them: the last heading toward it after the arrival; none set, straight on; others set but
		// none toward it - turned there in the hour it arrived - estimated.
		var headings = new List<(long, int)> { (H0 + 40, 5), (H0 + 60, 2), (H0 + 70, 0), (H0 + 80, 2) };
		Assert.Equal((H0 + 80, true), CWikiVideoMotion.SetOutOf(headings, 2, H0 + 30, H0 + 200, H0));
		Assert.Equal((H0 + 300, true), CWikiVideoMotion.SetOutOf(headings, 2, H0 + 300, H0 + 330, H0));
		Assert.Equal((H0 + 104, false), CWikiVideoMotion.SetOutOf(headings, 7, H0 + 30, H0 + 200, H0));
	}

	[Fact]
	public void A_counter_glides_eased_between_the_unit_points_at_a_frames_moment()
	{
		CMap map = Map();
		var motion = new CWikiVideoMotion(Record(map, setOut: true), map, H0, H0 + 100);
		CWikiVideoLeg leg = motion.MovingAt(11, H0 + 20)!.Value;
		// Half the time from a stand into a march going on: u²(2 − u), 0.375 of the way.
		Assert.Equal(0.375, leg.Share(H0 + 20), 9);
		Assert.Equal(0.5, CWikiVideoLeg.Eased(0.5, true, true), 9);
		Assert.Equal(0.625, CWikiVideoLeg.Eased(0.5, false, true), 9);
		Assert.Equal(0.5, CWikiVideoLeg.Eased(0.5, false, false), 9);
		// Not yet set out, and arrived: standing.
		Assert.Null(motion.MovingAt(11, H0 + 9.5));
		Assert.Null(motion.MovingAt(11, H0 + 50));
		Assert.Equal(1, motion.MovingAt(11, H0 + 49.99)!.Value.Share(H0 + 50), 9);

		// Drawn at the frame's moment with its fraction: 48 frames a second, a day a second, a frame every half hour - frame
		// 41 at +20, frame 42 at +20.5, which the record is walked to +21 for.
		var video = new CWikiWarVideo(Record(map, setOut: true), map, new CWikiMapView(0, 0, 240, 4), H0, H0 + 60, 48,
			overlay: EWikiVideoOverlay.Counters, daysPerSecond: 1);
		var frames = new List<CWikiVideoFrame>();
		var moments = new List<double>();
		while (video.Next() is { } frame)
		{
			frames.Add(frame);
			moments.Add(video.Exact);
		}
		Assert.Equal((H0 + 20.5, H0 + 21), (moments[42], frames[42].Hour));
		CMapPosition a = map.Positions[1], b = map.Positions[2];
		CWikiMapMarker pair = Counters(frames[42]).Single(c => c.Between is not null && c.Size == 2);
		double share = CWikiVideoLeg.Eased(10.5 / 20, true, false);
		Assert.Equal(1, pair.At.Province);
		// Two divisions on their way: drawn as a stack of two, their figure in its corner.
		Assert.Equal(2, pair.Count);
		Assert.Equal(a.X + (b.X - a.X) * share, pair.Between!.Value.X, 6);
		// Half an hour on it has gone on, and further on than half an hour's share of a straight march: it is speeding up.
		CWikiMapMarker later = Counters(frames[43]).Single(c => c.Between is not null && c.Size == 2);
		Assert.True(later.Between!.Value.X > pair.Between.Value.X + (b.X - a.X) * 0.5 / 20);
	}

	private static List<CWikiMapMarker> Counters(CWikiVideoFrame frame) => frame.Moment.Layers.OfType<CWikiMapItems<CWikiMapMarker>>().Single().Items;

	[Fact]
	public void Divisions_on_one_leg_are_one_counter_and_a_stopped_march_stays_where_it_was()
	{
		CMap map = Map();
		var video = new CWikiWarVideo(Record(map, setOut: true), map, new CWikiMapView(0, 0, 240, 4), H0, H0 + 60, 24,
			overlay: EWikiVideoOverlay.Counters, daysPerSecond: 1);
		var frames = new List<CWikiVideoFrame>();
		while (video.Next() is { } frame)
		{
			frames.Add(frame);
		}
		// +20: 11 and 12 one counter on their way, of two; 13, arriving three hours after, one of its own; 14 standing in 2 -
		// its march stopped; 15 and 16 standing in 3; 17 at sea, not drawn.
		List<CWikiMapMarker> at20 = Counters(frames[20]);
		Assert.Equal(new[] { (2, false, 1), (3, false, 2), (1, true, 2), (1, true, 1) },
			at20.Select(c => (c.At.Province, c.Between is not null, c.Size)));
		// +34: 13 arrived and standing with 14 in 2, a stack of two; 11 and 12 marching on from 2 toward 3.
		List<CWikiMapMarker> at34 = Counters(frames[34]);
		Assert.Contains(at34, c => c.At.Province == 2 && c.Between is null && c.Size == CWikiWarVideo.CounterSize(2));
		Assert.Contains(at34, c => c.At.Province == 2 && c.Between is not null && c.Size == CWikiWarVideo.CounterSize(2));
		// 14 never on its way: no counter leaves 2 before 11 and 12 march on from it.
		Assert.All(frames.Where(f => f.Hour < H0 + 30), frame => Assert.DoesNotContain(Counters(frame), c => c.Between is not null && c.At.Province == 2));
	}

	[Fact]
	public void A_hop_glides_fast_a_farther_move_jumps_and_a_division_at_sea_is_not_drawn()
	{
		CMap map = Map();
		var motion = new CWikiVideoMotion(Record(map, setOut: true), map, H0, H0 + 100);
		// 3 and 7 do not touch and stand fifty pixels apart: a hop, glided over its last two hours.
		CWikiVideoLeg hop = Assert.Single(motion.LegsOf(15));
		Assert.Equal((EWikiVideoLeg.Glide, H0 + 38), (hop.Kind, hop.SetOut));
		Assert.Null(motion.MovingAt(15, H0 + 37.5));
		Assert.NotNull(motion.MovingAt(15, H0 + 39));
		// 3 and 8, two hundred and ten apart: jumped - standing in 3 until it is in 8.
		Assert.Equal(EWikiVideoLeg.Jump, Assert.Single(motion.LegsOf(16)).Kind);
		Assert.Null(motion.MovingAt(16, H0 + 39));
		// To the sea: none drawn.
		Assert.Equal(EWikiVideoLeg.Sea, Assert.Single(motion.LegsOf(17)).Kind);
		Assert.Equal((8, 6, 1, 1), (motion.Legs, motion.Glides, motion.Jumps, motion.AtSea));

		var video = new CWikiWarVideo(Record(map, setOut: true), map, new CWikiMapView(0, 0, 240, 4), H0, H0 + 60, 24,
			overlay: EWikiVideoOverlay.Counters, daysPerSecond: 1);
		var frames = new List<CWikiVideoFrame>();
		while (video.Next() is { } frame)
		{
			frames.Add(frame);
		}
		// 17 at sea from +20, never drawn there; 16 in 3 at +39 and in 8 at +40; 15 between 3 and 7 at +39.
		Assert.All(frames, frame => Assert.DoesNotContain(Counters(frame), c => c.At.Province == 6));
		Assert.Contains(Counters(frames[39]), c => c.At.Province == 3 && c.Between is null && c.Size == 1);
		Assert.Contains(Counters(frames[39]), c => c.At.Province == 3 && c.Between is not null);
		Assert.Contains(Counters(frames[40]), c => c.At.Province == 8 && c.Between is null);
		Assert.Contains(Counters(frames[40]), c => c.At.Province == 7 && c.Between is null);
	}
}
