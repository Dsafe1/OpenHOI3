using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Gfx;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Map;

/// <summary>
/// The units on the map, as counters: one stack to a province, the higher rank on
/// top, the top one with its owner's flag and its two figures. A child of the map view,
/// so its coordinates are map pixels with north at the top. See
/// <c>docs/mechanics/mapunits.md</c>.
/// </summary>
public partial class CUnitCounters : Node2D
{
	/// <summary>Its redraws, put off while the game's hours run beside the frame (<see cref="CHeldRedraw"/>).</summary>
	public CHeldRedraw Redraw => _redraw ??= new CHeldRedraw(this);

	private CHeldRedraw? _redraw;

	/// <summary>Whether the game's hours run beside the frame: its redraws wait, and its hierarchy's lines with them.</summary>
	public bool Held
	{
		set
		{
			Redraw.Held = value;
			_hierarchy.Redraw.Held = value;
		}
	}

	/// <summary>Under this many pixels of the screen a counter is not drawn, nor a text written.</summary>
	private const float LeastCounterOnScreen = 6f;
	private const float LeastTextOnScreen = 5f;

	/// <summary>Whether each counter's pointer is shown, and in its green or its red frame.</summary>
	private readonly Interface.Map.CMovePointers _pointers = new();


	private CMap _map = null!;
	private CGameState _state = null!;
	private CGuiContext _gui = null!;
	private CCounterKind? _far;
	private CCounterKind? _near;
	private CBillboardType? _pointer;
	private Texture2D? _pointerTexture;
	private CPathArrows _arrows = null!;

	/// <summary>
	/// The selected units' ways, a drawer of their own over the plans' arrows (<see cref="_arrows"/>) and under the
	/// counters, as they were drawn after them in one. Laid again only where they may have changed
	/// (<see cref="PathsStale"/>), not at each redraw: a box over a front selects hundreds of units on the move, and
	/// laying their arrows was most of every frame that panned (docs/performance.md, section 19).
	/// </summary>
	private CPathArrows _paths = null!;

	/// <summary>The node <see cref="_paths"/> hang under: hidden where no counter is drawn, as no way is then.</summary>
	private Node2D _pathLayer = null!;
	private Node2D _arrowLayer = null!;

	/// <summary>Whether the ways are to be laid again at the next drawing: the selection or the game changed.</summary>
	private bool _pathsStale = true;

	/// <summary>The commands the game had run when the ways were last laid (<see cref="Executed"/>).</summary>
	private long _pathsExecuted = long.MinValue;

	/// <summary>
	/// The commands the game has run, <c>CSimulation.Executed</c>: every change to the game is one, an hour among them, so
	/// that a unit's way, where it stands and how much of the way it has walked are as they were while it has not moved.
	/// Null in a tool, where the ways are laid at every drawing. The hierarchy's lines are given it too.
	/// </summary>
	public Func<long>? Executed
	{
		get => _executed;
		set
		{
			_executed = value;
			_hierarchy.Executed = value;
		}
	}

	private Func<long>? _executed;

	/// <summary>
	/// Each province's cursor - the place in its list of the unit selected last in it (<see cref="Drawn"/>) - worked out
	/// once from the selection and the provinces' lists, where each stack drawn walked the whole selection; null when
	/// either has changed.
	/// </summary>
	private Dictionary<int, int>? _cursors;

	/// <summary>
	/// The convoy arrows' own drawer, hung under the buildings: in the original a convoy arrow lies half a unit over the
	/// surface and a naval base's picture stands over it (<c>docs/mechanics/convoyarrows.md</c>, section 2).
	/// </summary>
	private CPathArrows _convoyDrawer = null!;

	/// <summary>What the pointers of units on the move are drawn with: the install's billboard.fx, or null to draw them plainly.</summary>
	private ShaderMaterial? _pointerMaterial;
	private CHierarchyLayer _hierarchy = null!;
	private CBuildingIcons _buildings = null!;
	private CObjectiveFlags _objectives = null!;
	private CAirMapLayer _airMap = null!;
	private CBattleMarkers _markers = null!;

	private List<CMapStack> _stacks = new();
	private readonly Dictionary<string, Texture2D?> _flags = new(StringComparer.OrdinalIgnoreCase);
	private readonly List<CMapCounter> _drawn = new();
	private float _zoom = 1f;
	private Rect2 _view;
	private CSelection _selection = new();
	private readonly HashSet<CUnit> _selectedSet = new();

	/// <summary>
	/// Each unit with a counter: its province, its place in the province's list and its stack's kind and number among
	/// <see cref="_stacks"/>, made again with the stacks.
	/// </summary>
	private Dictionary<CUnit, CListPlace> _listPlaces = new();

	private readonly record struct CListPlace(int Province, int Index, EMapStack Kind, int Stack);

	/// <summary>
	/// Where the counters are drawn: two canvas items to a counter, in the order drawn - its plate through
	/// <c>counter.fx</c>, which is a material of its own, and then its pointer, flag and figures - kept from frame to frame
	/// and refilled.
	/// </summary>
	private Node2D _plates = null!;
	private readonly List<Rid> _items = new();
	private int _itemsUsed;

	/// <summary>The first selected unit, or null: whose hierarchy is drawn and whose reach the air map dims by.</summary>
	private CUnit? _selected => _selection.First;

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CMap map, CGameState state, CGuiContext gui, CCounterTypes types, CBillboardTypes billboards,
		CArrowTypes arrows)
	{
		_arrows = new CPathArrows(gui, arrows);
		_paths = new CPathArrows(gui, arrows);
		_convoyDrawer = new CPathArrows(gui, arrows);
		_pointerMaterial = CBillboardMaterial.Make(gui, billboards);
		_pointer = billboards.Find(CBillboardTypes.CounterArrow);
		if (_pointer is not null && _pointer.TextureFile.Length != 0 && gui.Textures.Exists(_pointer.TextureFile))
		{
			_pointerTexture = gui.Textures.LoadFromGamePath(_pointer.TextureFile);
		}
		_map = map;
		_state = state;
		_gui = gui;
		_far = CCounterKind.Create(gui, types.Find(CCounterTypes.Far), CCounterText.FarSprite, carriesName: false);
		_near = CCounterKind.Create(gui, types.Find(CCounterTypes.Near), CCounterText.NearSprite, carriesName: true);
		TextureFilter = TextureFilterEnum.LinearWithMipmaps;

		// Lowest, the supply and naval modes' convoy arrows, which the buildings' pictures stand over - behind this node
		// and added first, as the naval mode's pictures are behind it too and drawn before every child that is not.
		var convoyLayer = new Node2D { Name = "ConvoyArrows", ShowBehindParent = true };
		AddChild(convoyLayer);
		_convoyDrawer.SetParent(convoyLayer);

		// Under the counters: first the buildings, then the lines of a selected unit's hierarchy.
		_buildings = new CBuildingIcons { Name = "Buildings" };
		_buildings.Setup(map, state, gui, billboards);
		AddChild(_buildings);

		// In the buildings' group and after them, the markers of allied objectives (provinceview.md, section 6).
		_objectives = new CObjectiveFlags { Name = "AlliedObjectives", ShowBehindParent = true };
		_objectives.Setup(map, state, gui, billboards);
		AddChild(_objectives);

		// Over the buildings, in the air map mode: its rings, large pictures and icons.
		_airMap = new CAirMapLayer { Name = "AirMap", ShowBehindParent = true };
		_airMap.Setup(map, state, gui, billboards);
		AddChild(_airMap);

		// Beside it, the naval mode's large naval bases and icons, and the resources mode's icons (mapmodes.md).
		_navalMap = new CNavalMapLayer { Name = "NavalMap", ShowBehindParent = true };
		_navalMap.Setup(map, state, gui, billboards);
		AddChild(_navalMap);
		_resourceMap = new CResourceMapLayer { Name = "ResourceMap", ShowBehindParent = true };
		_resourceMap.Setup(map, state, gui, billboards);
		AddChild(_resourceMap);

		_hierarchy = new CHierarchyLayer { Name = "Hierarchy" };
		_hierarchy.Setup(map, state, gui);
		AddChild(_hierarchy);

		// The selected units' ways, over the lines and under the counters.
		_arrowLayer = new Node2D { Name = "Arrows" };
		AddChild(_arrowLayer);
		_arrows.SetParent(_arrowLayer);
		_pathLayer = new Node2D { Name = "Paths" };
		AddChild(_pathLayer);
		_paths.SetParent(_pathLayer);

		// The counters themselves, over the lines.
		_plates = new Node2D { Name = "Plates" };
		AddChild(_plates);

		// Over the counters: the markers of the battles the player has a part in.
		_markers = new CBattleMarkers { Name = "Battles", CounterDistance = () => CounterDistance(), CounterAt = point => TopAt(point) is not null };
		_markers.Setup(map, state, gui, billboards, PlaceOfUnit);
		AddChild(_markers);

		// Over all of it, in the weather map mode: the clouds, the rain and the snow (weather.md, section 6).
		_weather = new CWeatherLayer { Name = "Weather" };
		_weather.Setup(map, state, gui, billboards);
		AddChild(_weather);
	}

	private CWeatherLayer _weather = null!;
	private CNavalMapLayer _navalMap = null!;
	private CResourceMapLayer _resourceMap = null!;
	private bool _resourceMode;

	/// <summary>What the naval map mode draws over the map.</summary>
	public CNavalMapLayer NavalMap => _navalMap;

	/// <summary>Whether the naval map mode is on, which shows its layer and works it out.</summary>
	public bool NavalMode
	{
		get => _navalMap.Visible;
		set
		{
			_navalMap.Visible = value;
			if (value)
			{
				_navalMap.Refresh();
			}
			ShowBuildings();
		}
	}

	/// <summary>
	/// Shows or hides the buildings' small pictures and the capital markers: in the close view, and not in the air mode
	/// or the naval mode, whose large pictures stand in their place (<see cref="CMapBuildings.AreShown"/>).
	/// </summary>
	private void ShowBuildings()
	{
		// A mode chosen before the map is in the tree has no view yet: the first view told decides the height's half.
		bool far = IsInsideTree() && FarNow();
		bool shown = CMapBuildings.AreShown(far, _airMap.Visible || _navalMap.Visible);
		if (shown != _buildings.Visible)
		{
			_buildings.Visible = shown;
			_buildings.QueueRedraw();
		}
	}

	/// <summary>Whether the resources map mode is on, whose icons show only near.</summary>
	public bool ResourceMode
	{
		get => _resourceMode;
		set
		{
			_resourceMode = value;
			_resourceMap.Visible = value && CameraHeight() < CResourceMapIcons.Highest;
		}
	}

	/// <summary>Whether the weather map mode is on, which shows its pictures.</summary>
	public bool WeatherMode
	{
		get => _weather.Visible;
		set
		{
			_weather.Visible = value;
			_weather.Refresh();
		}
	}

	/// <summary>Takes again the pictures of the weather, as an hour has left it.</summary>
	public void RefreshWeather()
	{
		if (_weather.Visible)
		{
			_weather.Refresh();
		}
	}

	/// <summary>The buildings on the map, the ports and the airfields among them.</summary>
	public CBuildingIcons Buildings => _buildings;

	/// <summary>The markers of the player's allied objectives.</summary>
	public CObjectiveFlags AlliedObjectives => _objectives;

	/// <summary>The markers of the battles being fought.</summary>
	public CBattleMarkers Markers => _markers;

	/// <summary>The battles shown on the ground, told of them as the markers are; the map view's own layer, under the names. Ours.</summary>
	public CBattleEffects? Battles { get; set; }

	/// <summary>What the air map mode draws over the map.</summary>
	public CAirMapLayer AirMap => _airMap;

	/// <summary>
	/// The far counter - the near one where there is no far one - and the interface it finds its pictures in: what a Wiki
	/// map draws a unit's counter with as the map does (<c>docs/mechanics/wiki.md</c>, section 5a); null where neither is drawn.
	/// </summary>
	public (CCounterKind Kind, CGuiContext Gui)? WikiCounters => (_far ?? _near) is { } kind ? (kind, _gui) : null;

	/// <summary>The map's surface, which draws the hierarchy's lines and the air bases' rings where there is one.</summary>
	public CMapSurface? Surface
	{
		set
		{
			_hierarchy.Surface = value;
			_airMap.Surface = value;
		}
	}

	/// <summary>Whether the air map mode is on, which shows its layer and works it out.</summary>
	public bool AirMode
	{
		get => _airMap.Visible;
		set
		{
			_airMap.Visible = value;
			if (value)
			{
				_airMap.Refresh(_selected);
			}
			ShowBuildings();
		}
	}

	/// <summary>Where a battle shown on the ground has a unit: its counter's place, and a fleet in port in its harbour.</summary>
	private Vector2 PlaceInBattle(CUnit unit) =>
		unit.Kind == EUnitKind.Navy && HarbourOf(unit, unit.Location) is { } harbour ? Drawn(harbour) : PlaceOfUnit(unit);

	/// <summary>
	/// Where a unit's counter stands on the middle copy of the map: its stack's place,
	/// or its province's own point for a unit that has no counter.
	/// </summary>
	private Vector2 PlaceOfUnit(CUnit unit)
	{
		if (unit.Location <= 0 || unit.Location >= _map.ProvinceCount)
		{
			return Vector2.Zero;
		}
		CCounterKind? kind = _near ?? _far;
		return kind is not null && CMapCounters.HasCounter(_state, unit)
			? PlaceOf(new CMapStack(unit.Location, CMapCounters.StackOf(_state, unit)), kind)
			: PointOf(unit.Location);
	}

	public override void _Ready()
	{
		Refresh();
	}

	/// <summary>The first unit selected, or null.</summary>
	public CUnit? Selected => _selected;

	/// <summary>
	/// The player's <c>counter_distance</c>, read as each frame is drawn so that the game options' Apply shows at once:
	/// under it the near counter is drawn, at it and above the far one (mapunits.md, section 7).
	/// </summary>
	public Func<float> CounterDistance { get; set; } = () => CMapCamera.CounterDistance;

	/// <summary>The country being played, whose counters alone show a mark in their corner.</summary>
	public CCountryTag? Player
	{
		get => _player;
		set
		{
			_player = value;
			_buildings.Player = value;
			if (_stacks.Count > 0)
			{
				Refresh();
			}
			Redraw.Request();
		}
	}

	private CCountryTag? _player;

	/// <summary>
	/// The player's <c>counter_scale</c>, which the far counters' growth with rank is multiplied by (mapunits.md, section 2):
	/// read from settings.txt and changed by the game options' Apply, from the next frame.
	/// </summary>
	public float CounterScale
	{
		get => _counterScale;
		set
		{
			_counterScale = value;
			Redraw.Request();
		}
	}

	private float _counterScale = 1f;

	/// <summary>Raised when a refresh took out of the selection units that are no longer anywhere.</summary>
	public event Action? SelectionLost;

	/// <summary>
	/// The units whose counters wear the white ring, in the order selected: the map view's own selection, which the
	/// counters are told of with <see cref="SelectionChanged"/>.
	/// </summary>
	public CSelection Selection
	{
		get => _selection;
		set
		{
			_selection = value;
			SelectionChanged();
		}
	}

	/// <summary>Takes up what the selection now holds: the rings, the lines of the hierarchy and the air map's rings.</summary>
	public void SelectionChanged()
	{
		AnswerSelected();
		_selectedSet.Clear();
		_selectedSet.UnionWith(_selection.Units);
		_cursors = null;
		_pathsStale = true;
		// The lines of the hierarchy are the first selected land unit's alone (selection.md, section 4).
		_hierarchy.Unit = _selection.Units.FirstOrDefault(unit => CSelection.KindOf(unit) == ESelectionKind.Land);
		// The air map mode's rings are dimmed by what is selected.
		if (_airMap.Visible)
		{
			_airMap.RefreshCircles(_selected);
		}
		Redraw.Request();
	}

	/// <summary>
	/// Whether the selected unit's hierarchy is drawn on the map: the original's
	/// <c>render_hierarchy</c> setting. Nothing keeps it between games yet.
	/// </summary>
	public bool HierarchyShown
	{
		get => _hierarchy.Shown;
		set => _hierarchy.Shown = value;
	}

	/// <summary>Whether the hierarchy leaves out the garrisons' lines (<see cref="CHierarchyLayer.GarrisonsHidden"/>).</summary>
	public bool GarrisonLinesHidden
	{
		get => _hierarchy.GarrisonsHidden;
		set => _hierarchy.GarrisonsHidden = value;
	}

	/// <summary>
	/// The player's <c>show_unit_names</c>: whether a near counter carries its unit's name or its leader's
	/// (mapunits.md, section 2). Read from settings.txt and changed by the game options' Apply, every counter written again
	/// at once - the original's next frame.
	/// </summary>
	public bool ShowUnitNames
	{
		get => _showUnitNames;
		set
		{
			if (value != _showUnitNames)
			{
				_showUnitNames = value;
				if (IsInsideTree())
				{
					Refresh();
				}
			}
		}
	}

	private bool _showUnitNames;

	/// <summary>Works out again which units are where. Call it when one has been placed, made or moved.</summary>
	private static readonly int RefreshSection = Debug.CFrameSections.Register("counters refresh");
	private static readonly int BuildingsSection = Debug.CFrameSections.Register("buildings refresh");
	private static readonly int CountersBuildSection = Debug.CFrameSections.Register("counters build");

	public void Refresh() => Refresh(null);

	/// <summary>
	/// <see cref="Refresh()"/> from what was read of the game beside the frame where it fits the game as it is now - nothing
	/// run since, the same player and names (<see cref="CMapUnitsRead.Fits"/>) - else from the game itself.
	/// </summary>
	/// <summary>The battles shown on the ground read again: with the rest, and as the player's options change which he is shown. The game stands still for it.</summary>
	public void RefreshBattles() => Battles?.Refresh(_state, Player, PlaceInBattle, PointOf);

	/// <param name="read">What was read, or null; <paramref name="executed"/> the commands the game has run.</param>
	public void Refresh(CMapUnitsRead? read, long executed = -1)
	{
		var started = Debug.CFrameSections.Start();
		RefreshCore(read is not null && read.Fits(_state, executed, Player, _showUnitNames) ? read : null);
		Debug.CFrameSections.Stop(RefreshSection, started);
	}

	/// <summary>
	/// The counters and buildings read from the game now, which may only be read meanwhile: on the hours' own thread after
	/// the hours beside the frame (<c>CSimulation.AfterHoursBeside</c>). Touches nothing of the engine's.
	/// </summary>
	public CMapUnitsRead ReadUnits(long executed) => CMapUnitsRead.Read(_state, _map, executed, Player, _showUnitNames);

	private void RefreshCore(CMapUnitsRead? read)
	{
		// In the original's order of a province's stacks - standing, moving, a battle's two sides, air - so that one drawn
		// over another is drawn later and is the one a click there finds (CMapUnitsRead.Read).
		var build = Debug.CFrameSections.Start();
		read ??= CMapUnitsRead.Read(_state, _map, -1, Player, _showUnitNames);
		_stacks = read.Stacks;
		Debug.CFrameSections.Stop(CountersBuildSection, build);
		// Where each stands, for the pointer's test of every stack each frame (StackAt): a stack's place is the map's and
		// its province's, which no view changes. Its array kept where the count is the same.
		if (_places.Length != _stacks.Count)
		{
			_places = new Vector2[_stacks.Count];
		}
		for (int index = 0; index < _stacks.Count; index++)
		{
			_places[index] = PlaceOf(_stacks[index]);
		}
		// Each counter's pointer, shown and in which frame, by what changed since the last time (mapunits.md, section 2).
		_pointers.Update(_stacks.SelectMany(stack => stack.Counters).Select(counter => counter.Unit), Player);
		KeepPlacesBefore();
		_listPlaces.Clear();
		for (int index = 0; index < _stacks.Count; index++)
		{
			CMapStack stack = _stacks[index];
			foreach (CMapCounter counter in stack.Counters)
			{
				_listPlaces[counter.Unit] = new CListPlace(stack.Province, counter.ListIndex, stack.Kind, index);
			}
		}
		_motion?.Looked(Time.GetTicksMsec() / 1000.0, _state.TotalHours);
		LookAtHours();
		_cursors = null;
		_pathsStale = true;
		// A fleet in port and an air unit at its base have no counter and stay selected
		// all the same, and so does a land unit gone aboard; a unit that is no longer anywhere does not.
		if (_selection.Count > 0 && _selection.RemoveWhere(unit => unit.IsRemoved || !CMapCounters.IsSomewhere(_state, unit)))
		{
			SelectionChanged();
			SelectionLost?.Invoke();
		}
		var buildings = Debug.CFrameSections.Start();
		_buildings.Refresh(read.Buildings, read.Capitals);
		_markers.Refresh();
		RefreshBattles();
		Debug.CFrameSections.Stop(BuildingsSection, buildings);
		Redraw.Request();
	}

	/// <summary>
	/// Ours, where a mod's map look leans the camera (<c>docs/mechanics/mapdraw.md</c>, section 9): each stack drawn where
	/// its place shows on the leant ground, standing up, scaled for its distance (<see cref="CLeanView.Place"/>), and the
	/// pointer's stack found the same way; null, as everywhere else, draws them flat as the original does.
	/// </summary>
	public CLeanView? Lean
	{
		get => _lean;
		set
		{
			_lean = value;
			_buildings.Lean = value;
			_markers.Lean = value;
			_arrows.Lean = value;
			_paths.Lean = value;
			_airMap.Lean = value;
			_navalMap.Lean = value;
			_resourceMap.Lean = value;
			_objectives.Lean = value;
			_weather.Lean = value;
		}
	}

	private CLeanView? _lean;

	/// <summary>The layers that stand on the leant ground with the counters, and do not fade.</summary>
	private bool StandsLeant(CanvasItem layer) => ReferenceEquals(layer, _plates) || ReferenceEquals(layer, _buildings)
		|| ReferenceEquals(layer, _markers) || ReferenceEquals(layer, _pathLayer) || ReferenceEquals(layer, _arrowLayer)
		|| ReferenceEquals(layer, _airMap) || ReferenceEquals(layer, _navalMap) || ReferenceEquals(layer, _resourceMap)
		|| ReferenceEquals(layer, _objectives) || ReferenceEquals(layer, _weather);

	/// <summary>
	/// Every layer of this one but the counters themselves at so much of their clearness: what the leant camera cannot yet
	/// place on its ground fades out as it leans.
	/// </summary>
	public void FadeAllButCounters(float shown, float laid)
	{
		foreach (Node child in GetChildren())
		{
			if (child is CanvasItem layer && !StandsLeant(layer))
			{
				layer.Modulate = new Color(1, 1, 1, ReferenceEquals(layer, _hierarchy) ? laid : shown);
			}
		}
	}

	/// <summary>The lines of a selected unit's hierarchy, which the map view lays on the leant ground.</summary>
	public CanvasItem Hierarchy => _hierarchy;

	/// <summary>Told by the map view whenever what is on screen changes.</summary>
	public void ViewChanged(float zoom, Rect2 view)
	{
		_zoom = zoom;
		_view = view;
		// In the far view the map is bare: no counter, no building, no line of a hierarchy.
		bool close = !FarNow();
		ShowBuildings();
		_objectives.Visible = close;
		_objectives.ViewChanged(view);
		_hierarchy.Visible = close;
		_markers.Visible = close;
		_buildings.ViewChanged(view);
		_airMap.ViewChanged(view);
		_navalMap.ViewChanged(view);
		_resourceMap.Visible = _resourceMode && CameraHeight() < CResourceMapIcons.Highest;
		_resourceMap.ViewChanged(view);
		_markers.ViewChanged(zoom, view);
		_weather.ViewChanged(view);
		_waysRest = false;
		Redraw.Request();
		// Held while the game's hours run, the drawing stays as it was - but a leant camera places each counter by where its
		// spot shows, which moves with the camera: the stacks drawn are placed again for the camera as it is now, from what
		// was drawn, reading nothing of the game. Flat, the counters are in the map's own frame and move with it as they are.
		if (Redraw.Held)
		{
			Relean();
		}
	}

	/// <summary>Each stack drawn: its items, first to past the last, and the point of the map it stands on.</summary>
	private readonly List<(int First, int End, Vector2 Here)> _drawnStacks = new();

	/// <summary>The stacks drawn placed again for the camera's lean as it is now.</summary>
	private bool _releant;

	private void Relean()
	{
		// Flat and not leant before, every stack already stands as drawn: nothing to place (the base game's case).
		if (Lean is null && !_releant)
		{
			return;
		}
		_releant = Lean is not null;
		LayWaysLeant();
		foreach ((int first, int end, Vector2 here) in _drawnStacks)
		{
			Transform2D moved = Transform2D.Identity;
			if (Lean?.Place(new System.Numerics.Vector2(here.X, here.Y)) is ({ } flat, float scale))
			{
				moved = new Transform2D(0f, new Vector2(scale, scale), 0f, new Vector2(flat.X, flat.Y) - here * scale);
			}
			for (int at = first; at < end && at < _items.Count; at++)
			{
				RenderingServer.CanvasItemSetTransform(_items[at], moved);
			}
		}
		PlaceMoved();
	}

	public override void _Process(double delta)
	{
		StepWays(delta);
		StepMotion(delta);
		if (_selected is not null)
		{
			// A selected counter's ring pulses by the clock's seconds, one figure for every counter; lit, where nothing moves.
			CCounterKind.SetPulse(Gui.CInterfaceMotion.Animations ? Ui.CUiAnimator.Now : null);
		}
		StepCloseFade(delta);
	}

	/// <summary>
	/// The seconds what the far view hides - the counters, the buildings, the markers, the objectives - takes to fade out as
	/// the camera rises into it, and in as it comes down: the mod's map look's <c>layer_fade</c>, told by the map view;
	/// nought, the original's, at once. *Ours*.
	/// </summary>
	public float FadeSeconds { get; set; }

	/// <summary>How much of what the far view hides shows; below nought until the first view, which is taken at once.</summary>
	private float _closeAlpha = -1f;

	/// <summary>
	/// Whether the map is bare for the far view: the camera in it and what it hides faded out - so that, rising into it,
	/// the counters are drawn while they fade.
	/// </summary>
	private bool FarNow() => CMapCamera.IsFarView(CameraHeight()) && _closeAlpha <= 0f;

	private void StepCloseFade(double delta)
	{
		if (_zoom <= 0f || !IsInsideTree())
		{
			return;
		}
		float target = CMapCamera.IsFarView(CameraHeight()) ? 0f : 1f;
		float next = _closeAlpha < 0f || FadeSeconds <= 0f ? target : Mathf.MoveToward(_closeAlpha, target, (float)delta / FadeSeconds);
		if (next == _closeAlpha)
		{
			return;
		}
		bool wasFar = FarNow();
		_closeAlpha = next;
		var tint = new Color(1, 1, 1, _closeAlpha);
		_plates.Modulate = tint;
		_buildings.Modulate = tint;
		_markers.Modulate = tint;
		_objectives.Modulate = tint;
		// Faded out, the far view is bare; come back, the counters are drawn again.
		if (FarNow() != wasFar)
		{
			ViewChanged(_zoom, _view);
		}
	}

	public override void _ExitTree()
	{
		foreach (Rid item in _items)
		{
			RenderingServer.FreeRid(item);
		}
		_items.Clear();
		_placed.Clear();
		_tinted.Clear();
		_itemsUsed = 0;
		_arrows.Free();
		_paths.Free();
		_ways.Clear();
		_pathsStale = true;
		_convoyDrawer.Free();
	}

	/// <summary>The next canvas item of the counters, emptied, with no material, at its place in the order drawn.</summary>
	/// <param name="over">Over every other item that is not: a pointer's place (<see cref="CCounterOrder.PointerOver"/>).</param>
	private Rid NextItem(bool over = false)
	{
		if (_itemsUsed == _items.Count)
		{
			_placed.Add(_items.Count);
			Rid made = RenderingServer.CanvasItemCreate();
			RenderingServer.CanvasItemSetParent(made, _plates.GetCanvasItem());
			RenderingServer.CanvasItemSetDrawIndex(made, _items.Count);
			RenderingServer.CanvasItemSetDefaultTextureFilter(made, RenderingServer.CanvasItemTextureFilter.LinearWithMipmaps);
			_items.Add(made);
			_tinted.Add(false);
		}
		Rid item = _items[_itemsUsed];
		PlaceItem(_itemsUsed, over ? OverAll + _itemsUsed : _itemsUsed);
		if (_tinted[_itemsUsed])
		{
			_tinted[_itemsUsed] = false;
			RenderingServer.CanvasItemSetModulate(item, Colors.White);
		}
		_itemsUsed++;
		RenderingServer.CanvasItemClear(item);
		RenderingServer.CanvasItemSetMaterial(item, new Rid());
		RenderingServer.CanvasItemSetTransform(item, Transform2D.Identity);
		return item;
	}

	/// <summary>Empties every canvas item of the counters, ready to be filled again.</summary>
	private void ClearItems()
	{
		for (int index = 0; index < _itemsUsed; index++)
		{
			RenderingServer.CanvasItemClear(_items[index]);
			RenderingServer.CanvasItemSetMaterial(_items[index], new Rid());
		}
		_itemsUsed = 0;
	}

	/// <summary>How high the original's camera would be to show the map as it is shown now.</summary>
	private float CameraHeight()
	{
		return CMapCamera.HeightAt(_zoom, GetViewportRect().Size.Y);
	}

	/// <summary>
	/// The counter type for the present view: the near one from close by, the far one
	/// from further off, and none at all in the far view, where the map is bare.
	/// </summary>
	private CCounterKind? Kind()
	{
		float height = CameraHeight();
		if (FarNow())
		{
			return null;
		}
		CCounterKind? kind = CMapCamera.IsNear(height, CounterDistance()) ? _near ?? _far : _far ?? _near;
		return kind is null || 2f * kind.Type.Scale * _zoom < LeastCounterOnScreen ? null : kind;
	}

	/// <summary>Where each of <see cref="_stacks"/> stands, as <see cref="PlaceOf(CMapStack)"/> gives it: made with them.</summary>
	private Vector2[] _places = System.Array.Empty<Vector2>();

	/// <summary>Where a stack stands, in this node's coordinates, on the middle copy of the map.</summary>
	private Vector2 PlaceOf(CMapStack stack, CCounterKind kind) => PlaceOf(stack);

	/// <summary>Where a stack stands, whatever its counters are drawn as: the place is the map's and the province's.</summary>
	private Vector2 PlaceOf(CMapStack stack) => PlaceOf(stack.Province, stack.Kind);

	private Vector2 PlaceOf(int province, EMapStack stack)
	{
		CMapPosition position = _map.Positions[province];
		var place = new Vector2(position.X + 0.5f, _map.DisplayRow(position.Y) + 0.5f);
		// The stack of aircraft and a land battle's two sides stand on the province's own point, as the standing stack
		// does, and are drawn after it - so over it, the stacks being drawn in the original's order. Only the stack on the
		// move has a point of its own on land; at sea a battle's sides stand to either side.
		System.Numerics.Vector2 offset = CCounterLayout.StackOffset(stack, _state.Province(province).IsSea);
		return place + new Vector2(offset.X, -offset.Y);
	}

	/// <summary>
	/// The pointer beside the counter of a unit on the move: the original's own picture,
	/// its <c>offset</c> away from the counter's middle in the direction the unit is
	/// going, and turned to point that way - green as a way is given, red for a support attack in a battle of the
	/// player's, none after a battle joined otherwise or on arriving (<see cref="Interface.Map.CMovePointers"/>).
	/// </summary>
	private void DrawPointer(Rid item, float heading, int shown, Vector2 counter)
	{
		if (_pointer is null || _pointerTexture is null)
		{
			return;
		}
		System.Numerics.Vector2 at = CCounterLayout.PointerPlace(_pointer, heading);
		float half = CCounterLayout.PointerHalfSize(_pointer);

		// North is up on the map and down on the screen, so the angle turns the other way.
		Vector2 middle = counter + new Vector2(at.X, -at.Y);
		float frame = _pointerTexture.GetWidth() / (float)_pointer.Frames;
		RenderingServer.CanvasItemAddSetTransform(item, new Transform2D(-heading, middle));
		_pointerTexture.DrawRectRegion(item, new Rect2(-half, -half, 2f * half, 2f * half),
			new Rect2(System.Math.Min(shown, _pointer.Frames - 1) * frame, 0f, frame, _pointerTexture.GetHeight()));
		RenderingServer.CanvasItemAddSetTransform(item, Transform2D.Identity);
	}

	/// <summary>The frame a unit's pointer shows, or null where it has none to be seen.</summary>
	private int? PointerOf(CUnit unit) =>
		unit.IsMoving && unit.Location > 0 && _pointer is not null && _pointerTexture is not null ? _pointers.FrameOf(unit) : null;

	/// <summary>The direction a unit on the move is going: from its province's point to that of the next, the short way round.</summary>
	private float HeadingOf(CUnit unit)
	{
		CMapPosition here = _map.Positions[unit.Location];
		CMapPosition next = _map.Positions[unit.Path[0]];
		return CCounterLayout.Heading(here.X, here.Y, next.X, next.Y, _map.Width);
	}

	/// <summary>
	/// The selected unit's way, drawn under the counters as the original draws it: the
	/// arrow's own picture laid along a curve from the unit's counter through the point
	/// of each province ahead of it. The part already walked is taken from the filled
	/// half of the picture and the rest from the outlined half. Only a selected unit has
	/// one. An attack and a retreat have pictures of their own. See
	/// <c>docs/mechanics/movement.md</c>, section 7.
	/// </summary>
	private void DrawPath(CCounterKind kind)
	{
		_pathLayer.Visible = true;
		long executed = Executed?.Invoke() ?? long.MinValue;
		if (!_pathsStale && Executed is not null && executed == _pathsExecuted)
		{
			return;
		}
		_pathsStale = false;
		_pathsExecuted = executed;
		if (Motion is { } motion)
		{
			LayFlowing(kind, motion);
			return;
		}
		_paths.Clear();
		_ways.Clear();
		_fills.Clear();
		// Every selected unit on the move shows its way (selection.md, section 4).
		foreach (CUnit unit in _selection.Units)
		{
			if (unit.IsMoving && unit.Location > 0)
			{
				DrawPath(kind, unit);
			}
		}
	}

	/// <summary>The arrows along the plans of the player's headquarters under an AI.</summary>
	public List<(List<int> Path, bool Own)> PlanArrows
	{
		get => _planArrows;
		set
		{
			if (value.Count != _planArrows.Count || !value.Zip(_planArrows).All(pair => pair.First.Own == pair.Second.Own && pair.First.Path.SequenceEqual(pair.Second.Path)))
			{
				_planArrows = value;
				Redraw.Request();
			}
		}
	}

	private List<(List<int> Path, bool Own)> _planArrows = new();

	/// <summary>
	/// The convoy arrows the supply and naval map modes hang, as the map last made them; empty in any other mode. See
	/// <c>docs/mechanics/convoyarrows.md</c>.
	/// </summary>
	public List<CConvoyArrow> ConvoyArrows
	{
		get => _convoyArrows;
		set
		{
			if (value.Count != 0 || _convoyArrows.Count != 0)
			{
				_convoyArrows = value;
				Redraw.Request();
			}
		}
	}

	private List<CConvoyArrow> _convoyArrows = new();

	/// <summary>
	/// Each convoy arrow through its points as they are - the first and the last shaping the curve only - fully filled,
	/// once, and a map's width either side as every arrow is - under the buildings, not with the units' arrows.
	/// </summary>
	private void DrawConvoyArrows()
	{
		_convoyDrawer.Clear();
		foreach (CConvoyArrow arrow in _convoyArrows)
		{
			if (_convoyDrawer.Texture(arrow.Type) is not { } texture)
			{
				continue;
			}
			var points = new List<System.Numerics.Vector2>(arrow.Points.Count);
			foreach ((int x, int y) in arrow.Points)
			{
				points.Add(new System.Numerics.Vector2(x + 0.5f, _map.DisplayRow(y) + 0.5f));
			}
			_convoyDrawer.Draw(CArrowBand.Through(points), texture, 1f, _map.Width);
		}
	}

	/// <summary>
	/// An arrow through each province's centre on the path and a point a quarter-leg past the last, drawn fully walked and
	/// twice, as the original makes two of it. No point is added beyond the ends, so the first and the last only shape the
	/// curve and the band runs from the second centre to the last (<c>docs/mechanics/mapunits.md</c>, section 12).
	/// </summary>
	private void DrawPlanArrows()
	{
		foreach ((List<int> path, bool own) in _planArrows)
		{
			if (_arrows.Texture(own ? CPlanMarkers.OwnArrow : CPlanMarkers.OtherArrow) is not { } texture)
			{
				continue;
			}
			var points = new List<System.Numerics.Vector2>();
			foreach ((int x, int y) in CPlanMarkers.ArrowPoints(path.Select(id => (_state.Province(id).CentreX, _state.Province(id).CentreY)).ToList()))
			{
				float across = x + 0.5f;
				if (points.Count > 0)
				{
					across += Mathf.Round((points[^1].X - across) / _map.Width) * _map.Width;
				}
				points.Add(new System.Numerics.Vector2(across, _map.DisplayRow(y) + 0.5f));
			}
			List<CArrowSample> band = CArrowBand.Through(points);
			if (band.Count == 0)
			{
				continue;
			}
			_arrows.Draw(band, texture, 1f, _map.Width);
			_arrows.Draw(band, texture, 1f, _map.Width);
		}
	}

	private void DrawPath(CCounterKind kind, CUnit unit)
	{
		Texture2D? arrowTexture = _paths.Texture(CMapArrows.TypeOf(_state, unit));
		if (arrowTexture is null)
		{
			return;
		}
		List<System.Numerics.Vector2> points = PointsOf(kind, unit, new List<System.Numerics.Vector2>());

		// The share of the whole way walked: the effect fills every cut up to the first not yet reached.
		float walked = CMovement.WalkedShare(_state, unit) / (float)CFixedPoint.Scale;
		var way = new CWay(unit.Id, points, arrowTexture, walked);
		way.Arrow = _paths.Draw(BandOf(way, out float filled), arrowTexture, filled, _map.Width);
		way.LaidFor = Lean;
		_ways.Add(way);
	}

	/// <summary>The points a unit's way is drawn through, put in the list given: its counter's place and each province ahead.</summary>
	private List<System.Numerics.Vector2> PointsOf(CCounterKind kind, CUnit unit, List<System.Numerics.Vector2> points)
	{
		// From where its counter is, which for a unit on the move is beside the province's
		// point - or, for a fleet still in port, from the port.
		Vector2 from = CMapCounters.HasCounter(_state, unit)
			? PlaceOf(new CMapStack(unit.Location, CMapCounters.StackOf(_state, unit)), kind)
			: WayPointOf(unit, unit.Location);
		points.Clear();
		points.Add(new System.Numerics.Vector2(from.X, from.Y));
		foreach (int province in unit.Path)
		{
			Vector2 next = WayPointOf(unit, province);
			// The short way round: the east edge of the map is beside the west.
			next.X += Mathf.Round((points[^1].X - next.X) / _map.Width) * _map.Width;
			points.Add(new System.Numerics.Vector2(next.X, next.Y));
		}
		return points;
	}

	private Vector2 PointOf(int province)
	{
		CMapPosition position = _map.Positions[province];
		return new Vector2(position.X + 0.5f, _map.DisplayRow(position.Y) + 0.5f);
	}

	/// <summary>
	/// The point of a province a unit's way is drawn through: the province's own, but
	/// for a fleet in a land province the port.
	/// </summary>
	private Vector2 WayPointOf(CUnit unit, int province)
	{
		if (unit.Kind != EUnitKind.Navy || _map.IsSea(province))
		{
			return PointOf(province);
		}
		CMapPosition port = _map.NavalBasePositions[province];
		return new Vector2(port.X + 0.5f, _map.DisplayRow(port.Y) + 0.5f);
	}

	/// <summary>
	/// The counters of a stack that are drawn, the bottom one first: its top six, from the first of the province's list
	/// or, where a unit of the province is selected, from that unit's place in it, on round the list - so the selected unit
	/// is on top and those after it under it, as the original's province keeps its cursor (mapunits.md, section 3).
	/// </summary>
	private List<CMapCounter> Drawn(CMapStack stack)
	{
		_drawn.Clear();
		// The original's cursor is the place of the unit selected last in the province; the selection's order stands for it.
		int cursor = Cursors().GetValueOrDefault(stack.Province);
		// A stack the player knows too little of shows one counter, not fanned (mapunits.md, section 3).
		int room = stack.Fanned ? CCounterLayout.Drawn(stack.Counters.Count) : 1;
		foreach (CMapCounter counter in CMapCounters.TopDown(stack, cursor))
		{
			if (_drawn.Count == room)
			{
				break;
			}
			_drawn.Insert(0, counter);
		}
		return _drawn;
	}

	/// <summary>
	/// Each province's cursor, by the selection in its order - the last selected unit in a province giving its place in
	/// the province's list - made again after the selection or the counters change (<see cref="_cursors"/>).
	/// </summary>
	private Dictionary<int, int> Cursors()
	{
		if (_cursors is not null)
		{
			return _cursors;
		}
		_cursors = new Dictionary<int, int>();
		foreach (CUnit selected in _selection.Units)
		{
			if (_listPlaces.TryGetValue(selected, out CListPlace place))
			{
				_cursors[place.Province] = place.Index;
			}
		}
		return _cursors;
	}

	private Rect2 RectOf(CCounterKind kind, CMapCounter counter, Vector2 place, int drawn)
	{
		System.Numerics.Vector2 fan = CCounterLayout.FanOffset(drawn);
		return RectAbout(kind, counter, new Vector2(place.X + fan.X, place.Y - fan.Y));
	}

	private Rect2 RectAbout(CCounterKind kind, CMapCounter counter, Vector2 middle)
	{
		float half = CCounterLayout.HalfHeight(kind.Type, counter.Size, CounterScale);
		return new Rect2(middle.X - half * kind.Aspect, middle.Y - half, 2f * half * kind.Aspect, 2f * half);
	}

	private static readonly int DrawSection = Debug.CFrameSections.Register("counters drawn");

	public override void _Draw()
	{
		var started = Debug.CFrameSections.Start();
		DrawLayer();
		Debug.CFrameSections.Stop(DrawSection, started);
	}

	private void DrawLayer()
	{
		ClearItems();
		_drawnStacks.Clear();
		ClearRuns();
		_arrows.Clear();
		DrawConvoyArrows();
		DrawPlanArrows();
		_moved.Clear();
		_movingStacks.Clear();
		if (Kind() is not { } kind)
		{
			_pathLayer.Visible = false;
			_motion?.Clear();
			return;
		}
		float reach = kind.Type.Scale * 4f * Math.Max(1f, CounterScale); // further than any counter of a stack is from its place
		Rect2 view = _view.Grow(reach);
		BeginMotion(view);
		_seen.Clear();
		for (int index = 0; index < _stacks.Count; index++)
		{
			Vector2 place = _places[index];
			for (int copy = -1; copy <= 1; copy++)
			{
				var here = new Vector2(place.X + copy * _map.Width, place.Y);
				if (view.HasPoint(here) || StillIn(view, index, place, copy))
				{
					_seen.Add(new CSeenStack(index, copy, default));
				}
			}
		}
		OrderSeen(kind);
		foreach (CSeenStack seen in _seen)
		{
			var here = new Vector2(_places[seen.Stack].X + seen.Copy * _map.Width, _places[seen.Stack].Y);
			int first = _itemsUsed;
			DrawStack(kind, _stacks[seen.Stack], seen, here);
			_drawnStacks.Add((first, _itemsUsed, here));
			// Leant: the stack's items moved and scaled about its place to where the place shows.
			if (Lean?.Place(new System.Numerics.Vector2(here.X, here.Y)) is ({ } flat, float scale))
			{
				var moved = new Transform2D(0f, new Vector2(scale, scale), 0f, new Vector2(flat.X, flat.Y) - here * scale);
				for (int at = first; at < _itemsUsed; at++)
				{
					RenderingServer.CanvasItemSetTransform(_items[at], moved);
				}
			}
		}
		EndMotion(kind, view);
		DrawPath(kind);
		LayWaysLeant();
	}

	private void DrawStack(CCounterKind kind, CMapStack stack, CSeenStack seen, Vector2 place)
	{
		(int number, int copy) = (seen.Stack, seen.Copy);
		List<CMapCounter> drawn = Drawn(stack);
		int run = _itemsUsed;
		for (int index = 0; index < drawn.Count; index++)
		{
			CMapCounter counter = drawn[index];
			bool top = index == drawn.Count - 1;
			Rect2 rect = RectOf(kind, counter, place, index);
			// The counter through counter.fx, its corner's mark and its ring with it: white on a selected unit's counter
			// and the counter type's second colour on that of every unit under one, pulsing.
			ECounterRing worn = CMapCounters.RingOf(counter.Unit, _selectedSet);
			ECounterMark mark = CCounterShading.MarkOf(counter.Unit, Player);
			// The pointer where the unit's counter shows one - in whichever stack, a support attack's red one standing with its
			// battle.
			int? frame = PointerOf(counter.Unit);
			float heading = frame is null ? 0f : HeadingOf(counter.Unit);
			CCounterGlide? glide = Motion is null ? null : Take(stack, counter, rect.GetCenter() - new Vector2(copy * _map.Width, 0f), frame, heading, top);
			if (glide is not null)
			{
				(frame, heading, top) = (glide.Frame, glide.Heading, top || glide.Dress > 0f);   // on top it wears them, though nothing of them is there yet
			}
			int item = _itemsUsed;
			(int plate, int pointer, int dress) = DrawCounter(kind, counter, rect, mark, worn, frame, heading, top, uppermost: index == drawn.Count - 1);
			if (glide is not null)
			{
				if (glide.Travels)
				{
					// One on its way goes by itself among the others, which go as the stack they are.
					AddRun(run, item, seen.Depth with { Part = index - 1 }, number);
					AddRun(item, _itemsUsed, seen.Depth with { Part = index }, number, glide, CCounterLayout.HalfHeight(kind.Type, counter.Size, CounterScale), kind.Aspect);
					run = _itemsUsed;
				}
				else
				{
					glide.Depth = seen.Depth with { Part = index };
				}
			}
			if (glide is { Moves: true })
			{
				_moved.Add(new CMoved(glide, plate, pointer, dress, place, rect.GetCenter()));
				if (glide.Travels)
				{
					_movingStacks.Add(number);
				}
			}
		}
		AddRun(run, _itemsUsed, seen.Depth with { Part = drawn.Count - 1 }, number);
	}

	/// <summary>
	/// One counter in the items next free: its plate, then its pointer where it shows one, then its flag and figures where it
	/// carries them, each an item of its own - the numbers of the three, the pointer's below nought where there is none.
	/// </summary>
	private (int Plate, int Pointer, int Dress) DrawCounter(CCounterKind kind, CMapCounter counter, Rect2 rect, ECounterMark mark,
		ECounterRing worn, int? frame, float heading, bool dressed, bool uppermost = false)
	{
		int plateAt = _itemsUsed;
		Rid plate = NextItem();
		RenderingServer.CanvasItemSetMaterial(plate, kind.Material(_gui, counter, mark, worn).GetRid());
		kind.Plate.DrawRect(plate, rect, false);

		// What goes over it, under the next counter: the pointer, a plain billboard drawn through billboard.fx, and then the
		// flag and the figures.
		int pointerAt = -1;
		if (frame is { } shown)
		{
			pointerAt = _itemsUsed;
			Rid pointer = NextItem(NearerOver && CCounterOrder.PointerOver(uppermost, _pointer?.Offset ?? 0f, rect.Size.Y / 2f));
			RenderingServer.CanvasItemSetMaterial(pointer, _pointerMaterial?.GetRid() ?? new Rid());
			DrawPointer(pointer, heading, shown, rect.GetCenter());
		}
		int dressAt = _itemsUsed;
		Rid item = NextItem();
		if (!dressed)
		{
			return (plateAt, pointerAt, dressAt);
		}

		// Only the one on top carries a flag and figures.
		Vector2 middle = rect.GetCenter();
		if (kind.Type.HasFlag && Flag(counter.Unit.Lender ?? counter.Unit.Owner) is { } flag)
		{
			System.Numerics.Vector2 at = CCounterLayout.FlagPlace(kind.Type, counter.Size, CounterScale);
			System.Numerics.Vector2 size = CCounterLayout.FlagSize(kind.Type);
			var where = new Rect2(middle.X + at.X - size.X / 2f, middle.Y - at.Y - size.Y / 2f, size.X, size.Y);
			RenderingServer.CanvasItemAddRect(item, where.Grow(CCounterLayout.FlagFrame(kind.Type)), Colors.Black);
			flag.DrawRect(item, where, false);
		}
		float figures = CCounterLayout.FiguresHeight(kind.Type, counter.Size, CounterScale);
		System.Numerics.Vector2 start = CCounterLayout.FiguresPlace(kind.Type, counter.Size, CounterScale);
		DrawText(item, kind, counter.Figures, new Vector2(middle.X + start.X, middle.Y - start.Y), figures, 0f);
		if (kind.CarriesName)
		{
			// Turned a quarter: it runs down the counter's right edge.
			float name = CCounterLayout.NameHeight(kind.Type, counter.Size, CounterScale);
			start = CCounterLayout.NamePlace(kind.Type, counter.Size, CounterScale);
			DrawText(item, kind, counter.Name, new Vector2(middle.X + start.X, middle.Y - start.Y), name, Mathf.Pi / 2f);
		}
		return (plateAt, pointerAt, dressAt);
	}

	/// <summary>
	/// Writes a text in the counter's font with the start of the line its letters stand
	/// on at a point, a line of it so high, turned by an angle. That is where the
	/// original's figures and name are on a screenshot of one: the figures' left end and
	/// the foot of their digits on the type's place for them.
	/// </summary>
	private void DrawText(Rid item, CCounterKind kind, string text, Vector2 start, float lineHeight, float turned)
	{
		if (text.Length == 0 || kind.Font?.Font is not { } typeface || kind.Font.LineHeight <= 0f
			|| lineHeight * _zoom < LeastTextOnScreen)
		{
			return;
		}
		// The text as it is drawn, before its escapes are looked for (CGuiFont.Shown).
		text = kind.Font.Shown(text);
		float scale = lineHeight / kind.Font.LineHeight;
		RenderingServer.CanvasItemAddSetTransform(item, new Transform2D(turned, new Vector2(scale * kind.Font.Narrowing, scale), 0f, start));
		// Through the font, as the original's: a colour escape changes the colour of what follows and draws nothing, so
		// BlackICE's `§Y7th Cavalry Brigade (Mechanized)§W` is a yellow "7th Cava" on its counter.
		float x = 0f;
		Color colour = kind.Font.Color;
		foreach (CTextRun run in CColouredText.Parse(text))
		{
			colour = kind.Font.RunColour(run.Colour, colour, kind.Font.Color);
			string shown = CWindows1252.ToDisplay(run.Text);
			typeface.DrawString(item, new Vector2(x, 0f), shown, HorizontalAlignment.Left, -1f, kind.Font.Size, colour);
			x += typeface.GetStringSize(shown, HorizontalAlignment.Left, -1f, kind.Font.Size).X;
		}
		RenderingServer.CanvasItemAddSetTransform(item, Transform2D.Identity);
	}

	private Texture2D? Flag(CCountryTag tag)
	{
		string key = tag.ToString();
		if (!_flags.TryGetValue(key, out Texture2D? flag))
		{
			string file = _state.Country(tag)?.FlagFile ?? "";
			flag = file.Length != 0 && _gui.Textures.Exists(file) ? _gui.Textures.LoadFromGamePath(file) : null;
			_flags[key] = flag;
		}
		return flag;
	}

	/// <summary>
	/// The unit a click at a point of the map selects, or null. Only the counter on top
	/// of a stack takes a click - on the edge of one under it the click is the
	/// province's - and it selects the unit on top, then with each further click the
	/// next unit of the stack.
	/// </summary>
	/// <param name="held">
	/// The unit that was under the pointer as the button was let go, where the game's hours ran beside the frame and the click
	/// waited for them: its counter may have travelled on since (<see cref="TopAt"/>).
	/// </param>
	public CUnit? Click(Vector2 point, CUnit? held = null)
	{
		// The stack is stepped through only from the one selected unit's own counter (selection.md, section 2.1); any other
		// stack gives the unit drawn on top of it.
		CMapStack? hit = held is not null && _listPlaces.TryGetValue(held, out CListPlace stands) ? _stacks[stands.Stack] : StackAt(point);
		if (hit is not { } stack)
		{
			return null;
		}
		if (_selection.Single is { } single && stack.Counters.Any(counter => ReferenceEquals(counter.Unit, single)))
		{
			return stack.Next(single);
		}
		List<CMapCounter> drawn = Drawn(stack);
		return drawn.Count > 0 ? drawn[^1].Unit : null;
	}

	/// <summary>The unit whose counter is on top of the stack at a point of the map - the one the map's tooltip tells of - or null.</summary>
	public CUnit? UnitAt(Vector2 point)
	{
		if (StackAt(point) is not { } stack)
		{
			return null;
		}
		List<CMapCounter> drawn = Drawn(stack);
		return drawn.Count > 0 ? drawn[^1].Unit : null;
	}

	/// <summary>The stack whose top counter is at a point of the map, or null.</summary>
	private CMapStack? StackAt(Vector2 point)
	{
		if (Kind() is not { } kind)
		{
			return null;
		}
		float reach = kind.Type.Scale * 4f * Math.Max(1f, CounterScale);
		// Leant, the pointer's point of the 2D view - where its ground is drawn - and each stack's counters looked for about
		// where that stack is drawn, the reach widened as a near stack is drawn larger.
		Vector2? pointer = Lean?.Place(new System.Numerics.Vector2(point.X, point.Y)) is ({ } at, _) ? new Vector2(at.X, at.Y) : null;
		if (pointer is not null)
		{
			reach *= 4f;
		}
		float x = Mathf.PosMod(point.X, _map.Width);
		CMapStack? found = null;
		int foundAt = -1, width = _map.Width;
		for (int index = 0; index < _stacks.Count; index++)
		{
			// Every stack is tested, several times a frame under the pointer: its place as made with the stacks.
			Vector2 place = _places[index];
			bool travels = _movingStacks.Count > 0 && _movingStacks.Contains(index);
			if (travels)
			{
				place += TopOffset(_stacks[index]);
			}
			float across = System.MathF.Abs(place.X - x);
			if (System.MathF.Min(across, width - across) > reach || System.MathF.Abs(place.Y - point.Y) > reach)
			{
				continue;
			}
			CMapStack stack = _stacks[index];
			// The point, moved onto the copy of the map this stack's place is given on.
			var local = new Vector2(x + Mathf.Round((place.X - x) / _map.Width) * _map.Width, point.Y);
			if (pointer is { } flatPointer)
			{
				if (Lean!.Place(new System.Numerics.Vector2(place.X, place.Y)) is not ({ } drawnAt, float scale))
				{
					continue;
				}
				local = place + (flatPointer - new Vector2(drawnAt.X, drawnAt.Y)) / scale;
			}
			List<CMapCounter> drawn = Drawn(stack);
			int top = drawn.Count - 1;
			if (top >= 0 && RectOf(kind, drawn[top], place, top).HasPoint(local) && (found is null || DrawnOver(index, foundAt)))
			{
				(found, foundAt) = (stack, index);           // of two that overlap, the one drawn over the other
			}
		}
		return found;
	}
}
