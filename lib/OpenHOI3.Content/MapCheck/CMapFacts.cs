using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Weather;

namespace OpenHOI3.Content.MapCheck;

/// <summary>
/// Everything the map files say of the provinces, put side by side: the map as the game loads it, each province's history
/// file, the terrain painted about its name, its pieces, and the base of its temperature by its paint and by its history
/// (<c>docs/mapinspector.md</c>, section 3). Reads the files alone, and no game. What the map editor changes - the two
/// painted pictures, the points and what a palette number means - is held here apart from the loaded map, which stays as it
/// was read: everything told of a province goes by these.
/// </summary>
public sealed class CMapFacts
{
	private const string HistoryFolder = "history/provinces";

	private readonly Dictionary<int, CProvinceFile> _files;
	private readonly Dictionary<int, (string Name, int Line)> _names;
	private readonly Dictionary<string, CTerrain> _terrains;
	private readonly List<IReadOnlyList<CMapPiece>> _pieces;
	private readonly List<double> _base;
	private readonly List<CTerrain?> _terrain;
	private readonly List<byte> _climate;
	private readonly List<CWeatherRegion?> _regionOf;
	private readonly IReadOnlyList<CWeatherRegion?> _regionRead;
	private readonly List<CMapPosition> _unit;
	private readonly List<CMapPosition> _text;
	private readonly List<CMapPoint> _city;
	private readonly List<CBuildingPosition[]> _buildings;
	private readonly ushort[] _raster;
	private readonly List<CProvinceShape> _shapes;
	private readonly List<int[]> _neighbours;
	private readonly List<bool> _sea;
	private readonly int[] _counts;
	private readonly bool[] _waterNumbers;
	private readonly List<CExplicitAdjacency> _ways;
	private Dictionary<(int, int), CExplicitAdjacency> _rowOf = new();

	private CMapFacts(CDirectorySettings directories, CMap map, List<string> problems, Dictionary<int, CProvinceFile> files,
		List<string> leftOut, Dictionary<int, (string, int)> names, IReadOnlyList<CClimateSeason?> climates, IReadOnlyList<CWeatherRegion?> regionOf)
	{
		Directories = directories;
		Map = map;
		Problems = problems;
		LeftOut = leftOut;
		_files = files;
		_names = names;
		_terrains = map.Terrains.GroupBy(terrain => terrain.Name, StringComparer.OrdinalIgnoreCase)
			.ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
		_pieces = FindPieces(map).ToList();
		_raster = map.Raster.ToArray();
		_shapes = map.Shapes.ToList();
		_neighbours = map.Neighbours.ToList();
		_sea = Enumerable.Range(0, map.ProvinceCount).Select(map.IsSea).ToList();
		_terrain = map.Terrain.ToList();
		_climate = map.ClimateIndex.ToList();
		Climates = climates;
		_regionRead = regionOf;
		_regionOf = Enumerable.Range(0, map.ProvinceCount).Select(regionOf.ElementAtOrDefault).ToList();
		WeatherRegions = regionOf.OfType<CWeatherRegion>().Distinct(ReferenceEqualityComparer.Instance).Cast<CWeatherRegion>().OrderBy(region => region.Line).ToList();
		_unit = map.Positions.ToList();
		_text = map.TextPositions.ToList();
		_city = map.CityPositions.ToList();
		_buildings = map.BuildingPositions.Select(of => of.ToArray()).ToList();
		CTerrainReader.Definition read = map.TerrainDefinition;
		Definition = read.Categories is null ? new CTerrainReader.Definition(Array.Empty<CTerrain>(), Enumerable.Repeat(-1, 256).ToArray())
			: read with { CategoryOfIndex = read.CategoryOfIndex.ToArray(), PriorityOfIndex = read.PriorityOfIndex?.ToArray() };
		_counts = new int[Math.Max(Definition.Categories.Length, 1)];
		_base = Enumerable.Repeat(0.0, map.ProvinceCount).ToList();
		for (int id = 1; id < _base.Count; id++)
		{
			_base[id] = BaseWith(id, _terrain[id]);
		}
		TerrainBitmap = map.TerrainFile is { } painted ? CBitmapFile.Read(painted) : null;
		string climate = map.SourceFiles.FirstOrDefault(file => file.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase)
			&& Path.GetFileName(file).StartsWith("climate", StringComparison.OrdinalIgnoreCase)) ?? "";
		ClimateBitmap = File.Exists(climate) && CBitmapFile.Read(climate) is { BitsPerPixel: 8 } picture && picture.Width == map.Width
			&& picture.Height == map.Height ? picture : null;
		RiverBitmap = map.RiversFile is { } rivers ? CBitmapFile.Read(rivers) : null;
		_waterNumbers = WaterNumbers();
		_ways = map.ExplicitAdjacencies.ToList();
		FindRows();
		FindOffCoast();
		Rivers = new CRiverFacts(this);
	}

	private readonly Dictionary<int, (int Count, int First)> _offCoast = new();

	/// <summary>How many pixels of a province are painted as water where it is land, or the other way round, and the first of them.</summary>
	public (int Count, int First) OffCoast(int id) => _offCoast.GetValueOrDefault(id);

	private bool[] WaterNumbers() => Definition.CategoryOfIndex.Select(category => category >= 0 && Definition.Categories[category].IsWater).ToArray();

	/// <summary>The whole map gone through once for the coast, which is quicker than province by province.</summary>
	private void FindOffCoast()
	{
		if (TerrainBitmap is not { } terrain)
		{
			return;
		}
		bool[] water = WaterNumbers();
		for (int y = 0; y < Map.Height; y++)
		{
			ReadOnlySpan<byte> row = terrain.StoredRow(Map.Height - 1 - y);
			for (int x = 0; x < Map.Width; x++)
			{
				int at = y * Map.Width + x, id = _raster[at];
				if (id > 0 && water[row[x]] != IsSea(id))
				{
					_offCoast[id] = _offCoast.TryGetValue(id, out (int Count, int First) off) ? (off.Count + 1, off.First) : (1, at);
				}
			}
		}
	}

	public CDirectorySettings Directories { get; }

	public CMap Map { get; }

	/// <summary>What terrain.txt says of each palette number, the editor's changes with it: arrays of this map's own.</summary>
	public CTerrainReader.Definition Definition { get; }

	/// <summary>The terrain of a province by its paint, which the weather goes by.</summary>
	public CTerrain? Terrain(int id) => _terrain[id];

	/// <summary>The palette number of climate.bmp where a province's units stand.</summary>
	public byte Climate(int id) => id < _climate.Count ? _climate[id] : (byte)0;

	/// <summary>
	/// The climates of an enhanced mod's <c>map/openhoi_climates.txt</c> by palette number of climate.bmp, 256 places, null for a
	/// number none is painted with; empty where the mod gives no such file, the number then being the temperature itself.
	/// </summary>
	public IReadOnlyList<CClimateSeason?> Climates { get; }

	public bool HasClimates => Climates.Count > 0;

	/// <summary>The regions of <c>map/openhoi_weather_regions.txt</c> that hold a province, in their file's order.</summary>
	public IReadOnlyList<CWeatherRegion> WeatherRegions { get; }

	/// <summary>The weather region that holds a province, or null: one split off here is in the region of the one it was split off.</summary>
	public CWeatherRegion? WeatherRegion(int id) => id < _regionOf.Count ? _regionOf[id] : null;

	/// <summary>The climate a province's weather goes by, its weather region's figures in it; null where it is painted with none of the mod's.</summary>
	public CClimateSeason? ClimateOf(int id) => !HasClimates || Climates[Climate(id)] is not { } climate ? null : WeatherRegion(id)?.Over(climate) ?? climate;

	/// <summary>What a palette number of climate.bmp gives, in degrees: the middle of its climate's year, or by the original's rule where it names none.</summary>
	public double ClimateDegrees(int index) => HasClimates && Climates[index] is { } climate ? MiddleOfYear(climate)
		: CProvinceWeather.MapBase(index, null).Raw / (double)CFixedPoint.Scale;

	/// <summary>The mean of a climate's days and nights over the twelve months.</summary>
	private static double MiddleOfYear(CClimateSeason climate)
	{
		CClimateFigure day = climate.DayFigure, night = climate.NightFigure;
		return Enumerable.Range(0, 12).Sum(month => day.InMonth(month) + night.InMonth(month)) / (24.0 * CFixedPoint.Scale);
	}

	/// <summary>A province put into the weather region of another, or - for null - into the one its files say again.</summary>
	internal void Follow(int id, int? from) => _regionOf[id] = from is { } other ? _regionOf[other] : _regionRead.ElementAtOrDefault(id);

	/// <summary>One more than the last province's number, those the editor made among them.</summary>
	public int Count => _shapes.Count;

	/// <summary>The province each pixel is, <c>[y * width + x]</c> with y counting north, as the editor has it.</summary>
	public ReadOnlySpan<ushort> Raster => _raster;

	/// <summary>The province at a place, the map running on from its east into its west; 0 off its north and its south.</summary>
	public int ProvinceAt(int x, int y) => y < 0 || y >= Map.Height ? 0 : _raster[y * Map.Width + ((x % Map.Width) + Map.Width) % Map.Width];

	public CProvinceShape Shape(int id) => _shapes[id];

	public bool IsSea(int id) => id < _sea.Count && _sea[id];

	/// <summary>The provinces beside one, by a pixel or by a way across.</summary>
	public IReadOnlyList<int> Neighbours(int id) => _neighbours[id];

	/// <summary>Where a province's units stand.</summary>
	public CMapPosition Unit(int id) => _unit[id];

	/// <summary>Where a province's name is written, which its painted terrain is counted about.</summary>
	public CMapPosition Text(int id) => _text[id];

	public CMapPoint City(int id) => _city[id];

	/// <summary>The points of a province's buildings, in the file's order.</summary>
	public IReadOnlyList<CBuildingPosition> Buildings(int id) => _buildings[id];

	// ------------------------------------------------------------------------------------------------- the ways between them

	/// <summary>Whether terrain.bmp paints a place, <c>y * width + x</c>, as water: a river ends there.</summary>
	public bool IsWaterAt(int at) => TerrainBitmap is { } terrain && _waterNumbers[terrain.StoredRow(Map.Height - 1 - at / Map.Width)[at % Map.Width]];

	/// <summary>The rows of adjacencies.csv, the editor's changes with them.</summary>
	public IReadOnlyList<CExplicitAdjacency> Ways => _ways;

	/// <summary>What the rivers come to, and which borders are a crossing.</summary>
	public CRiverFacts Rivers { get; }

	private void FindRows()
	{
		_rowOf = new Dictionary<(int, int), CExplicitAdjacency>();
		foreach (CExplicitAdjacency way in _ways)
		{
			// Of several rows for two provinces the last is the one that stays.
			_rowOf[Two(way.From, way.To)] = way;
		}
	}

	private static (int, int) Two(int a, int b) => (Math.Min(a, b), Math.Max(a, b));

	/// <summary>The row of adjacencies.csv that counts for two provinces, or null.</summary>
	public CExplicitAdjacency? WayRow(int a, int b) => _rowOf.TryGetValue(Two(a, b), out CExplicitAdjacency row) ? row : null;

	/// <summary>The rows for two provinces put in the place of those there are: their neighbours are <see cref="Reshape"/>'s to find.</summary>
	internal void SetWays(int a, int b, IEnumerable<CExplicitAdjacency> rows)
	{
		_ways.RemoveAll(way => Two(way.From, way.To) == Two(a, b));
		_ways.AddRange(rows);
		FindRows();
	}

	/// <summary>
	/// What the way from one province to another is, as <see cref="CMapGraph"/> makes it: what a row says, and where that leaves it plain a
	/// river if the walk between their points meets one.
	/// </summary>
	public CProvinceWay Way(int from, int to)
	{
		CExplicitAdjacency? row = WayRow(from, to);
		EProvinceEdgeKind kind = row is { } written ? CMapGraph.KindOf(written.Kind) : EProvinceEdgeKind.Plain;
		(int X, int Y)? met = null;
		if (kind == EProvinceEdgeKind.Plain && RiverBitmap is { } rivers)
		{
			met = CMapGraph.RiverMet(WalkPoint(from, to), WalkPoint(to, from), Map.Width, rivers);
			kind = met is null ? kind : EProvinceEdgeKind.River;
		}
		if (Map.RiverKinds is { } kinds && kind is EProvinceEdgeKind.Plain or EProvinceEdgeKind.River && !IsSea(from) && !IsSea(to)
			&& (kinds.All.Count > 0 || row?.Kind == CRiverKinds.Land))
		{
			int widest = RiverBitmap is { } painted ? CMapGraph.WidestBetween(_unit[from], _unit[to], Map.Width, painted) : 0;
			(bool isRiver, CRiverKind? of) = kinds.Judge(row?.Kind, widest);
			bool byMap = isRiver && widest > 0 && (row is null || kinds.Find(row.Value.Kind) is null && row.Value.Kind != CRiverKinds.River);
			met = byMap ? met ?? CMapGraph.RiverMet(_unit[to], _unit[from], Map.Width, RiverBitmap!) : null;
			return new CProvinceWay(isRiver ? EProvinceEdgeKind.River : EProvinceEdgeKind.Plain, row?.Through ?? 0, row?.Kind, met) { River = of };
		}
		return new CProvinceWay(kind, row?.Through ?? 0, row?.Kind, met);
	}

	/// <summary>Where the walk of a way begins or ends in a province: where its units stand, and for land on the way to the sea its port.</summary>
	public CMapPosition WalkPoint(int id, int other)
	{
		if (IsSea(id) || !IsSea(other))
		{
			return _unit[id];
		}
		CBuildingPosition? port = _buildings[id].Where(one => one.Building == "naval_base").Cast<CBuildingPosition?>().LastOrDefault();
		return port is { } at ? new CMapPosition((int)at.X, (int)at.Y) : id < Map.NavalBasePositions.Count ? Map.NavalBasePositions[id] : _unit[id];
	}

	/// <summary>The terrain, the climate and the temperature of some provinces worked out again, what they come from having changed.</summary>
	internal void Refresh(IEnumerable<int> provinces)
	{
		bool[] water = WaterNumbers();
		foreach (int id in provinces)
		{
			if (TerrainBitmap is { } terrain)
			{
				List<int> off = Pixels(id).Where(at => water[terrain.StoredRow(Map.Height - 1 - at / Map.Width)[at % Map.Width]] != IsSea(id)).ToList();
				_offCoast[id] = off.Count > 0 ? (off.Count, off[0]) : default;
				_terrain[id] = CTerrainReader.TerrainOf(terrain, _raster, Definition, _unit[id], _text[id], id, IsSea(id), _counts);
			}
			if (ClimateBitmap is { } climate && id < _climate.Count)
			{
				CMapPosition at = _unit[id];
				_climate[id] = at.X >= 0 && at.Y >= 0 && at.X < climate.Width && at.Y < climate.Height
					? climate.StoredRow(climate.Height - 1 - at.Y)[at.X] : _climate[id];
			}
			_base[id] = BaseWith(id, _terrain[id]);
		}
	}

	/// <summary>A point put somewhere, as positions.txt would then have it read: <see cref="Refresh"/> is the caller's to ask for.</summary>
	/// <param name="nth">Which of the province's buildings, for a building; nought otherwise.</param>
	internal void Move(int id, EMapPoint kind, int nth, double x, double y)
	{
		switch (kind)
		{
			case EMapPoint.Units:
				_unit[id] = new CMapPosition((int)x, (int)y);
				break;
			case EMapPoint.Name:
				_text[id] = new CMapPosition((int)x, (int)y);
				if (IsSea(id))
				{
					_unit[id] = _text[id];
				}
				break;
			case EMapPoint.City:
				_city[id] = new CMapPoint((float)x, (float)y);
				break;
			default:
				_buildings[id][nth] = _buildings[id][nth] with { X = (float)x, Y = (float)y };
				break;
		}
	}

	/// <summary>
	/// A pixel given to another province, how many each has counted at once; their boxes, neighbours and pieces wait for
	/// <see cref="Reshape"/>.
	/// </summary>
	internal void Give(int at, int id)
	{
		int was = _raster[at];
		_raster[at] = (ushort)id;
		_shapes[was] = _shapes[was] with { PixelCount = _shapes[was].PixelCount - 1 };
		(int x, int y) = (at % Map.Width, at / Map.Width);
		CProvinceShape shape = _shapes[id];
		// The box grows with its pixels, and is taken in again by Reshape alone.
		_shapes[id] = shape.PixelCount == 0 ? new CProvinceShape(x, y, x, y, 1) : new CProvinceShape(Math.Min(shape.MinX, x), Math.Min(shape.MinY, y),
			Math.Max(shape.MaxX, x), Math.Max(shape.MaxY, y), shape.PixelCount + 1);
	}

	/// <summary>The boxes, neighbours and pieces of some provinces worked out again from the pixels, and the neighbours of those beside them.</summary>
	/// <returns>Every province whose neighbours changed, those asked for among them.</returns>
	internal HashSet<int> Reshape(IEnumerable<int> provinces)
	{
		var all = new HashSet<int>(provinces.Where(id => id > 0));
		var about = new HashSet<int>(all);
		foreach (int id in all)
		{
			about.UnionWith(_neighbours[id]);
			_shapes[id] = Measure(id, out List<CMapPiece> pieces);
			_pieces[id] = pieces;
		}
		foreach (int id in all)
		{
			about.UnionWith(Touching(id));
		}
		foreach (int id in about)
		{
			IEnumerable<int> ways = _ways.Where(way => way.From == id || way.To == id).Select(way => way.From == id ? way.To : way.From);
			_neighbours[id] = Touching(id).Concat(ways).Distinct().Order().ToArray();
		}
		return about;
	}

	private CProvinceShape Measure(int id, out List<CMapPiece> pieces)
	{
		CProvinceShape box = _shapes[id];
		int width = Map.Width, left = int.MaxValue, low = int.MaxValue, right = int.MinValue, high = int.MinValue, pixels = 0;
		pieces = new List<CMapPiece>();
		if (box.PixelCount == 0)
		{
			return default;
		}
		var seen = new HashSet<int>();
		var waiting = new Stack<int>();
		for (int y = Math.Max(0, box.MinY); y <= Math.Min(Map.Height - 1, box.MaxY); y++)
		{
			for (int x = Math.Max(0, box.MinX); x <= Math.Min(width - 1, box.MaxX); x++)
			{
				int at = y * width + x;
				if (_raster[at] != id)
				{
					continue;
				}
				(left, low, right, high, pixels) = (Math.Min(left, x), Math.Min(low, y), Math.Max(right, x), Math.Max(high, y), pixels + 1);
				if (!seen.Add(at))
				{
					continue;
				}
				int before = seen.Count - 1;
				waiting.Push(at);
				while (waiting.Count > 0)
				{
					foreach (int next in Beside(waiting.Pop()))
					{
						if (_raster[next] == id && seen.Add(next))
						{
							waiting.Push(next);
						}
					}
				}
				pieces.Add(new CMapPiece(seen.Count - before, x, y));
			}
		}
		pieces = pieces.OrderByDescending(piece => piece.Pixels).ToList();
		return new CProvinceShape(left, low, right, high, pixels);
	}

	/// <summary>The four places beside one, the map's east beside its west.</summary>
	private IEnumerable<int> Beside(int at)
	{
		int x = at % Map.Width;
		yield return x == Map.Width - 1 ? at - x : at + 1;
		yield return x == 0 ? at + Map.Width - 1 : at - 1;
		if (at + Map.Width < _raster.Length)
		{
			yield return at + Map.Width;
		}
		if (at >= Map.Width)
		{
			yield return at - Map.Width;
		}
	}

	/// <summary>The provinces with a pixel beside one of this one's.</summary>
	public IReadOnlyCollection<int> Touching(int id)
	{
		var found = new HashSet<int>();
		foreach (int at in Pixels(id))
		{
			foreach (int next in Beside(at))
			{
				if (_raster[next] != id && _raster[next] != 0)
				{
					found.Add(_raster[next]);
				}
			}
		}
		return found;
	}

	/// <summary>A province's pixels, as <c>y * width + x</c>, from the south.</summary>
	public List<int> Pixels(int id)
	{
		CProvinceShape box = _shapes[id];
		var pixels = new List<int>(box.PixelCount);
		for (int y = box.MinY; box.PixelCount > 0 && y <= box.MaxY; y++)
		{
			for (int x = box.MinX; x <= box.MaxX; x++)
			{
				if (_raster[y * Map.Width + x] == id)
				{
					pixels.Add(y * Map.Width + x);
				}
			}
		}
		return pixels;
	}

	/// <summary>A province that is in no file yet, its number one past the last.</summary>
	internal int Add(bool sea)
	{
		_shapes.Add(default);
		_sea.Add(sea);
		_neighbours.Add(Array.Empty<int>());
		_pieces.Add(Array.Empty<CMapPiece>());
		_terrain.Add(null);
		_base.Add(0);
		_climate.Add(0);
		_regionOf.Add(null);
		_unit.Add(default);
		_text.Add(default);
		_city.Add(default);
		_buildings.Add(Array.Empty<CBuildingPosition>());
		return _shapes.Count - 1;
	}

	/// <summary>What a province made here is called and what its history will say, or - for null - what its files say again.</summary>
	internal void Call(int id, string? name, CProvinceFile? history, CBuildingPosition[] buildings)
	{
		if (!_read.ContainsKey(id))
		{
			_read[id] = (_names.GetValueOrDefault(id, ("", 0)), _files.GetValueOrDefault(id), _buildings[id]);
		}
		((string, int) names, CProvinceFile? file, CBuildingPosition[] had) = _read[id];
		_names[id] = name is null ? names : (name, names.Item2);
		_buildings[id] = name is null ? had : buildings;
		CProvinceFile? now = name is null ? file : history;
		if (now is null)
		{
			_files.Remove(id);
		}
		else
		{
			_files[id] = now;
		}
	}

	private readonly Dictionary<int, ((string, int) Names, CProvinceFile? File, CBuildingPosition[] Buildings)> _read = new();

	/// <summary>The province nobody made yet taken out again: the last one's alone.</summary>
	internal void RemoveLast()
	{
		int last = _shapes.Count - 1;
		_shapes.RemoveAt(last);
		_sea.RemoveAt(last);
		_neighbours.RemoveAt(last);
		_pieces.RemoveAt(last);
		_terrain.RemoveAt(last);
		_base.RemoveAt(last);
		_climate.RemoveAt(last);
		_regionOf.RemoveAt(last);
		_unit.RemoveAt(last);
		_text.RemoveAt(last);
		_city.RemoveAt(last);
		_buildings.RemoveAt(last);
		_names.Remove(last);
		_files.Remove(last);
		_read.Remove(last);
	}

	/// <summary>What the map's loader said of the files.</summary>
	public IReadOnlyList<string> Problems { get; }

	/// <summary>The history files the game leaves out for a letter of their name, whole paths.</summary>
	public IReadOnlyList<string> LeftOut { get; }

	/// <summary>terrain.bmp, or null where there is none of the map's size.</summary>
	public CBitmapFile? TerrainBitmap { get; }

	/// <summary>climate.bmp, or null where there is none of the map's size.</summary>
	public CBitmapFile? ClimateBitmap { get; }

	/// <summary>rivers.bmp, or null where there is none of the map's size.</summary>
	public CBitmapFile? RiverBitmap { get; }

	/// <summary>The map and its history files read, the mods of <paramref name="directories"/> laid over the install.</summary>
	public static CMapFacts Read(CDirectorySettings directories)
	{
		var problems = new List<string>();
		CMap map = CMap.Load(directories, problems.Add);
		(Dictionary<int, CProvinceFile> files, List<string> leftOut) = ReadHistory(directories, map.ProvinceCount);
		string definition = map.SourceFiles.Count > 1 ? map.SourceFiles[1] : "";
		// As the game reads them: an enhanced game's alone.
		IReadOnlyList<CClimateSeason?> climates = Rules.CRulesReader.IsEnhanced(directories) ? CClimateSeasonReader.Read(directories, problems.Add) : Array.Empty<CClimateSeason?>();
		return new CMapFacts(directories, map, problems, files, leftOut, ReadNames(definition), climates,
			CWeatherRegionReader.ByProvince(directories, climates, map.ClimateIndex.Select(index => (int)index).ToList(), problems.Add));
	}

	/// <summary>A place as a mapmaker knows it: its file below the mod's folder or the game's, <c>map/terrain.txt, line 2171</c>.</summary>
	public string Say(CFilePlace place)
	{
		string full = Path.GetFullPath(place.Path);
		string? layer = Directories.Layers.Select(Path.GetFullPath).Where(folder => full.StartsWith(folder.TrimEnd(Path.DirectorySeparatorChar)
			+ Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)).MaxBy(folder => folder.Length);
		return place.Short(layer is null ? null : Path.GetRelativePath(layer, full).Replace('\\', '/'));
	}

	/// <summary>Whether an id is a province with a place on the map.</summary>
	public bool OnMap(int id) => id > 0 && id < Count && !_shapes[id].IsEmpty;

	public bool IsLand(int id) => OnMap(id) && !IsSea(id);

	/// <summary>The province's history file, or null where the game reads none.</summary>
	public CProvinceFile? HistoryFile(int id) => _files.GetValueOrDefault(id);

	/// <summary>A province's history file as it lies on disk, whatever the editor made of the province since.</summary>
	internal CProvinceFile? ReadHistoryFile(int id) => _read.TryGetValue(id, out ((string, int) Names, CProvinceFile? File, CBuildingPosition[] Buildings) read) ? read.File : HistoryFile(id);

	/// <summary>The name definition.csv gives it, and the row's line.</summary>
	public (string Name, int Line) Defined(int id) => _names.GetValueOrDefault(id, ("", 0));

	/// <summary>What to call it: its history file's title, which a mapmaker looks for it by, else the name of its row.</summary>
	public string Name(int id)
	{
		if (HistoryFile(id) is { } file)
		{
			string title = file.Title;
			int dash = title.IndexOf('-');
			string after = dash >= 0 ? title[(dash + 1)..].Trim() : "";
			if (after.Length > 0)
			{
				return after;
			}
		}
		string defined = Defined(id).Name;
		return defined.Length > 0 ? defined : $"province {id}";
	}

	/// <summary>The terrain its history file names, or null where it names none or one terrain.txt has not.</summary>
	public CTerrain? HistoryTerrain(int id) =>
		HistoryFile(id)?.Terrain is { } name && _terrains.TryGetValue(name, out CTerrain? terrain) ? terrain : null;

	/// <summary>Whether its history file names a terrain of another kind than its paint.</summary>
	public bool TerrainsDiffer(int id) => HistoryTerrain(id) is { } said && !ReferenceEquals(said, _terrain[id]);

	/// <summary>
	/// The base of its temperature in degrees, as the weather works it out: by its paint - or, where the mod's climates name it, the
	/// middle of its climate's year, in which the terrain has no part.
	/// </summary>
	public double Base(int id) => _base[id];

	/// <summary>What the base would be with its history file's terrain; its own where that names none.</summary>
	public double BaseByHistory(int id) => HistoryTerrain(id) is { } terrain ? BaseWith(id, terrain) : Base(id);

	/// <summary>The middle of its land neighbours' bases, or null with no land beside it.</summary>
	public double? NeighbourBase(int id)
	{
		double[] about = _neighbours[id].Where(IsLand).Select(Base).OrderBy(value => value).ToArray();
		return about.Length == 0 ? null : about[about.Length / 2];
	}

	/// <summary>How many degrees it is off its land neighbours' middle, or null with none.</summary>
	public double? OffNeighbours(int id) => NeighbourBase(id) is { } about ? Base(id) - about : null;

	/// <summary>The pieces it lies in, the largest first.</summary>
	public IReadOnlyList<CMapPiece> Pieces(int id) => _pieces[id];

	/// <summary>What is painted in the square its terrain is counted in, the most first: empty for the sea, which is taken at one point.</summary>
	public IReadOnlyList<CPaintShare> Painted(int id)
	{
		if (!IsLand(id) || TerrainBitmap is not { } terrain)
		{
			return Array.Empty<CPaintShare>();
		}
		CTerrainReader.Definition definition = Definition;
		var counts = new int[definition.Categories.Length];
		CTerrainReader.CountAround(terrain, _raster, definition, _text[id], id, counts);
		var byIndex = new int[256];
		CMapPosition text = _text[id];
		const int half = CTerrainReader.Window / 2;
		for (int x = text.X - half; x < text.X + half; x++)
		{
			for (int y = text.Y - half; y < text.Y + half; y++)
			{
				if (x >= 0 && y >= 0 && x < Map.Width && y < Map.Height && ProvinceAt(x, y) == id)
				{
					byIndex[terrain.StoredRow(Map.Height - 1 - y)[x]]++;
				}
			}
		}
		var shares = new List<CPaintShare>();
		for (int category = 0; category < counts.Length; category++)
		{
			if (counts[category] > 0)
			{
				int index = Enumerable.Range(0, 256).Where(i => definition.CategoryOfIndex[i] == category).MaxBy(i => byIndex[i]);
				shares.Add(new CPaintShare(definition.Categories[category], counts[category], (byte)index));
			}
		}
		// Of two painted as often the one declared first is the terrain: the order kept.
		return shares.OrderByDescending(share => share.Pixels).ToList();
	}

	/// <summary>The first pixel of provinces.bmp of a colour, y counting north, or null: looked for among the pixels of no province.</summary>
	public (int X, int Y)? FirstPixel(byte red, byte green, byte blue)
	{
		_provinces ??= CBitmapFile.Read(Map.SourceFiles[2]);
		for (int y = 0; y < Map.Height; y++)
		{
			ReadOnlySpan<byte> row = _provinces.StoredRow(Map.Height - 1 - y);
			for (int x = 0; x < Map.Width; x++)
			{
				if (row[x * 3] == blue && row[x * 3 + 1] == green && row[x * 3 + 2] == red)
				{
					return (x, y);
				}
			}
		}
		return null;
	}

	private CBitmapFile? _provinces;

	private double BaseWith(int id, CTerrain? terrain) => ClimateOf(id) is { } climate ? MiddleOfYear(climate) :
		CProvinceWeather.MapBase(Climate(id), terrain).Raw / (double)CFixedPoint.Scale;

	/// <summary>Each province's history as the game finds it: every file whose name begins with its number, read in the game's order.</summary>
	private static (Dictionary<int, CProvinceFile>, List<string>) ReadHistory(CDirectorySettings directories, int count)
	{
		CDirectorySettings.LayeredFile[] listed = directories.ListFilesRecursive(HistoryFolder, "*.txt");
		var read = new (int Id, CProvinceFile File)?[listed.Length];
		System.Threading.Tasks.Parallel.For(0, listed.Length, i =>
		{
			if (LeadingId(Path.GetFileName(listed[i].RelativePath)) is { } id && id > 0 && id < count)
			{
				read[i] = (id, ReadFile(listed[i]));
			}
		});
		var files = new Dictionary<int, CProvinceFile>();
		foreach ((int id, CProvinceFile file) in read.Where(one => one is not null).Select(one => one!.Value))
		{
			// The game reads every one, a later one's word over an earlier's.
			files[id] = files.TryGetValue(id, out CProvinceFile? before)
				? file with
				{
					Terrain = file.Terrain ?? before.Terrain,
					Owner = file.Owner ?? before.Owner,
					Controller = file.Controller ?? before.Controller,
					Others = before.Others.Append(before.Relative).ToList(),
				}
				: file;
		}
		return (files, NamesLeftOut(directories));
	}

	private static CProvinceFile ReadFile(CDirectorySettings.LayeredFile file)
	{
		ClausewitzNode root;
		try
		{
			root = ClausewitzParser.ParseFile(file.AbsolutePath);
		}
		catch (IOException)
		{
			root = ClausewitzParser.Parse("");
		}
		(string? Value, int Line) Last(string key)
		{
			ClausewitzNode? node = root.Children.LastOrDefault(child => key.Equals(child.Key, StringComparison.OrdinalIgnoreCase) && !child.IsBlock);
			return (node?.Value, node?.Line ?? 0);
		}
		(string? terrain, int terrainLine) = Last("terrain");
		(string? owner, int ownerLine) = Last("owner");
		(string? controller, int controllerLine) = Last("controller");
		return new CProvinceFile(file.AbsolutePath, HistoryFolder + "/" + file.RelativePath.Replace('\\', '/'), terrain, terrainLine, owner, ownerLine,
			controller, controllerLine, Array.Empty<string>());
	}

	/// <summary>The number a history file's name begins with, as the game reads it, or null.</summary>
	internal static int? LeadingId(string name)
	{
		string digits = new(name.TrimStart().TakeWhile(char.IsAsciiDigit).Take(9).ToArray());
		return digits.Length > 0 ? int.Parse(digits, CultureInfo.InvariantCulture) : null;
	}

	/// <summary>The history files with a letter past plain ASCII in their name or their folder's, which the game does not list.</summary>
	private static List<string> NamesLeftOut(CDirectorySettings directories)
	{
		var left = new List<string>();
		int layer = 0;
		foreach (string folder in directories.LayerFolders(HistoryFolder))
		{
			if (directories.MayList(layer++, HistoryFolder) && Directory.Exists(folder))
			{
				left.AddRange(Directory.EnumerateFiles(folder, "*.txt", SearchOption.AllDirectories)
					.Where(file => Path.GetRelativePath(folder, file).Any(letter => letter > 0x7F)));
			}
		}
		return left;
	}

	private static Dictionary<int, (string, int)> ReadNames(string definition)
	{
		var names = new Dictionary<int, (string, int)>();
		if (!File.Exists(definition))
		{
			return names;
		}
		string[] lines = CodePage.GetString(File.ReadAllBytes(definition)).Split('\n');
		for (int i = 1; i < lines.Length; i++)
		{
			string[] columns = lines[i].TrimEnd('\r').Split(';');
			if (int.TryParse(columns[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int id))
			{
				names.TryAdd(id, (columns.Length > 4 ? columns[4].Trim() : "", i + 1));
			}
		}
		return names;
	}

	/// <summary>The game's text is Windows' western page.</summary>
	private static readonly Encoding CodePage = Windows1252();

	private static Encoding Windows1252()
	{
		Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
		return Encoding.GetEncoding(1252);
	}

	/// <summary>Every province's pieces, pixels that touch by a side being of one, the map's east running on into its west.</summary>
	private static IReadOnlyList<CMapPiece>[] FindPieces(CMap map)
	{
		ushort[] raster = map.Raster.ToArray();
		int width = map.Width;
		var seen = new bool[raster.Length];
		var pieces = new List<CMapPiece>?[map.ProvinceCount];
		var waiting = new Stack<int>();
		for (int start = 0; start < raster.Length; start++)
		{
			int id = raster[start];
			if (seen[start] || id == 0)
			{
				continue;
			}
			int pixels = 0;
			seen[start] = true;
			waiting.Push(start);
			while (waiting.Count > 0)
			{
				int at = waiting.Pop();
				pixels++;
				int x = at % width;
				Visit(x == width - 1 ? at - x : at + 1);
				Visit(x == 0 ? at + width - 1 : at - 1);
				Visit(at + width);
				Visit(at - width);
			}
			(pieces[id] ??= new List<CMapPiece>()).Add(new CMapPiece(pixels, start % width, start / width));

			void Visit(int next)
			{
				if (next >= 0 && next < raster.Length && !seen[next] && raster[next] == id)
				{
					seen[next] = true;
					waiting.Push(next);
				}
			}
		}
		return pieces.Select(list => (IReadOnlyList<CMapPiece>)(list?.OrderByDescending(piece => piece.Pixels).ToList()
			?? (IReadOnlyList<CMapPiece>)Array.Empty<CMapPiece>())).ToArray();
	}
}
