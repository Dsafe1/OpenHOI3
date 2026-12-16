using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.MapCheck;

namespace OpenHOI3.Content.MapEdit;

/// <summary>
/// A map being edited (<c>docs/mapeditor.md</c>): its two painted pictures, its provinces' points and what a palette number
/// means, changed in memory, each change undone and done again, the facts and the findings following - and written into the
/// mod's folder when asked, and only then.
/// </summary>
public sealed partial class CMapEditor
{
	private readonly List<CMapChange> _done = new();
	private readonly List<CMapChange> _undone = new();
	private readonly Dictionary<EMapPicture, byte[]> _pictureRead = new();
	private readonly Dictionary<(int Province, EMapPoint Kind, int Nth), ((double X, double Y) At, bool Given)> _pointRead = new();
	private readonly Dictionary<(int Province, EMapPoint Kind, int Nth), ((double X, double Y) At, bool Given)> _pointNow = new();
	private readonly Dictionary<int, (int Category, int Priority)> _colourRead = new();
	private readonly List<int> _unitsOutside;
	private readonly HashSet<string> _backedUp = new(StringComparer.OrdinalIgnoreCase);
	private readonly string _sitting = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);
	private byte[] _positionsRead;
	private byte[] _terrainTextRead;
	private CPositionsText? _positions;
	private CTerrainText? _terrainText;
	private CMapChange? _savedAt;
	private Dictionary<int, byte>? _stroke;
	private EMapPicture _strokeOn;

	/// <param name="folder">The mod's folder the changes are written into: <see cref="Refusal"/> has to have let it.</param>
	public CMapEditor(CMapCheckReport report, string folder)
	{
		Report = report;
		Folder = Path.GetFullPath(folder);
		foreach (EMapPicture picture in Enum.GetValues<EMapPicture>())
		{
			if (Bitmap(picture) is { } bitmap)
			{
				_pictureRead[picture] = SHA256.HashData(bitmap.Bytes.Span);
			}
		}
		_positionsRead = Read(PositionsFile);
		_terrainTextRead = Read(TerrainTextFile);
		_unitsOutside = Enumerable.Range(1, Math.Max(0, Facts.Count - 1))
			.Where(id => Facts.OnMap(id) && Facts.ProvinceAt(Facts.Unit(id).X, Facts.Unit(id).Y) != id).ToList();
	}

	private static byte[] Read(string path) => File.Exists(path) ? File.ReadAllBytes(path) : Array.Empty<byte>();

	public CMapCheckReport Report { get; }

	public CMapFacts Facts => Report.Facts;

	/// <summary>The mod's folder the changes are written into.</summary>
	public string Folder { get; }

	/// <summary>Counted up at every change, for what is worked out of the map and kept.</summary>
	public int Version { get; private set; }

	public CMapChange? CanUndo => _done.Count > 0 && !IsStroking ? _done[^1] : null;

	private bool IsStroking => _stroke is not null || _shaping is not null;

	public CMapChange? CanRedo => _undone.Count > 0 && !IsStroking ? _undone[^1] : null;

	/// <summary>Whether there is anything to save.</summary>
	public bool IsUnsaved => IsStroking || !ReferenceEquals(_savedAt, _done.LastOrDefault());

	/// <summary>Why a folder's map may not be edited, or null: the base game is never written into.</summary>
	public static string? Refusal(CDirectorySettings directories, string? folder)
	{
		if (directories.Mods.Count == 0)
		{
			return "No mod is chosen, and the base game's own files are never written into.";
		}
		if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
		{
			return $"There is no folder '{folder}'.";
		}
		string full = Plain(folder);
		foreach (string layer in new[] { "", "tfh" })
		{
			if (full.Equals(Plain(Path.Combine(directories.GameRoot, layer)), StringComparison.OrdinalIgnoreCase)
				|| Plain(Path.Combine(directories.GameRoot, layer)).StartsWith(full + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
			{
				return "That is the base game's own folder, which is never written into.";
			}
		}
		return Directory.Exists(Path.Combine(folder, "map")) ? null : "That folder has no 'map' folder, so it is no mod's with a map of its own.";
	}

	private static string Plain(string folder) => Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

	private CBitmapFile? Bitmap(EMapPicture picture) => picture switch { EMapPicture.Terrain => Facts.TerrainBitmap, EMapPicture.Climate => Facts.ClimateBitmap, _ => Facts.RiverBitmap };

	private string PictureFile(EMapPicture picture) => picture switch
	{
		EMapPicture.Terrain => Report.Sources.FileOf("terrain", "terrain.bmp"),
		EMapPicture.Climate => Report.Sources.FileOf("climate", "climate.bmp"),
		_ => Report.Sources.FileOf("rivers", "rivers.bmp"),
	};

	private string PositionsFile => Report.Sources.FileOf("positions", "positions.txt");

	private string TerrainTextFile => Report.Sources.FileOf("terrain_definition", "terrain.txt");

	// ----------------------------------------------------------------------------------------------------------- painting

	/// <summary>The number painted at a place, y counting north.</summary>
	public byte NumberAt(EMapPicture picture, int x, int y) =>
		Bitmap(picture) is { } bitmap && x >= 0 && y >= 0 && x < bitmap.Width && y < bitmap.Height ? bitmap.StoredRow(bitmap.Height - 1 - y)[x] : (byte)0;

	/// <summary>
	/// Whether a number may be painted at a place: a terrain terrain.txt knows, and water only on water and land only on land -
	/// where one meets the other the coast is made, which is not this stage's to change.
	/// </summary>
	public bool MayPaint(EMapPicture picture, int at, byte number)
	{
		if (picture != EMapPicture.Terrain)
		{
			return true;
		}
		CTerrainReader.Definition definition = Facts.Definition;
		int now = definition.CategoryOfIndex[number], was = definition.CategoryOfIndex[NumberAt(picture, at % Facts.Map.Width, at / Facts.Map.Width)];
		return now >= 0 && definition.Categories[now].IsWater == (was >= 0 && definition.Categories[was].IsWater);
	}

	/// <summary>The button of the brush pressed: what is painted until <see cref="EndStroke"/> is one change.</summary>
	public void BeginStroke(EMapPicture picture)
	{
		EndStroke();
		_stroke = new Dictionary<int, byte>();
		_strokeOn = picture;
	}

	/// <summary>Places painted in the stroke, at once; the findings wait for its end.</summary>
	/// <returns>What it touched, or null where no pixel changed.</returns>
	public CMapTouched? Paint(IEnumerable<int> places, byte number)
	{
		if (_stroke is null || Bitmap(_strokeOn) is not { } bitmap)
		{
			return null;
		}
		var painted = new List<int>();
		foreach (int at in places)
		{
			int x = at % bitmap.Width, row = bitmap.Height - 1 - at / bitmap.Width;
			if (at < 0 || row < 0 || bitmap.StoredRow(row)[x] is var was && was == number || !MayPaint(_strokeOn, at, number))
			{
				continue;
			}
			_stroke.TryAdd(at, bitmap.StoredRow(row)[x]);
			bitmap.Set(row, x, number);
			painted.Add(at);
		}
		if (painted.Count == 0)
		{
			return null;
		}
		Version++;
		HashSet<int> provinces = Under(painted);
		Facts.Refresh(provinces);
		return new CMapTouched(provinces, _strokeOn, painted, null);
	}

	/// <summary>The stroke made a change to undo, where it changed anything, and the findings told again.</summary>
	public CMapTouched? EndStroke()
	{
		if (_stroke is not { } stroke)
		{
			return EndShaping();
		}
		_stroke = null;
		List<CPaintedPixel> pixels = stroke.Select(one => new CPaintedPixel(one.Key, one.Value, NumberAt(_strokeOn, one.Key % Facts.Map.Width, one.Key / Facts.Map.Width)))
			.Where(one => one.Was != one.Now).ToList();
		if (pixels.Count == 0)
		{
			return null;
		}
		Note(new CPaintChange($"paint {CMapChecks.Count(pixels.Count, "pixel")}", _strokeOn, pixels));
		return Told(Under(pixels.Select(one => one.At)), _strokeOn, pixels.Select(one => one.At).ToList(), null);
	}

	/// <summary>The provinces whose terrain or climate some places decide: those they lie in, and those whose units stand there.</summary>
	private HashSet<int> Under(IEnumerable<int> places)
	{
		CMap map = Facts.Map;
		var provinces = new HashSet<int>();
		var at = new HashSet<int>();
		foreach (int place in places)
		{
			at.Add(place);
			int id = Facts.ProvinceAt(place % map.Width, place / map.Width);
			if (id > 0)
			{
				provinces.Add(id);
			}
		}
		provinces.UnionWith(_unitsOutside.Where(id => at.Contains(Facts.Unit(id).Y * map.Width + Facts.Unit(id).X)));
		return provinces;
	}

	// -------------------------------------------------------------------------------------------------------- the changes

	/// <summary>A change made, undone and done again from here on.</summary>
	public CMapTouched Do(CMapChange change)
	{
		EndStroke();
		Note(change);
		return Apply(change, forward: true);
	}

	private void Note(CMapChange change)
	{
		_done.Add(change);
		_undone.Clear();
		Version++;
	}

	public CMapTouched? Undo()
	{
		if (CanUndo is not { } change)
		{
			return null;
		}
		_done.RemoveAt(_done.Count - 1);
		_undone.Add(change);
		return Apply(change, forward: false);
	}

	public CMapTouched? Redo()
	{
		if (CanRedo is not { } change)
		{
			return null;
		}
		_undone.RemoveAt(_undone.Count - 1);
		_done.Add(change);
		return Apply(change, forward: true);
	}

	private CMapTouched Apply(CMapChange change, bool forward)
	{
		Version++;
		switch (change)
		{
			case CPaintChange paint:
			{
				CBitmapFile bitmap = Bitmap(paint.Picture)!;
				foreach (CPaintedPixel pixel in paint.Pixels)
				{
					bitmap.Set(bitmap.Height - 1 - pixel.At / bitmap.Width, pixel.At % bitmap.Width, forward ? pixel.Now : pixel.Was);
				}
				List<int> places = paint.Pixels.Select(one => one.At).ToList();
				return paint.Picture == EMapPicture.Rivers ? ToldRivers(places) : Told(Under(places), paint.Picture, places, null);
			}
			case CPointChange point:
			{
				var key = (point.Province, point.Kind, point.Nth);
				(double x, double y) = forward ? point.Now : point.Was;
				_pointRead.TryAdd(key, (point.Was, point.WasGiven));
				_pointNow[key] = ((x, y), forward || point.WasGiven);
				Facts.Move(point.Province, point.Kind, point.Nth, x, y);
				bool outside = Facts.ProvinceAt(Facts.Unit(point.Province).X, Facts.Unit(point.Province).Y) != point.Province;
				_unitsOutside.Remove(point.Province);
				if (outside)
				{
					_unitsOutside.Add(point.Province);
				}
				CRiverUpdate rivers = Facts.Rivers.Changed(new[] { point.Province });
				return Told(new HashSet<int> { point.Province }, null, Array.Empty<int>(), null) with { Crossings = rivers.Changes };
			}
			case CColourChange colour:
			{
				_colourRead.TryAdd(colour.Index, (colour.Was, colour.PriorityWas));
				Facts.Definition.CategoryOfIndex[colour.Index] = forward ? colour.Now : colour.Was;
				Facts.Definition.PriorityOfIndex![colour.Index] = forward ? colour.PriorityNow : colour.PriorityWas;
				return Told(Enumerable.Range(1, Math.Max(0, Facts.Count - 1)).ToHashSet(), null, Array.Empty<int>(), colour.Index);
			}
			case CWayChange way:
				return ApplyWay(way, forward);
			default:
				return ApplyShape(change, forward);
		}
	}

	/// <summary>The facts of some provinces worked out again, and they and those beside them - whose middle they are part of - checked.</summary>
	private CMapTouched Told(HashSet<int> provinces, EMapPicture? picture, IReadOnlyList<int> pixels, byte? colour)
	{
		Facts.Refresh(provinces);
		var about = provinces.Concat(provinces.SelectMany(Facts.Neighbours)).Where(id => id > 0).ToHashSet();
		Report.CheckAgain(about);
		return new CMapTouched(about, picture, pixels, colour);
	}

	/// <summary>Where a point stands - to the fraction positions.txt gives it - and whether that file would give it at all.</summary>
	public ((double X, double Y) At, bool Given) Point(int province, EMapPoint kind, int nth = 0)
	{
		if (_pointNow.TryGetValue((province, kind, nth), out var moved))
		{
			return moved;
		}
		if ((_positions ??= new CPositionsText(_positionsRead)).At(province, kind, nth) is { } written)
		{
			return (written, true);
		}
		(double, double) at = kind switch
		{
			EMapPoint.Units => (Facts.Unit(province).X, Facts.Unit(province).Y),
			EMapPoint.Name => (Facts.Text(province).X, Facts.Text(province).Y),
			EMapPoint.City => (Facts.City(province).X, Facts.City(province).Y),
			_ => (Facts.Buildings(province)[nth].X, Facts.Buildings(province)[nth].Y),
		};
		return (at, false);
	}

	/// <summary>A point moved, kept inside the map.</summary>
	public CMapTouched MovePoint(int province, EMapPoint kind, int nth, double x, double y)
	{
		((double X, double Y) was, bool given) = Point(province, kind, nth);
		var now = (Math.Clamp(x, 0, Facts.Map.Width - 0.001), Math.Clamp(y, 0, Facts.Map.Height - 0.001));
		return Do(new CPointChange($"move {NameOf(province, kind, nth)} of {province}", province, kind, nth, was, given, now));
	}

	/// <summary>
	/// A place in a province for a point too far off to be dragged back: its own pixel nearest the middle of its box - for a port
	/// the water nearest that which touches its land, where ports stand.
	/// </summary>
	public (double X, double Y) PlaceFor(int province, EMapPoint kind, int nth)
	{
		CProvinceShape shape = Facts.Shape(province);
		bool port = kind == EMapPoint.Building && Facts.Buildings(province)[nth].Building == "naval_base";
		(int X, int Y) best = (shape.CentreX, shape.CentreY);
		double nearest = double.MaxValue;
		for (int y = shape.MinY - 1; y <= shape.MaxY + 1; y++)
		{
			for (int x = shape.MinX - 1; x <= shape.MaxX + 1; x++)
			{
				double away = (x - shape.CentreX) * (double)(x - shape.CentreX) + (y - shape.CentreY) * (double)(y - shape.CentreY);
				int under = Facts.ProvinceAt(x, y);
				if (away < nearest && (port ? under > 0 && Facts.IsSea(under) && Beside(x, y) : under == province))
				{
					(best, nearest) = ((x, y), away);
				}
			}
		}
		return best;
		bool Beside(int x, int y) => Facts.ProvinceAt(x - 1, y) == province || Facts.ProvinceAt(x + 1, y) == province
			|| Facts.ProvinceAt(x, y - 1) == province || Facts.ProvinceAt(x, y + 1) == province;
	}

	/// <summary>What a point is called in the window.</summary>
	public string NameOf(int province, EMapPoint kind, int nth) => kind switch
	{
		EMapPoint.Units => "the units",
		EMapPoint.Name => "the name",
		EMapPoint.City => "the city",
		_ => Facts.Buildings(province)[nth].Building,
	};

	/// <summary>A palette number given another terrain and look.</summary>
	public CMapTouched Recolour(byte index, int category, int priority) => Do(new CColourChange($"colour {index} for {Facts.Definition.Categories[category].Name}", index,
		Facts.Definition.CategoryOfIndex[index], Facts.Definition.PriorityOfIndex![index], category, priority));

	/// <summary>Why a palette number cannot be given another terrain, or null.</summary>
	public string? MayRecolour(byte index)
	{
		_terrainText ??= new CTerrainText(_terrainTextRead);
		return _terrainText.Shared(index) switch
		{
			0 => $"terrain.txt has no entry of colour {index}.",
			1 => null,
			_ => $"terrain.txt gives colour {index} in one entry with others, which would change with it.",
		};
	}

	// ------------------------------------------------------------------------------------------------------------- saving

	/// <summary>
	/// What changed written into the mod's folder: each file whole, put in its place once complete, as it was before kept in
	/// <paramref name="backups"/>. Nothing is written where any of them is no longer what was read.
	/// </summary>
	public CSaveResult Save(string backups)
	{
		EndStroke();
		List<CPendingFile> files = new();
		try
		{
			files.AddRange(ShapeFiles());
			files.AddRange(WayFiles());
		}
		catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or InvalidOperationException)
		{
			return new CSaveResult(Array.Empty<string>(), $"Not saved: {failed.Message}");
		}
		var marks = new List<(string, string)>();
		foreach (EMapPicture picture in Enum.GetValues<EMapPicture>())
		{
			if (Bitmap(picture) is not { } bitmap || SHA256.HashData(bitmap.Bytes.Span) is var now && now.AsSpan().SequenceEqual(_pictureRead[picture]))
			{
				continue;
			}
			files.Add(new CPendingFile(PictureFile(picture), _pictureRead[picture], bitmap.Bytes.ToArray(), () => _pictureRead[picture] = now));
			if (picture is EMapPicture.Climate or EMapPicture.Rivers)
			{
				marks.Add((picture == EMapPicture.Climate ? "climate" : "rivers", Convert.ToHexString(now.AsSpan(0, 4)).ToLowerInvariant()));
			}
		}
		// A province made here is written as a block of its own, and one taken in by another has its taken out.
		List<(int, EMapPoint, int, (double, double)?)> points = _pointRead.Where(one => !_gone.ContainsKey(one.Key.Province) && _new.All(made => made.Id != one.Key.Province))
			.Select(one => (one.Key, one.Value, Now: Point(one.Key.Province, one.Key.Kind, one.Key.Nth)))
			.Where(one => one.Value.Given != one.Now.Given || one.Now.Given && one.Value.At != one.Now.At)
			.Select(one => (one.Key.Province, one.Key.Kind, one.Key.Nth, one.Now.Given ? one.Now.At : ((double, double)?)null)).ToList();
		if (points.Count > 0 || ChangesProvinces)
		{
			byte[] now = new CPositionsText(_positionsRead).With(points,
				_new.Select(one => (one.Id, one.Name, Point(one.Id, EMapPoint.Name).At, Facts.Buildings(one.Id))).ToList(), _gone.Keys.ToList());
			files.Add(new CPendingFile(PositionsFile, SHA256.HashData(_positionsRead), now, () =>
			{
				_positionsRead = now;
				_positions = null;
			}));
		}
		List<(int, string, int)> colours = _colourRead.Where(one => (Facts.Definition.CategoryOfIndex[one.Key], Facts.Definition.PriorityOfIndex![one.Key]) != one.Value)
			.Select(one => (one.Key, Facts.Definition.Categories[Facts.Definition.CategoryOfIndex[one.Key]].Name, Facts.Definition.PriorityOfIndex![one.Key])).ToList();
		if (colours.Count > 0 || marks.Count > 0)
		{
			byte[] now = new CTerrainText(_terrainTextRead).With(colours, marks);
			files.Add(new CPendingFile(TerrainTextFile, SHA256.HashData(_terrainTextRead), now, () =>
			{
				_terrainTextRead = now;
				_terrainText = null;
			}));
		}
		var written = new List<string>();
		try
		{
			List<(CPendingFile File, string Target)> placed = files.Select(one => (one, TargetOf(one.Source))).ToList();
			foreach ((CPendingFile file, string target) in placed)
			{
				if (file.Read is null)
				{
					if (File.Exists(target))
					{
						return new CSaveResult(written, $"{target} is there already, and would be written over. Nothing was saved. Give the new province another name, or move that file away.");
					}
					continue;
				}
				// Where the mod has the file it has to be the one that was read; where it has not, the one it was read from is copied.
				string held = File.Exists(target) ? target : file.Source;
				if (!SHA256.HashData(Read(held)).AsSpan().SequenceEqual(file.Read))
				{
					return new CSaveResult(written, $"{held} has been changed by another program since it was read. Nothing was saved, so as not to overwrite that. " +
						"Reload the map files to go on from what is there; what you have not saved here is then lost.");
				}
			}
			foreach ((CPendingFile file, string target) in placed)
			{
				if (File.Exists(target) && _backedUp.Add(target))
				{
					string copy = Path.Combine(backups, _sitting, Path.GetRelativePath(Folder, target));
					Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
					File.Copy(target, copy, overwrite: true);
				}
				if (file.Now is null)
				{
					File.Delete(target);
				}
				else
				{
					Directory.CreateDirectory(Path.GetDirectoryName(target)!);
					string beside = target + ".openhoi_new";
					File.WriteAllBytes(beside, file.Now);
					File.Move(beside, target, overwrite: true);
				}
				written.Add(target);
				file.Kept();
			}
		}
		catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
		{
			return new CSaveResult(written, $"Not saved: {failed.Message}" + (written.Count > 0 ? $" {string.Join(", ", written.Select(Path.GetFileName))} had been written already." : ""));
		}
		foreach ((int Province, EMapPoint Kind, int Nth) key in _pointRead.Keys.ToList())
		{
			_pointRead[key] = Point(key.Province, key.Kind, key.Nth);
		}
		foreach (int index in _colourRead.Keys.ToList())
		{
			_colourRead[index] = (Facts.Definition.CategoryOfIndex[index], Facts.Definition.PriorityOfIndex![index]);
		}
		Report.Sources.Forget();
		_savedAt = _done.LastOrDefault();
		return new CSaveResult(written, null, Reads: ChangesProvinces);
	}

	/// <summary>Where a file of the map's is saved: itself where the folder holds it, else its like in the folder.</summary>
	private string TargetOf(string source)
	{
		string full = Path.GetFullPath(source);
		if (full.StartsWith(Plain(Folder) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
		{
			return full;
		}
		string layer = Facts.Directories.Layers.Select(Plain).Where(one => full.StartsWith(one + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
			.OrderByDescending(one => one.Length).FirstOrDefault() ?? Path.GetDirectoryName(Path.GetDirectoryName(full))!;
		return Path.Combine(Plain(Folder), Path.GetRelativePath(layer, full));
	}
}
