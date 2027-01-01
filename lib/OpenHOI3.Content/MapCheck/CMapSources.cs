using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Map;

namespace OpenHOI3.Content.MapCheck;

/// <summary>
/// Where in the map's files a value of a province is written (<c>docs/mapinspector.md</c>, section 3). Looked up when
/// asked, each file read once the first time: the loaders that the game uses keep no lines and need none.
/// </summary>
public sealed class CMapSources
{
	private readonly CMapFacts _facts;
	private readonly CDirectorySettings _directories;
	private string[]? _positions;
	private Dictionary<int, int>? _positionLines;
	private Dictionary<int, (string Entry, int Line)>? _paints;
	private Dictionary<string, int>? _categories;
	private Dictionary<int, List<(string Name, int Line)>>? _regionsOf;
	private Dictionary<int, int>? _continentLines;
	private string[]? _adjacencies;
	private Dictionary<string, int>? _climates;

	public CMapSources(CMapFacts facts)
	{
		_facts = facts;
		_directories = facts.Directories;
	}

	/// <summary>The files' lines forgotten, to be read again: the map editor has saved into them.</summary>
	internal void Forget()
	{
		_positions = null;
		_positionLines = null;
		_paints = null;
		_categories = null;
		_adjacencies = null;
	}

	/// <summary>A file of the map's by the key default.map names it by - <c>terrain</c>, <c>positions</c> - or its usual name.</summary>
	public string FileOf(string key, string usual) => MapFile(key, usual);

	/// <summary>The map's file default.map names by a key, or its usual name.</summary>
	private string MapFile(string key, string usual)
	{
		_default ??= ClausewitzParser.ParseFile(_directories.Resolve("map/default.map"));
		return _directories.Resolve("map/" + _default.GetString(key, usual));
	}

	private ClausewitzNode? _default;

	/// <summary>Its row of definition.csv.</summary>
	public CFilePlace Definition(int id) => new(MapFile("definitions", "definition.csv"), _facts.Defined(id).Line);

	/// <summary>Where its history file names its terrain, its owner or its controller; the file as a whole where it does not.</summary>
	public CFilePlace? History(int id, Func<CProvinceFile, int>? line = null) =>
		_facts.HistoryFile(id) is { } file ? new CFilePlace(file.Path, line?.Invoke(file) ?? 0) : null;

	/// <summary>The entry of terrain.txt that gives a palette index its terrain, and the entry's name.</summary>
	public (CFilePlace Place, string Entry) Paint(int index)
	{
		string path = MapFile("terrain_definition", "terrain.txt");
		ReadTerrain(path);
		return _paints!.TryGetValue(index, out (string Entry, int Line) found)
			? (new CFilePlace(path, found.Line), found.Entry) : (new CFilePlace(path), "");
	}

	/// <summary>Where terrain.txt declares a terrain, its temperature among its figures.</summary>
	public CFilePlace Terrain(string name)
	{
		string path = MapFile("terrain_definition", "terrain.txt");
		ReadTerrain(path);
		return new CFilePlace(path, _categories!.GetValueOrDefault(name));
	}

	private void ReadTerrain(string path)
	{
		if (_paints is not null)
		{
			return;
		}
		_paints = new Dictionary<int, (string, int)>();
		_categories = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		if (!File.Exists(path))
		{
			return;
		}
		foreach (ClausewitzNode entry in ClausewitzParser.ParseFile(path).Children.Where(node => node.IsBlock && node.Key is not null))
		{
			if (entry.Key!.Equals("categories", StringComparison.OrdinalIgnoreCase))
			{
				foreach (ClausewitzNode category in entry.Children.Where(node => node.Key is not null))
				{
					_categories.TryAdd(category.Key!, category.Line);
				}
				continue;
			}
			foreach (ClausewitzNode value in entry.Get("color")?.Children ?? new List<ClausewitzNode>())
			{
				// A later entry of the same index is the one the game keeps.
				if (int.TryParse(value.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int index))
				{
					_paints[index] = (entry.Key!, entry.Line);
				}
			}
		}
	}

	/// <summary>The pixel of a map picture, by the key default.map names the picture by.</summary>
	public CFilePlace Picture(string key, string usual, int x, int y) => new(MapFile(key, usual), 0, (x, y));

	/// <summary>
	/// Where positions.txt gives a point of a province - <c>unit</c>, <c>text_position</c>, or a building by its name - or
	/// null where it does not.
	/// </summary>
	public CFilePlace? Position(int id, string key)
	{
		string path = MapFile("positions", "positions.txt");
		ReadPositions(path);
		if (!_positionLines!.TryGetValue(id, out int first))
		{
			return null;
		}
		var wanted = new Regex(@"(^|[\s{])" + Regex.Escape(key) + @"\s*=", RegexOptions.CultureInvariant);
		for (int line = first; line < _positions!.Length; line++)
		{
			if (line > first && Heading.IsMatch(_positions[line]))
			{
				break;
			}
			if (wanted.IsMatch(_positions[line]))
			{
				return new CFilePlace(path, line + 1);
			}
		}
		return null;
	}

	private static readonly Regex Heading = new(@"^\s*(\d+)\s*=", RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private void ReadPositions(string path)
	{
		if (_positions is not null)
		{
			return;
		}
		_positions = File.Exists(path) ? Encoding.Latin1.GetString(File.ReadAllBytes(path)).Split('\n') : Array.Empty<string>();
		_positionLines = new Dictionary<int, int>();
		for (int line = 0; line < _positions.Length; line++)
		{
			if (Heading.Match(_positions[line]) is { Success: true } heading
				&& int.TryParse(heading.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int id))
			{
				_positionLines[id] = line;
			}
		}
	}

	/// <summary>Every region that lists a province, with the line it is listed on.</summary>
	public IReadOnlyList<(string Name, CFilePlace Place)> Regions(int id)
	{
		string path = MapFile("region", "region.txt");
		if (_regionsOf is null)
		{
			_regionsOf = new Dictionary<int, List<(string, int)>>();
			ReadLists(path, (name, province, line) =>
			{
				if (!_regionsOf.TryGetValue(province, out List<(string Name, int Line)>? of))
				{
					_regionsOf[province] = of = new List<(string, int)>();
				}
				if (of.Count == 0 || of[^1].Name != name)
				{
					of.Add((name, line));
				}
			});
		}
		return _regionsOf.TryGetValue(id, out List<(string Name, int Line)>? found)
			? found.Select(one => (one.Name, new CFilePlace(path, one.Line))).ToList() : Array.Empty<(string, CFilePlace)>();
	}

	/// <summary>Where continent.txt lists a province first, which is the one that counts; the file where it does not.</summary>
	public CFilePlace Continent(int id)
	{
		string path = MapFile("continent", "continent.txt");
		if (_continentLines is null)
		{
			_continentLines = new Dictionary<int, int>();
			ReadLists(path, (_, province, line) => _continentLines.TryAdd(province, line));
		}
		return new CFilePlace(path, _continentLines.GetValueOrDefault(id));
	}

	/// <summary>Where <c>map/openhoi_climates.txt</c> declares a climate.</summary>
	public CFilePlace Climate(string name)
	{
		string path = _directories.Resolve(CClimateSeasonReader.FileName);
		_climates ??= ClausewitzParser.ParseFile(path).Children.Where(node => node.IsBlock && node.Key is not null)
			.GroupBy(node => node.Key!, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First().Line, StringComparer.Ordinal);
		return new CFilePlace(path, _climates.GetValueOrDefault(name));
	}

	/// <summary>Where <c>map/openhoi_weather_regions.txt</c> has a weather region, or the file.</summary>
	public CFilePlace WeatherRegion(CWeatherRegion? region) => new(_directories.Resolve(CWeatherRegionReader.FileName), region?.Line ?? 0);

	/// <summary>The file of regions, where a province none lists is to be added.</summary>
	public CFilePlace RegionFile => new(MapFile("region", "region.txt"));

	private static void ReadLists(string path, Action<string, int, int> each)
	{
		if (!File.Exists(path))
		{
			return;
		}
		foreach (ClausewitzNode block in ClausewitzParser.ParseFile(path).Children.Where(node => node.IsBlock && node.Key is not null))
		{
			foreach (ClausewitzNode entry in block.Children)
			{
				if (int.TryParse(entry.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int id))
				{
					each(block.Key!, id, entry.Line);
				}
			}
		}
	}

	/// <summary>The row of adjacencies.csv that joins two provinces, either way round, or null.</summary>
	public CFilePlace? Adjacency(int from, int to)
	{
		string path = MapFile("adjacencies", "adjacencies.csv");
		_adjacencies ??= File.Exists(path) ? Encoding.Latin1.GetString(File.ReadAllBytes(path)).Split('\n') : Array.Empty<string>();
		for (int line = 1; line < _adjacencies.Length; line++)
		{
			if (_adjacencies[line].StartsWith($"{from};{to};", StringComparison.Ordinal)
				|| _adjacencies[line].StartsWith($"{to};{from};", StringComparison.Ordinal))
			{
				return new CFilePlace(path, line + 1);
			}
		}
		return null;
	}
}
