using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using OpenHOI3.Content.Shaders;
using OpenHOI3.Interface.Map;

namespace OpenHOI3.Map;

/// <summary>
/// Ours: the map's distance fields (<see cref="CMapDistanceFields"/>) for a land or water effect that asks for them by
/// <see cref="FieldTexture"/>'s name - an enhanced mod's map look drawing its borders and coasts as smooth lines
/// (<c>docs/mechanics/mapdraw.md</c>, section 9; <c>shaders.md</c>, section 2). Made the first time an effect asks, the
/// borders between colours made again on a worker whenever the map's colours change, and handed to the texture on the
/// main thread once done. No file of the original's asks for it, so a game without such a mod never makes it.
/// </summary>
public partial class CMapSurface
{
	/// <summary>The texture's name in an effect file.</summary>
	public const string FieldTexture = "OpenhoiBorderField";

	private CMapDistanceFields? _fields;

	/// <summary>The fields as a run on the worker left them, for the texture on the main thread; none is kept beside the texture.</summary>
	private Image? _fieldsMade;

	/// <summary>The fields as they stand, four bytes a pixel.</summary>
	private static Image Picture(CMapDistanceFields fields) =>
		CMapImages.Make(fields.Width, fields.Height, Image.Format.Rgba8, 4, fields.Write);

	private ImageTexture? _fieldTexture;
	private uint[] _fieldColours = Array.Empty<uint>();
	private Task? _fieldTask;
	private bool _fieldAgain;

	/// <summary>Whether any of the translations reads the fields.</summary>
	private static bool AsksFields(CGodotShader?[] translations) =>
		translations.Any(t => t?.Textures.Any(texture => texture.Texture == FieldTexture) == true);

	/// <summary>Every material that reads the fields, with its translations: told whether they are fresh.</summary>
	private readonly Dictionary<ShaderMaterial, CGodotShader?[]> _fieldMaterials = new();

	/// <summary>
	/// Whether the fields' borders are the map's colours as now drawn: not while they are first made, nor while the
	/// colours of a mode just shown are being followed - an effect leaves its lines out meanwhile, rather than draw the
	/// last mode's borders (every province's, from the terrain mode's colours) for a moment.
	/// </summary>
	private bool _fieldsFresh;

	private void SetFieldsFresh(bool fresh)
	{
		_fieldsFresh = fresh;
		foreach ((ShaderMaterial material, CGodotShader?[] translations) in _fieldMaterials)
		{
			Set(material, translations, FreshName, fresh ? 1f : 0f);
		}
	}

	/// <summary>The figure an effect is given, 1 while the fields are fresh and 0 while not.</summary>
	public const string FreshName = "OpenhoiFieldsFresh";

	/// <summary>
	/// Whether the way's land reads the fields' colours: a political way's, the terrain's reading only their provinces and
	/// coast, which the colours do not change.
	/// </summary>
	private bool WayAsksFields(int way) => way >= 0 && Way(way).Political && _wayTranslations[way] is { } translations
		&& AsksFields(translations);

	/// <summary>The materials handed a stand-in while the fields are made, each with its translations.</summary>
	private readonly List<(ShaderMaterial Material, CGodotShader?[] Translations)> _fieldWaiting = new();

	private ImageTexture? _landStandIn;
	private ImageTexture? _waterStandIn;

	/// <summary>The texture's name in an effect file for the land's relief (<see cref="CMapRelief"/>).</summary>
	public const string ReliefTexture = "OpenhoiRelief";

	private ImageTexture? _relief;
	private ImageTexture? _reliefStandIn;

	/// <summary>
	/// The texture's name in an effect file for which province each map pixel is: red the number's low byte, green its
	/// high, as the lookups are laid out - so that a land effect finds a province's entry in them pixel by pixel, along
	/// its true edge, where the land's mesh gives it only coarsely. Made with the fields.
	/// </summary>
	public const string ProvinceIdTexture = "OpenhoiProvinceIds";

	private ImageTexture? _provinceIds;
	private ImageTexture? _provinceIdStandIn;
	private Image? _provinceIdsMade;
	private byte[]? _reliefBytes;
	private int _reliefWidth;
	private int _reliefHeight;

	/// <summary>
	/// The fields given to a material that reads them: the fields' texture once made; until then a stand-in of a single
	/// pixel - for the land far from every border and well inland, for the water well out to sea - and the fields begun
	/// on a worker the first time, with the map's colours as they then stand, so that the map is drawn at once and its
	/// lines come when ready (about a second, behind the menu).
	/// </summary>
	private void BindFields(ShaderMaterial material, CGodotShader?[] translations, bool water)
	{
		if (!AsksFields(translations))
		{
			_fieldMaterials.Remove(material);
			return;
		}
		_fieldMaterials[material] = translations;
		Set(material, translations, FreshName, _fieldsFresh ? 1f : 0f);
		if (_fieldTexture is { } made)
		{
			SetTexture(material, translations, FieldTexture, made);
			SetTexture(material, translations, ReliefTexture, _relief);
			SetTexture(material, translations, ProvinceIdTexture, _provinceIds);
			return;
		}
		_fieldWaiting.Add((material, translations));
		SetTexture(material, translations, FieldTexture, water ? _waterStandIn ??= StandIn(0) : _landStandIn ??= StandIn(255));
		if (_reliefStandIn is null)
		{
			_reliefStandIn = ImageTexture.CreateFromImage(Image.CreateFromData(1, 1, false, Image.Format.R8, new byte[] { 0 }));
		}
		SetTexture(material, translations, ReliefTexture, _reliefStandIn);
		_provinceIdStandIn ??= ImageTexture.CreateFromImage(Image.CreateFromData(1, 1, false, Image.Format.Rg8, new byte[] { 0, 0 }));
		SetTexture(material, translations, ProvinceIdTexture, _provinceIdStandIn);
		if (_fieldTask is null && _fields is null)
		{
			uint[] colours = FieldColours();
			_fieldColours = colours;
			int width = _map.Width;
			int height = _map.Height;
			ReadOnlyMemory<ushort> raster = _map.RasterHeld;
			int provinces = _map.ProvinceCount;
			bool[] land = new bool[provinces];
			for (int id = 1; id < provinces; id++)
			{
				land[id] = !_map.IsSea(id);
			}
			// The relief's heights by each terrain palette index (CMapRelief), made with the fields.
			string? terrainFile = _map.TerrainFile;
			var definition = _map.TerrainDefinition;
			float[] heightOfIndex = new float[256];
			if (definition.CategoryOfIndex is { } categoryOf && definition.Categories is { } categories)
			{
				for (int index = 0; index < heightOfIndex.Length && index < categoryOf.Length; index++)
				{
					int category = categoryOf[index];
					heightOfIndex[index] = category >= 0 && category < categories.Length
						? CMapRelief.HeightOf(categories[category].Name, categories[category].IsWater)
						: 0f;
				}
			}
			_fieldTask = Task.Run(() =>
			{
				var watch = Stopwatch.StartNew();
				var fields = new CMapDistanceFields(width, height, raster, provinces, id => id < land.Length && land[id]);
				long first = watch.ElapsedMilliseconds;
				fields.SetColours(colours);
				_provinceIdsMade = CMapImages.Make(width, height, Image.Format.Rg8, 2, (top, into) =>
				{
					ReadOnlySpan<ushort> ids = raster.Span.Slice(top * width, into.Length / 2);
					for (int at = 0; at < ids.Length; at++)
					{
						into[at * 2] = (byte)(ids[at] & 0xFF);
						into[at * 2 + 1] = (byte)(ids[at] >> 8);
					}
				});
				if (terrainFile is not null && System.IO.File.Exists(terrainFile))
				{
					byte[] terrain = OpenHOI3.Content.Map.CBitmapFile.Read(terrainFile).NorthRaster();
					if (terrain.Length == width * height)
					{
						_reliefBytes = CMapRelief.Make(width, height, terrain, heightOfIndex, out _reliefWidth, out _reliefHeight);
					}
				}
				_fieldsMade = Picture(fields);
				_fields = fields;
				GD.Print($"Map fields: {width} x {height}, provinces and coast in {first} ms, colours in {watch.ElapsedMilliseconds - first} ms, on a worker.");
			});
			_fieldTask.ContinueWith(_ => Callable.From(FieldsDone).CallDeferred());
		}
	}

	/// <summary>A one-pixel stand-in for the fields: every border far, the coast as given in its blue.</summary>
	private static ImageTexture StandIn(byte coast)
	{
		Image image = Image.CreateFromData(1, 1, false, Image.Format.Rgba8, new byte[] { 255, 255, coast, 0x11 });
		return ImageTexture.CreateFromImage(image);
	}

	/// <summary>How many provinces' colours differ between the two.</summary>
	private static int Changed(uint[] now, uint[] before)
	{
		if (now.Length != before.Length)
		{
			return now.Length;
		}
		int changed = 0;
		for (int id = 0; id < now.Length; id++)
		{
			if (now[id] != before[id])
			{
				changed++;
			}
		}
		return changed;
	}

	/// <summary>Each province's colour as the fields compare them: the map's first colour, without what is known in its alpha.</summary>
	private uint[] FieldColours()
	{
		var colours = new uint[_seaFirst.Length];
		for (int id = 0; id < colours.Length; id++)
		{
			colours[id] = _seaFirst[id] & 0xFFFFFF;
		}
		return colours;
	}

	private bool _followQueued;

	/// <summary>
	/// The colours' part of the fields for the last few sets of colours made, newest first: a mode left and come back to
	/// - the political map after another - is put back at once, not made again with its borders hidden meanwhile.
	/// </summary>
	private readonly List<(uint[] Colours, CMapKeptColours Kept)> _fieldsKept = new();

	private const int FieldsKept = 3;

	/// <summary>The fields just made kept for their colours.</summary>
	private void KeepFields()
	{
		if (_fields is null)
		{
			return;
		}
		_fieldsKept.RemoveAll(k => k.Colours.AsSpan().SequenceEqual(_fieldColours));
		_fieldsKept.Insert(0, (_fieldColours, _fields.KeepColours()));
		if (_fieldsKept.Count > FieldsKept)
		{
			_fieldsKept.RemoveAt(_fieldsKept.Count - 1);
		}
	}

	/// <summary>
	/// The fields' colours followed at the end of the frame, once: a mode's way is shown and its colours given in the same
	/// frame, in either order, and followed between the two the fields would be made for the last mode's colours - and
	/// hidden while made again, a moment without borders on switching to the political map.
	/// </summary>
	private void QueueFollowFields()
	{
		if (_followQueued)
		{
			return;
		}
		_followQueued = true;
		Callable.From(() =>
		{
			_followQueued = false;
			if (IsInstanceValid(this))
			{
				FollowFieldColours();
			}
		}).CallDeferred();
	}

	/// <summary>
	/// The borders between colours made again where the map's colours changed - on a worker, one run at a time, the
	/// last change followed once a run is done.
	/// </summary>
	private void FollowFieldColours()
	{
		// Only for a way that reads them: the terrain mode's colours are every province's own, and followed they would
		// be stale borders on the next political map.
		if (_fields is null || !WayAsksFields(_shownWay))
		{
			return;
		}
		uint[] colours = FieldColours();
		if (colours.AsSpan().SequenceEqual(_fieldColours))
		{
			if (_fieldTask is null && !_fieldsFresh)
			{
				SetFieldsFresh(true);
			}
			return;
		}
		// A mode's colours just shown - many provinces changed at once - hide the lines until made again; a few
		// provinces changing hands, as in a war's day, keep them drawn meanwhile, the change shown a moment late.
		if (_fieldsFresh && Changed(colours, _fieldColours) > colours.Length / 50)
		{
			SetFieldsFresh(false);
		}
		if (_fieldTask is not null)
		{
			_fieldAgain = true;
			return;
		}
		// Colours made before: their fields put back at once.
		foreach ((uint[] keptColours, CMapKeptColours kept) in _fieldsKept)
		{
			if (keptColours.AsSpan().SequenceEqual(colours))
			{
				_fieldColours = keptColours;
				_fields.PutBackColours(kept);
				if (_fieldTexture is not null)
				{
					using Image back = Picture(_fields);
					_fieldTexture.Update(back);
				}
				SetFieldsFresh(true);
				return;
			}
		}
		_fieldColours = colours;
		CMapDistanceFields fields = _fields;
		_fieldTask = Task.Run(() =>
		{
			fields.SetColours(colours);
			_fieldsMade = Picture(fields);
		});
		_fieldTask.ContinueWith(_ => Callable.From(FieldsDone).CallDeferred());
	}

	/// <summary>
	/// On the main thread: the run's fields handed to the texture - made, and given to every material that waited for
	/// it, the first time - and the colours followed again if they moved on.
	/// </summary>
	private void FieldsDone()
	{
		Task? task = _fieldTask;
		_fieldTask = null;
		using Image? made = _fieldsMade;
		_fieldsMade = null;
		if (!IsInstanceValid(this))
		{
			return;
		}
		if (task is { IsFaulted: true })
		{
			GD.PushError($"Map fields: {task.Exception?.GetBaseException().Message}");
		}
		else if (_fields is not null && made is not null)
		{
			if (_fieldTexture is null)
			{
				_fieldTexture = ImageTexture.CreateFromImage(made);
				if (_reliefBytes is { } relief)
				{
					_relief = ImageTexture.CreateFromImage(Image.CreateFromData(_reliefWidth, _reliefHeight, false, Image.Format.R8, relief));
					_reliefBytes = null;
				}
				if (_provinceIdsMade is { } ids)
				{
					_provinceIds = ImageTexture.CreateFromImage(ids);
					ids.Dispose();
					_provinceIdsMade = null;
				}
				foreach ((ShaderMaterial material, CGodotShader?[] translations) in _fieldWaiting)
				{
					SetTexture(material, translations, FieldTexture, _fieldTexture);
					SetTexture(material, translations, ReliefTexture, _relief ?? _reliefStandIn);
					SetTexture(material, translations, ProvinceIdTexture, _provinceIds ?? _provinceIdStandIn);
				}
				_fieldWaiting.Clear();
			}
			else
			{
				_fieldTexture.Update(made);
			}
		}
		if (task is { IsFaulted: false } && _fields is not null)
		{
			KeepFields();
		}
		if (_fieldAgain || _fields is not null)
		{
			_fieldAgain = false;
			FollowFieldColours();
		}
	}
}
