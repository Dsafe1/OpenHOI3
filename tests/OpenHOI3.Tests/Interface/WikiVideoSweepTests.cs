using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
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
/// A video of the war's borders moving (<c>docs/mechanics/video.md</c>, section 4, <i>Borders that move</i>): each change of
/// hands swept from the side its taker came from over the hours its divisions marched in, a region handed over swept from
/// the taker's land after it, a province's sweeps one after another, and the front drawn along the moving edge and cut
/// where it meets a province's lines - smooth, never the raster's steps.
/// </summary>
public sealed class WikiVideoSweepTests : IDisposable
{
	/// <summary>A view's raster from a rule over its texels, x east and y down from its north-western corner.</summary>
	private static CWikiMapRaster Raster(int width, int height, Func<int, int, int> at) =>
		CWikiMapRaster.Of((x, row) => at(x, height - 1 - row), new CWikiMapView(0, 0, width, height));

	/// <summary>
	/// The world of a raster: provinces meeting where their texels do, each at its texels' middle, sea those given, held as
	/// given, of one side only with themselves, and the divisions arriving as given.
	/// </summary>
	private static CWikiVideoSweepWorld World(CWikiMapRaster raster, Dictionary<int, string> held,
		Func<long, int, IReadOnlyList<(int, long)>>? takers = null, params int[] seas)
	{
		var neighbours = new Dictionary<int, HashSet<int>>();
		var sums = new Dictionary<int, (float X, float Y, int N)>();
		int w = raster.Width;
		for (int i = 0; i < raster.Ids.Length; i++)
		{
			int id = raster.Ids[i], x = i % w, y = i / w;
			(float sx, float sy, int n) = sums.GetValueOrDefault(id);
			sums[id] = (sx + x + 0.5f, sy + y + 0.5f, n + 1);
			foreach (int j in new[] { x + 1 < w ? i + 1 : -1, y + 1 < raster.Height ? i + w : -1 })
			{
				if (j >= 0 && raster.Ids[j] != id)
				{
					(neighbours.TryGetValue(id, out var a) ? a : neighbours[id] = new()).Add(raster.Ids[j]);
					(neighbours.TryGetValue(raster.Ids[j], out var b) ? b : neighbours[raster.Ids[j]] = new()).Add(id);
				}
			}
		}
		return new CWikiVideoSweepWorld
		{
			IsSea = id => seas.Contains(id),
			Neighbours = id => neighbours.TryGetValue(id, out var set) ? set.ToList() : new List<int>(),
			Position = id => sums.TryGetValue(id, out var s) ? (s.X / s.N, s.Y / s.N) : (0, 0),
			HeldBefore = id => held.GetValueOrDefault(id, ""),
			Allied = (_, a, b) => a.Length > 0 && a == b,
			Takers = takers ?? ((_, _) => Array.Empty<(int, long)>()),
		};
	}

	private static bool Enemies(string a, string b) => a.Length > 0 && b.Length > 0 && a != b;

	/// <summary>A field's value at a texel of a sweep.</summary>
	private static float FieldOf(CWikiVideoSweep sweep, int width, int x, int y) => sweep.Field[Array.IndexOf(sweep.Texels, y * width + x)];

	[Fact]
	public void A_province_taken_from_the_west_is_swept_from_its_western_edge_over_the_march()
	{
		// Germany's province 1 to the west, Poland's 2 in the middle, Poland's 3 to the east; a German division sets out from 1
		// at hour 100 and arrives in 2 at 160, when 2 changes hands.
		CWikiMapRaster raster = Raster(30, 10, (x, _) => x < 10 ? 1 : x < 20 ? 2 : 3);
		var held = new Dictionary<int, string> { [1] = "GER", [2] = "POL", [3] = "POL" };
		CWikiVideoSweepWorld world = World(raster, held, (hour, p) => hour == 160 && p == 2 ? new[] { (1, 100L) } : Array.Empty<(int, long)>());
		CWikiVideoSweeps sweeps = CWikiVideoSweeps.Plan(raster, world, new[] { (160L, 2, "POL", "GER") });

		CWikiVideoSweep sweep = Assert.Single(sweeps.All);
		Assert.Equal(EWikiVideoSweepSeeds.Origin, sweep.Seeds);
		Assert.Equal(100, sweep.Start);
		Assert.Equal(160, sweep.End);
		Assert.Equal(new[] { 2 }, sweep.Provinces);
		Assert.Equal(new[] { "POL" }, sweep.Before);
		Assert.Equal("GER", sweep.After);
		// Its field 0 at the western edge and 1 at the eastern, rising across every row.
		for (int y = 0; y < 10; y++)
		{
			Assert.Equal(0f, FieldOf(sweep, 30, 10, y), 2);
			Assert.Equal(1f, FieldOf(sweep, 30, 19, y), 2);
			for (int x = 11; x < 20; x++)
			{
				Assert.True(FieldOf(sweep, 30, x, y) > FieldOf(sweep, 30, x - 1, y));
			}
		}
		// Halfway through the march, its western half the taker's and its eastern still its holder's; before and after, none.
		sweeps.At(99);
		Assert.Empty(sweeps.Active);
		Assert.Null(sweeps.Before(2));
		sweeps.At(130);
		Assert.Same(sweep, Assert.Single(sweeps.Active));
		Assert.Equal("POL", sweeps.Before(2));
		Assert.Equal("GER", sweeps.After(2));
		Assert.True(sweeps.Margin(2, new Vector2(12.5f, 5.5f)) > 0);
		Assert.True(sweeps.Margin(2, new Vector2(18.5f, 5.5f)) < 0);
		Assert.True(sweeps.RasterChanged);
		Assert.Equal(sweep.Number, sweeps.SweepAt[5 * 30 + 15]);
		// Its ring two texels deep on either side, its edge's field.
		Assert.Equal(sweep.Number, sweeps.SweepAt[5 * 30 + 8]);
		Assert.Equal(sweep.Number, sweeps.SweepAt[5 * 30 + 21]);
		Assert.Equal(0, sweeps.SweepAt[5 * 30 + 7]);
		Assert.Equal(0f, sweeps.Field[5 * 30 + 8], 2);
		sweeps.At(131);
		Assert.False(sweeps.RasterChanged);
		sweeps.At(160);
		Assert.Empty(sweeps.Active);
		Assert.Equal(-1f, sweeps.Levels[sweep.Number]);
		Assert.Equal(0, sweeps.SweepAt[5 * 30 + 15]);
	}

	[Fact]
	public void The_field_goes_round_a_lake_not_over_it()
	{
		// Province 2 a ring about a lake (9): seeded at its west side, the east side's middle is reached round the lake, so
		// farther than its straight line, and every texel is reached.
		CWikiMapRaster raster = Raster(20, 20, (x, y) => x < 2 ? 1 : x is >= 6 and <= 15 && y is >= 3 and <= 16 ? 9 : 2);
		var held = new Dictionary<int, string> { [1] = "GER", [2] = "POL" };
		CWikiVideoSweeps sweeps = CWikiVideoSweeps.Plan(raster, World(raster, held, (_, p) => p == 2 ? new[] { (1, 0L) } : Array.Empty<(int, long)>(), 9),
			new[] { (50L, 2, "POL", "GER") });
		CWikiVideoSweep sweep = Assert.Single(sweeps.All);
		// The texels just east of the lake, on its middle row, the farthest.
		float east = FieldOf(sweep, 20, 17, 10), north = FieldOf(sweep, 20, 10, 1);
		Assert.True(east > 0.85f, $"east {east}");
		Assert.True(north < east);
		Assert.DoesNotContain(sweep.Texels, t => raster.Ids[t] == 9);
	}

	[Fact]
	public void The_window_is_the_records_set_out_where_it_keeps_one_else_four_days_before_the_arrival()
	{
		using var game = new Game();
		CWikiRecord withoutSetOut = game.Record(setOut: false);
		CWikiVideoSweep estimated = Assert.Single(CWikiVideoSweeps.FromRecord(withoutSetOut, game.Map, game.Raster(), Game.Day(1), Game.Day(9)).All);
		// The division made in Soldau on the 1st arrives in Mlawa on the 6th at ten: 96 hours before that.
		Assert.Equal(Game.Day(6) + 10 - CWikiVideoMotion.EstimateHours, estimated.Start);
		Assert.Equal(Game.Day(6) + 10, estimated.End);
		Assert.Equal(EWikiVideoSweepSeeds.Origin, estimated.Seeds);
		Assert.Equal("POL", estimated.Before[0]);
		Assert.Equal("GER", estimated.After);

		using var game2 = new Game();
		CWikiRecord withSetOut = game2.Record(setOut: true);
		CWikiVideoSweep told = Assert.Single(CWikiVideoSweeps.FromRecord(withSetOut, game2.Map, game2.Raster(), Game.Day(1), Game.Day(9)).All);
		// It set out for Mlawa on the 5th at three, as the record tells.
		Assert.Equal(Game.Day(5) + 3, told.Start);
		Assert.Equal(Game.Day(6) + 10, told.End);

		// With the film's legs, its window is its counter's: the province turns as the counter that takes it arrives.
		foreach ((Game each, CWikiRecord r) in new[] { (game, withoutSetOut), (game2, withSetOut) })
		{
			var motion = new CWikiVideoMotion(r, each.Map, Game.Day(1), Game.Day(9));
			CWikiVideoLeg leg = Assert.Single(motion.LegsOf(7));
			CWikiVideoSweep drawn = Assert.Single(CWikiVideoSweeps.FromRecord(r, each.Map, each.Raster(), Game.Day(1), Game.Day(9), motion).All);
			Assert.Equal(leg.SetOut, drawn.Start);
			Assert.Equal(leg.Arrival, drawn.End);
		}
	}

	[Fact]
	public void An_encircled_province_closes_in_from_all_round()
	{
		// Province 2 in the middle of Germany's 1; the division that took it came from 3, which does not meet it.
		CWikiMapRaster raster = Raster(21, 21, (x, y) => x == 0 ? 3 : x is >= 6 and <= 14 && y is >= 6 and <= 14 ? 2 : 1);
		var held = new Dictionary<int, string> { [1] = "GER", [2] = "POL", [3] = "GER" };
		CWikiVideoSweeps sweeps = CWikiVideoSweeps.Plan(raster,
			World(raster, held, (_, p) => p == 2 ? new[] { (3, 10L) } : Array.Empty<(int, long)>()), new[] { (40L, 2, "POL", "GER") });
		CWikiVideoSweep sweep = Assert.Single(sweeps.All);
		Assert.Equal(EWikiVideoSweepSeeds.TakerLand, sweep.Seeds);
		// Its edge all round first, its middle last.
		Assert.Equal(1f, FieldOf(sweep, 21, 10, 10), 2);
		foreach ((int x, int y) in new[] { (6, 10), (14, 10), (10, 6), (10, 14) })
		{
			Assert.True(FieldOf(sweep, 21, x, y) < 0.35f, $"{FieldOf(sweep, 21, x, y)} at {x},{y}");
		}
	}

	[Fact]
	public void Several_takers_sweep_from_each_side_and_meet()
	{
		// Province 2 between Germany's 1 to the west and 3 to the east, taken by divisions from both.
		CWikiMapRaster raster = Raster(30, 6, (x, _) => x < 10 ? 1 : x < 20 ? 2 : 3);
		var held = new Dictionary<int, string> { [1] = "GER", [2] = "POL", [3] = "GER" };
		CWikiVideoSweeps sweeps = CWikiVideoSweeps.Plan(raster,
			World(raster, held, (_, p) => p == 2 ? new[] { (1, 20L), (3, 30L) } : Array.Empty<(int, long)>()), new[] { (60L, 2, "POL", "GER") });
		CWikiVideoSweep sweep = Assert.Single(sweeps.All);
		Assert.Equal(20, sweep.Start);
		Assert.Equal(0f, FieldOf(sweep, 30, 10, 3), 2);
		Assert.Equal(0f, FieldOf(sweep, 30, 19, 3), 2);
		Assert.True(FieldOf(sweep, 30, 14, 3) > 0.8f);
	}

	[Fact]
	public void A_landing_is_swept_from_the_coast()
	{
		// Province 2 with the sea (8) to its west and Poland's 3 to its east; a division lands from the sea.
		CWikiMapRaster raster = Raster(30, 6, (x, _) => x < 10 ? 8 : x < 20 ? 2 : 3);
		var held = new Dictionary<int, string> { [2] = "POL", [3] = "POL" };
		CWikiVideoSweeps sweeps = CWikiVideoSweeps.Plan(raster,
			World(raster, held, (_, p) => p == 2 ? new[] { (8, 5L) } : Array.Empty<(int, long)>(), 8), new[] { (30L, 2, "POL", "ENG") });
		CWikiVideoSweep sweep = Assert.Single(sweeps.All);
		Assert.Equal(EWikiVideoSweepSeeds.Origin, sweep.Seeds);
		Assert.Equal(0f, FieldOf(sweep, 30, 10, 2), 2);
		Assert.Equal(1f, FieldOf(sweep, 30, 19, 2), 2);
	}

	[Fact]
	public void A_drop_with_nothing_of_the_takers_about_it_is_swept_from_its_middle()
	{
		CWikiMapRaster raster = Raster(21, 21, (x, y) => x is >= 5 and <= 15 && y is >= 5 and <= 15 ? 2 : 1);
		var held = new Dictionary<int, string> { [1] = "POL", [2] = "POL" };
		CWikiVideoSweeps sweeps = CWikiVideoSweeps.Plan(raster,
			World(raster, held, (_, p) => p == 2 ? new[] { (77, 5L) } : Array.Empty<(int, long)>()), new[] { (30L, 2, "POL", "GER") });
		CWikiVideoSweep sweep = Assert.Single(sweeps.All);
		Assert.Equal(EWikiVideoSweepSeeds.Middle, sweep.Seeds);
		Assert.True(FieldOf(sweep, 21, 10, 10) < 0.1f);
		Assert.True(FieldOf(sweep, 21, 5, 5) > 0.9f);
	}

	[Fact]
	public void A_province_retaken_is_swept_again_only_once_the_first_sweep_has_ended()
	{
		CWikiMapRaster raster = Raster(30, 6, (x, _) => x < 10 ? 1 : x < 20 ? 2 : 3);
		var held = new Dictionary<int, string> { [1] = "GER", [2] = "POL", [3] = "POL" };
		// Taken at 100 from the west after a march from 10; taken back at 110 from the east after one from 40.
		CWikiVideoSweeps sweeps = CWikiVideoSweeps.Plan(raster, World(raster, held, (hour, p) => (hour, p) switch
		{
			(100, 2) => new[] { (1, 10L) },
			(110, 2) => new[] { (3, 40L) },
			_ => Array.Empty<(int, long)>(),
		}), new[] { (100L, 2, "POL", "GER"), (110L, 2, "GER", "POL") });
		Assert.Equal(2, sweeps.All.Count);
		CWikiVideoSweep first = sweeps.All[0], second = sweeps.All[1];
		Assert.Equal((10.0, 100.0), (first.Start, first.End));
		Assert.Equal((100.0, 110.0), (second.Start, second.End));
		Assert.Equal("GER", second.Before[0]);
		// Never both under way: at 100 the first has ended as the second begins.
		sweeps.At(99.5);
		Assert.Same(first, sweeps.Of(2));
		sweeps.At(100);
		Assert.Same(second, sweeps.Of(2));
		Assert.Single(sweeps.Active);
		Assert.Equal(1f, FieldOf(second, 30, 10, 2), 2);
		Assert.Equal(0f, FieldOf(second, 30, 19, 2), 2);
	}

	[Fact]
	public void A_window_too_short_is_lengthened_and_a_sweep_of_no_taker_follows_the_change()
	{
		CWikiMapRaster raster = Raster(30, 6, (x, _) => x < 10 ? 1 : x < 20 ? 2 : 3);
		var held = new Dictionary<int, string> { [1] = "GER", [2] = "POL", [3] = "POL" };
		CWikiVideoSweeps sweeps = CWikiVideoSweeps.Plan(raster, World(raster, held, (hour, p) => (hour, p) switch
		{
			(100, 2) => new[] { (1, 100L) },
			_ => Array.Empty<(int, long)>(),
		}), new[] { (100L, 2, "POL", "GER"), (100L, 3, "POL", "GER") });
		CWikiVideoSweep taken = sweeps.All.Single(s => s.Provinces[0] == 2), left = sweeps.All.Single(s => s.Provinces[0] == 3);
		Assert.Equal((100 - CWikiVideoSweeps.LeastHours, 100.0), (taken.Start, taken.End));
		Assert.Equal(EWikiVideoSweepSeeds.Handover, left.Seeds);
		Assert.Equal((100.0, 124.0), (left.Start, left.End));
	}

	[Fact]
	public void A_handover_is_one_region_swept_from_the_takers_land_after_the_change()
	{
		// Germany's 1 in the west; Poland's 2, 3 and 4 in a row east of it handed over at one hour, and Lithuania's 5 to
		// Germany at that hour too, apart from them; Poland's 6 kept.
		CWikiMapRaster raster = Raster(50, 6, (x, y) => x < 10 ? 1 : x < 20 ? 2 : x < 30 ? 3 : x < 40 ? 4 : y < 3 ? 6 : 5);
		var held = new Dictionary<int, string> { [1] = "GER", [2] = "POL", [3] = "POL", [4] = "POL", [5] = "LIT", [6] = "POL" };
		CWikiVideoSweeps sweeps = CWikiVideoSweeps.Plan(raster, World(raster, held),
			new[] { (200L, 2, "POL", "GER"), (200L, 3, "POL", "GER"), (200L, 4, "POL", "GER"), (200L, 5, "LIT", "GER") });
		// 2, 3 and 4 one region, and 5, which meets 4, the same region: four provinces taken at one hour by one taker that meet.
		CWikiVideoSweep region = Assert.Single(sweeps.All);
		Assert.Equal(new[] { 2, 3, 4, 5 }, region.Provinces.OrderBy(p => p));
		Assert.Equal("LIT", region.BeforeOf(5));
		Assert.Equal("POL", region.BeforeOf(3));
		Assert.Equal(EWikiVideoSweepSeeds.Handover, region.Seeds);
		Assert.Equal(200, region.Start);
		Assert.Equal(200 + CWikiVideoSweeps.HandoverHours(4), region.End, 6);
		// From Germany's land in the west across the whole region.
		Assert.Equal(0f, FieldOf(region, 50, 10, 2), 2);
		Assert.True(FieldOf(region, 50, 25, 2) < FieldOf(region, 50, 35, 2));
		Assert.True(FieldOf(region, 50, 48, 4) > 0.9f);
		Assert.Equal(24, CWikiVideoSweeps.HandoverHours(1), 6);
		Assert.Equal(72, CWikiVideoSweeps.HandoverHours(2072), 6);
	}

	[Fact]
	public void A_sweeps_ring_is_taken_back_where_a_neighbours_sweep_ends_first()
	{
		// 2 and 3 both being taken from the west; 2's sweep ends first, then 3's ring covers 2's texels beside it.
		CWikiMapRaster raster = Raster(30, 6, (x, _) => x < 10 ? 1 : x < 20 ? 2 : 3);
		var held = new Dictionary<int, string> { [1] = "GER", [2] = "POL", [3] = "POL" };
		CWikiVideoSweeps sweeps = CWikiVideoSweeps.Plan(raster, World(raster, held, (hour, p) => (hour, p) switch
		{
			(50, 2) => new[] { (1, 0L) },
			(90, 3) => new[] { (2, 10L) },
			_ => Array.Empty<(int, long)>(),
		}), new[] { (50L, 2, "POL", "GER"), (90L, 3, "POL", "GER") });
		CWikiVideoSweep two = sweeps.All.Single(s => s.Turns(2)), three = sweeps.All.Single(s => s.Turns(3));
		sweeps.At(20);
		Assert.Equal(two.Number, sweeps.SweepAt[2 * 30 + 19]);
		Assert.Equal(three.Number, sweeps.SweepAt[2 * 30 + 20]);
		sweeps.At(60);
		Assert.Equal(three.Number, sweeps.SweepAt[2 * 30 + 19]);
		Assert.Equal(three.Number, sweeps.SweepAt[2 * 30 + 18]);
		Assert.Equal(0, sweeps.SweepAt[2 * 30 + 17]);
	}

	[Fact]
	public void The_moving_edge_is_a_smooth_front_and_the_provinces_lines_are_cut_where_it_meets_them()
	{
		// Poland's 2 under Poland's 4 to the north, taken from Germany's 1 to the west; 3 Poland's to the east.
		CWikiMapRaster raster = Raster(40, 30, (x, y) => y < 6 ? 4 : x < 10 ? 1 : x < 30 ? 2 : 3);
		var held = new Dictionary<int, string> { [1] = "GER", [2] = "POL", [3] = "POL", [4] = "POL" };
		CWikiVideoSweeps sweeps = CWikiVideoSweeps.Plan(raster,
			World(raster, held, (_, p) => p == 2 ? new[] { (1, 0L) } : Array.Empty<(int, long)>()), new[] { (100L, 2, "POL", "GER") });
		CWikiVideoEdges edges = CWikiVideoEdges.Of(raster);
		var lines = new CWikiVideoSweepLines(edges, new CWikiVideoChains(edges));
		sweeps.At(50);
		(HashSet<(int, int)> pairs, List<Vector2[]> fronts) = lines.Of(sweeps, id => held[id], Enemies);
		Assert.Contains((1, 2), pairs);
		Assert.Contains((2, 4), pairs);
		Assert.DoesNotContain((1, 4), pairs);

		// The edge: one line down the province halfway across, its every turn gentle - no step of the raster.
		List<Vector2[]> edge = CWikiVideoSweepLines.Edge(sweeps, sweeps.Active[0], Enemies);
		Vector2[] line = Assert.Single(edge);
		Assert.All(line, p => Assert.InRange(p.X, 17f, 23f));
		Assert.True(line.Max(p => p.Y) - line.Min(p => p.Y) > 20);
		for (int i = 1; i + 1 < line.Length; i++)
		{
			Vector2 a = Vector2.Normalize(line[i] - line[i - 1]), b = Vector2.Normalize(line[i + 1] - line[i]);
			Assert.True(Vector2.Dot(a, b) > 0.7f, $"a turn of more than 45 degrees at {line[i]}");
		}
		// The line between 2 and 4 a front over 2's western half, which Germany holds now, and not over its eastern; that
		// between 1 and 2 none, 2 Germany's along it.
		Vector2[] north = fronts.Single(f => f.All(p => MathF.Abs(p.Y - 6) < 0.6f));
		Assert.InRange(north.Min(p => p.X), 9f, 11f);
		Assert.InRange(north.Max(p => p.X), 18f, 22f);
		Assert.DoesNotContain(fronts, f => f.All(p => MathF.Abs(p.X - 10) < 0.6f && p.Y > 8));
		Assert.Equal(edge.Count + 1, fronts.Count);
	}

	/// <summary>Three provinces in a row, two pixels wide each, as the video's tests have them: Soldau (2), Mlawa (1), Ciechanow (3).</summary>
	private sealed class Game : IDisposable
	{
		private readonly string _root = Path.Combine(Path.GetTempPath(), "openhoi3-wikisweep-" + Guid.NewGuid().ToString("N"));

		public CMap Map { get; }

		public Game()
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
			Map = CMap.Load(CDirectorySettings.At(_root), _ => { });
		}

		public CWikiMapRaster Raster() => CWikiMapRaster.Of(Map.ProvinceAt, new CWikiMapView(0, 0, 6, 4));

		public static long Day(int day) => (long)new CDate(1939, 9, day).DayNumber * CGameState.HoursPerDay;

		/// <summary>
		/// The game on 10 September 1939: a German division made in Soldau on the 1st arriving in Mlawa on the 6th at ten,
		/// when Mlawa changes hands; with <paramref name="setOut"/> the record telling it set out for Mlawa on the 5th at three.
		/// </summary>
		public CWikiRecord Record(bool setOut)
		{
			var ger = new CCountryTag("GER");
			var pol = new CCountryTag("POL");
			var state = new CGameState(new CDate(1939, 9, 10),
				new[]
				{
					new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false) { Owner = pol, Controller = ger },
					new CProvince(2, "Soldau", isSea: false) { Owner = ger, Controller = ger },
					new CProvince(3, "Ciechanow", isSea: false) { Owner = pol, Controller = pol },
				},
				new[]
				{
					new CCountry { Tag = ger, Name = "Germany", DefinitionFile = "", Capital = 2, Color = new CColor(0.4f, 0.4f, 0.4f, 1f) },
					new CCountry { Tag = pol, Name = "Poland", DefinitionFile = "", Capital = 1, Color = new CColor(0.8f, 0.3f, 0.3f, 1f) },
				});
			state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
			var war = new CWar("Fall Weiss");
			war.Attackers.Add(ger);
			war.Defenders.Add(pol);
			state.Wars.Add(war);
			CPlaythrough record = state.Playthrough;
			int g = record.Texts.Of("GER"), p = record.Texts.Of("POL");
			record.TableNamed("unit_created")!.Add(Day(1), 7, g, (int)EUnitKind.Division, 2, 0, 0, 0);
			record.TableNamed("war_started")!.Add(Day(2) + 12, 1, g, p);
			if (setOut)
			{
				record.TableNamed("unit_set_out")!.Add(Day(1), 7, 0);
				record.TableNamed("unit_set_out")!.Add(Day(5) + 3, 7, 1);
			}
			record.TableNamed("province_controller")!.Add(Day(6) + 10, 1, p, g);
			record.TableNamed("unit_moved")!.Add(Day(6) + 10, 7, 1);
			return new CWikiRecord(state, new CWikiWords(key => key)) { Map = Map };
		}

		public void Dispose()
		{
			if (Directory.Exists(_root))
			{
				Directory.Delete(_root, recursive: true);
			}
		}
	}

	public void Dispose()
	{
	}
}
