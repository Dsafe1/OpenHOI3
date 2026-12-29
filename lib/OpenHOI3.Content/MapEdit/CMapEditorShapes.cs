using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.MapCheck;

namespace OpenHOI3.Content.MapEdit;

/// <summary>The provinces' shapes edited (<c>docs/mapshapes.md</c>): borders and coast moved with a brush, a province split off another, two made one.</summary>
public sealed partial class CMapEditor
{
	private readonly List<CNewProvince> _new = new();
	private readonly Dictionary<int, int> _gone = new();
	private readonly HashSet<int> _reshaped = new();
	private ushort[]? _rasterRead;
	private CDefinitionText? _definition;
	private Dictionary<int, int>? _shaping;
	private Dictionary<int, byte>? _shapingPaint;
	private int _shapingTo;
	private bool _shapingCoast;
	private byte _land, _water;

	/// <summary>Every province whose shape was changed since the map was read: whose borders the map itself draws as they were.</summary>
	public IReadOnlySet<int> Reshaped => _reshaped;

	/// <summary>Whether provinces were made or done away with, so that the map has to be read again once saved - and games of before no longer fit it.</summary>
	public bool ChangesProvinces => _new.Count > 0 || _gone.Count > 0;

	/// <summary>The provinces made here, not in the files yet.</summary>
	public IReadOnlyList<CNewProvince> NewProvinces => _new;

	private string DefinitionFile => Report.Sources.FileOf("definitions", "definition.csv");

	private CDefinitionText Definition => _definition ??= new CDefinitionText(Read(DefinitionFile));

	// ------------------------------------------------------------------------------------------------- borders and the coast

	/// <summary>Whether a place may be given to a province: never another's last pixel, and unless the coast is moved land to land and sea to sea.</summary>
	public bool MayGive(int at, int id, bool coast)
	{
		int was = Facts.Raster[at];
		if (was == id || was > 0 && Facts.Shape(was).PixelCount <= 1)
		{
			return false;
		}
		return coast || (was > 0 ? Facts.IsSea(was) : IsWaterAt(at)) == Facts.IsSea(id);
	}

	private bool IsWater(byte number) => Facts.Definition.CategoryOfIndex[number] is >= 0 and var category && Facts.Definition.Categories[category].IsWater;

	private bool IsWaterAt(int at) => IsWater(NumberAt(EMapPicture.Terrain, at % Facts.Map.Width, at / Facts.Map.Width));

	/// <summary>The brush pressed to give pixels to a province: one change until <see cref="EndStroke"/>.</summary>
	/// <param name="coast">Whether land may be made of sea and sea of land, the paint of terrain.bmp changed with it.</param>
	public void BeginShaping(int id, bool coast)
	{
		EndStroke();
		_shaping = new Dictionary<int, int>();
		_shapingPaint = new Dictionary<int, byte>();
		(_shapingTo, _shapingCoast) = (id, coast);
		if (coast)
		{
			// What the province is painted with most, so that new land looks like the land it is added to and new water like the sea there.
			int[] painted = new int[256];
			foreach (int at in Facts.Pixels(id))
			{
				painted[NumberAt(EMapPicture.Terrain, at % Facts.Map.Width, at / Facts.Map.Width)]++;
			}
			byte Most(bool water) => (byte)Enumerable.Range(0, 256).Where(number => Facts.Definition.CategoryOfIndex[number] >= 0 && IsWater((byte)number) == water).MaxBy(number => painted[number]);
			(_land, _water) = (Most(false), Most(true));
		}
	}

	/// <summary>Places given to the province of the stroke, at once; boxes, borders and findings wait for its end.</summary>
	public CMapTouched? Shape(IEnumerable<int> places)
	{
		if (_shaping is null)
		{
			return null;
		}
		var given = new List<int>();
		var provinces = new HashSet<int> { _shapingTo };
		bool paints = false;
		foreach (int at in places.Where(at => at >= 0 && at < Facts.Raster.Length && MayGive(at, _shapingTo, _shapingCoast)))
		{
			int was = Facts.Raster[at];
			_shaping.TryAdd(at, was);
			provinces.Add(was);
			Facts.Give(at, _shapingTo);
			if (_shapingCoast && Facts.TerrainBitmap is { } terrain && IsWaterAt(at) != Facts.IsSea(_shapingTo))
			{
				_shapingPaint!.TryAdd(at, NumberAt(EMapPicture.Terrain, at % terrain.Width, at / terrain.Width));
				terrain.Set(terrain.Height - 1 - at / terrain.Width, at % terrain.Width, Facts.IsSea(_shapingTo) ? _water : _land);
				paints = true;
			}
			given.Add(at);
		}
		if (given.Count == 0)
		{
			return null;
		}
		Version++;
		provinces.Remove(0);
		_reshaped.UnionWith(provinces);
		return new CMapTouched(provinces, paints ? EMapPicture.Terrain : null, given, null, Shapes: true);
	}

	private CMapTouched? EndShaping()
	{
		if (_shaping is not { } shaping || _shapingPaint is not { } paint)
		{
			return null;
		}
		(_shaping, _shapingPaint) = (null, null);
		if (shaping.Count == 0)
		{
			return null;
		}
		List<CGivenPixel> pixels = shaping.Select(one => new CGivenPixel(one.Key, one.Value, _shapingTo)).ToList();
		Note(new CShapeChange($"give {CMapChecks.Count(pixels.Count, "pixel")} to {_shapingTo}", pixels,
			paint.Select(one => new CPaintedPixel(one.Key, one.Value, NumberAt(EMapPicture.Terrain, one.Key % Facts.Map.Width, one.Key / Facts.Map.Width))).ToList()));
		return ToldShapes(pixels.Select(one => one.Was).Append(_shapingTo), paint.Count > 0, shaping.Keys.ToList());
	}

	/// <summary>What some provinces' new shapes change, worked out: their boxes and neighbours, the points positions.txt does not give, terrain, weather and findings.</summary>
	private CMapTouched ToldShapes(IEnumerable<int> provinces, bool painted, IReadOnlyList<int> pixels)
	{
		HashSet<int> changed = provinces.Where(id => id > 0 && id < Facts.Count).ToHashSet();
		HashSet<int> about = Facts.Reshape(changed);
		foreach (int id in changed)
		{
			// Undone, it is as the map draws it.
			if (Differs(id))
			{
				_reshaped.Add(id);
			}
			else
			{
				_reshaped.Remove(id);
			}
		}
		foreach (int id in changed.Where(Facts.OnMap))
		{
			Default(id);
			_unitsOutside.Remove(id);
			if (Facts.ProvinceAt(Facts.Unit(id).X, Facts.Unit(id).Y) != id)
			{
				_unitsOutside.Add(id);
			}
		}
		CRiverUpdate rivers = Facts.Rivers.Changed(changed, follows: painted);
		about.UnionWith(rivers.Provinces);
		CMapTouched told = Told(about, painted ? EMapPicture.Terrain : null, pixels, null);
		return told with { Shapes = true, Crossings = rivers.Changes };
	}

	/// <summary>Whether a province has other pixels than as the map was read.</summary>
	private bool Differs(int id)
	{
		if (id >= Facts.Map.ProvinceCount || Facts.Map.Shapes[id].PixelCount != Facts.Shape(id).PixelCount)
		{
			return true;
		}
		ReadOnlySpan<ushort> read = Facts.Map.Raster;
		foreach (int at in Facts.Pixels(id))
		{
			if (read[at] != id)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>The points positions.txt does not give put where the game would: the middle of the box, the name two pixels south of it.</summary>
	private void Default(int id)
	{
		CProvinceShape shape = Facts.Shape(id);
		bool named = Point(id, EMapPoint.Name).Given || _new.Any(one => one.Id == id);
		if (!named)
		{
			Facts.Move(id, EMapPoint.Name, 0, shape.CentreX, (int)(shape.CentreY - CProvinceLabel.FallbackSouth));
		}
		if (!Point(id, EMapPoint.Units).Given && !(named && Facts.IsSea(id)))
		{
			Facts.Move(id, EMapPoint.Units, 0, shape.CentreX, shape.CentreY);
		}
		if (!Point(id, EMapPoint.City).Given)
		{
			Facts.Move(id, EMapPoint.City, 0, shape.CentreX, shape.CentreY);
		}
	}

	// ----------------------------------------------------------------------------------------------------------- split, merge

	/// <summary>Why a part of a province cannot be split off, or null.</summary>
	public string? MaySplit(int from, IReadOnlyCollection<int> part, string name)
	{
		if (!Facts.OnMap(from))
		{
			return "Choose a province first.";
		}
		if (part.Count == 0)
		{
			return "Cut off a part of the province first.";
		}
		if (part.Count >= Facts.Shape(from).PixelCount)
		{
			return "That is the whole province.";
		}
		if (name.Trim().Length == 0)
		{
			return "Give the new province a name.";
		}
		if (name.IndexOfAny(new[] { ';', '"', '#', '{', '}', '=' }) >= 0 || name.Any(letter => letter > 0xFF || letter < ' '))
		{
			return "The name has a letter the game's files cannot hold.";
		}
		return Facts.Count >= ushort.MaxValue ? "The map has as many provinces as it can." : null;
	}

	/// <summary>A part of a province made a province of its own.</summary>
	public CMapTouched Split(int from, IReadOnlyCollection<int> part, string name)
	{
		if (MaySplit(from, part, name) is { } why)
		{
			throw new InvalidOperationException(why);
		}
		name = name.Trim();
		bool sea = Facts.IsSea(from);
		// A number a merge of before left without a pixel, so that no hole stays: its files are gone, its row is there.
		int free = Enumerable.Range(1, Math.Max(0, Facts.Map.ProvinceCount - 1)).FirstOrDefault(id => Facts.Map.Shapes[id].IsEmpty && !Facts.OnMap(id) && Facts.IsSea(id) == sea
			&& Facts.HistoryFile(id) is null && Definition.ColourOf(id) is not null && _new.All(one => one.Id != id));
		var made = new CNewProvince(free > 0 ? free : Facts.Count, free > 0, from, name, free > 0 ? Definition.ColourOf(free)!.Value : NewColour(from));
		var taken = new HashSet<int>(part);
		List<int> rest = Facts.Pixels(from).Where(at => !taken.Contains(at)).ToList();
		int width = Facts.Map.Width;
		(int X, int Y) middle = Middle(part);
		var moved = new List<(EMapPoint, int, (double, double), (double, double))>();
		void Back(EMapPoint kind, int nth)
		{
			((double X, double Y) at, bool given) = Point(from, kind, nth);
			int place = (int)at.Y * width + (int)at.X;
			bool port = kind == EMapPoint.Building && Facts.Buildings(from)[nth].Building == "naval_base";
			if (!given || (port ? !Beside(place).Any(taken.Contains) || Beside(place).Any(one => Facts.Raster[one] == from && !taken.Contains(one)) : !taken.Contains(place)))
			{
				return;
			}
			(int X, int Y)? to = port ? Water(rest, at) : kind == EMapPoint.Name ? Middle(rest) : Nearest(rest, at);
			if (to is { } put)
			{
				moved.Add((kind, nth, at, (put.X, put.Y)));
			}
		}
		Back(EMapPoint.Units, 0);
		Back(EMapPoint.Name, 0);
		for (int nth = 0; nth < Facts.Buildings(from).Count; nth++)
		{
			Back(EMapPoint.Building, nth);
		}
		return Do(new CSplitChange($"split {made.Id} {name} off {from}", made, part.Order().ToList(), middle, Spread(part, Facts.Buildings(from), middle), moved));
	}

	/// <summary>The buildings a province was given points for, spread over a part of it; one at the water only where the part has some.</summary>
	private List<CBuildingPosition> Spread(IReadOnlyCollection<int> part, IReadOnlyList<CBuildingPosition> buildings, (int X, int Y) middle)
	{
		var placed = new List<CBuildingPosition>();
		var used = new List<(int X, int Y)> { middle };
		(int X, int Y)? water = Water(part, middle);
		foreach (string building in buildings.Select(one => one.Building).Distinct())
		{
			if (building is "naval_base" or "coastal_fort" && water is null)
			{
				continue;
			}
			(int X, int Y) at = building == "naval_base" ? water!.Value
				: building == "coastal_fort" ? Nearest(part, water!.Value)!.Value
				// As far from the others as the part allows.
				: part.Select(one => (X: one % Facts.Map.Width, Y: one / Facts.Map.Width)).MaxBy(one => used.Min(other => Apart(one, other)));
			used.Add(at);
			placed.Add(new CBuildingPosition(building, at.X, at.Y));
		}
		return placed;
	}

	private static double Apart((double X, double Y) a, (double X, double Y) b) => (a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y);

	/// <summary>The pixel of some nearest the middle of them all.</summary>
	private (int X, int Y) Middle(IReadOnlyCollection<int> places) =>
		Nearest(places, (places.Average(at => at % Facts.Map.Width), places.Average(at => at / Facts.Map.Width)))!.Value;

	private (int X, int Y)? Nearest(IReadOnlyCollection<int> places, (double X, double Y) to) => places.Count == 0 ? null
		: places.Select(at => (X: at % Facts.Map.Width, Y: at / Facts.Map.Width)).MinBy(at => Apart(at, to));

	/// <summary>The water touching some land nearest a place, where a port stands, or null.</summary>
	private (int X, int Y)? Water(IReadOnlyCollection<int> land, (double X, double Y) to) =>
		Nearest(land.SelectMany(Beside).Where(at => Facts.IsSea(Facts.Raster[at])).Distinct().ToList(), to);

	private IEnumerable<int> Beside(int at)
	{
		int width = Facts.Map.Width, x = at % width;
		return new[] { x == width - 1 ? at - x : at + 1, x == 0 ? at + width - 1 : at - 1, at + width, at - width }.Where(one => one >= 0 && one < Facts.Raster.Length);
	}

	/// <summary>A colour no province has, near the one split: a little darker or lighter in its blue, then its green, then its red.</summary>
	private (byte, byte, byte) NewColour(int near)
	{
		HashSet<(byte, byte, byte)> used = Definition.Colours();
		used.UnionWith(_new.Select(one => one.Colour));
		(byte red, byte green, byte blue) = _new.FirstOrDefault(one => one.Id == near)?.Colour ?? Definition.ColourOf(near) ?? ((byte)100, (byte)100, (byte)100);
		for (int step = 1; step < 256 * 256 * 256; step++)
		{
			int colour = (((red << 16) | (green << 8) | blue) + step) & 0xFFFFFF;
			(byte, byte, byte) one = ((byte)(colour >> 16), (byte)(colour >> 8), (byte)colour);
			if (colour != 0 && colour != 0xFFFFFF && !used.Contains(one))
			{
				return one;
			}
		}
		throw new InvalidOperationException("every colour is a province's");
	}

	/// <summary>Why a province cannot be taken in by another, or null; where the mod's files name it is the caller's to ask (<see cref="CProvinceMentions"/>).</summary>
	public string? MayMerge(int gone, int into)
	{
		if (!Facts.OnMap(gone) || !Facts.OnMap(into) || gone == into)
		{
			return "Choose two provinces.";
		}
		if (_new.Any(one => one.Id == gone))
		{
			return "That one was split off here and is in no file yet: undo the split instead.";
		}
		if (Facts.IsSea(gone) != Facts.IsSea(into))
		{
			return "One is land and the other sea.";
		}
		if (WaysUnsaved(gone))
		{
			return "A row of adjacencies.csv for it was changed here. Save that first.";
		}
		return Facts.Touching(gone).Contains(into) ? null : "The two do not touch.";
	}

	/// <summary>The provinces of its kind beside one, the one it shares the longest border with first.</summary>
	public List<int> Takers(int province)
	{
		var sides = new Dictionary<int, int>();
		foreach (int at in Facts.Pixels(province).SelectMany(Beside))
		{
			int id = Facts.Raster[at];
			if (id != province && id > 0 && Facts.IsSea(id) == Facts.IsSea(province))
			{
				sides[id] = sides.GetValueOrDefault(id) + 1;
			}
		}
		return sides.OrderByDescending(one => one.Value).ThenBy(one => one.Key).Select(one => one.Key).ToList();
	}

	/// <summary>A province's land given whole to another beside it, its own files to go.</summary>
	public CMapTouched Merge(int gone, int into)
	{
		if (MayMerge(gone, into) is { } why)
		{
			throw new InvalidOperationException(why);
		}
		return Do(new CMergeChange($"merge {gone} into {into}", gone, into, Facts.Pixels(gone)));
	}

	private CMapTouched ApplyShape(CMapChange change, bool forward)
	{
		switch (change)
		{
			case CShapeChange shape:
				foreach (CGivenPixel pixel in shape.Pixels)
				{
					Facts.Give(pixel.At, forward ? pixel.Now : pixel.Was);
				}
				foreach (CPaintedPixel pixel in shape.Terrain)
				{
					CBitmapFile terrain = Facts.TerrainBitmap!;
					terrain.Set(terrain.Height - 1 - pixel.At / terrain.Width, pixel.At % terrain.Width, forward ? pixel.Now : pixel.Was);
				}
				return ToldShapes(shape.Pixels.SelectMany(pixel => new[] { pixel.Was, pixel.Now }), shape.Terrain.Count > 0, shape.Pixels.Select(pixel => pixel.At).ToList());
			case CSplitChange split:
				return ApplySplit(split, forward);
			case CMergeChange merge:
			{
				foreach (int at in merge.Pixels)
				{
					Facts.Give(at, forward ? merge.Into : merge.Gone);
				}
				if (forward)
				{
					_gone[merge.Gone] = merge.Into;
					Facts.Call(merge.Gone, Facts.Name(merge.Gone), null, Array.Empty<CBuildingPosition>());
				}
				else
				{
					_gone.Remove(merge.Gone);
					Facts.Call(merge.Gone, null, null, Array.Empty<CBuildingPosition>());
				}
				return ToldShapes(new[] { merge.Gone, merge.Into }, false, merge.Pixels);
			}
			default:
				throw new InvalidOperationException($"no such change: {change.GetType().Name}");
		}
	}

	private CMapTouched ApplySplit(CSplitChange split, bool forward)
	{
		(int id, int from) = (split.Province.Id, split.Province.From);
		if (forward)
		{
			if (!split.Province.Reused && Facts.Add(Facts.IsSea(from)) != id)
			{
				throw new InvalidOperationException($"{id} is not the next province's number");
			}
			_new.Add(split.Province);
			Facts.Follow(id, from);
			CProvinceFile? file = Facts.HistoryFile(from);
			Facts.Call(id, split.Province.Name, file is null ? null : file with
			{
				Path = HistoryTarget(split.Province, file.Path), Relative = $"{Path.GetDirectoryName(file.Relative)?.Replace('\\', '/')}/{CProvinceHistory.FileName(id, split.Province.Name)}",
				Others = Array.Empty<string>(),
			}, split.Buildings.ToArray());
		}
		foreach (int at in split.Pixels)
		{
			Facts.Give(at, forward ? id : from);
		}
		foreach ((EMapPoint kind, int nth, (double X, double Y) was, (double X, double Y) now) in split.Moved)
		{
			_pointRead.TryAdd((from, kind, nth), (was, true));
			_pointNow[(from, kind, nth)] = (forward ? now : was, true);
			Facts.Move(from, kind, nth, forward ? now.X : was.X, forward ? now.Y : was.Y);
		}
		if (forward)
		{
			Facts.Move(id, EMapPoint.Name, 0, split.Name.X, split.Name.Y);
			return ToldShapes(new[] { id, from }, false, split.Pixels);
		}
		_new.RemoveAll(one => one.Id == id);
		Facts.Follow(id, null);
		Facts.Call(id, null, null, Array.Empty<CBuildingPosition>());
		CMapTouched told = ToldShapes(new[] { id, from }, false, split.Pixels);
		if (!split.Province.Reused)
		{
			_reshaped.Remove(id);
			_unitsOutside.Remove(id);
			Facts.RemoveLast();
			told = told with { Provinces = told.Provinces.Where(one => one != id).ToHashSet() };
		}
		return told;
	}

	// ----------------------------------------------------------------------------------------------------------------- files

	private static string HistoryTarget(CNewProvince province, string from) => Path.Combine(Path.GetDirectoryName(from)!, CProvinceHistory.FileName(province.Id, province.Name));

	/// <summary>The files of the provinces' shapes that differ from what was read; positions.txt is <see cref="Save"/>'s own.</summary>
	private IEnumerable<CPendingFile> ShapeFiles()
	{
		ReadOnlySpan<ushort> read = _rasterRead is null ? Facts.Map.Raster : _rasterRead;
		if (!Facts.Raster.SequenceEqual(read))
		{
			yield return ProvincePicture();
		}
		if (!ChangesProvinces)
		{
			yield break;
		}
		CPendingFile Changed(string path, Func<byte[], byte[]> change)
		{
			byte[] bytes = Read(path);
			return new CPendingFile(path, SHA256.HashData(bytes), change(bytes), () => { });
		}
		// The last numbers, where a merge left nothing of them, go wholly: only a hole before others has to stay.
		List<int> dropped = Enumerable.Range(1, Facts.Count - 1).Reverse().TakeWhile(id => !Facts.OnMap(id)).ToList();
		if (_new.Count > 0 || dropped.Count > 0)
		{
			yield return Changed(DefinitionFile, bytes => new CDefinitionText(bytes).With(_new, dropped));
			yield return Changed(Facts.Directories.Resolve("map/default.map"), bytes => CDefaultMapText.With(bytes, Facts.Count - dropped.Count,
				_new.Where(one => !one.Reused && Facts.IsSea(one.Id)).Select(one => one.Id).ToList(), dropped));
		}
		List<(int, int)> added = _new.Select(one => (one.Id, one.From)).ToList(), gone = _gone.Select(one => (one.Key, Last(one.Value))).ToList();
		foreach ((string key, string usual) in new[] { ("continent", "continent.txt"), ("region", "region.txt") })
		{
			CPendingFile lists = Changed(Report.Sources.FileOf(key, usual), bytes => CProvinceLists.With(bytes, added, gone));
			if (!SHA256.HashData(lists.Now!).AsSpan().SequenceEqual(lists.Read))
			{
				yield return lists;
			}
		}
		if (Facts.Directories.Resolve(CWeatherRegionReader.FileName) is var weather && File.Exists(weather))
		{
			CPendingFile regions = Changed(weather, bytes => CProvinceLists.WithRegions(bytes, added, gone));
			if (!SHA256.HashData(regions.Now!).AsSpan().SequenceEqual(regions.Read))
			{
				yield return regions;
			}
		}
		foreach (CNewProvince one in _new)
		{
			if (Origin(one.From) is { } file && File.Exists(file.Path))
			{
				yield return new CPendingFile(HistoryTarget(one, file.Path), null, CProvinceHistory.SplitOff(Read(file.Path)), () => { });
			}
		}
		foreach (int one in _gone.Keys)
		{
			if (Facts.ReadHistoryFile(one) is { } file && Inside(file.Path))
			{
				yield return new CPendingFile(file.Path, SHA256.HashData(Read(file.Path)), null, () => { });
			}
		}
		if (_new.Count > 0 || dropped.Count > 0)
		{
			(string table, bool there) = NamesFile(_new.Count > 0 ? _new[0].From : dropped[0]);
			byte[] names = there ? Read(table) : Array.Empty<byte>(), now = CProvinceNamesText.With(names, _new, dropped);
			if (!now.AsSpan().SequenceEqual(names))
			{
				yield return new CPendingFile(table, there ? SHA256.HashData(names) : null, now, () => { });
			}
		}
	}

	/// <summary>The province that stands for one taken in, where that one was taken in too.</summary>
	private int Last(int id) => _gone.TryGetValue(id, out int into) ? Last(into) : id;

	/// <summary>The history file a new province's is made from: that of the one it was split off, or of the one that was split off.</summary>
	private CProvinceFile? Origin(int id) => _new.FirstOrDefault(one => one.Id == id) is { } made ? Origin(made.From) : Facts.ReadHistoryFile(id);

	private bool Inside(string path) => Path.GetFullPath(path).StartsWith(Plain(Folder) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

	/// <summary>provinces.bmp with every pixel that changed hands in its new province's colour.</summary>
	private CPendingFile ProvincePicture()
	{
		string path = Report.Sources.FileOf("provinces", "provinces.bmp");
		byte[] bytes = Read(path), read = SHA256.HashData(bytes);
		CBitmapFile picture = CBitmapFile.Parse(bytes);
		ReadOnlySpan<ushort> was = _rasterRead is null ? Facts.Map.Raster : _rasterRead, now = Facts.Raster;
		var colours = new Dictionary<int, (byte, byte, byte)>();
		for (int at = 0; at < now.Length; at++)
		{
			if (now[at] == was[at])
			{
				continue;
			}
			int id = now[at];
			if (!colours.TryGetValue(id, out (byte, byte, byte) colour))
			{
				colours[id] = colour = _new.FirstOrDefault(one => one.Id == id)?.Colour ?? Definition.ColourOf(id) ?? throw new InvalidOperationException($"definition.csv has no colour for {id}");
			}
			picture.SetColour(picture.Height - 1 - at / picture.Width, at % picture.Width, colour);
		}
		ushort[] kept = now.ToArray();
		return new CPendingFile(path, read, picture.Bytes.ToArray(), () => _rasterRead = kept);
	}

	/// <summary>The mod's table of localisation that names a province, or provinces at all, or one of the editor's own where it has none.</summary>
	private (string Path, bool There) NamesFile(int named)
	{
		string folder = Path.Combine(Folder, "localisation");
		string[] tables = Directory.Exists(folder) ? Directory.GetFiles(folder, "*.csv").Order(StringComparer.OrdinalIgnoreCase).ToArray() : Array.Empty<string>();
		string? found = tables.FirstOrDefault(table => CProvinceNamesText.Has(File.ReadAllBytes(table), named))
			?? tables.FirstOrDefault(table => Encoding.Latin1.GetString(File.ReadAllBytes(table)).Contains("\nPROV", StringComparison.Ordinal));
		return found is not null ? (found, true) : (Path.Combine(folder, "map_editor_provinces.csv"), false);
	}
}
