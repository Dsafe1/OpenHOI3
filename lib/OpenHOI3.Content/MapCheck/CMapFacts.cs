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
	private readonly IReadOnlyList<CMapPiece>[] _pieces;
	private readonly double[] _base;
	private readonly CTerrain?[] _terrain;
	private readonly byte[] _climate;
	private readonly CMapPosition[] _unit;
	private readonly CMapPosition[] _text;
	private readonly CMapPoint[] _city;
	private readonly CBuildingPosition[][] _buildings;
	private readonly int[] _counts;

	private CMapFacts(CDirectorySettings directories, CMap map, List<string> problems, Dictionary<int, CProvinceFile> files,
		List<string> leftOut, Dictionary<int, (string, int)> names)
	{
		Directories = directories;
		Map = map;
		Problems = problems;
		LeftOut = leftOut;
		_files = files;
		_names = names;
		_terrains = map.Terrains.GroupBy(terrain => terrain.Name, StringComparer.OrdinalIgnoreCase)
			.ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
		_pieces = FindPieces(map);
		_terrain = map.Terrain.ToArray();
		_climate = map.ClimateIndex.ToArray();
		_unit = map.Positions.ToArray();
		_text = map.TextPositions.ToArray();
		_city = map.CityPositions.ToArray();
		_buildings = map.BuildingPositions.Select(of => of.ToArray()).ToArray();
		CTerrainReader.Definition read = map.TerrainDefinition;
		Definition = read.Categories is null ? new CTerrainReader.Definition(Array.Empty<CTerrain>(), Enumerable.Repeat(-1, 256).ToArray())
			: read with { CategoryOfIndex = read.CategoryOfIndex.ToArray(), PriorityOfIndex = read.PriorityOfIndex?.ToArray() };
		_counts = new int[Math.Max(Definition.Categories.Length, 1)];
		_base = new double[map.ProvinceCount];
		for (int id = 1; id < _base.Length; id++)
		{
			_base[id] = BaseWith(id, _terrain[id]);
		}
		TerrainBitmap = map.TerrainFile is { } painted ? CBitmapFile.Read(painted) : null;
		string climate = map.SourceFiles.FirstOrDefault(file => file.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase)
			&& Path.GetFileName(file).StartsWith("climate", StringComparison.OrdinalIgnoreCase)) ?? "";
		ClimateBitmap = File.Exists(climate) && CBitmapFile.Read(climate) is { BitsPerPixel: 8 } picture && picture.Width == map.Width
			&& picture.Height == map.Height ? picture : null;
	}

	public CDirectorySettings Directories { get; }

	public CMap Map { get; }

	/// <summary>What terrain.txt says of each palette number, the editor's changes with it: arrays of this map's own.</summary>
	public CTerrainReader.Definition Definition { get; }

	/// <summary>The terrain of a province by its paint, which the weather goes by.</summary>
	public CTerrain? Terrain(int id) => _terrain[id];

	/// <summary>The palette number of climate.bmp where a province's units stand.</summary>
	public byte Climate(int id) => id < _climate.Length ? _climate[id] : (byte)0;

	/// <summary>Where a province's units stand.</summary>
	public CMapPosition Unit(int id) => _unit[id];

	/// <summary>Where a province's name is written, which its painted terrain is counted about.</summary>
	public CMapPosition Text(int id) => _text[id];

	public CMapPoint City(int id) => _city[id];

	/// <summary>The points of a province's buildings, in the file's order.</summary>
	public IReadOnlyList<CBuildingPosition> Buildings(int id) => _buildings[id];

	/// <summary>The terrain, the climate and the temperature of some provinces worked out again, what they come from having changed.</summary>
	internal void Refresh(IEnumerable<int> provinces)
	{
		foreach (int id in provinces)
		{
			if (TerrainBitmap is { } terrain)
			{
				_terrain[id] = CTerrainReader.TerrainOf(terrain, Map.Raster, Definition, _unit[id], _text[id], id, Map.IsSea(id), _counts);
			}
			if (ClimateBitmap is { } climate && id < _climate.Length && Map.ProvinceCount > id)
			{
				CMapPosition at = _unit[id];
				_climate[id] = at.X >= 0 && at.Y >= 0 && at.X < climate.Width && at.Y < climate.Height
					? climate.StoredRow(climate.Height - 1 - at.Y)[at.X] : Map.ClimateIndex[id];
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
				if (Map.IsSea(id))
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

	/// <summary>What the map's loader said of the files.</summary>
	public IReadOnlyList<string> Problems { get; }

	/// <summary>The history files the game leaves out for a letter of their name, whole paths.</summary>
	public IReadOnlyList<string> LeftOut { get; }

	/// <summary>terrain.bmp, or null where there is none of the map's size.</summary>
	public CBitmapFile? TerrainBitmap { get; }

	/// <summary>climate.bmp, or null where there is none of the map's size.</summary>
	public CBitmapFile? ClimateBitmap { get; }

	/// <summary>The map and its history files read, the mods of <paramref name="directories"/> laid over the install.</summary>
	public static CMapFacts Read(CDirectorySettings directories)
	{
		var problems = new List<string>();
		CMap map = CMap.Load(directories, problems.Add);
		(Dictionary<int, CProvinceFile> files, List<string> leftOut) = ReadHistory(directories, map.ProvinceCount);
		string definition = map.SourceFiles.Count > 1 ? map.SourceFiles[1] : "";
		return new CMapFacts(directories, map, problems, files, leftOut, ReadNames(definition));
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
	public bool OnMap(int id) => id > 0 && id < Map.ProvinceCount && !Map.Shapes[id].IsEmpty;

	public bool IsLand(int id) => OnMap(id) && !Map.IsSea(id);

	/// <summary>The province's history file, or null where the game reads none.</summary>
	public CProvinceFile? HistoryFile(int id) => _files.GetValueOrDefault(id);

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

	/// <summary>The base of its temperature in degrees, as the weather works it out: by its paint.</summary>
	public double Base(int id) => _base[id];

	/// <summary>What the base would be with its history file's terrain; its own where that names none.</summary>
	public double BaseByHistory(int id) => HistoryTerrain(id) is { } terrain ? BaseWith(id, terrain) : Base(id);

	/// <summary>The middle of its land neighbours' bases, or null with no land beside it.</summary>
	public double? NeighbourBase(int id)
	{
		double[] about = Map.Neighbours[id].Where(IsLand).Select(Base).OrderBy(value => value).ToArray();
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
		CTerrainReader.CountAround(terrain, Map.Raster, definition, _text[id], id, counts);
		var byIndex = new int[256];
		CMapPosition text = _text[id];
		const int half = CTerrainReader.Window / 2;
		for (int x = text.X - half; x < text.X + half; x++)
		{
			for (int y = text.Y - half; y < text.Y + half; y++)
			{
				if (x >= 0 && y >= 0 && x < Map.Width && y < Map.Height && Map.ProvinceAt(x, y) == id)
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

	private double BaseWith(int id, CTerrain? terrain) =>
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
