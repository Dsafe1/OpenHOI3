using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Map;
using OpenHOI3.Gfx;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Sound;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Intelligence;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Map;

/// <summary>
/// The map on screen: draws it, moves over it, and says which province the mouse is on.
///
/// The node's own coordinates are map pixels with north at the top, so a point here
/// and a point on the raster differ only in which way y counts. The picture repeats
/// to the east and west, because the map is a cylinder: the rectangle is drawn three
/// maps wide and the camera is folded back onto the middle one as it leaves it.
/// </summary>
public partial class CMapView : Node2D
{
	/// <summary>The shader parameters this file sets, each name made once: a name given as text is a new tracked
	/// StringName at every call, and set every frame they kept the collector busy (frontendlook.md, section 10).</summary>
	private static class ShaderNamesMapView
	{
		public static readonly Godot.StringName N_has_stripes = "has_stripes";
		public static readonly Godot.StringName N_hovered_province = "hovered_province";
		public static readonly Godot.StringName N_lean_centre = "lean_centre";
		public static readonly Godot.StringName N_lean_eye = "lean_eye";
		public static readonly Godot.StringName N_lean_forward = "lean_forward";
		public static readonly Godot.StringName N_lean_map = "lean_map";
		public static readonly Godot.StringName N_lean_origin = "lean_origin";
		public static readonly Godot.StringName N_lean_right = "lean_right";
		public static readonly Godot.StringName N_lean_screen = "lean_screen";
		public static readonly Godot.StringName N_lean_tan = "lean_tan";
		public static readonly Godot.StringName N_lean_up = "lean_up";
		public static readonly Godot.StringName N_lean_zoom = "lean_zoom";
		public static readonly Godot.StringName N_map_size = "map_size";
		public static readonly Godot.StringName N_palette = "palette";
		public static readonly Godot.StringName N_province_border = "province_border";
		public static readonly Godot.StringName N_province_ids = "province_ids";
		public static readonly Godot.StringName N_selection = "selection";
		public static readonly Godot.StringName N_stripe_palette = "stripe_palette";
		public static readonly Godot.StringName N_stripes = "stripes";
	}

	/// <summary>What a province's colour says about it.</summary>
	public enum MapMode
	{
		/// <summary>Who owns it.</summary>
		Political,
		/// <summary>What the ground is.</summary>
		Terrain,
		/// <summary>How the player's supplies stand in it: <c>docs/mechanics/supplymap.md</c>.</summary>
		Supply,
		/// <summary>Where the player's fighters fly, with its air bases and the week's air battles: <c>docs/mechanics/airmap.md</c>.</summary>
		Air,
		/// <summary>How great the revolt risk is: <c>docs/mechanics/revolt.md</c>, section 7.</summary>
		Revolt,
		/// <summary>The ground greyed where it is frozen, with the weather's pictures over it: <c>docs/mechanics/weather.md</c>, section 6.</summary>
		Weather,
		/// <summary>A ramp by the infrastructure: <c>docs/mechanics/mapmodes.md</c>, section 2.</summary>
		Infrastructure,
		/// <summary>Victory points by who holds them: <c>mapmodes.md</c>, section 3.</summary>
		VictoryPoints,
		/// <summary>Land units' weight by who holds the ground: <c>mapmodes.md</c>, section 4.</summary>
		Strength,
		/// <summary>IC and strategic resources, with the resource icons: <c>mapmodes.md</c>, section 5.</summary>
		Resources,
		/// <summary>Each terrain's own colour: <c>mapmodes.md</c>, section 6.</summary>
		SimplifiedTerrain,
		/// <summary>Each region's colour: <c>mapmodes.md</c>, section 7.</summary>
		Region,
		/// <summary>The owners' standing towards the player: <c>mapmodes.md</c>, section 8.</summary>
		Diplomatic,
		/// <summary>What the player knows of each province: <c>mapmodes.md</c>, section 9.</summary>
		Intel,
		/// <summary>The player's theatres: <c>mapmodes.md</c>, section 10.</summary>
		Theatre,
		/// <summary>The player's fleets' missions, with the week's naval battles: <c>mapmodes.md</c>, section 11.</summary>
		Naval,
		/// <summary>
		/// The player's convoys, drawn, removed and steered round seas: an enhanced game's, under a button of the mod's
		/// (<c>docs/mechanics/ownconvoys.md</c>, section 7).
		/// </summary>
		Convoy,
		/// <summary>
		/// A unit or a building from the deploy menu being placed - the original's mode 14, which no button gives: the game
		/// enters it by itself and leaves it for the mode it was in (<c>minimap.md</c>, section 4).
		/// </summary>
		Deployment,
		/// <summary>The air orders window up - the original's mode 15, entered and left likewise.</summary>
		AirOrders,
		/// <summary>The theatre editor open - the original's mode 17, entered and left likewise.</summary>
		TheatreEditor,
	}

	/// <summary>Whether this is the front end's lobby map, whose political colours are the owners' with the controllers' as stripes.</summary>
	public bool IsLobby { get; set; }

	/// <summary>Each region's colour by its number, handed out from <c>interface/colors.txt</c>: what the region mode paints.</summary>
	public System.Collections.Generic.IReadOnlyList<CColor> RegionColours { get; set; } = System.Array.Empty<CColor>();

	/// <summary>Each continent's colour, by its key, which the region mode paints with continent painting on.</summary>
	public IReadOnlyDictionary<string, CColor> ContinentColours { get; set; } = new Dictionary<string, CColor>();

	/// <summary>
	/// The editor's continent painting, the original console's <c>cpaint</c>: the region mode then colours each province by
	/// its continent (mapmodes.md, section 7). Nothing in a game sets it; the debug menu does.
	/// </summary>
	public bool ContinentPainting
	{
		get => _continentPainting;
		set
		{
			_continentPainting = value;
			if (_mode == MapMode.Region)
			{
				RefreshColours();
			}
		}
	}

	private bool _continentPainting;

	[Signal]
	public delegate void ProvinceHoveredEventHandler(int provinceId);

	[Signal]
	public delegate void ProvinceSelectedEventHandler(int provinceId);

	/// <summary>The units selected changed: with the first one's number, or 0 where none is selected now.</summary>
	[Signal]
	public delegate void UnitSelectedEventHandler(int unitId);

	/// <summary>
	/// The right button was clicked on a province with units selected: each is given the click in turn, in the order
	/// selected, and with <c>append</c> - the shift key - after whatever it was already told (selection.md, section 3).
	/// </summary>
	public event Action<IReadOnlyList<CUnit>, int, bool>? UnitsOrdered;

	/// <summary>
	/// Ours: the right button let go over a province where it went down with no unit selected, nothing being placed and
	/// no theatre being painted - what the original does nothing with. The session opens Diplomacy on its owner in an
	/// enhanced game.
	/// </summary>
	public event Action<int>? ProvinceAsked;

	/// <summary>Ctrl and a digit with units selected: the group is to become them (selection.md, section 7).</summary>
	public event Action<int, IReadOnlyList<CUnit>>? GroupStored;

	/// <summary>A drag box was let go, which shuts the side menus as it lets the selection go.</summary>
	public event Action? BoxReleased;

	/// <summary>
	/// How far the pointer may travel with the right button down and its release still
	/// be a click that orders, in pixels of the screen.
	/// </summary>
	private const float ClickSlack = CMapHand.Slack;

	private const string ShaderPath = "res://src/Map/PoliticalMap.gdshader";
	private const int PaletteWidth = 256;

	/// <summary>The original's picture of the stripes that mark ground held by another than its owner.</summary>
	private const string StripesPath = "map/terrain/stripes.dds";

	private static readonly Color SeaColour = new(0.24f, 0.36f, 0.50f);
	private static readonly Color UnownedColour = new(0.55f, 0.55f, 0.52f);
	/// <summary>
	/// For the points that belong to no province. On the shipped map those are the
	/// lakes - painted white in the province bitmap, which no province's colour is -
	/// so they are drawn as water.
	/// </summary>
	private static readonly Color NothingColour = SeaColour;


	private CMap _map = null!;
	private CGameState _state = null!;

	private ShaderMaterial _material = null!;
	private Image _paletteImage = null!;
	private ImageTexture _paletteTexture = null!;
	private Image _stripeImage = null!;
	private ImageTexture _stripeTexture = null!;

	/// <summary>
	/// The two palettes' bytes as their images were last given them - RGBA8, a province's four at id × 4 - kept from one
	/// colouring to the next: written in place and handed to the images and the surface whole, so that no colouring
	/// allocates them or reads them back out of the images (<c>docs/performance.md</c>, section 18).
	/// </summary>
	private byte[] _paletteBytes = Array.Empty<byte>();
	private byte[] _stripeBytes = Array.Empty<byte>();
	private int _paletteRows;

	/// <summary>Whether the images have been given the bytes once: before that they are given them whatever changed.</summary>
	private bool _paletteSet;
	private Image _selectionImage = null!;
	private ImageTexture _selectionTexture = null!;
	private CTextureManager? _textures;
	private Camera2D _camera = null!;

	/// <summary>Whether the middle button is held, which drags the map.</summary>
	private bool _dragging;

	/// <summary>Where on the screen the right button went down, while it is held.</summary>
	private Vector2? _rightPress;
	private int _hovered;
	private int _selected;
	// A game starts in the terrain mode, as the original's does (minimap.md, section 3).
	private MapMode _mode = MapMode.Terrain;
	private CUnitCounters? _counters;

	/// <summary>The battles shown on the ground, where a mod's map look asks (mapbattles.md); drawn first, under the names. Ours.</summary>
	private CBattleEffects? _battles;

	/// <summary>Whether the game's clock stands still, which the battles on the map hold their breath by.</summary>
	public Func<bool> GamePaused { get; set; } = () => false;
	private HashSet<int>? _places;

	/// <summary>The units selected, in the order selected and of one kind (selection.md, section 1).</summary>
	private readonly CSelection _units = new();

	/// <summary>Where the left button went down on the map, while it is held; the release is what acts.</summary>
	private Vector2? _press;

	private CSelectionBox? _box;

	/// <summary>The selection group last recalled, for a second press of its digit to go to it; -1 for none.</summary>
	private int _lastGroup = -1;

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CMap map, CGameState state)
	{
		_map = map;
		_state = state;
	}

	/// <summary>
	/// Gives the map its units, drawn as counters. Before the node enters the tree, and
	/// after <see cref="Setup"/>.
	/// </summary>
	public void SetupCounters(CGuiContext gui, CCounterTypes types, CBillboardTypes billboards, CArrowTypes arrows)
	{
		_counters = new CUnitCounters { Name = "Counters", CounterDistance = () => CounterDistance() };
		_counters.Setup(_map, _state, gui, types, billboards, arrows);
		_counters.MotionLook = gui.MapLook.CounterMotion;
		_battles = new CBattleEffects { Name = "BattleEffects", Paused = () => GamePaused() };
		_battles.Setup(_map);
		_battles.Look = gui.MapLook.Battles;
		_counters.Battles = _battles;
		_planMarkers = new CPlanMarkerLayer { Name = "PlanMarkers" };
		_planMarkers.Setup(_map, _state, gui, billboards);
		AddChild(_planMarkers);
		_counters.Markers.Player = _player;
		_counters.Markers.Pointer = PointerOnMap;
		_counters.Player = _player;
		_counters.AirMap.Player = Subject;
		_counters.NavalMap.Player = Subject;
		_textures = gui.Textures;
	}

	/// <summary>
	/// The map's cache: the one in the player's Documents folder and no other, built there where it is not this map's
	/// (<c>docs/mechanics/mapcache.md</c>, section 11).
	/// </summary>
	public static CMapCache OpenCache(CDirectorySettings directories, CMap map)
	{
		return CMapCache.OpenOrBuild(directories, directories.UserFolder, map,
			problem => GD.PushWarning($"map: {problem}"));
	}

	/// <summary>
	/// Gives the map its surface drawn as the original draws it, through the install's effect files, from the install's
	/// quad cache (<c>docs/mechanics/mapdraw.md</c>); where the cache cannot be read, or is stale, the map is drawn flat as
	/// before. Before the node enters the tree, and after <see cref="Setup"/>.
	/// </summary>
	public void SetupSurface(CGuiContext gui, CDirectorySettings directories, CMapCache cache, bool simpleWater, bool waves, bool trees,
		CMapSurfaceKeeper keeper, IReadOnlyList<CQuadTile>? read = null)
	{
		IReadOnlyList<CQuadTile> tiles = read ?? CQuadCache.Load(cache, problem => GD.PushWarning($"map: {problem}"));
		_mapLook = gui.MapLook;
		_lookOf = gui;
		// The borders' corners are this view's own: their bytes carry over from one change of hands to the next. A copy of
		// those read from the cache once (CMapSurfaceKeeper.Corners).
		_corners = keeper.Corners(cache, _map);
		_activeCorners = null;
		if (tiles.Count == 0)
		{
			GD.PushWarning("map: no quad cache read, so the surface is drawn flat");
			return;
		}
		// The surface the last view of this map drew through, where there was one, else a new one (CMapSurfaceKeeper).
		_held = keeper.Take(this, _map, gui, cache, tiles, CQuadCache.Columns(directories), simpleWater, waves, trees, _corners);
		if (_counters is not null)
		{
			_counters.Surface = _held;
		}
		_textures ??= gui.Textures;
		_names = new CCountryMapNames { Name = "CountryNames", Visible = false };
		_names.Setup(_map, _state, gui.Fonts);
		_provinceNames = new CProvinceNames { Name = "ProvinceNames" };
		_provinceNames.Setup(_map, _state, gui.Fonts);
		TakeNameColour();
		_mapTexts = new CMapTexts
		{
			Name = "MapTexts", GameSpeed = () => MapTextSpeed(),
			ByTime = () => _state.Rules.Has(Sim.Rules.EFix.MapTextByTime),
		};
		_mapTexts.Setup(_map, gui.Fonts, CAnimatedMapTextTypes.Load(directories));
		_projectionTypes = CProjectionTypes.Load(directories);
	}

	private CProvinceNames? _provinceNames;

	/// <summary>The messages written on the map, over the counters (messages.md, section 6).</summary>
	private CMapTexts? _mapTexts;

	/// <summary>The game's speed, nought to four, which the texts on the map age by.</summary>
	public Func<int> MapTextSpeed { get; set; } = () => 0;

	/// <summary>A message's text written over a province's middle, where the map draws such texts at all.</summary>
	public void ShowMessageText(int province, string text)
	{
		if (_mapTexts is null || province <= 0 || province >= _state.Provinces.Count)
		{
			return;
		}
		Sim.Provinces.CProvince at = _state.Provinces[province];
		_mapTexts.Add(new Vector2(at.CentreX + 0.5f, _map.DisplayRow(at.CentreY) + 0.5f), text);
	}

	/// <summary>The interface's projection types, which the click's marks are: read with the surface they are drawn on.</summary>
	private CProjectionTypes? _projectionTypes;

	/// <summary>
	/// The mark a right click leaves on the province a unit was ordered to (<c>docs/mechanics/movement.md</c>, section 7):
	/// <c>legal_selection_projection</c> where it was sent, <c>illegal_selection_projection</c> where it was refused, lying
	/// where that unit would stand in the province. One for each unit the click is given to. Drawn on the map's surface
	/// alone; without one, nothing.
	/// </summary>
	public void ShowOrderMark(CUnit unit, int province, bool legal)
	{
		if (_surface is not { } surface || province <= 0 || province >= _map.ProvinceCount
			|| _projectionTypes?.Find(legal ? CProjectionTypes.Legal : CProjectionTypes.Illegal) is not { } type)
		{
			return;
		}
		bool sea = _map.IsSea(province);
		(float x, float z) = CProjectionMarks.PointOf(_state, _map, unit, province);
		surface.AddMark(new CProjectionMark(type, province, !sea, x, CProjectionMarks.AnchorHeight(sea), z, CMapSurface.MarkClock));
	}

	/// <summary>The surface this view was given, which another view of the map may have taken since.</summary>
	private CMapSurface? _held;

	/// <summary>The surface while this view holds it, else null: a view put away does not draw through the next one's.</summary>
	private CMapSurface? _surface => _held is { } held && ReferenceEquals(held.Holder, this) ? held : null;

	/// <summary>Whether the sea is drawn simple: the player's <c>simpleWater</c>, which Apply changes at once.</summary>
	public bool SimpleWater
	{
		set
		{
			if (_surface is not null)
			{
				_surface.SimpleWater = value;
			}
		}
	}
	private CBorderCache? _corners;

	/// <summary>The corners the borders' passes visit, listed once for the cache (<see cref="CBorderCorners.ActiveCorners"/>).</summary>
	private List<CBorderCorner>? _activeCorners;
	private ushort[]? _pixels;
	private int[]? _controllers;
	private bool[]? _land;

	/// <summary>Ours: how often at most the borders are made again, in seconds of the clock on the wall.</summary>
	private const double BordersInterval = 0.25;
	private bool _bordersDirty;
	private double _sinceBorders;

	/// <summary>The game's count of changes of hands when the borders were last made, or -1 before the first.</summary>
	private long _bordersAt = -1;

	/// <summary>
	/// The border lookup made again, its corners worked out first where a province has changed hands since - as the
	/// original runs its passes only at a change of controller (<c>FINDINGS-mapdraw.md</c>, B.7), so their bytes carry over.
	/// </summary>
	private void RefreshBorders()
	{
		if (_surface is null)
		{
			return;
		}
		// Every province's controller as a number once, for the passes and the lookup alike.
		int count = _state.Provinces.Count;
		if (_controllers?.Length != count)
		{
			_controllers = new int[count];
			_land = new bool[count];
			for (int id = 1; id < count; id++)
			{
				_land[id] = !_state.Provinces[id].IsSea;
			}
		}
		int[] controllers = _controllers;
		bool[] land = _land!;
		for (int id = 0; id < count; id++)
		{
			controllers[id] = _state.Provinces[id].Controller is { } tag ? (_state.Country(tag)?.Index ?? -1) + 1 : 0;
		}
		if (_corners is not null && _state.ControlChanges != _bordersAt)
		{
			_bordersAt = _state.ControlChanges;
			ushort[] pixels = _pixels ??= _map.Raster.ToArray();
			int width = _map.Width;
			_activeCorners ??= CBorderCorners.ActiveCorners(_corners, _map.Width, _map.Height);
			CBorderCorners.Refresh(_activeCorners, _map.Width, _map.Height, (x, y) => pixels[y * width + x],
				id => id > 0 && id < land.Length && land[id], id => id < controllers.Length ? controllers[id] : 0);
		}
		_surface.SetBorders((a, b) => controllers[a] == controllers[b]);
	}

	/// <summary>The far view's country names, which come with the surface (<c>docs/mechanics/mapnames.md</c>).</summary>
	private CCountryMapNames? _names;

	/// <summary>
	/// Whether the names are shown: in the far view - the camera above the first of `terrain_sheet_heights` - and in any map
	/// style but 0, the terrain and weather modes [exe] (<c>FINDINGS-farmap.md</c>, B.4).
	/// </summary>
	private bool NamesShown()
	{
		float height = GetViewportRect().Size.Y / _camera.Zoom.Y / (2f * Mathf.Tan(CMapSurfaceCamera.FieldOfView / 2f));
		return _map.Level(height) > 0 && Style(_mode) != 0;
	}

	/// <summary>
	/// The seconds the names and the counters fade in and out over as the camera crosses the heights that show them: the
	/// mod's map look's <c>layer_fade</c>, under the mod's look (the player's Legacy map off); else at once, as the original.
	/// </summary>
	private float LayerFade => NewLook && Gui.CInterfaceMotion.Animations ? Gui.CInterfaceMotion.Wall(_mapLook.LayerFade) : 0f;

	/// <summary>How much of the country names shows, eased towards <see cref="NamesShown"/> over <see cref="LayerFade"/>.</summary>
	private float _namesAlpha;

	/// <summary>
	/// The country names shown where <see cref="NamesShown"/> says, faded in and out over <see cref="LayerFade"/>: each frame,
	/// the game's hours running or not, for it reads nothing of the game.
	/// </summary>
	private void StepCountryNames(double delta)
	{
		if (_names is null)
		{
			return;
		}
		_names.Step(delta);
		float target = NamesShown() && TextShown ? 1f : 0f;
		float fade = LayerFade;
		_namesAlpha = fade <= 0f ? target : Mathf.MoveToward(_namesAlpha, target, (float)delta / fade);
		bool visible = _namesAlpha > 0f;
		if (_names.Visible != visible)
		{
			_names.Visible = visible;
		}
		if (visible && _names.Modulate.A != _namesAlpha)
		{
			_names.Modulate = new Color(1, 1, 1, _namesAlpha);
		}
	}

	/// <summary>Whether the camera is in the far view, above the first of `terrain_sheet_heights`: where the AI debugger writes nothing.</summary>
	public bool InFarView => _map.Level(GetViewportRect().Size.Y / _camera.Zoom.Y / (2f * Mathf.Tan(CMapSurfaceCamera.FieldOfView / 2f))) > 0;

	/// <summary>Works out again which country names rest on what: once a day, for a faction joined or left.</summary>
	private static readonly int NamesSection = Debug.CFrameSections.Register("names refresh");

	public void RefreshNames()
	{
		var started = Debug.CFrameSections.Start();
		_names?.Refresh();
		Debug.CFrameSections.Stop(NamesSection, started);
	}

	/// <summary>The units on the map, or null when it was given none to draw.</summary>
	public CUnitCounters? Counters => _counters;

	public int SelectedProvince => _selected;

	/// <summary>
	/// Every province selected, in the order selected - one, or more added with Shift. The province view shows the last
	/// added, or after one is taken out the first left (<c>docs/mechanics/provinceview.md</c>, section 1).
	/// </summary>
	public IReadOnlyList<int> SelectedProvinces => _selection;

	/// <summary>Whether a click on the map is placing a unit or a building, which selects nothing for the province view.</summary>
	public bool IsPlacing => _places is not null || _deployment is not null;

	private readonly List<int> _selection = new();

	/// <summary>The province under the mouse, or 0.</summary>
	public int HoveredProvince => _hovered;

	/// <summary>The country being played, whose units a click on a port or an airfield picks.</summary>
	public CCountryTag? Player
	{
		get => _player;
		set
		{
			_player = value;
			if (_counters is not null)
			{
				_counters.Markers.Player = value;
				_counters.Player = value;
				_counters.AirMap.Player = Subject;
				_counters.NavalMap.Player = Subject;
			}
		}
	}

	private CCountryTag? _player;

	/// <summary>
	/// Where nobody is played, the country the map modes about one country are of - the diplomatic, intel, theatre, air and naval
	/// modes and the convoys (docs/replay.md, section 6).
	/// </summary>
	public CCountryTag? Watched
	{
		get => _watched;
		set
		{
			if (_watched == value)
			{
				return;
			}
			_watched = value;
			if (_counters is not null)
			{
				_counters.AirMap.Player = Subject;
				_counters.NavalMap.Player = Subject;
			}
			if (IsInsideTree() && Player is null && _mode is MapMode.Diplomatic or MapMode.Intel or MapMode.Theatre or MapMode.Air or MapMode.Naval)
			{
				RefreshColours();
				RefreshModeIcons();
			}
		}
	}

	private CCountryTag? _watched;

	/// <summary>The country a map mode about one country is of: the player's, or the one watched.</summary>
	public CCountryTag? Subject => _player ?? _watched;

	/// <summary>
	/// Through whose eyes a map mode shows a province: the player's, or where the game is looked on at with nobody played its
	/// controller's, else its owner's, as the province view does.
	/// </summary>
	public CCountryTag? ViewerOf(CProvince province) => _player ?? (LooksOn ? province.Controller ?? province.Owner : null);

	/// <summary>
	/// A replay, or a game watched with nobody played, which looks on: any country's unit is selected by a click, and a
	/// right click orders nothing (docs/replay.md, section 6).
	/// </summary>
	public bool LooksOn { get; set; }

	/// <summary>Whose units a click on a port or an airfield picks: the player's, or anybody's where the game is looked on at.</summary>
	private CCountryTag? Picker => LooksOn ? null : Player;

	/// <summary>Who a unit clicked is selected for: the player, or where the game is looked on at its own owner, so that any may be.</summary>
	private CCountryTag? Selector(CUnit unit) => LooksOn ? unit.Owner : Player;

	/// <summary>
	/// Raised by a plain click on a province of land, before it is selected: a game watched is looked at through its holder
	/// from then on (docs/mechanics/observer.md, section 3).
	/// </summary>
	public event Action<int>? ProvinceClicked;

	/// <summary>
	/// Everybody who listens to the map let go of, for an interface made again over it. What is asked of the interface - the
	/// functions it sets - is set anew by the next.
	/// </summary>
	public void ForgetListeners()
	{
		backing_ProvinceHovered = null;
		backing_ProvinceSelected = null;
		backing_UnitSelected = null;
		UnitsOrdered = null;
		ProvinceAsked = null;
		GroupStored = null;
		BoxReleased = null;
		ProvinceClicked = null;
		CombatSelected = null;
		SelectionCleared = null;
		OwnModeLeft = null;
		TheatreEdited = null;
		CameraMoved = null;
	}

	/// <summary>Raised when the marker of a battle is clicked.</summary>
	public event Action<CCombat>? CombatSelected;

	/// <summary>
	/// Raised when everything selected is let go (<see cref="ClearSelection"/>), whether or not anything was: a battle
	/// is a thing selected too, which this map does not hold, and its window goes with the rest (combatview.md, section 1).
	/// </summary>
	public event Action? SelectionCleared;

	/// <summary>
	/// An enhanced game's Alt and a click, which opens the Wiki at what is under the pointer: the battle whose marker it
	/// is on, else the unit whose counter is on top there, else the province - answering whether it opened a page, the
	/// click otherwise going on as a click. Null in a faithful game, where Alt does nothing to a click (wiki.md, section 1).
	/// </summary>
	public Func<CCombat?, CUnit?, int, bool>? WikiClicked { get; set; }

	/// <summary>
	/// Notes the provinces a unit being placed may go in, or with null none: what a click on the map places it by. Its
	/// colours are the deploy menu's mode, <see cref="ShowDeployment"/>.
	/// </summary>
	public void ShowPlaces(IReadOnlyCollection<int>? places)
	{
		_places = places is null || places.Count == 0 ? null : new HashSet<int>(places);
	}

	/// <summary>
	/// Colours the map for the air orders window while it is up - the original's mode 15, in its map style 16, entered as
	/// the window opens and left as it closes; with null the window has closed (<c>docs/mechanics/fleetsandair.md</c>,
	/// section 4). A province the unit cannot reach is given nothing, every part of its colour nought, and the surface's
	/// shaders draw that as the original's do: the ground turned grey and darkened, the sea near black. Colours given while
	/// the window is up only paint again.
	/// </summary>
	public void ShowAirArea(Func<CProvince, CColor>? colours)
	{
		bool opening = _airArea is null && colours is not null;
		bool closing = _airArea is not null && colours is null;
		_airArea = colours;
		if (opening)
		{
			EnterOwnMode(MapMode.AirOrders);
		}
		else if (closing)
		{
			LeaveOwnMode();
		}
		else
		{
			RefreshColours();
		}
	}

	private Func<CProvince, CColor>? _airArea;

	/// <summary>The style the surface draws in: the mode's own.</summary>
	private int SurfaceStyle => CustomInFull ? FullStyle(CustomSource!) : Style(_mode);

	/// <summary>Whether the political map mode is what is shown, a mod's own figure in full not over it: told to the effects.</summary>
	private bool PoliticalShown => _mode == MapMode.Political && !CustomInFull;

	/// <summary>
	/// The style a weather figure in full colours is drawn in: the supply and infrastructure modes', as every other custom
	/// map mode's, in place of the terrain's own, which takes no province's colour - and for one shown of the sea the air
	/// mode's, whose water takes them too (custommapmodes.md, section 9).
	/// </summary>
	private static int FullStyle(Interface.Map.CCustomMapSource source) => source.Sea ? 18 : 9;

	/// <summary>
	/// Colours every province by the unit or the building being placed from the deploy menu - the original's mode 14 -
	/// or with null, it placed or let go, leaves that mode. Each line chosen enters it again, a second while the first
	/// is being placed too (<c>docs/mechanics/minimap.md</c>, section 4). Painted once, as the line is chosen
	/// (<c>docs/mechanics/buildinglines.md</c>, section 6).
	/// </summary>
	public void ShowDeployment(Func<CProvince, CColor>? colours)
	{
		bool placing = _deployment is not null;
		_deployment = colours;
		if (colours is not null)
		{
			EnterOwnMode(MapMode.Deployment);
		}
		else if (placing)
		{
			LeaveOwnMode();
		}
	}

	/// <summary>
	/// The modes the game's own three were entered from, the latest first: the original's push and pop. Leaving one sets
	/// the mode taken off the front as a button would - but a deploy menu's or air orders' mode taken off is the terrain,
	/// and the theatre editor's the theatre mode, as the original's table has it.
	/// </summary>
	private readonly List<MapMode> _entered = new();

	/// <summary>One of the game's own modes entered by itself, the mode it was in put first on the list.</summary>
	private void EnterOwnMode(MapMode own)
	{
		_entered.Insert(0, _mode);
		Mode = own;
	}

	/// <summary>The front of the list taken off and set, by the original's table.</summary>
	private void LeaveOwnMode()
	{
		if (_entered.Count == 0)
		{
			RefreshColours();
			return;
		}
		MapMode back = _entered[0];
		_entered.RemoveAt(0);
		Mode = back switch
		{
			MapMode.Deployment or MapMode.AirOrders => MapMode.Terrain,
			MapMode.TheatreEditor => MapMode.Theatre,
			_ => back,
		};
		// Set as a button sets it, the mode changing: its click (sound.md, section 7).
		OwnModeLeft?.Invoke();
	}

	/// <summary>Raised when one of the game's own modes is left for the mode taken off the list.</summary>
	public event Action? OwnModeLeft;

	/// <summary>Whether the map is in one of the game's own modes, which no button gives.</summary>
	public bool InOwnMode => _mode is MapMode.Deployment or MapMode.AirOrders or MapMode.TheatreEditor;

	private Func<CProvince, CColor>? _deployment;

	private CTheatreEditor? _theatreEditor;

	/// <summary>The original's map style for the theatre editor's mode 17 (<c>reversing/findings/FINDINGS-farmap.md</c>, A.3).</summary>
	private const int EditorStyle = 2;

	/// <summary>The theatre headquarters the theatre editor is open for, or null.</summary>
	public CUnit? TheatreEditing => _theatreEditor?.Headquarters;

	/// <summary>Raised when the theatre editor gives provinces to a theatre: its number, and the provinces in order.</summary>
	public event Action<int, int[]>? TheatreEdited;

	/// <summary>
	/// Opens the theatre editor for a theatre headquarters - the original's map mode 17, the minimap's buttons left as they
	/// are - or with null closes it, anything left gathered given to the theatre of the headquarters it was opened for
	/// (<c>docs/mechanics/attaching.md</c>, section 7).
	/// </summary>
	public void SetTheatreEditing(CUnit? headquarters)
	{
		bool wasOpen = _theatreEditor is not null;
		if (_theatreEditor is { } open)
		{
			Give(open, open.Headquarters);
		}
		_theatreEditor = headquarters is null ? null : new CTheatreEditor(headquarters);
		_box?.HideBox();
		// Mode 17, in the political mode's style, 2, entered as it opens and left as it closes; opened for another
		// headquarters while open, the mode stays.
		if (!wasOpen && headquarters is not null)
		{
			EnterOwnMode(MapMode.TheatreEditor);
		}
		else if (wasOpen && headquarters is null)
		{
			LeaveOwnMode();
		}
		else
		{
			RefreshColours();
		}
	}

	/// <summary>What the editor has gathered, given to the theatre heading the unit's chain, where there is one.</summary>
	private void Give(CTheatreEditor editor, CUnit unit)
	{
		int[] provinces = editor.Release();
		if (provinces.Length > 0 && CTheatreEditor.TheatreOf(_state, unit) is { } theatre)
		{
			TheatreEdited?.Invoke(theatre.Id, provinces);
		}
	}

	/// <summary>A point of the map in the positions file's frame, where y counts north: what a box is gathered in.</summary>
	private Vector2 PositionsFrame(Vector2 map) => new(map.X - 0.5f, _map.Height - 0.5f - map.Y);

	/// <summary>
	/// Asked with the province under a left click while a building is being placed: answers whether the click placed it.
	/// </summary>
	public Func<int, bool>? PlaceBuilding { get; set; }

	/// <summary>
	/// Given the province under a left click while a unit is being placed, to place it there. The click selects no
	/// province (provinceview.md, section 1).
	/// </summary>
	public Action<int>? PlaceUnit { get; set; }

	public MapMode Mode
	{
		get => _mode;
		set
		{
			// Ours, in the mod's look: the change faded in from the frame on screen (CMapViewTransitions).
			if (value != _mode)
			{
				FadeModeFrom();
			}
			_mode = value;
			if (_counters is not null)
			{
				_counters.AirMode = value == MapMode.Air;
				_counters.NavalMode = value == MapMode.Naval;
				_counters.ResourceMode = value == MapMode.Resources;
				_counters.WeatherMode = value == MapMode.Weather;
			}
			// Before the view is in the tree the mode is only noted: it enters drawing it, its surface made in that style alone.
			if (!IsInsideTree())
			{
				return;
			}
			if (_surface is not null)
			{
				_surface.Style = SurfaceStyle;
				_surface.TreeSnow = value == MapMode.Weather ? Snowed : null;
				_surface.PoliticalShown = PoliticalShown;
			}
			RefreshColours();
		}
	}

	/// <summary>
	/// Whether a province's trees are drawn snowed in the weather mode: its temperature below −5, strictly [exe]
	/// (<c>reversing/findings/FINDINGS-weathersim.md</c>, C.5).
	/// </summary>
	private bool Snowed(int province) =>
		province > 0 && province < _state.Provinces.Count && _state.Provinces[province].Weather.Temperature.Raw < -5000;

	/// <summary>Works out again what the air or the naval map mode draws over the map, when it is on: once a day.</summary>
	public void RefreshModeIcons()
	{
		if (_mode == MapMode.Air && _counters is not null)
		{
			_counters.AirMap.Refresh(_units.First);
		}
		// The naval mode's icons follow the week's battles a day at a time, as the original's do (mapmodes.md, section 11).
		if (_mode == MapMode.Naval && _counters is not null)
		{
			_counters.NavalMap.Refresh();
		}
	}

	/// <summary>
	/// The original's map style for a mode (<c>reversing/findings/FINDINGS-farmap.md</c>, A.3): 0 the terrain and weather
	/// modes, which draw the ground as it is, 18 the air mode, 9 supply and 2 the political - and ours for revolt risk,
	/// which the original's style for it was not read.
	/// </summary>
	private int Style(MapMode mode) => mode switch
	{
		MapMode.Terrain or MapMode.Weather => 0,
		MapMode.Supply or MapMode.Infrastructure or MapMode.Convoy => 9,
		MapMode.Air => 18,
		MapMode.Naval => 19,
		MapMode.Diplomatic => 6,
		// The air mode's style in an enhanced game, whose water takes the provinces' colours (mapmodes.md, section 6).
		MapMode.SimplifiedTerrain => _state is null ? CSimplifiedTerrainColours.PlainStyle : CSimplifiedTerrainColours.Style(_state),
		MapMode.Region => 8,
		MapMode.Intel => 12,
		MapMode.VictoryPoints => 13,
		MapMode.Theatre => 14,
		MapMode.Strength => 15,
		MapMode.Resources => 20,
		// The game's own three (FINDINGS-minimap.md, section 6): the deploy menu's 11, the air orders window's 16, and the
		// theatre editor's the political mode's 2.
		MapMode.Deployment => 11,
		MapMode.AirOrders => 16,
		MapMode.TheatreEditor => EditorStyle,
		_ => 2,
	};

	/// <summary>
	/// The map view last shown, for the interface that moves with the camera and the developer's logs; null where none is in
	/// the tree.
	/// </summary>
	public static CMapView? Shown { get; private set; }

	public override void _EnterTree()
	{
		Shown = this;
		FollowMapLook(true);
	}

	public override void _Ready()
	{
		// The surface is the keeper's child, not the view's, so that it outlives the view.
		if (_surface is not null)
		{
			_surface.Style = SurfaceStyle;
			_surface.PreparesTint = _state.Rules.Enhanced;
			_surface.PoliticalShown = PoliticalShown;
		}
		_material = new ShaderMaterial { Shader = GD.Load<Shader>(ShaderPath) };
		_provinceIds = BuildProvinceTexture();
		_material.SetShaderParameter(ShaderNamesMapView.N_province_ids, _provinceIds);
		_material.SetShaderParameter(ShaderNamesMapView.N_map_size, new Vector2I(_map.Width, _map.Height));
		Material = _material;

		int rows = (_map.ProvinceCount + PaletteWidth - 1) / PaletteWidth;
		_paletteRows = rows;
		_paletteBytes = new byte[PaletteWidth * rows * 4];
		_stripeBytes = new byte[PaletteWidth * rows * 4];
		_paletteImage = Image.CreateEmpty(PaletteWidth, rows, false, Image.Format.Rgba8);
		_paletteTexture = ImageTexture.CreateFromImage(_paletteImage);
		_material.SetShaderParameter(ShaderNamesMapView.N_palette, _paletteTexture);
		_stripeImage = Image.CreateEmpty(PaletteWidth, rows, false, Image.Format.Rgba8);
		_stripeTexture = ImageTexture.CreateFromImage(_stripeImage);
		_material.SetShaderParameter(ShaderNamesMapView.N_stripe_palette, _stripeTexture);
		// A texel a province, lit where it is selected: every selected province is outlined (provinceview.md, section 1).
		_selectionImage = Image.CreateEmpty(PaletteWidth, rows, false, Image.Format.R8);
		_selectionTexture = ImageTexture.CreateFromImage(_selectionImage);
		_material.SetShaderParameter(ShaderNamesMapView.N_selection, _selectionTexture);

		// The stripes are the original's own picture, and without it nothing is striped.
		if (_textures?.LoadImage(StripesPath) is { } stripes)
		{
			_material.SetShaderParameter(ShaderNamesMapView.N_stripes, ImageTexture.CreateFromImage(StripeMask(stripes)));
			_material.SetShaderParameter(ShaderNamesMapView.N_has_stripes, true);
		}
		RefreshColours();

		_camera = new Camera2D { Position = new Vector2(_map.Width / 2f, _map.Height / 2f) };
		AddChild(_camera);
		_camera.MakeCurrent();
		if (_battles is not null)
		{
			AddChild(_battles);
		}
		// The names are drawn before the units' layers, as the original's scene draws them (FINDINGS-mapdraw.md, C.1).
		if (_names is not null)
		{
			AddChild(_names);
		}
		if (_provinceNames is not null)
		{
			AddChild(_provinceNames);
		}
		if (_counters is not null)
		{
			_counters.Selection = _units;
			_counters.SelectionLost += () => UnitsChanged(keepGroup: true);
			AddChild(_counters);
		}
		// The drag box, over the counters.
		_box = new CSelectionBox { Name = "SelectionBox", Visible = false };
		AddChild(_box);
		// The battle plans over the counters and the box, their arrows and icons and then their words, as the original draws them
		// after both (battleplans.md, section 11).
		if (_surface is { } surface)
		{
			_planPicture = new CBattlePlanPicture { Name = "BattlePlanPicture", Visible = false };
			_planPicture.Setup(surface.PlanPicture, new Vector2(_map.Width, _map.Height));
			AddChild(_planPicture);
		}
		if (PlanSigns is not null)
		{
			AddChild(PlanSigns);
		}
		// The texts of messages are drawn late, over the counters.
		if (_mapTexts is not null)
		{
			AddChild(_mapTexts);
		}
		SetZoom(MinZoom());
		_viewHeight = GetViewportRect().Size.Y;
		GetViewport().SizeChanged += ViewResized;
	}

	public override void _Notification(int what)
	{
		// A view freed lets go of the surface it drew through, which outlives it (CMapSurfaceKeeper), and of what it gave
		// the surface to ask of its game (CMapSurface.LetGo).
		if (what == NotificationPredelete)
		{
			_held?.LetGo(this);
		}
	}

	public override void _ExitTree()
	{
		FollowMapLook(false);
		if (Shown == this)
		{
			Shown = null;
		}
		if (GetViewport() is { } viewport)
		{
			viewport.SizeChanged -= ViewResized;
		}
	}

	/// <summary>How high the canvas was, in its units, when the camera last went by it.</summary>
	private float _viewHeight;

	/// <summary>
	/// The canvas changed its size - the interface's scale chosen anew (gameoptions.md, section 3), or the window's
	/// shape. The camera keeps its height, which is the ground it shows from north to south: the map is no part of
	/// the interface, and a larger interface is not a nearer map. The zoom is canvas units to a map pixel, so it
	/// changes as the canvas's height does.
	/// </summary>
	private void ViewResized()
	{
		float height = GetViewportRect().Size.Y;
		if (_viewHeight > 0f && height > 0f && !Mathf.IsEqualApprox(height, _viewHeight))
		{
			SetZoom(_camera.Zoom.X * height / _viewHeight);
		}
		else
		{
			ClampCamera();
		}
		_viewHeight = height;
	}

	public override void _Draw()
	{
		// Over the original's surface nothing of the flat map is drawn: it draws the borders, the sea zones' and the selection
		// itself (docs/mechanics/mapdraw.md, section 6). The flat map is drawn only where the install has no quad cache.
		if (_surface is not null)
		{
			return;
		}
		DrawRect(new Rect2(-_map.Width, 0, _map.Width * 3, _map.Height), Colors.White);
	}

	/// <summary>
	/// The stripes as a picture whose alpha is how much of the second colour a point
	/// takes, with smaller copies of itself for the map seen from far off. The original's
	/// file keeps its stripes in a format whose see-through points are black: where a
	/// decoder hands that back with no alpha at all, the brightest channel stands for it.
	/// </summary>
	private static Image StripeMask(Image source)
	{
		var picture = (Image)source.Duplicate();
		if (picture.IsCompressed())
		{
			picture.Decompress();
		}
		picture.Convert(Image.Format.Rgba8);
		bool hasAlpha = picture.DetectAlpha() != Image.AlphaMode.None;
		var mask = Image.CreateEmpty(picture.GetWidth(), picture.GetHeight(), false, Image.Format.Rgba8);
		for (int y = 0; y < picture.GetHeight(); y++)
		{
			for (int x = 0; x < picture.GetWidth(); x++)
			{
				Color pixel = picture.GetPixel(x, y);
				float amount = hasAlpha ? pixel.A : Mathf.Max(pixel.R, Mathf.Max(pixel.G, pixel.B));
				mask.SetPixel(x, y, new Color(1f, 1f, 1f, amount));
			}
		}
		mask.GenerateMipmaps();
		return mask;
	}

	/// <summary>
	/// The id raster as a texture. Each id is split over two channels, and the rows are
	/// turned over on the way: the raster counts y north and a texture counts it down.
	/// </summary>
	private ImageTexture BuildProvinceTexture()
	{
		int width = _map.Width;
		int height = _map.Height;
		ReadOnlySpan<ushort> raster = _map.Raster;
		var bytes = new byte[width * height * 2];

		for (int y = 0; y < height; y++)
		{
			ReadOnlySpan<ushort> source = raster.Slice(y * width, width);
			Span<byte> target = bytes.AsSpan(_map.DisplayRow(y) * width * 2, width * 2);
			for (int x = 0; x < width; x++)
			{
				target[x * 2] = (byte)source[x];
				target[x * 2 + 1] = (byte)(source[x] >> 8);
			}
		}

		return ImageTexture.CreateFromImage(
			Image.CreateFromData(width, height, false, Image.Format.Rg8, bytes));
	}

	/// <summary>The source an enhanced game's custom map mode shades the land by, or none (custommapmodes.md).</summary>
	public Interface.Map.CCustomMapSource? CustomSource { get; private set; }

	/// <summary>The map mode whose button listed <see cref="CustomSource"/>: it is shown in that mode alone.</summary>
	public MapMode CustomHost { get; private set; }

	/// <summary>The palette <see cref="CustomSource"/> is shaded in.</summary>
	public string CustomPalette { get; private set; } = Interface.Map.CCustomMapColours.Green;

	/// <summary>The scale the last colouring worked out for <see cref="CustomSource"/>, which its legend writes out.</summary>
	public Interface.Map.CCustomMapScale? CustomScale { get; private set; }

	/// <summary>
	/// Whether a custom source with colours of its own - a weather figure - is only shaded over the map as its host mode draws
	/// it, the ground, the water and the mode's pictures kept, rather than drawn in full as every other source is
	/// (custommapmodes.md, section 9): the player's choice, which shows at once.
	/// </summary>
	public bool CustomShaded
	{
		get => _customShaded;
		set
		{
			if (_customShaded == value)
			{
				return;
			}
			_customShaded = value;
			if (CustomShown?.Ramp is not null)
			{
				Mode = _mode;
			}
		}
	}

	private bool _customShaded = true;

	/// <summary>The custom source where its host mode is up.</summary>
	private Interface.Map.CCustomMapSource? CustomShown => CustomSource is not null && CustomHost == _mode ? CustomSource : null;

	/// <summary>Whether a source with colours of its own is up and drawn in full.</summary>
	private bool CustomInFull => !_customShaded && CustomShown?.Ramp is not null;

	/// <summary>The raster of the provinces as a texture, which the surface's tint of the sea reads too.</summary>
	private ImageTexture _provinceIds = null!;

	/// <summary>The tint's colours, a province's four bytes at id × 4.</summary>
	private byte[] _tintBytes = Array.Empty<byte>();

	/// <summary>Whether the hour has changed what a weather figure's colours show, and how long ago they were last made.</summary>
	private bool _customDue;
	private double _sinceCustom;

	/// <summary>A weather figure's colours are made again at most four times a second, as the borders are.</summary>
	private const double CustomInterval = 0.25;

	/// <summary>An hour has gone by: a weather figure shown is coloured again, where the game's own weather mode is not (weather.md, section 6).</summary>
	public void HourPassed() => _customDue |= CustomShown?.Ramp is not null;

	/// <summary>
	/// The surface given what a weather figure shades over it, or nothing where none is up or it is drawn in full. The flat
	/// map, with no surface, has it in its colours (<see cref="Shaded"/>).
	/// </summary>
	private void RefreshTint()
	{
		var started = Debug.CFrameSections.Start();
		RefreshTintCore();
		Debug.CFrameSections.Stop(TintSection, started);
	}

	private static readonly int TintSection = Debug.CFrameSections.Register("map tint");

	/// <summary>
	/// A colour laid over each province, its alpha how much of it, over whatever mode is up: the map inspector's views
	/// (<c>docs/mapinspector.md</c>, section 4); null for none. <see cref="RefreshColours"/> after setting it.
	/// </summary>
	public Func<int, Color?>? Shading { get; set; }

	private byte[]? _hatched;
	private float _hatchStrength;
	private CMapSurface? _hatchedOn;

	/// <summary>
	/// Seas hatched in colours of their own over whatever mode is up (<c>docs/mechanics/ownconvoys.md</c>, section 7), or none
	/// of them; the flat map has no hatching. The caller says it again only as one changes.
	/// </summary>
	/// <param name="strength">How much of the lines is laid, nought to one.</param>
	public void HatchSeas(IReadOnlyCollection<(int Sea, Color Colour)> seas, float strength)
	{
		_hatched = seas.Count == 0 ? null : new byte[_map.ProvinceCount * 4];
		_hatchStrength = strength;
		if (_hatched is { } bytes)
		{
			// Every other sea too, by half an alpha: the line round a marked one runs along those and not along the land.
			foreach (CProvince province in _state.Provinces)
			{
				if (province.IsSea)
				{
					bytes[province.Id * 4 + 3] = 128;
				}
			}
			foreach ((int sea, Color colour) in seas)
			{
				PutColour(bytes, sea, colour);
			}
		}
		_hatchedOn = null;
		ApplyHatch();
	}

	/// <summary>The hatching put on the surface, again where that is another one.</summary>
	private void ApplyHatch()
	{
		CMapSurface? surface = _surface;
		if (!ReferenceEquals(surface, _hatchedOn))
		{
			_hatchedOn = surface;
			surface?.SetHatch(_hatched, _hatchStrength, _provinceIds);
		}
	}

	private void RefreshTintCore()
	{
		if (_surface is null)
		{
			return;
		}
		if (Shading is { } shading)
		{
			if (_tintBytes.Length != _map.ProvinceCount * 4)
			{
				_tintBytes = new byte[_map.ProvinceCount * 4];
			}
			for (int id = 1; id < _map.ProvinceCount; id++)
			{
				PutColour(_tintBytes, id, shading(id) ?? new Color(0, 0, 0, 0));
			}
			_surface.SetTint(_tintBytes, _provinceIds);
			return;
		}
		if (CustomShown is not { Ramp: not null } source || !_customShaded || CustomScale is not { } scale)
		{
			_surface.SetTint(null);
			return;
		}
		if (_tintBytes.Length != _map.ProvinceCount * 4)
		{
			_tintBytes = new byte[_map.ProvinceCount * 4];
		}
		for (int id = 1; id < _map.ProvinceCount; id++)
		{
			Color colour = Interface.Map.CCustomMapColours.Over(_state, _state.Provinces[id], source, scale) is { } laid
				? new Color(laid.Colour.R, laid.Colour.G, laid.Colour.B, laid.Strength) : new Color(0, 0, 0, 0);
			PutColour(_tintBytes, id, colour);
		}
		_surface.SetTint(_tintBytes, _provinceIds);
	}

	/// <summary>The flat map's colour with a weather figure shaded over it, as the surface's tint would be.</summary>
	private Color Shaded(CProvince province, Color ground) => _surface is null && Shading?.Invoke(province.Id) is { } laidOver
		? ground.Lerp(new Color(laidOver.R, laidOver.G, laidOver.B), laidOver.A) :
		_surface is null && _customShaded && CustomShown is { } source && CustomScale is { } scale
		&& Interface.Map.CCustomMapColours.Over(_state, province, source, scale) is { } laid
			? ground.Lerp(new Color(laid.Colour.R, laid.Colour.G, laid.Colour.B), laid.Strength) : ground;

	/// <summary>Shows a custom source in its host mode, which is set with it.</summary>
	public void SetCustom(Interface.Map.CCustomMapSource source, MapMode host, string palette)
	{
		CustomSource = source;
		CustomScale = null;
		CustomHost = host;
		CustomPalette = Interface.Map.CCustomMapColours.Palette(palette);
		Mode = host;
	}

	/// <summary>The host mode as the game has it again.</summary>
	public void ClearCustom()
	{
		if (CustomSource is null)
		{
			return;
		}
		CustomSource = null;
		CustomScale = null;
		if (IsInsideTree())
		{
			// The host's own style again, which a weather figure in full had changed.
			if (_surface is not null)
			{
				_surface.Style = SurfaceStyle;
				_surface.PoliticalShown = PoliticalShown;
			}
			RefreshColours();
		}
	}

	/// <summary>
	/// A developer's colours for provinces, over every mode: a province it answers for takes its ground and stripes, any
	/// other the mode's. The AI debugger's (docs/aidebug.md, section 4); null otherwise. Call
	/// <see cref="RefreshColours"/> after setting it.
	/// </summary>
	public Func<int, (Color Ground, Color? Stripe)?>? OverrideColours { get; set; }

	/// <summary>
	/// Recolours every province from the game state, by the current mode: its holder's
	/// colour, striped with its owner's where that is another country, or its terrain's,
	/// on land, and one colour for all the sea. Call it again whenever what the mode
	/// shows changes.
	/// </summary>
	private static readonly int ColoursSection = Debug.CFrameSections.Register("map colours");

	public void RefreshColours()
	{
		var started = Debug.CFrameSections.Start();
		RefreshColoursCore();
		UpdateFronts();
		Debug.CFrameSections.Stop(ColoursSection, started);
	}

	private void RefreshColoursCore()
	{
		Dictionary<int, (CColor Ground, CColor Stripes)>? air = _mode == MapMode.Air && _airArea is null
			? CAirMapColours.Build(_state, Subject)
			: null;
		// The naval mode colours the sea as the air mode does (mapmodes.md, section 11), the theatre mode by the player's theatres.
		Dictionary<int, (CColor Ground, CColor Stripes)>? naval = _mode == MapMode.Naval && _airArea is null
			? CNavalMapColours.Build(_state, Subject)
			: null;
		Dictionary<int, CColor>? theatres = _mode == MapMode.Theatre ? CTheatreMapColours.Build(_state, Subject, RegionColours) : null;
		Dictionary<int, List<CUnit>>? landUnits = null;
		// An enhanced game's custom source, in its host mode: its scale made again with every colouring.
		// One with colours of its own has fixed bands, kept while it is up, so that the legend is not written again by the hour.
		Interface.Map.CCustomMapSource? custom = CustomShown;
		Interface.Map.CCustomMapScale? customScale = custom is null ? null
			: custom.Ramp is not null && CustomScale is { } kept ? kept : Interface.Map.CCustomMapScale.Of(_state, custom);
		if (custom is not null)
		{
			CustomScale = customScale;
		}
		Interface.Map.CFactionMapColours? factions = custom?.Factions?.Invoke(_state);
		bool changed = false;
		bool knowledgeInAlpha = _surface?.KnowledgeInAlpha == true;
		Func<Sim.Countries.CCountry, CColor>? countryColour = _surface?.CountryColour;
		byte[]? light = knowledgeInAlpha ? BeginLight() : null;
		for (int id = 0; id < _map.ProvinceCount; id++)
		{
			CProvince province = _state.Provinces[id];
			CCountryTag? viewer = ViewerOf(province);
			Color colour;
			Color? stripe = null;
			bool dimmed = false, seen = false;
			if (id == 0)
			{
				colour = NothingColour;
			}
			// The AI debugger's colours, over whatever mode is up while it asks for them (docs/aidebug.md, section 4).
			else if (OverrideColours?.Invoke(id) is { } over)
			{
				colour = over.Ground;
				stripe = over.Stripe;
			}
			// The game's own three colour only while their mode is up: a button pressed over one gives its mode's colours.
			else if (_mode == MapMode.Deployment && _deployment is not null)
			{
				colour = _deployment(province).ToGodot();
			}
			else if (_mode == MapMode.TheatreEditor && _theatreEditor is not null && Player is { } editing && !province.IsSea)
			{
				colour = _theatreEditor.Colour(_state, editing, province, RegionColours).ToGodot();
			}
			else if (_mode == MapMode.AirOrders && _airArea is not null)
			{
				colour = AirAreaOver(province, _airArea(province));
			}
			else if (air is not null)
			{
				// The air map mode colours the sea as well. Ours, after the original's shaders
				// as far as they were looked at: on land each colour is laid at its alpha over
				// the ground's colour turned grey, and on the sea at the water's 0.8.
				(CColor ground, CColor stripes) = air.TryGetValue(id, out var both)
					? both
					: (CAirMapColours.Grey, CAirMapColours.Grey);
				colour = AirOver(province, ground);
				stripe = AirOver(province, stripes);
			}
			else if (naval is not null)
			{
				(CColor ground, CColor stripes) = naval.TryGetValue(id, out var both)
					? both
					: (CNavalMapColours.Grey, CNavalMapColours.Grey);
				colour = AirOver(province, ground);
				stripe = AirOver(province, stripes);
			}
			else if (province.IsSea && _mode == MapMode.SimplifiedTerrain && CSimplifiedTerrainColours.ColoursSea(_state))
			{
				// An enhanced game's: the sea in its terrain's colour, handed on as the air mode's colours are.
				colour = AirOver(province, CSimplifiedTerrainColours.Of(_state, province, viewer));
			}
			else if (province.IsSea && custom is { Sea: true } && customScale is not null && CustomInFull)
			{
				// A weather figure in full, over the water as the air mode's colours are.
				colour = AirOver(province, Interface.Map.CCustomMapColours.Of(_state, province, viewer, custom, customScale, CustomPalette));
			}
			else if (province.IsSea)
			{
				colour = Shaded(province, SeaColour);
			}
			else if (factions is not null)
			{
				(CColor ground, CColor stripes) = factions.Of(province);
				colour = ground.ToGodot();
				stripe = stripes.ToGodot();
			}
			else if (custom is not null && customScale is not null && (custom.Ramp is null || CustomInFull))
			{
				colour = Interface.Map.CCustomMapColours.Of(_state, province, viewer, custom, customScale, CustomPalette).ToGodot();
			}
			else if (_mode == MapMode.Terrain)
			{
				colour = Shaded(province, province.Terrain?.Color.ToGodot() ?? UnownedColour);
			}
			else if (_mode == MapMode.Supply)
			{
				(CColor ground, CColor stripes) = CSupplyMapColours.Of(_state, province, viewer);
				colour = ground.ToGodot();
				stripe = stripes.ToGodot();
			}
			else if (_mode == MapMode.Convoy)
			{
				colour = CConvoyMapColours.Ground(_state, province, Subject).ToGodot();
			}
			else if (_mode == MapMode.Revolt)
			{
				colour = CRevoltMapColours.Of(_state, province, viewer).ToGodot();
			}
			else if (_mode == MapMode.Weather)
			{
				colour = Shaded(province, CWeatherMapColours.Of(_state, province, viewer).ToGodot());
			}
			else if (_mode == MapMode.Infrastructure)
			{
				colour = CInfrastructureMapColours.Of(_state, province, viewer).ToGodot();
			}
			else if (_mode == MapMode.VictoryPoints)
			{
				colour = CVictoryPointMapColours.Of(_state, province, viewer).ToGodot();
			}
			else if (_mode == MapMode.Strength)
			{
				landUnits ??= CStrengthMapColours.LandUnits(_state);
				colour = CStrengthMapColours.Of(_state, province, viewer, landUnits).ToGodot();
			}
			else if (_mode == MapMode.Resources)
			{
				(CColor ground, CColor stripes) = CResourceMapColours.Of(_state, province, viewer);
				colour = ground.ToGodot();
				stripe = stripes.ToGodot();
				dimmed = true;
			}
			else if (_mode == MapMode.SimplifiedTerrain)
			{
				colour = CSimplifiedTerrainColours.Of(_state, province, viewer).ToGodot();
				dimmed = true;
			}
			else if (_mode == MapMode.Region)
			{
				dimmed = true;
				colour = (_continentPainting
					? CRegionMapColours.OfContinent(_state, province, viewer, ContinentColours)
					: CRegionMapColours.Of(_state, province, viewer, RegionColours)).ToGodot();
			}
			else if (_mode == MapMode.Diplomatic)
			{
				(CColor ground, CColor stripes) = CDiplomaticMapColours.Of(_state, province, Subject);
				colour = ground.ToGodot();
				stripe = stripes.ToGodot();
			}
			else if (_mode == MapMode.Intel)
			{
				colour = CIntelMapColours.Of(_state, province, Subject).ToGodot();
			}
			else if (theatres is not null)
			{
				dimmed = true;
				float b = CVictoryPointMapColours.Brightness(_state, province, viewer);
				colour = (theatres.TryGetValue(id, out CColor painted)
					? CSimplifiedTerrainColours.Scaled(painted, b)
					: new CColor(0.5f * b, 0.5f * b, 0.5f * b)).ToGodot();
			}
			else
			{
				// The controller's colour with the owner's as the thin stripes - the other way round in the lobby
				// (mapmodes.md, section 1).
				(CColor ground, CColor stripes) = CPoliticalMapColours.Of(_state, province, viewer, IsLobby, countryColour);
				colour = ground.ToGodot();
				stripe = stripes.ToGodot();
				dimmed = !IsLobby;
			}
			// Where the effect files draw the mod's own map colours, what the player knows of the province goes in the
			// colours' alpha, their own brightness kept, for the files to show as they choose (shaders.md, section 2).
			if (dimmed && knowledgeInAlpha)
			{
				float b = CVictoryPointMapColours.Brightness(_state, province, Player);
				colour = Undimmed(colour, b);
				stripe = stripe is { } s ? Undimmed(s, b) : null;
				seen = b > 0.75f;
			}
			if (light is not null && !province.IsSea)
			{
				light[id] = LightOn(province, seen);
			}
			changed |= PutColour(_paletteBytes, id, colour);
			changed |= PutColour(_stripeBytes, id, stripe ?? colour);
		}
		// The images and their textures are given the bytes only where a province's colour is not what it was.
		if (changed || !_paletteSet)
		{
			_paletteSet = true;
			_paletteImage.SetData(PaletteWidth, _paletteRows, false, Image.Format.Rgba8, _paletteBytes);
			_stripeImage.SetData(PaletteWidth, _paletteRows, false, Image.Format.Rgba8, _stripeBytes);
			_paletteTexture.Update(_paletteImage);
			_stripeTexture.Update(_stripeImage);
		}
		// The AI debugger's colours are a developer's and drawn unfogged: an AI country's theatre lies mostly where the
		// player knows little.
		var surface = Debug.CFrameSections.Start();
		_surface?.SetColours(_paletteBytes, _stripeBytes, OverrideColours is null ? KnownWell : _ => 1f);
		if (light is not null)
		{
			_surface!.SetLight(light, _mapLook.Lamp!);
		}
		LightNames(light);
		Debug.CFrameSections.Stop(SurfaceColoursSection, surface);
		RefreshTint();
		// The borders follow at most four times a second: at the top speed of a war, hands change most hours.
		_bordersDirty = true;
		RefreshNames();
	}

	private static readonly int SurfaceColoursSection = Debug.CFrameSections.Register("surface colours");
	private static readonly int BordersSection = Debug.CFrameSections.Register("borders refresh");

	/// <summary>
	/// A province's colour written into a palette's bytes as the engine's <c>Image.SetPixel</c> writes an RGBA8 texel - each
	/// channel times 255, kept between 0 and 255 and cut to a whole byte, not rounded - answering whether any of its four
	/// bytes changed.
	/// </summary>
	/// <summary>A colour dimmed by how little is known of its province brought back to its own, that brightness its alpha.</summary>
	private static Color Undimmed(Color colour, float b)
	{
		return b <= 0f ? colour : new Color(Math.Min(colour.R / b, 1f), Math.Min(colour.G / b, 1f), Math.Min(colour.B / b, 1f), b);
	}

	private static bool PutColour(byte[] bytes, int id, Color colour)
	{
		int at = id * 4;
		byte r = (byte)Math.Clamp(colour.R * 255.0, 0.0, 255.0);
		byte g = (byte)Math.Clamp(colour.G * 255.0, 0.0, 255.0);
		byte b = (byte)Math.Clamp(colour.B * 255.0, 0.0, 255.0);
		byte a = (byte)Math.Clamp(colour.A * 255.0, 0.0, 255.0);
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
	/// Whether the player knows a province at 2 or more, which the surface draws unfogged (<c>mapdraw.md</c>, section 5);
	/// with nobody playing, every province.
	/// </summary>
	private float KnownWell(int id)
	{
		if (Player is not { } player || id <= 0 || id >= _state.Provinces.Count)
		{
			return 1f;
		}
		return CShownIntel.Level(_state, _state.Provinces[id], player) >= KnownWellLevel ? 1f : 0f;
	}

	private const int KnownWellLevel = 2;

	/// <summary>How much of a province's colour the original's water shader lays over the sea.</summary>
	private const float WaterTakes = 0.8f;

	/// <summary>
	/// An air or naval map mode colour as it is handed on. The surface's shaders - the install's terrain_2_0.fx and water.fx,
	/// the sea's Color techniques - grey the ground and lay the colour over the land and the water themselves, so the surface
	/// is given the colour as it is; only the flat map, with no surface, is given it laid over the sea or the ground turned
	/// grey here, a stand-in for those shaders.
	/// </summary>
	private Color AirOver(CProvince province, CColor air)
	{
		var colour = new Color(air.R, air.G, air.B);
		if (_surface is not null)
		{
			// Its alpha with it: the lookups and the sea's rasters carry it in these styles (mapdraw.md, section 5.1).
			return new Color(air.R, air.G, air.B, air.A);
		}
		if (province.IsSea)
		{
			return SeaColour.Lerp(colour, WaterTakes);
		}
		Color terrain = province.Terrain?.Color.ToGodot() ?? UnownedColour;
		float grey = terrain.Luminance;
		return new Color(grey, grey, grey).Lerp(colour, air.A);
	}

	/// <summary>
	/// An air orders window's colour as it is handed on: to the surface as it is, alpha and all, its shaders drawing
	/// "nothing" as the original's do; to the flat map, with no surface, a province given nothing as those shaders would
	/// draw it - the ground turned grey and darkened, the sea a fifth of its colour - and any other colour flat.
	/// </summary>
	private Color AirAreaOver(CProvince province, CColor air)
	{
		if (_surface is not null || air != CAirAreaColours.Nothing)
		{
			return new Color(air.R, air.G, air.B, air.A);
		}
		if (province.IsSea)
		{
			Color sea = SeaColour * CAirAreaColours.NothingOverSea;
			return new Color(sea.R, sea.G, sea.B);
		}
		Color terrain = province.Terrain?.Color.ToGodot() ?? UnownedColour;
		float grey = CAirAreaColours.NothingOverLand(terrain.Luminance);
		return new Color(grey, grey, grey);
	}

	// --- the camera ---

	/// <summary>The zoom at which the whole height of the map just fits the screen.</summary>
	private float MinZoom()
	{
		return GetViewportRect().Size.Y / _map.Height;
	}

	/// <summary>
	/// The closest the map is seen from: as close as the original's camera goes. Ours for
	/// the other end: the original's camera stops at twice the height of its far view,
	/// and here the whole map can be seen at once.
	/// </summary>
	private float MaxZoom()
	{
		return CMapCamera.ZoomAt(_leastHeight, GetViewportRect().Size.Y);
	}

	private float _leastHeight = CMapCamera.LowestHeight;

	/// <summary>The console's <c>debug minzoom</c>: the lowest height the camera comes down to.</summary>
	private CPlanMarkerLayer? _planMarkers;

	/// <summary>Each unit's drawn front line, by the area it was built from.</summary>
	private readonly Dictionary<CUnit, List<int>> _fronts = new();

	/// <summary>
	/// A line goes with its unit's selection or its agent, and comes when a single headquarters of the player's is selected under an AI,
	/// or when its area changes; an area gone empty leaves the line as it was (mapunits.md, section 11).
	/// </summary>
	private void UpdateFrontLines()
	{
		if (_surface is null)
		{
			return;
		}
		foreach (CUnit unit in _fronts.Keys.ToArray())
		{
			if (!_units.Contains(unit) || CAgents.HighestAutomated(unit) is null)
			{
				_fronts.Remove(unit);
				_surface.ClearFront(unit.Id);
			}
		}
		if (_units.Single is not { } selected || selected.Owner != _player || CAgents.HighestAutomated(selected) is null || selected.Plan.Area.Count == 0
			|| (_fronts.TryGetValue(selected, out List<int>? built) && built.SequenceEqual(selected.Plan.Area)))
		{
			return;
		}
		_fronts[selected] = selected.Plan.Area.ToList();
		_surface.SetFront(selected.Id, CFrontLines.Build(_state, selected, province =>
		{
			CProvince shown = _state.Province(province);
			return new System.Numerics.Vector2(shown.CentreX, shown.CentreY);
		}));
	}

	/// <summary>The console's <c>debug render</c>: the bits of the map's layers left on.</summary>
	public int RenderLayers
	{
		get => _renderLayers;
		set
		{
			_renderLayers = value;
			_surface?.SetLayers((value & 0x1) != 0, (value & 0x2) != 0, (value & 0x80) != 0, (value & 0x100) != 0, (value & 0x200) != 0);
			if (_provinceNames is not null)
			{
				_provinceNames.Visible = TextShown;
			}
		}
	}

	private int _renderLayers = 0xFFFF;

	private bool TextShown => (_renderLayers & 0x8) != 0;

	/// <summary>The bits of the map's layers the mode shown leaves on [exe].</summary>
	public int ModeLayers => _mode switch
	{
		MapMode.Terrain => 0xFFFF,
		MapMode.Political or MapMode.Revolt => 0xFFBE,
		MapMode.Weather => 0xFFBB,
		MapMode.Resources => 0xFFAA,
		MapMode.Air or MapMode.Naval => 0xFF9A,
		_ => 0xFFBA,
	};

	/// <summary>Where the camera stands and how near, for the session that takes the game over.</summary>
	public (Vector2 Centre, float Zoom) View
	{
		get => (_camera.Position, _camera.Zoom.X);
		set
		{
			StopEase(height: true);
			_camera.Position = value.Centre;
			SetZoom(value.Zoom);                                // the borders' shading with the zoom, as every other zoom sets it
		}
	}

	public void SetLeastHeight(int height)
	{
		_leastHeight = height;
	}

	private void SetZoom(float zoom)
	{
		zoom = Mathf.Clamp(zoom, MinZoom(), MaxZoom());
		_camera.Zoom = new Vector2(zoom, zoom);
		_material.SetShaderParameter(ShaderNamesMapView.N_province_border, Mathf.SmoothStep(1.2f, 2.5f, zoom));
		ClampCamera();
	}

	/// <summary>
	/// Keeps the view on the map from north to south, and folds the camera back onto
	/// the middle copy of the map from east to west. The fold moves it by exactly one
	/// map width, so nothing on screen changes.
	/// </summary>
	private void ClampCamera()
	{
		float halfHeight = GetViewportRect().Size.Y / _camera.Zoom.Y / 2f;
		Vector2 position = _camera.Position;
		position.X = Mathf.PosMod(position.X, _map.Width);
		position.Y = halfHeight * 2f >= _map.Height
			? _map.Height / 2f
			: Mathf.Clamp(position.Y, halfHeight, _map.Height - halfHeight);
		_camera.Position = position;

		Vector2 seen = GetViewportRect().Size / _camera.Zoom;
		var view = new Rect2(position - seen / 2f, seen);
		// Leant, the counters drawn where their places show on its ground, over all it sees (CLeanView).
		if (UpdateLean() is { } lean)
		{
			(System.Numerics.Vector2 min, System.Numerics.Vector2 max) = lean.Seen();
			view = new Rect2(min.X, min.Y, max.X - min.X, max.Y - min.Y);
		}
		_counters?.ViewChanged(_camera.Zoom.X, view);
		_surface?.SetView(position, _camera.Zoom.X, GetViewportRect().Size, ShownTilt, ShownTurn);
		CameraMoved?.Invoke();
	}

	/// <summary>
	/// Ours, for a mod's lobby (<c>docs/mechanics/frontendlook.md</c>, section 7): how far the map's 3D camera leans back
	/// from looking straight down, in radians. What is drawn flat over the map - the names, the counters, the texts and
	/// the box - cannot lean with it, and fades out as it leans. Nought everywhere else.
	/// </summary>
	public float Tilt { get; set; }

	/// <summary>The mod's map look, where it has the camera lean when close (<see cref="CMapLook.TiltAt"/>).</summary>
	private CMapLook _mapLook = CMapLook.None;

	/// <summary>
	/// How far the camera leans for the height, where the mod's map look asks and the effect files draw its map (the
	/// player's Legacy map off): nought otherwise (<c>docs/mechanics/mapdraw.md</c>, section 9).
	/// </summary>
	private float CloseTilt => _surface is { KnowledgeInAlpha: true } ? _mapLook.TiltAt(CameraHeight) : 0f;

	/// <summary>
	/// The leant camera's view for what is drawn over the map, made for the camera as it stands: the counters and the
	/// buildings stand on its ground (CUnitCounters.Lean), and the names, the plans, the texts, the box and the hierarchy's
	/// lines are laid on it by MapLean.gdshader - where the height leans it; the lobby's arrival fades them instead, as
	/// it was made to. Null, and every layer flat, with no lean.
	/// </summary>
	private CLeanView? UpdateLean()
	{
		float tilt = ShownTilt;
		CLeanView? lean = null;
		// Asked some times a frame, by each step that may have moved the camera: made again only where one has.
		var stands = (_camera.Position, _camera.Zoom.X, GetViewportRect().Size, tilt, ShownTurn);
		bool moved = _leanMade is null || stands != _leanStands;
		if (tilt > 0f && !moved)
		{
			lean = _leanMade;
		}
		else if (tilt > 0f)
		{
			Vector2 size = GetViewportRect().Size;
			lean = new CLeanView(new System.Numerics.Vector2(_camera.Position.X, _camera.Position.Y), _camera.Zoom.X,
				new System.Numerics.Vector2(size.X, size.Y), _map.Width, _map.Height, tilt, ShownTurn);
		}
		(_leanMade, _leanStands) = (lean, stands);
		if (_counters is not null)
		{
			_counters.Lean = lean;
		}
		bool drape = lean is not null && Tilt <= 0f;
		if (drape && (moved || !_draped))
		{
			_leanMaterial ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://src/Map/MapLean.gdshader") };
			CMapSurfaceCamera camera = lean!.Camera;
			(System.Numerics.Vector3 eye, System.Numerics.Vector3 forward, System.Numerics.Vector3 right, System.Numerics.Vector3 up) = camera.Axes();
			Vector2 size = GetViewportRect().Size;
			float tanY = Mathf.Tan(CMapSurfaceCamera.FieldOfView / 2f);
			_leanMaterial.SetShaderParameter(ShaderNamesMapView.N_lean_origin, new Vector2(camera.X, camera.Z));
			_leanMaterial.SetShaderParameter(ShaderNamesMapView.N_lean_eye, new Vector3(eye.X, eye.Y, eye.Z));
			_leanMaterial.SetShaderParameter(ShaderNamesMapView.N_lean_forward, new Vector3(forward.X, forward.Y, forward.Z));
			_leanMaterial.SetShaderParameter(ShaderNamesMapView.N_lean_right, new Vector3(right.X, right.Y, right.Z));
			_leanMaterial.SetShaderParameter(ShaderNamesMapView.N_lean_up, new Vector3(up.X, up.Y, up.Z));
			_leanMaterial.SetShaderParameter(ShaderNamesMapView.N_lean_tan, new Vector2(tanY * size.X / size.Y, tanY));
			_leanMaterial.SetShaderParameter(ShaderNamesMapView.N_lean_centre, _camera.Position);
			_leanMaterial.SetShaderParameter(ShaderNamesMapView.N_lean_zoom, _camera.Zoom.X);
			_leanMaterial.SetShaderParameter(ShaderNamesMapView.N_lean_screen, size);
			_leanMaterial.SetShaderParameter(ShaderNamesMapView.N_lean_map, new Vector2(_map.Width, _map.Height));
		}
		foreach (CanvasItem? layer in DrapedLayers())
		{
			if (layer is null)
			{
				continue;
			}
			if (drape)
			{
				layer.Material = _leanMaterial;
			}
			else if (ReferenceEquals(layer.Material, _leanMaterial))
			{
				layer.Material = null;
			}
		}
		_draped = drape;
		return lean;
	}

	private ShaderMaterial? _leanMaterial;

	/// <summary>The leant view last made, and how the camera stood for it.</summary>
	private CLeanView? _leanMade;
	private (Vector2 Position, float Zoom, Vector2 Size, float Tilt, float Turn) _leanStands;

	/// <summary>Whether the layers are laid on the leant ground now.</summary>
	private bool _draped;

	/// <summary>The layers MapLean.gdshader lays on the leant ground.</summary>
	private IEnumerable<CanvasItem?> DrapedLayers()
	{
		yield return _names;
		yield return _provinceNames;
		yield return PlanSigns;
		yield return _mapTexts;
		yield return _box;
		if (_counters is not null)
		{
			yield return _counters.Hierarchy;
		}
	}

	/// <summary>
	/// The lean the 3D camera is given: the lobby's arrival's or the height's, the more - the height's swayed a little by how
	/// the camera moves (<see cref="CMapLook.TiltSway"/>).
	/// </summary>
	public float ShownTilt => Mathf.Max(Tilt, Mathf.Min(CloseTilt * (1f + _sway), CMapSurfaceCamera.MostTilt));

	/// <summary>The lean's sway now, a share of the height's lean, easing towards what the camera's motion asks.</summary>
	private float _sway;

	/// <summary>
	/// How far the lean is turned now, in radians, as the camera goes east or west (<see cref="CMapLook.TurnSway"/>): only
	/// where the height leans it, and never in the lobby's arrival.
	/// </summary>
	public float ShownTurn => Tilt > 0f || CloseTilt <= 0f ? 0f : _turn;

	private float _turn;

	/// <summary>
	/// The lean swayed by the camera's motion this frame, where the mod's map look asks: more as it goes north or comes
	/// down, less as it goes south or rises, by its speed across the screen, settling as it stops. Only where the camera
	/// leans already, so the straight-down view far out is never leant.
	/// </summary>
	private void StepSway(double delta, Vector2 before, float zoomBefore)
	{
		float most = CCameraSway.Tilt(_mapLook.TiltSway, Gui.CInterfaceMotion.CameraSway);
		float turns = CCameraSway.Turn(_mapLook.TurnSway, Gui.CInterfaceMotion.CameraSway);
		if ((most <= 0f && turns <= 0f) || delta <= 0d || CloseTilt <= 0f || Tilt > 0f)
		{
			_sway = 0f;
			_turn = 0f;
			return;
		}
		float seconds = (float)delta;
		// Screen pixels a second, north up and east to the right; and the zoom's rate, in e-folds a second.
		float north = (before.Y - _camera.Position.Y) * _camera.Zoom.X / seconds;
		float east = (_camera.Position.X - before.X) * _camera.Zoom.X / seconds;
		// A jump across the map's seam reads as a pass the other way at once: not a motion.
		if (Mathf.Abs(east) > 40000f)
		{
			east = 0f;
		}
		float diving = Mathf.Log(Mathf.Max(_camera.Zoom.X, 1e-6f) / Mathf.Max(zoomBefore, 1e-6f)) / seconds;
		float want = most * (0.6f * Mathf.Clamp(north / 2400f, -1f, 1f) + 0.4f * Mathf.Clamp(diving / 3f, -1f, 1f));
		_sway = Settle(_sway + (want - _sway) * Mathf.Min(1f, seconds * 3.5f), want);
		// Turned the way it goes, as one turns one's head: looking on east as it goes east.
		float wantTurn = turns * Mathf.Clamp(east / 2400f, -1f, 1f);
		_turn = Settle(_turn + (wantTurn - _turn) * Mathf.Min(1f, seconds * 3f), wantTurn);
	}

	/// <summary>What is left of a sway let go, too small to see - a hundredth of a pixel - is nought: the camera then stands still.</summary>
	private static float Settle(float at, float to) => to == 0f && Mathf.Abs(at) < 1e-5f ? 0f : at;

	private float _overlaysShown = 1f;
	private float _overlaysLaid = 1f;

	/// <summary>The effect files' names the colours were last made for (<see cref="CMapSurface.DefinesMade"/>).</summary>
	private int _coloursUnder = -1;

	/// <summary>The flat layers over the map as clear as the tilt allows.</summary>
	private void ShowOverlays()
	{
		float shown = 1f - Mathf.SmoothStep(0.01f, 0.12f, ShownTilt);
		// Laid on the leant ground, the names and the rest stay; in the lobby's arrival they fade.
		float laid = _draped ? 1f : shown;
		if (shown == _overlaysShown && laid == _overlaysLaid)
		{
			return;
		}
		_overlaysShown = shown;
		_overlaysLaid = laid;
		foreach (CanvasItem? layer in new CanvasItem?[] { _names, _provinceNames, PlanSigns, _mapTexts, _box })
		{
			if (layer is not null)
			{
				layer.Modulate = new Color(1, 1, 1, laid);
			}
		}
		// The counters stand on the leant ground (CUnitCounters.Lean) and the hierarchy's lines lie on it; the rest of
		// their layer fades as the others do.
		_counters?.FadeAllButCounters(shown, laid);
	}

	/// <summary>Raised whenever the camera moves or its height changes: what the minimap's frame follows.</summary>
	public event Action? CameraMoved;

	/// <summary>Where the camera looks, in the map's pixels with y counted north, as the original's camera holds it.</summary>
	public System.Numerics.Vector2 CameraOnMap => new(_camera.Position.X, _map.Height - _camera.Position.Y);

	/// <summary>How high the original's camera would be to show the map as it is shown now.</summary>
	public float CameraHeight => CMapCamera.HeightAt(_camera.Zoom.X, GetViewportRect().Size.Y);

	/// <summary>The map's size in its pixels.</summary>
	public System.Numerics.Vector2 MapSize => new(_map.Width, _map.Height);

	/// <summary>
	/// The camera over a point of the map at once, its height left alone: what a press on the minimap does
	/// (<c>docs/mechanics/minimap.md</c>, section 2). Y is counted north. Under a mod's map look it glides there, as a
	/// province chosen does (<see cref="GlideTo"/>).
	/// </summary>
	public void JumpTo(float x, float yNorth)
	{
		var at = new Vector2(x, _map.Height - yNorth);
		if (GlideTo(at, null))
		{
			return;
		}
		StopEase(height: false);
		_camera.Position = at;
		ClampCamera();
	}

	/// <summary>Where a point on the screen is on the map, in this node's coordinates.</summary>
	/// <summary>The battle plans' say over a mouse event before the map's; true where the map is to do nothing (battleplans.md, section 9).</summary>
	public Func<InputEvent, bool>? PlanInput { get; set; }

	/// <summary>A point of the screen in the map's own coordinates, y north, as a battle plan holds its points.</summary>
	public (float X, float Y) WorldAt(Vector2 screen)
	{
		Vector2 point = ScreenToMap(screen);
		return (point.X, _map.Height - point.Y);
	}

	/// <summary>The words of battle plans; has to be given before the node enters the tree.</summary>
	public CBattlePlanSigns? PlanSigns { get; set; }

	/// <summary>The battle plans' arrows and icons, laid over the counters.</summary>
	private CBattlePlanPicture? _planPicture;

	/// <summary>The battle plans to be seen now, drawn over the counters.</summary>
	public void DrawBattlePlans(IReadOnlyList<Sim.Plans.CPlanStroke> strokes, IReadOnlyList<Sim.Plans.CPlanIcon> icons,
		Content.BattlePlans.CPlanObjectTypes types, Func<int, (float R, float G, float B)> palette, double time)
	{
		bool any = _surface?.DrawBattlePlans(strokes, icons, types, palette, time) == true;
		if (_planPicture is not null)
		{
			_planPicture.Visible = any;
		}
	}

	/// <summary>The surface, where the map is drawn on one.</summary>
	public CMapSurface? Surface3D => _surface;

	private Vector2 ScreenToMap(Vector2 screen)
	{
		float tilt = ShownTilt;
		if (tilt > 0f)
		{
			// Leant, the ground under the pointer is where its ray meets it (CMapSurfaceCamera.GroundAt).
			Vector2 size = GetViewportRect().Size;
			var camera = new CMapSurfaceCamera(new System.Numerics.Vector2(_camera.Position.X, _camera.Position.Y), _camera.Zoom.X,
				new System.Numerics.Vector2(size.X, size.Y), _map.Width, _map.Height, tilt: tilt, turn: ShownTurn);
			System.Numerics.Vector2 ground = camera.GroundAt(new System.Numerics.Vector2(screen.X, screen.Y));
			return new Vector2(ground.X, ground.Y);
		}
		return _camera.Position + (screen - GetViewportRect().Size / 2f) / _camera.Zoom;
	}

	/// <summary>
	/// Where on the screen a unit's counter is drawn in this frame, on its way or not, by the unit's name: for a script's
	/// <c>counter:</c>, which presses it there; null where none of the name is in view.
	/// </summary>
	public Vector2? CounterOnScreen(string unit)
	{
		Vector2? found = null;
		_counters?.Log((drawn, place, _) =>
		{
			if (found is null && drawn.Name == unit)
			{
				float x = _camera.Position.X + Mathf.PosMod(place.X - _camera.Position.X + _map.Width / 2f, _map.Width) - _map.Width / 2f;
				if (CLeanDraw.Place(_counters.Lean, new Vector2(x, place.Y)) is ({ } at, _))
				{
					found = (at - _camera.Position) * _camera.Zoom + GetViewportRect().Size / 2f;
				}
			}
		});
		return found;
	}

	/// <summary>
	/// The settings the zoom and the scrolling go by: <c>zoom_speed</c>, <c>scroll_speed</c> and <c>use_legacy_camera</c>
	/// [mod: settings.txt].
	/// </summary>
	public Func<(float ZoomSpeed, float ScrollSpeed, bool Legacy)>? CameraSettings { get; set; }

	/// <summary>The height the camera is easing to, or null where it stands at the one it wants.</summary>
	private float? _heightWanted;

	/// <summary>The point the camera is easing to, or null where it stands over it.</summary>
	private Vector2? _aimWanted;

	/// <summary>Whether this frame has had its wheel notch: the original takes one a frame, however far the wheel turned.</summary>
	private bool _notched;

	/// <summary>
	/// Whether this frame's notch pulled the look target: the original's camera then skips the drag, the keys and the
	/// edges for the frame (<c>reversing/findings/FINDINGS-camerazoom.md</c>, section 3).
	/// </summary>
	private bool _pulled;

	/// <summary>
	/// Whether a key went down this frame, a held key's repeats too: the original moves the map by a held arrow only on
	/// a frame its list of input has a key event in (<see cref="CMapScroll"/>).
	/// </summary>
	private bool _keyDown;

	/// <summary>
	/// A wheel notch, as the original's camera takes it (<c>reversing/findings/FINDINGS-camerazoom.md</c>): the target
	/// height a tenth lower or a fifth higher at the default <c>zoom_speed</c>, sized by the height now; and, unless the
	/// target landed on a limit or the pointer is within six pixels of an edge, the look target pulled about an eighth of
	/// the way towards the point under the pointer, in or out. Both are then eased to, a frame at a time
	/// (<see cref="EaseCamera"/>). With <c>use_legacy_camera</c> the height is taken at once and nothing is pulled.
	/// *Ours*, where the camera goes by the spring (<see cref="Springs"/>): every notch counts, each sized by the height wanted
	/// and not by the one the camera has got to - which lags, so that a quick turn went far past its notches - and the spot
	/// under the pointer is held there in place of the pull (<see cref="HoldSpot"/>) - unless the player is moving the map,
	/// which is his before the wheel's: it then zooms about the middle.
	/// </summary>
	private void WheelNotch(Vector2 screen, bool inwards)
	{
		_opening = null;
		bool springs = Springs;
		if (_notched && !springs)
		{
			return;
		}
		_notched = true;
		(float speed, _, bool legacy) = CameraSettings?.Invoke() ?? (CMapZoom.DefaultSpeed, CMapScroll.DefaultSpeed, false);
		Vector2 size = GetViewportRect().Size;
		float height = CameraHeight;
		float lowest = _leastHeight;
		float highest = HighestHeight();
		bool zooming = _heightWanted is not null;
		float from = HeightToZoomFrom();
		float wanted = CMapZoom.NotchTarget(from, springs ? from : height, speed, inwards, lowest, highest);
		if (legacy)
		{
			_heightWanted = null;
			SetZoom(CMapCamera.ZoomAt(wanted, size.Y));
			return;
		}
		_heightWanted = wanted;
		if (springs)
		{
			if (!PlayerMoves)
			{
				_spot = new Rect2(Vector2.Zero, size).Grow(-CMapZoom.PullMargin).HasPoint(screen) ? screen : null;
				_hold.Take(zooming);
			}
			return;
		}
		bool inside = inwards ? wanted > lowest : highest > wanted;
		if (inside && screen.X > CMapZoom.PullMargin && screen.Y > CMapZoom.PullMargin
			&& screen.X < size.X - CMapZoom.PullMargin && screen.Y < size.Y - CMapZoom.PullMargin)
		{
			Vector2 under = ScreenToMap(screen);
			Vector2 aim = _aimWanted ?? _camera.Position;
			float left = CMapZoom.PullLeft(height, speed);
			_aimWanted = new Vector2(CMapZoom.Pull(aim.X, under.X, left), CMapZoom.Pull(aim.Y, under.Y, left));
			_pulled = true;
		}
	}

	/// <summary>
	/// The highest the camera goes. *Ours*: the original's stops at 1000; here it goes on until the whole map is on
	/// screen, as it did before the zoom eased.
	/// </summary>
	private float HighestHeight()
	{
		return CMapCamera.HeightAt(MinZoom(), GetViewportRect().Size.Y);
	}

	/// <summary>The camera's speeds under a mod's map look: of the height's logarithm, and of the look point, a second.</summary>
	private float _heightSpeed;
	private Vector2 _aimSpeed;

	/// <summary>The logarithm of the height the spring goes to, on its way to the one wanted (<see cref="CCameraSpring.Lead"/>); null at rest.</summary>
	private float? _heightLead;

	/// <summary>Whether the camera goes by a spring and a paced clock: under a mod's map look, the player's Legacy map off.</summary>
	private bool Springs => NewLook && CameraSettings?.Invoke().Legacy != true;

	/// <summary>
	/// The place on the screen the map is held at while the wheel zooms: where the pointer was at the last notch. Null once
	/// the zoom and the lean's sway have come to rest, the player has moved the map, or the camera is put somewhere.
	/// </summary>
	private Vector2? _spot;

	/// <summary>How much of the spot is held: let go of as the player moves the map (<see cref="CSpotHold"/>).</summary>
	private readonly CSpotHold _hold = new();

	/// <summary>Whether the frame's scrolling moved the map, or an arrow is held that will with its next repeat.</summary>
	private bool _scrolls;

	/// <summary>Whether the middle button, held, has moved the map: the wheel is that button, and pressed a little as it turns.</summary>
	private bool _dragged;

	/// <summary>Whether the player is moving the map, or it is on its way to where he sent it: the wheel then zooms about the middle.</summary>
	private bool PlayerMoves => _scrolls || _glide is not null || (_dragging && _dragged) || _hand.Drags || _hand.Glides;

	/// <summary>
	/// The height the next turn of the wheel or zoom button goes from: the one wanted, or that of a glide going to one, which
	/// is the zoom's from here on - never what a glide has lifted the camera to for its journey.
	/// </summary>
	private float HeightToZoomFrom()
	{
		if (_glide is not { } glide)
		{
			return _heightWanted ?? CameraHeight;
		}
		float from = _heightWanted ?? glide.HeightTo ?? glide.Height;
		if (glide.HeightTo is not null)
		{
			_heightSpeed = glide.HeightSpeed(lifted: false);
			glide.LeaveHeight();
		}
		return from;
	}

	/// <summary>How far <see cref="HoldSpot"/> has moved the camera in all, so that <see cref="Felt"/> can leave it out.</summary>
	private Vector2 _heldBy;

	/// <summary>
	/// The camera as what sways with it feels it: its zoom, and its place without the moves that only hold a spot still under
	/// the pointer while it zooms. Those turn round with the wheel at some thousand pixels a second, and swung the interface
	/// from side to side.
	/// </summary>
	public (Vector2 Centre, float Zoom) Felt => (_camera.Position - _heldBy, _camera.Zoom.X);

	/// <summary>
	/// The camera moved so that <paramref name="ground"/>, the map's point that was at the <see cref="_spot"/> before the frame's
	/// zoom, lean and scroll, is there after them. Worked from the lean as it is now, so it holds while that changes too. Of
	/// that move, what the player's own leaves of it (<see cref="CSpotHold"/>); where the map eases or glides to goes with it.
	/// </summary>
	private void HoldSpot(Vector2 ground)
	{
		if (_spot is not { } spot)
		{
			return;
		}
		Vector2 off = ground - ScreenToMap(spot), from = _camera.Position;
		off.X = Mathf.Wrap(off.X, -_map.Width / 2f, _map.Width / 2f);
		System.Numerics.Vector2 made = _hold.Move(new System.Numerics.Vector2(off.X, off.Y));
		_camera.Position += new Vector2(made.X, made.Y);
		ClampCamera();
		Vector2 moved = _camera.Position - from;
		ShiftAim(moved);
		HoldAim();
		_glide?.Shift(made);
		_heldBy += moved;
		if (_hold.Gone || _heightWanted is null && _sway == 0f && _turn == 0f)
		{
			_spot = null;
		}
	}

	/// <summary>
	/// One frame of the original's ease: the height and the look point each close 0.197 of the gap to the ones wanted -
	/// a frame, not a second, as the original's does (<c>docs/enhanced.md</c>). A few thousandths short is taken as there.
	/// *Ours*, under a mod's map look with the player's Legacy map off: a damped spring instead (<see cref="CCameraSpring"/>;
	/// <c>mapdraw.md</c>, section 9), its speed built up and let down - the original's ease starts at full speed, which
	/// the user found "smooth but extremely sharp" - the height's on its logarithm, so every notch alike.
	/// </summary>
	private void EaseCamera(double delta)
	{
		if (_heightWanted is null && _aimWanted is null)
		{
			_heightSpeed = 0f;
			_heightLead = null;
			_aimSpeed = Vector2.Zero;
			return;
		}
		Vector2 size = GetViewportRect().Size;
		bool springs = Springs;
		// A long frame - the colours made again, a window filled - taken as a twentieth, so the camera does not leap.
		float step = Mathf.Min((float)delta, 1f / 20f);
		if (_heightWanted is { } wanted)
		{
			float next;
			if (springs)
			{
				float target = Mathf.Log(wanted), at = Mathf.Log(_glide?.Height ?? CameraHeight);
				float lead = CCameraSpring.Lead(_heightLead ?? at, target, step);
				_heightLead = lead;
				float now = CCameraSpring.Step(at, lead, ref _heightSpeed, CCameraSpring.ZoomSeconds, step);
				next = Mathf.Exp(now);
				if (CCameraSpring.Settled(now, target, _heightSpeed, 2e-4f))
				{
					next = wanted;
					_heightWanted = null;
					_heightLead = null;
					_heightSpeed = 0f;
				}
				else if (next < _leastHeight || next > HighestHeight())
				{
					// Turned round at a limit: it stops there, and does not press on past it unseen.
					_heightSpeed = 0f;
				}
			}
			else
			{
				next = CMapZoom.EaseTowards(CameraHeight, wanted);
				if (Math.Abs(wanted - next) <= wanted * 1e-5f)
				{
					next = wanted;
					_heightWanted = null;
				}
			}
			if (_glide is { } glide)
			{
				// Under a glide the zoom goes on, and the glide's lift stands on what it has come to.
				glide.Height = next;
				next = Mathf.Min(glide.Shown, HighestHeight());
			}
			_camera.Zoom = Vector2.One * Mathf.Clamp(CMapCamera.ZoomAt(next, size.Y), MinZoom(), MaxZoom());
			_material.SetShaderParameter(ShaderNamesMapView.N_province_border, Mathf.SmoothStep(1.2f, 2.5f, _camera.Zoom.X));
		}
		if (_aimWanted is { } aim)
		{
			Vector2 from = _camera.Position;
			// The short way round the map: the camera folds back onto the middle copy, the aim may not have.
			aim.X = from.X + Mathf.Wrap(aim.X - from.X, -_map.Width / 2f, _map.Width / 2f);
			Vector2 next;
			if (springs)
			{
				next = new Vector2(CCameraSpring.Step(from.X, aim.X, ref _aimSpeed.X, CCameraSpring.PanSeconds, step),
					CCameraSpring.Step(from.Y, aim.Y, ref _aimSpeed.Y, CCameraSpring.PanSeconds, step));
				if (CCameraSpring.Settled(next.X, aim.X, _aimSpeed.X, 0.02f) && CCameraSpring.Settled(next.Y, aim.Y, _aimSpeed.Y, 0.02f))
				{
					next = aim;
					_aimWanted = null;
					_aimSpeed = Vector2.Zero;
				}
			}
			else
			{
				next = new(CMapZoom.EaseTowards(from.X, aim.X), CMapZoom.EaseTowards(from.Y, aim.Y));
				if ((aim - next).Length() <= 0.01f)
				{
					next = aim;
					_aimWanted = null;
				}
			}
			_camera.Position = next;
		}
		if (_spot is not null)
		{
			return;                                             // held under the pointer and to the map once it has leant, in ProcessFrame
		}
		ClampCamera();
		HoldAim();
	}

	/// <summary>
	/// The point the camera eases to, held to what it may show from north to south at its height now - as the original
	/// holds its target after the scrolling and the frame after a notch, so that the ease ends - and taken the short way
	/// round the map.
	/// </summary>
	private void HoldAim()
	{
		if (_aimWanted is not { } kept)
		{
			return;
		}
		float half = GetViewportRect().Size.Y / _camera.Zoom.Y / 2f;
		float y = half * 2f >= _map.Height ? _map.Height / 2f : Mathf.Clamp(kept.Y, half, _map.Height - half);
		Vector2 from = _camera.Position;
		_aimWanted = new Vector2(from.X + Mathf.Wrap(kept.X - from.X, -_map.Width / 2f, _map.Width / 2f), y);
	}

	/// <summary>A drag or the keys move the camera, and the point it is easing to with it, as the original's move its target.</summary>
	private void ShiftAim(Vector2 by)
	{
		if (_aimWanted is { } aim)
		{
			_aimWanted = aim + by;
		}
	}

	/// <summary>Whatever puts the camera somewhere at once ends its ease there; with a height too, the height's.</summary>
	private void StopEase(bool height)
	{
		_aimWanted = null;
		_aimSpeed = Vector2.Zero;
		EndGlide();
		_spot = null;
		if (height)
		{
			_heightWanted = null;
			_heightLead = null;
			_heightSpeed = 0f;
		}
	}

	/// <summary>
	/// The zoom buttons by the minimap and their keys, Page Down and Page Up: the target height a fifth of itself lower or
	/// higher, held between the lowest and 1000, about the middle of the screen, eased as a notch is - or at once with
	/// <c>use_legacy_camera</c> (<c>minimap.md</c>, section 4; <c>reversing/findings/FINDINGS-camerazoom.md</c>, section 4) [exe].
	/// </summary>
	public void StepZoom(bool inwards)
	{
		Sounds?.PlayUnlessPlaying("click");
		float wanted = CMapZoom.ButtonTarget(HeightToZoomFrom(), inwards, _leastHeight, CMapCamera.HighestHeight);
		if (CameraSettings?.Invoke().Legacy == true)
		{
			_heightWanted = null;
			SetZoom(CMapCamera.ZoomAt(wanted, GetViewportRect().Size.Y));
			return;
		}
		_heightWanted = wanted;
		_spot = null;
	}

	/// <summary>Puts a province in the middle of the screen, using its bounding box.</summary>
	public void CentreOn(int provinceId, float? zoom = null)
	{
		if (provinceId <= 0 || provinceId >= _map.ProvinceCount || _map.Shapes[provinceId].IsEmpty)
		{
			return;
		}
		CProvinceShape shape = _map.Shapes[provinceId];
		var at = new Vector2(shape.CentreX + 0.5f, _map.DisplayRow(shape.CentreY) + 0.5f);
		float atZoom = zoom ?? _camera.Zoom.X;
		// Under a mod's map look, once on screen, it glides there (CMapViewTransitions); otherwise at once, as the original.
		if (GlideTo(at, zoom is null ? null : CMapCamera.HeightAt(atZoom, GetViewportRect().Size.Y)))
		{
			return;
		}
		StopEase(height: zoom is not null);
		_camera.Position = at;
		SetZoom(atZoom);
	}

	/// <summary>A province in the middle of the screen, seen from a height of the original's camera.</summary>
	public void CentreOnFrom(int provinceId, float height)
	{
		// A game's first place: at once, its opening coming down onto it.
		bool glides = Glides;
		Glides = false;
		CentreOn(provinceId, CMapCamera.ZoomAt(height, GetViewportRect().Size.Y));
		Glides = glides;
	}

	/// <summary>
	/// The camera over a point of the map, in the map's pixels with its rows counted from the bottom as the original
	/// counts them, at a zoom.
	/// </summary>
	public void LookAt(float x, int rowFromBottom, float zoom)
	{
		StopEase(height: true);
		_camera.Position = new Vector2(x, _map.DisplayRow(rowFromBottom) + 0.5f);
		SetZoom(zoom);
		ClampCamera();
	}

	/// <summary>The province alone selected, or with 0 none.</summary>
	public void Select(int provinceId)
	{
		_selection.Clear();
		if (provinceId > 0)
		{
			_selection.Add(provinceId);
		}
		Show(provinceId);
	}

	/// <summary>
	/// Shift and a click on a province: a selected one is taken out, the view going to the first left; another is added
	/// and shown (<c>docs/mechanics/provinceview.md</c>, section 1).
	/// </summary>
	public void ToggleSelected(int provinceId)
	{
		if (_selection.Remove(provinceId))
		{
			Show(_selection.Count > 0 ? _selection[0] : 0);
			return;
		}
		_selection.Add(provinceId);
		Show(provinceId);
	}

	/// <summary>Lets go of everything selected, units and provinces - Escape, or the province view's close button.</summary>
	public void ClearSelection()
	{
		SelectUnit(null);
		Select(0);
		SelectionCleared?.Invoke();
	}

	/// <summary>
	/// The province view goes to the province; every selected province is lit on the map, as the original lights each
	/// of several (provinceview.md, section 1).
	/// </summary>
	private void Show(int provinceId)
	{
		// A province selected clicks (sound.md, section 7).
		if (provinceId > 0)
		{
			Sounds?.PlayUnlessPlaying("click");
		}
		_selected = provinceId;
		LightSelection();
		EmitSignal(SignalName.ProvinceSelected, provinceId);
	}

	/// <summary>Lights these provinces and no others, telling nobody: the lobby's whole chosen country.</summary>
	public void Light(IEnumerable<int> provinces)
	{
		_selection.Clear();
		_selection.AddRange(provinces);
		LightSelection(whole: true);
		TakeChosen();
	}

	private void LightSelection(bool whole = false)
	{
		_selectionImage.Fill(Colors.Black);
		foreach (int province in _selection)
		{
			_selectionImage.SetPixel(province % PaletteWidth, province / PaletteWidth, Colors.White);
		}
		_selectionTexture.Update(_selectionImage);
		// On the surface the selected provinces are lifted in its lookups, and nothing marks the one under the mouse (B.9).
		var lit = new HashSet<int>(_selection);
		_surface?.SetSelection(lit.Contains, whole);
	}

	/// <summary>The units selected, in the order selected.</summary>
	public CSelection Units => _units;

	/// <summary>The units selected when the selection last changed, so that only a unit newly selected sounds.</summary>
	private readonly HashSet<CUnit> _sounded = new(ReferenceEqualityComparer.Instance);

	/// <summary>The sound effects (<c>docs/mechanics/sound.md</c>): none in the front end's map until it is given them.</summary>
	public Audio.CSoundEffects? Sounds { get; set; }

	/// <summary>
	/// Selects one unit alone - its counter wears a ring - or with null lets every unit go. Asked by the panels and the
	/// developer's switches, so the unit need not be the player's.
	/// </summary>
	public void SelectUnit(CUnit? unit)
	{
		if (_units.Count == (unit is null ? 0 : 1) && (unit is null || ReferenceEquals(_units.First, unit)))
		{
			return;
		}
		_units.Clear();
		if (unit is not null)
		{
			_units.Force(unit);
		}
		UnitsChanged();
	}

	/// <summary>Changes the units selected as the panel's rows ask, and tells everyone.</summary>
	public void ChangeUnits(Action<CSelection> change)
	{
		change(_units);
		if (_units.Count > 0)
		{
			Select(0);
		}
		UnitsChanged();
	}

	private static readonly int SelectionToldSection = Debug.CFrameSections.Register("selection told");
	private static readonly int BoxSection = Debug.CFrameSections.Register("box selection");

	/// <summary>The counters take up the selection and the session is told.</summary>
	private void UnitsChanged(bool keepGroup = false)
	{
		var told = Debug.CFrameSections.Start();
		TellUnitsChanged(keepGroup);
		Debug.CFrameSections.Stop(SelectionToldSection, told);
	}

	private void TellUnitsChanged(bool keepGroup)
	{
		if (!keepGroup)
		{
			_lastGroup = -1;
		}
		// The theatre editor ends once the selection is no longer exactly one theatre headquarters (attaching.md, section 7).
		if (_theatreEditor is not null && !CTheatreEditor.Keeps(_units.Units))
		{
			SetTheatreEditing(null);
		}
		// Each unit newly selected sounds as its kind - a fleet, an air unit, else an army - and a sound already playing
		// is not started again, so a box of twenty divisions is heard once (sound.md, section 7).
		foreach (CUnit unit in _units.Units)
		{
			if (!_sounded.Contains(unit))
			{
				Sounds?.PlayUnlessPlaying(CSelectionSounds.Selected(unit));
			}
		}
		_sounded.Clear();
		_sounded.UnionWith(_units.Units);
		_counters?.SelectionChanged();
		EmitSignal(SignalName.UnitSelected, _units.First?.Id ?? 0);
	}

	// --- input ---

	private int ProvinceAtScreen(Vector2 screen)
	{
		Vector2 point = ScreenToMap(screen);
		int row = Mathf.FloorToInt(point.Y);
		if (row < 0 || row >= _map.Height)
		{
			return 0;
		}
		return _map.ProvinceAt(Mathf.FloorToInt(point.X), _map.DisplayRow(row));
	}

	/// <summary>The original's cursors, which the map chooses among each frame of a game; none in a tool.</summary>
	public CGameCursors? Cursors { get; set; }

	/// <summary>While something from the deploy menu is being placed, whether it may go in a province: the deploy cursors' test.</summary>
	public Func<CProvince, bool>? MayPlace { get; set; }

	/// <summary>
	/// The cursor as the original's game chooses it each frame (cursors.md, section 3): read from the game, so asked only
	/// while no hour runs beside the frame - the cursor then keeps what it last was. With nobody played it is chosen too,
	/// or the loading screen's busy cursor would stand for the whole game.
	/// </summary>
	private void ChooseCursor()
	{
		if (Cursors is null)
		{
			return;
		}
		bool dragging = false;
		bool armed = false;
		if (_press is { } start)
		{
			Vector2 here = ScreenToMap(_mouse);
			dragging = CBoxSelection.IsDrag(start.X, start.Y, here.X, here.Y);
			armed = !dragging;
		}
		Vector2 point = ScreenToMap(_mouse);
		bool overInterface = GetViewport().GuiGetHoveredControl() is not null;
		CUnit? hoveredUnit = overInterface ? null : HoveredUnit;
		// A building's picture, a battle's marker, or - in their modes, where the small pictures are off - a large base.
		bool picture = !overInterface && hoveredUnit is null && _counters is not null
			&& (_counters.Buildings.At(point) is not null || _counters.Markers.At(point) is not null
				|| _counters.AirMap.AirBaseAt(point) > 0 || _counters.NavalMap.NavalBaseAt(point) > 0);
		// The selection itself, not a copy of it a frame: the choice only reads it.
		var scene = new CMapCursorScene(dragging, armed, _units.Units, _selection.Count > 0,
			_deployment is not null || _places is not null ? MayPlace : null, overInterface ? 0 : _hovered, overInterface,
			hoveredUnit, picture);
		if (CMapCursor.Choose(_state, _state.Country(_player), scene) is { } cursor)
		{
			Cursors.Show(cursor);
		}
	}

	/// <summary>The friend's battle whose marker is under the mouse, or null (combatview.md, section 8).</summary>
	public CAlliedBattle? HoveredAlliedBattle => _counters is not null && _mouseOnMap ? _counters.Markers.AlliedAt(ScreenToMap(_mouse)) : null;

	/// <summary>The unit whose counter is under the mouse, or null: over a counter the map's tooltip is the unit's (tooltips.md, section 7.1).</summary>
	public CUnit? HoveredUnit => _counters is not null && _mouseOnMap ? _counters.UnitAt(ScreenToMap(_mouse)) : null;

	/// <summary>The port or airfield whose picture is under the mouse, asked as a click asks: the air map's large base, then any counter, then the naval map's large base and the pictures (tooltips.md, section 7.2).</summary>
	public (int Province, EMapBuilding Kind)? HoveredBase
	{
		get
		{
			if (_counters is null || !_mouseOnMap)
			{
				return null;
			}
			Vector2 point = ScreenToMap(_mouse);
			if (_counters.AirMap.AirBaseAt(point) is int airfield and > 0)
			{
				return (airfield, EMapBuilding.Airfield);
			}
			if (_counters.UnitAt(point) is not null)
			{
				return null;
			}
			if (_counters.NavalMap.NavalBaseAt(point) is int port and > 0)
			{
				return (port, EMapBuilding.Port);
			}
			if (_counters.Buildings.At(point) is not { Kind: not EMapBuilding.Other } picture)
			{
				return null;
			}
			return (picture.Province, picture.Kind);
		}
	}

	/// <summary>Where on the map the pointer is, with no window under it and the map not dragged by it; null otherwise. Asks nothing of the game.</summary>
	private Vector2? PointerOnMap() => _mouseOnMap && !_dragging && !_hand.Drags && GetViewport().GuiGetHoveredControl() is null ? ScreenToMap(_mouse) : null;

	private Vector2 _mouse;
	private bool _mouseOnMap;

	private void UpdateHover(Vector2 screen)
	{
		_mouse = screen;
		_mouseOnMap = true;
		int province = ProvinceAtScreen(screen);
		if (province == _hovered)
		{
			return;
		}
		_hovered = province;
		_material.SetShaderParameter(ShaderNamesMapView.N_hovered_province, province);
		EmitSignal(SignalName.ProvinceHovered, province);
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (PlanInput?.Invoke(@event) == true)
		{
			GetViewport().SetInputAsHandled();
			return;
		}
		switch (@event)
		{
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp } wheel when !WheelStill:
				WheelNotch(wheel.Position, inwards: true);
				break;
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown } wheel when !WheelStill:
				WheelNotch(wheel.Position, inwards: false);
				break;
			case InputEventMouseButton { ButtonIndex: MouseButton.Middle } button:
				_dragging = button.Pressed;
				_dragged = false;
				break;
			case InputEventMouseButton { ButtonIndex: MouseButton.Right } button:
				// The right button orders the selected unit when it is let go where it went down. Held and moved it drags the
				// map where the player has it so (CMapViewHand), and is no order; else it does not move the map.
				if (button.Pressed)
				{
					_rightPress = button.Position;
					if (!GivesOutHeld)
					{
						HandDown(button.Position);
					}
				}
				else if (_rightPress is { } down && (button.Position - down).Length() <= ClickSlack && _units.Count > 0
					&& _places is null && !LooksOn && ProvinceAtScreen(button.Position) is int target && target > 0)
				{
					_rightPress = null;
					UnitsOrdered?.Invoke(new List<CUnit>(_units.Units), target, button.ShiftPressed);
				}
				else if (_rightPress is { } at && (button.Position - at).Length() <= ClickSlack && _units.Count == 0
					&& _places is null && _mode != MapMode.TheatreEditor && ProvinceAtScreen(button.Position) is int asked && asked > 0)
				{
					_rightPress = null;
					ProvinceAsked?.Invoke(asked);
				}
				else
				{
					_rightPress = null;
				}
				break;
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } press:
				// The press only marks where the gesture began; its release is the click or the end of a drag
				// (selection.md, section 2).
				_press = ScreenToMap(press.Position);
				if (_mode == MapMode.TheatreEditor && _theatreEditor is { } starting)
				{
					Vector2 point = PositionsFrame(_press.Value);
					starting.Begin(point.X, point.Y);
				}
				break;
			case InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left } release when _press is { } from:
				_press = null;
				_box?.HideBox();
				Vector2 to = ScreenToMap(release.Position);
				if (_mode == MapMode.TheatreEditor && _theatreEditor is { } painting && CBoxSelection.IsDrag(from.X, from.Y, to.X, to.Y))
				{
					// The editor's drag paints and selects nothing: what is under the box goes to the selected unit's theatre.
					if (_units.Units.FirstOrDefault() is { } selected)
					{
						Give(painting, selected);
					}
					painting.Release();
					RefreshColours();
				}
				else if (_places is null && CBoxSelection.IsDrag(from.X, from.Y, to.X, to.Y))
				{
					BoxSelect(from, to, release.ShiftPressed);
				}
				else
				{
					Click(release);
				}
				break;
			case InputEventMouseMotion motion when _press is { } start && !_dragging:
				UpdateHover(motion.Position);
				Vector2 here = ScreenToMap(motion.Position);
				if (_places is null && CBoxSelection.IsDrag(start.X, start.Y, here.X, here.Y))
				{
					_box?.ShowBox(start, here, _camera.Zoom.X);
					// The editor gathers the box again each time the pointer has moved more than two map units.
					if (!GameBusy && _mode == MapMode.TheatreEditor && _theatreEditor is { } gathering && Player is { } painter
						&& CTheatreEditor.TheatreOf(_state, gathering.Headquarters) is { } theatre)
					{
						Vector2 a = PositionsFrame(start);
						Vector2 b = PositionsFrame(here);
						if (gathering.ShouldGather(b.X, b.Y))
						{
							gathering.Gather(_state, painter, theatre, a.X, a.Y, b.X, b.Y, _map.Width);
							RefreshColours();
						}
					}
				}
				else
				{
					_box?.HideBox();
				}
				break;
			case InputEventMouseMotion motion when _dragging:
				_opening = null;
				EndGlide();
				Vector2 dragged = -motion.Relative / _camera.Zoom;
				_dragged = true;
				_hold.Release(new System.Numerics.Vector2(dragged.X, dragged.Y));
				_camera.Position += dragged;
				ShiftAim(dragged);
				ClampCamera();
				break;
			case InputEventMouseMotion motion:
				UpdateHover(motion.Position);
				break;
			case InputEventKey { Pressed: true, Echo: false } key when GroupOf(key) is int group:
				GroupKey(group, key.CtrlPressed);
				GetViewport().SetInputAsHandled();
				break;
			case InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }
				when _selection.Count > 0 || _units.Count > 0:
				// Escape with anything selected lets it all go (provinceview.md, section 1).
				ClearSelection();
				GetViewport().SetInputAsHandled();
				break;
		}
	}

	/// <summary>
	/// The unit whose counter is under a click that waits for the game's hours, or null: the click is for it wherever its
	/// counter has travelled by the time it is given out (<see cref="UnderHeldClick"/>). Asks nothing of the game.
	/// </summary>
	public CUnit? UnderClick(InputEvent @event) =>
		@event is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left } release
			? _counters?.TopAt(ScreenToMap(release.Position)) : null;

	/// <summary>While a click that waited is given out, what stood under it as the button was let go; else null.</summary>
	public CUnit? UnderHeldClick { get; set; }

	/// <summary>
	/// The release of the left button where it was no drag: what is under the pointer is selected, or with Shift added
	/// or taken out, or with Ctrl brings the land units under it (selection.md, section 2.1).
	/// </summary>
	private void Click(InputEventMouseButton click)
	{
		// Alt with the Wiki asks it first, selecting nothing - but not while a unit or a building is being placed, when the
		// click places as it always did (wiki.md, section 1). The counter asked is the one on top, the stack not stepped.
		if (click.AltPressed && WikiClicked is { } wiki && _places is null && _deployment is null)
		{
			Vector2 at = ScreenToMap(click.Position);
			if (wiki(_counters?.Markers.At(at), _counters?.UnitAt(at), ProvinceAtScreen(click.Position)))
			{
				return;
			}
		}
		// A building being placed is asked first: where it may go the click places it, and elsewhere the click
		// goes on as an ordinary click (buildinglines.md, section 6).
		if (_deployment is not null && PlaceBuilding is { } place && place(ProvinceAtScreen(click.Position)))
		{
			return;
		}
		bool shift = click.ShiftPressed;
		bool anything = _units.Count > 0 || _selection.Count > 0;
		// A counter is over the province it stands in, so it is asked first - but
		// not while a unit is being placed, when the click is for the province.
		Vector2 clicked = ScreenToMap(click.Position);
		// A battle's marker is drawn over the counters, so it is asked before them. It never joins a selection.
		if (_places is null && _counters?.Markers.At(clicked) is { } battle)
		{
			if (!shift || !anything)
			{
				CombatSelected?.Invoke(battle);
			}
			return;
		}
		// In the air map mode a large air base is asked before any counter, which is
		// how an air unit at its base is picked whatever stands over it - where the original
		// lets a counter under the pointer win (docs/compatibility.md, entry 45).
		CUnit? unit = null;
		bool building = false;
		CUnit? lone = _units.Single;
		bool picks = LooksOn || Player is not null;
		if (_places is null && picks && _counters is not null && _counters.AirMap.AirBaseAt(clicked) is int airfield and > 0)
		{
			unit = CMapBuildings.Next(_state, Picker, airfield, EMapBuilding.Airfield, lone);
			building = true;
		}
		if (unit is null && _places is null && _counters?.Click(clicked, UnderHeldClick) is { } counter)
		{
			unit = counter;
			building = false;
		}
		// Then a port or an airfield, which is how a fleet in port and an air unit
		// at its base are picked: each click the next of the player's units there. In the naval
		// map mode the port's picture is the large one, the small ones being off the map.
		if (unit is null && _places is null && picks && _counters is not null
			&& _counters.NavalMap.NavalBaseAt(clicked) is int port and > 0)
		{
			unit = CMapBuildings.Next(_state, Picker, port, EMapBuilding.Port, lone);
			building = true;
		}
		if (unit is null && _places is null && picks && _counters is not null
			&& _counters.Buildings.At(clicked) is { Kind: not EMapBuilding.Other } picture)
		{
			unit = CMapBuildings.Next(_state, Picker, picture.Province, picture.Kind, lone);
			building = true;
		}
		if (unit is not null)
		{
			if (shift && anything)
			{
				// Shift: a counter's unit taken out or added where it is of the selection's kind; a port's or an
				// airfield's never joins units, and nothing joins provinces.
				if (building || _selection.Count > 0)
				{
					return;
				}
				if (!_units.Remove(unit) && !_units.Add(unit, Selector(unit)))
				{
					return;
				}
				UnitsChanged();
				return;
			}
			// A plain click lets everything go - the provinces and the province view with them - and selects the
			// unit where it is the player's; with Ctrl a land unit brings its whole command.
			_units.Clear();
			Select(0);
			if (_units.Add(unit, Selector(unit)) && click.CtrlPressed && CSelection.KindOf(unit) == ESelectionKind.Land)
			{
				_units.AddCommand(unit);
			}
			UnitsChanged();
			return;
		}
		int province = ProvinceAtScreen(click.Position);
		if (_places is not null)
		{
			// While a unit is being placed each click on a province places the next, and selects no province.
			SelectUnit(null);
			PlaceUnit?.Invoke(province);
			return;
		}
		bool sea = province > 0 && province < _state.Provinces.Count && _state.Province(province).IsSea;
		if (shift)
		{
			// Only provinces join provinces: with a unit selected, nothing; a sea zone lets everything go
			// (provinceview.md, section 1).
			if (_units.Count > 0)
			{
				return;
			}
			if (sea || province <= 0)
			{
				ClearSelection();
			}
			else
			{
				ToggleSelected(province);
			}
			return;
		}
		// A sea zone selects nothing and lets everything go, a battle's window with it, as Shift and a click on it does
		// (provinceview.md, section 1; combatview.md, section 1).
		if (sea)
		{
			ClearSelection();
			return;
		}
		if (province > 0)
		{
			ProvinceClicked?.Invoke(province);
		}
		SelectUnit(null);
		Select(province);
	}

	/// <summary>
	/// The release of a drag box: the selection let go unless Shift is held with units selected, then the player's land
	/// units in the box, else its fleets, else its air units (selection.md, section 2.2).
	/// </summary>
	private void BoxSelect(Vector2 from, Vector2 to, bool shift)
	{
		BoxReleased?.Invoke();
		if (!shift || _units.Count == 0)
		{
			_units.Clear();
			Select(0);
		}
		if (Player is { } tag && _state.Country(tag) is { } player)
		{
			// The corners in the positions file's frame, where a unit's point is: y counts north, and a point stands
			// half a pixel off the corner of its pixel.
			var box = Debug.CFrameSections.Start();
			CBoxSelection.Take(_state, player, _map.Positions, _map.BuildingPositions,
				from.X - 0.5f, _map.Height - 0.5f - from.Y, to.X - 0.5f, _map.Height - 0.5f - to.Y, _map.Width, _units,
				_map.LabelPositions, _counters is { } drawn ? drawn.ShiftOf : null);
			Debug.CFrameSections.Stop(BoxSection, box);
		}
		UnitsChanged();
	}

	/// <summary>The selection group a key stands for: a digit, without Shift, which makes it another character.</summary>
	private static int? GroupOf(InputEventKey key)
	{
		if (key.ShiftPressed || key.AltPressed)
		{
			return null;
		}
		return key.Keycode switch
		{
			>= Key.Key0 and <= Key.Key9 => (int)(key.Keycode - Key.Key0),
			>= Key.Kp0 and <= Key.Kp9 => (int)(key.Keycode - Key.Kp0),
			_ => null,
		};
	}

	/// <summary>
	/// A digit: with Ctrl the selected units become its group; pressed again, the map goes to the first selected
	/// unit; otherwise its group is selected (selection.md, section 7).
	/// </summary>
	private void GroupKey(int group, bool ctrl)
	{
		if (ctrl)
		{
			if (_units.Count > 0)
			{
				GroupStored?.Invoke(group, new List<CUnit>(_units.Units));
			}
			return;
		}
		if (_lastGroup == group && _units.First is { } first)
		{
			CentreOn(first.Location);
			return;
		}
		if (Player is not { } tag || _state.Country(tag) is not { } player)
		{
			return;
		}
		Select(0);
		CSelectionGroups.Recall(player, group, _units);
		UnitsChanged();
		_lastGroup = group;
	}

	/// <summary>
	/// Which arrow keys the map may not scroll by now, because something before it takes them - across, down: the
	/// in-game menu holds them all, and an edit box with the keyboard takes Left and Right and lets Up and Down go by
	/// (<c>docs/mechanics/interface.md</c>, section 8). The keys are asked each frame rather than heard, so a key
	/// taken elsewhere has to be said here.
	/// </summary>
	public Func<(bool Across, bool Down)>? ScrollKeysHeld { get; set; }

	/// <summary>
	/// Whether the pointer at the screen's edge scrolls the map: the original's, always; an enhanced game's option turns
	/// it off, and a run driven by a script has it off, the pointer lying wherever it was left.
	/// </summary>
	public bool EdgeScrolling { get; set; } = true;

	/// <summary>Where a script's <c>edge:</c> step has the pointer for the edges, in the view's pixels, whatever <see cref="EdgeScrolling"/> says.</summary>
	public Vector2? DrivenEdge { get; set; }

	/// <summary>The player's <c>counter_distance</c>, which the counters and the battle markers go by.</summary>
	public Func<float> CounterDistance { get; set; } = () => CMapCamera.CounterDistance;

	/// <summary>
	/// Whether the wheel, and the pointer at the screen's edge, are to leave the map alone: a main window or the menu is
	/// up, or a window of the drawing library's stands over the whole screen. The lobby holds its wheel by itself
	/// (<see cref="IsLobby"/>) and not its edges.
	/// </summary>
	public Func<bool>? WheelHeld { get; set; }

	/// <summary>The lobby's map stays at the height it opens at, and nothing else moves it while the wheel is held.</summary>
	private bool WheelStill => IsLobby || WheelHeld?.Invoke() == true;

	/// <summary>
	/// Whether the game's hours run beside the frame (<c>CSimulation.BeginAdvance</c>): the camera still moves and the
	/// surface follows it, but nothing reads the game - the layers that draw from it keep what they last drew, and what
	/// asks the game waits for the hours to be collected.
	/// </summary>
	public bool GameBusy
	{
		get => _gameBusy;
		set
		{
			if (_gameBusy == value)
			{
				return;
			}
			_gameBusy = value;
			if (_counters is not null)
			{
				_counters.Held = value;
			}
			if (_names is not null)
			{
				_names.Redraw.Held = value;
			}
			if (_planMarkers is not null)
			{
				_planMarkers.Redraw.Held = value;
			}
		}
	}

	private bool _gameBusy;

	/// <summary>
	/// The frame's scrolling, as the original's camera does it after the drag (<c>docs/mechanics/map.md</c>, section 8;
	/// <see cref="CMapScroll"/>): one step from <c>scroll_speed</c>, the frame's time and the height; the arrows held
	/// move the look target six steps, but only on a frame a key went down and not while the middle button drags; the
	/// pointer at an edge moves it twelve, each edge by itself, whatever the keys did. The camera then eases to the
	/// target as it does to a notch's, or with <c>use_legacy_camera</c> is put there at once.
	/// </summary>
	private void Scroll(double delta)
	{
		(_, float speed, bool legacy) = CameraSettings?.Invoke() ?? (CMapZoom.DefaultSpeed, CMapScroll.DefaultSpeed, false);
		System.Numerics.Vector2 steps = System.Numerics.Vector2.Zero;
		if (!_dragging)
		{
			bool up = Input.IsKeyPressed(Key.Up), down = Input.IsKeyPressed(Key.Down);
			bool left = Input.IsKeyPressed(Key.Left), right = Input.IsKeyPressed(Key.Right);
			if ((up || down || left || right) && ScrollKeysHeld?.Invoke() is var (heldAcross, heldDown))
			{
				(up, down, left, right) = (up && !heldDown, down && !heldDown, left && !heldAcross, right && !heldAcross);
			}
			steps = CMapScroll.Keys(up, down, left, right);
		}
		// Held between two of its repeats an arrow moves nothing, and is the player moving the map all the same.
		_scrolls = steps != System.Numerics.Vector2.Zero;
		if (!_keyDown)
		{
			steps = System.Numerics.Vector2.Zero;
		}
		// The pointer at the screen's edge: only in the window that has the keyboard, and not under a main window, the
		// menu or a window over the whole screen - the lobby's map scrolls so, its wheel alone held. Asked of the screen
		// and not of the window, which hears nothing of a pointer that has left it: past an edge, on a second screen, it
		// scrolls on.
		System.Numerics.Vector2 edge = System.Numerics.Vector2.Zero;
		if (DrivenEdge is { } driven)
		{
			Vector2 seen = GetViewportRect().Size;
			edge = CMapEdgeScroll.Direction(new System.Numerics.Vector2(driven.X, driven.Y), new System.Numerics.Vector2(seen.X, seen.Y));
		}
		else if (EdgeScrolling && WheelHeld?.Invoke() != true && GetWindow().HasFocus())
		{
			Vector2I pointer = DisplayServer.MouseGetPosition() - GetWindow().Position;
			Vector2I view = GetWindow().Size;
			edge = CMapEdgeScroll.Direction(new System.Numerics.Vector2(pointer.X, pointer.Y), new System.Numerics.Vector2(view.X, view.Y));
		}
		// Not back again where the hand that dragged the map has let go of it at the edge, until the pointer has left that.
		_edgeWaits &= edge != System.Numerics.Vector2.Zero;
		if (!_edgeWaits)
		{
			steps += CMapScroll.Edges(edge);
		}
		if (steps == System.Numerics.Vector2.Zero)
		{
			return;
		}
		_scrolls = true;
		EndGlide();
		System.Numerics.Vector2 moved = CMapScroll.Move(steps, CMapScroll.Step(delta, speed, CameraHeight));
		Vector2 by = new(moved.X, moved.Y);
		_hold.Release(moved);
		if (legacy)
		{
			_camera.Position += by;
			ShiftAim(by);
			ClampCamera();
			return;
		}
		_aimWanted = (_aimWanted ?? _camera.Position) + by;
		HoldAim();
	}

	/// <summary>
	/// A key that goes down is noted for the frame, a held key's repeats among them, and left for whatever takes it: the
	/// original's arrows move the map only on a frame that had a key event (<see cref="CMapScroll"/>). The keys its window
	/// procedure puts on that list: the navigation keys, a key that types a character, and any key with Ctrl held.
	/// </summary>
	public override void _Input(InputEvent @event)
	{
		if (TakeHand(@event))
		{
			GetViewport().SetInputAsHandled();
			return;
		}
		if (@event is InputEventKey { Pressed: true } key && (key.Unicode != 0 || key.CtrlPressed || IsNavigationKey(key.Keycode)))
		{
			_keyDown = true;
		}
	}

	/// <summary>The keys the original queues as key downs without Ctrl: the arrows, Home, End, the pages, Escape, Tab and the rest.</summary>
	private static bool IsNavigationKey(Key key) => key is Key.Up or Key.Down or Key.Left or Key.Right or Key.Home or Key.End
		or Key.Pageup or Key.Pagedown or Key.Delete or Key.Escape or Key.Tab or Key.Pause or Key.Shift or Key.Ctrl
		or (>= Key.F1 and <= Key.F24);

	private static readonly int FrameSection = Debug.CFrameSections.Register("map view");

	/// <summary>The camera's frame time, held to its recent median (<see cref="CFramePace"/>).</summary>
	private readonly CFramePace _pace = new();

	public override void _Process(double delta)
	{
		var started = Debug.CFrameSections.Start();
		ProcessFrame(delta);
		Debug.CFrameSections.Stop(FrameSection, started);
	}

	private void ProcessFrame(double delta)
	{
		StepModeFade(delta);
		StepOpening(delta);
		StepGlide(delta);
		StepFocus(delta);
		StepSun(delta);
		StepScreen();
		_surface?.StepLight(delta);
		Vector2 before = _camera.Position;
		float zoomBefore = _camera.Zoom.X;
		// Under the new look the camera moves by the recent frames' median time, a slow frame's made up little by little, so
		// that the burst after it does not make the map lurch (CFramePace); the original's look keeps the frame's own.
		double moving = Springs ? _pace.Next(delta) : delta;
		Vector2? ground = _spot is { } spot ? ScreenToMap(spot) : null;
		if (!_pulled && !_hand.Drags)
		{
			Scroll(moving);
		}
		EaseCamera(moving);
		StepSway(moving, before, zoomBefore);
		_hold.Step((float)moving);
		if (ground is { } under)
		{
			// What was under the pointer goes with the frame's scroll, and stays there through its zoom and its lean.
			HoldSpot(under + _camera.Position - before);
		}
		StepHand((float)moving);
		_notched = false;
		_pulled = false;
		_keyDown = false;
		if (_camera.Position != before)
		{
			UpdateHover(GetViewport().GetMousePosition());
		}
		// The surface follows the 2D camera wherever it was moved from; nothing is made again where it has not.
		_surface?.SetView(_camera.Position, _camera.Zoom.X, GetViewportRect().Size, ShownTilt, ShownTurn);
		if (ShownTilt > 0f || _draped)
		{
			UpdateLean();
		}
		_battles?.ViewChanged(_camera.Position, _camera.Zoom.X, GetViewportRect().Size, _leanMade);
		ShowOverlays();
		// The colours made again where the effect files' names have changed: what is known goes in their alpha or not.
		if (_surface is { } drawn && drawn.DefinesMade != _coloursUnder && !GameBusy)
		{
			_coloursUnder = drawn.DefinesMade;
			TakeNameColour();
			RefreshColours();
		}
		if (_provinceNames is not null)
		{
			_provinceNames.FadeSeconds = LayerFade;
		}
		if (_counters is not null)
		{
			_counters.FadeSeconds = LayerFade;
		}
		ApplyHatch();
		_provinceNames?.SetView(_camera.Position, _camera.Zoom.X, GetViewportRect().Size, delta);
		StepCountryNames(delta);
		_mapTexts?.SetView(CameraHeight);
		_sinceBorders += delta;
		_sinceCustom += delta;
		// While the game's hours run beside the frame the camera moves and nothing of the game is read: what follows
		// reads it, and waits for them.
		if (GameBusy)
		{
			return;
		}
		if (_customDue && _sinceCustom >= CustomInterval)
		{
			_customDue = false;
			_sinceCustom = 0;
			if (CustomShown?.Ramp is not null)
			{
				// Shaded, the tint alone is made again; in full, or with no surface to tint, the map's colours.
				if (_customShaded && _surface is not null)
				{
					RefreshTint();
				}
				else
				{
					RefreshColours();
				}
			}
		}
		UpdateFrontLines();
		// Every unit of the country's looked at: again where a command has run or another unit is chosen, not every frame.
		if (_planMarkers is not null && _counters is not null
			&& (_counters.Executed is not { } ran || _markersFor != (_units.Single, ran(), _state, _player)))
		{
			_markersFor = _counters.Executed is { } now ? (_units.Single, now(), _state, _player) : null;
			CPlanMarkers.CMarkers markers = CPlanMarkers.Of(_state, _state.Country(_player), _units.Single);
			_planMarkers.SetObjectives(markers.Objectives);
			_counters.PlanArrows = markers.Arrows;
		}
		UpdateConvoyArrows();
		if (_counters is not null)
		{
			_counters.AlliedObjectives.SetMarkers(_player is { } played
				? CObjectiveMarkers.Build(_state, played)
				: new List<CObjectiveMarker>());
		}
		ChooseCursor();
		if (_bordersDirty && (_sinceBorders >= BordersInterval || _bordersAt < 0))
		{
			_bordersDirty = false;
			_sinceBorders = 0;
			var borders = Debug.CFrameSections.Start();
			RefreshBorders();
			Debug.CFrameSections.Stop(BordersSection, borders);
		}
	}

	/// <summary>What the plans' markers were last made for: the one unit selected, the commands run, the game and whose eyes.</summary>
	private (Sim.Units.CUnit? Unit, long Executed, CGameState State, CCountryTag? Player)? _markersFor;

	/// <summary>The convoy arrows made when each country's convoys had last changed this many times; a country not in it has changed since.</summary>
	private readonly Dictionary<CCountryTag, int> _convoyChangesDrawn = new();

	/// <summary>
	/// Each frame, as the original's in-game screen does: outside the supply and naval modes - and ours of convoys - the convoy arrows are taken
	/// away; in them they are made again where fewer are hung than the player has convoys, or where his convoys have
	/// changed since they were made - and not otherwise, so a convoy whose way is found again keeps its old arrow
	/// (<c>docs/mechanics/convoyarrows.md</c>, section 3).
	/// </summary>
	private void UpdateConvoyArrows()
	{
		if (_counters is null)
		{
			return;
		}
		if (Mode is not (MapMode.Supply or MapMode.Naval or MapMode.Convoy) || Subject is not { } played || _state.Country(played) is not { } player)
		{
			_counters.ConvoyArrows = new List<CConvoyArrow>();
			return;
		}
		bool changed = !_convoyChangesDrawn.TryGetValue(played, out int drawn) || drawn != player.ConvoyChanges;
		if (_counters.ConvoyArrows.Count < CConvoyArrows.Wanted(_state, player) || changed)
		{
			_convoyChangesDrawn[played] = player.ConvoyChanges;
			_counters.ConvoyArrows = CConvoyArrows.Of(_state, player, _map.NavalBasePositions, _map.Width);
		}
	}
}
