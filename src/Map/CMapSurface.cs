using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Shaders;
using OpenHOI3.Gfx;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Map;

namespace OpenHOI3.Map;

/// <summary>
/// The map's surface drawn as the original draws it: the land and the beaches tile by tile from the install's quad cache,
/// the sea as three map-sized quads, each through the install's own effect file - terrain_2_0.fx, water.fx - translated to a
/// Godot shader, its technique picked as the original picks it and every parameter and texture set by the effect's own
/// names, under the original's camera made to agree with the 2D view laid over it. See <c>docs/mechanics/mapdraw.md</c>.
/// </summary>
public partial class CMapSurface : Node3D
{
	public const string TerrainFile = "terrain_2_0.fx";
	public const string WaterFile = "water.fx";

	/// <summary>The original's generated textures' sizes [exe].</summary>
	private const int LookupSize = 256;
	private const int RasterSize = 1024;

	/// <summary>The sea's colour off any province [exe].</summary>
	private const uint OffProvince = 0x80808080;

	/// <summary>
	/// The land's and the beaches' view and projection, one for every tile: Godot's global uniforms, under these names
	/// (<c>shaders.md</c>, section 3.11).
	/// </summary>
	private const string SharedView = "fx_map_view";
	private const string SharedProjection = "fx_map_projection";

	/// <summary>The rivers' and the surf's clock, set once a frame for every material that reads it.</summary>
	private const string SharedTime = "fx_map_time";

	private static readonly Dictionary<string, string> Shared = new()
	{
		["ViewMatrix"] = SharedView,
		["ProjectionMatrix"] = SharedProjection,
		// Ours: the clock, for a land effect that reads it by this name - an enhanced mod's selected province pulsing.
		["OpenhoiTime"] = SharedTime,
		["OpenhoiSun"] = SharedSun,
		["OpenhoiGlobe"] = SharedGlobe,
		["OpenhoiPolitical"] = SharedPolitical,
		[LightShareName] = SharedLight,
	};

	/// <summary>
	/// Ours, for an enhanced mod's map look: 1 while the political map mode is shown and 0 in every other, so that an effect
	/// can keep a look of its own to the owners' colours (mapdraw.md, section 9).
	/// </summary>
	private const string SharedPolitical = "fx_map_political";

	/// <summary>Whether the political map mode is shown, handed to every effect that reads <c>OpenhoiPolitical</c>.</summary>
	public bool PoliticalShown
	{
		set
		{
			RegisterShared();
			RenderingServer.GlobalShaderParameterSet(SharedPolitical, value ? 1f : 0f);
			_politicalShown = value;
			if (_camera is { } camera)
			{
				ApplyBorderHeight(camera.Height);
			}
		}
	}

	private bool _politicalShown = true;

	/// <summary>
	/// Whether the land borders are drawn: under the height that shows them, and not on the political map where the mod's look
	/// says its effect files leave them clear there (<see cref="CMapLook.PoliticalBorders"/>) - half of all the map drew,
	/// for nothing (<c>docs/performance.md</c>, section 63). They are left out by the camera's mask, so a change of map mode
	/// makes and moves nothing.
	/// </summary>
	private bool BordersDrawn(float height) =>
		height < BorderCutoff && !(_politicalShown && !_gui.MapLook.PoliticalBorders && KnowledgeInAlpha);

	private static readonly Dictionary<string, string> TimedShared = new(Shared) { ["vTime"] = SharedTime };

	private CMap _map = null!;
	private CGuiContext _gui = null!;
	private IReadOnlyList<CQuadTile> _tiles = null!;
	private Content.Map.CMapCache _cache = null!;
	private int _columns;

	/// <summary>Each tile's land and beaches, and the copy of the map its world matrix was last set for.</summary>
	private readonly List<CSurfaceTile> _parts = new();

	/// <summary>The sea's quads, one for each way of drawing it.</summary>
	private readonly List<MeshInstance3D> _seas = new();

	/// <summary>
	/// The tiles' meshes hidden where the camera does not see them - every one drawn with <c>--nocull</c>, the developer's
	/// switch for setting the two beside each other.
	/// </summary>
	private readonly CMapCulling _culling = new() { Enabled = !CSession.UserArguments().Contains("--nocull") };

	/// <summary>The developer's <c>--stillwater</c>: the water's, the rivers' and the surf's clock held at nought.</summary>
	private static readonly bool StillWater = CSession.UserArguments().Contains("--stillwater");

	private readonly Dictionary<string, Texture2D?> _files = new(StringComparer.OrdinalIgnoreCase);
	private readonly Image _lookup0 = Image.CreateEmpty(LookupSize, LookupSize, false, Image.Format.Rgba8);
	private readonly Image _lookup1 = Image.CreateEmpty(LookupSize, LookupSize, false, Image.Format.Rgba8);
	private readonly Image _sea0 = Image.CreateEmpty(RasterSize, RasterSize, false, Image.Format.Rgba8);
	private readonly Image _sea1 = Image.CreateEmpty(RasterSize, RasterSize, false, Image.Format.Rgba8);
	private readonly Image _fog = Image.CreateEmpty(RasterSize, RasterSize, false, Image.Format.L8);
	private ImageTexture _lookup0Texture = null!;
	private ImageTexture _lookup1Texture = null!;
	private ImageTexture _sea0Texture = null!;
	private ImageTexture _sea1Texture = null!;
	private ImageTexture _fogTexture = null!;

	private int _style = 2;
	private int _level;
	private bool _simpleWater;
	private CMapSurfaceCamera? _camera;
	private Vector2 _screen;
	private double _clock;


	/// <summary>The land borders' corner cache, whose bytes the map view works out again; null where the install has none.</summary>
	private Content.Map.CBorderCache? _corners;

	/// <summary>Has to be called before the node enters the tree.</summary>
	/// <param name="waves">settings.txt's <c>waves</c>: whether the surf is made at all, as the original makes its meshes only then.</param>
	/// <param name="trees">settings.txt's <c>renderTrees</c>: whether the trees are planted, as the original plants them only then.</param>
	public void Setup(CMap map, CGuiContext gui, Content.Map.CMapCache cache, IReadOnlyList<CQuadTile> tiles, int columns,
		bool simpleWater, bool waves, bool trees, Content.Map.CBorderCache? corners = null)
	{
		_plantTrees = trees;
		_cache = cache;
		_corners = corners;
		_map = map;
		_gui = gui;
		_tiles = tiles;
		_columns = columns;
		_simpleWater = simpleWater;
		_waves = waves;
	}

	private bool _waves;

	public override void _Ready()
	{
		Name = "Surface";
		// Godot draws 3D only through a current camera; the effects place everything themselves, so it stands anywhere.
		// The original clears its frame to mid-grey before the scene (FINDINGS-mapdraw.md, C.1), and what a blended beach lets
		// through is that grey, the sea being drawn after it.
		_camera3D = new Camera3D
		{
			Name = "Camera",
			Current = true,
			Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0x808080FF) },
			CullMask = BaseLayer,
		};
		AddChild(_camera3D);
		RegisterShared();
		_lookup0Texture = ImageTexture.CreateFromImage(_lookup0);
		_lookup1Texture = ImageTexture.CreateFromImage(_lookup1);
		_selectionTexture = ImageTexture.CreateFromImage(_selectionImage);
		_sea0Texture = ImageTexture.CreateFromImage(_sea0);
		_sea1Texture = ImageTexture.CreateFromImage(_sea1);
		_fogTexture = ImageTexture.CreateFromImage(_fog);
		_borderLookupTexture = ImageTexture.CreateFromImage(_borderLookup);
		AddChild(_borders);
		AddChild(_waterBorders);
		AddChild(_rivers);
		AddChild(_surf);
		BuildLand();
		BuildSea();
		BuildWaterBorders();
		BuildRivers();
		BuildSurf();
		AddChild(_trees);
		PlantTrees();
		AddChild(_overlays);
		AddPlanView();
		Shader? border = Terrain(BorderTechnique, BorderStates).Shader;
		foreach (CSurfaceTile part in _parts)
		{
			if (part.Border is { } material)
			{
				material.Shader = border;
			}
			SetBorderTile(part);
		}
		// The land's way is made at the camera's first place, the height deciding which.
	}

	/// <summary>The global uniforms the shared parameters are, registered once for the process before any shader names them.</summary>
	private static void RegisterShared()
	{
		// Godot's list of them is the editor's alone, so the process remembers that it has registered them.
		if (_registered)
		{
			return;
		}
		_registered = true;
		foreach (string name in new[] { SharedView, SharedProjection })
		{
			RenderingServer.GlobalShaderParameterAdd(name, RenderingServer.GlobalShaderParameterType.Mat4, Projection.Identity);
		}
		RenderingServer.GlobalShaderParameterAdd(SharedTime, RenderingServer.GlobalShaderParameterType.Float, 0f);
		RenderingServer.GlobalShaderParameterAdd(SharedSun, RenderingServer.GlobalShaderParameterType.Vec4, Vector4.Zero);
		RenderingServer.GlobalShaderParameterAdd(SharedGlobe, RenderingServer.GlobalShaderParameterType.Vec4, new Vector4(0, 0, 1, 1));
		RenderingServer.GlobalShaderParameterAdd(SharedPolitical, RenderingServer.GlobalShaderParameterType.Float, 1f);
		RenderingServer.GlobalShaderParameterAdd(SharedLight, RenderingServer.GlobalShaderParameterType.Float, 1f);
	}

	/// <summary>
	/// Ours, for an enhanced mod's day and night (<c>docs/mechanics/mapdraw.md</c>, section 9): the sun - the longitude it
	/// is overhead at and its declination, in degrees, and how much of the night to draw - and where the map's longitudes
	/// and latitudes are, as shares of its width and height: Greenwich's column, the equator's row counted from the south,
	/// a degree across and up.
	/// </summary>
	private const string SharedSun = "fx_map_sun";
	private const string SharedGlobe = "fx_map_globe";

	/// <summary>The globe last given, which an off-screen view hands its effects too (CMapSurfaceMirrors).</summary>
	private Vector4 _globe = new(0, 0, 1, 1);

	/// <summary>The sun and the globe given to every effect that reads them; the sea's material is given them as well.</summary>
	public void SetSun(Vector4 sun, Vector4 globe)
	{
		_globe = globe;
		RenderingServer.GlobalShaderParameterSet(SharedSun, sun);
		RenderingServer.GlobalShaderParameterSet(SharedGlobe, globe);
		foreach ((ShaderMaterial material, CGodotShader?[] translations, _) in _seaWays.Values)
		{
			Set(material, translations, "OpenhoiSun", sun);
			Set(material, translations, "OpenhoiGlobe", globe);
		}
	}

	/// <summary>The lights of the land at night (<see cref="CNightLights"/>), given to the land effects as OpenhoiLights.</summary>
	public void SetNightLights(byte[] lights, int width, int height)
	{
		Image image = Image.CreateFromData(width, height, false, Image.Format.R8, lights);
		if (_lights is null || _lights.GetWidth() != width || _lights.GetHeight() != height)
		{
			_lights = ImageTexture.CreateFromImage(image);
			for (int way = 0; way < CSurfaceTile.Ways; way++)
			{
				if (_wayTranslations[way] is not { } translations)
				{
					continue;
				}
				foreach (CSurfaceTile part in _parts)
				{
					foreach (ShaderMaterial material in part.Materials(way))
					{
						SetTexture(material, translations, LightsTexture, _lights);
					}
				}
			}
			return;
		}
		_lights.Update(image);
	}

	private ImageTexture? _lights;

	/// <summary>The lights' texture's name in an effect file.</summary>
	public const string LightsTexture = "OpenhoiLights";

	private static bool _registered;

	// ---------------------------------------------------------------------------------------------------------- techniques

	/// <summary>
	/// The map's style - which technique the land takes, Graphical in style 0 (the Terrain and Weather modes) - as the map
	/// mode sets it (<c>reversing/findings/FINDINGS-farmap.md</c>, A.3).
	/// </summary>
	public int Style
	{
		get => _style;
		set
		{
			if (_style != value)
			{
				_style = value;
				if (IsInsideTree())
				{
					ShowTechniques();
					ApplyTrees();
				}
			}
		}
	}

	/// <summary>
	/// Whether the far view's ways are drawn: above <c>terrain_sheet_heights</c>' first height, unless the mod's map look
	/// has the near view's at every height (mapdraw.md, section 9).
	/// </summary>
	private bool Far => _level > 0 && !NearAlone;

	/// <summary>
	/// Whether the far view's ways and seas are never drawn under the look there is, and so not made ahead of a use: a way is some 2,700
	/// instances with materials of their own, 48 MB of the engine's and a quarter of a second. A look that has them drawn makes them as it comes
	/// (<see cref="ShowTechniques"/>).
	/// </summary>
	private bool NearAlone => _gui.MapLook.NearAtEveryHeight;

	/// <summary>The height under which the land borders are drawn: default.map's, or the mod's map look's.</summary>
	private float BorderCutoff => _gui.MapLook.BorderCutoff ?? _map.BorderCutoff;

	/// <summary>
	/// The player's <c>simpleWater</c>: the sea drawn by water.fx's simple techniques, a flat colour, where on, and by the near
	/// and far ones otherwise. Changed by the game options' Apply, it shows on the next frame, as the original's does; the
	/// techniques it wants are made then, and the rest of its set made ahead as at the start.
	/// </summary>
	public bool SimpleWater
	{
		get => _simpleWater;
		set
		{
			if (_simpleWater == value)
			{
				return;
			}
			_simpleWater = value;
			if (IsInsideTree())
			{
				ShowTechniques();
				_prepareIn = PrepareGap;
			}
		}
	}

	/// <summary>
	/// The four ways the land and the beaches are drawn (<c>FINDINGS-mapdraw.md</c>, A.2): style 0 Graphical at every height,
	/// any other style General near and General_Low far; colormap.dds in style 0 and the political one otherwise; the noise
	/// and the near sheet near, the overlay and the far sheet far [exe].
	/// </summary>
	private static (string Land, string Beach, bool Far, bool Political) Way(int way) => way switch
	{
		0 => ("TerrainShader_Graphical", "BeachShader_Graphical", false, false),
		1 => ("TerrainShader_Graphical", "BeachShader_Graphical", true, false),
		2 => ("TerrainShader_General", "BeachShader_General", false, true),
		_ => ("TerrainShader_General_Low", "BeachShader_General_Low", true, true),
	};

	private int CurrentWay => (_style == 0 ? 0 : 2) + (Far ? 1 : 0);

	/// <summary>Each way's instances under a node of their own, and the translations its materials were set through.</summary>
	private readonly Node3D?[] _wayNodes = new Node3D?[CSurfaceTile.Ways];
	private readonly CGodotShader?[][] _wayTranslations = new CGodotShader?[CSurfaceTile.Ways][];
	private int _shownWay = -1;

	private string WaterTechnique
	{
		get
		{
			string technique = _simpleWater ? "WaterSimple" : Far ? "WaterFar" : "WaterNear";
			return _style is 16 or 18 or 19 ? technique + "Color" : technique;
		}
	}

	/// <summary>The device's states around each draw, as the original's scene sets them (<c>FINDINGS-mapdraw.md</c>, C.1-C.2).</summary>
	// The land untested: the alpha test at the scene's start is the unit layers' last write, off, and an alpha-tested land
	// would drop every province of a colour under 0.7 alpha - the air and naval modes' land whole (mapdraw.md, section 4).
	private static readonly Dictionary<string, string> LandStates = Baseline(("ALPHABLENDENABLE", "0"), ("SRCBLEND", "ONE"), ("DESTBLEND", "ZERO"),
		("ALPHATESTENABLE", "0"));
	private static readonly Dictionary<string, string> BeachStates = Baseline(("ALPHABLENDENABLE", "1"), ("SRCBLEND", "SRCALPHA"), ("DESTBLEND", "ZERO"));
	private static readonly Dictionary<string, string> WaterStates = Baseline(("ALPHABLENDENABLE", "1"), ("SRCBLEND", "SRCALPHA"), ("DESTBLEND", "INVSRCALPHA"), ("ZENABLE", "1"));

	private static Dictionary<string, string> Baseline(params (string Name, string Value)[] states)
	{
		// The engine's baseline after every device creation [exe].
		var baseline = new Dictionary<string, string>
		{
			["ALPHATESTENABLE"] = "1", ["ALPHAREF"] = "8", ["ALPHAFUNC"] = "GREATEREQUAL", ["ZENABLE"] = "1", ["ZWRITEENABLE"] = "1",
		};
		foreach ((string name, string value) in states)
		{
			baseline[name] = value;
		}
		return baseline;
	}

	private (Shader? Shader, CGodotShader? Translation) Terrain(string technique, Dictionary<string, string> states)
	{
		return _gui.Effects.Get(TerrainFile, technique, EShaderTarget.Spatial, device: states, shared: Shared);
	}

	/// <summary>
	/// The way the style and the height want shown, made first where it never was, and the others hidden; the sea's one
	/// material given its technique. *Ours*: giving 2,700 materials another shader at a change of height made the rendering
	/// device build each one's state again, a frame of 140 ms at every crossing of 500; a way once made keeps its materials,
	/// so a crossing shows one node and hides another.
	/// </summary>
	private void ShowTechniques()
	{
		if (_camera is null)
		{
			return;
		}
		int way = CurrentWay;
		MakeWay(way);
		// The same style's other height made with it, so that the first crossing of 500 does not make 2,700 materials. They
		// are not drawn ahead of their use: drawing a way under the one shown flickered, and saved a first zoom inwards only
		// some 15 ms.
		if (!NearAlone && _wayNodes[way ^ 1] is null)
		{
			MakeWay(way ^ 1);
		}
		_shownWay = way;
		// The sea likewise: its technique's own material, the other height's made with it.
		string sea = WaterTechnique;
		MakeSea(sea);
		string otherSea = sea.Contains("Near") ? sea.Replace("Near", "Far") : sea.Replace("Far", "Near");
		if (!NearAlone && otherSea != sea && !_seaWays.ContainsKey(otherSea))
		{
			MakeSea(otherSea);
		}
		_shownSea = sea;
		ApplyCullMask();
		// The fields follow the colours of a way that reads them (CMapSurfaceFields).
		QueueFollowFields();
	}

	private string? _shownSea;

	/// <summary>
	/// The render layers: everything always drawn on the first, each way's land and beaches on one of its own, the land
	/// borders on another. *Ours*: what is shown is chosen by the camera's cull mask and not by hiding instances - showing or
	/// hiding a few thousand instances cost the rendering server some 120 ms at every crossing of 500, where a mask is one
	/// call and no instance changes.
	/// </summary>
	private const uint BaseLayer = 1u;
	private const uint BorderLayer = 1u << 5;

	/// <summary>The surf's two techniques, one under the first of terrain_sheet_heights and one above, after the sea's six.</summary>
	private const uint SurfNearLayer = 1u << 12;
	private const uint SurfFarLayer = 1u << 13;

	/// <summary>The trees, drawn only under height 100 in the terrain and weather modes.</summary>
	private const uint TreeLayer = 1u << 14;

	private static uint WayLayer(int way) => 1u << (1 + way);

	private Camera3D _camera3D = null!;
	private bool _bordersShown;

	private void ApplyCullMask()
	{
		uint Sea(string? technique) => technique is not null && _seaWays.TryGetValue(technique, out var sea) ? sea.Layer : 0;
		_camera3D.CullMask = BaseLayer | (_shownWay >= 0 ? WayLayer(_shownWay) : 0) | (_bordersShown ? BorderLayer : 0) | Sea(_shownSea)
			| (Far ? SurfFarLayer : SurfNearLayer) | (_treesShown ? TreeLayer : 0) | (_tintShown ? TintLayer : 0);
		// What is now shown placed where the camera wants it: a tile is moved to its copy of the map only when drawn.
		PlaceTiles(every: false);
	}

	/// <summary>
	/// The frames before the first way or sea not yet made is made, and between one and the next: so that the first choice of
	/// a map mode drawn another way - every mode but terrain and weather draws the land by the General techniques, the air and
	/// naval modes the sea by the Color ones - does not stall on some 2,700 materials. They are made and not drawn: drawing
	/// each under the one shown to warm it flickered the map six times as a game began, and made a first switch no faster.
	/// *Ours.*
	/// </summary>
	private const int PrepareGap = 15;
	private int _prepareIn = 2 * PrepareGap;

	/// <summary>
	/// Whether the ways and seas are not made a frame at a time for now: while a mod's animated main menu stands over the
	/// map, whose frames each making would stop for some 400 ms (<c>docs/mechanics/frontendlook.md</c>, section 4.4).
	/// <see cref="PrepareNow"/>, the loading screen's step, makes them whatever this says.
	/// </summary>
	public bool PrepareHeld { get; set; }

	/// <summary>
	/// The loading screen's step: the next way or sea technique nothing has made yet, made now rather than in play, so that
	/// no first choice of a map mode stops the map (<c>docs/mechanics/loadingscreen.md</c>). Answers false once all are made.
	/// </summary>
	public bool PrepareNow()
	{
		return _camera is not null && PrepareNext();
	}

	/// <summary>Makes the first way, then the first sea technique, then the tint where a game may want it, that nothing has made yet; nothing once all are.</summary>
	private bool PrepareNext()
	{
		for (int way = 0; way < CSurfaceTile.Ways; way++)
		{
			if (_wayNodes[way] is null && !(NearAlone && Way(way).Far))
			{
				MakeWay(way);
				return true;
			}
		}
		string[] seas = _simpleWater
			? new[] { "WaterSimple", "WaterSimpleColor" }
			: NearAlone ? new[] { "WaterNear", "WaterNearColor" }
			: new[] { "WaterNear", "WaterFar", "WaterNearColor", "WaterFarColor" };
		foreach (string sea in seas)
		{
			if (!_seaWays.ContainsKey(sea))
			{
				MakeSea(sea);
				return true;
			}
		}
		if (PreparesTint && _tintNode is null)
		{
			MakeTint();
			return true;
		}
		_prepareIn = int.MaxValue;
		return false;
	}

	/// <summary>A way's materials and instances, one of each for every tile's land and beaches, set as the way draws them.</summary>
	private void MakeWay(int way)
	{
		if (_wayNodes[way] is not null)
		{
			return;
		}
		(string landTechnique, string beachTechnique, _, _) = Way(way);
		var land = Terrain(landTechnique, LandStates);
		var beach = Terrain(beachTechnique, BeachStates);
		CGodotShader?[] translations = { land.Translation, beach.Translation };
		_wayTranslations[way] = translations;
		var node = new Node3D { Name = $"Way{way}" };
		AddChild(node);
		_wayNodes[way] = node;
		foreach (CSurfaceTile part in _parts)
		{
			var landMaterial = new ShaderMaterial { Shader = land.Shader };
			part.Land[way] = landMaterial;
			MeshInstance3D landInstance = Instance($"Land{part.Tile.Index}", part.LandMesh, landMaterial, WayLayer(way));
			part.LandInstances[way] = landInstance;
			node.AddChild(landInstance);
			_culling.AddTile(landInstance, part.Tile.Middle(_columns), part.Tile.LandPositions, 2);
			if (part.BeachMesh is { } beachMesh)
			{
				var beachMaterial = new ShaderMaterial { Shader = beach.Shader };
				part.Beach[way] = beachMaterial;
				MeshInstance3D beachInstance = Instance($"Beach{part.Tile.Index}", beachMesh, beachMaterial, WayLayer(way));
				part.BeachInstances[way] = beachInstance;
				node.AddChild(beachInstance);
				_culling.AddTile(beachInstance, part.Tile.Middle(_columns), part.Tile.BeachPositions, 2);
			}
			SetWayMaterials(part, way, translations);
		}
	}

	/// <summary>A tile's materials of a way given the tile's parameters and the way's pictures.</summary>
	private void SetWayMaterials(CSurfaceTile part, int way, CGodotShader?[] translations)
	{
		(_, _, bool far, bool political) = Way(way);
		Texture2D? colourMap = File(political ? "colormap_political.dds" : "colormap.dds");
		Texture2D? overlay = far ? File("map_overlay_tile.dds") : File("noise_test2.dds");
		Texture2D? sheet = far ? File("texturesheet2.tga") : File("texturesheet.tga");
		// SetTile gives the world matrix at the tile's present shift.
		part.Placed[way] = part.Shift;
		foreach (ShaderMaterial material in part.Materials(way))
		{
			SetTile(part, material, translations);
			SetTexture(material, translations, "tex4", colourMap);
			SetTexture(material, translations, "tex5", overlay);
			SetTexture(material, translations, "tex6", sheet);
			// Ours: the map of every province's colour, which the sea's techniques are given as color0, for a land effect
			// that asks for it by this name - an enhanced mod's map colours, to know how near a border each point is
			// (shaders.md, section 2). No file of the original's names it.
			SetTexture(material, translations, "OpenhoiCountryMap", _sea0Texture);
			SetFigures(material, translations, FiguresGiven);
			// And the map's distance fields, where the effect reads them (CMapSurfaceFields), and which provinces are selected.
			BindFields(material, translations, water: false);
			SetTexture(material, translations, "OpenhoiSelection", _selectionTexture);
			if (_lights is not null)
			{
				SetTexture(material, translations, LightsTexture, _lights);
			}
			if (Names(translations, FrontsTexture, texture: true).Length > 0)
			{
				SetTexture(material, translations, FrontsTexture, Fronts());
			}
			foreach (string light in new[] { LightTexture, LightOfTexture })
			{
				if (Names(translations, light, texture: true).Length > 0)
				{
					SetTexture(material, translations, light, LightTextureOf(light));
				}
			}
			// And any other texture of a land effect named Openhoi... is given the picture of map/terrain its annotation
			// names - a picture the original's political ways are not given, such as the colour map without its shading.
			foreach (CShaderTexture asked in translations.SelectMany(t => t?.Textures ?? Array.Empty<CShaderTexture>()))
			{
				if (asked.Texture is { } named && named.StartsWith("Openhoi", StringComparison.Ordinal) && named != "OpenhoiCountryMap"
					&& named != FieldTexture && named != "OpenhoiSelection" && named != ReliefTexture && named != LightsTexture
					&& named != ProvinceIdTexture
					&& named != FrontsTexture && named != LightTexture && named != LightOfTexture
					&& asked.File is { } file)
				{
					SetTexture(material, translations, named, File(file));
				}
			}
		}
	}

	// ------------------------------------------------------------------------------------------------------- parameters

	/// <summary>An effect's parameter on a material by every name the given translations have for it.</summary>
	private void Set(ShaderMaterial material, CGodotShader?[] translations, string fxName, Variant value)
	{
		foreach (StringName name in Names(translations, fxName, texture: false))
		{
			material.SetShaderParameter(name, value);
		}
	}

	/// <summary>An effect's texture on a material, for every sampler of the given translations that reads it.</summary>
	private void SetTexture(ShaderMaterial material, CGodotShader?[] translations, string texture, Texture2D? value)
	{
		if (value is null)
		{
			return;
		}
		foreach (StringName name in Names(translations, texture, texture: true))
		{
			material.SetShaderParameter(name, value);
		}
	}

	/// <summary>
	/// The shaders' names for an effect's parameter or texture across a set of translations, worked out once and kept as the
	/// engine's names: a name handed over as a string is made into one at every call, and the tiles' world matrices, set as
	/// they pass half the world away, made some thousands a second of a scroll at the camera's highest.
	/// </summary>
	private StringName[] Names(CGodotShader?[] translations, string fxName, bool texture)
	{
		// Keyed by the translations themselves, not the array holding them: callers make a new array each frame, and a key
		// by the array's reference never matched again, so the cache grew by every arrow's entries every frame.
		if (!_names.TryGetValue((translations, fxName, texture), out StringName[]? names))
		{
			string[] found = texture
				? translations.SelectMany(t => t?.Textures ?? Array.Empty<CShaderTexture>())
					.Where(t => string.Equals(t.Texture, fxName, StringComparison.Ordinal)).Select(t => t.Name).Distinct().ToArray()
				: translations.SelectMany(t => t?.Uniforms ?? Array.Empty<CShaderUniform>())
					.Where(u => u.FxName == fxName && !u.Shared).Select(u => u.Name).Distinct().ToArray();
			names = Array.ConvertAll(found, name => new StringName(name));
			// A copy of the array kept as the key, so that a caller's array changed later does not change the key.
			_names[((CGodotShader?[])translations.Clone(), fxName, texture)] = names;
		}
		return names;
	}

	/// <summary>
	/// Kept by which translations, name and kind are asked for, not by the array they come in
	/// (<see cref="CTranslationSetComparer"/>): the battle plans hand over an array made for the call, and by the array
	/// every frame's asking was a new entry that held a name of the engine's for good.
	/// </summary>
	private readonly Dictionary<(CGodotShader?[] Translations, string FxName, bool Texture), StringName[]> _names =
		new(CTranslationSetComparer.Instance);

	/// <summary>A D3DX row-major matrix as the translation takes it: each row a column of Godot's (<c>shaders.md</c>, 3.3).</summary>
	private static Projection Matrix(float[] m)
	{
		return new Projection(
			new Vector4(m[0], m[1], m[2], m[3]),
			new Vector4(m[4], m[5], m[6], m[7]),
			new Vector4(m[8], m[9], m[10], m[11]),
			new Vector4(m[12], m[13], m[14], m[15]));
	}

	private Texture2D? File(string name)
	{
		if (!_files.TryGetValue(name, out Texture2D? texture))
		{
			texture = _gui.Textures.LoadFromGamePath("map/terrain/" + name);
			_files[name] = texture;
		}
		return texture;
	}

	/// <summary>
	/// What terrain_2_0.fx is fed for a tile that is the tile's own (<c>FINDINGS-mapdraw.md</c>, A.2): the colour map's size
	/// twice - the texture kept at the picture's own size, ours - the map's, the tile's, its terrain-index rectangle and
	/// picture, its middle, and the textures every tile shares whatever the height and the style. The beaches set no tex3,
	/// tex5 or tex7 of their own in the original and keep the land's, which are these.
	/// </summary>
	private void SetTile(CSurfaceTile part, ShaderMaterial material, CGodotShader?[] translations)
	{
		CQuadTile tile = part.Tile;
		Texture2D? plain = File("colormap.dds");
		float width = plain?.GetWidth() ?? 1;
		float height = plain?.GetHeight() ?? 1;
		(int x, int y, int w, int h) = tile.LandRectangle(_columns);
		(int midX, int midY) = tile.Middle(_columns);
		Texture2D? index = GroundOf(tile.Index);
		{
			Set(material, translations, "ColorMapWidth", width);
			Set(material, translations, "ColorMapHeight", height);
			Set(material, translations, "ColorMapTextureWidth", width);
			Set(material, translations, "ColorMapTextureHeight", height);
			Set(material, translations, "MapWidth", (float)_map.Width);
			Set(material, translations, "MapHeight", (float)_map.Height);
			Set(material, translations, "BorderWidth", (float)CQuadTile.Size);
			Set(material, translations, "BorderHeight", (float)CQuadTile.Size);
			Set(material, translations, "TerrainIndexOffsetX", (float)(x - 2));
			Set(material, translations, "TerrainIndexOffsetY", (float)(y - 2));
			Set(material, translations, "TerrainIndexSizeX", (float)(w + 4));
			Set(material, translations, "TerrainIndexSizeY", (float)(h + 4));
			Set(material, translations, "AbsoluteWorldMatrix", Matrix(CD3DMatrix.Translation(midX, 0, midY)));
			Set(material, translations, "WorldMatrix", Matrix(CD3DMatrix.Translation(midX + part.Shift, 0, midY)));
			SetTexture(material, translations, "tex0", File("base.dds"));
			SetTexture(material, translations, "tex1", index);
			SetTexture(material, translations, "tex2", _lookup0Texture);
			SetTexture(material, translations, "tex3", _lookup1Texture);
			SetTexture(material, translations, "tex7", File("stripes.dds"));
		}
	}

	// ----------------------------------------------------------------------------------------------------------- camera

	/// <summary>How long the camera has stood still: since the view was last made again.</summary>
	private readonly System.Diagnostics.Stopwatch _stillSince = System.Diagnostics.Stopwatch.StartNew();

	/// <summary>
	/// The 2D view's middle, zoom and the screen: the camera made again where any has changed. The view folds its camera back
	/// onto the map as it crosses the seam; the surface's runs on a lap east or west instead (<see cref="CMapSurfaceCamera.Lap"/>),
	/// so that a tile is given another copy of the map only as it passes half the world away, as when the camera moves
	/// anywhere else - a fold that moved every tile at once held its frame some 40 ms.
	/// </summary>
	public void SetView(Vector2 centre, float zoom, Vector2 screen, float tilt = 0f, float turn = 0f)
	{
		int lap = CMapSurfaceCamera.LapAfter(_camera, centre.X, _map.Width, zoom);
		if (_camera is { } last && last.Lap == lap && last.FoldedX == centre.X - 0.5f && last.Z == _map.Height - 0.5f - centre.Y
			&& Mathf.IsEqualApprox(last.Height, screen.Y / zoom / (2f * Mathf.Tan(CMapSurfaceCamera.FieldOfView / 2f)))
			&& _screen == screen && last.Tilt == Math.Clamp(tilt, 0f, CMapSurfaceCamera.MostTilt)
			&& last.Turn == Math.Clamp(turn, -CMapSurfaceCamera.MostTurn, CMapSurfaceCamera.MostTurn))
		{
			// Standing still, a camera far out is set back on the map, where its frame of giving every tile its copy again
			// shows nothing moving (CMapSurfaceCamera.RestLaps).
			lap = CMapSurfaceCamera.LapAtRest(lap, _stillSince.Elapsed.TotalMilliseconds);
			if (lap == last.Lap)
			{
				return;
			}
		}
		_stillSince.Restart();
		_screen = screen;
		_camera = new CMapSurfaceCamera(new System.Numerics.Vector2(centre.X, centre.Y), zoom,
			new System.Numerics.Vector2(screen.X, screen.Y), _map.Width, _map.Height, lap, tilt, turn);
		if (IsInsideTree())
		{
			ApplyView();
		}
	}

	/// <summary>
	/// The camera given to the effects: the shared view and projection, a tile's world matrix only where it has crossed
	/// the seam and is drawn (<see cref="PlaceTiles"/>), the sea's own two, and the techniques and their textures where the
	/// height has crossed a threshold.
	/// </summary>
	private void ApplyView()
	{
		if (_camera is null)
		{
			return;
		}
		int level = _map.Level(_camera.Height);
		if (level != _level || _shownWay < 0)
		{
			_level = level;
			ShowTechniques();
		}
		RenderingServer.GlobalShaderParameterSet(SharedView, Matrix(_camera.ViewAt));
		RenderingServer.GlobalShaderParameterSet(SharedProjection, Matrix(_camera.Projection));
		foreach (CSurfaceTile part in _parts)
		{
			part.Shift = _camera.Shift(part.Tile.Middle(_columns).X);
		}
		ApplyTintView();
		ApplyHatchView();
		ApplyBorderHeight(_camera.Height);
		ApplyWaterBorderView(_camera);
		ApplyCopies(_camera);
		_culling.Apply(_camera, _screen);
		PlaceTiles(every: false);
		ApplyTrees();
		ApplyHierarchyView(_camera);
		ApplyFrontView(_camera);
		ApplyPlanView(_camera);
		ApplyRingView(_camera);
		foreach ((ShaderMaterial material, CGodotShader?[] translations, uint _) in _seaWays.Values)
		{
			SetSeaCamera(material, translations, _camera);
		}
	}

	/// <summary>
	/// Each tile's materials given the world matrix of the copy of the map the camera wants it at - with
	/// <paramref name="every"/> false only the way shown, where the culling shows the tile, and its land borders where they
	/// are shown and in view; and the tint's tiles likewise, where the tint is shown. A tile out of view keeps its last
	/// matrix until it comes into view, which is the frame the culling shows it. *Ours*: the camera crossing the seam moves
	/// nearly every tile to the other copy, and giving all 1,787 tiles' materials of every way a new matrix in one frame took
	/// some 130 ms (measured, gliding from the United States to Japan); in view are some hundred.
	/// </summary>
	private void PlaceTiles(bool every)
	{
		if (_camera is null)
		{
			return;
		}
		float aspect = _screen.X / MathF.Max(1f, _screen.Y);
		foreach (CSurfaceTile part in _parts)
		{
			float shift = part.Shift;
			Projection? world = null;
			for (int way = 0; way < CSurfaceTile.Ways; way++)
			{
				if (part.Placed[way] == shift || _wayTranslations[way] is not { } translations)
				{
					continue;
				}
				if (!every && (way != _shownWay || !(_culling.Shown(part.LandInstances[way]) || _culling.Shown(part.BeachInstances[way]))))
				{
					continue;
				}
				(int midX, int midY) = part.Tile.Middle(_columns);
				world ??= Matrix(_camera.WorldAt(midX, midY));
				foreach (ShaderMaterial material in part.Materials(way))
				{
					Set(material, translations, "WorldMatrix", world.Value);
				}
				part.Placed[way] = shift;
			}
			if (part.Border is { } border && part.BorderPlaced != shift)
			{
				(int midX, int midY) = part.Tile.Middle(_columns);
				if (!every)
				{
					if (!_bordersShown)
					{
						continue;
					}
					(float x0, float z0, float x1, float z1) = BorderCover(part);
					if (!CMapCulling.Sees(_camera, aspect, x0, z0, x1, z1, midX))
					{
						continue;
					}
				}
				world ??= Matrix(_camera.WorldAt(midX, midY));
				Set(border, BorderAll, "WorldMatrix", world.Value);
				part.BorderPlaced = shift;
			}
		}
		PlaceTintTiles();
	}

	/// <summary>The console's <c>debug render</c>: the layers that are a node of their own here.</summary>
	public void SetLayers(bool trees, bool borders, bool rivers, bool water, bool waterBorders)
	{
		_trees.Visible = trees;
		_borders.Visible = borders;
		_rivers.Visible = rivers;
		_waterBorders.Visible = waterBorders;
		_surf.Visible = water;
		foreach (MeshInstance3D sea in _seas)
		{
			sea.Visible = water;
		}
	}

	/// <summary>
	/// The map view that draws through the surface now, and alone may: the surface outlives its views, the main menu's being
	/// handed to the game's (<see cref="CMapSurfaceKeeper"/>), and a view that has let it go asks nothing of it.
	/// </summary>
	public object? Holder { get; set; }

	/// <summary>
	/// The view holding the surface freed: what it gave the surface to ask of its game - which provinces are known well,
	/// which selected, which trees snowed - kept as the answers it gave, so that the surface, which outlives its views, holds
	/// neither the view nor its game. Held, they kept the game alive until the next view took the surface - through a
	/// recorded game's second load, or a load after the main menu, two games at once (docs/performance.md). What is drawn
	/// meanwhile is the same.
	/// </summary>
	public void LetGo(object holder)
	{
		if (!ReferenceEquals(Holder, holder))
		{
			return;
		}
		Holder = null;
		int count = _map.ProvinceCount;
		var known = new float[count];
		var selected = new bool[count];
		bool[]? snowed = _treeSnow is null ? null : new bool[count];
		for (int id = 0; id < count; id++)
		{
			// The lookups ask from the first province on; the trees from any.
			known[id] = id > 0 ? _knownWell(id) : 1f;
			selected[id] = id > 0 && _selected(id);
			if (snowed is not null)
			{
				snowed[id] = _treeSnow!(id);
			}
		}
		_knownWell = id => (uint)id < (uint)count ? known[id] : 1f;
		_selected = id => (uint)id < (uint)count && selected[id];
		if (snowed is not null)
		{
			_treeSnow = id => (uint)id < (uint)count && snowed[id];
		}
	}

	/// <summary>
	/// The surface given to another view of the same map: what the last view drew on it wiped - the selection, the
	/// tint, the hierarchy's lines, the fronts, the air bases' rings, the click's marks, the battle plans and the trees' snow - every
	/// layer shown again, and
	/// the corners of this view's own borders taken, since their bytes carry over from one change of hands to the next of one
	/// game alone. The meshes, the materials and every way and sea technique already made are kept, which is the point.
	/// </summary>
	public void HandOver(object holder, Content.Map.CBorderCache? corners, bool simpleWater)
	{
		Holder = holder;
		_corners = corners;
		SimpleWater = simpleWater;
		TreeSnow = null;
		SetLayers(true, true, true, true, true);
		if (!IsInsideTree())
		{
			return;
		}
		SetSelection(_ => false);
		SetTint(null);
		SetHatch(null, 0f, null);
		ClearHierarchy();
		SetRings(new List<CAirBaseCircle>());
		ClearMarks();
		ClearFronts();
		ClearLight();
		foreach (int unit in _fronts.Keys.ToList())
		{
			ClearFront(unit);
		}
		ClearBattlePlans();
	}

	/// <summary>
	/// Everything the surface made given back to the engine once nothing is to draw through it again: its meshes, its 4,500
	/// materials and their textures. Each has a wrapper on the managed side that holds it until the collector gets to it,
	/// which under a debugger can be a long while - and the lobby once made a surface for every world it showed, so their
	/// texture sets ran the rendering device's descriptor heap out once the game's own borders were first drawn. Called by
	/// <see cref="CMapSurfaceKeeper"/>, out of the tree; leaving the tree alone frees nothing, the surface being kept.
	/// </summary>
	public void Release()
	{
		// The off-screen views first: they draw through the meshes given back below.
		ReleaseMirrors();
		Holder = null;
		ClearBattlePlans();
		FreeTreeSlots();
		ClearHierarchy();
		SetRings(new List<CAirBaseCircle>());
		ClearMarks();
		foreach (Node node in GetChildren().Concat(_borders.GetChildren()).Concat(_waterBorders.GetChildren()).Concat(_rivers.GetChildren()))
		{
			if (node is MeshInstance3D instance && instance.Mesh is { } mesh)
			{
				instance.Mesh = null;
				instance.MaterialOverride = null;
				mesh.Dispose();
			}
		}
		// The surf's instances share a mesh between its two techniques, given back once, after them.
		foreach (Node node in _surf.GetChildren())
		{
			if (node is MeshInstance3D instance)
			{
				instance.Mesh = null;
				instance.MaterialOverride = null;
			}
		}
		foreach (ArrayMesh mesh in _surfMeshes)
		{
			mesh.Dispose();
		}
		_surfMeshes.Clear();
		foreach (ShaderMaterial material in _copyMaterials)
		{
			material.Dispose();
		}
		_copyMaterials.Clear();
		_copySets.Clear();
		_riverBodies = _riverMouths = null;
		_copied.Clear();
		ReleaseTint();
		ReleaseHatch();
		// The ways' instances share each tile's meshes, which are given back once, after them.
		foreach (Node3D? way in _wayNodes)
		{
			foreach (Node node in way?.GetChildren() ?? new Godot.Collections.Array<Node>())
			{
				if (node is MeshInstance3D instance)
				{
					instance.Mesh = null;
					instance.MaterialOverride = null;
				}
			}
		}
		foreach (CSurfaceTile part in _parts)
		{
			part.LandMesh.Dispose();
			part.BeachMesh?.Dispose();
			for (int way = 0; way < CSurfaceTile.Ways; way++)
			{
				part.Land[way]?.Dispose();
				part.Beach[way]?.Dispose();
			}
			part.Border?.Dispose();
		}
		_parts.Clear();
		ReleaseGround();
		foreach ((ShaderMaterial material, CGodotShader?[] _, uint _) in _seaWays.Values)
		{
			material.Dispose();
		}
		_seaWays.Clear();
		_seaMesh.Dispose();
		foreach (ShaderMaterial? material in _waterBorderMaterials)
		{
			material?.Dispose();
		}
		_waterBorderTiles.Clear();
		foreach (GodotObject made in new GodotObject[]
		{
			_lookup0Texture, _lookup1Texture, _sea0Texture, _sea1Texture, _fogTexture, _borderLookupTexture,
			_lookup0, _lookup1, _sea0, _sea1, _fog, _borderLookup,
		})
		{
			made.Dispose();
		}
	}

	private static readonly int FrameSection = Debug.CFrameSections.Register("surface");

	public override void _Process(double delta)
	{
		var started = Debug.CFrameSections.Start();
		ProcessFrame(delta);
		Debug.CFrameSections.Stop(FrameSection, started);
	}

	private void ProcessFrame(double delta)
	{
		// water.fx's Time: a sawtooth from −100 to nought, a hundred seconds round [exe] - held at nought with --stillwater,
		// so that two runs' pictures can be set beside each other pixel for pixel.
		_clock = StillWater ? 0 : (_clock + delta) % 100.0;
		if (_camera is not null && !PrepareHeld && --_prepareIn <= 0)
		{
			_prepareIn = PrepareGap;
			PrepareNext();
		}
		if (_shownSea is { } shown && _seaWays.TryGetValue(shown, out var sea))
		{
			Set(sea.Material, sea.Translations, "Time", (float)-_clock);
		}
		// The rivers' and the surf's vTime: the original's clock, whose unit was not read - seconds here, ours. Its wrap at a
		// hundred moves the rivers' flow 30 repeats and the surf's 20, whole, so nothing jumps.
		RenderingServer.GlobalShaderParameterSet(SharedTime, (float)_clock);
		_culling.Frame();
		StepMarks();
		// The meshes the off-screen views have let go, freed a thousand a frame.
		FreeMirrorsLetGo();
		// The trees shown the frame their planting is done, where the camera already wants them.
		if (_planting is { IsCompleted: true } && !_plantingSeen)
		{
			_plantingSeen = true;
			ApplyTrees();
		}
	}

	// ------------------------------------------------------------------------------------------------------------ meshes

	/// <summary>
	/// Every tile's land and its beaches where it has some, a mesh each, made once - every technique of either takes the same
	/// vertex - and its land borders, a mesh and a material.
	/// </summary>
	private void BuildLand()
	{
		// The translations taken here, on the main thread, where a first one makes its shader.
		CGodotShader? land = Terrain(Way(0).Land, LandStates).Translation;
		CGodotShader? beach = Terrain(Way(0).Beach, BeachStates).Translation;
		CGodotShader? borders = BorderTranslation;
		// Every tile's arrays filled side by side - the tiles are only read - and then handed to the engine in their order on
		// the main thread: the filling was half of the front end's still window (loadingscreen.md, section 3).
		var filled = new (CMeshArrays Land, CMeshArrays? Beach, CMeshArrays? Border)[_tiles.Count];
		System.Threading.Tasks.Parallel.For(0, _tiles.Count, index =>
		{
			CQuadTile tile = _tiles[index];
			CMeshArrays landArrays = Fill(tile.LandIndices, tile.LandProvinces.Length, land,
				(semantic, v) => semantic switch
				{
					"POSITION" => new Vector4(tile.LandPositions[2 * v], tile.LandPositions[2 * v + 1], 0, 1),
					"TEXCOORD0" => new Vector4(tile.LandProvinces[v] & 0xFF, tile.LandProvinces[v] >> 8, 0, 1),
					_ => null,
				});
			CMeshArrays? beachArrays = tile.BeachIndices.Length == 0 ? null
				: Fill(tile.BeachIndices, tile.BeachColours.Length, beach,
					(semantic, v) => semantic switch
					{
						"POSITION" => new Vector4(tile.BeachPositions[2 * v], tile.BeachPositions[2 * v + 1], 0, 1),
						"COLOR0" => Colour(tile.BeachColours[v]),
						_ => null,
					});
			// Each border vertex (x, z, u, v) as the cache keeps them - x and z carrying the corner flag of ±1000 the effect
			// takes off, u and v a texel of the lookup - and the colour whose blue and alpha pick the pattern's columns.
			CMeshArrays? borderArrays = tile.BorderIndices.Length == 0 || tile.BorderColours.Length == 0 ? null
				: Fill(tile.BorderIndices, tile.BorderColours.Length, borders,
					(semantic, v) => semantic switch
					{
						"POSITION" => new Vector4(tile.BorderShorts[4 * v], tile.BorderShorts[4 * v + 1], tile.BorderShorts[4 * v + 2],
							tile.BorderShorts[4 * v + 3]),
						"COLOR0" => Colour(tile.BorderColours[v]),
						_ => null,
					});
			filled[index] = (landArrays, beachArrays, borderArrays);
		});
		for (int index = 0; index < _tiles.Count; index++)
		{
			CQuadTile tile = _tiles[index];
			(CMeshArrays landArrays, CMeshArrays? beachArrays, CMeshArrays? borderArrays) = filled[index];
			ArrayMesh landMesh = Commit(landArrays);
			ArrayMesh? beachMesh = beachArrays is null ? null : Commit(beachArrays);
			ShaderMaterial? borderMaterial = null;
			MeshInstance3D? borderInstance = null;
			if (borderArrays is not null)
			{
				borderMaterial = new ShaderMaterial { RenderPriority = BorderPriority };
				ArrayMesh borderMesh = Commit(borderArrays);
				if (borderMesh.GetSurfaceCount() > 0)
				{
					borderMesh.SurfaceSetMaterial(0, borderMaterial);
				}
				borderInstance = Instance($"Border{tile.Index}", borderMesh, null, BorderLayer);
				_borders.AddChild(borderInstance);
				_culling.AddTile(borderInstance, tile.Middle(_columns), tile.BorderShorts, 4);
			}
			_parts.Add(new CSurfaceTile(tile, landMesh, beachMesh, borderMaterial) { BorderInstance = borderInstance });
		}
	}

	// ------------------------------------------------------------------------------------------------------ water borders

	public const string WaterBorderFile = "borders_2_0.fx";
	public const string WaterBorderTechnique = "WaterBorderShader";

	/// <summary>Drawn after the sea and the surf and over everything before, the depth test off [exe] (FINDINGS-mapdraw.md, B.8).</summary>
	private const int WaterBorderPriority = 5;

	private static readonly Dictionary<string, string> WaterBorderStates = Baseline(("ALPHABLENDENABLE", "1"), ("SRCBLEND", "SRCALPHA"),
		("DESTBLEND", "INVSRCALPHA"), ("ZENABLE", "0"), ("ZWRITEENABLE", "1"));

	/// <summary>The three materials, for a tile drawn a map's width west, where it is, and a width east.</summary>
	private readonly ShaderMaterial[] _waterBorderMaterials = new ShaderMaterial[3];

	/// <summary>
	/// How many tiles a mesh of water borders is wide and high, 200 map pixels: a mesh a tile was over 900 drawn one after
	/// another with the whole map in view. Not wider, for a mesh is drawn in one copy of the map as a whole.
	/// </summary>
	private const int WaterBorderSide = 4;

	/// <summary>The most quads a mesh of them holds, whose four corners each are numbered in 16 bits.</summary>
	private const int WaterBorderQuads = ushort.MaxValue / 4;

	/// <summary>Each water-border mesh with the middle of its tiles and the copy of the map it was last given.</summary>
	private readonly List<(MeshInstance3D Instance, int MiddleX, int Copy)> _waterBorderTiles = new();

	private readonly Node3D _waterBorders = new() { Name = "WaterBorders" };

	/// <summary>
	/// The sea zones' borders: for each four by four tiles (<see cref="WaterBorderSide"/>) of the corner cache's quads a mesh,
	/// each quad four vertices and six indices as the original builds them (B.8), a tile at a time there. They are made once,
	/// with the surface: nothing in play changes them. *Ours*: the vertices hold the map's own coordinates and not the tile's - the original's
	/// world-view-projection is the tile's middle less the camera's place, and the product is the same - so that three
	/// materials, one for each copy of the map, serve every tile, and moving the camera sets three matrices.
	/// </summary>
	private void BuildWaterBorders()
	{
		if (_corners is not { } cache || cache.WaterBorders.Length == 0)
		{
			return;
		}
		var effect = _gui.Effects.Get(WaterBorderFile, WaterBorderTechnique, EShaderTarget.Spatial, device: WaterBorderStates);
		if (effect.Shader is null)
		{
			return;
		}
		CGodotShader?[] translations = { effect.Translation };
		for (int copy = 0; copy < 3; copy++)
		{
			var material = new ShaderMaterial { Shader = effect.Shader, RenderPriority = WaterBorderPriority };
			SetTexture(material, translations, "tex1", File("water_borders.dds"));
			SetTexture(material, translations, "tex3", File("water_diag_borders.dds"));
			_waterBorderMaterials[copy] = material;
		}
		_waterBorderAll = translations;
		int columns = _map.Width / CQuadTile.Size + 1;
		foreach ((int column, IReadOnlyList<CWaterBorderQuad> quads) in CWaterBorderGroups.Of(cache.WaterBorders, columns, WaterBorderSide, WaterBorderQuads))
		{
			// The four corners of each pixel's quad: (x − 1, y − 1), (x − 1, y), (x, y), (x, y − 1), uv (0,1), (0,0), (1,0), (1,1).
			var indices = new ushort[quads.Count * 6];
			for (int q = 0; q < quads.Count; q++)
			{
				int n = q * 4;
				indices[q * 6] = (ushort)n;
				indices[q * 6 + 1] = (ushort)(n + 1);
				indices[q * 6 + 2] = (ushort)(n + 2);
				indices[q * 6 + 3] = (ushort)(n + 2);
				indices[q * 6 + 4] = (ushort)(n + 3);
				indices[q * 6 + 5] = (ushort)n;
			}
			int middle = column * CQuadTile.Size + WaterBorderSide * CQuadTile.Size / 2;
			int slot = SlotAt(middle);
			MeshInstance3D instance = MakeMesh($"WaterBorder{_waterBorderTiles.Count}", indices, quads.Count * 4, effect.Translation,
				_waterBorderMaterials[slot],
				(semantic, v) =>
				{
					CWaterBorderQuad quad = quads[v / 4];
					int corner = v % 4;
					return semantic switch
					{
						"POSITION" => new Vector4(quad.X - (corner < 2 ? 1 : 0), quad.Y - (corner is 0 or 3 ? 1 : 0), 0, 1),
						"TEXCOORD0" => new Vector4(corner < 2 ? 0 : 1, corner is 0 or 3 ? 1 : 0, quad.Province, quad.Diagonal),
						_ => null,
					};
				});
			instance.MaterialOverride = _waterBorderMaterials[slot];
			_waterBorders.AddChild(instance);
			_waterBorderTiles.Add((instance, middle, slot));
			// The quads' own corners, which are the map's: (x − 1, y − 1) to (x, y).
			float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
			foreach (CWaterBorderQuad quad in quads)
			{
				x0 = MathF.Min(x0, quad.X - 1);
				x1 = MathF.Max(x1, quad.X);
				z0 = MathF.Min(z0, quad.Y - 1);
				z1 = MathF.Max(z1, quad.Y);
			}
			_culling.Add(instance, x0, z0, x1, z1, middle);
		}
	}

	private CGodotShader?[] _waterBorderAll = Array.Empty<CGodotShader?>();

	// ------------------------------------------------------------------------------------------------- rivers and surf

	public const string RiverFile = "river.fx";
	public const string RiverTechnique = "RiverShader";
	public const string SurfFile = "beach.fx";

	/// <summary>The rivers drawn after the beaches and before the land borders, writing no depth (FINDINGS-mapdraw.md, C.1).</summary>
	private const int RiverPriority = 1;

	/// <summary>The surf drawn after the sea and before the water borders (C.1).</summary>
	private const int SurfPriority = 4;

	/// <summary>The height the surf is drawn at, between the sea's and the land's [exe].</summary>
	private const float WaterHeight = 0.31f;

	/// <summary>A strip's vertices are counted in sixteen bits, so a tile's rivers are cut into meshes of no more.</summary>
	private const int MeshVertices = 65535;

	private static readonly Dictionary<string, string> RiverStates = Baseline(("ALPHABLENDENABLE", "1"), ("SRCBLEND", "SRCALPHA"),
		("DESTBLEND", "INVSRCALPHA"), ("ZWRITEENABLE", "0"));

	/// <summary>BeachShader sets its own SRCALPHA / ONE; BeachShaderColor leaves what the sea left, SRCALPHA / INVSRCALPHA (C.2).</summary>
	private static readonly Dictionary<string, string> SurfStates = Baseline(("ALPHABLENDENABLE", "1"), ("SRCBLEND", "SRCALPHA"),
		("DESTBLEND", "INVSRCALPHA"));

	private readonly Node3D _rivers = new() { Name = "Rivers" };
	private readonly Node3D _surf = new() { Name = "Surf" };

	/// <summary>The surf's materials, near and far, a copy each for the map west, where it is and east; null until made.</summary>
	private (ShaderMaterial[] Near, ShaderMaterial[] Far)? _surfMaterials;

	/// <summary>The surf's meshes, each drawn by two instances, one for each technique, and so given back apart.</summary>
	private readonly List<ArrayMesh> _surfMeshes = new();

	/// <summary>Every material made for the copies of the map about the camera's lap, given back with the surface.</summary>
	private readonly List<ShaderMaterial> _copyMaterials = new();

	/// <summary>Each river, surf or tree instance with the middle of its tile, the slot it was last given and its three materials.</summary>
	private readonly List<(MeshInstance3D Instance, int MiddleX, int Slot, ShaderMaterial[] Materials)> _copied = new();

	/// <summary>Every set of three materials <see cref="CopyMaterials"/> made, with its effect's translations.</summary>
	private readonly List<(ShaderMaterial[] Materials, CGodotShader?[] Translations)> _copySets = new();

	/// <summary>The lap the copy sets' world matrices were last given for.</summary>
	private int _copyLap;

	/// <summary>The lap the copies are drawn about: the camera's, or the map itself with no camera yet.</summary>
	private int CopyLap => _camera?.Lap ?? 0;

	/// <summary>
	/// Three materials of an effect, one for each slot of the copies of the map (<see cref="CMapSurfaceCamera.CopySlots"/>),
	/// the world matrix the shift of the copy the slot draws. *Ours*, as the water borders': the vertices hold the map's own
	/// coordinates, and the original's world matrix - a tile's middle less the camera's place - is folded into them and the
	/// shared view, the product the same.
	/// </summary>
	private ShaderMaterial[] CopyMaterials(Shader shader, CGodotShader?[] translations, int priority, Action<ShaderMaterial> set)
	{
		var materials = new ShaderMaterial[CMapSurfaceCamera.CopySlots];
		for (int slot = 0; slot < materials.Length; slot++)
		{
			var material = new ShaderMaterial { Shader = shader, RenderPriority = priority };
			Set(material, translations, "WorldMatrix", Matrix(CD3DMatrix.Translation(CopyInSlot(slot) * (float)_map.Width, 0, 0)));
			set(material);
			materials[slot] = material;
			_copyMaterials.Add(material);
		}
		_copySets.Add((materials, translations));
		return materials;
	}

	/// <summary>The copy a slot draws for the lap the copy sets were last given.</summary>
	private int CopyInSlot(int slot)
	{
		return _copyLap - 1 + CMapSurfaceCamera.SlotOf(slot - (_copyLap - 1));
	}

	/// <summary>The slot an instance of a tile about <paramref name="middleX"/> is drawn through: its copy's, the map itself's with no camera.</summary>
	private int SlotAt(int middleX)
	{
		return CMapSurfaceCamera.SlotOf(_camera?.CopyOf(middleX) ?? 0);
	}

	/// <summary>
	/// An instance drawn through the middle copy's material until the camera says otherwise, and hidden where the camera
	/// does not see x0..x1 and z0..z1 of the map, what it covers (<see cref="CMapCulling"/>).
	/// </summary>
	private void AddCopied(Node3D parent, string name, Mesh mesh, ShaderMaterial[] materials, int middleX, uint layer,
		(float X0, float Z0, float X1, float Z1) covers)
	{
		int slot = SlotAt(middleX);
		MeshInstance3D instance = Instance(name, mesh, materials[slot], layer);
		parent.AddChild(instance);
		_copied.Add((instance, middleX, slot, materials));
		_culling.Add(instance, covers.X0, covers.Z0, covers.X1, covers.Z1, middleX);
	}

	/// <summary>The rectangle of the map a river mesh's vertices cover, in the world's x and z.</summary>
	private static (float X0, float Z0, float X1, float Z1) Covers(List<CRiverVertex> vertices)
	{
		float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
		foreach (CRiverVertex vertex in vertices)
		{
			x0 = MathF.Min(x0, vertex.Position.X);
			x1 = MathF.Max(x1, vertex.Position.X);
			z0 = MathF.Min(z0, vertex.Position.Z);
			z1 = MathF.Max(z1, vertex.Position.Z);
		}
		return (x0, z0, x1, z1);
	}

	/// <summary>
	/// Each river, surf and tree instance given the copy of the map nearest the camera: where the camera has passed into
	/// another lap, first each set's slot that the copy left behind given the copy coming up, which no instance draws yet.
	/// </summary>
	private void ApplyCopies(CMapSurfaceCamera camera)
	{
		if (camera.Lap != _copyLap)
		{
			_copyLap = camera.Lap;
			foreach ((ShaderMaterial[] materials, CGodotShader?[] translations) in _copySets)
			{
				for (int slot = 0; slot < materials.Length; slot++)
				{
					Set(materials[slot], translations, "WorldMatrix", Matrix(CD3DMatrix.Translation(CopyInSlot(slot) * (float)_map.Width, 0, 0)));
				}
			}
		}
		for (int i = 0; i < _copied.Count; i++)
		{
			(MeshInstance3D instance, int middleX, int slot, ShaderMaterial[] materials) = _copied[i];
			int wanted = CMapSurfaceCamera.SlotOf(camera.CopyOf(middleX));
			if (wanted != slot)
			{
				instance.MaterialOverride = materials[wanted];
				_copied[i] = (instance, middleX, wanted, materials);
			}
		}
	}

	/// <summary>A strip's vertices added to a mesh's, its triangles as a list.</summary>
	private static void Append(List<CRiverVertex> vertices, List<ushort> indices, IReadOnlyList<CRiverVertex> strip)
	{
		int first = vertices.Count;
		vertices.AddRange(strip);
		foreach (int index in CRiverStrip.StripTriangles(strip.Count))
		{
			indices.Add((ushort)(first + index));
		}
	}

	private static ArrayMesh RiverMesh(List<CRiverVertex> vertices, List<ushort> indices, CGodotShader? translation)
	{
		return BuildMesh(indices.ToArray(), vertices.Count, translation, (semantic, v) => semantic switch
		{
			"POSITION" => new Vector4(vertices[v].Position.X, vertices[v].Position.Y, vertices[v].Position.Z, 1),
			"TEXCOORD0" => new Vector4(vertices[v].Body.X, vertices[v].Body.Y, 0, 1),
			"TEXCOORD1" => new Vector4(vertices[v].Flow.X, vertices[v].Flow.Y, 0, 1),
			_ => null,
		});
	}

	/// <summary>
	/// The surf: each tile's wave pixels made into quads as the original makes them where settings.txt's <c>waves</c> is on
	/// (FINDINGS-mapdraw.md, C.7), one mesh a tile drawn through beach.fx's BeachShader near and BeachShaderColor far - the
	/// foam over the shallows and the coast's black line. *Ours*: each vertex's x and z are the map's own, twice the tile's
	/// middle added to the four shorts' half pixels, so that the copies' three materials serve every tile.
	/// </summary>
	private void BuildSurf()
	{
		if (!_waves)
		{
			return;
		}
		var near = _gui.Effects.Get(SurfFile, "BeachShader", EShaderTarget.Spatial, device: SurfStates, shared: TimedShared);
		var far = _gui.Effects.Get(SurfFile, "BeachShaderColor", EShaderTarget.Spatial, device: SurfStates, shared: TimedShared);
		if (near.Shader is null || far.Shader is null)
		{
			return;
		}
		ShaderMaterial[] Materials(Shader shader, CGodotShader? translation, string alpha)
		{
			CGodotShader?[] translations = { translation };
			return CopyMaterials(shader, translations, SurfPriority, material =>
			{
				Set(material, translations, "vWaterHeight", WaterHeight);
				SetTexture(material, translations, "tex0", File("shore.tga"));
				SetTexture(material, translations, "tex1", File(alpha));
				SetTexture(material, translations, "tex2", File("shore_alpha.tga"));
			});
		}
		ShaderMaterial[] nearMaterials = Materials(near.Shader, near.Translation, "shore_alpha.tga");
		ShaderMaterial[] farMaterials = Materials(far.Shader, far.Translation, "shore_alpha_outline.tga");
		_surfMaterials = (nearMaterials, farMaterials);
		int skipped = 0;
		foreach (CQuadTile tile in _tiles)
		{
			CWavePixel[] pixels = CWavePixel.Parse(tile.ShoreRecords);
			if (pixels.Length == 0)
			{
				continue;
			}
			(int midX, int midY) = tile.Middle(_columns);
			List<short> shorts = CSurfQuads.Vertices(pixels, midX, midY, out int bad);
			skipped += bad;
			int quads = shorts.Count / 16;
			var indices = new ushort[quads * CSurfQuads.Triangles.Length];
			for (int q = 0; q < quads; q++)
			{
				for (int k = 0; k < CSurfQuads.Triangles.Length; k++)
				{
					indices[q * CSurfQuads.Triangles.Length + k] = (ushort)(4 * q + CSurfQuads.Triangles[k]);
				}
			}
			ArrayMesh mesh = BuildMesh(indices, quads * 4, near.Translation, (semantic, v) => semantic == "POSITION"
				? new Vector4(shorts[4 * v] + 2 * midX, shorts[4 * v + 1] + 2 * midY, shorts[4 * v + 2], shorts[4 * v + 3])
				: null);
			_surfMeshes.Add(mesh);
			// What the quads cover, their half pixels halved.
			float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
			for (int v = 0; v < quads * 4; v++)
			{
				float x = (shorts[4 * v] + 2 * midX) / 2f;
				float z = (shorts[4 * v + 1] + 2 * midY) / 2f;
				x0 = MathF.Min(x0, x);
				x1 = MathF.Max(x1, x);
				z0 = MathF.Min(z0, z);
				z1 = MathF.Max(z1, z);
			}
			AddCopied(_surf, $"SurfNear{tile.Index}", mesh, nearMaterials, midX, SurfNearLayer, (x0, z0, x1, z1));
			AddCopied(_surf, $"SurfFar{tile.Index}", mesh, farMaterials, midX, SurfFarLayer, (x0, z0, x1, z1));
		}
		if (skipped > 0)
		{
			GD.PushWarning($"map: {skipped} wave pixels of the quad cache are of no known type and make no surf");
		}
	}

	// ----------------------------------------------------------------------------------------------------------- trees

	public const string TreeTechnique = "TreeShader";

	/// <summary>The trees drawn last of the surface, after the sea zones' borders (FINDINGS-mapdraw.md, C.1).</summary>
	private const int TreePriority = 6;

	/// <summary>Trees are drawn only under this height [exe].</summary>
	private const float TreeHeight = 100f;

	/// <summary>The tiles that may show trees at once, as the original's slots [exe].</summary>
	private const int TreeSlots = 16;

	private static readonly Dictionary<string, string> TreeStates = Baseline(("ALPHABLENDENABLE", "1"), ("SRCBLEND", "SRCALPHA"),
		("DESTBLEND", "INVSRCALPHA"));

	private readonly Node3D _trees = new() { Name = "Trees" };
	private bool _plantTrees;
	private bool _treesShown;
	private bool _plantingSeen;
	private System.Threading.Tasks.Task<CTreeField?>? _planting;
	private ShaderMaterial[][]? _treeMaterials;
	private CGodotShader? _treeTranslation;

	/// <summary>Each slot's tile, or -1, and the instances drawing it, one for each tree type it holds.</summary>
	private readonly (int Tile, List<MeshInstance3D> Instances)[] _treeSlots =
		Enumerable.Range(0, TreeSlots).Select(_ => (-1, new List<MeshInstance3D>())).ToArray();

	private Func<int, bool>? _treeSnow;

	/// <summary>
	/// Whether a province's trees are drawn snowed - in the weather mode, colder than −5 - or null in any other mode. Set as
	/// the mode is chosen, which frees every slot, as the original's choosing a mode does; a slot's snow is then fixed until
	/// it is freed again [exe].
	/// </summary>
	public Func<int, bool>? TreeSnow
	{
		get => _treeSnow;
		set
		{
			_treeSnow = value;
			FreeTreeSlots();
			ApplyTrees();
		}
	}

	/// <summary>
	/// The trees planted as the original plants them as the map is made (FINDINGS-mapdraw.md, C.8), where settings.txt's
	/// <c>renderTrees</c> is on. *Ours*: on a thread of its own, about 0.4 s in the optimised build, so that making the
	/// surface does not wait on it; no trees are drawn until it is done.
	/// </summary>
	private void PlantTrees()
	{
		if (!_plantTrees || _map.TerrainFile is not { } file || _map.TreeTypes.Count == 0)
		{
			return;
		}
		var effect = Terrain(TreeTechnique, TreeStates);
		if (effect.Shader is null)
		{
			return;
		}
		_treeTranslation = effect.Translation;
		CGodotShader?[] translations = { effect.Translation };
		_treeMaterials = _map.TreeTypes.Select(type => CopyMaterials(effect.Shader, translations, TreePriority, material =>
		{
			Set(material, translations, "vAlpha", 1f);
			Set(material, translations, "BorderWidth", (float)CQuadTile.Size);
			Set(material, translations, "BorderHeight", (float)CQuadTile.Size);
			Set(material, translations, "AbsoluteWorldMatrix", Matrix(CD3DMatrix.Translation(0, 0, 0)));
			SetTexture(material, translations, "tex0", _gui.Textures.LoadFromGamePath("map/" + type.Texture));
		})).ToArray();
		CMap map = _map;
		_planting = System.Threading.Tasks.Task.Run<CTreeField?>(() =>
		{
			byte[] terrain = CBitmapFile.Read(file).NorthRaster();
			return CTreeField.Build(terrain, map.Width, map.Height, map.ProvinceAt, map.IsSea, map.TreeTypeOfIndex,
				map.TreeRowOfIndex, map.TreeTypes.Select(t => t.Density).ToArray());
		});
	}

	/// <summary>
	/// The trees under height 100 in the terrain and weather modes [exe]: each tile in view, in the tiles' order, that has no
	/// slot takes a free one - one with no tile, else one whose tile is out of view - until the sixteen are taken, as the
	/// original's slots are filled; a slot keeps its tile while it stays in view.
	/// </summary>
	private void ApplyTrees()
	{
		bool shown = _camera is { } camera && _style == 0 && camera.Height < TreeHeight
			&& _planting is { IsCompletedSuccessfully: true, Result: not null };
		if (shown != _treesShown)
		{
			_treesShown = shown;
			ApplyCullMask();
		}
		if (!shown)
		{
			return;
		}
		CTreeField field = _planting!.Result!;
		List<int> visible = VisibleTiles(_camera!, field.Columns, field.Tiles.Length);
		foreach (int tile in visible)
		{
			if (Array.Exists(_treeSlots, s => s.Tile == tile))
			{
				continue;
			}
			int free = Array.FindIndex(_treeSlots, s => s.Tile < 0);
			if (free < 0)
			{
				free = Array.FindIndex(_treeSlots, s => !visible.Contains(s.Tile));
			}
			if (free < 0)
			{
				break;
			}
			FillTreeSlot(free, tile, field);
		}
	}

	/// <summary>
	/// The tiles the camera looks down on, in the tiles' order: the ground in view, the camera looking straight down, two
	/// pixels more each way for a tree's reach, the map wrapping east and west. *Ours*, for the original's list of visible
	/// tiles, which was not read.
	/// </summary>
	private List<int> VisibleTiles(CMapSurfaceCamera camera, int columns, int count)
	{
		float halfHeight = camera.Height * MathF.Tan(CMapSurfaceCamera.FieldOfView / 2f) + 2;
		float halfWidth = (halfHeight - 2) * (_screen.X / MathF.Max(1, _screen.Y)) + 2;
		// Leant back, the camera's footprint (frontendlook.md, section 7).
		(float zFrom, float zTo, float xFrom, float xTo) = camera.Tilt > 0f
			? (camera.FootZ0 - 2, camera.FootZ1 + 2, camera.FootX0 - 2, camera.FootX1 + 2)
			: (camera.Z - halfHeight, camera.Z + halfHeight, camera.X - halfWidth, camera.X + halfWidth);
		xTo = MathF.Min(xTo, xFrom + _map.Width);
		int rows = count / columns;
		int rowFrom = Math.Max(0, (int)MathF.Floor(zFrom / CQuadTile.Size));
		int rowTo = Math.Min(rows - 1, (int)MathF.Floor(zTo / CQuadTile.Size));
		var columnsSeen = new SortedSet<int>();
		for (int x = (int)MathF.Floor(xFrom); x <= (int)MathF.Ceiling(xTo); x++)
		{
			columnsSeen.Add(((x % _map.Width) + _map.Width) % _map.Width / CQuadTile.Size);
		}
		var tiles = new List<int>();
		for (int row = rowFrom; row <= rowTo; row++)
		{
			foreach (int column in columnsSeen)
			{
				tiles.Add(column + columns * row);
			}
		}
		return tiles;
	}

	/// <summary>A slot given a tile: a mesh for each tree type the tile holds, each tree its 16 vertices (C.8).</summary>
	private void FillTreeSlot(int slot, int tile, CTreeField field)
	{
		ClearTreeSlot(slot);
		List<MeshInstance3D> instances = _treeSlots[slot].Instances;
		int middleX = tile % field.Columns * CQuadTile.Size + CQuadTile.Size / 2;
		for (int type = 0; type < _treeMaterials!.Length; type++)
		{
			List<float> vertices = field.Vertices(tile, type, _treeSnow);
			int trees = vertices.Count / (CTreeField.VerticesPerTree * CTreeField.Stride);
			if (trees == 0)
			{
				continue;
			}
			var indices = new ushort[trees * CTreeField.Triangles.Length];
			for (int p = 0; p < trees; p++)
			{
				for (int k = 0; k < CTreeField.Triangles.Length; k++)
				{
					indices[p * CTreeField.Triangles.Length + k] = (ushort)(CTreeField.VerticesPerTree * p + CTreeField.Triangles[k]);
				}
			}
			ArrayMesh mesh = BuildMesh(indices, trees * CTreeField.VerticesPerTree, _treeTranslation, (semantic, v) => semantic switch
			{
				"POSITION" => new Vector4(vertices[5 * v], vertices[5 * v + 1], vertices[5 * v + 2], 1),
				"TEXCOORD0" => new Vector4(vertices[5 * v + 3], vertices[5 * v + 4], 0, 1),
				_ => null,
			});
			ShaderMaterial[] materials = _treeMaterials[type];
			int copySlot = SlotAt(middleX);
			MeshInstance3D instance = Instance($"Trees{tile}_{type}", mesh, materials[copySlot], TreeLayer);
			_trees.AddChild(instance);
			_copied.Add((instance, middleX, copySlot, materials));
			instances.Add(instance);
		}
		_treeSlots[slot] = (tile, instances);
	}

	private void ClearTreeSlot(int slot)
	{
		List<MeshInstance3D> instances = _treeSlots[slot].Instances;
		_copied.RemoveAll(c => instances.Contains(c.Instance));
		foreach (MeshInstance3D instance in instances)
		{
			Mesh? mesh = instance.Mesh;
			instance.Mesh = null;
			instance.MaterialOverride = null;
			_trees.RemoveChild(instance);
			instance.QueueFree();
			mesh?.Dispose();
		}
		instances.Clear();
		_treeSlots[slot] = (-1, instances);
	}

	private void FreeTreeSlots()
	{
		for (int slot = 0; slot < TreeSlots; slot++)
		{
			ClearTreeSlot(slot);
		}
	}

	// ----------------------------------------------------------------------- the hierarchy's lines and the air bases' rings

	public const string HierarchyFile = "hierarchy.fx";
	public const string HierarchyTechnique = "Hierarchy";
	public const string HierarchyPicture = "gfx/mapitems/hierarchy_line.tga";
	public const string CircleFile = "circle.fx";
	public const string FrontFile = "front.fx";
	public const string FrontTechnique = "Front";
	public const string FrontPicture = "gfx/mapitems/front_arrow.tga";
	public const string CirclePicture = "map/Sector.dds";

	/// <summary>
	/// The rings drawn after the whole map and its pictures, and the hierarchy's lines after them, both before the counters,
	/// which are this project's 2D layer over the surface (FINDINGS-airmap.md, 8.4; FINDINGS-hierarchy.md, 7.4).
	/// </summary>
	private const int RingPriority = 7;
	private const int HierarchyPriority = 8;

	/// <summary>The rings stand 1.0 above the ground [exe].</summary>
	private const float RingHeight = 1.0f;

	/// <summary>Neither is depth tested or writes depth: the rings' pass turns both off, the lines' draw does [exe].</summary>
	private static readonly Dictionary<string, string> OverlayStates = Baseline(("ALPHABLENDENABLE", "1"), ("SRCBLEND", "SRCALPHA"),
		("DESTBLEND", "INVSRCALPHA"), ("ZENABLE", "0"), ("ZWRITEENABLE", "0"));

	private readonly Node3D _overlays = new() { Name = "Overlays" };
	private readonly Dictionary<int, List<MeshInstance3D>> _fronts = new();
	private ShaderMaterial? _frontMaterial;
	private CGodotShader?[] _frontTranslations = Array.Empty<CGodotShader?>();

	/// <summary>The lines' two materials: the mesh where it is, and the mesh a map's width east [exe].</summary>
	private ShaderMaterial[]? _hierarchyMaterials;
	private CGodotShader?[] _hierarchyTranslations = Array.Empty<CGodotShader?>();
	private readonly List<MeshInstance3D> _hierarchyInstances = new();
	private ArrayMesh? _hierarchyMesh;
	private List<CHierarchyLine> _hierarchyLines = new();

	/// <summary>Each ring's instance, material and centre, its world matrix moved to the copy of the map nearest the camera.</summary>
	private readonly List<(MeshInstance3D Instance, ShaderMaterial Material, CAirBaseCircle Circle)> _rings = new();
	private CGodotShader?[] _ringTranslations = Array.Empty<CGodotShader?>();
	private Shader? _ringShader;
	private List<CAirBaseCircle> _ringCircles = new();

	/// <summary>
	/// The selected unit's hierarchy as the original draws it through hierarchy.fx (FINDINGS-hierarchy.md, section 7): four
	/// vertices a line, from the unit's unit point to its commander's, half as wide as (size + 1) × 0.2, its v running by
	/// length, (u, v, range) in the second channel and its colour in the third; one mesh drawn where it is and a map's width
	/// east. Made again only where the lines differ; none, an empty list. Positions in the map's own coordinates, y north.
	/// </summary>
	public void SetHierarchy(List<CHierarchyLine> lines)
	{
		if (lines.Count == _hierarchyLines.Count && lines.SequenceEqual(_hierarchyLines))
		{
			return;
		}
		_hierarchyLines = lines;
		ClearHierarchy();
		if (lines.Count == 0 || HierarchyMaterials() is not { } materials)
		{
			return;
		}
		var vertices = new List<(Godot.Vector2 Position, Vector3 UvRange, Color Colour)>();
		var indices = new List<ushort>();
		Span<System.Numerics.Vector2> corners = stackalloc System.Numerics.Vector2[4];
		foreach (CHierarchyLine line in lines)
		{
			if (!CHierarchyLines.Corners(line, corners, out float pictures) || vertices.Count + 4 > MeshVertices)
			{
				continue;
			}
			float range = line.IsBroken ? 0f : 1f;
			Color colour = line.Colour.ToGodot();
			ushort n = (ushort)vertices.Count;
			vertices.Add((new Godot.Vector2(corners[0].X, corners[0].Y), new Vector3(0, 0, range), colour));
			vertices.Add((new Godot.Vector2(corners[1].X, corners[1].Y), new Vector3(1, 0, range), colour));
			vertices.Add((new Godot.Vector2(corners[2].X, corners[2].Y), new Vector3(0, pictures, range), colour));
			vertices.Add((new Godot.Vector2(corners[3].X, corners[3].Y), new Vector3(1, pictures, range), colour));
			indices.AddRange(new[] { n, (ushort)(n + 1), (ushort)(n + 2), (ushort)(n + 1), (ushort)(n + 3), (ushort)(n + 2) });
		}
		if (indices.Count == 0)
		{
			return;
		}
		_hierarchyMesh = BuildMesh(indices.ToArray(), vertices.Count, _hierarchyTranslations[0], (semantic, v) => semantic switch
		{
			"POSITION" => new Vector4(vertices[v].Position.X, vertices[v].Position.Y, 0, 1),
			"TEXCOORD0" => new Vector4(vertices[v].UvRange.X, vertices[v].UvRange.Y, vertices[v].UvRange.Z, 1),
			"COLOR0" or "COLOR" => new Vector4(vertices[v].Colour.R, vertices[v].Colour.G, vertices[v].Colour.B, vertices[v].Colour.A),
			_ => null,
		});
		foreach (ShaderMaterial material in materials)
		{
			MeshInstance3D instance = Instance("Hierarchy", _hierarchyMesh, material);
			_overlays.AddChild(instance);
			_hierarchyInstances.Add(instance);
		}
		if (_camera is { } camera)
		{
			ApplyHierarchyView(camera);
		}
	}

	/// <summary>One unit's front lines drawn, a mesh each, in the place of any it had (mapunits.md, section 11).</summary>
	public void SetFront(int unit, IReadOnlyList<CFrontLines.CStrip> strips)
	{
		ClearFront(unit);
		if (FrontMaterial() is not { } material)
		{
			return;
		}
		var instances = new List<MeshInstance3D>();
		foreach (CFrontLines.CStrip strip in strips)
		{
			ArrayMesh mesh = BuildMesh(strip.Indices, strip.Positions.Length, _frontTranslations[0], (semantic, v) => semantic switch
			{
				"POSITION" => new Vector4(strip.Positions[v].X, strip.Positions[v].Y, 0, 1),
				"TEXCOORD0" => new Vector4(strip.Uvs[v].X, strip.Uvs[v].Y, 0, 1),
				_ => null,
			});
			MeshInstance3D instance = Instance("Front", mesh, material);
			_overlays.AddChild(instance);
			instances.Add(instance);
		}
		_fronts[unit] = instances;
		if (_camera is { } camera)
		{
			ApplyFrontView(camera);
		}
	}

	public void ClearFront(int unit)
	{
		if (!_fronts.Remove(unit, out List<MeshInstance3D>? instances))
		{
			return;
		}
		foreach (MeshInstance3D instance in instances)
		{
			Mesh? mesh = instance.Mesh;
			instance.Mesh = null;
			_overlays.RemoveChild(instance);
			instance.QueueFree();
			mesh?.Dispose();
		}
	}

	private ShaderMaterial? FrontMaterial()
	{
		if (_frontMaterial is not null)
		{
			return _frontMaterial;
		}
		var effect = _gui.Effects.Get(FrontFile, FrontTechnique, EShaderTarget.Spatial, device: OverlayStates);
		if (effect.Shader is null)
		{
			return null;
		}
		_frontTranslations = new[] { effect.Translation };
		_frontMaterial = new ShaderMaterial { Shader = effect.Shader, RenderPriority = RingPriority };
		// *Ours*: the shared view holds the camera's place, so the effect's camera position is nought.
		Set(_frontMaterial, _frontTranslations, "CameraPosition", Godot.Vector2.Zero);
		SetTexture(_frontMaterial, _frontTranslations, "ArrowTexture", _gui.Textures.LoadFromGamePath(FrontPicture));
		return _frontMaterial;
	}

	/// <summary>The lines' view × projection, drawn once and not again a map's width over [exe].</summary>
	private void ApplyFrontView(CMapSurfaceCamera camera)
	{
		if (_frontMaterial is not null)
		{
			// The lines hold the map's own places: drawn in the camera's lap, as they were before it ran on past the seam.
			Set(_frontMaterial, _frontTranslations, "WorldViewProjectionMatrix", Matrix(CD3DMatrix.Multiply(
				CD3DMatrix.Translation(camera.Lap * (float)_map.Width, 0, 0), CD3DMatrix.Multiply(camera.ViewAt, camera.Projection))));
		}
	}

	/// <summary>The lines' phase, which runs the arrowheads; the effect's Time.</summary>
	public void SetHierarchyPhase(float phase)
	{
		if (_hierarchyMaterials is { } materials)
		{
			foreach (ShaderMaterial material in materials)
			{
				Set(material, _hierarchyTranslations, "Time", phase);
			}
		}
	}

	private ShaderMaterial[]? HierarchyMaterials()
	{
		if (_hierarchyMaterials is not null)
		{
			return _hierarchyMaterials;
		}
		var effect = _gui.Effects.Get(HierarchyFile, HierarchyTechnique, EShaderTarget.Spatial, device: OverlayStates);
		if (effect.Shader is null)
		{
			return null;
		}
		_hierarchyTranslations = new[] { effect.Translation };
		Texture2D? picture = _gui.Textures.LoadFromGamePath(HierarchyPicture);
		_hierarchyMaterials = new ShaderMaterial[2];
		for (int copy = 0; copy < 2; copy++)
		{
			var material = new ShaderMaterial { Shader = effect.Shader, RenderPriority = HierarchyPriority };
			// *Ours*: the shared view holds the camera's place, so the effect's camera position is nought.
			Set(material, _hierarchyTranslations, "CameraPosition", Godot.Vector2.Zero);
			SetTexture(material, _hierarchyTranslations, "LineTexture", picture);
			_hierarchyMaterials[copy] = material;
			_copyMaterials.Add(material);
		}
		return _hierarchyMaterials;
	}

	private void ClearHierarchy()
	{
		foreach (MeshInstance3D instance in _hierarchyInstances)
		{
			instance.Mesh = null;
			_overlays.RemoveChild(instance);
			instance.QueueFree();
		}
		_hierarchyInstances.Clear();
		_hierarchyMesh?.Dispose();
		_hierarchyMesh = null;
	}

	/// <summary>The lines' view × projection, the second a map's width east [exe], both in the camera's lap.</summary>
	private void ApplyHierarchyView(CMapSurfaceCamera camera)
	{
		if (_hierarchyMaterials is not { } materials)
		{
			return;
		}
		float[] viewProjection = CD3DMatrix.Multiply(camera.ViewAt, camera.Projection);
		for (int copy = 0; copy < 2; copy++)
		{
			float[] world = CD3DMatrix.Translation((camera.Lap + copy) * (float)_map.Width, 0, 0);
			Set(materials[copy], _hierarchyTranslations, "WorldViewProjectionMatrix", Matrix(CD3DMatrix.Multiply(world, viewProjection)));
		}
	}

	/// <summary>
	/// The air map mode's rings as the original draws them through circle.fx (FINDINGS-airmap.md, section 8): nine vertices
	/// about the air base, Sector.dds mirrored into each quarter with its corner (1, 1) at the centre, two triangles a quarter,
	/// 1.0 above the ground; vStrength the share and the dimming. Made again only where the rings differ; none, an empty list.
	/// </summary>
	public void SetRings(List<CAirBaseCircle> circles)
	{
		if (circles.Count == _ringCircles.Count && circles.SequenceEqual(_ringCircles))
		{
			return;
		}
		_ringCircles = circles;
		foreach ((MeshInstance3D instance, ShaderMaterial material, CAirBaseCircle _) in _rings)
		{
			Mesh? mesh = instance.Mesh;
			instance.Mesh = null;
			instance.MaterialOverride = null;
			_overlays.RemoveChild(instance);
			instance.QueueFree();
			mesh?.Dispose();
			material.Dispose();
		}
		_rings.Clear();
		if (circles.Count == 0)
		{
			return;
		}
		if (_ringShader is null)
		{
			var effect = _gui.Effects.Get(CircleFile, "Standard", EShaderTarget.Spatial, device: OverlayStates, shared: Shared);
			if (effect.Shader is null)
			{
				return;
			}
			_ringShader = effect.Shader;
			_ringTranslations = new[] { effect.Translation };
		}
		Texture2D? sector = _gui.Textures.LoadFromGamePath(CirclePicture);
		// The nine corners and the quarters' triangles [exe].
		ushort[] indices = { 3, 2, 1, 3, 1, 0, 0, 1, 8, 0, 8, 7, 4, 3, 0, 4, 0, 5, 5, 0, 7, 5, 7, 6 };
		foreach (CAirBaseCircle circle in circles)
		{
			float r = circle.Radius;
			(float X, float Z, float U, float V)[] corners =
			{
				(0, 0, 1, 1), (0, r, 1, 0), (-r, r, 0, 0), (-r, 0, 0, 1), (-r, -r, 0, 0),
				(0, -r, 1, 0), (r, -r, 0, 0), (r, 0, 0, 1), (r, r, 0, 0),
			};
			ArrayMesh mesh = BuildMesh(indices, corners.Length, _ringTranslations[0], (semantic, v) => semantic switch
			{
				"POSITION" => new Vector4(corners[v].X, 0, corners[v].Z, 1),
				"TEXCOORD0" => new Vector4(corners[v].U, corners[v].V, 0, 1),
				_ => null,
			});
			var material = new ShaderMaterial { Shader = _ringShader, RenderPriority = RingPriority };
			Set(material, _ringTranslations, "vStrength", new Godot.Vector2(circle.Share, circle.Dim));
			SetTexture(material, _ringTranslations, "SectorTex", sector);
			MeshInstance3D instance = Instance($"Ring{circle.Province}", mesh, material);
			_overlays.AddChild(instance);
			_rings.Add((instance, material, circle));
		}
		if (_camera is { } camera)
		{
			ApplyRingView(camera);
		}
	}

	/// <summary>Each ring's world matrix: its centre 1.0 up, moved to the copy of the map nearest the camera.</summary>
	private void ApplyRingView(CMapSurfaceCamera camera)
	{
		foreach ((MeshInstance3D _, ShaderMaterial material, CAirBaseCircle circle) in _rings)
		{
			float shift = camera.Shift(circle.X);
			Set(material, _ringTranslations, "WorldMatrix", Matrix(CD3DMatrix.Translation(circle.X + shift, RingHeight, circle.Y)));
		}
	}

	// ---------------------------------------------------------------------------------------------------- the click's marks

	/// <summary>
	/// Each mark on the map: the mark, its instance and material, and the middle of the tile whose land it is drawn on - the
	/// sea's square needing none.
	/// </summary>
	private readonly List<(CProjectionMark Mark, MeshInstance3D Instance, ShaderMaterial Material, int MiddleX, int MiddleY)> _marks = new();

	/// <summary>The effect's two translations, mixed by alpha and added, made on first use.</summary>
	private readonly Dictionary<bool, (Shader Shader, CGodotShader?[] Translations)?> _markShaders = new();

	/// <summary>Each land province's first tile and its group of triangles there, worked out on the first mark on land.</summary>
	private Dictionary<int, (int Tile, int Start, int End)>? _provinceGroups;

	/// <summary>The clock a mark plays out by: the process's seconds, as the original's platform clock - not the game's.</summary>
	public static float MarkClock => (float)(Time.GetTicksUsec() / 1e6);

	/// <summary>
	/// Puts a mark on the map, drawn through the install's project.fx as the original draws a projection
	/// (<c>reversing/findings/FINDINGS-movement.md</c>, section 13.4): on a land province the province's own triangles of its
	/// tile, so the picture is cut to the province; at sea a square 20 a side about the mark. Each frame then sets its scale,
	/// alpha and angle until it is over (<see cref="CProjectionMark.Step"/>). Nothing where the effect or the province's
	/// land cannot be had.
	/// </summary>
	public void AddMark(CProjectionMark mark)
	{
		if (!IsInsideTree() || MarkShader(mark.Type.Additive) is not { } effect)
		{
			return;
		}
		ArrayMesh mesh;
		int middleX = 0, middleY = 0;
		if (mark.OnLand)
		{
			if (ProvinceGroup(mark.Province) is not { } group)
			{
				return;
			}
			CQuadTile tile = _tiles[group.Tile];
			(middleX, middleY) = tile.Middle(_columns);
			// The group's vertices made a mesh of their own, numbered afresh in the order the triangles name them.
			var numbers = new Dictionary<ushort, ushort>();
			var used = new List<ushort>();
			var indices = new ushort[group.End - group.Start];
			for (int i = group.Start; i < group.End; i++)
			{
				ushort vertex = tile.LandIndices[i];
				if (!numbers.TryGetValue(vertex, out ushort number))
				{
					number = (ushort)used.Count;
					numbers[vertex] = number;
					used.Add(vertex);
				}
				indices[i - group.Start] = number;
			}
			// The land's SHORT2 positions read as the effect's float2: the plain numbers, tile-local [exe].
			mesh = BuildMesh(indices, used.Count, effect.Translations[0], (semantic, v) => semantic == "POSITION"
				? new Vector4(tile.LandPositions[2 * used[v]], tile.LandPositions[2 * used[v] + 1], 0, 1)
				: null);
		}
		else
		{
			mesh = BuildMesh(CProjectionMarks.SeaTriangles, CProjectionMarks.SeaCorners.Length, effect.Translations[0],
				(semantic, v) => semantic == "POSITION"
					? new Vector4(CProjectionMarks.SeaCorners[v].X, CProjectionMarks.SeaCorners[v].Y, 0, 1)
					: null);
		}
		var material = new ShaderMaterial { Shader = effect.Shader, RenderPriority = MarkPriority };
		SetTexture(material, effect.Translations, "tex0", MarkPicture(mark.Type.TextureFile));
		MeshInstance3D instance = Instance($"Mark{mark.Province}", mesh, material);
		instance.Visible = false;
		_overlays.AddChild(instance);
		_marks.Add((mark, instance, material, middleX, middleY));
	}

	/// <summary>Drawn with the rings, after the map and before the counters, the 2D layer over the surface.</summary>
	private const int MarkPriority = RingPriority;

	/// <summary>The device as the original sets it for a projection: blended by alpha, or added, and no depth [exe].</summary>
	private static Dictionary<string, string> MarkStates(bool additive) => Baseline(("ALPHABLENDENABLE", "1"),
		("SRCBLEND", additive ? "ONE" : "SRCALPHA"), ("DESTBLEND", additive ? "ONE" : "INVSRCALPHA"), ("ZENABLE", "0"),
		("ZWRITEENABLE", "0"));

	private (Shader Shader, CGodotShader?[] Translations)? MarkShader(bool additive)
	{
		if (!_markShaders.TryGetValue(additive, out var made))
		{
			var effect = _gui.Effects.Get(CProjectionType.EffectFile, CProjectionType.Technique, EShaderTarget.Spatial,
				device: MarkStates(additive), shared: Shared);
			made = effect.Shader is null ? null : (effect.Shader, new[] { effect.Translation });
			_markShaders[additive] = made;
		}
		return made;
	}

	private readonly Dictionary<string, Texture2D?> _markPictures = new(StringComparer.OrdinalIgnoreCase);

	private Texture2D? MarkPicture(string file)
	{
		if (!_markPictures.TryGetValue(file, out Texture2D? picture))
		{
			picture = file.Length == 0 ? null : _gui.Textures.LoadFromGamePath(file);
			_markPictures[file] = picture;
		}
		return picture;
	}

	/// <summary>
	/// A land province's group of triangles in the first tile that holds it, as the original finds it: every province's
	/// whole mesh is in one tile (<c>reversing/findings/FINDINGS-mapdraw.md</c>, A.1). Null for one with none.
	/// </summary>
	private (int Tile, int Start, int End)? ProvinceGroup(int province)
	{
		if (_provinceGroups is null)
		{
			_provinceGroups = new Dictionary<int, (int, int, int)>();
			for (int t = 0; t < _tiles.Count; t++)
			{
				CQuadTile tile = _tiles[t];
				for (int g = 0; g < tile.GroupStarts.Count; g++)
				{
					int start = tile.GroupStarts[g];
					int end = g + 1 < tile.GroupStarts.Count ? tile.GroupStarts[g + 1] : tile.LandIndices.Length;
					if (end > start)
					{
						_provinceGroups.TryAdd(tile.LandProvinces[tile.LandIndices[start]], (t, start, end));
					}
				}
			}
		}
		return _provinceGroups.TryGetValue(province, out var group) ? group : null;
	}

	/// <summary>
	/// Each mark's frame: its alpha and its picture's coordinates set, its world matrix given the copy of the map nearest
	/// the camera, and those that are over taken off.
	/// </summary>
	private void StepMarks()
	{
		if (_marks.Count == 0)
		{
			return;
		}
		float now = MarkClock;
		for (int i = _marks.Count - 1; i >= 0; i--)
		{
			(CProjectionMark mark, MeshInstance3D instance, ShaderMaterial material, int middleX, int middleY) = _marks[i];
			if (mark.Step(now) is not { } frame)
			{
				RemoveMark(i);
				continue;
			}
			if (_camera is null || MarkShader(mark.Type.Additive) is not { } effect)
			{
				instance.Visible = false;
				continue;
			}
			// The mark and what it is drawn on both moved to the copy of the map nearest the camera, by the mark's place.
			float shift = _camera.Shift(mark.X);
			float[] world = mark.OnLand
				? CD3DMatrix.Translation(middleX + shift, 0f, middleY)
				: CD3DMatrix.Translation(mark.X + shift, mark.Height, mark.Z);
			Set(material, effect.Translations, "WorldMatrix", Matrix(world));
			Set(material, effect.Translations, "TextureMatrix",
				Matrix(CProjectionMarks.TextureMatrix(world, mark.X + shift, mark.Height, mark.Z, frame)));
			Set(material, effect.Translations, "Alpha", frame.Alpha);
			instance.Visible = true;
		}
	}

	private void RemoveMark(int index)
	{
		(CProjectionMark _, MeshInstance3D instance, ShaderMaterial material, int _, int _) = _marks[index];
		_marks.RemoveAt(index);
		Mesh? mesh = instance.Mesh;
		instance.Mesh = null;
		instance.MaterialOverride = null;
		_overlays.RemoveChild(instance);
		instance.QueueFree();
		mesh?.Dispose();
		material.Dispose();
	}

	private void ClearMarks()
	{
		for (int i = _marks.Count - 1; i >= 0; i--)
		{
			RemoveMark(i);
		}
	}

	/// <summary>
	/// The water borders' three matrices, one for each slot of the copies of the map (<see cref="CMapSurfaceCamera.CopySlots"/>),
	/// and each tile given the copy nearest the camera.
	/// </summary>
	private void ApplyWaterBorderView(CMapSurfaceCamera camera)
	{
		if (_waterBorderTiles.Count == 0)
		{
			return;
		}
		float[] viewProjection = CD3DMatrix.Multiply(camera.ViewAt, camera.Projection);
		for (int slot = 0; slot < CMapSurfaceCamera.CopySlots; slot++)
		{
			float[] world = CD3DMatrix.Translation(camera.CopyInSlot(slot) * (float)_map.Width, 0, 0);
			Set(_waterBorderMaterials[slot], _waterBorderAll, "WorldViewProjectionMatrix", Matrix(CD3DMatrix.Multiply(world, viewProjection)));
		}
		for (int i = 0; i < _waterBorderTiles.Count; i++)
		{
			(MeshInstance3D instance, int middleX, int copy) = _waterBorderTiles[i];
			int wanted = CMapSurfaceCamera.SlotOf(camera.CopyOf(middleX));
			if (wanted != copy)
			{
				instance.MaterialOverride = _waterBorderMaterials[wanted];
				_waterBorderTiles[i] = (instance, middleX, wanted);
			}
		}
	}

	// ----------------------------------------------------------------------------------------------------------- borders

	public const string BorderTechnique = "TerrainShader_Border";

	/// <summary>The land borders drawn after the land, the beaches and the rivers and before the sea, as the scene draws them (C.1).</summary>
	private const int BorderPriority = 2;
	private const int SeaPriority = 3;

	/// <summary>The border lookup's size, 14 texels for each province from 14 × id [exe].</summary>
	private const int BorderLookupSize = 512;
	private const int BorderTexels = 14;

	private static readonly Dictionary<string, string> BorderStates = Baseline(("ALPHABLENDENABLE", "1"), ("SRCBLEND", "SRCALPHA"), ("DESTBLEND", "INVSRCALPHA"));

	private readonly Node3D _borders = new() { Name = "Borders" };
	private readonly Image _borderLookup = Image.CreateEmpty(BorderLookupSize, BorderLookupSize, false, Image.Format.Rgba8);
	private ImageTexture _borderLookupTexture = null!;
	private int _borderPicture = -1;

	private CGodotShader? BorderTranslation => Terrain(BorderTechnique, BorderStates).Translation;

	private CGodotShader?[] BorderAll => _borderAll ??= new[] { BorderTranslation };

	private CGodotShader?[]? _borderAll;

	/// <summary>
	/// The border lookup made again (<c>FINDINGS-mapdraw.md</c>, B.3): for each province a texel for each of its edges in the
	/// map's order - blue full, and alpha a quarter where the neighbour is held by another than the province's holder, which
	/// moves the effect one band down the border picture, from the province's line to the country's. The texels after the
	/// edges hold what the original's border manager keeps for the province, which was not read: nought here, so what they
	/// draw - the cache gives them to one border vertex in twenty - is not drawn.
	/// </summary>
	public void SetBorders(Func<int, int, bool> sameHolder)
	{
		if (!IsInsideTree())
		{
			return;
		}
		// Written into the spare bytes and given to the texture only where they differ from what it holds; then the two
		// change places. Ours, for the frame: nothing allocated, and no upload for a change of hands the borders do not show.
		byte[] bytes = BorderBytes(sameHolder, _corners, _borderSpare);
		if (_bordersMade && bytes.AsSpan().SequenceEqual(_borderShown))
		{
			return;
		}
		_bordersMade = true;
		_borderSpare = _borderShown;
		_borderShown = bytes;
		_borderLookup.SetData(BorderLookupSize, BorderLookupSize, false, Image.Format.Rgba8, bytes);
		_borderLookupTexture.Update(_borderLookup);
	}

	/// <summary>The border lookup's bytes the texture holds, and the bytes the next are written into.</summary>
	private byte[] _borderShown = new byte[BorderLookupSize * BorderLookupSize * 4];
	private byte[] _borderSpare = new byte[BorderLookupSize * BorderLookupSize * 4];
	private bool _bordersMade;

	/// <summary>
	/// The border lookup's bytes for who holds what and the junctions' corners as they stand (<see cref="SetBorders"/>),
	/// written into <paramref name="bytes"/> from nought.
	/// </summary>
	private byte[] BorderBytes(Func<int, int, bool> sameHolder, Content.Map.CBorderCache? corners, byte[] bytes)
	{
		const int Texels = BorderLookupSize * BorderLookupSize;
		Array.Clear(bytes);
		int last = Math.Min(_map.ProvinceCount, Texels / BorderTexels);
		int written = 0;
		for (int id = 1; id < last; id++)
		{
			// Each province from 14 × id, what the last left short of it cleared; nothing caps its run, so where it runs past
			// its fourteen the next province writes over it, as the original's does (FINDINGS-mapdraw.md, B.7).
			int start = BorderTexels * id;
			if (written < start)
			{
				Array.Clear(bytes, written * 4, (start - written) * 4);
			}
			written = start;
			Sim.Provinces.CProvinceEdge[] edges = _map.Edges[id];
			foreach (Sim.Provinces.CProvinceEdge edge in edges)
			{
				if (written >= Texels)
				{
					break;
				}
				int at = written++ * 4;
				bytes[at] = 0;
				bytes[at + 1] = 0;
				bytes[at + 2] = 255;
				bytes[at + 3] = sameHolder(id, edge.To) ? (byte)0 : (byte)0x40;
			}
			// Then each junction pixel's entry: alpha the province pattern's column, red the country's, green the diagonal's,
			// each times 8 and kept to a byte; blue nought, which leaves the vertex's own columns aside.
			if (corners is { } cache && id < cache.Pairs.Length)
			{
				foreach ((int x, int y) in cache.Pairs[id])
				{
					if (written >= Texels)
					{
						break;
					}
					Content.Map.CBorderCorner? corner = cache.At(x, y);
					int at = written++ * 4;
					bytes[at] = (byte)((corner?.Country ?? 0) * 8);
					bytes[at + 1] = (byte)((corner?.Diagonal ?? 0) * 8);
					bytes[at + 2] = 0;
					bytes[at + 3] = (byte)((corner?.Province ?? 0) * 8);
				}
			}
		}
		return bytes;
	}

	/// <summary>Which of the border pictures a height takes: borders.tga under the first of `border_heights`, then 2, then 3 [mod: default.map].</summary>
	private int BorderPicture(float height)
	{
		int picture = 0;
		while (picture < _map.BorderHeights.Count && height >= _map.BorderHeights[picture])
		{
			picture++;
		}
		return picture;
	}

	/// <summary>The land borders shown only under `border_cutoff`, so never in the far view, with the picture the height takes.</summary>
	private void ApplyBorderHeight(float height)
	{
		bool shown = BordersDrawn(height);
		if (shown != _bordersShown)
		{
			_bordersShown = shown;
			ApplyCullMask();
		}
		int picture = BorderPicture(height);
		if (picture == _borderPicture)
		{
			return;
		}
		_borderPicture = picture;
		Texture2D? texture = File(picture == 0 ? "borders.tga" : $"borders{picture + 1}.tga");
		foreach (CSurfaceTile part in _parts)
		{
			if (part.Border is { } border)
			{
				SetTexture(border, BorderAll, "tex2", texture);
			}
		}
	}

	/// <summary>What TerrainShader_Border is fed for a tile beyond the shared view: its world matrix and the lookup (B.3).</summary>
	private void SetBorderTile(CSurfaceTile part)
	{
		part.BorderPlaced = 0f;
		if (part.Border is not { } border)
		{
			return;
		}
		(int midX, int midY) = part.Tile.Middle(_columns);
		Set(border, BorderAll, "WorldMatrix", Matrix(CD3DMatrix.Translation(midX, 0, midY)));
		SetTexture(border, BorderAll, "tex4", _borderLookupTexture);
		// Ours: the map's size and its map of province colours, where the border's effect asks for them - an enhanced
		// mod's borders telling a country's from a province's (shaders.md, section 2). The original's file asks for
		// neither.
		Set(border, BorderAll, "MapWidth", (float)_map.Width);
		Set(border, BorderAll, "MapHeight", (float)_map.Height);
		SetTexture(border, BorderAll, "OpenhoiCountryMap", _sea0Texture);
		// And the distance fields where it asks for those: lines that end at the coast the land's effect cuts itself to.
		BindFields(border, BorderAll, water: false);
		SetFigures(border, BorderAll, FiguresGiven);
	}

	/// <summary>A D3DCOLOR, 0xAARRGGBB, as the shader reads it: each channel over 255.</summary>
	private static Vector4 Colour(uint packed)
	{
		return new Vector4((packed >> 16) & 0xFF, (packed >> 8) & 0xFF, packed & 0xFF, packed >> 24) / 255f;
	}

	/// <summary>The sea: the map's quad and its copies a width east and west, each (x, z, u, v) (<c>FINDINGS-mapdraw.md</c>, B.1).</summary>
	private void BuildSea()
	{
		var water = _gui.Effects.Get(WaterFile, "WaterNear", EShaderTarget.Spatial, device: WaterStates).Translation;
		float w = _map.Width;
		float h = _map.Height;
		var corners = new List<Vector4>();
		var indices = new List<ushort>();
		foreach (float dx in new[] { -w, 0f, w })
		{
			ushort first = (ushort)corners.Count;
			corners.Add(new Vector4(dx, 0, 0, 0));
			corners.Add(new Vector4(dx + w, 0, 1, 0));
			corners.Add(new Vector4(dx + w, h, 1, 1));
			corners.Add(new Vector4(dx, h, 0, 1));
			indices.AddRange(new[] { first, (ushort)(first + 1), (ushort)(first + 2), first, (ushort)(first + 2), (ushort)(first + 3) });
		}
		// Every technique of water.fx takes the same vertex, so one mesh serves them all.
		_seaMesh = BuildMesh(indices.ToArray(), corners.Count, water, (semantic, v) => semantic == "POSITION" ? corners[v] : null);
	}

	private ArrayMesh _seaMesh = null!;

	/// <summary>Each technique of the sea wanted so far: its material, the translation it was set through and its layer.</summary>
	private readonly Dictionary<string, (ShaderMaterial Material, CGodotShader?[] Translations, uint Layer)> _seaWays = new();

	/// <summary>The first render layer the sea's techniques take, one each from it.</summary>
	private const int FirstSeaLayer = 6;

	/// <summary>A technique of the sea's material and instance, set as water.fx is fed (<c>FINDINGS-mapdraw.md</c>, B.1), where never made.</summary>
	private void MakeSea(string technique)
	{
		if (_seaWays.ContainsKey(technique))
		{
			return;
		}
		var effect = _gui.Effects.Get(WaterFile, technique, EShaderTarget.Spatial, device: WaterStates);
		var material = new ShaderMaterial { Shader = effect.Shader, RenderPriority = SeaPriority };
		CGodotShader?[] translations = { effect.Translation };
		SetSeaMaterial(material, translations);
		uint layer = 1u << (FirstSeaLayer + _seaWays.Count);
		_seaWays[technique] = (material, translations, layer);
		MeshInstance3D sea = Instance($"Sea{technique}", _seaMesh, material, layer);
		sea.Visible = _surf.Visible;
		_seas.Add(sea);
		AddChild(sea);
		if (_camera is { } camera)
		{
			SetSeaCamera(material, translations, camera);
		}
	}

	/// <summary>A sea's material given the pictures and figures water.fx is fed.</summary>
	private void SetSeaMaterial(ShaderMaterial material, CGodotShader?[] translations)
	{
		Texture2D? water = File("colormap_water.dds");
		float w = water?.GetWidth() ?? 1;
		float h = water?.GetHeight() ?? 1;
		Set(material, translations, "MinMaxUV", new Vector4(0.5f / w, 0.5f / h, (w - 0.5f) / w, (h - 0.5f) / h));
		SetTexture(material, translations, "ColorTex", water);
		SetTexture(material, translations, "OverlayTex", File("map_overlay_tile.dds"));
		SetTexture(material, translations, "NormalTex", File("sea_normal.dds"));
		SetTexture(material, translations, "FOWTex", _fogTexture);
		SetTexture(material, translations, "color0", _sea0Texture);
		SetTexture(material, translations, "color1", _sea1Texture);
		// Ours: the provinces' colours themselves, by number, for a water effect that finds each point's province in
		// OpenhoiProvinceIds: the two rasters are 1024 by 1024 over the whole map, their texels far wider than high, and a
		// colour that ends between two sea zones ends in stripes there (mapdraw.md, section 5.2).
		SetTexture(material, translations, ColoursTexture, _lookup0Texture);
		SetTexture(material, translations, SecondColoursTexture, _lookup1Texture);
		// Ours: the map's distance fields, where the water's effect reads them - an enhanced mod's coast (CMapSurfaceFields).
		BindFields(material, translations, water: true);
		SetFigures(material, translations, FiguresGiven);
		if (Names(translations, LightTexture, texture: true).Length > 0)
		{
			SetTexture(material, translations, LightTexture, LightTextureOf(LightTexture));
			Set(material, translations, LightShareName, Eased);
		}
		SetTexture(material, translations, "stripes", File("stripes.dds"));
	}

	/// <summary>The names in a water effect for the provinces' first and second colours, laid out by their numbers.</summary>
	public const string ColoursTexture = "OpenhoiProvinceColours";
	public const string SecondColoursTexture = "OpenhoiProvinceSecondColours";

	/// <summary>The sea's camera: its own view and projection, with the camera's place on the map itself, as it places its quad from it.</summary>
	private void SetSeaCamera(ShaderMaterial material, CGodotShader?[] translations, CMapSurfaceCamera camera)
	{
		Set(material, translations, "CameraPosition", new Vector3(camera.FoldedX, 0, camera.Z));
		Set(material, translations, "ViewProjectionMatrix", Matrix(camera.ViewProjection));
	}

	/// <summary>
	/// A mesh whose every channel the translation reads is filled by its semantic from what the original's vertex
	/// declaration holds, the triangles as the cache gives them; never culled by Godot, the effect placing it.
	/// </summary>
	private static MeshInstance3D MakeMesh(string name, ushort[] indices, int count, CGodotShader? translation, ShaderMaterial material,
		Func<string, int, Vector4?> source, uint layer = BaseLayer)
	{
		ArrayMesh mesh = BuildMesh(indices, count, translation, source);
		if (mesh.GetSurfaceCount() > 0)
		{
			mesh.SurfaceSetMaterial(0, material);
		}
		return Instance(name, mesh, null, layer);
	}

	/// <summary>A mesh instance never culled by Godot, the effect placing it, with the material it draws through where given.</summary>
	private static MeshInstance3D Instance(string name, Mesh mesh, ShaderMaterial? material, uint layer = BaseLayer)
	{
		var made = new MeshInstance3D
		{
			Name = name,
			Mesh = mesh,
			MaterialOverride = material,
			Layers = layer,
			CustomAabb = new Aabb(new Vector3(-1e7f, -1e7f, -1e7f), new Vector3(2e7f, 2e7f, 2e7f)),
			CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
		};
		// Kept until the instance holds it. Godot's bindings hand over the mesh's address alone, so in an optimised build nothing
		// of ours holds the mesh in that call, and a collection then took its managed side: the mesh stayed, but the next to
		// ask the instance for it - Release, as the game quits - had "Handle is not initialized" logged.
		GC.KeepAlive(mesh);
		return made;
	}

	/// <summary>The mesh alone, so that one mesh may be drawn by several instances, each through a material of its own.</summary>
	private static ArrayMesh BuildMesh(ushort[] indices, int count, CGodotShader? translation, Func<string, int, Vector4?> source)
	{
		return Commit(Fill(indices, count, translation, source));
	}

	/// <summary>A mesh's arrays, worked out with nothing of the engine's: so on any thread, many at once.</summary>
	private sealed class CMeshArrays
	{
		public required int Count { get; init; }
		public required Vector3[] Vertices { get; init; }
		public required int[] Indices { get; init; }
		public Vector2[]? Uv { get; set; }
		public Vector2[]? Uv2 { get; set; }
		public Color[]? Colours { get; set; }
		public float[]?[] Custom { get; } = new float[]?[4];
		public Godot.Mesh.ArrayFormat Format { get; set; }
	}

	/// <summary>
	/// Each of a translation's vertex inputs filled from the source, vertex by vertex - the part of a mesh that is only our
	/// own arithmetic, which <see cref="BuildLand"/> runs for every tile side by side (<c>loadingscreen.md</c>, section 3).
	/// </summary>
	private static CMeshArrays Fill(ushort[] indices, int count, CGodotShader? translation, Func<string, int, Vector4?> source)
	{
		var made = new CMeshArrays
		{
			Count = count,
			Vertices = new Vector3[count],
			Indices = indices.Select(i => (int)i).ToArray(),
		};
		foreach (CShaderVertexInput input in translation?.Inputs ?? Array.Empty<CShaderVertexInput>())
		{
			switch (input.Channel)
			{
				case "VERTEX":
					for (int v = 0; v < count; v++)
					{
						Vector4 value = source(input.Semantic, v) ?? new Vector4(0, 0, 0, 1);
						made.Vertices[v] = new Vector3(value.X, value.Y, value.Z);
					}
					break;
				case "UV" or "UV2":
					var uv = new Vector2[count];
					for (int v = 0; v < count; v++)
					{
						Vector4 value = source(input.Semantic, v) ?? Vector4.Zero;
						uv[v] = new Vector2(value.X, value.Y);
					}
					if (input.Channel == "UV")
					{
						made.Uv = uv;
					}
					else
					{
						made.Uv2 = uv;
					}
					break;
				case "COLOR":
					var colours = new Color[count];
					for (int v = 0; v < count; v++)
					{
						Vector4 value = source(input.Semantic, v) ?? Vector4.One;
						colours[v] = new Color(value.X, value.Y, value.Z, value.W);
					}
					made.Colours = colours;
					break;
				case "CUSTOM0" or "CUSTOM1" or "CUSTOM2" or "CUSTOM3":
					int slot = input.Channel[^1] - '0';
					var custom = new float[count * 4];
					for (int v = 0; v < count; v++)
					{
						Vector4 value = source(input.Semantic, v) ?? new Vector4(0, 0, 0, 1);
						custom[4 * v] = value.X;
						custom[4 * v + 1] = value.Y;
						custom[4 * v + 2] = value.Z;
						custom[4 * v + 3] = value.W;
					}
					made.Custom[slot] = custom;
					made.Format |= (Godot.Mesh.ArrayFormat)((long)Godot.Mesh.ArrayCustomFormat.RgbaFloat
						<< ((int)Godot.Mesh.ArrayFormat.FormatCustom0Shift + slot * (int)Godot.Mesh.ArrayFormat.FormatCustomBits));
					break;
			}
		}
		return made;
	}

	/// <summary>The arrays handed to the engine as a mesh, on the main thread.</summary>
	private static ArrayMesh Commit(CMeshArrays made)
	{
		using var arrays = new Godot.Collections.Array();
		arrays.Resize((int)Godot.Mesh.ArrayType.Max);
		if (made.Uv is not null)
		{
			arrays[(int)Godot.Mesh.ArrayType.TexUV] = made.Uv;
		}
		if (made.Uv2 is not null)
		{
			arrays[(int)Godot.Mesh.ArrayType.TexUV2] = made.Uv2;
		}
		if (made.Colours is not null)
		{
			arrays[(int)Godot.Mesh.ArrayType.Color] = made.Colours;
		}
		for (int slot = 0; slot < made.Custom.Length; slot++)
		{
			if (made.Custom[slot] is { } custom)
			{
				arrays[(int)Godot.Mesh.ArrayType.Custom0 + slot] = custom;
			}
		}
		arrays[(int)Godot.Mesh.ArrayType.Vertex] = made.Vertices;
		arrays[(int)Godot.Mesh.ArrayType.Index] = made.Indices;
		var mesh = new ArrayMesh();
		if (made.Count > 0 && made.Indices.Length > 0)
		{
			mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays, null, null, made.Format);
		}
		return mesh;
	}

	// -------------------------------------------------------------------------------------------- the generated textures

	/// <summary>
	/// The province colour lookups made again from the map mode's colours - the first colour and the second, a palette of
	/// 256 a row - and with them the sea's rasters; in style 0 the first lookup is the province's state instead: red the fog
	/// (<c>FINDINGS-mapdraw.md</c>, B.2).
	///
	/// Ours, for the frame's sake (<c>docs/performance.md</c>, section 18): every buffer is kept from one colouring to the
	/// next, and a texture is given its bytes again only where they changed - the sea's rasters and the fog written again
	/// only at the texels of the provinces whose colour or fog changed, which come out byte for byte as a whole writing.
	/// </summary>
	/// <param name="palette">The first colours, RGBA8 with 256 texels a row as the lookups are: a province's four bytes at id × 4.</param>
	/// <param name="stripes">The second colours, likewise. Both are copied: the caller may write into them again.</param>
	public void SetColours(byte[] palette, byte[] stripes, Func<int, float> knownWell)
	{
		if (!IsInsideTree())
		{
			return;
		}
		if (_colours.Length != palette.Length)
		{
			_colours = new byte[palette.Length];
		}
		if (_seconds.Length != stripes.Length)
		{
			_seconds = new byte[stripes.Length];
		}
		Buffer.BlockCopy(palette, 0, _colours, 0, palette.Length);
		Buffer.BlockCopy(stripes, 0, _seconds, 0, stripes.Length);
		_knownWell = knownWell;
		WriteLookups();
		BuildSeaRasters();
		QueueFollowFields();
		BuildFog(knownWell);
	}

	/// <summary>The provinces the lookups are written for, from 1: as many as the palettes and the lookups both hold.</summary>
	private int ColouredCount => Math.Min(_map.ProvinceCount, Math.Min(LookupSize * LookupSize, Math.Min(_colours.Length, _seconds.Length) / 4));

	private byte[] _colours = Array.Empty<byte>();
	private byte[] _seconds = Array.Empty<byte>();
	private Func<int, float> _knownWell = _ => 1f;
	private Func<int, bool> _selected = _ => false;

	/// <summary>
	/// Whether the selection is a whole country's, the lobby's chosen nation: marked 128 in <c>OpenhoiSelection</c> rather
	/// than 255, so that an effect lights the country's outer edge and not each province's.
	/// </summary>
	private bool _selectionWhole;

	/// <summary>
	/// The provinces selected, which the lookups lift (<c>FINDINGS-mapdraw.md</c>, B.9): both lookups written again, as the
	/// original's refresh writes them whole after any change of the selection, the sea's rasters and the fog untouched.
	/// </summary>
	public void SetSelection(Func<int, bool> selected, bool whole = false)
	{
		_selected = selected;
		_selectionWhole = whole;
		if (IsInsideTree() && _colours.Length > 0)
		{
			WriteLookups();
		}
	}

	/// <summary>
	/// The two province colour lookups (B.2, B.9). In style 0 the first holds the province's state - red the fog, 1.0 known
	/// well and 0.5 less; blue the share frozen, not built, nought - and in both the green is 25 for a selected province and
	/// nought for any other, the second's red and blue its second colour, alpha full. In any other style each is the mode's
	/// colour as written, alpha and all, and a selected province's red, green and blue are lifted by 0.1 - 25, or 255 from
	/// 230 up - its alpha full [exe].
	/// </summary>
	private void WriteLookups()
	{
		int count = ColouredCount;
		// A count other than the last's - another palette - starts from bytes all nought, as each writing once did.
		bool whole = count != _lookupCount;
		if (whole)
		{
			_lookupCount = count;
			Array.Clear(_lookupBytes0);
			Array.Clear(_lookupBytes1);
		}
		byte[] bytes0 = _lookupBytes0;
		byte[] bytes1 = _lookupBytes1;
		bool changed0 = false;
		bool changed1 = false;
		static byte Lift(byte value) => value >= 230 ? (byte)255 : (byte)(value + 25);
		bool selectionChanged = false;
		for (int id = 1; id < count; id++)
		{
			int at = id * 4;
			bool selected = _selected(id);
			// Ours: which provinces are selected, for a land effect that marks them (OpenhoiSelection).
			byte mark = !selected ? (byte)0 : _selectionWhole ? (byte)128 : (byte)255;
			if (_selectionBytes[id] != mark)
			{
				_selectionBytes[id] = mark;
				selectionChanged = true;
			}
			if (_style == 0)
			{
				// Ours: not under a mod's map look, which marks the selection along its true edge (below).
				byte lit = selected && !KnowledgeInAlpha ? (byte)25 : (byte)0;
				changed0 |= Set(bytes0, at, _knownWell(id) >= 1f ? (byte)255 : (byte)128, lit, 0, 255);
				changed1 |= Set(bytes1, at, _seconds[at], lit, _seconds[at + 2], 255);
				continue;
			}
			// The colour's alpha as written - the air window's "nothing" nought, the air and naval modes' a half - but full
			// where selected. Ours: under a mod's map look the selected province is not lifted, its alpha what is known of
			// it - the look marks it from OpenhoiSelection along its true edge, where the lift would follow the land's
			// mesh, which is coarser than the province (mapdraw.md, section 9).
			bool lifted = selected && !KnowledgeInAlpha;
			changed0 |= lifted
				? Set(bytes0, at, Lift(_colours[at]), Lift(_colours[at + 1]), Lift(_colours[at + 2]), 255)
				: Set(bytes0, at, _colours[at], _colours[at + 1], _colours[at + 2], _colours[at + 3]);
			changed1 |= lifted
				? Set(bytes1, at, Lift(_seconds[at]), Lift(_seconds[at + 1]), Lift(_seconds[at + 2]), 255)
				: Set(bytes1, at, _seconds[at], _seconds[at + 1], _seconds[at + 2], _seconds[at + 3]);
		}
		if (selectionChanged || !_lookupsMade)
		{
			_selectionImage.SetData(LookupSize, LookupSize, false, Image.Format.R8, _selectionBytes);
			_selectionTexture.Update(_selectionImage);
		}
		if (changed0 || whole || !_lookupsMade)
		{
			_lookup0.SetData(LookupSize, LookupSize, false, Image.Format.Rgba8, bytes0);
			_lookup0Texture.Update(_lookup0);
		}
		if (changed1 || whole || !_lookupsMade)
		{
			_lookup1.SetData(LookupSize, LookupSize, false, Image.Format.Rgba8, bytes1);
			_lookup1Texture.Update(_lookup1);
		}
		_lookupsMade = true;
	}

	/// <summary>A texel's four bytes set, answering whether any was other than that.</summary>
	private static bool Set(byte[] bytes, int at, byte r, byte g, byte b, byte a)
	{
		if (bytes[at] == r && bytes[at + 1] == g && bytes[at + 2] == b && bytes[at + 3] == a)
		{
			return false;
		}
		bytes[at] = r;
		bytes[at + 1] = g;
		bytes[at + 2] = b;
		bytes[at + 3] = a;
		return true;
	}

	/// <summary>
	/// Ours: a byte for each province, as the lookups lay them out, 255 where it is selected - given to a land effect that
	/// asks for <c>OpenhoiSelection</c>, an enhanced mod's glow along a selected province's edge.
	/// </summary>
	private readonly byte[] _selectionBytes = new byte[LookupSize * LookupSize];
	private readonly Image _selectionImage = Image.CreateEmpty(LookupSize, LookupSize, false, Image.Format.R8);
	private ImageTexture _selectionTexture = null!;

	/// <summary>The lookups' bytes as their images were last given them, written again in place.</summary>
	private readonly byte[] _lookupBytes0 = new byte[LookupSize * LookupSize * 4];
	private readonly byte[] _lookupBytes1 = new byte[LookupSize * LookupSize * 4];
	private int _lookupCount = -1;
	private bool _lookupsMade;


	/// <summary>The province each texel of the sea's rasters is, read nearest; made once, the map never changing.</summary>
	private ushort[]? _seaSamples;

	/// <summary>
	/// The fog's four samples for each texel, by the province each is - <see cref="Near"/> for a pixel of no province within
	/// three pixels of one, nought for one further - made once, as only how well each province is known changes.
	/// </summary>
	private ushort[]? _fogSamples;

	private const ushort Near = ushort.MaxValue;

	/// <summary>
	/// The sea's two rasters: each texel the province under it, read nearest, grey off any province [exe]. Each province's
	/// colour is the palette's word for word, alpha and all (B.2), nought past the provinces the lookups hold. Ours: a raster
	/// is written again only at the texels of the provinces whose colour changed, and given to its texture only then.
	/// </summary>
	private void BuildSeaRasters()
	{
		int provinces = _map.ProvinceCount;
		if (_seaSamples is null)
		{
			_seaSamples = SeaSamples();
			_seaTexels = CProvinceTexels.Of(_seaSamples, 1, provinces);
		}
		if (_seaFirst.Length != provinces)
		{
			_seaFirst = new uint[provinces];
			_seaSecond = new uint[provinces];
			_seaMade = false;
		}
		int count = ColouredCount;
		_changedFirst.Clear();
		_changedSecond.Clear();
		for (int id = 1; id < provinces; id++)
		{
			int at = id * 4;
			uint first = id < count ? (uint)_colours[at + 3] << 24 | (uint)_colours[at] << 16 | (uint)_colours[at + 1] << 8 | _colours[at + 2] : 0;
			uint second = id < count ? (uint)_seconds[at + 3] << 24 | (uint)_seconds[at] << 16 | (uint)_seconds[at + 1] << 8 | _seconds[at + 2] : 0;
			if (first != _seaFirst[id])
			{
				_seaFirst[id] = first;
				_changedFirst.Add(id);
			}
			if (second != _seaSecond[id])
			{
				_seaSecond[id] = second;
				_changedSecond.Add(id);
			}
		}
		if (WriteSeaRaster(_seaBytes0, _seaFirst, _changedFirst))
		{
			_sea0.SetData(RasterSize, RasterSize, false, Image.Format.Rgba8, _seaBytes0);
			_sea0Texture.Update(_sea0);
		}
		if (WriteSeaRaster(_seaBytes1, _seaSecond, _changedSecond))
		{
			_sea1.SetData(RasterSize, RasterSize, false, Image.Format.Rgba8, _seaBytes1);
			_sea1Texture.Update(_sea1);
		}
		_seaMade = true;
	}

	/// <summary>
	/// One sea raster written for its provinces' colours: whole the first time, or where many changed; else only the
	/// changed provinces' texels. Answers whether anything was written.
	/// </summary>
	private bool WriteSeaRaster(byte[] bytes, uint[] colours, List<int> changed)
	{
		ushort[] samples = _seaSamples!;
		if (!_seaMade || changed.Count * WholeAbove > colours.Length)
		{
			for (int at = 0; at < samples.Length; at++)
			{
				int id = samples[at];
				Put(bytes, at, id > 0 && id < colours.Length ? colours[id] : OffProvince);
			}
			return true;
		}
		CProvinceTexels texels = _seaTexels!;
		foreach (int id in changed)
		{
			uint colour = colours[id];
			foreach (int at in texels.Of(id))
			{
				Put(bytes, at, colour);
			}
		}
		return changed.Count > 0;
	}

	/// <summary>Where more than one province in this many changed, a raster is written whole rather than province by province.</summary>
	private const int WholeAbove = 4;

	/// <summary>What the sea's rasters, the fog and their textures were last made from, and their bytes, kept.</summary>
	private uint[] _seaFirst = Array.Empty<uint>();
	private uint[] _seaSecond = Array.Empty<uint>();
	private readonly List<int> _changedFirst = new();
	private readonly List<int> _changedSecond = new();
	private readonly byte[] _seaBytes0 = new byte[RasterSize * RasterSize * 4];
	private readonly byte[] _seaBytes1 = new byte[RasterSize * RasterSize * 4];
	private bool _seaMade;
	private CProvinceTexels? _seaTexels;
	private float[] _fogWorth = Array.Empty<float>();
	private readonly List<int> _changedWorth = new();
	private readonly byte[] _fogBytes = new byte[RasterSize * RasterSize];
	private bool _fogMade;
	private CProvinceTexels? _fogTexels;

	/// <summary>Where each column and each row of the fog falls between the map's pixels, made with its samples.</summary>
	private float[] _fogFx = Array.Empty<float>();
	private float[] _fogFy = Array.Empty<float>();

	private ushort[] SeaSamples()
	{
		ReadOnlySpan<ushort> raster = _map.Raster;
		var samples = new ushort[RasterSize * RasterSize];
		for (int y = 0; y < RasterSize; y++)
		{
			int row = (int)((long)y * _map.Height / RasterSize);
			for (int x = 0; x < RasterSize; x++)
			{
				samples[y * RasterSize + x] = raster[row * _map.Width + (int)((long)x * _map.Width / RasterSize)];
			}
		}
		return samples;
	}

	private static void Put(byte[] bytes, int texel, uint argb)
	{
		int at = texel * 4;
		bytes[at] = (byte)(argb >> 16);
		bytes[at + 1] = (byte)(argb >> 8);
		bytes[at + 2] = (byte)argb;
		bytes[at + 3] = (byte)(argb >> 24);
	}

	/// <summary>
	/// The fog: each texel four raster samples blended - 1.0 a province known well, 0.6 one known less, a pixel of no
	/// province 1.0 within three pixels of one - by the fractions of where the texel falls [exe].
	/// </summary>
	private void BuildFog(Func<int, float> knownWell)
	{
		int provinces = _map.ProvinceCount;
		if (_fogSamples is null)
		{
			_fogSamples = FogSamples();
			_fogTexels = CProvinceTexels.Of(_fogSamples, 4, provinces);
			_fogFx = new float[RasterSize];
			_fogFy = new float[RasterSize];
			for (int i = 0; i < RasterSize; i++)
			{
				float xf = (float)i * _map.Width / RasterSize;
				_fogFx[i] = xf - MathF.Floor(xf);
				float yf = (float)i * _map.Height / RasterSize;
				_fogFy[i] = yf - MathF.Floor(yf);
			}
		}
		if (_fogWorth.Length != provinces)
		{
			_fogWorth = new float[provinces];
			_fogMade = false;
		}
		// Nought for no province, as the worth of province 0 is never set.
		_changedWorth.Clear();
		for (int id = 1; id < provinces; id++)
		{
			float worth = knownWell(id) >= 1f ? 1f : 0.6f;
			if (worth != _fogWorth[id])
			{
				_fogWorth[id] = worth;
				_changedWorth.Add(id);
			}
		}
		if (!_fogMade || _changedWorth.Count * WholeAbove > provinces)
		{
			for (int at = 0; at < RasterSize * RasterSize; at++)
			{
				_fogBytes[at] = FogTexel(at);
			}
		}
		else if (_changedWorth.Count > 0)
		{
			CProvinceTexels texels = _fogTexels!;
			foreach (int id in _changedWorth)
			{
				foreach (int at in texels.Of(id))
				{
					_fogBytes[at] = FogTexel(at);
				}
			}
		}
		else
		{
			return;
		}
		_fogMade = true;
		_fog.SetData(RasterSize, RasterSize, false, Image.Format.L8, _fogBytes);
		_fogTexture.Update(_fog);
	}

	/// <summary>One texel of the fog from its four samples and the worth of the provinces each is.</summary>
	private byte FogTexel(int texel)
	{
		float[] worth = _fogWorth;
		ushort[] samples = _fogSamples!;
		float Of(ushort sample) => sample == Near ? 1f : sample < worth.Length ? worth[sample] : 0f;
		float fx = _fogFx[texel % RasterSize];
		float fy = _fogFy[texel / RasterSize];
		int at = texel * 4;
		float a = Of(samples[at]);
		float b = Of(samples[at + 1]);
		float c = Of(samples[at + 2]);
		float d = Of(samples[at + 3]);
		float value = (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy;
		return (byte)(255f * value);
	}

	private ushort[] FogSamples()
	{
		ReadOnlySpan<ushort> raster = _map.Raster;
		int width = _map.Width;
		int height = _map.Height;
		var samples = new ushort[RasterSize * RasterSize * 4];
		for (int y = 0; y < RasterSize; y++)
		{
			float yf = (float)y * height / RasterSize;
			int y0 = Math.Clamp((int)MathF.Floor(yf + 0.5f), 0, height - 1);
			int y1 = Math.Clamp((int)MathF.Floor(yf + 1.5f), 0, height - 1);
			for (int x = 0; x < RasterSize; x++)
			{
				float xf = (float)x * width / RasterSize;
				int x0 = Math.Clamp((int)MathF.Floor(xf + 0.5f), 0, width - 1);
				int x1 = Math.Clamp((int)MathF.Floor(xf + 1.5f), 0, width - 1);
				int at = (y * RasterSize + x) * 4;
				samples[at] = Sample(raster, x0, y0);
				samples[at + 1] = Sample(raster, x1, y0);
				samples[at + 2] = Sample(raster, x0, y1);
				samples[at + 3] = Sample(raster, x1, y1);
			}
		}
		return samples;
	}

	private ushort Sample(ReadOnlySpan<ushort> raster, int x, int y)
	{
		ushort id = raster[y * _map.Width + x];
		if (id > 0)
		{
			return id;
		}
		for (int d = 1; d <= 3; d++)
		{
			if (Province(raster, x - d, y) || Province(raster, x + d, y) || Province(raster, x, y - d) || Province(raster, x, y + d))
			{
				return Near;
			}
		}
		return 0;
	}

	private bool Province(ReadOnlySpan<ushort> raster, int x, int y)
	{
		return x >= 0 && y >= 0 && x < _map.Width && y < _map.Height && raster[y * _map.Width + x] > 0;
	}
}
