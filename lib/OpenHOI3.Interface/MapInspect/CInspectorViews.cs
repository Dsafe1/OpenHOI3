using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.MapCheck;
using OpenHOI3.Interface.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Weather;

namespace OpenHOI3.Interface.MapInspect;

/// <summary>
/// The map inspector's views (<c>docs/mapinspector.md</c>, section 4): what each lays over a province and how strongly, the
/// colours of the two painted pictures, and the legend. Every colour but a terrain's own is ours.
/// </summary>
public sealed class CInspectorViews
{
	private const float Strong = 0.72f;

	/// <summary>The temperatures from cold to hot, the degrees each colour stands at and what lies between mixed.</summary>
	private static readonly (double At, CColor Colour)[] Heat =
	{
		(-30, Rgb(10, 20, 110)), (-15, Rgb(45, 100, 225)), (0, Rgb(150, 200, 255)), (7, Rgb(70, 200, 130)), (15, Rgb(90, 190, 50)),
		(22, Rgb(235, 215, 60)), (30, Rgb(215, 45, 30)),
	};

	/// <summary>So many degrees off its neighbours is the strongest colour.</summary>
	private const double FarOff = 20;

	private static readonly CColor Colder = Rgb(40, 80, 235), Warmer = Rgb(230, 50, 30), Found = Rgb(255, 120, 0), Old = Rgb(225, 225, 225),
		Alike = Rgb(120, 200, 110), Apart = Rgb(250, 190, 60), FarApart = Rgb(225, 45, 35);

	private static readonly CColor[] Several =
	{
		Rgb(230, 120, 60), Rgb(80, 150, 230), Rgb(120, 200, 90), Rgb(220, 200, 70), Rgb(180, 110, 220), Rgb(80, 200, 200), Rgb(235, 130, 170), Rgb(160, 130, 90),
	};

	private readonly CMapCheckReport _report;
	private readonly CMapFacts _facts;
	private HashSet<int> _found = new();
	private HashSet<int> _old = new();
	private Dictionary<string, HashSet<int>>? _regions;

	public CInspectorViews(CMapCheckReport report)
	{
		_report = report;
		_facts = report.Facts;
		Refresh();
	}

	/// <summary>The findings taken anew, the map editor having changed them.</summary>
	public void Refresh()
	{
		_found = _report.New.Select(one => one.Province).ToHashSet();
		_old = _report.Old.Concat(_report.Silenced).Select(one => one.Province).ToHashSet();
	}

	public static string Title(EInspectorView view) => view switch
	{
		EInspectorView.Plain => "The map alone",
		EInspectorView.Findings => "What the check found",
		EInspectorView.TerrainsDiffer => "Where paint and history file differ",
		EInspectorView.PaintedTerrain => "Terrain by the paint",
		EInspectorView.HistoryTerrain => "Terrain by the history file",
		EInspectorView.TerrainPixels => "terrain.bmp, pixel by pixel",
		EInspectorView.TerrainPalette => "terrain.bmp, as a paint program shows it",
		EInspectorView.Provinces => "Provinces",
		EInspectorView.Rivers => "Rivers and river crossings",
		EInspectorView.Temperature => "Base temperature",
		EInspectorView.OffNeighbours => "Colder or warmer than the neighbours",
		EInspectorView.Climate => "Climate",
		EInspectorView.ClimatePixels => "climate.bmp, pixel by pixel",
		EInspectorView.WeatherRegions => "Weather regions",
		EInspectorView.Continents => "Continents",
		_ => "A region",
	};

	/// <summary>What a view is for, in a sentence.</summary>
	public static string Explanation(EInspectorView view) => view switch
	{
		EInspectorView.Plain => "The map as the game draws it.",
		EInspectorView.Findings => "Orange: something to look at. Pale: only what the base game has too, or what the mod has silenced.",
		EInspectorView.TerrainsDiffer => "Fights and movement go by the history file's terrain, the weather by the painted one. Red: the two make 5 degrees or more of difference to the weather.",
		EInspectorView.PaintedTerrain => "The terrain painted most around the province's name in terrain.bmp. The weather goes by it.",
		EInspectorView.HistoryTerrain => "The terrain the province's file in history/provinces names. Uncoloured where it names none, and the paint counts.",
		EInspectorView.TerrainPixels => "Each pixel of terrain.bmp in the colour of the terrain that terrain.txt gives its palette number.",
		EInspectorView.TerrainPalette => "Each pixel of terrain.bmp in the colour of its own palette.",
		EInspectorView.Provinces => "Whose each pixel of provinces.bmp is, every province unlike those beside it. Blue is sea.",
		EInspectorView.Rivers => "Each pixel of rivers.bmp, and the borders by what they are to who crosses them. A border is a river crossing where the line from the one province's units to the other's meets any river pixel, or where adjacencies.csv says so.",
		EInspectorView.Temperature => "What the climate and the painted terrain give a province, before the season, the night and the clouds. With climates of the mod's own, the middle of its climate's or its weather region's year, before those about it are blended in.",
		EInspectorView.OffNeighbours => "How far a province's base temperature is from the middle of its land neighbours'.",
		EInspectorView.Climate => "What climate.bmp gives at the point where a province's units stand. With climates of the mod's own, the middle of the climate's year, each climate a little lighter or darker than others as warm.",
		EInspectorView.ClimatePixels => "Each pixel of climate.bmp by the temperature it gives, or by the middle of the year of the mod's climate it stands for.",
		EInspectorView.WeatherRegions => "The groups of provinces map/openhoi_weather_regions.txt gives weather of their own, each in a colour. Uncoloured is in none.",
		EInspectorView.Continents => "The continent continent.txt lists a province on.",
		_ => "The provinces one region of region.txt lists.",
	};

	/// <summary>Whether a view is of a picture's pixels and not of the provinces.</summary>
	public static bool ByPixel(EInspectorView view) => view is EInspectorView.TerrainPixels or EInspectorView.TerrainPalette or EInspectorView.ClimatePixels or EInspectorView.Provinces or EInspectorView.Rivers;

	/// <summary>Whether a view has anything to show of this map: the weather regions are an enhanced mod's alone.</summary>
	public bool Offers(EInspectorView view) => view != EInspectorView.WeatherRegions || _facts.WeatherRegions.Count > 0;

	/// <summary>The regions by name, in their file's order.</summary>
	public IReadOnlyList<string> Regions => _facts.Map.Regions.Select(region => region.Name).Distinct().ToList();

	/// <summary>What a view lays over a province, or null for nothing.</summary>
	/// <param name="region">The region shown in the view of one.</param>
	public CCustomMapShade? Over(EInspectorView view, int id, string region = "")
	{
		if (!_facts.OnMap(id))
		{
			return null;
		}
		bool land = _facts.IsLand(id);
		switch (view)
		{
			case EInspectorView.Findings:
				return _found.Contains(id) ? new CCustomMapShade(Found, 0.8f) : _old.Contains(id) ? new CCustomMapShade(Old, 0.35f) : null;
			case EInspectorView.TerrainsDiffer when land:
				return new CCustomMapShade(!_facts.TerrainsDiffer(id) ? Alike : TellsApart(id) ? FarApart : Apart, _facts.TerrainsDiffer(id) ? Strong : 0.35f);
			case EInspectorView.PaintedTerrain when land:
				return Of(_facts.Terrain(id));
			case EInspectorView.HistoryTerrain when land:
				return Of(_facts.HistoryTerrain(id));
			case EInspectorView.Temperature:
				return new CCustomMapShade(Heated(_facts.Base(id)), Strong);
			case EInspectorView.Climate:
				return new CCustomMapShade(ClimateColour(_facts.Climate(id)), Strong);
			case EInspectorView.WeatherRegions when _facts.WeatherRegion(id) is { } weather:
				return SlotColour(1 + WeatherIndex(weather) % LandSlots) is { } colour ? new CCustomMapShade(colour, 0.6f) : null;
			case EInspectorView.OffNeighbours when land && _facts.OffNeighbours(id) is { } off && Math.Abs(off) >= 1:
				return new CCustomMapShade(off < 0 ? Colder : Warmer, (float)(0.15 + 0.7 * Math.Min(1, Math.Abs(off) / FarOff)));
			case EInspectorView.Continents when land && ContinentIndex(id) is >= 0 and var index:
				return new CCustomMapShade(Several[index % Several.Length], 0.6f);
			case EInspectorView.Region when Members(region).Contains(id):
				return new CCustomMapShade(Found, 0.7f);
			default:
				return null;
		}
	}

	private static CCustomMapShade? Of(CTerrain? terrain) => terrain is null ? null : new CCustomMapShade(terrain.Color, Strong);

	/// <summary>Whether the two terrains make five degrees or more of difference to the weather.</summary>
	private bool TellsApart(int id) => Math.Abs(_facts.Base(id) - _facts.BaseByHistory(id)) >= CMapChecks.Near;

	private int ContinentIndex(int id) => id < _facts.Map.Continents.Count ? _facts.Map.ContinentNames.ToList().IndexOf(_facts.Map.Continents[id]) : -1;

	private HashSet<int> Members(string region)
	{
		_regions ??= _facts.Map.Regions.GroupBy(one => one.Name).ToDictionary(group => group.Key, group => group.SelectMany(one => one.Provinces).ToHashSet());
		return _regions.TryGetValue(region, out HashSet<int>? members) ? members : _none;
	}

	private static readonly HashSet<int> _none = new();

	private Dictionary<string, int>? _weather;

	private int WeatherIndex(CWeatherRegion region) => (_weather ??= _facts.WeatherRegions.Select((one, index) => (one.Name, index)).GroupBy(one => one.Name)
		.ToDictionary(group => group.Key, group => group.First().index)).GetValueOrDefault(region.Name);

	/// <summary>What a number of climate.bmp is: a climate of the mod's by name with the middle of its year, or the degrees the original's rule makes of it.</summary>
	public string ClimateText(int index)
	{
		string degrees = _facts.ClimateDegrees(index).ToString("0.0", CultureInfo.InvariantCulture) + "\u00b0";
		return !_facts.HasClimates ? degrees : _facts.Climates[index] is { } climate ? $"{climate.Name}, {degrees}" : "none of the mod's climates";
	}

	/// <summary>A climate's coldest and warmest time of the year, by day and by night.</summary>
	public static string YearText(CClimateSeason climate)
	{
		string At(int month) => string.Create(CultureInfo.InvariantCulture, $"{climate.DayFigure.InMonth(month) / (double)CFixedPoint.Scale:0.0}\u00b0 by day, {climate.NightFigure.InMonth(month) / (double)CFixedPoint.Scale:0.0}\u00b0 by night");
		return $"Winter {At(0)}. Summer {At(6)}.";
	}

	/// <summary>
	/// The colour of a number of climate.bmp: its temperature's, and where the numbers are the mod's climates a little lighter or
	/// darker by the number, so that two as warm can be told apart; a number none of them has in a colour nothing else is.
	/// </summary>
	private CColor ClimateColour(int index)
	{
		CColor heat = Heated(_facts.ClimateDegrees(index));
		if (!_facts.HasClimates)
		{
			return heat;
		}
		if (_facts.Climates[index] is null)
		{
			return NoClimate;
		}
		float shade = 0.75f + 0.25f * (index * 5 % 8) / 7f;
		return new CColor(heat.R * shade, heat.G * shade, heat.B * shade);
	}

	private static readonly CColor NoClimate = Rgb(255, 0, 200);

	/// <summary>The colour of each palette index of the picture a view by pixel shows; null for an index terrain.txt knows nothing of.</summary>
	public CColor?[] Palette(EInspectorView view)
	{
		var palette = new CColor?[256];
		CTerrainReader.Definition definition = _facts.Definition;
		for (int index = 0; index < palette.Length; index++)
		{
			palette[index] = view == EInspectorView.ClimatePixels ? ClimateColour(index)
				: view == EInspectorView.Provinces ? SlotColour(index)
				: view == EInspectorView.Rivers ? KindOfWidthColour(index) ?? RiverColour(index)
				: view == EInspectorView.TerrainPalette ? _facts.TerrainBitmap?.PaletteColour(index) is var (red, green, blue) ? Rgb(red, green, blue) : null
				: definition.CategoryOfIndex is { } of && of[index] >= 0 ? definition.Categories[of[index]].Color : null;
		}
		return palette;
	}

	private static readonly CColor Spring = Rgb(40, 230, 60), Joins = Rgb(240, 40, 40), Undrawn = Rgb(140, 20, 220);

	/// <summary>The colour of a number of rivers.bmp, as the game's own palette has them: a source green, a junction red, a river from light to dark with its width. Null for no river.</summary>
	public static CColor? RiverColour(int number) => number switch
	{
		CRiverFacts.Source => Spring,
		CRiverFacts.Junction => Joins,
		>= CRiverFacts.First and <= CRiverFacts.LastRiver => Wide((number - CRiverFacts.First) % 10),
		// Nothing follows it, but who walks over it crosses a river.
		< CRiverFacts.Water => Undrawn,
		_ => null,
	};

	/// <summary>The colour of a river's width, 0 the narrowest to 9.</summary>
	private static CColor Wide(int width) => new(0.55f - 0.055f * width, 0.95f - 0.085f * width, 1f - 0.035f * width);

	/// <summary>What the kinds of river an enhanced game's mod declares are shown in, in their file's order: none a colour of <see cref="BorderColour(ERiverBorder)"/>.</summary>
	private static readonly CColor[] Kinds = { Rgb(140, 245, 255), Rgb(30, 140, 255), Rgb(125, 50, 245), Rgb(0, 190, 160), Rgb(20, 40, 150), Rgb(190, 160, 255) };

	/// <summary>The colour of a kind of river by its name, on its pixels and on the borders it makes; null where the mod has no such kind.</summary>
	public CColor? KindColour(string? name)
	{
		int nth = name is null || _facts.Map.RiverKinds is not { } kinds ? -1 : kinds.All.ToList().FindIndex(kind => kind.Name == name);
		return nth < 0 ? null : Kinds[nth % Kinds.Length];
	}

	/// <summary>The colour of a width's kind, a little darker with each width of it; null for a number that is no width, or with no kinds.</summary>
	private CColor? KindOfWidthColour(int number)
	{
		if (number is < CRiverFacts.First or > CRiverFacts.LastRiver || _facts.Map.RiverKinds is not { All.Count: > 0 } kinds)
		{
			return null;
		}
		int width = CRiverFacts.WidthOf((byte)number);
		string name = kinds.OfWidth(width)!.Name;
		int narrower = Enumerable.Range(CRiverFacts.First, width - CRiverFacts.First).Count(one => kinds.OfWidth(one)!.Name == name);
		CColor of = KindColour(name)!.Value;
		float shade = 1f - 0.06f * narrower;
		return new CColor(of.R * shade, of.G * shade, of.B * shade);
	}

	/// <summary>The colour of a border on the view of the rivers: a plain crossing's by its kind of river, where the mod declares kinds.</summary>
	public CColor? BorderColour(CRiverBorder border) => border.Kind == ERiverBorder.River && KindColour(border.River) is { } kind ? kind : BorderColour(border.Kind);

	/// <summary>The colour a border is drawn in on the view of the rivers; null for one that is none.</summary>
	public static CColor? BorderColour(ERiverBorder border) => border switch
	{
		ERiverBorder.River => Rgb(235, 245, 255),
		ERiverBorder.OneWay => Rgb(255, 150, 20),
		// Not red, which the map draws the countries' borders in.
		ERiverBorder.Elsewhere => Rgb(255, 60, 230),
		ERiverBorder.Uncounted => Rgb(255, 235, 60),
		_ => null,
	};

	/// <summary>The last palette number a land province has in the view of the provinces; the sea has those after it.</summary>
	private const int LandSlots = 190, SeaSlots = 60;

	private readonly Dictionary<int, byte> _slots = new();

	/// <summary>The palette number a province is shown by in the view of the provinces: none beside it has it. 0 for no province.</summary>
	public byte Slot(int id)
	{
		if (id <= 0 || id >= _facts.Count)
		{
			return 0;
		}
		if (_slots.TryGetValue(id, out byte slot))
		{
			return slot;
		}
		HashSet<byte> beside = _facts.Neighbours(id).Select(next => _slots.GetValueOrDefault(next)).ToHashSet();
		(int first, int count) = _facts.IsSea(id) ? (LandSlots + 1, SeaSlots) : (1, LandSlots);
		// Numbers far apart are colours far apart: a step of no common part with the count goes through them all.
		int at = id * 37 % count;
		while (beside.Contains((byte)(first + at)) && beside.Count < count)
		{
			at = (at + 37) % count;
		}
		return _slots[id] = (byte)(first + at);
	}

	private static CColor? SlotColour(int slot)
	{
		if (slot is <= 0 or > LandSlots + SeaSlots)
		{
			return null;
		}
		if (slot > LandSlots)
		{
			int of = slot - LandSlots;
			return Rgb(30 + of * 7 % 50, 70 + of * 13 % 70, 150 + of * 11 % 90);
		}
		// Round the colours from red over green to violet, the blues left to the sea, in three depths.
		float hue = slot * 0.618034f % 1f * 0.82f, depth = 0.95f - slot % 3 * 0.18f, pale = 0.55f - slot % 2 * 0.2f;
		float around = (hue < 0.5f ? hue : hue + 0.18f) * 6f;
		float Part(float shift) => depth * (pale + (1 - pale) * Math.Clamp(Math.Abs((around + shift) % 6f - 3f) - 1f, 0f, 1f));
		return new CColor(Part(0f), Part(4f), Part(2f));
	}

	/// <summary>A view's legend: a colour and what it stands for.</summary>
	public IReadOnlyList<(CColor Colour, string Text)> Legend(EInspectorView view)
	{
		switch (view)
		{
			case EInspectorView.Findings:
				return new[] { (Found, "to look at"), (Old, "the base game's too, or silenced") };
			case EInspectorView.TerrainsDiffer:
				return new[] { (Alike, "the same"), (Apart, "different"), (FarApart, "different, and the weather with it") };
			case EInspectorView.PaintedTerrain:
				return Terrains(_facts.Terrain);
			case EInspectorView.HistoryTerrain:
				return Terrains(_facts.HistoryTerrain);
			case EInspectorView.TerrainPixels:
				return PaintedTerrains();
			case EInspectorView.Temperature or EInspectorView.Climate or EInspectorView.ClimatePixels:
				return Heat.Select(stop => (stop.Colour, stop.At.ToString("0", CultureInfo.InvariantCulture) + "°"))
					.Concat(_facts.HasClimates && view != EInspectorView.Temperature ? new[] { (NoClimate, "none of the mod's climates") } : Array.Empty<(CColor, string)>()).ToList();
			case EInspectorView.OffNeighbours:
				return new[] { (Colder, $"colder, strongest at {FarOff:0}°"), (Warmer, $"warmer, strongest at {FarOff:0}°") };
			case EInspectorView.Rivers:
				return (_facts.Map.RiverKinds is { All.Count: > 0 } kinds
					? kinds.All.Select(kind => (KindColour(kind.Name)!.Value, kind.Name + ": the river, and a border it makes a crossing")).Prepend((Spring, "source")).Append((Joins, "junction"))
					: new[] { (Spring, "source"), (Wide(0), "narrow"), (Wide(9), "wide"), (Joins, "junction"), (BorderColour(ERiverBorder.River)!.Value, "border that is a river crossing") }).Concat(new[]
				{
					(BorderColour(ERiverBorder.OneWay)!.Value, "one way only"), (BorderColour(ERiverBorder.Elsewhere)!.Value, "a crossing, but no river on it"),
					(BorderColour(ERiverBorder.Uncounted)!.Value, "a river on it, but no crossing"),
				}).ToList();
			case EInspectorView.Continents:
				return _facts.Map.ContinentNames.Select((name, index) => (Several[index % Several.Length], name)).ToList();
			default:
				return Array.Empty<(CColor, string)>();
		}
	}

	/// <summary>The terrains terrain.bmp has a pixel of, the most painted first.</summary>
	private List<(CColor, string)> PaintedTerrains()
	{
		if (_facts.TerrainBitmap is not { } bitmap || _facts.Definition.CategoryOfIndex is not { } of)
		{
			return new List<(CColor, string)>();
		}
		var painted = new long[256];
		for (int row = 0; row < bitmap.Height; row++)
		{
			foreach (byte index in bitmap.StoredRow(row)[..bitmap.Width])
			{
				painted[index]++;
			}
		}
		return Enumerable.Range(0, painted.Length).Where(index => painted[index] > 0 && of[index] >= 0).GroupBy(index => of[index])
			.OrderByDescending(group => group.Sum(index => painted[index])).Select(group => _facts.Definition.Categories[group.Key])
			.Select(terrain => (terrain.Color, terrain.Name)).ToList();
	}

	/// <summary>The terrains some land province has, the commonest first, each with how many.</summary>
	private List<(CColor, string)> Terrains(Func<int, CTerrain?> of) => Enumerable.Range(1, Math.Max(0, _facts.Count - 1)).Where(_facts.IsLand).Select(of)
		.Where(terrain => terrain is not null).GroupBy(terrain => terrain!).OrderByDescending(group => group.Count()).ThenBy(group => group.Key.Name, StringComparer.Ordinal)
		.Select(group => (group.Key.Color, $"{group.Key.Name} {group.Count()}")).ToList();

	/// <summary>The colour of a temperature, mixed between the two it lies between.</summary>
	public static CColor Heated(double degrees)
	{
		for (int i = 1; i < Heat.Length; i++)
		{
			if (degrees < Heat[i].At)
			{
				float part = (float)Math.Clamp((degrees - Heat[i - 1].At) / (Heat[i].At - Heat[i - 1].At), 0, 1);
				CColor a = Heat[i - 1].Colour, b = Heat[i].Colour;
				return new CColor(a.R + (b.R - a.R) * part, a.G + (b.G - a.G) * part, a.B + (b.B - a.B) * part);
			}
		}
		return Heat[^1].Colour;
	}

	private static CColor Rgb(int r, int g, int b) => new(r / 255f, g / 255f, b / 255f);
}
