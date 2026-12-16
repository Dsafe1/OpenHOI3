using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.MapCheck;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Weather;

namespace OpenHOI3.Content.MapEdit;

/// <summary>
/// Mend (<c>docs/mapeditor.md</c>, section 2): for a province its paint makes too cold or too warm, the fewest pixels that put it
/// right. Only pixels its terrain is counted in are taken, of the paint that is wrong, and the new paint grows from what there is
/// of it already rather than being strewn about.
/// </summary>
public static class CMender
{
	/// <summary>How far about a province its look is asked of the land round it, where it has none of the paint itself.</summary>
	private const int About = 30;

	/// <summary>What there is to mend, by the terrain the history files name, the most provinces first.</summary>
	public static List<CMendKind> Kinds(CMapCheckReport report)
	{
		CMapFacts facts = report.Facts;
		List<CMapColour> colours = CMapColours.Of(report);
		var spares = new Queue<byte>(colours.Where(colour => colour.IsSpare).Select(colour => colour.Index));
		var kinds = new List<CMendKind>();
		foreach (IGrouping<CTerrain, int> kind in report.New.Where(one => one.Check == EMapCheck.PaintedTemperature).Select(one => one.Province)
			.GroupBy(id => facts.HistoryTerrain(id)!).OrderByDescending(group => group.Count()).ThenBy(group => group.Key.Name, StringComparer.Ordinal))
		{
			bool has = colours.Any(colour => ReferenceEquals(colour.Terrain, kind.Key));
			kinds.Add(new CMendKind(kind.Key, kind.OrderBy(id => id).ToList(), has, !has && spares.TryDequeue(out byte spare) ? spare : null, Look(facts, kind.Key, kind)));
		}
		return kinds;
	}

	/// <summary>The number most painted in some provinces whose terrain is of a kind with the one wanted - hills for jungle hills - or most painted of all.</summary>
	private static byte Look(CMapFacts facts, CTerrain wanted, IEnumerable<int> provinces)
	{
		var counts = new int[256];
		foreach (int at in provinces.SelectMany(id => Window(facts, id)))
		{
			counts[At(facts, at)]++;
		}
		int[] category = facts.Definition.CategoryOfIndex;
		bool Drawn(int index) => category[index] >= 0 && !facts.Definition.Categories[category[index]].IsWater && facts.Definition.PriorityOfIndex![index] >= 0;
		int best = Enumerable.Range(0, 256).Where(Drawn).OrderBy(index => Likeness(wanted, facts.Definition.Categories[category[index]]))
			.ThenByDescending(index => counts[index]).FirstOrDefault(index => counts[index] > 0, -1);
		return (byte)(best >= 0 ? best : Enumerable.Range(0, 256).FirstOrDefault(Drawn));
	}

	/// <summary>How little a terrain looks like another, by their names: nought its first part the same, one another part, two none.</summary>
	private static int Likeness(CTerrain wanted, CTerrain terrain)
	{
		string[] parts = wanted.Name.Split('_'), of = terrain.Name.Split('_');
		return parts[0] == of[0] ? 0 : parts.Intersect(of).Any() ? 1 : 2;
	}

	/// <summary>The pixels a province's terrain is counted in, as <c>y * width + x</c>.</summary>
	private static List<int> Window(CMapFacts facts, int id)
	{
		CMap map = facts.Map;
		CMapPosition text = facts.Text(id);
		const int half = CTerrainReader.Window / 2;
		var places = new List<int>();
		for (int y = Math.Max(0, text.Y - half); y < Math.Min(map.Height, text.Y + half); y++)
		{
			for (int x = Math.Max(0, text.X - half); x < Math.Min(map.Width, text.X + half); x++)
			{
				if (map.ProvinceAt(x, y) == id)
				{
					places.Add(y * map.Width + x);
				}
			}
		}
		return places;
	}

	private static byte At(CMapFacts facts, int at) => facts.TerrainBitmap!.StoredRow(facts.Map.Height - 1 - at / facts.Map.Width)[at % facts.Map.Width];

	/// <summary>What to paint for a kind of province.</summary>
	/// <param name="without">Provinces left as they are.</param>
	public static CMendPlan Plan(CMapCheckReport report, CMendKind kind, IReadOnlySet<int>? without = null)
	{
		var mended = new List<CMendedProvince>();
		var pixels = new List<CPaintedPixel>();
		foreach (int id in kind.Provinces)
		{
			(CMendedProvince one, List<CPaintedPixel> painted) = Mend(report.Facts, id);
			mended.Add(one);
			if (without?.Contains(id) != true)
			{
				pixels.AddRange(painted);
			}
		}
		return new CMendPlan(kind, mended, pixels);
	}

	private static double Base(CMapFacts facts, int id, int category) =>
		CProvinceWeather.MapBase(facts.Climate(id), facts.Definition.Categories[category]).Raw / (double)CFixedPoint.Scale;

	/// <summary>
	/// Whether the weather is much the same over a terrain as over the one wanted: within the degrees the check would have let
	/// pass, and as wet or as dry. Told by the terrain wanted and not by the neighbours, whose own paint may be wrong: so a
	/// province once mended stays so, whatever is mended beside it.
	/// </summary>
	private static bool AsGood(CTerrain terrain, CTerrain wanted) => !terrain.IsWater
		&& Math.Abs(terrain.Temperature.Raw - wanted.Temperature.Raw) < CMapChecks.Near * CFixedPoint.Scale
		&& Math.Abs(terrain.Humidity.Raw - wanted.Humidity.Raw) < Dryness * CFixedPoint.Scale;

	/// <summary>How far apart two terrains' <c>humidity</c> may be: a desert's is 50 below nought, every other's within 5 of it.</summary>
	private const int Dryness = 10;

	private static (CMendedProvince, List<CPaintedPixel>) Mend(CMapFacts facts, int id)
	{
		double about = facts.NeighbourBase(id) ?? facts.Base(id), off = facts.Base(id) - about;
		CTerrainReader.Definition definition = facts.Definition;
		CTerrain[] categories = definition.Categories;
		List<int> window = Window(facts, id);
		var numbers = window.ToDictionary(at => at, at => At(facts, at));
		var counts = new int[categories.Length];
		foreach (byte number in numbers.Values.Where(number => definition.CategoryOfIndex[number] >= 0))
		{
			counts[definition.CategoryOfIndex[number]]++;
		}
		CTerrain wanted = facts.HistoryTerrain(id) ?? categories[Math.Max(0, CTerrainReader.MostPainted(counts))];
		bool Right(int category) => AsGood(categories[category], wanted);
		int[] nearby = new int[categories.Length];
		foreach (byte number in Box(facts, id, About).Where(number => definition.CategoryOfIndex[number] >= 0))
		{
			nearby[definition.CategoryOfIndex[number]]++;
		}
		// The terrain of the history file where it can be painted; else one as good for the weather, of its kind before others, and of those what is
		// painted there or else round it.
		int target = Enumerable.Range(0, categories.Length).Where(category => Right(category) && definition.CategoryOfIndex.Contains(category))
			.OrderBy(category => ReferenceEquals(categories[category], wanted) ? 0 : 1).ThenBy(category => Likeness(wanted, categories[category]))
			.ThenByDescending(category => counts[category]).ThenByDescending(category => nearby[category]).ThenBy(category => category).FirstOrDefault(-1);
		if (target < 0 || window.Count == 0)
		{
			return (new CMendedProvince(id, null, 0, off, off), new List<CPaintedPixel>());
		}
		int width = facts.Map.Width;
		byte usual = Usual(facts, id, target, numbers);
		var painted = new Dictionary<int, byte>();
		CMapPosition text = facts.Text(id);
		// How much of the new paint is about each pixel, and the middle of it all, kept as it grows.
		IEnumerable<int> Round(int at) => new[] { at - 1, at + 1, at - width, at + width, at - width - 1, at - width + 1, at + width - 1, at + width + 1 }
			.Where(numbers.ContainsKey);
		var beside = window.ToDictionary(at => at, _ => 0);
		long sumX = 0, sumY = 0;
		int all = 0;
		void Add(int at)
		{
			(sumX, sumY, all) = (sumX + at % width, sumY + at / width, all + 1);
			foreach (int one in Round(at))
			{
				beside[one]++;
			}
		}
		foreach (int at in window.Where(at => definition.CategoryOfIndex[numbers[at]] == target))
		{
			Add(at);
		}
		while (CTerrainReader.MostPainted(counts) is >= 0 and var most && !Right(most))
		{
			// Of the paint that is wrong the pixel with the most of the new about it, nearest the middle of the new, or of the name.
			double middleX = all > 0 ? sumX / (double)all : text.X, middleY = all > 0 ? sumY / (double)all : text.Y;
			int next = window.Where(at => definition.CategoryOfIndex[numbers[at]] == most)
				.MaxBy(at => beside[at] - (Square(at % width - middleX) + Square(at / width - middleY)) / 10_000.0);
			byte with = Round(next).Select(at => numbers[at]).Where(number => definition.CategoryOfIndex[number] == target).GroupBy(number => number).OrderByDescending(group => group.Count()).Select(group => (byte?)group.Key).FirstOrDefault() ?? usual;
			painted.TryAdd(next, numbers[next]);
			numbers[next] = with;
			Add(next);
			counts[most]--;
			counts[target]++;
		}
		double then = Base(facts, id, Math.Max(0, CTerrainReader.MostPainted(counts))) - about;
		return (new CMendedProvince(id, categories[target], painted.Count, off, then), painted.Select(one => new CPaintedPixel(one.Key, one.Value, numbers[one.Key])).ToList());
	}

	private static double Square(double value) => value * value;

	/// <summary>The look of a terrain where a province has none beside a pixel: the one painted most in the province, in the land round it, or on the map.</summary>
	private static byte Usual(CMapFacts facts, int id, int target, IReadOnlyDictionary<int, byte> window)
	{
		int[] category = facts.Definition.CategoryOfIndex;
		byte? Most(IEnumerable<byte> numbers) => numbers.Where(number => category[number] == target).GroupBy(number => number)
			.OrderByDescending(group => group.Count()).ThenBy(group => group.Key).Select(group => (byte?)group.Key).FirstOrDefault();
		if ((Most(window.Values) ?? Most(Box(facts, id, 0)) ?? Most(Box(facts, id, About))) is { } near)
		{
			return near;
		}
		int[] painted = CMapColours.Count(facts.TerrainBitmap);
		return (byte)Enumerable.Range(0, 256).Where(index => category[index] == target).MaxBy(index => painted[index]);
	}

	/// <summary>The numbers painted in the box about a province, so many pixels wider every way.</summary>
	private static IEnumerable<byte> Box(CMapFacts facts, int id, int more)
	{
		CProvinceShape shape = facts.Map.Shapes[id];
		for (int y = Math.Max(0, shape.MinY - more); y <= Math.Min(facts.Map.Height - 1, shape.MaxY + more); y++)
		{
			for (int x = Math.Max(0, shape.MinX - more); x <= Math.Min(facts.Map.Width - 1, shape.MaxX + more); x++)
			{
				yield return At(facts, y * facts.Map.Width + x);
			}
		}
	}
}
