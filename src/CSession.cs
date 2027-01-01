using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Map;
using OpenHOI3.Gui;
using OpenHOI3.Interface.BattlePlans;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Messages;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Sound;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Console;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Lua;
using OpenHOI3.Map;
using OpenHOI3.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Missions;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Replay;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;

namespace OpenHOI3;

/// <summary>
/// One game on screen: the game state, the map it is played on, and the nodes that
/// show them.
///
/// A game is an object, not the process. Everything a game owns hangs off this node,
/// so freeing it ends the game and adding another starts a new one - which is what
/// the front end's Play, a load and Resign do (<c>docs/mechanics/frontend.md</c>).
/// </summary>
public partial class CSession : Node
{
	private CDirectorySettings _directories = null!;
	private CAiScripts? _aiScripts;

	/// <summary>The Lua state a dialog asks an offer's chance of, this session's own and made when first asked.</summary>
	private CAiScripts? _displayScripts;
	private bool _displayScriptsFailed;
	private CMapView _mapView = null!;
	private CLocalisation _localisation = null!;

	/// <summary>The soundtrack, which the end-of-game screen and the console's <c>nextsong</c> ask; set before the node enters the tree.</summary>
	public Audio.CMusic? Music { get; init; }

	/// <summary>The localisation the game was made with, which the loading screen writes its lines from after a resign.</summary>
	public CLocalisation Localisation => _localisation;
	private CSimulation _simulation = null!;
	private CTopBar? _topBar;
	private COutliner? _outliner;

	/// <summary>The order of battle browser, which the unit panel and the outliner drag units and leaders into.</summary>
	private COobBrowser? _browser;
	private CProductionView? _production;
	private CTechnologyView? _technology;
	private CDiplomacyView? _diplomacy;
	private CPoliticsView? _politics;
	private CEspionageView? _espionage;
	private CTheatreView? _theatres;
	private CLedgerView? _statistics;
	private CMenuBackground? _menuBackground;

	/// <summary>Ours, where the mod's map look asks: what is under a country screen blurred, in place of the picture.</summary>
	private CScreensBackdrop? _backdrop;

	/// <summary>It, where the map look now in force asks for one: a theme of the mod's may, and another not.</summary>
	private CScreensBackdrop? Backdrop => _backdrop is { } made && made.Wanted ? made : null;

	/// <summary>Whether the outliner stands under the backdrop now, a country screen up over it.</summary>
	private bool _outlinerUnder;

	/// <summary>The plane the in-game interface stands on, leaning with the map's camera where the mod turns it on.</summary>
	private readonly Gui.CHudPlane _plane = new();

	private CBrigadeCards? _cards;

	private CWarfareView? _warfare;
	private CStrategicEffectsView? _strategicEffects;
	private CVictoryConditionsView? _victoryConditions;
	private CanvasLayer? _hud;
	private CGuiContext? _gui;

	/// <summary>The sound effects (<c>docs/mechanics/sound.md</c>): none where the game was made without them.</summary>
	private Audio.CSoundEffects? Sounds => _gui?.Sounds;
	private FrontEnd.CEndGameScreen? _endGame;
	private bool _gameWasFinished;

	/// <summary>Whether the game was over as its hours were last collected: what may be asked while others run.</summary>
	private bool _overAsCollected;
	private bool _victoryDialogShown;
	private CConfirmDialog? _victoryDialog;
	private CProvinceView? _provinceView;
	private CEventWindows? _events;
	private COfferStage? _offerStage;
	private CDeployMenu? _deployMenu;
	private CAlerts? _alerts;
	private CUnitPanel? _unitPanel;

	/// <summary>The hour the player's empty units were last looked at.</summary>
	private long _emptyUnitsHour = -1;
	private COrdersWindow? _orders;
	private CCombatWindow? _combat;
	private CInGameMenu? _menu;
	private Gfx.CBrightnessLayer? _brightness;
	private Label _provinceLabel = null!;
	private Debug.CDebugMenu? _debugMenu;

	/// <summary>The AI debugger, made the first time <c>--aidebug</c> or the console's <c>debug ai</c> asks for it (docs/aidebug.md).</summary>
	private Debug.AiDebug.CAiDebugWindow? _aiDebug;
	private CConsoleView? _console;
	private CChatView? _chat;
	private CTooltips? _tooltips;
	private bool _tooltipDebug;
	private Debug.CFrameLog? _frameLog;
	private int _shownProvince;
	private bool _unitsMoved;
	private bool _hourPassed;
	private bool _ordered;
	private bool _wasMoving;
	private long _whereabouts;
	private int _waiting;
	private int _controlChanges;
	private long _dayColoured;
	private long _airMissions;

	/// <summary>
	/// The recording made with <c>--record=</c> or played back with <c>--replay=</c>, and whether a playback has run out.
	/// </summary>
	private CReplayFile? _replayFile;
	private bool _replayEnded;

	/// <summary>Where the province readout stands: at the screen's edge, and clear of the unit panel when that is up.</summary>
	private const float ReadoutAtEdge = 16f;
	private const float ReadoutBesidePanel = 420f;

	public CGameState State { get; private set; } = null!;

	/// <summary>The country the interface is about, or null when the install has none of that tag.</summary>
	public CCountry? Player { get; private set; }

	public CMap Map { get; private set; } = null!;

	/// <summary>The player's settings, read as the session starts: <c>docs/mechanics/settings.md</c>.</summary>
	public Content.Settings.CUserSettings Settings { get; private set; } = Content.Settings.CUserSettings.Default;
	// The game options window changes them, and the session writes them as it ends (gameoptions.md).

	/// <summary>Has to be called before the node enters the tree.</summary>
	/// <param name="prepared">The game made ready, by the lobby or from the developer switches (<see cref="CSwitchedGame"/>).</param>
	/// <param name="carried">What the session before kept, where this one takes its game over.</param>
	/// <param name="replayFile">The recording <c>--replay=</c> plays or <c>--record=</c> writes, which the session then owns.</param>
	public void Setup(CDirectorySettings directories, FrontEnd.CPreparedGame prepared, Debug.CSessionCarry? carried = null,
		CReplayFile? replayFile = null)
	{
		_directories = directories;
		_prepared = prepared;
		_carried = carried;
		_replayFile = replayFile;
		// The player's settings, from the original's own settings.txt in the Documents folder (settings.md); what of them
		// is not supported is reported as it is read. Read here and not as the node enters the tree, because the music asks
		// for them from the moment the session is made, and the defaults would have it play at full volume until then.
		Settings = Screens.CGameOptionsWindow.ReadSettings(Content.Settings.CUserSettingsReader.DefaultPath(_directories));
		// An enhanced game's own, from the file beside it; a faithful game reads none and has the defaults, which are the original's.
		_enhancedGame = Content.Rules.CRulesReader.IsEnhanced(_directories);
		if (_enhancedGame)
		{
			EnhancedSettings = Content.Settings.CEnhancedSettingsFile.Read(Content.Settings.CEnhancedSettingsFile.DefaultPath(_directories));
		}
	}

	private Debug.CSessionCarry? _carried;

	/// <summary>
	/// Raised when the screens are to be made again around the same game: the console's <c>tag</c>, <c>reloadinterface</c> and
	/// <c>reloadfx</c>. Every screen is told who plays and what it is built from as it is made.
	/// </summary>
	public event System.Action<FrontEnd.CPreparedGame, Debug.CSessionCarry>? Replaced;

	/// <summary>Whether what the session holds has gone to the next, which then owns it.</summary>
	private bool _handedOver;

	/// <summary>Whether the next session is to read the interface again.</summary>
	private bool _readInterfaceAgain;

	private bool _wireframe;

	private FrontEnd.CPreparedGame _prepared = null!;

	/// <summary>
	/// Whether <c>--click=</c> is this session's to play: where the developer switches made the game, and not where the
	/// front end handed it over, having played the clicks itself. Every game comes prepared now, so that
	/// can no longer be told from the prepared game, and at first no game played them.
	/// </summary>
	public bool PlaysClicks { get; init; }

	/// <summary>
	/// In a playback: the switches' script, which one session begins and which goes on in those that take its place
	/// (docs/replay.md, section 18); null in any other game.
	/// </summary>
	public Content.Replays.CPlaybackScript<CSession>? Script { get; init; }

	/// <summary>
	/// The program's keeper of the map's surface: the main menu's is taken over where it was made from the same map and
	/// files, rather than made again (CMapSurfaceKeeper).
	/// </summary>
	public required CMapSurfaceKeeper Surfaces { get; init; }

	/// <summary>Raised when the player resigns: the game is to end and the front end come back (frontend.md, section 1).</summary>
	public event System.Action? Resigned;

	public override void _Ready()
	{
		// The game is made before the session, on the loading screen: by the lobby, or from the developer switches
		// (CSwitchedGame). What is left here makes the map and the interface, on the main thread, under that screen.
		ReadyPrepared(_prepared);
	}

	/// <summary>
	/// A game made ready: what it read is the session's now, the Lua among it, and whoever its state says plays plays it
	/// (frontend.md, section 3). The developer switches that make a game have been asked by then; the rest are asked here.
	/// </summary>
	private void ReadyPrepared(FrontEnd.CPreparedGame prepared)
	{
		_localisation = prepared.Localisation;
		Map = prepared.Map;
		_aiScripts = prepared.AiScripts;
		State = prepared.State;
		// Which engine runs the game, which an enhanced save records (docs/launcher.md, section 8).
		State.EngineVersion = Content.Launch.CEngineFile.VersionBeside(OS.GetExecutablePath());
		// A session made again around a playback goes on with its simulation: a new one would enter the game again and
		// lose what waits in its queue, and the playback would no longer be the game recorded.
		// A game entered as it was made, as a new observer game is, is not entered again either.
		_simulation = _carried?.Simulation ?? prepared.Simulation ?? new CSimulation(State, arriving: Arriving);
		// From here on screens look at the game between its commands, and a look keeps nothing in it: who stands where and
		// the supply network are made by a running command alone (docs/multiplayer.md, section 3).
		State.ScreensLook = true;
		// And what a dialog asks the install's Lua - an offer's chance - it asks a Lua state of its own, made the first
		// time one is asked: never the state the AI's ministers run in (docs/multiplayer.md, section 12).
		State.DisplayScripts = () =>
		{
			if (_displayScripts is null && !_displayScriptsFailed)
			{
				var clock = Stopwatch.StartNew();
				try
				{
					_displayScripts = new CAiScripts(_directories);
					GD.Print($"Lua: a state for the dialogs' chances made in {clock.ElapsedMilliseconds} ms.");
				}
				catch (System.Exception failed)
				{
					// Without it the game's own state answers, as it did.
					_displayScriptsFailed = true;
					CDiagnostics.Warn($"lua: no state of its own for the dialogs' chances, so the game's answers: {failed.Message}");
				}
			}
			return _displayScripts;
		};
		// Between several machines the game's played countries are every player's, and this machine's is the one the host
		// gave it (docs/multiplayer.md, section 6).
		Player = Net?.Country is { } given ? State.Country(given)
			: LookThrough is { } look && State.Replay is { IsReplaying: true } && State.Country(look) is { } seen ? seen
			// A game watched is looked at through the country chosen, at first the one the mod names (docs/mechanics/observer.md, section 3).
			: State.Observed ? Sim.Observer.CObserverGame.FirstLooked(State, LookThrough ?? Content.Headless.CHeadlessFile.Read(_directories).Watch)
			: State.Played.Count > 0 ? State.Country(State.Played.First()) : null;
		_enteredAs = _carried is { } carried ? carried.EnteredAs : Player?.Tag;
		_mapCache = prepared.Cache;
		_quadTiles = prepared.Tiles;
		// A theme may have a look of its own for who plays; before anything is drawn (uilanguage.md, section 8.2).
		prepared.Gui.UiLanguage?.TakeNation(Player?.Tag.ToString() ?? "");
		ShowGame(prepared.Gui);
		// The host's or the client's session made around the simulation, after the pace a session before left was taken
		// up: a client's clock shows the host's from here on.
		if (Net is not null)
		{
			// As the host writes the game it sends: a client in step makes the same bytes and is sent nothing.
			Net.SaveNow = NetGameBytes;
		}
		Net?.Bind(_simulation);
		// The game's hours are started after each frame is drawn, and run beside the next (StartHours).
		RenderingServer.FramePostDraw += StartHours;
	}

	/// <summary>
	/// The country the game was entered with. The original gives the top bar and the country screens its pictures once, as
	/// the game is entered, and the console's <c>tag</c> does not give them again (<c>docs/mechanics/console.md</c>,
	/// section 3), so a session made again around the game keeps the first one's.
	/// </summary>
	private CCountryTag? _enteredAs;

	/// <summary>The map cache and its quad tiles as read before the session, handed on to the next session made around the game.</summary>
	private CMapCache? _mapCache;
	private IReadOnlyList<CQuadTile>? _quadTiles;

	/// <summary>The map, the interface and the developer switches, once the game and its simulation are made.</summary>
	private void ShowGame(CGuiContext gui)
	{
		_mapView = new CMapView { Name = "Map", PlanSigns = new CBattlePlanSigns { Name = "BattlePlanSigns" } };
		_mapView.Setup(Map, State);
		_mapView.Player = Player?.Tag;
		// The map chooses the cursor each frame of a game, as the original's does (cursors.md, section 3).
		_mapView.Cursors = gui.Cursors;
		// Each region's colour, handed out once from interface/colors.txt: the region and theatre modes paint with them.
		IReadOnlyList<CColor> interfaceColours = CInterfaceColorsReader.Read(_directories);
		_mapView.RegionColours = CRegionMapColours.Assign(State.Regions, interfaceColours);
		_mapView.ContinentColours = CRegionMapColours.AssignContinents(Map.ContinentNames, interfaceColours);
		_mapView.SetupCounters(gui, CCounterTypes.Load(_directories), CBillboardTypes.Load(_directories),
			CArrowTypes.Load(_directories));
		// The player's settings the counters are drawn by, as they are read at start and as Apply changes them.
		if (_mapView.Counters is { } drawn)
		{
			drawn.CounterScale = Settings.CounterScale;
			drawn.HierarchyShown = Settings.RenderHierarchy;
			drawn.ShowUnitNames = UnitNamesShown(Settings);
			// The selected units' ways are laid again only where a command has run since, or the selection changed.
			drawn.Executed = () => _simulation.Executed;
			drawn.Hours = HoursNow;
		}
		CMapCache cache = _mapCache ??= CMapView.OpenCache(_directories, Map);
		_quadTiles ??= CQuadCache.Load(cache, problem => GD.PushWarning($"map: {problem}"));
		_mapView.SetupSurface(gui, _directories, cache, Settings.SimpleWater, Settings.Waves,
			Settings.RenderTrees || UserArguments().Contains("--trees"), Surfaces, _quadTiles);
		AddChild(_mapView);

		// F11 and F12, the original's two pictures (docs/mechanics/screenshots.md).
		var pictureKeys = new Screenshots.CPictureKeys { Name = "PictureKeys" };
		pictureKeys.Setup(_directories, _localisation.Localise, () => GameBusy, playersOnly => new Screenshots.CMapShot(
			Interface.Screenshots.CScreenshotNames.MapStem(Player?.Tag.Value ?? "---", Net is not null, State.Date, State.Hour),
			Map.Width, Map.Height, Interface.Screenshots.CMapPicture.Make(State, Map, playersOnly)));
		AddChild(pictureKeys);

		MakeInterface(gui);
		_simulation.DayPassed += () => _unitsMoved = true;
		_simulation.DayPassed += DecideAutosave;
		_simulation.HourPassed += () => _hourPassed = true;
		_simulation.AfterHoursBeside = ReadAfterHours;

		_mapView.RenderLayers = Settings.RenderTrees || UserArguments().Contains("--trees") ? 0xFFFF : 0xFFFE;
		if (_carried is { } carried)
		{
			TakeUp(carried);
		}
		else if (Player is { ActingCapital: > 0 } played)
		{
			// A game opens over the player's capital, at the height the original's camera starts at - a new game and a
			// loaded one alike (so decided). Before the map modes are prepared, so that the view
			// the loading screen makes ready is the one the game opens on.
			_mapView.CentreOnFrom(played.ActingCapital, CMapCamera.StartHeight);
		}
		// Ours, in an enhanced mod's map look: the game opens on the political map (docs/mechanics/mapdraw.md, section 9).
		if (_carried is null && _mapView.NewLook)
		{
			_mapView.Mode = CMapView.MapMode.Political;
		}
	}

	/// <summary>The interface over the map, for the country played or looked through.</summary>
	private void MakeInterface(CGuiContext gui)
	{
		BuildHud(gui);
		// The readout is of the province selected, not of the one under the mouse: it is
		// long, and following the mouse it jumped about.
		_mapView.ProvinceSelected += ShowProvince;
		if (State.Observed)
		{
			_mapView.ProvinceClicked += LookThroughHolder;
		}
	}

	/// <summary>In a game watched, the country a click has just asked to look through, until the frame's end.</summary>
	private CCountryTag? _lookNext;

	/// <summary>A province of a game watched clicked: the game is looked at through its holder from now on (docs/mechanics/observer.md, section 3).</summary>
	private void LookThroughHolder(int province)
	{
		if (_endGame is not null || Sim.Observer.CObserverGame.LookedThroughAt(State, State.Province(province)) is not { } holder
			|| holder == Player?.Tag)
		{
			return;
		}
		LookThroughSoon(holder);
	}

	/// <summary>Another country looked through once the frame has ended: not inside the click, which the interface about to go is still part of.</summary>
	private void LookThroughSoon(CCountryTag tag)
	{
		if (_lookNext is null)
		{
			CallDeferred(MethodName.LookThroughNext);
		}
		_lookNext = tag;
	}

	/// <summary>
	/// A game watched looked at through another country: the interface made again for it, and nothing else. The map stays with
	/// its view, its mode and what is selected on it, and so do the clock, the autosaves' count, the Wiki, the mod's windows,
	/// the console and the developer's switches - where a playback's change of country makes the whole session again.
	/// </summary>
	private void LookThroughNext()
	{
		if (_lookNext is not { } tag || _gui is not { } gui || _hud is not { } old || State.Country(tag) is not { } country)
		{
			_lookNext = null;
			return;
		}
		// Hours running beside the frame are done first, and what they told goes to the interface that was up.
		CollectHours(finish: true);
		HoldInterface(false);
		if (_crossing || _handedOver)
		{
			// Those hours ended a playback's recording, or another session is on its way: that one is looked at through the country.
			_lookNext = null;
			LookChosen?.Invoke(tag);
			return;
		}
		var clock = Stopwatch.StartNew();
		Player = country;
		_enteredAs = tag;
		LookChosen?.Invoke(tag);
		// The plans drawn are the game's and not the window's: the next window takes them up as it does a save's.
		bool plansShown = _battlePlans?.ShowOnMap ?? true;
		if (State.BattlePlansToSave is { } plans)
		{
			State.LoadedBattlePlans.AddRange(plans());
		}
		// And a dialog still to be answered comes up again.
		bool victoryAsked = _victoryDialog is { IsOpen: true };
		string? savesFailed = _saveFailedDialog is { IsOpen: true } ? _saveFailedShown : null;
		State.ForgetListeners();
		_mapView.ForgetListeners();
		foreach (Node? kept in new Node?[] { _provinceLabel, _debugMenu, _console })
		{
			if (kept is not null)
			{
				old.RemoveChild(kept);
			}
		}
		int place = old.GetIndex();
		RemoveChild(old);
		ReleaseMaterials(old, gui.UiLanguage?.Materials.Held());
		old.QueueFree();
		gui.KeyboardFocus = null;
		_modScreens.Clear();                                // the mod's own screens went with the interface, and are made again
		// A theme may have a look of its own for the country now looked through (uilanguage.md, section 8.2).
		gui.UiLanguage?.TakeNation(tag.ToString());
		_saveFailedDialog = null;
		_shownModeButton = -1;
		_unitsRead = null;
		_mapView.Player = tag;
		MakeInterface(gui);
		// Under the layers it stood under, the tooltips' among them.
		MoveChild(_hud, place);
		if (_battlePlans is not null)
		{
			_battlePlans.ShowOnMap = plansShown;
		}
		_lookNext = null;
		// What is drawn by who looks on, and the province clicked, in the new interface.
		_mapView.RefreshColours();
		_mapView.RefreshModeIcons();
		_unitsMoved = true;
		ShowProvinceView(_mapView.SelectedProvince);
		ShowProvince(_mapView.SelectedProvince);
		if (victoryAsked)
		{
			_victoryDialogShown = false;
			ShowVictoryDialog();
		}
		if (savesFailed is not null)
		{
			TellSavesFailed(savesFailed.Split('\n').ToList());
		}
		GD.Print($"Looked at through {tag}: the interface made again in {clock.ElapsedMilliseconds} ms.");
	}

	/// <summary>
	/// The materials of an interface that has left the tree let go of now, a bar and a shield having its own each
	/// (CProgressBars, CShieldView) - a button's are everybody's and stay (CButtonShader). Each holds a block of video memory until the collector comes to
	/// its wrapper - which in a game standing still may be never: 40 changes of country kept 3 GB (docs/performance.md).
	/// </summary>
	/// <param name="kept">Those of the interface language, which are no element's own.</param>
	private static void ReleaseMaterials(Node of, HashSet<ShaderMaterial>? kept)
	{
		if (of is CanvasItem { Material: ShaderMaterial material } && !CButtonShader.IsShared(material) && kept?.Contains(material) != true)
		{
			material.Dispose();
		}
		int count = of.GetChildCount(includeInternal: true);
		for (int i = 0; i < count; i++)
		{
			ReleaseMaterials(of.GetChild(i, includeInternal: true), kept);
		}
	}

	/// <summary>
	/// The loading screen's last steps, the map shown under it: every map mode's surface made, and the first frames drawn
	/// until they come at their ordinary pace, so that neither stops the game once it is shown
	/// (<c>docs/mechanics/loadingscreen.md</c>).
	/// </summary>
	public async System.Threading.Tasks.Task PrepareMapModes(Loading.CLoadingScreen screen)
	{
		screen.Say(Loading.CLoadingSteps.MapModes);
		await screen.Drawn();
		var clock = Stopwatch.StartNew();
		while (_mapView.Surface3D?.PrepareNow() == true)
		{
			await screen.Drawn();
			await screen.Breathe();
		}
		await screen.Settled();
		await screen.Breathe();
		GD.Print($"Map modes prepared in {clock.ElapsedMilliseconds} ms.");
		// The country screens a mod declares to be prepared, made and drawn once behind the loading screen (CCountryView.DrawUnseen).
		var screens = Stopwatch.StartNew();
		var unseen = AllScreens
			.Where(view => view is { Prepared: true }).Select(view => view!).ToList();
		if (unseen.Count > 0)
		{
			foreach (CCountryView view in unseen)
			{
				view.DrawUnseen(true);
				await screen.Drawn();
				// Once the screen is laid out: what is docked in it is drawn in its place, not nought by nought.
				_nativePages?.PrepareDocked(host => ReferenceEquals(ScreenNamed(host), view));
				await screen.Drawn();
				view.DrawUnseen(false);
				await screen.Breathe();
			}
			GD.Print($"Screens made and drawn once: {unseen.Count} in {screens.ElapsedMilliseconds} ms.");
		}
		if (_nativePages is not null)
		{
			var gathering = Stopwatch.StartNew();
			int gathered = 0;
			foreach (string _ in _nativePages.GatherDocked(host => ScreenNamed(host) is { Prepared: true }))
			{
				gathered++;
				await screen.Drawn();
			}
			GD.Print($"Docked pages gathered once: {gathered} in {gathering.ElapsedMilliseconds} ms.");
		}
		if (_provinceView is { Prepared: true } province && (Player?.Capital ?? 0) is > 0 and int capital)
		{
			province.DrawUnseen(true, State.Province(capital));
			await screen.Drawn();
			await screen.Drawn();
			province.DrawUnseen(false, null);
			await screen.Breathe();
		}
		// And one of each window declared in the interface language that was not drawn behind the main menu, or for a game before
		// (CUiClient.ShowUnseen).
		if (_gui?.UiLanguage is { } language)
		{
			var declared = Stopwatch.StartNew();
			int shown = 0;
			// Each lot is drawn twice, the second time beside the first drawing of the next, and then let go.
			var drawn = new List<Node>();
			foreach (int sofar in language.ShowUnseen(PlaceUnseen()))
			{
				shown = sofar;
				await screen.Drawn();
				foreach (Node before in drawn)
				{
					before.QueueFree();
				}
				drawn = _unseen!.GetChildren().Where(one => !one.IsQueuedForDeletion()).ToList();
			}
			if (shown > 0)
			{
				await screen.Drawn();
			}
			_unseen?.QueueFree();
			_unseen = null;
			GD.Print($"Declared windows drawn once: {shown} in {declared.ElapsedMilliseconds} ms.");
		}
		// So too the statistics' pages - a table and the pies - and every kind of strategic warfare.
		if (_statistics is { OverAll: true } ledger)
		{
			foreach (int page in new[] { 0, 22 })
			{
				ledger.DrawUnseen(true, page);
				await screen.Drawn();
				await screen.Drawn();
			}
			ledger.DrawUnseen(false);
		}
		if (_warfare is { OverAll: true } warfare)
		{
			for (int tab = 0; tab < 3; tab++)
			{
				warfare.DrawUnseen(true, tab);
				await screen.Drawn();
				await screen.Drawn();
			}
			warfare.DrawUnseen(false);
		}
	}

	/// <summary>What the declared windows are drawn once in, behind the loading screen.</summary>
	private Control? _unseen;

	private Control PlaceUnseen()
	{
		_unseen = new Control { Name = "DeclaredUnseen", MouseFilter = Control.MouseFilterEnum.Ignore };
		_unseen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		_hud.AddChild(_unseen);
		return _unseen;
	}

	/// <summary>
	/// The game shown, the loading screen gone: the developer switches run - after it, so that the clicks they send reach the
	/// game - where the session does not take a game over from the one before.
	/// </summary>
	public void Begin()
	{
		// Ours, in an enhanced mod's map look: the camera comes down onto the player's country, and a change of mode fades
		// from here on (CMapViewTransitions) - not in a scripted run unless it asks with --animate.
		_mapView.FadesModes = true;
		// The camera glides where it is sent - not in a run a script drives, whose clicks need it where it was put.
		_mapView.Glides = !IsScriptedRun() || UserArguments().Contains("--animate");
		if (OpensFromBlack)
		{
			_mapView.PlayOpening(OpeningHigher, OpeningSeconds);
			// The map up from black and out of a blur as the camera comes down, and the interface after it.
			_mapView.PlayFocus(OpeningBlur, 1f, 0f, OpeningSeconds * 0.8f, grey: 1f);
			FadeHudIn(OpeningSeconds * 0.45f, OpeningSeconds * 0.35f);
		}
		FireOpeningEvent(OpensFromBlack ? OpeningSeconds : CInterfaceMotion.Animations ? 0.5f : 0f);
		if (_carried is null || SwitchesAgain)
		{
			RunDeveloperArguments();
		}
		// Between machines never: a machine that stands still holds up the others (docs/performance.md, section 61).
		var spareRoom = new Memory.CSpareRoom { Name = "SpareRoom" };
		spareRoom.Setup(() => Net is null && !GameBusy && _simulation.Pace is { Paused: true, Seeking: false });
		AddChild(spareRoom);
	}

	/// <summary>
	/// Whether the game opens under the new map look with its opening (<see cref="Begin"/>): a game started, not one made
	/// again around the same game, and not in a run a script drives unless it asks with --animate. The loading screen
	/// fades to black before it (Main.StartSession).
	/// </summary>
	public bool OpensFromBlack => _carried is null && _mapView.NewLook && CInterfaceMotion.Animations
		&& (!IsScriptedRun() || UserArguments().Contains("--animate"));

	/// <summary>
	/// Ours: the event a mod's <c>game_start</c> names as its <c>opening_event</c> (frontendlook.md, section 3), fired for
	/// the player once, on a new game (<see cref="NewGame"/>) - not a save loaded, a session made again around the same game
	/// or a playback, which plays back the one its recording posted - after <paramref name="delay"/> seconds, the camera
	/// come down. Posted as the player's command, so that a recording and the other machines of a game between machines
	/// have it as it went: a client's goes to the host as its player's order, for its own country (COrderCheck), and comes
	/// back in the host's order; of players sharing a country, the primary alone posts it.
	/// </summary>
	private void FireOpeningEvent(float delay)
	{
		if (OpeningEvent <= 0 || !NewGame || !_simulation.TakesCommands || Player is null || Net is { Primary: false })
		{
			return;
		}
		CCountryTag whose = Player.Tag;
		GetTree().CreateTimer(delay).Timeout += () =>
		{
			if (IsInstanceValid(this) && IsInsideTree() && !_openingDone)
			{
				_openingDone = true;
				_simulation.Post(new CFireEventCommand(OpeningEvent, whose));
				// Paused, as a game opens, it is shown at once; with the clock running the next hour's turn takes it. A
				// client's comes back from the host.
				if (!GameBusy && Net is not { IsHost: false })
				{
					_simulation.Pump();
				}
			}
		};
	}

	/// <summary>
	/// Whether the session's game is a new one, set by what starts it: Play on a start rather than a save - recorded or
	/// not, though a recorded game is loaded again from its first frame - and, between machines, the game a host sent at
	/// its first frame before its opening was posted (<see cref="Multiplayer.CNetGame.TakeOpening"/>).
	/// </summary>
	public bool NewGame { get; init; }

	/// <summary>
	/// Whether this session's opening event is posted, or handed on with the game a host sent before it was - which may be
	/// under the loading screen, before <see cref="Begin"/> (<see cref="FireOpeningEvent"/>).
	/// </summary>
	private bool _openingDone;

	/// <summary>Whether this session's game is new and its opening event not yet posted nor handed on.</summary>
	private bool OpeningOwed => NewGame && OpeningEvent > 0 && !_openingDone;

	/// <summary>The event fired for the player as a new game opens, nought for none (<see cref="FireOpeningEvent"/>).</summary>
	public int OpeningEvent { get; init; }

	/// <summary>Each of the interface's layers brought from clear to solid, after a delay, over so many seconds.</summary>
	private void FadeHudIn(float delay, float seconds)
	{
		if (_hud is null)
		{
			return;
		}
		foreach (Node child in _hud.GetChildren())
		{
			if (child is CanvasItem item && item.Visible)
			{
				item.Modulate = new Color(item.Modulate, 0f);
				Tween tween = CreateTween();
				tween.TweenInterval(delay);
				tween.TweenProperty(item, "modulate:a", 1f, seconds).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
			}
		}
	}

	/// <summary>How blurred the map is as the game opens, in halvings of the screen's detail.</summary>
	private const float OpeningBlur = 5f;

	/// <summary>How many times higher the opening starts than the height the game opens at, and how long it takes.</summary>
	private const float OpeningHigher = 1.4f;
	private const float OpeningSeconds = 3.1f;

	/// <summary>
	/// Whether the developer switches are run in a session that takes another's place: a playback gone on into its next
	/// recording, whose days the switches ask for (docs/replay.md, section 10).
	/// </summary>
	public bool SwitchesAgain { get; init; }

	/// <summary>
	/// In a playback, and in a game watched: the country whose screens and knowledge are shown, where it is another than the one that played.
	/// The game's played countries stay the recording's - who plays changes how the game goes - and only the looker-on's
	/// country is this one (docs/replay.md, section 15).
	/// </summary>
	public CCountryTag? LookThrough { get; init; }

	/// <summary>Another country chosen to look through, on the playback's bar: whoever makes the next session gives it that one.</summary>
	public event System.Action<CCountryTag>? LookChosen;

	/// <summary>Every screen made again around the same game, for another country to look through - its pictures with it.</summary>
	private bool _keepSimulation;

	private void LookThroughAnother(CCountryTag tag)
	{
		if (State.Observed)
		{
			// A recorded game that was watched: the interface alone is made again, as at a click on the map.
			if (tag != Player?.Tag)
			{
				if (State.Country(tag)?.ActingCapital is > 0 and var seat)
				{
					_mapView.CentreOn(seat);
				}
				LookThroughSoon(tag);
			}
			return;
		}
		_enteredAs = tag;
		_keepSimulation = true;
		// The map goes to the country's capital, at the height it stands at; the next session takes the view over.
		if (State.Country(tag)?.ActingCapital is > 0 and var capital)
		{
			_mapView.CentreOn(capital);
		}
		LookChosen?.Invoke(tag);
		CallDeferred(MethodName.HandOver);
	}

	/// <summary>
	/// This machine's part in a game between several machines, which the boot scene keeps across the sessions of it; null
	/// in a game of one. Set before the node enters the tree.
	/// </summary>
	public Multiplayer.CNetGame? Net { get; init; }

	/// <summary>
	/// On a host whose lobby's game begins, the countries of the players waiting to join it, which no AI runs as it is
	/// entered; empty for any other game, one sent to every machine among them, which each has to enter alike.
	/// </summary>
	public IReadOnlyList<CCountryTag> Arriving { get; init; } = System.Array.Empty<CCountryTag>();

	/// <summary>What shows what the game between machines is waiting for; made when there is first something to say.</summary>
	private Label? _netStatus;

	/// <summary>What was last said of it in the log.</summary>
	private string? _netStatusSaid;

	/// <summary>When it is shown: once there has been something to say for a second.</summary>
	private readonly Interface.Multiplayer.CNetStatusLine _netStatusLine = new();

	/// <summary>
	/// The game written to go between machines: as a save, but without its place in the host's recording, which only
	/// the host's game holds - a client in step writes the same bytes and is sent nothing (docs/multiplayer.md,
	/// section 14; docs/replay.md, section 14).
	/// </summary>
	private byte[] NetGameBytes()
	{
		CReplayLink? place = State.ReplayLink;
		State.ReplayLink = null;
		// Nor the player's notes, which are this machine's own and go to no other (docs/mechanics/wiki.md, section 8).
		Sim.Notes.CPlayerNotes notes = State.Notes;
		State.Notes = new Sim.Notes.CPlayerNotes();
		try
		{
			return System.Text.Encoding.Latin1.GetBytes(Content.Saves.CSaveWriter.Write(State, _localisation.Localise));
		}
		finally
		{
			State.ReplayLink = place;
			State.Notes = notes;
		}
	}

	private readonly bool _netLog = UserArguments().Contains("--netlog");
	private CDate? _netLogged;
	private string _netStands = "";

	/// <summary>Whether <c>--netpart=</c> has done its one disturbance; kept for the whole run, the session being made again as the game is sent.</summary>
	private static bool _netPartDone;

	/// <summary>Whether <c>--say=</c> has typed its lines, and the hour this session's game stood at as it was entered.</summary>
	private static bool _saidDone;
	private long _saidFrom = long.MaxValue;

	/// <summary>
	/// A frame of a game between several machines, the game being this thread's to read: a host sends the game where a
	/// machine waits to join or has parted; else the lines of play are taken, and a client runs the hours that have
	/// come. Answers those hours, or -1 where the game on screen is over, another being loaded in its place.
	/// </summary>
	private int NetFrame(Multiplayer.CNetGame net)
	{
		if (net.Loading)
		{
			return -1;
		}
		// A machine that would join is shown the game as it stands, for the map it chooses its country on: saved here
		// and handed over, the playing going on (docs/multiplayer.md, section 11).
		if (net is Multiplayer.CNetHost { ViewWanted: true } shows)
		{
			shows.SetView(NetGameBytes());
		}
		if (net is Multiplayer.CNetHost { ResendWanted: true } host)
		{
			// Every order given runs first, so that the save holds it.
			_simulation.Pump();
			// A new game sent before its opening events were posted: every machine posts its player's as the game it loads
			// opens, this one's too, and this session posts none.
			host.OpeningOwed = OpeningOwed;
			if (host.SendGame(State, () =>
			{
				// A recorded game marks the place, which the recording of the game loaded from these bytes names as its
				// parent (docs/replay.md, section 14).
				_simulation.MarkSaved();
				host.ReplayParent = State.ReplayLink;
				return NetGameBytes();
			}))
			{
				_openingDone = true;
				return -1;
			}
		}
		// The chat: a faction channel's line goes to the players of that faction's countries as they now stand, and this
		// machine's player is in his own country's channel.
		net.ChannelOf ??= tag => Interface.Chat.CChatChannels.OfFaction(State.Country(tag)?.Faction);
		int hours = net.Frame();
		if (Player is not null)
		{
			net.Chat.SetFactionChannel(Interface.Chat.CChatChannels.OfFaction(Player.Faction));
		}
		_chat?.SetUsers(net.PlayUsers, net.PlayUsersVersion);
		net.LogChat = _netLog;
		// --say=text types a line into the chat once, a few days into the game played, as the box would take it: a
		// slash command among them. For a check by processes, a client started by a switch playing no clicks.
		if (_saidFrom == long.MaxValue && net.PlayUsers.Count > 1)
		{
			_saidFrom = State.TotalHours;
		}
		if (!_saidDone && Argument("--say=") is { } say && _saidFrom != long.MaxValue && State.TotalHours - _saidFrom > 72)
		{
			_saidDone = true;
			foreach (string typed in say.Split('|'))
			{
				(Interface.Chat.EChatTyped kind, string target, string text) = net.Chat.Read(typed, net.PlayUsers.Select(user => user.Name));
				if (kind == Interface.Chat.EChatTyped.Line)
				{
					net.SayInPlay(net.Chat.Current, text);
				}
				else if (kind == Interface.Chat.EChatTyped.Whisper)
				{
					net.Whisper(target, text);
				}
				GD.Print($"Multiplayer: --say, '{typed}' read as {kind} {target} {text}.");
			}
		}
		ShowNetStatus(net.Status);
		// --netpart=1936.2.10 on a client puts its game out of step with the host's from that day, once in the run: a
		// little manpower its player's country never had. The next midnight's hash then differs, and the host sends the
		// game again - which nothing else brings about to be tried (docs/multiplayer.md, section 6).
		if (!net.IsHost && !_netPartDone && Argument("--netpart=") is { } partAt && CDate.TryParse(partAt, out CDate from)
			&& State.Date >= from && Player is not null)
		{
			_netPartDone = true;
			Player.Manpower += CFixedPoint.One;
			GD.Print($"Multiplayer: --netpart, this game put out of step on {State.Date}.");
		}
		// --netlog also says who plays and whether the clock stands, whenever either changes: a machine gone shows so.
		if (_netLog)
		{
			string stands = string.Join(",", State.Played.Select(tag => tag.Value)) + (_simulation.Pace.Paused ? " paused" : " running")
				+ (net.Primary ? ", primary here" : ", not primary here");
			if (stands != _netStands)
			{
				_netStands = stands;
				GD.Print($"Multiplayer: played {stands} ({State.Date}, {State.Hour}:00).");
			}
		}
		// --netlog says each new day in the log, and on a client how many midnights its hash has been the host's.
		if (_netLog && State.Date != _netLogged)
		{
			_netLogged = State.Date;
			GD.Print($"Multiplayer: {State.Date}, {Player?.Tag.Value} played here" +
				(net is Multiplayer.CNetClient client ? $"; {client.HashesAlike} midnights the host's hash." : "."));
		}
		return net.Loading ? -1 : hours;
	}

	/// <summary>The line under the top bar that says who is waited for or that a game is being sent. *Ours.*</summary>
	private void ShowNetStatus(string text)
	{
		text = _netStatusLine.Take(text, Time.GetTicksMsec());
		// A figure that moves is one message: the log has it once, not at every percent.
		if (!Interface.Multiplayer.CNetStatusLine.SameWords(text, _netStatusSaid))
		{
			_netStatusSaid = text;
			GD.Print(text.Length > 0 ? $"Multiplayer: {text} ({State.Date}, {State.Hour}:00)." : $"Multiplayer: playing on ({State.Date}, {State.Hour}:00).");
		}
		if (_netStatus is null)
		{
			if (text.Length == 0 || _hud is null)
			{
				return;
			}
			_netStatus = new Label
			{
				Name = "NetStatus",
				AnchorRight = 1f,
				OffsetTop = 130f,
				OffsetBottom = 160f,
				HorizontalAlignment = HorizontalAlignment.Center,
				MouseFilter = Control.MouseFilterEnum.Ignore,
			};
			_netStatus.AddThemeFontSizeOverride("font_size", 22);
			_netStatus.AddThemeColorOverride("font_outline_color", Colors.Black);
			_netStatus.AddThemeConstantOverride("outline_size", 6);
			_hud.AddChild(_netStatus);
		}
		if (_netStatus.Text != text)
		{
			_netStatus.Text = text;
		}
	}

	/// <summary>
	/// The game written to the player's saves as the host is lost, so that nothing played is lost with it
	/// (docs/multiplayer.md, section 6): `Multiplayer_` and the name the save dialog would offer. Written as this
	/// machine's player's - a save names one player, and the game is over here, so who is first among the played is
	/// put right for it. Answers the file, or null where it could not be written.
	/// </summary>
	public string? SaveAsTheHostIsLost()
	{
		if (Player is null)
		{
			return null;
		}
		CollectHours(finish: true);
		var others = State.Played.Where(tag => tag != Player.Tag).ToList();
		State.Played.Clear();
		State.Played.Add(Player.Tag);
		foreach (CCountryTag other in others)
		{
			State.Played.Add(other);
		}
		string path = System.IO.Path.Combine(_directories.UserFolder, Content.Saves.CSaveFiles.FolderFor(_directories),
			"Multiplayer_" + Content.Saves.CSaveFiles.OfferedName(Player.Name, State.TotalHours) + ".hoi3");
		try
		{
			_simulation.MarkSaved();
			Content.Saves.CSaveFiles.Write(State, _localisation.Localise, path,
				Content.Settings.CEnhancedSettingsFile.CompressSaves(_directories));
			return path;
		}
		catch (System.Exception failed) when (failed is System.IO.IOException or System.UnauthorizedAccessException)
		{
			CDiagnostics.Warn($"Failed to write save file {path}: {failed.Message}");
			return null;
		}
	}

	/// <summary>
	/// What a session of a game between machines leaves the one that plays the game loaded in its place: what was read
	/// to make it, which the next need not read again, and where the map and the clock stood.
	/// </summary>
	public (FrontEnd.CPreparedGame Read, Debug.CSessionCarry Carry) LeaveForLoad()
	{
		// A note being typed in the Wiki is written into the notes the next session takes over (they take a lock of their own).
		_wikiView?.WriteNoteNow();
		(Vector2 centre, float zoom) = _mapView.View;
		var carried = new Debug.CSessionCarry(_console?.Lines.ToList() ?? new List<string>(), _console?.History.ToList() ?? new List<string>(),
			_console?.IsOpen == true, centre, zoom, _mapView.RenderLayers, _simulation.Clock.Paused, _simulation.Clock.Speed, null, _wireframe,
			_enteredAs);
		return (new FrontEnd.CPreparedGame(State, Map, _localisation, _gui!, _aiScripts!, _mapCache, _quadTiles), carried);
	}

	/// <summary>What the session before kept.</summary>
	private void TakeUp(Debug.CSessionCarry carried)
	{
		_mapView.View = (carried.Centre, carried.Zoom);
		_mapView.RenderLayers = carried.RenderLayers;
		_simulation.Pace.Set(carried.Paused, carried.Speed);
		// A session made around a game loaded for it is given its own recording, and takes none over.
		_replayFile = carried.ReplayFile ?? _replayFile;
		_wireframe = carried.Wireframe;
		GetViewport().DebugDraw = _wireframe ? Viewport.DebugDrawEnum.Wireframe : Viewport.DebugDrawEnum.Disabled;
		_console?.Restore(carried.ConsoleLines, carried.ConsoleHistory, carried.ConsoleOpen);
	}

	/// <summary>Everything made again around the same game, once the frame has ended.</summary>
	private void HandOver()
	{
		if (_gui is null || _aiScripts is null || _handedOver)
		{
			return;
		}
		_handedOver = true;
		// Hours running beside the frame finish before the game is handed to the session made around it, and the saves this
		// one was asked for are made from the game as it stands, as the session going makes them (_ExitTree).
		MakeWantedSavesNow();
		_wikiView?.WriteNoteNow();
		State.ForgetListeners();
		CGuiContext gui = _readInterfaceAgain ? CGuiContext.Load(_directories, _localisation) : _gui;
		(Vector2 centre, float zoom) = _mapView.View;
		var carried = new Debug.CSessionCarry(_console?.Lines.ToList() ?? new List<string>(), _console?.History.ToList() ?? new List<string>(),
			_console?.IsOpen == true, centre, zoom, _mapView.RenderLayers, _simulation.Clock.Paused, _simulation.Clock.Speed, _replayFile, _wireframe,
			_enteredAs, _keepSimulation ? _simulation : null);
		if (_keepSimulation)
		{
			_simulation.ForgetListeners();
		}
		Replaced?.Invoke(new FrontEnd.CPreparedGame(State, Map, _localisation, gui, _aiScripts, _mapCache, _quadTiles), carried);
	}

	/// <summary>
	/// The three ways a game ends (<c>docs/mechanics/endgame.md</c>, section 2): the victory conditions, which raise the dialog and pause once; the end date, past which
	/// the same dialog comes once and the game is held paused for good; and a player left with no provinces, who goes straight to the end.
	/// </summary>
	private void CheckTheGamesEnd()
	{
		// A playback comes to no end but its recording's, a watched game's too.
		if (_gui is null || _endGame is not null || State.Replay is { IsReplaying: true } && Net is null
			|| !(_simulation.TakesCommands || State.Observed) || Player is null)
		{
			return;
		}
		bool justFinished = State.GameFinished && !_gameWasFinished;
		_gameWasFinished = State.GameFinished;
		// The end date's test is strictly after, by the hour.
		bool pastTheEnd = State.Date > State.EndDate || (State.Date == State.EndDate && State.Hour > 0);
		if (justFinished || pastTheEnd)
		{
			ShowVictoryDialog();
			_simulation.Pace.Stop();
		}
		// A game watched goes on without the country looked through.
		if (!State.Observed && Player.Tag.Value != "REB" && Sim.Countries.CCountryLists.OwnedCount(State, Player.Tag) < 1)
		{
			ShowEndGame();
		}
	}

	/// <summary>The dialog comes once in a session, whichever way the game came to its end.</summary>
	private void ShowVictoryDialog()
	{
		if (_victoryDialogShown || _gui is null || _hud is null || Player is null)
		{
			return;
		}
		_victoryDialogShown = true;
		System.Func<string, string> localise = _gui.Localisation.Localise;
		CConfirmDialog? dialog = CConfirmDialog.Open(_hud, _gui, Interface.Screens.CEndGameText.DialogName,
			Interface.Screens.CEndGameText.DialogTitle(localise, State, Player), Interface.Screens.CEndGameText.DialogText(localise, State));
		_victoryDialog = dialog;
		if (dialog is not null)
		{
			dialog.Agreed += ShowEndGame;
		}
	}

	/// <summary>The end-of-game screen over everything, with the world stopped behind it until Exit.</summary>
	private void ShowEndGame()
	{
		if (_endGame is not null || _gui is null || _hud is null || Player is null)
		{
			Resigned?.Invoke();
			return;
		}
		_simulation.Pace.Stop();
		// The victory march where the player's faction won, the dies irae otherwise (docs/mechanics/music.md, section 4).
		(int winner, _) = CEndGameText.Result(State);
		Music?.PlayEnd(winner >= 0 && (State.Observed || CEndGameText.Factions[winner] == Player.Faction));
		_mapView.Visible = false;
		foreach (Node child in _hud.GetChildren())
		{
			if (child is CanvasItem item)
			{
				item.Visible = false;
			}
		}
		// The Wiki stays over the screen, its window the session's and not the HUD's: a mod's declared button on the screen
		// opens it on the main page, and its title bar's cross closes it back to the screen (endgame.md, section 3). The map
		// is put away under the screen, so a page has no "Show on map". Behind the screen every rule of what may be known is
		// lifted (wiki.md, section 10) for as long as the screen stands, and put back as it is left.
		if (_wikiView is not null)
		{
			_wikiView.ShowOnMap = null;
			_wikiView.EndGame = true;
		}
		_endGame = new FrontEnd.CEndGameScreen();
		_endGame.Setup(_gui, State, Player, _wikiView is null ? null : () => OpenWiki(Interface.Wiki.CWikiAddress.Main));
		_endGame.Exited += () =>
		{
			if (_wikiView is not null)
			{
				_wikiView.EndGame = false;
			}
			Resigned?.Invoke();
		};
		_hud.AddChild(_endGame);
	}

	/// <summary>
	/// The game's own interface, from the original's interface files: so far the top
	/// bar. Under it a province readout in a plain engine label, which is scaffolding
	/// and goes when the province view comes.
	/// </summary>
	/// <summary>
	/// A picture a page draws, by its path below the install - a mod's own file by its folder, as the mod's Lua names it,
	/// or a file of the game's found through the layers - or by the name of an interface sprite (<c>GFX_...</c>), a unit's
	/// counter. Asked every frame, so what was found is kept.
	/// </summary>
	private System.Func<string, Texture2D?> PictureLookup(CGuiContext gui)
	{
		var pictures = new Dictionary<string, Texture2D?>(System.StringComparer.OrdinalIgnoreCase);
		return path =>
		{
			if (pictures.TryGetValue(path, out Texture2D? picture))
			{
				return picture;
			}
			if (path.StartsWith("GFX_", System.StringComparison.Ordinal))
			{
				picture = gui.Sprites.Find(path) is { } sprite ? gui.Textures.Load(sprite) : null;
			}
			else
			{
				// A game's file through the layers first - a mod's flag or portrait over the base game's, as every screen
				// finds it (a German flag of BlackICE's, not the base game's); else a file by its path below the install, as a
				// mod's Lua names one of its own.
				if (gui.Textures.Exists(path))
				{
					picture = gui.Textures.LoadFromGamePath(path);
				}
				else
				{
					string absolute = Content.CPathCase.Correct(System.IO.Path.Combine(_directories.GameRoot, path.Replace('\\', '/')));
					picture = System.IO.File.Exists(absolute) ? gui.Textures.LoadFromFile(absolute) : null;
				}
			}
			pictures[path] = picture;
			return picture;
		};
	}

	/// <summary>
	/// the Wiki, the encyclopedia of the playthrough, on a button of the top bar and an Alt and a click (wiki.md), wherever the game
	/// is an enhanced one - by its folders, or by the save it was loaded from, whose rules it carries - and its rule to
	/// collect statistics is on, for a country played or a game watched. Drawn with Dear ImGui as the mod window is; it
	/// reads the record only while no hours run. A game with no record has no Wiki and no way to it: no window, no Alt and
	/// a click, no video, and a mod's declared button put away (wiki.md, section 1).
	/// </summary>
	private void MakeWiki(CGuiContext gui, System.Func<string, Texture2D?> pictureOf)
	{
		if (!Interface.Wiki.CWiki.Available(_simulation.State))
		{
			_topBar?.HideWikiButton();
			return;
		}
		var wikiWords = new Interface.Wiki.CWikiWords(_localisation.Localise);
		_topBar?.AddWikiButton(wikiWords.Text("WIKI_TOPBAR", "W"),
			wikiWords.Text("WIKI_TOPBAR_TOOLTIP", "The Wiki: the chronicle of this playthrough.\nAlt+click a unit, a province, a battle, a commander, a flag or a message to open its page."));
		if (_topBar is not null)
		{
			_topBar.WikiPressed += () => _wikiView?.Toggle();
		}
		if (_wikiView is not null)
		{
			// A game watched, looked at through another country: the window stays.
			_wikiView.LookThrough(Player?.Tag.Value ?? "");
			return;
		}
		_wikiView = new CWikiWindow();
		_wikiView.Setup(_localisation.Localise, () => GameBusy, _simulation, Player?.Tag.Value ?? "", pictureOf);
		// Its way in and out, where the mod gives one (frontendlook.md, section 8).
		_wikiView.Motion = gui.WindowMotions.Find("openhoi_wiki");
		// The look of its window and pages, its text's size, its explanations and where its window was left, kept with this
		// engine's other settings and written as each is chosen (wiki.md, section 5). A game whose folders are not an
		// enhanced one's read none of the file: what it holds is kept, the Wiki's keys changed.
		string ownSettings = Content.Settings.CEnhancedSettingsFile.DefaultPath(_directories);
		Content.Settings.CEnhancedSettings Held() => _enhancedGame ? EnhancedSettings : Content.Settings.CEnhancedSettingsFile.Read(ownSettings);
		void Keep(Content.Settings.CEnhancedSettings kept)
		{
			if (_enhancedGame)
			{
				EnhancedSettings = kept;
			}
			Content.Settings.CEnhancedSettingsFile.WriteFile(kept, ownSettings);
		}
		Content.Settings.CEnhancedSettings wikiSettings = Held();
		_wikiView.Look = CWikiPalette.Named(wikiSettings.WikiTheme);
		_wikiView.FontSize = System.Array.IndexOf(Content.Settings.CEnhancedSettings.WikiFontSizes, wikiSettings.WikiFontSize);
		_wikiView.ExplanationsShown = wikiSettings.WikiExplanations;
		_wikiView.Place = wikiSettings.WikiWindow;
		_wikiView.LookChanged += look => Keep(Held() with { WikiTheme = look });
		_wikiView.SettingsChanged += () => Keep(Held() with
		{
			WikiFontSize = Content.Settings.CEnhancedSettings.WikiFontSizes[_wikiView.FontSize],
			WikiExplanations = _wikiView.ExplanationsShown,
			WikiWindow = _wikiView.Place,
		});
		// The map an encirclement's small maps are framed and painted from (wiki.md, section 5).
		_wikiView.SetMap(Map);
		// Its bar's "Save" writes below the player's folder, as F11's pictures are (wiki.md, section 5).
		_wikiView.UserFolder = _directories.UserFolder;
		// A video it makes is never written into the install (video.md, section 8).
		_wikiView.InstallFolder = _directories.GameRoot;
		// And its credit names the engine's files and the mod played (video.md, section 6).
		_wikiView.VideoDirectories = _directories;
		// Each mod laid over the install has a page (wiki.md, section 4, A mod's page).
		_wikiView.SetLaidMods(_directories.Mods);
		// And its page about itself names the engine, its play checksum and the original's letters as the main menu showed
		// them, Godot and the Lua interpreter (wiki.md, section 4, About the Wiki).
		_wikiView.SetEngineFacts(new Interface.Wiki.CWikiEngineFacts(State.EngineVersion, FrontEnd.CFrontEnd.ShownPlayChecksum,
			FrontEnd.CFrontEndContent.KeptChecksum(_directories), Godot.Engine.GetVersionInfo()["string"].AsString(),
			Lua.Native.CLuaInterpreter.Description));
		// The mods' pages and articles, the mod window's settings with them where it is made (wiki.md, section 6).
		// A page's ask to open the Wiki is taken from the screens' Lua state only where one was made - a page drew and made
		// it - never making one for the asking (wiki.md, section 6.3).
		_wikiView.SetMods(() => ModsAddToWiki() ? ModWindows() : null, () => _modWindows, ModWiki,
			name => _modWindowsView?.WindowSetting(name) ?? "", (name, value) => _modWindowsView?.SetWindowSetting(name, value));
		// "Show on map" moves only the camera, which the map may do while hours run (CMapView.GameBusy).
		_wikiView.ShowOnMap = province => _mapView?.CentreOn(province);
		// The maps of scenes drawn through the map's own surface, in a view of their own (wiki.md, section 5a).
		_wikiView.MapSurface = () => _mapView?.Surface3D;
		// And their counters as the map draws its own.
		_wikiView.MapCounters = () => _mapView?.Counters?.WikiCounters;
		// The console's and the chat's keys stay theirs while either is open, the Wiki asked for input first.
		_wikiView.KeysElsewhere = KeysElsewhere();
		// Alt and a click on the map: the battle's marker, the unit's counter, the province (wiki.md, section 1).
		_mapView.WikiClicked = (battle, unit, province) =>
			(battle is not null ? Interface.Wiki.CWikiTargets.Battle(State, battle)
				: unit is not null ? Interface.Wiki.CWikiTargets.Unit(unit.Id)
				: Interface.Wiki.CWikiTargets.Province(province)) is { } page && OpenWiki(page);
		AddChild(_wikiView);
		gui.TypingElsewhere ??= () => _wikiView.IsTyping;
	}

	/// <summary>
	/// Whether the keys are the console's or the chat's, one of them open, though one of the library's windows - the
	/// Wiki's, the mod window - was clicked last: those windows are asked for input before either (docs/mechanics/wiki.md,
	/// section 5). Not a box of the game's that has the keyboard: a click on a library's window never reaches it, so it
	/// keeps the keyboard, and stands aside by <c>TypingElsewhere</c> while the window is typed into.
	/// </summary>
	private System.Func<bool> KeysElsewhere() => () => _console?.IsOpen == true || _chat?.IsOpen == true;

	private void BuildHud(CGuiContext gui)
	{
		var layer = new CanvasLayer { Name = "Hud" };
		AddChild(layer);
		_hud = layer;
		_gui = gui;
		// Before anything is put on it; the layer may be made again, the plane is the session's.
		_plane.Setup(gui.HudLook.Plane);
		if (!_plane.IsInsideTree())
		{
			AddChild(_plane);
		}
		_mapView.Sounds = gui.Sounds;
		_gameWasFinished = State.GameFinished;
		// A playback, and a game watched with nobody played: there is no country whose units alone a click may take.
		bool looksOn = Player is null || !_simulation.TakesCommands;
		_mapView.LooksOn = looksOn;

		Node? deployCarrier = null;
		if (Player is not null)
		{
			// The screens go under the top bar, which is drawn over whatever is open.
			_production = new CProductionView();
			_production.Setup(gui, _simulation, Player);
			layer.AddChild(_production);
			// Its sliders start by the production screen's locks as they stand now, the game being entered, and not as they
			// stand when it is first opened (sliders.md, section 3).
			_technology = new CTechnologyView
			{
				LocksAsEntered = (int[])(Player?.SliderLocks ?? System.Array.Empty<int>()).Clone(),
				Renews = () => EnhancedSettings.AutoRenewResearch,
				RenewsChanged = KeepAutoRenew,
			};
			_technology.Setup(gui, _simulation, Player);
			layer.AddChild(_technology);
			FollowRenewals(gui);
			_diplomacy = new CDiplomacyView();
			_diplomacy.Setup(gui, _simulation, Player);
			CMapView mapView = _mapView;
			_diplomacy.SelectedProvince = () => mapView.SelectedProvince;
			layer.AddChild(_diplomacy);
			_politics = new CPoliticsView();
			_politics.Setup(gui, _simulation, Player);
			layer.AddChild(_politics);
			_espionage = new CEspionageView();
			_espionage.Setup(gui, _simulation, Player);
			_espionage.SelectedProvince = () => mapView.SelectedProvince;
			layer.AddChild(_espionage);
			_theatres = new CTheatreView();
			_theatres.Setup(gui, _simulation, Player);
			_theatres.MapSelection = () => mapView.Units.Units;
			_theatres.HeadquartersChosen += ChooseUnit;
			_theatres.ProvinceChosen += province => mapView.CentreOn(province);
			layer.AddChild(_theatres);
			// An enhanced game's own screens of the mod's, after the six, each a native page that names a screen
			// (nativepages.md, section 8).
			if (_enhancedGame && Player is not null && ModWindows() is { } modPages)
			{
				foreach (Content.Windows.CModPage page in modPages.Pages)
				{
					if (page.IsNative && page.Screen.Length > 0 && ScreenNamed(page.Screen) is null)
					{
						var view = new CModScreenView(page.Screen, page.Window);
						view.Setup(gui, _simulation, Player);
						// Its key, as F1 to F6 are the six's: the engine's name for a key, never one the six or the
						// game's own keys hold (nativepages.md, section 8).
						if (page.Shortcut.Length > 0)
						{
							Key key = OS.FindKeycodeFromString(page.Shortcut);
							if (key is >= Key.F9 and <= Key.F10 || key is >= Key.F13 and <= Key.F24)
							{
								view.OpenKey = key;
								view.KeyAllowed = () => _topBar?.IsVisibleInTree() == true;
								view.KeyPressed += () =>
								{
									if (!GameBusy)
									{
										Toggle(view);
									}
								};
							}
							else
							{
								GD.PushWarning($"interface: the page {page.Name} names the key '{page.Shortcut}', which is none a screen may take (F9, F10, F13 to F24)");
							}
						}
						layer.AddChild(view);
						_modScreens.Add(view);
					}
				}
			}
			_statistics = new CLedgerView();
			_statistics.Setup(gui, _simulation, Player);
			_statistics.UnitChosen += ChooseUnit;
			_statistics.Opening += CloseCountryViews;
			layer.AddChild(_statistics);
			// The six screens' pictures are the country's the game was entered with, a tag giving none (console.md, section 3).
			foreach (CCountryView view in AllScreens.OfType<CCountryView>())
			{
				view.SkinCountry = _enteredAs;
			}
			_warfare = new CWarfareView();
			_warfare.Setup(gui, _simulation);
			layer.AddChild(_warfare);

			// The deploy menu and the alert that opens it. A unit chosen there is placed
			// by a click on the map, which is shown where it may go.
			_deployMenu = new CDeployMenu();
			_deployMenu.Setup(gui, _simulation, Player);
			deployCarrier = _plane.Carry(_deployMenu);
			layer.AddChild(deployCarrier);
			// A unit's places painted as a building's are, in the deploy menu's own mode 14 (buildinglines.md, section 6).
			_deployMenu.PlacingChanged += units =>
			{
				HashSet<int>? places = units is null ? null : CDeployment.Places(State, Player, units);
				_mapView.ShowPlaces(places);
				_mapView.ShowDeployment(places is null ? null : province => Interface.Map.CDeploymentColours.OfPlaces(places, province));
				// The deploy cursors ask the same of a province (cursors.md, section 3).
				_mapView.MayPlace = places is null ? null : province => places.Contains(province.Id);
			};
			_deployMenu.Toggled += () => ShowProvince(_shownProvince);
			_mapView.PlaceUnit = province => _deployMenu.PlaceIn(province);
			// A building waiting is placed by a click where the map shows green (buildinglines.md, section 6).
			_deployMenu.BuildingPlacingChanged += deployment =>
			{
				_mapView.ShowDeployment(deployment is null ? null
					: province => Interface.Map.CDeploymentColours.Of(State, Player, deployment.Building, province));
				_mapView.MayPlace = deployment is null ? null
					: province => Sim.Construction.CBuildingLines.CanDeployIn(State, Player, deployment.Building, province);
			};
			_mapView.PlaceBuilding = province => _deployMenu.PlaceBuilding(province);
		}

		// What follows is built in a replay of a game nobody played too, which looks on through each subject's own
		// country: a province through its controller's eyes, a unit through its owner's, and nothing pressed does anything
		// (docs/replay.md, section 6). A replay of a played game looks on through the player's screens; its unit panel and
		// battle window are given no player, so that they offer nothing to press.
		CCountry? actor = looksOn ? null : Player;

		// The province view, up while provinces are selected and about the last chosen; a click that places
		// something selects nothing for it (provinceview.md, section 1).
		_provinceView = new CProvinceView();
		_provinceView.Setup(gui, _simulation, Player);
		layer.AddChild(_plane.Carry(_provinceView));
		_mapView.ProvinceSelected += ShowProvinceView;
		_provinceView.CloseRequested += () => _mapView.ClearSelection();
		_provinceView.FlagPressed += FlagPressed;

		if (Player is not null)
		{
			_alerts = new CAlerts { Multiplayer = Net is not null };
			_alerts.Setup(gui, Player, _simulation);
			layer.AddChild(_plane.Carry(_alerts));
			_alerts.Pressed += AlertPressed;
		}

		// The panel of the unit selected on the map. Its rows may choose another unit -
		// one above it, one under it - and the map then goes to where that one is, as
		// the original's does.
		_unitPanel = new CUnitPanel();
		_unitPanel.Setup(gui, _simulation, actor);
		layer.AddChild(_plane.Carry(_unitPanel));
		if (deployCarrier is not null)
		{
			// Over the unit panel beside it, whose order of battle key runs on past the panel's left.
			layer.MoveChild(deployCarrier, -1);
		}
		_unitPanel.UnitChosen += ChooseUnit;
		_unitPanel.ProvinceWanted += province => _mapView.CentreOn(province);
		_unitPanel.Ordered += () => _ordered = true;
		_unitPanel.SelectionChanging += change => _mapView.ChangeUnits(change);
		// The theatre editor: the button opens and closes it on the map, and what it paints goes to the theatre as a command
		// (attaching.md, section 7).
		_unitPanel.TheatreEditing = () => _mapView.TheatreEditing;
		_unitPanel.TheatreEditingWanted += headquarters => _mapView.SetTheatreEditing(headquarters);
		_mapView.TheatreEdited += (theatre, provinces) => _simulation.Post(new Sim.Commands.CUpdateTheatreCommand(theatre, provinces));
		// Leaving one of the game's own modes sets the mode back by its button's setter, which clicks (minimap.md, section 4).
		_mapView.OwnModeLeft += () => Sounds?.PlayUnlessPlaying("click");
		if (_deployMenu is not null)
		{
			_deployMenu.Toggled += ShowSelectedUnit;
		}

		// The windows a unit's panel and a right click bring up, put over the order of battle browser below.
		var overBrowser = new List<Node>();
		if (Player is not null)
		{
			// The window of orders a right click with a fleet or an air unit brings up.
			_orders = new COrdersWindow();
			_orders.Setup(gui, _simulation, Player);
			_orders.Selection = () => _mapView.Units.Units;
			layer.AddChild(_orders);
			_orders.Ordered += () => _ordered = true;
			_orders.Toggled += () => ShowProvince(_shownProvince);
			_orders.AreaShown += colours => _mapView.ShowAirArea(colours);

			// The window two selected units reorganise their brigades in (reorganise.md).
			var reorganise = new CReorgWindow();
			reorganise.Setup(gui, _simulation, Player);
			reorganise.Selection = () => _mapView.Units.Units;
			layer.AddChild(reorganise);
			_unitPanel.ReorganiseWanted += reorganise.Open;

			// An enhanced game's window that deals three units or more out again as units of one template (restructure.md).
			var restructure = new CRestructureWindow();
			restructure.Setup(gui, _simulation, Player);
			restructure.Selection = () => _mapView.Units.Units;
			restructure.SelectionChanging += change => _mapView.ChangeUnits(change);
			restructure.DestinationMarked += (unit, province) => _mapView.ShowOrderMark(unit, province, legal: true);
			layer.AddChild(restructure);
			_unitPanel.RestructureWanted += restructure.Open;
			overBrowser.AddRange(new Node[] { _orders, reorganise, restructure });
		}

		// The window of a battle, which a click on the battle's marker or on its row
		// in a unit's panel brings up. It stands where the unit panel does, and a
		// battle is selected in a unit's place: so the unit is let go.
		_combat = new CCombatWindow();
		_combat.Setup(gui, _simulation, actor);
		layer.AddChild(_plane.Carry(_combat));
		_combat.Toggled += () => ShowProvince(_shownProvince);
		// A battle is selected as a unit is, and its window is up only while it is: a province selected in its place,
		// or everything let go - which a country screen's opening and closing, the in-game menu, Escape, a click on the
		// sea and the province view's close button all do - takes it down, as the original's OnDeselected does
		// (combatview.md, section 1). A unit selected in its place is heard below, with the unit.
		_mapView.SelectionCleared += () => _combat?.Close();
		_mapView.ProvinceSelected += province =>
		{
			if (province > 0)
			{
				_combat?.Close();
			}
		};
		_combat.RetreatPressed += Retreat;
		_unitPanel.CombatChosen += ShowCombat;
		if (Player is not null)
		{
			var cards = new CBrigadeCards();
			cards.Setup(gui, _simulation, Player);
			_unitPanel.BrigadeChosen += cards.Open;
			_unitPanel.UnitCardWanted += cards.OpenUnit;
			_unitPanel.Cards = cards;

			// The order of battle browser, with the unit panel moved aside for it (docs/mechanics/oobbrowser.md).
			var browser = new COobBrowser { Selection = () => _mapView.Units.Units };
			browser.Setup(gui, _simulation, Player);
			layer.AddChild(_plane.Carry(browser));
			browser.UnitChosen += unit => ChooseUnit(unit);
			browser.CountryViewsClosing += CloseCountryViews;
			browser.WidthChanged += _ => LayOutLeftColumn();
			_unitPanel.BrowserWanted += browser.Toggle;
			_unitPanel.BrigadeDragStarted += browser.BeginDragSubUnit;
			// And from the panel's child rows and leader button, and the outliner's unit rows below (oobbrowser.md, section 6).
			_unitPanel.UnitDragStarted += browser.BeginDragUnit;
			_unitPanel.LeaderDragStarted += browser.BeginDragLeader;
			_browser = browser;
			// The leader window over the browser: with its two lists side by side the second stands where the window
			// does, and the original's window, made anew at each press, is in front of it (leaders.md, section 12).
			layer.AddChild(_unitPanel.Over);
			// And so are the windows of orders, reorganising and restructuring, each made anew as it opens: the browser hid
			// the orders' checkboxes, which stand where its one list ends (fleetsandair.md, section 4).
			foreach (Node window in overBrowser)
			{
				layer.MoveChild(window, -1);
			}
			_cards = cards;
			layer.AddChild(_plane.Carry(cards));
		}
		else
		{
			layer.AddChild(_unitPanel.Over);
		}
		_mapView.CombatSelected += ShowCombat;

		// With nobody played the bar has no country, and its buttons no screens to open.
		_topBar = new CTopBar();
		_topBar.Setup(gui, _simulation, Player);
		_topBar.SkinCountry = _enteredAs;
		layer.AddChild(_plane.Carry(_topBar));
		// The alert icons stand from 63 down, inside the top bar's window, which is 100 high: over the bar, or their upper
		// halves would not take a click. Only the icons take one; the rest of the row lets the mouse through.
		if (_alerts is not null)
		{
			// The alerts stand before the bar, so the bar's own place is the one just after it once the alerts are taken out.
			layer.MoveChild(Gui.CHudPlane.Standing(_alerts), Gui.CHudPlane.Standing(_topBar).GetIndex());
		}
		_topBar.ProductionPressed += () => Toggle(_production);
		_topBar.TechnologyPressed += () => Toggle(_technology);
		_topBar.DiplomacyPressed += () => Toggle(_diplomacy);
		_topBar.PoliticsPressed += () => Toggle(_politics);
		_topBar.IntelligencePressed += () => Toggle(_espionage);
		_topBar.TheatresPressed += () => Toggle(_theatres);
		// A screen's own close button is the same toggle in the original, the selection cleared with it (countryviews.md, section 1).
		foreach (CCountryView? view in AllScreens)
		{
			if (view is not null)
			{
				view.CloseRequested += () => Toggle(view);
			}
		}
		_topBar.OpenScreen = () => _production?.IsOpen == true ? "topbarbutton_prod"
			: _technology?.IsOpen == true ? "topbarbutton_tech"
			: _diplomacy?.IsOpen == true ? "topbarbutton_diplo"
			: _politics?.IsOpen == true ? "topbarbutton_politics"
			: _espionage?.IsOpen == true ? "topbarbutton_intelligence"
			: _theatres?.IsOpen == true ? "topbarbutton_theatre"
			: null;
		_topBar.StatisticsPressed += () => _statistics?.Toggle();
		_topBar.StrategicWarfarePressed += () => _warfare?.Toggle();

		// The outliner down the right, with the top bar's button for it (docs/mechanics/outliner.md).
		if (Player is not null)
		{
			_outliner = new COutliner();
			_outliner.Setup(gui, _simulation, Player, Settings.Outliner);
			layer.AddChild(_outliner);
			// Under the top bar, whose button for it stands over the outliner's top strip and has to keep its clicks.
			layer.MoveChild(Gui.CHudPlane.Standing(_outliner), Gui.CHudPlane.Standing(_topBar).GetIndex());
			COutliner outliner = _outliner;
			CTopBar topBar = _topBar;
			_topBar.OutlinerPressed += outliner.Toggle;
			outliner.Toggled += () => topBar.ShowOutliner(outliner.IsOpen, !outliner.IsCovered);
			// Its switches and whether it is open, kept in the player's settings as they change and written with them as
			// the game is left (docs/mechanics/outliner.md, section 3).
			outliner.SettingsChanged += list => Settings = Settings with { Outliner = list };
			topBar.ShowOutliner(outliner.IsOpen, !outliner.IsCovered);
			outliner.UnitChosen += ChooseUnit;
			if (_browser is { } dropTarget)
			{
				outliner.UnitDragStarted += dropTarget.BeginDragUnit;
				// And a deploy menu line, handed over once the pointer is in the browser (mapunits.md, section 6).
				if (_deployMenu is { } deploy)
				{
					deploy.BrowserOpen = () => dropTarget.IsOpen;
					deploy.OverBrowser = dropTarget.Holds;
					deploy.DraggedIntoBrowser += dropTarget.BeginDragDeployment;
					dropTarget.DeploymentPosted += deploy.Sent;
				}
			}
			outliner.CombatChosen += combat =>
			{
				ShowCombat(combat);
				_mapView.CentreOn(combat.Province);
			};
			outliner.ProvinceChosen += province => _mapView.CentreOn(province);
		}

		CDiploOffers? offers = null;
		if (Player is not null)
		{
			// The offers other countries make the player, as icons hanging from the top bar - over it,
			// since the icons reach up into its window.
			offers = new CDiploOffers();
			offers.Setup(gui, _simulation, Player.Tag);
			layer.AddChild(_plane.Carry(offers));

			// An event's window comes up over everything, an open country screen with it, and a screen opened afterwards
			// goes over it: the original draws its windows in the order each was last raised (docs/mechanics/countryviews.md,
			// section 4). So the windows have three places - under the screens here, under the top bar, and over it, the
			// last placed once the mod's pages are (below).
			_events = new CEventWindows();
			_events.Setup(gui, _simulation, Player);
			_events.Shows = () => Net is not { Primary: false };
			layer.AddChild(_events);
			layer.MoveChild(_events, _production!.GetIndex());
			layer.AddChild(_events.OverScreens);
			layer.MoveChild(_events.OverScreens, Gui.CHudPlane.Standing(_alerts ?? (Node?)_outliner ?? _topBar).GetIndex());
			layer.AddChild(_events.OverBar);
			layer.MoveChild(_events.OverBar, Gui.CHudPlane.Standing(offers).GetIndex());
			CEventWindows events = _events;
			if (_statistics is not null)
			{
				// The Statistics is made anew as it opens, and so over every window that stood.
				_statistics.Opening += events.ScreenOpened;
			}
			if (_warfare is { } warfare)
			{
				// A card over the whole screen is opened over an event's window as the Statistics is; drawn by the original's files it stays under it.
				warfare.Opening += () =>
				{
					if (warfare.OverAll)
					{
						events.ScreenOpened();
					}
				};
			}

			System.Func<string, Texture2D?> pictureOf = PictureLookup(gui);

			// The windows a mod defines for an enhanced game: a menu of pages on Insert, drawn with Dear ImGui over
			// everything (docs/mechanics/modwindows.md). Their Lua runs in the screens' own Lua state, made when first
			// asked. The session's own child and not the HUD's: a page is drawn every frame, the frames the HUD is not
			// processed in among them, and reads the game only when it may (GameBusy).
			// A game watched and looked at through another country keeps the window, its pages about the new one.
			_modWindowsView?.LookThrough(Player.Tag);
			if (_enhancedGame && _modWindowsView is null)
			{
				_modWindowsView = new CModWindows();
				// What a page inspects the interface through: the session's elements and the fonts their files declare,
				// held while the mouse is over a window of the drawing library, which keeps its own clicks.
				_interfaceInspector = new Gui.CInterfaceInspector(this, gui.Fonts)
				{
					MouseElsewhere = () => ImGuiNET.ImGui.GetIO().WantCaptureMouse,
				};
				_modWindowsView.Inspector = _interfaceInspector;
				if (_modWindows is CLuaWindows built)
				{
					built.Inspector = _interfaceInspector;
				}
				_modWindowsView.Setup(_localisation.Localise, ModWindows, () => GameBusy, _simulation, Player.Tag);
				// The console's and the chat's arrows stay theirs, as the Wiki's window leaves them (MakeWiki).
				_modWindowsView.KeysElsewhere = KeysElsewhere();
				AddChild(_modWindowsView);
				// The key that shows it and its look are the player's, kept with this engine's other settings; a page
				// that offers them changes them, and they are written as they change.
				_modWindowsView.Apply(EnhancedSettings.WindowKey, EnhancedSettings.WindowTheme);
				_modWindowsView.SettingsChanged += (windowKey, windowTheme) =>
				{
					EnhancedSettings = EnhancedSettings with { WindowKey = windowKey, WindowTheme = windowTheme };
					Content.Settings.CEnhancedSettingsFile.WriteFile(EnhancedSettings,
						Content.Settings.CEnhancedSettingsFile.DefaultPath(_directories));
				};
				// A box of theirs typed into takes the keyboard from the game's own edit box (modwindows.md, section 7) - and
				// the Wiki's address box the same.
				gui.TypingElsewhere = () => _modWindowsView.IsTyping || _wikiView?.IsTyping == true;
				_modWindowsView.Texture = pictureOf;
			}
			MakeWiki(gui, pictureOf);

			// Messages: the log on the bottom bar, and the popups beside the events.
			CMessageLogView messageLog = MakeBar(gui.Localisation.Localise);
			messageLog.Setup(gui);
			// The log's category filters are the player's `categories`, and go back there as a box changes one, written
			// with the rest as the game is left (docs/mechanics/messages.md, section 5.1; docs/compatibility.md, entry 55).
			messageLog.Filter = new Interface.Messages.CMessageLogFilter(Settings.Categories);
			Settings = Settings with { Categories = messageLog.Filter.Values };
			messageLog.CategoriesChanged += list => Settings = Settings with { Categories = list };
			// An Alt and a click on a row: its message's battle, unit, province or country in the Wiki (wiki.md, section 1).
			if (_wikiView is not null)
			{
				messageLog.WikiPage = message => Interface.Wiki.CWikiTargets.Message(State, message);
			}
			int under = AddBar(layer, gui, messageLog);
			// The picture behind a country screen, over the map, the bar and the minimap (countryviews.md, section 6).
			_menuBackground = new CMenuBackground();
			_menuBackground.Setup(gui);
			layer.AddChild(_menuBackground);
			layer.MoveChild(_menuBackground, under);
			// Or, where the mod's map look asks, what lies under the screens blurred: over the log, the minimap and the
			// picture, under the screens (countryviews.md, section 6).
			if (gui.MapLooks.Any(look => look.ScreensBlur > 0f))
			{
				CScreensBackdrop backdrop = new CScreensBackdrop();
				_backdrop = backdrop;
				backdrop.Setup(gui.MapLook.ScreensBlur, gui.MapLook.ScreensDark);
				void TakeBackdropLook()
				{
					backdrop.TakeLook(gui.MapLook.ScreensBlur, gui.MapLook.ScreensDark);
					UpdateMenuBackground();
				}
				gui.MapLookChanged += TakeBackdropLook;
				backdrop.TreeExiting += () => gui.MapLookChanged -= TakeBackdropLook;
				if (gui.UiLanguage is { } look)
				{
					backdrop.TakeInto(look.VeilColour);
					void TakeBackdropVeil() => backdrop.TakeInto(look.VeilColour);
					look.LookChanged += TakeBackdropVeil;
					backdrop.TreeExiting += () => look.LookChanged -= TakeBackdropVeil;
				}
				layer.AddChild(backdrop);
				layer.MoveChild(backdrop, under + 1);
			}
			// An enhanced game's native pages of the mod's: windows of the interface files its Lua fills (nativepages.md).
			if (_enhancedGame && Player is not null)
			{
				_nativePages = new CNativePages();
				_nativePages.Setup(gui, _simulation, ModWindows, () => GameBusy, HostScreenOpen, HostScreenCovered, Player.Tag, DockIn,
					screen => _modScreens.FirstOrDefault(view => view.ScreenName == screen)?.PageWindow);
				gui.ToggleScreen = name =>
				{
					if (ScreenNamed(name) is not { } view)
					{
						return false;
					}
					Toggle(view);
					return true;
				};
				gui.ScreenOpen = name => name.Equals("any", System.StringComparison.OrdinalIgnoreCase) ? AnyScreenOpen()
					: name.Equals("statistics", System.StringComparison.OrdinalIgnoreCase) ? _statistics?.IsOpen == true
					: ScreenNamed(name) is { IsOpen: true };
				// A declared key opens a country screen or a page's window by its name (nativepages.md, section 7).
				gui.OpenScreen = OpenScreenNamed;
				gui.TogglePage = name => _nativePages?.Toggle(name) == true;
				gui.PageOpen = name => _nativePages?.IsOpen(name) == true;
				// A page's own window stands as a screen: it shuts the country screens and the Statistics, an event's
				// window goes under it (countryviews.md, section 4), and what lies behind is blurred as behind a screen.
				_nativePages.WindowRaised += () =>
				{
					CloseCountryViews();
					_statistics?.Shut();
					_events?.ScreenOpened();
				};
				layer.AddChild(_nativePages);
				// Over the country screens they belong to, and under the offers' icons and the dialog an offer opens,
				// which a page's opener on the production screen had covered - and under an event's window that came up
				// over the screen, whose place is just under the offers'.
				if (offers is not null)
				{
					layer.MoveChild(_nativePages, (_events?.OverBar ?? Gui.CHudPlane.Standing(offers)).GetIndex());
				}
			}
			// Ours (uilanguage.md, section 16): the Statistics and the strategic warfare declared by a mod as a card over the
			// whole screen, its veil holding the pointer, stand over the top bar as a page's own window does. Drawn by the original's files they stay under it.
			if (offers is not null)
			{
				Node bar = Gui.CHudPlane.Standing(offers);
				System.Action cards = StandCards(layer, bar);
				// An event up as the theme is changed has the bar over it, and the cards go by the bar's own place.
				void stand()
				{
					if (_offerStage is { } stage)
					{
						stage.AtRest(cards);
					}
					else
					{
						cards();
					}
				}
				if (gui.UiLanguage is { } themes)
				{
					// Another theme may have one of them a card and not the other.
					themes.LookChanged += stand;
					bar.TreeExiting += () => themes.LookChanged -= stand;
				}
				// A page's window whose veil covers the screen lies over the offers' icons too, which could be pressed through it,
				// and an event's window that comes up meanwhile over that.
				if (_nativePages is not null)
				{
					var veiled = new Control { Name = "VeiledPages", MouseFilter = Control.MouseFilterEnum.Ignore };
					veiled.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
					layer.AddChild(veiled);
					PutOver(layer, veiled, Gui.CHudPlane.Standing(offers));
					_nativePages.Veiled = veiled;
					if (_events is not null)
					{
						PutOver(layer, _events.OverBar, veiled);
					}
				}
				else if (_events is not null && gui.UiLanguage is not null)
				{
					PutOver(layer, _events.OverBar, bar);
				}
				// Last, so just over the offers' icons and under all that was put there: an event's window comes up over the Statistics
				// as over any screen.
				cards();
			}
			// A playback's bar: that it is one, the country looked through, and the choice of another (docs/replay.md,
			// section 16).
			if (State.Replay is { IsReplaying: true } && Net is null)
			{
				var replayBar = new CReplayBar();
				replayBar.Setup(gui, _simulation, Player);
				replayBar.Chosen += LookThroughAnother;
				// Its previous and next save (section 18): what may be asked, and the asking, are the playback's owner's.
				replayBar.Seek = () => SeekState?.Invoke();
				replayBar.SeekRequested += direction => SeekSave?.Invoke(direction);
				replayBar.SeekToRequested += place => SeekTo?.Invoke(place);
				layer.AddChild(replayBar);
			}
			AddBarWindows(layer, gui, messageLog);

			// Battle plans: the window, what is drawn on the map and the bar's two buttons (docs/mechanics/battleplans.md).
			var planTypes = Content.BattlePlans.CPlanObjectTypes.Load(_directories);
			_mapView.PlanSigns?.Setup(Map, gui.Fonts, planTypes);
			var plans = new CBattlePlanWindow();
			plans.Setup(gui, _simulation.State, Player, _directories,
				Content.BattlePlans.CBattlePlanCarry.SavedFolder(_directories), _mapView,
				Content.BattlePlans.CBattlePlanSettings.Load(_directories), planTypes);
			layer.AddChild(plans);
			if (offers is not null && (COfferAskDialog.IsPopup(gui) || gui.UiLanguage is not null) && _topBar is not null)
			{
				StandOffers(layer, gui, offers);
			}
			foreach (Sim.Plans.CBattlePlan loaded in _simulation.State.LoadedBattlePlans)
			{
				plans.Book.Add(loaded);
			}
			_simulation.State.LoadedBattlePlans.Clear();
			_simulation.State.BattlePlansToSave = () => plans.Book.All(_simulation.State);
			// Between machines a plan deleted is deleted everywhere, and the changed ones are sent (PlanTraffic).
			_battlePlans = plans;
			plans.PlanDeleted += (country, index) => Net?.SendPlan(CBattlePlanWire.Delete(country, index));
			messageLog.PlansTogglePressed += () => plans.ShowOnMap = !plans.ShowOnMap;
			messageLog.PlansOpenPressed += plans.Toggle;
			plans.ButtonsShown += messageLog.ShowPlans;
			// The Strategic Effects window, which the bar's button by the minimap opens (docs/mechanics/strategiceffects.md).
			_strategicEffects = new CStrategicEffectsView();
			_strategicEffects.Setup(gui, _simulation, Player);
			layer.AddChild(_strategicEffects);
			layer.MoveChild(_strategicEffects, _production.GetIndex());
			messageLog.ModifiersPressed += _strategicEffects.Toggle;
			// The victory conditions' window, behind the bar's goals button and the alert; each shuts the other (endgame.md, section 5).
			_victoryConditions = new CVictoryConditionsView();
			_victoryConditions.Setup(gui, _simulation, Player);
			layer.AddChild(_victoryConditions);
			layer.MoveChild(_victoryConditions, _production.GetIndex());
			messageLog.GoalsPressed += _victoryConditions.Toggle;
			_victoryConditions.Opened += () => _strategicEffects.SetOpen(false);
			messageLog.ModifiersPressed += () =>
			{
				if (_strategicEffects.IsOpen)
				{
					_victoryConditions.Shut();
				}
			};
			var popups = new CMessagePopups();
			popups.Setup(gui, _simulation);
			popups.KeepOnScreen = () => State.Rules.Has(Sim.Rules.EFix.PopupsOnScreen);
			// Where the player chose in an enhanced game's options; a faithful game's settings are the defaults.
			popups.Place = () => EnhancedSettings.MessagePopup;
			layer.AddChild(popups);
			// Under every window of the interface, the bottom bar and the picture behind a country screen with them: the
			// original sends a popup's window behind all the others as it is made (docs/mechanics/messages.md, section 4).
			layer.MoveChild(popups, 0);
			CCountryTag player = Player.Tag;
			// A message is made from the game where the game raises it - on the hours' thread while they run beside the
			// frame - and shown on this one once they are collected. One whose type pauses stops the top speed's run of hours
			// after its hour, so the clock stops there (docs/mechanics/tick.md, section 2).
			void Tell(CMessage message)
			{
				// The console's debug nopopup: nothing at all, the log too.
				if (_simulation.State.NoPopups)
				{
					return;
				}
				_simulation.OnMain(() => Show(message), mayStopTheClock: message.Type.PausePopup && _simulation.TakesCommands);
			}
			_mapView.MapTextSpeed = () => _simulation.Pace.Speed;
			_mapView.GamePaused = () => _simulation.Pace.Paused;
			void Show(CMessage message)
			{
				if (message.Type.Log)
				{
					messageLog.Add(message);
				}
				// A game looked on at - a playback - pops no message up and is not paused by one: they are for whoever has to
				// act, and the log keeps them (docs/replay.md, section 12).
				bool looksOn = !_simulation.TakesCommands;
				if (message.Type.PopsUp && !looksOn)
				{
					popups.Open(message);
				}
				// Written on the map where its type says so: over its province, or with none over the first country's
				// acting capital, else the second's (messages.md, section 6).
				if (message.Type.OnMap)
				{
					int province = message.Province > 0 ? message.Province
						: _simulation.State.Country(message.FirstCountry)?.ActingCapital is > 0 and var first ? first
						: _simulation.State.Country(message.SecondCountry)?.ActingCapital ?? 0;
					_mapView.ShowMessageText(province, CMessageText.Text(gui.Localisation.Localise, message, "_MAP"));
				}
				// The original stops the clock of a game of one player, and of no other.
				if (message.Type.PausePopup && !looksOn)
				{
					_simulation.Pace.PauseByItself();
				}
			}
			_simulation.State.EventAnswered += (answered, scope, option) => Tell(CMessages.EventAnswered(
				gui.Localisation.Localise, gui.MessageTypes, _simulation.State, player, answered, scope, option));
			_simulation.State.DecisionTaken += (taken, scope) => Tell(CMessages.DecisionTaken(
				gui.Localisation.Localise, gui.MessageTypes, _simulation.State, player, taken, scope));
			popups.Goto = GoToMessage;
			messageLog.RowPressed += message => GoToMessage(message);
			messageLog.RowRightPressed += message => popups.OpenSettings(message.Type);
			_simulation.State.CombatBegan += combat =>
			{
				if (CMessages.CombatBegan(gui.Localisation.Localise, gui.MessageTypes, _simulation.State, player, combat) is { } message)
				{
					Tell(message);
				}
			};
			// A battle decided and a bombing ended (messages.md, sections 9.1 and 9.2).
			_simulation.State.CombatConcluded += (combat, attackerLost) =>
			{
				if (CBattleOverMessages.BattleOver(gui.Localisation.Localise, gui.MessageTypes, _simulation.State, player, combat, attackerLost) is { } message)
				{
					Tell(message);
				}
			};
			_simulation.State.BombingEnded += bombing =>
			{
				if (CBattleOverMessages.BombingEnded(gui.Localisation.Localise, gui.MessageTypes, _simulation.State, player, bombing) is { } message)
				{
					Tell(message);
				}
			};
			_simulation.State.UnitArrived += unit =>
			{
				if (CMessages.UnitArrived(gui.Localisation.Localise, gui.MessageTypes, _simulation.State, player, unit) is { } message)
				{
					Tell(message);
				}
			};
			// A raid on a convoy: ships lost, ships sunk, a convoy too strong (navalmissions.md, section 8.2).
			_simulation.State.ConvoyRaidMessaged += raid =>
			{
				if (CMessages.ConvoyRaid(gui.Localisation.Localise, gui.MessageTypes, _simulation.State, player, raid) is { } message)
				{
					Tell(message);
				}
			};
			// A patrol's new shadow (navalmissions.md, section 3.1).
			_simulation.State.PatrolTracked += track =>
			{
				if (CMessages.PatrolTrack(gui.Localisation.Localise, gui.MessageTypes, _simulation.State, player, track) is { } message)
				{
					Tell(message);
				}
			};
			_simulation.State.PactMessaged += pact =>
			{
				if (CMessages.Pact(gui.Localisation.Localise, gui.MessageTypes, _simulation.State, player, pact) is { } message)
				{
					Tell(message);
					// An answer to an offer and a revolt sound for the side told the first key (sound.md, section 7).
					string sound = CMessages.PactSound(pact, player);
					_simulation.OnMain(() => Sounds?.PlayUnlessPlaying(sound));
				}
			};
			// The simulation's other sounds, each for one country's player (sound.md, section 7).
			_simulation.State.SoundCued += (sound, heardBy) =>
			{
				if (heardBy == player)
				{
					_simulation.OnMain(() => Sounds?.PlayUnlessPlaying(sound));
				}
			};
		}
		// A game watched with nobody played has its encyclopedia too, and the minimap with the map modes' buttons, but no log.
		if (Player is null)
		{
			MakeWiki(gui, PictureLookup(gui));
			CMessageLogView bar = MakeBar(gui.Localisation.Localise);
			bar.MapOnly = true;
			bar.Setup(gui);
			AddBar(layer, gui, bar);
			AddBarWindows(layer, gui, bar);
			// The modes about one country are of the one whose province or unit was selected last, and at first of the one with
			// the most industry (docs/replay.md, section 6).
			_mapView.Watched = State.Countries.MaxBy(country => country.TotalIc)?.Tag;
			_mapView.ProvinceSelected += id =>
			{
				if (id > 0 && (State.Province(id).Controller ?? State.Province(id).Owner) is { } holder)
				{
					_mapView.Watched = holder;
				}
			};
			_mapView.UnitSelected += _ =>
			{
				if (_mapView.Units.First is { } chosen)
				{
					_mapView.Watched = chosen.Owner;
				}
			};
		}
		_mapView.UnitSelected += unit =>
		{
			_orders?.Close();                                   // it was for the unit selected before
			if (unit != 0)
			{
				_combat?.Close();                               // a unit is selected in the battle's place
			}
			ShowSelectedUnit();
			ShowProvince(_shownProvince);
		};
		_mapView.UnitsOrdered += OrderUnits;
		_mapView.ProvinceAsked += AskDiplomacy;
		_mapView.GroupStored += StoreGroup;
		_mapView.BoxReleased += () =>
		{
			if (_deployMenu is { IsOpen: true })
			{
				_deployMenu.Close();                             // a box shuts the side menus and leaves them shut
			}
		};

		MakeDeveloperTools(layer, gui);
		// The chat in play, made only in a game between machines, as the original's is (docs/mechanics/chat.md). It reads
		// nothing of the game: the frame hands it who plays what and the player's channel (NetFrame).
		if (gui is not null && Net is { } chatting)
		{
			_chat = new CChatView { CountryOf = tag => State.Country(tag), OwnName = chatting.PlayerName };
			_chat.Setup(gui, chatting.Chat);
			_chat.Said += chatting.SayInPlay;
			_chat.Whispered += chatting.Whisper;
			layer.AddChild(_chat);
		}

		// The in-game menu, over the other windows: the top bar's menu button and Escape with nothing selected open it,
		// and opening it lets the selection go and shuts the side menus and a country view (docs/mechanics/ingamemenu.md).
		// Its Game Options window holds the player's settings (docs/mechanics/gameoptions.md).
		var options = new CGameOptionsWindow();
		options.Setup(gui, () => Settings, settings => Settings = settings, DisplayModes());
		options.SettingsPath = Content.Settings.CUserSettingsReader.DefaultPath(_directories);
		// The window's mode is kept in this engine's own file in any game; the copy held here follows it, so that a
		// later write of that file - a mod's window key, a palette - does not put the old mode back.
		options.OwnSettingsPath = Content.Settings.CEnhancedSettingsFile.DefaultPath(_directories);
		options.WindowModeStored += mode => EnhancedSettings = EnhancedSettings with { WindowMode = mode };
		options.UiScaleStored += stored => EnhancedSettings = EnhancedSettings with { UiScale = stored };
		options.GammaPreviewed += scale => _brightness?.SetBrightness(scale);
		options.Applied += ApplySettings;
		// An enhanced game's own options, on the Game tab below the autosave frequency (gameoptions.md, section 5).
		if (_enhancedGame)
		{
			options.EnhancedPath = Content.Settings.CEnhancedSettingsFile.DefaultPath(_directories);
			options.EnhancedApplied += ApplyEnhancedSettings;
		}
		_declaresRightDrag = Interface.Screens.CMotionRow.DeclaresRightDrag(gui.Types.FindWindow);
		_mapView.HandDragged = ForgetRightPress;
		ApplyEnhancedSettings(EnhancedSettings);
		_menu = new CInGameMenu();
		_menu.Setup(gui, _directories, _simulation, Player, options, WantSave);
		layer.AddChild(_menu);
		// Over the menu too, and under the tooltips: where a mod's declared window whose veil covers the screen is put up
		// (uilanguage.md, section 16).
		var overAll = new Control { Name = "OverAll", MouseFilter = Control.MouseFilterEnum.Ignore };
		overAll.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		layer.AddChild(overAll);
		gui.OverAll = overAll;
		// The dialogs opened or brought in front by a press, over the menu too - which goes over them as it opens, but for its own
		// (docs/mechanics/interface.md, section 3).
		var raised = new CRaisedDialogs();
		raised.Setup(gui);
		layer.AddChild(raised);
		var closer = new CDeckCloser();
		closer.Setup(gui);
		closer.StageOf = cards => _offerStage is { IsRaised: true } stage && cards.Any(card => card is COfferAskDialog) ? stage : null;
		layer.AddChild(closer);
		if (_events is { } eventWindows)
		{
			eventWindows.Raised = raised;
			_offerStage?.Follow(raised);                        // a report's window, once it is pressed
			_menu.Opening += () => raised.Lower(eventWindows.OverBar);
		}
		// The arrow keys scroll the map only where nothing before it takes them (interface.md, section 8; ingamemenu.md,
		// section 1). The console goes through its history on Up and Down. The Statistics is a main window too: its
		// Left and Right turn its pages, and the map under it stays where it is (statistics.md, section 1).
		bool mainWindow() => _menu.IsOpen || _production?.IsOpen == true || _technology?.IsOpen == true
			|| _diplomacy?.IsOpen == true || _politics?.IsOpen == true || _espionage?.IsOpen == true || _theatres?.IsOpen == true || ModScreenOpen
			|| _statistics?.IsOpen == true;
		_mapView.ScrollKeysHeld = () => mainWindow() || _modWindowsView?.IsTyping == true || _modWindowsView?.HasKeyboard == true || _wikiView?.IsTyping == true
			|| _wikiView?.HoldsArrows == true
			? (true, true)
			: (gui.KeyboardFocus is { HasKeyboard: true }, _console?.IsOpen == true);
		// And under a window of the drawing library's that stands over the whole screen, whose scrollbar is at the
		// screen's edge: the map is not to scroll unseen under it (modwindows.md, section 7, The title bar).
		_mapView.WheelHeld = () => mainWindow() || CImGuiWindowFrame.CoversScreen;
		_mapView.CounterDistance = () => Settings.CounterDistance;
		_mapView.CameraSettings = () => (Settings.ZoomSpeed, Settings.ScrollSpeed, Settings.UseLegacyCamera);
		_topBar.MenuPressed += _menu.Toggle;
		_menu.Resigned += ShowEndGame;
		_menu.Opening += () =>
		{
			_deployMenu?.Close();
			_mapView.ClearSelection();
			foreach (CCountryView? view in AllScreens)
			{
				view?.Close();
			}
		};

		// Every tooltip, over everything else.
		if (_tooltips is null)
		{
			var tooltips = new CTooltips();
			_tooltips = tooltips;
			tooltips.Setup(gui);
			tooltips.KeepOnScreen = () => State.Rules.Has(Sim.Rules.EFix.TooltipsOnScreen);
			tooltips.Scrolls = () => State.Rules.Has(Sim.Rules.EFix.TooltipScroll);
			// Over a counter the map's tooltip is the unit's own, else the province's (tooltips.md, section 7.1).
			// None while the game menu is up: the map behind it is out of reach, the pointer off the window or not
			// (ingamemenu.md, section 1) - the province last under it was still named over the menu.
			// While a convoy is drawn the map speaks of it alone, at the pointer (ownconvoys.md, section 7).
			tooltips.MapTooltip = _ => _menu is { IsOpen: true } ? null : _convoyTool?.Tooltip ?? MapTooltip();
			tooltips.Ran = () => _simulation.Executed;
			// A mod's look may move it, the minimap having more about it (tooltips.md, section 7).
			Vector2 offset = new(gui.HudLook.MapTooltipOffset.X, gui.HudLook.MapTooltipOffset.Y);
			tooltips.MapTooltipAnchor = () => _convoyTool?.Tooltip is null ? _minimap?.Corner + offset : null;
			AddChild(tooltips);
		}

		// The gamma setting over all of it, and what else of the settings shows at once; the multisampling the original
		// takes at its start (gameoptions.md, section 3).
		if (_brightness is null)
		{
			_brightness = new Gfx.CBrightnessLayer();
			AddChild(_brightness);
		}
		ApplySettings(Settings);
		GetViewport().Msaa2D = Settings.MultiSampling switch
		{
			>= 8 => Viewport.Msaa.Msaa8X,
			>= 4 => Viewport.Msaa.Msaa4X,
			>= 2 => Viewport.Msaa.Msaa2X,
			_ => Viewport.Msaa.Disabled,
		};
	}

	/// <summary>
	/// The province readout, the developer switches and the console: no country's, and so kept as they are where a game
	/// watched is looked at through another country.
	/// </summary>
	private void MakeDeveloperTools(CanvasLayer layer, CGuiContext gui)
	{
		if (_debugMenu is not null)
		{
			layer.AddChild(_provinceLabel);
			layer.AddChild(_debugMenu);
			if (_console is not null)
			{
				layer.AddChild(_console);
			}
			return;
		}
		_provinceLabel = new Label
		{
			Position = new Vector2(16, 96),
			MouseFilter = Control.MouseFilterEnum.Ignore,
		};
		_provinceLabel.AddThemeFontSizeOverride("font_size", 18);
		_provinceLabel.AddThemeColorOverride("font_outline_color", Colors.Black);
		_provinceLabel.AddThemeConstantOverride("outline_size", 6);
		layer.AddChild(_provinceLabel);

		// The developer switches, on Shift and 4. The readout of the selected province, scaffolding with the supply and
		// the country's figures nothing else shows, is one of them and starts put away: the province view is up.
		_provinceLabel.Visible = false;
		_debugMenu = new Debug.CDebugMenu();
		layer.AddChild(_debugMenu);
		_console = new CConsoleView();
		_console.Setup(gui, new Interface.Console.CConsoleRunner(new CConsoleHost(this)));
		layer.AddChild(_console);
		_debugMenu.AddSwitch("Province readout", false, on => _provinceLabel.Visible = on);
		// The original's console command debug fow, here for the countries played alone (intelligence.md, section 3;
		// compatibility.md, entry 21), as a command.
		if (!State.Observed)
		{
			// A game watched has none to turn off (observer.md, section 4).
			_debugMenu.AddSwitch("Fog of war (debug fow)", State.FogOfWar, on => _simulation.Post(new CFogOfWarCommand(on)));
		}
		// The original's console command cpaint, an editor switch left in the release (mapmodes.md, section 7).
		_debugMenu.AddSwitch("Continent painting (cpaint)", false, on => _mapView.ContinentPainting = on);
		// The hierarchy of a theatre without its garrisons, whose lines cover the rest (mapunits.md, section 8).
		_debugMenu.AddSwitch("Hide the lines of garrisons", false, on =>
		{
			if (_mapView.Counters is { } counters)
			{
				counters.GarrisonLinesHidden = on;
			}
		});
		// The markers of the land battles nobody here has a part in too (combatview.md, section 8).
		_debugMenu.AddSwitch("Show every country's battles", false, on =>
		{
			if (_mapView.Counters is { } counters)
			{
				counters.Markers.EveryBattle = on;
			}
		});
	}

	/// <summary>The bottom bar, its buttons for the map modes as the game has them; not yet in the tree.</summary>
	private CMessageLogView MakeBar(System.Func<string, string> localise)
	{
		return new CMessageLogView
		{
			ModeButtonsTakeRightClicks = _enhancedGame,
			// An enhanced game's: the buttons with a list say so (custommapmodes.md, section 2).
			ModeButtonHint = button => ModeOfButton(button) is { } listed && _customMapModes?.HasList(listed) == true
				? localise(Interface.Map.CCustomMapLegend.ListHint)
				: null,
			ModeButtonHasList = button => ModeOfButton(button) is { } up && _customMapModes?.ShowsList(up) == true,
		};
	}

	/// <summary>
	/// Ours, where a mod has an offer as a popup: the place of the popups and of the veil under them, over all that stands in the
	/// interface so far, the top bar and the offers' icons coming over that veil as it is up, and an event's window over the popups
	/// (docs/mechanics/agreements.md, section 10). And the bar over an event's or a report's window that asks for it (events.md, section 10).
	/// </summary>
	private void StandOffers(CanvasLayer layer, CGuiContext gui, CDiploOffers offers)
	{
		var stage = new COfferStage();
		var bar = new List<Node> { Gui.CHudPlane.Standing(_topBar!), Gui.CHudPlane.Standing(offers) };
		if (_alerts is not null)
		{
			bar.Add(Gui.CHudPlane.Standing(_alerts));
		}
		stage.Veiled = _topBar!.TellVeiled;
		stage.Setup(bar,
			_events is { } events ? new Node[] { events.OverBar } : System.Array.Empty<Node>());
		layer.AddChild(stage);
		layer.AddChild(stage.Popups);
		layer.AddChild(stage.Question);
		if (_events is { } windows)
		{
			stage.Follow(windows.OverScreens);
			stage.Follow(windows.OverBar);
		}
		if (_nativePages is { } hosted)
		{
			stage.Follow(hosted);                               // a page's window over its screen, whose veil leaves the bar clear
		}
		stage.Covered = () => _statistics is { IsOpen: true, OverAll: true } || _warfare is { IsOpen: true, OverAll: true }
			|| _nativePages?.Veiled is { } pages && pages.GetChildCount() > 0;
		_offerStage = stage;
		stage.TreeExiting += () => _offerStage = null;
		offers.Stage = stage;
		offers.Opening = () =>
		{
			_events?.OfferOpened();
			// What was typed into lies under the veil from here on - the box that goes to a province -, and the keys are the offer's.
			gui.KeyboardFocus = null;
		};
		offers.ScreenNow = ScreenUp;
		offers.KeysElsewhere = () => _menu?.IsOpen == true || _endGame is not null;
	}

	/// <summary>The bar under the interface, the minimap over it, and the map modes' and zoom buttons on it (docs/mechanics/minimap.md).</summary>
	/// <returns>The place in the layer just over them.</returns>
	private int AddBar(CanvasLayer layer, CGuiContext gui, CMessageLogView bar)
	{
		_minimap = new CMinimapView();
		_minimap.Setup(gui, _mapView);
		int over = _plane.Stand(layer, 0, bar, _minimap);
		if (gui.UiLanguage is { } uiLanguage)
		{
			uiLanguage.Minimap = () => IsInstanceValid(_minimap) ? _minimap?.RestingRect : null;
		}
		_modeButtons = bar;
		bar.ModeButtonPressed += ChooseMapMode;
		bar.ZoomInPressed += () => _mapView.StepZoom(inwards: true);
		bar.ZoomOutPressed += () => _mapView.StepZoom(inwards: false);
		return over;
	}

	/// <summary>What the bar's map buttons open: an enhanced game's custom map modes and the box that goes to a province.</summary>
	private void AddBarWindows(CanvasLayer layer, CGuiContext gui, CMessageLogView bar)
	{
		// An enhanced game's custom map modes: a right click on a mode's button lists what it may shade by.
		if (_enhancedGame)
		{
			var customModes = new CCustomMapModes();
			customModes.Setup(gui, _simulation, _mapView, EnhancedSettings.MapPalette, EnhancedSettings.WeatherDisplay != "full", () => GameBusy);
			layer.AddChild(customModes);
			_customMapModes = customModes;
			customModes.HasConvoys = () => _convoyTool?.HasMode == true;
			customModes.ScreenOpen = () => _production?.IsOpen == true || _technology?.IsOpen == true || _diplomacy?.IsOpen == true
				|| _politics?.IsOpen == true || _espionage?.IsOpen == true || _theatres?.IsOpen == true || ModScreenOpen || _statistics?.IsOpen == true;
			customModes.PaletteChanged += palette =>
			{
				EnhancedSettings = EnhancedSettings with { MapPalette = palette };
				Content.Settings.CEnhancedSettingsFile.WriteFile(EnhancedSettings,
					Content.Settings.CEnhancedSettingsFile.DefaultPath(_directories));
			};
			customModes.ShadedChanged += shaded =>
			{
				EnhancedSettings = EnhancedSettings with { WeatherDisplay = shaded ? "shaded" : "full" };
				Content.Settings.CEnhancedSettingsFile.WriteFile(EnhancedSettings,
					Content.Settings.CEnhancedSettingsFile.DefaultPath(_directories));
			};
			bar.ModeButtonRightPressed += (button, where) =>
			{
				if (ModeOfButton(button) is { } host)
				{
					customModes.ToggleList(host, where);
				}
			};
		}
		AddConvoyTool(layer, gui);
		var gotoBox = new CGotoBoxView();
		gotoBox.Setup(gui, _simulation.State);
		gotoBox.ProvinceChosen += province => _mapView.CentreOn(province);
		layer.AddChild(gotoBox);
		bar.GotoPressed += gotoBox.Show;
		_gotoBox = gotoBox;
	}

	private CConvoyMapTool? _convoyTool;

	/// <summary>Convoys drawn and shown on the map, and the production screen's ways to it and back (docs/mechanics/ownconvoys.md, section 7).</summary>
	private void AddConvoyTool(CanvasLayer layer, CGuiContext gui)
	{
		if (!_enhancedGame || Player is null || _production is not { } production)
		{
			return;
		}
		var tool = new CConvoyMapTool();
		tool.Setup(gui, _simulation, _mapView, Map, Player);
		layer.AddChild(tool);
		layer.MoveChild(tool, production.GetIndex());
		_convoyTool = tool;
		tool.ScreenOpen = () => _menu?.IsOpen == true || _statistics?.IsOpen == true || ModScreenOpen
			|| new CCountryView?[] { _production, _technology, _diplomacy, _politics, _espionage, _theatres }.Any(view => view is { IsOpen: true });
		production.ConvoyDrawn += () =>
		{
			production.Close();
			tool.Begin();
		};
		production.ConvoyShown += convoy =>
		{
			production.Close();
			tool.ShowConvoy(convoy);
		};
		tool.DetailsAsked += convoy =>
		{
			production.Open();
			production.ShowConvoy(convoy);
		};
	}

	/// <summary>
	/// What of the player's settings takes effect at once: the gamma, the water, the counters' scale and names and the
	/// hierarchy's lines on the map.
	/// </summary>
	private void ApplySettings(Content.Settings.CUserSettings settings)
	{
		_brightness?.SetBrightness(CGameOptions.Brightness(settings.Gamma));
		_mapView.SimpleWater = settings.SimpleWater;
		// The trees' box sets or clears the layers' first bit, which the trees are drawn by each frame, as the original's
		// does (gameoptions.md, section 3): off at once; on, the trees the map was made with - none where it was made
		// without them, for the rest of the game (mapdraw.md).
		_mapView.RenderLayers = settings.RenderTrees ? _mapView.RenderLayers | TreesLayer : _mapView.RenderLayers & ~TreesLayer;
		if (_mapView.Counters is { } counters)
		{
			counters.HierarchyShown = settings.RenderHierarchy;
			counters.CounterScale = settings.CounterScale;
			counters.ShowUnitNames = UnitNamesShown(settings);
		}
	}

	/// <summary>The map's layer of the trees, the first bit of <see cref="CMapView.RenderLayers"/>.</summary>
	private const int TreesLayer = 0x1;

	/// <summary>The settings' <c>show_unit_names</c>, unless <c>--unitnames=</c> says otherwise for the run.</summary>
	private static bool UnitNamesShown(Content.Settings.CUserSettings settings)
	{
		IEnumerable<string> arguments = UserArguments();
		return arguments.Contains("--unitnames=no") ? false : arguments.Contains("--unitnames=yes") || settings.ShowUnitNames;
	}

	/// <summary>The game options' resolutions: <see cref="CGameOptionsWindow.DisplayModes"/>.</summary>
	private List<CDisplayMode> DisplayModes() => CGameOptionsWindow.DisplayModes(Settings);

	private (CAlliedBattle? Allied, (int, EMapBuilding)? Base, CUnit? Unit, int Province, CMapView.MapMode Mode, CUnit? First, int Selected, long Executed) _mapSaidFor;
	private CTooltip? _mapSaid;
	private ulong _mapSaidUntil;

	/// <summary>
	/// The tooltip of what is under the mouse on the map: a friend's battle's by its marker, a base's, a unit's, else the province's. Kept while the mouse is over
	/// the same and no command has run, as an element's is (<see cref="CTooltips"/>): the map moving under it makes none again.
	/// </summary>
	private CTooltip? MapTooltip()
	{
		var asked = (_mapView.HoveredAlliedBattle, _mapView.HoveredBase, _mapView.HoveredUnit, _mapView.HoveredProvince, _mapView.Mode, _mapView.Units.First,
			_mapView.SelectedProvince, _simulation.Executed);
		ulong now = Time.GetTicksMsec();
		if (asked != _mapSaidFor || now >= _mapSaidUntil)
		{
			(_mapSaidFor, _mapSaidUntil) = (asked, now + CTooltips.Kept);
			_mapSaid = asked.HoveredAlliedBattle is { } allied && Player is { } player
				&& CAlliedBattleTooltip.For(_localisation.Localise, State, allied, player.Tag) is { } battle ? battle
				: asked.HoveredBase is { } hoveredBase
				? new CTooltip { Text = CBaseTooltip.Build(_localisation.Localise, State, hoveredBase.Province, hoveredBase.Kind, Player?.Tag) }
				: asked.HoveredUnit is { } unit
					? new CTooltip { Text = CUnitCounterTooltip.Build(_localisation.Localise, State, unit, Player?.Tag) }
					: ProvinceTooltip(asked.HoveredProvince);
		}
		return _mapSaid;
	}

	/// <summary>The tooltip of a province under the mouse, in the map mode shown: <c>docs/mechanics/tooltips.md</c>, section 7.</summary>
	private CTooltip? ProvinceTooltip(int provinceId)
	{
		if (provinceId <= 0 || provinceId >= State.Provinces.Count)
		{
			return null;
		}
		EMapTooltipMode mode = _mapView.Mode switch
		{
			CMapView.MapMode.Terrain => EMapTooltipMode.Terrain,
			CMapView.MapMode.Supply => EMapTooltipMode.Supply,
			CMapView.MapMode.Air => EMapTooltipMode.Air,
			CMapView.MapMode.Revolt => EMapTooltipMode.Revolt,
			CMapView.MapMode.Weather => EMapTooltipMode.Weather,
			CMapView.MapMode.Infrastructure => EMapTooltipMode.Infrastructure,
			CMapView.MapMode.VictoryPoints => EMapTooltipMode.VictoryPoints,
			CMapView.MapMode.Strength => EMapTooltipMode.Strength,
			CMapView.MapMode.Resources => EMapTooltipMode.Resources,
			CMapView.MapMode.SimplifiedTerrain => EMapTooltipMode.SimplifiedTerrain,
			CMapView.MapMode.Region => EMapTooltipMode.Region,
			CMapView.MapMode.Diplomatic => EMapTooltipMode.Diplomatic,
			CMapView.MapMode.Intel => EMapTooltipMode.Intel,
			// The theatre editor's mode shares the theatre mode's part in the original's switch; the other two have none.
			CMapView.MapMode.Theatre or CMapView.MapMode.TheatreEditor => EMapTooltipMode.Theatre,
			CMapView.MapMode.Naval => EMapTooltipMode.Naval,
			CMapView.MapMode.Deployment or CMapView.MapMode.AirOrders => EMapTooltipMode.OwnMode,
			_ => EMapTooltipMode.Political,
		};
		// With nobody played as the map's colours are: a mode about one country by the one watched, any other through the province's own.
		CCountryTag? viewer = mode is EMapTooltipMode.Diplomatic or EMapTooltipMode.Intel or EMapTooltipMode.Theatre or EMapTooltipMode.Air
			or EMapTooltipMode.Naval ? _mapView.Subject : _mapView.ViewerOf(State.Province(provinceId));
		return CProvinceTooltip.Build(_localisation.Localise, State, State.Province(provinceId), mode, viewer,
			_mapView.Units.First, _mapView.SelectedProvince, () => CSupplyNetworks.Refresh(State), _mapView.ContinentPainting, debug: _tooltipDebug);
	}

	/// <summary>
	/// A top bar button brings its screen up, or takes it down if it is up already. One
	/// screen at a time: the one that was up comes down. That the original does the
	/// same was not read; it is how the game is remembered.
	/// </summary>
	/// <summary>
	/// The province view on the province the map shows, with every province selected; hidden with none, and left as it
	/// was by a click that places something. A province nobody simulates opens nothing (provinceview.md, section 1).
	/// </summary>
	private void ShowProvinceView(int provinceId)
	{
		// A click that looks through another country shows the province in that country's interface, made at the frame's end.
		if (_provinceView is null || _mapView.IsPlacing || _lookNext is not null)
		{
			return;
		}
		if (provinceId <= 0)
		{
			_provinceView.Hide();
			return;
		}
		var selected = new List<CProvince>();
		foreach (int id in _mapView.SelectedProvinces)
		{
			selected.Add(State.Province(id));
		}
		_provinceView.Show(State.Province(provinceId), selected);
	}

	/// <summary>
	/// A flag in the province view: the owner's opens the diplomacy screen; the occupier's first selects its capital,
	/// which moves the view there (provinceview.md, section 2).
	/// </summary>
	/// <summary>Does what a message's Goto does, answering whether its popup stays. See <c>docs/mechanics/messages.md</c>, section 4.1.</summary>
	private bool GoToMessage(CMessage message)
	{
		string type = message.Type.Name;
		switch (CMessageGotos.Of(type))
		{
			case EMessageGoto.Battle:
				bool air = type.StartsWith("AIR", System.StringComparison.Ordinal);
				return ShowFound(State.Combats.FirstOrDefault(combat => combat.Province == message.Province
					&& !Sim.Combat.CBombing.IsBombing(combat.Kind) && (!air || combat.Kind == ECombatKind.Air)));
			case EMessageGoto.Bombing:
				return ShowFound(Sim.Combat.CBombing.In(State, message.Province));
			case EMessageGoto.Province:
				CentreOnMessage(message);
				return true;
			case EMessageGoto.Capital:
				if (State.Country(message.FirstCountry) is { ActingCapital: > 0 } country)
				{
					_mapView.CentreOn(country.ActingCapital);
				}
				return true;
			case EMessageGoto.Invasion:
				return CentreOnMessage(message);
			case EMessageGoto.Unit:
				// The original's GotoUnitForMessage answers false whatever it found, so the popup closes. It finds the unit by
				// its number whoever holds it now - an expeditionary force returned is the second country's, not the first's.
				if (message.Unit != 0 && State.Countries.SelectMany(country => country.AllUnits())
					.FirstOrDefault(unit => unit.Id == message.Unit && !unit.IsRemoved) is { } found)
				{
					_mapView.ClearSelection();
					_mapView.SelectUnit(found);
					_mapView.CentreOn(found.Location);
				}
				return false;
			case EMessageGoto.Screen:
				_orders?.Close();
				_mapView.SelectUnit(null);
				_mapView.ClearSelection();
				if (type == CMessageGotos.AgreementExpired)
				{
					if (message.Province > 0)
					{
						_mapView.Select(message.Province);
					}
					Toggle(_diplomacy);
				}
				else if (CMessageGotos.OpensTechnology(type))
				{
					Toggle(_technology);
				}
				else if (type == CMessageGotos.BuildingDone)
				{
					CentreOnMessage(message);
				}
				return true;
			default:
				return false;
		}
	}

	private bool ShowFound(CCombat? combat)
	{
		if (combat is null)
		{
			return false;
		}
		ShowCombat(combat);
		_mapView.CentreOn(combat.Province);
		return true;
	}

	/// <summary>The map centred on the message's province, or else on the acting capital of its first country or its second, answering whether there was one.</summary>
	private bool CentreOnMessage(CMessage message)
	{
		int province = message.Province > 0 ? message.Province
			: State.Country(message.FirstCountry is { } first ? first : message.SecondCountry)?.ActingCapital ?? 0;
		if (province <= 0)
		{
			return false;
		}
		_mapView.CentreOn(province);
		return true;
	}

	private void FlagPressed(CCountryTag country, bool occupier)
	{
		if (occupier && State.Country(country) is { Capital: > 0 } holder)
		{
			_mapView.SelectUnit(null);
			_mapView.Select(holder.Capital);
		}
		if (_diplomacy is { IsOpen: false })
		{
			Toggle(_diplomacy);
		}
	}

	/// <summary>
	/// A country screen opened, or shut where it is the one open - the original's one toggle for the top bar's buttons, the
	/// screens' close buttons, the alerts and the rest. Either way the side menus close and **the selection is cleared**, units
	/// and provinces alike, as the original's toggle ends (countryviews.md, section 1).
	/// </summary>
	/// <summary>
	/// Ours, in an enhanced game: a province right-clicked with nothing selected opens Diplomacy on its owner - or turns
	/// it to that country where it is open. A province nobody owns, the sea's, does nothing.
	/// </summary>
	private void AskDiplomacy(int province)
	{
		if (!State.Rules.Enhanced || _diplomacy is null || GameBusy || State.Country(State.Province(province).Owner) is not { } owner)
		{
			return;
		}
		_diplomacy.ShowCountry(owner);
		if (!_diplomacy.IsOpen)
		{
			Toggle(_diplomacy);
		}
	}

	/// <summary>The top bar's button that opens a country screen, or an empty string for none.</summary>
	private string TabOf(CCountryView view) =>
		ReferenceEquals(view, _diplomacy) ? "topbarbutton_diplo"
		: ReferenceEquals(view, _production) ? "topbarbutton_prod"
		: ReferenceEquals(view, _technology) ? "topbarbutton_tech"
		: ReferenceEquals(view, _politics) ? "topbarbutton_politics"
		: ReferenceEquals(view, _espionage) ? "topbarbutton_intelligence"
		: ReferenceEquals(view, _theatres) ? "topbarbutton_theatre"
		: "";

	private void Toggle(CCountryView? view)
	{
		if (view is null)
		{
			return;
		}
		_deployMenu?.Close();
		if (view.IsOpen)
		{
			view.Close();
			// The toggle raises the top bar on either path: back over an event's window that came up over it.
			_events?.ScreenShut();
			_mapView.ClearSelection();
			return;
		}
		_statistics?.Shut();
		foreach (CCountryView? other in AllScreens)
		{
			if (!ReferenceEquals(other, view))
			{
				other?.Close();
			}
		}
		_nativePages?.ShutOwn();
		view.Open();
		// Ours, in an enhanced game: the screen opens with its tab's sound however it is opened - an alert, a province
		// right-clicked, the outliner - as it does from the tab, whose own click has it sounding already
		// (countryviews.md, section 1).
		if (State.Rules.Enhanced && TabOf(view) is { Length: > 0 } tab && _topBar?.ButtonSound(tab) is { Length: > 0 } sound)
		{
			Sounds?.PlayUnlessPlaying(sound);
		}
		// A screen is raised over every window as it opens, an event's that stood among them (countryviews.md, section 4).
		_events?.ScreenOpened();
		_mapView.ClearSelection();
	}

	/// <summary>
	/// Every country screen shut, as the Statistics screen does when it opens: through the original's toggle where one is
	/// open, so the selection is cleared then and only then (topscreens.md, section B.1).
	/// </summary>
	private void CloseCountryViews()
	{
		foreach (CCountryView? view in AllScreens)
		{
			if (view is { IsOpen: true })
			{
				Toggle(view);
			}
		}
	}

	/// <summary>
	/// The unit panel is up for the unit selected on the map, the deploy menu open or not: the original stands the two side by
	/// side, the order of battle browser between them (<c>docs/mechanics/mapunits.md</c>, section 6).
	/// </summary>
	private void ShowSelectedUnit()
	{
		_unitPanel?.ShowSelection(_mapView.Units.Units);
		LayOutLeftColumn();
	}

	/// <summary>
	/// The deploy menu at the screen's left, where it is open, the order of battle browser at its right edge, and the unit
	/// panel at the browser's - each pushed aside by those before it, as the original's screenshots stand them.
	/// </summary>
	private void LayOutLeftColumn()
	{
		float left = _deployMenu is { IsOpen: true } deploy ? deploy.Width : 0f;
		_browser?.SetLeft(left);
		_unitPanel?.SetLeft(left + (_browser?.TotalWidth ?? 0f));
		_unitPanel?.TellBrowser(_browser is { IsOpen: true });
	}

	/// <summary>Ctrl and a digit: the selected units become the group, by a command (selection.md, section 7).</summary>
	private void StoreGroup(int group, IReadOnlyList<CUnit> units)
	{
		if (Player is null)
		{
			return;
		}
		var command = new CSetSelectionGroupCommand(Player.Tag, group, units.Select(unit => unit.Id));
		if (command.MayExecute(State))
		{
			_simulation.Post(command);
		}
	}

	/// <summary>
	/// A battle was chosen, by its marker or by its row in a unit's panel: everything
	/// selected is let go, units and provinces, and the battle's window comes up. The map stays where it is -
	/// so decided - where the original's row in a unit's panel
	/// takes it to the province fought over.
	/// </summary>
	private void ShowCombat(CCombat combat)
	{
		if (_combat is null)
		{
			return;
		}
		// The original's click clears the selection and selects the battle: the province view goes with the unit's panel.
		_mapView.ClearSelection();
		_combat.Open(combat);
		// Opening a battle's window closes the in-game menu, as its Close does (ingamemenu.md, section 2).
		_menu?.Close();
	}

	/// <summary>
	/// The battle window's retreat button: every unit of the player's in the battle, the attackers' first, sent where a
	/// beaten one goes - the original's move order to its retreat province - out of every battle it is in (combatview.md,
	/// section 2). A fleet is set breaking away.
	/// </summary>
	private void Retreat(CCombat combat)
	{
		if (Player is null)
		{
			return;
		}
		var units = new List<CUnit>(combat.Attacker.Units);
		units.AddRange(combat.Defender.Units);
		foreach (CUnit unit in units)
		{
			if (unit.Owner != Player.Tag)
			{
				continue;
			}
			// A fleet is not halted out of a battle: it is set breaking away.
			if (combat.Kind == ECombatKind.Naval)
			{
				var breakAway = new CBreakAwayCommand(Player.Tag, unit.Id);
				if (breakAway.MayExecute(State))
				{
					_simulation.Post(breakAway);
					_ordered = true;
				}
				continue;
			}
			// A land or an air unit is sent where a beaten one goes, out of a battle or a bombing.
			var fallBack = new CFallBackCommand(Player.Tag, unit.Id);
			if (fallBack.MayExecute(State))
			{
				_simulation.Post(fallBack);
				_ordered = true;
			}
		}
	}

	/// <summary>The player's units left with no brigades go as the hours pass, but for one that is selected (reorganise.md, section 5).</summary>
	private void DisbandEmptyUnits()
	{
		if (Player is null || State.TotalHours == _emptyUnitsHour)
		{
			return;
		}
		_emptyUnitsHour = State.TotalHours;
		IReadOnlyList<CUnit> selected = _mapView.Units.Units;
		foreach (CUnit unit in Player.AllUnits().Where(unit => CEmptyUnits.IsToGo(unit) && !selected.Contains(unit)).ToList())
		{
			_simulation.Post(new CDisbandCommand(unit.Id));
		}
	}

	/// <summary>A row of the unit panel chose a unit, or none: it is selected, and the map shows where it is.</summary>
	private void ChooseUnit(CUnit? unit)
	{
		_mapView.SelectUnit(unit);
		if (unit is { Location: > 0 })
		{
			_mapView.CentreOn(unit.Location);
		}
	}

	/// <summary>
	/// The picture up behind a country screen or the Statistics, and with a country screen the minimap down so that the
	/// picture shows where it was (<c>countryviews.md</c>, section 6).
	/// </summary>
	private void UpdateMenuBackground()
	{
		bool countryView = _production?.IsOpen == true || _technology?.IsOpen == true || _diplomacy?.IsOpen == true
			|| _politics?.IsOpen == true || _espionage?.IsOpen == true || _theatres?.IsOpen == true || ModScreenOpen
			|| _nativePages?.OwnWindowOpen == true;
		bool shown = (countryView && Backdrop is null) || _statistics?.IsOpen == true;
		if (_menuBackground is not null && _menuBackground.Visible != shown)
		{
			_menuBackground.SetShown(shown);
		}
		Backdrop?.SetShown(countryView);
		if (_minimap is not null && _minimap.Visible == countryView && Backdrop is null)
		{
			_minimap.Visible = !countryView;
		}
		StandOutliner(countryView);
		TellWhatIsOpen();
	}

	private (long Screens, long Pages) _whatIsOpen;

	/// <summary>A declared window that asks which screens or pages are open told as that changes (uilanguage.md, section 13.2).</summary>
	private void TellWhatIsOpen()
	{
		if (_gui?.UiLanguage is not { } language)
		{
			return;
		}
		long screens = 0;
		IReadOnlyList<CCountryView?> all = AllScreens;
		for (int i = 0; i < all.Count; i++)
		{
			screens |= all[i]?.IsOpen == true ? 1L << (i & 63) : 0;
		}
		(long, long) open = (screens, _nativePages?.OpenBits ?? 0);
		if (open != _whatIsOpen)
		{
			_whatIsOpen = open;
			language.TellWhatIsOpen();
		}
	}

	/// <summary>
	/// With the backdrop, the outliner stays up under a country screen: taken under the backdrop, to be blurred with the
	/// rest, as a screen opens, and back under the top bar once the backdrop has gone (countryviews.md, section 6).
	/// </summary>
	private void StandOutliner(bool countryView)
	{
		if (_backdrop is null || _outliner is null || _hud is null || _topBar is null)
		{
			return;
		}
		bool under = Backdrop is { } shown && (countryView || shown.Amount > 0f);
		if (under == _outlinerUnder)
		{
			return;
		}
		_outlinerUnder = under;
		// Just under the one or the other: moved down, it goes in at the backdrop's place and the backdrop one up; moved up,
		// taken out first, the top bar comes one down, and it goes in just under it.
		void Move() => _hud.MoveChild(Gui.CHudPlane.Standing(_outliner), under ? _backdrop.GetIndex() : Gui.CHudPlane.Standing(_topBar).GetIndex() - 1);
		if (_offerStage is { } stage)
		{
			stage.AtRest(Move);
		}
		else
		{
			Move();
		}
	}

	/// <summary>
	/// An alert clicked (<c>docs/mechanics/alerts.md</c>, section 4): the orders window closed, the selection let go but for
	/// the two that go to a unit, and the view or the unit each one answers to. Six have no answer and only do the first.
	/// </summary>
	private void AlertPressed(Interface.Alerts.EAlert alert)
	{
		_orders?.Close();
		CUnit? kept = alert == Interface.Alerts.EAlert.DeployableUnits ? _mapView.Units.First : null;
		if (alert is not (Interface.Alerts.EAlert.BadSupply or Interface.Alerts.EAlert.LackOfTroops))
		{
			_mapView.ClearSelection();
		}
		if (alert != Interface.Alerts.EAlert.DeployableUnits)
		{
			_deployMenu?.Close();
		}
		switch (alert)
		{
			case Interface.Alerts.EAlert.DeployableUnits:
				foreach (CCountryView? view in AllScreens)
				{
					view?.Close();
				}
				ToggleDeployMenu();
				if (kept is not null)
				{
					_mapView.SelectUnit(kept);
				}
				break;
			case Interface.Alerts.EAlert.NationalDecisions or Interface.Alerts.EAlert.CanInviteToFaction:
				Toggle(_diplomacy);
				break;
			case Interface.Alerts.EAlert.WastedIc:
				Toggle(_production);
				break;
			case Interface.Alerts.EAlert.FreeTechSlots or Interface.Alerts.EAlert.TechFarAhead:
				Toggle(_technology);
				break;
			case Interface.Alerts.EAlert.PossibleLaw:
				Toggle(_politics);
				break;
			case Interface.Alerts.EAlert.LackOfTroops or Interface.Alerts.EAlert.BadSupply:
				if (Interface.Alerts.CAlertPass.NextUnit(_simulation.State, Player, alert, _mapView.Units.First) is { } unit)
				{
					_mapView.SelectUnit(unit);
					_mapView.CentreOn(unit.Location);
				}
				break;
			case Interface.Alerts.EAlert.VictoryConditions:
				if (_victoryConditions is { IsOpen: false })
				{
					_victoryConditions.Toggle();
				}
				break;
		}
	}

	/// <summary>
	/// The alert for units waiting brings the deploy menu up, or takes it down if it is
	/// up. The original closes whichever side menu is open first; this is the only one.
	/// </summary>
	private void ToggleDeployMenu()
	{
		if (_deployMenu is null)
		{
			return;
		}
		if (_deployMenu.IsOpen)
		{
			_deployMenu.Close();
		}
		else
		{
			_deployMenu.Open();
		}
	}

	/// <summary>
	/// The session's Lua goes with it - and the player's settings are written, as the original writes them every time a
	/// game is left (gameoptions.md, section 5).
	/// </summary>
	public override void _ExitTree()
	{
		RenderingServer.FramePostDraw -= StartHours;
		// What the windows' keys asked during the hold goes with the game, not done; the front end's, or the next game's, start
		// let go.
		Gui.CGuiWindow.ForgetHeldCalls();
		Gui.CGuiWindow.HoldCalls(false);
		// Hours still running beside the frame finish before the game is let go or handed on - a save being made among them
		// - then every save asked for and not yet begun is made, an autosave decided on with them, whether its notice was
		// shown or not; and a save's file being written is written whole before the program may end. So leaving the game,
		// the program, or the game for another loaded in its place drops no save (savegame.md, section 11).
		MakeWantedSavesNow();
		_savesWriting.Wait();
		SayWrittenSaves(tell: false);
		Content.Settings.CUserSettingsWriter.WriteFile(Settings, Settings.Path ?? Content.Settings.CUserSettingsReader.DefaultPath(_directories));
		// The Lua kept for looking is this session's own, whoever has the game next.
		State.DisplayScripts = null;
		_displayScripts?.Dispose();
		_displayScripts = null;
		// The interface outlives the session - the front end after it and the next game are given it again
		// (CFrontEndContent) - so what asks this session's windows is taken off it: left, it kept the session and its game
		// alive through the next load, two games at once (docs/performance.md), and the next session, which sets its own
		// only where none is set, asked this one's.
		if (_gui is not null)
		{
			_gui.TypingElsewhere = null;
		}
		if (_handedOver)
		{
			return;
		}
		_aiScripts?.Dispose();
		_aiScripts = null;
		_replayFile?.Dispose();
		_replayFile = null;
		// The game's playthrough record goes with it: its file closed and deleted (playthrough.md, section 4.3).
		State.Playthrough.Dispose();
	}

	/// <summary>
	/// Feeds the frame's length to the game. Whether any hours come of it is the
	/// clock's decision - none while paused, as a new game is.
	/// </summary>
	/// <summary>The battle plan window, whose book the plans between machines go into.</summary>
	private CBattlePlanWindow? _battlePlans;
	private CGotoBoxView? _gotoBox;

	/// <summary>
	/// Puts the Statistics and the strategic warfare over the top bar where the theme chosen has them cards over the whole screen, and back
	/// where they stood where it has not: called as the HUD is made and with each change of theme.
	/// </summary>
	private System.Action StandCards(Node layer, Node bar)
	{
		var cards = new List<(Control Card, Node Next, System.Func<bool> OverAll)>();
		foreach ((Control? card, System.Func<bool> over) in new (Control?, System.Func<bool>)[]
			{ (_statistics, () => _statistics!.OverAll), (_warfare, () => _warfare!.OverAll) })
		{
			if (card is not null)
			{
				cards.Add((card, layer.GetChild(card.GetIndex() + 1), over));
			}
		}
		var moved = new HashSet<Control>();
		return () =>
		{
			foreach ((Control card, Node next, System.Func<bool> overAll) in cards)
			{
				if (!IsInstanceValid(card) || !IsInstanceValid(next) || overAll() == moved.Contains(card))
				{
					continue;
				}
				if (moved.Add(card))
				{
					PutOver(layer, card, bar);
					continue;
				}
				moved.Remove(card);
				int at = next.GetIndex();
				layer.MoveChild(card, card.GetIndex() < at ? at - 1 : at);
			}
		};
	}

	/// <summary>One of the HUD's put just over another of it.</summary>
	private static void PutOver(Node layer, Node what, Node under)
	{
		int at = under.GetIndex();
		layer.MoveChild(what, what.GetIndex() < at ? at : at + 1);
	}

	/// <summary>Seconds since this machine's changed plans were last sent.</summary>
	private double _sincePlansSent;

	/// <summary>
	/// The battle plans between machines, in a frame no hours run beside (docs/mechanics/battleplans.md, section 9): every
	/// two seconds each changed plan of the player's country is sent, and what other machines sent is applied - the
	/// Current tab made again where anything changed. Only between machines, as the original's.
	/// </summary>
	private void PlanTraffic(Multiplayer.CNetGame net, double delta)
	{
		if (_battlePlans is not { } plans || Player is null)
		{
			return;
		}
		_sincePlansSent += delta;
		if (_sincePlansSent >= CBattlePlanWire.SendSeconds)
		{
			_sincePlansSent = 0;
			foreach (string line in CBattlePlanWire.DueSends(plans.Book, Player.Tag.Value))
			{
				net.SendPlan(line);
			}
		}
		bool changed = false;
		while (net.ReceivedPlans.TryDequeue(out string? line))
		{
			changed |= CBattlePlanWire.Apply(plans.Book, line);
		}
		if (changed)
		{
			plans.PlansReceived();
		}
	}

	private static readonly int FrameSection = Debug.CFrameSections.Register("session");
	private static readonly int AutosaveSection = Debug.CFrameSections.Register("autosave");
	private static readonly int CollectSection = Debug.CFrameSections.Register("collect hours");
	private static readonly int AfterSection = Debug.CFrameSections.Register("after hours");

	public override void _Process(double delta)
	{
		var started = Debug.CFrameSections.Start();
		ProcessFrame(delta);
		Debug.CFrameSections.Stop(FrameSection, started);
	}

	/// <summary>The interface held as hours begin beside the frame, and let go as they are collected.</summary>
	private static readonly int HoldSection = Debug.CFrameSections.Register("interface held");

	private void ProcessFrame(double delta)
	{
		long frameStart = Stopwatch.GetTimestamp();
		// The clock is owed a save's time as it was when the frame's thread made the save: an autosave's first frame beside it,
		// which on that thread was the frame it was written at the start of, and none of the rest - Godot gives the frame
		// after a long one no more than its eight physics ticks' time, so the seconds the writing took were never owed
		// (docs/mechanics/tick.md, section 2). So the first start after it finds what it found then: at the top speed an
		// hour due, below it the time of the frames before alone.
		if (!_savingBeside)
		{
			_owedSeconds += delta;
		}
		else if (_saveFramesOwed > 0)
		{
			_owedSeconds += delta;
			_saveFramesOwed--;
		}
		// A save is made beside the frames and written on a thread of its own; the frame only says how it went.
		var autosaveStart = Debug.CFrameSections.Start();
		SayWrittenSaves();
		Debug.CFrameSections.Stop(AutosaveSection, autosaveStart);
		// The hours run beside the last frames, where they are done: what they told is told now, on this thread.
		var collectStart = Debug.CFrameSections.Start();
		bool draining = _simulation.IsDraining;
		int hours = CollectHours(finish: false);
		if (hours > 0 || draining && !_simulation.IsBusy)
		{
			Debug.CFrameSections.Stop(CollectSection, collectStart);
		}
		double simulation = hours > 0 ? _simulation.LastRunMilliseconds : 0;
		bool busy = _simulation.IsBusy;
		if (!busy)
		{
			_overAsCollected = State.GameFinished;
		}
		if (draining && !busy)
		{
			_frameLog?.DrainCollected(_simulation.LastRunMilliseconds);
		}
		// The clock stood still while the Wiki made a page beside the frames: the time it took is not owed to it, so no
		// hour comes the sooner for it (docs/mechanics/tick.md, section 2).
		if (_readingBeside)
		{
			_owedSeconds = 0;
			_readingBeside = busy;
		}
		// Whether a save is still being made beside the frames, for its owed time above and the notice (SayWrittenSaves).
		_savingBeside &= busy;
		var holdStart = Debug.CFrameSections.Start();
		HoldInterface(busy);
		Debug.CFrameSections.Stop(HoldSection, holdStart);
		// A mod's page asked, as it drew, for the map over a province - BlackICE's OOB Browser's "Move to". The camera alone
		// moves, which it may while hours run (docs/mechanics/modwindows.md, section 6.10).
		if (_modWindows?.TakeMapCentre() is > 0 and int province)
		{
			_mapView.CentreOn(province);
		}
		if (busy)
		{
			// The game is the hours' until they are collected: the map's camera moves and nothing else reads it.
			_frameLog?.Frame(delta, 0, Stopwatch.GetElapsedTime(frameStart).TotalMilliseconds, 0);
			return;
		}
		if (Net is { } net)
		{
			int came = NetFrame(net);
			if (came < 0)
			{
				// Another game is being loaded in this one's place: nothing more of this one runs.
				return;
			}
			hours += came;
			PlanTraffic(net, delta);
		}
		ReplayHeldInput();
		DisbandEmptyUnits();
		UpdateMenuBackground();
		// The readout is refreshed once a frame and not once an hour: at the top speed a
		// frame holds thousands of hours. A replay that has run out of its recording goes no further.
		if (_replayEnded)
		{
			_simulation.Pace.Stop();
		}
		else if (hours > 0)
		{
			ShowProvince(_shownProvince);                       // its figures move with the days
		}
		var afterStart = Debug.CFrameSections.Start();
		ProcessAfterHours();
		Debug.CFrameSections.Stop(AfterSection, afterStart);
		CheckTheGamesEnd();
		if (_frameLog is { } log)
		{
			log.Frame(delta, simulation, Stopwatch.GetElapsedTime(frameStart).TotalMilliseconds, hours,
				hours > 0 ? _simulation.LastAfterHoursMilliseconds : 0);
			if (log.IsDone)
			{
				log.WriteSummary();
				_frameLog = null;
				GetTree().Quit();
			}
		}
	}

	private bool _debugSavesSaid;

	private CModWindows? _modWindowsView;

	/// <summary>The interface on screen as a page inspects it (modwindows.md, section 6.9); an enhanced game's only.</summary>
	private Gui.CInterfaceInspector? _interfaceInspector;
	private CWikiWindow? _wikiView;
	private Content.Windows.IModPages? _modWindows;
	private bool _modWindowsFailed;

	/// <summary>
	/// The mod's own windows as its Lua gives them, made the first time they are asked for, over the Lua state the
	/// screens have for themselves; null where that state cannot be had, which is said once.
	/// </summary>
	/// <summary>
	/// What the program says of itself to a mod's page that asks for the engine's timing (modwindows.md, section 6.5):
	/// Godot's own monitors, each under a key the page words, and the process's memory. <c>memory_mb</c> is the whole
	/// process's working set, as the system counts it: Godot's static memory monitor counts only in a debug build -
	/// it was always nought in an export - and even there only Godot's own allocations, not the C# heap.
	/// </summary>
	private static IReadOnlyList<(string Key, double Value)> EngineFigures()
	{
		const double megabyte = 1048576.0;
		_process.Refresh();
		return new (string, double)[]
		{
			("fps", Performance.GetMonitor(Performance.Monitor.TimeFps)),
			("frame_ms", Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0),
			("draw_calls", Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)),
			("primitives", Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)),
			("nodes", Performance.GetMonitor(Performance.Monitor.ObjectNodeCount)),
			("memory_mb", _process.WorkingSet64 / megabyte),
			("video_memory_mb", Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / megabyte),
		};
	}

	/// <summary>The program's own process, kept and refreshed for its memory rather than looked up each time.</summary>
	private static readonly System.Diagnostics.Process _process = System.Diagnostics.Process.GetCurrentProcess();

	private Content.Windows.IModWiki? _modWiki;
	private bool? _modsAddToWiki;

	/// <summary>
	/// Whether the folders played hold pages or articles for the Wiki at all: a game without them does not start the
	/// screens' Lua for the Wiki's sake (docs/mechanics/wiki.md, section 6).
	/// </summary>
	private bool ModsAddToWiki() => _modsAddToWiki ??= _directories.ListFilesRecursive(CLuaWindows.Folder, "*.lua").Any()
		|| _directories.ListFilesRecursive(CLuaWiki.Folder, "*.lua").Any();

	/// <summary>The articles the mods write for the Wiki, in the screens' Lua state, made when first asked.</summary>
	private Content.Windows.IModWiki? ModWiki()
	{
		if (_modWiki is null && !_modWindowsFailed && ModsAddToWiki() && State.DisplayScripts?.Invoke() is CAiScripts scripts)
		{
			// The mod window's helpers share the state: bound to the game while an article is built.
			_modWiki = new CLuaWiki(scripts, _directories, bind: ModWindows() is CLuaWindows windows ? windows.Bind : null);
		}
		return _modWiki;
	}

	private Content.Windows.IModPages? ModWindows()
	{
		if (_modWindows is null && !_modWindowsFailed)
		{
			if (State.DisplayScripts?.Invoke() is CAiScripts scripts)
			{
				_modWindows = new CLuaWindows(scripts, _directories, _localisation.Localise)
				{
					EngineFigures = EngineFigures,
					// The program's memory with the engine's own, and a report on a press (docs/mechanics/logs.md, sections 6 and 7).
					MemoryFigures = Debug.CMemoryLog.Figures,
					MemoryReport = () => Debug.CMemoryLog.Instance?.WriteReport("Asked for from a mod's page."),
					MemoryTop = Debug.CMemoryLog.Top,
					// Between machines only the host changes the game's rules (docs/multiplayer.md, section 4.1).
					MayGiveHostOrders = () => Net is null or { IsHost: true },
					Inspector = _interfaceInspector,
					SoundVolumes = Sounds,
				};
			}
			else
			{
				_modWindowsFailed = true;
				CDiagnostics.Warn("The mod's windows have no Lua to ask: the screens' Lua state could not be made");
			}
		}
		return _modWindows;
	}

	/// <summary>Whether the folders played make an enhanced game, which has options of its own (docs/enhanced.md).</summary>
	private bool _enhancedGame;

	/// <summary>An enhanced game's own settings, from <c>openhoi_settings.txt</c>; the defaults, which change nothing, in a faithful game.</summary>
	public Content.Settings.CEnhancedSettings EnhancedSettings { get; private set; } = Content.Settings.CEnhancedSettings.Default;

	/// <summary>
	/// The player's volumes of single sounds, already written, in the copy held here: a later write of that file - a
	/// window's key, a palette - does not put the old ones back.
	/// </summary>
	public void TakeSoundVolumes(IReadOnlyDictionary<string, int> volumes) =>
		EnhancedSettings = EnhancedSettings with { SoundVolumes = volumes };

	/// <summary>What the extra autosaves remember between days: this session's, and no part of the game.</summary>
	private readonly Content.Saves.CExtraAutosaves _extraAutosaves = new();

	private readonly System.Diagnostics.Stopwatch _realTime = System.Diagnostics.Stopwatch.StartNew();

	private bool _declaresRightDrag;

	/// <summary>
	/// The enhanced settings in force: the map's scrolling at the screen's edge - off too in a run a script drives,
	/// whose pointer lies wherever it was left - and where an event's window comes up. Where a message's popup comes up
	/// is read from <see cref="EnhancedSettings"/> as each is opened.
	/// </summary>
	/// <remarks>And whether the right button drags the map, where a mod declares the box for it (map.md, section 8).</remarks>
	private void ApplyEnhancedSettings(Content.Settings.CEnhancedSettings settings)
	{
		EnhancedSettings = settings;
		_mapView.EdgeScrolling = settings.EdgeScrolling && !IsScriptedRun();
		_mapView.RightDrag = _enhancedGame && settings.RightDrag && _declaresRightDrag;
		if (_events is not null)
		{
			_events.Place = settings.EventWindow;
		}
		// Whether the allies' battles show, which a game standing still would otherwise be told of only by its next hour.
		if (!GameBusy)
		{
			_mapView.Counters?.RefreshBattles();
		}
	}

	/// <summary>
	/// An enhanced game's two extra autosaves, asked as the day begins like the original's own and written beside it
	/// in files of their own (docs/mechanics/savegame.md, section 11.1). Where both they and the original's fall on one
	/// day, both are written.
	/// </summary>
	private void DecideExtraAutosaves()
	{
		if (!_enhancedGame)
		{
			return;
		}
		Content.Saves.EExtraAutosave kind = _extraAutosaves.Decide(EnhancedSettings, State.Date, _realTime.ElapsedMilliseconds);
		if (kind == Content.Saves.EExtraAutosave.None)
		{
			return;
		}
		HoldAutosave(Content.Saves.CExtraAutosaves.FilesOf(kind));
	}

	/// <summary>
	/// The autosave, as each day begins - the hour that turned it run whole: where the settings' frequency names today,
	/// the three files shifted along and the game written to the first at once, so that it holds the turn of the day
	/// whatever the speed, where the original's waits a frame and at speed holds an hour later (docs/compatibility.md,
	/// entry 16). With <c>debug_saves</c> set the original saves otherwise, which is not built: said once, and nothing
	/// saved. A failure is logged as the original logs it.
	/// </summary>
	private void DecideAutosave()
	{
		// Between several machines the autosave is the host's alone (docs/multiplayer.md, section 2).
		if (Net is { IsHost: false })
		{
			return;
		}
		// A game played back saves nothing: its autosaves would be written over the player's own.
		if (State.Replay is { IsReplaying: true })
		{
			return;
		}
		DecideExtraAutosaves();
		if (Settings.DebugSaves != 0)
		{
			if (!_debugSavesSaid)
			{
				_debugSavesSaid = true;
				CDiagnostics.Warn($"settings.txt: debug_saves = {Settings.DebugSaves} - its saves are not built, and nothing autosaves");
			}
			return;
		}
		if (!Content.Saves.CAutosave.IsDue(Settings.Autosave, State.Date))
		{
			return;
		}
		HoldAutosave(Content.Saves.CAutosave.Files);
	}

	/// <summary>The autosaves decided on, held for the frame that shows their notice (loadingscreen.md, section 6).</summary>
	private readonly Interface.Loading.CHeldAutosaves _heldAutosaves = new();

	private Loading.CScreenNotice? _notice;

	/// <summary>The key of the notice an autosave is written under; no table of the original's has it, so it shows as itself.</summary>
	private const string AutosavingKey = "AUTOSAVING";

	/// <summary>Whether a renewed level was ordered off the queue in the hour last shown, and the order may not have run yet.</summary>
	private bool _renewalsOrdered;

	/// <summary>
	/// Where a mod declares the tick "Auto renew" and the player has it off, each level the research renews taken off the
	/// queue again by an order of his, as the hour that finished it is over - the screen up or not. Nothing in a game played
	/// back, which has the order from its recording (technologyscreen.md, section 6.1).
	/// </summary>
	private void FollowRenewals(Gui.CGuiContext gui)
	{
		if (Player is null || gui.Types.FindWindow(CAutoRenew.WindowName) is null)
		{
			return;
		}
		var renewals = new CAutoRenew();
		CCountryTag player = Player.Tag;
		State.PactMessaged += message =>
		{
			if (CAutoRenew.Tells(message, player))
			{
				_simulation.OnMain(() => renewals.Hear(message));
			}
		};
		_simulation.HourPassed += () =>
		{
			_renewalsOrdered = false;
			if (State.Country(player) is not { } country)
			{
				return;
			}
			foreach (CCommand stop in renewals.Due(State, country, EnhancedSettings.AutoRenewResearch || !_simulation.TakesCommands))
			{
				_renewalsOrdered |= _simulation.Post(stop);
			}
		};
	}

	/// <summary>The player's tick kept with this engine's other settings, for this game and the next.</summary>
	private void KeepAutoRenew(bool renews)
	{
		EnhancedSettings = EnhancedSettings with { AutoRenewResearch = renews };
		if (_enhancedGame)
		{
			Content.Settings.CEnhancedSettingsFile.WriteFile(EnhancedSettings, Content.Settings.CEnhancedSettingsFile.DefaultPath(_directories));
		}
	}

	/// <summary>
	/// An autosave wanted: the notice goes up, and the frame that shows it is drawn with no hour of the game started; the
	/// save is then made beside the frames that follow in the hours' place (<see cref="StartHours"/>) - so the file still
	/// holds the turn of the day.
	/// </summary>
	private void HoldAutosave(string[] files)
	{
		_heldAutosaves.Ask(files);
		if (_notice is null)
		{
			_notice = new Loading.CScreenNotice { Name = "Notice" };
			_notice.Setup(_directories);
			AddChild(_notice);
		}
		_notice.Line = _localisation.Localise(AutosavingKey);
	}

	/// <summary>
	/// The saves wanted and not yet made, in the order asked: an autosave's once the frame showing its notice is drawn,
	/// and a save the menu asked for. Each is made in its turn beside the frames in the hours' place
	/// (<see cref="BeginSaving"/>), or all at once where no frame comes between (<see cref="MakeWantedSavesNow"/>) - the
	/// session going among them.
	/// </summary>
	private readonly Content.Saves.CSavesWanted _savesWanted = new();

	/// <summary>The saves' files written on a thread of their own once their text is made, and the game let go on.</summary>
	private readonly Content.Saves.CSavesWriting _savesWriting = new();

	/// <summary>Whether what runs beside the frame is a save's text being made (<see cref="BeginSaving"/>), until it is collected.</summary>
	private bool _savingBeside;

	/// <summary>How many of the frames beside the save being made are owed to the clock, as on the frame's thread (<see cref="ProcessFrame"/>).</summary>
	private int _saveFramesOwed;

	/// <summary>
	/// The autosaves held taken as wanted: those the frame drawn has shown the notice for, or - <paramref name="shownOrNot"/> -
	/// every one. Whether any was.
	/// </summary>
	private bool TakeHeldAutosaves(bool shownOrNot)
	{
		IReadOnlyList<string[]> due = _heldAutosaves.Take(shownOrNot);
		if (due.Count == 0)
		{
			return false;
		}
		// The day's finished levels taken off the queue run first: the save would hold them, and the game loaded from it has
		// no order to take them off (technologyscreen.md, section 6.1). Only then, so that any other autosave is as it was.
		if (_renewalsOrdered)
		{
			_renewalsOrdered = false;
			_simulation.Pump();
		}
		string folder = System.IO.Path.Combine(_directories.UserFolder, Content.Saves.CSaveFiles.FolderFor(_directories));
		// Compressed or not as the player's file says now (savegame.md, section 30).
		bool compress = Content.Settings.CEnhancedSettingsFile.CompressSaves(_directories);
		foreach (string[] files in due)
		{
			_savesWanted.Want(folder, text => Content.Saves.CAutosave.Write(text, folder, files, compress));
		}
		return true;
	}

	/// <summary>
	/// The menu's Save Game: the save made beside the frames that follow, as an autosave is, from the game as it stands
	/// now - no hour runs before it - and written to <paramref name="path"/> once made. The name is refused first where it
	/// would be, and the refusal told as a failed writing is.
	/// </summary>
	private void WantSave(string path, bool compress)
	{
		try
		{
			Content.Saves.CSaveFiles.CheckName(path);
		}
		catch (System.Exception refused) when (refused is System.IO.IOException or System.UnauthorizedAccessException
			or System.ArgumentException or System.NotSupportedException)
		{
			// Told as a failed writing is, the frame after (SayWrittenSaves).
			_savesWriting.Failed(path, refused);
			return;
		}
		_savesWanted.Want(path, text => Content.Saves.CSaveFiles.Write(text, path, compress));
	}

	/// <summary>
	/// A save wanted made beside the frames that follow in the hours' place, as the Wiki makes a page
	/// (<see cref="CSimulation.BeginReading"/>): the game held for it as for them - the frames drawn, the camera moving,
	/// nothing else reading the game and no hour run - its text made on the worker, and its file then written on a thread
	/// of its own (<see cref="Content.Saves.CSavesWriting"/>) while the game goes on. The same reading of the game at the
	/// same hour as when the frame's own thread made it, so the same file. On BlackICE's 1960 save the frame's thread
	/// stood 21 to 24 seconds for it (docs/performance.md, section 23).
	/// </summary>
	private void BeginSaving((string Where, System.Action<Content.Saves.CSaveTextWriter> Write) wanted)
	{
		// A recorded game marks the place: the save names it (docs/replay.md, section 10).
		_simulation.MarkSaved();
		CGameState state = State;
		System.Func<string, string> localise = _localisation.Localise;
		// --perf says how long each took (docs/performance.md, section 23): Godot's printing may be called from any thread.
		bool timed = _frameLog is not null;
		_savingBeside = true;
		_simulation.BeginReading(() =>
		{
			long began = Stopwatch.GetTimestamp();
			Content.Saves.CSaveTextWriter text;
			try
			{
				text = Content.Saves.CSaveWriter.Make(state, localise);
			}
			catch (System.Exception failed)
			{
				_savesWriting.Failed(wanted.Where, failed);
				return;
			}
			double made = Stopwatch.GetElapsedTime(began).TotalMilliseconds;
			_savesWriting.Add(wanted.Where, () =>
			{
				long writing = Stopwatch.GetTimestamp();
				wanted.Write(text);
				if (timed)
				{
					GD.Print($"--perf save: its text made beside the frames in {made:0} ms, the game held; its file written in "
						+ $"{Stopwatch.GetElapsedTime(writing).TotalMilliseconds:0} ms on a thread of its own, the game going on");
				}
			});
		});
	}

	/// <summary>
	/// For where the game is about to be run on with no frame between: every save wanted, an autosave held whether its
	/// notice was shown or not, made now on this thread in the order asked - so that what is written is still the turn of
	/// its day - its file written on a thread of its own as ever.
	/// </summary>
	private void MakeWantedSavesNow()
	{
		CollectHours(finish: true);
		TakeHeldAutosaves(shownOrNot: true);
		_savesWanted.MakeAll(() => Content.Saves.CSaveWriter.Make(State, _localisation.Localise), _savesWriting,
			_simulation.MarkSaved);
	}

	/// <summary>
	/// As a frame begins: what a save's making or writing could not do said as the original logs it - and, where
	/// <paramref name="tell"/>, shown to the player too (<see cref="TellSavesFailed"/>) - and the notice taken down once no
	/// save is wanted, being made or being written.
	/// </summary>
	private void SayWrittenSaves(bool tell = true)
	{
		List<string>? failed = null;
		while (_savesWriting.TryTakeFailure(out string line))
		{
			CDiagnostics.Warn(line);
			(failed ??= new List<string>()).Add(line);
		}
		if (failed is not null && tell)
		{
			TellSavesFailed(failed);
		}
		if (_notice is { Line.Length: > 0 } && !_heldAutosaves.Waiting && _savesWanted.Count == 0 && !_savingBeside
			&& !_savesWriting.Busy)
		{
			_notice.Line = "";
		}
	}

	/// <summary>The dialog that tells the player a save failed, while it stands.</summary>
	private CConfirmDialog? _saveFailedDialog;

	/// <summary>
	/// A save that could not be made or written told to the player, not only logged: the original's one-button dialog,
	/// <c>DefaultInfoDialog</c>, as the battle plans' window tells a plan not saved - its title the original's
	/// <c>SM_ALERT</c>, its text the original's own log line for each failure, the first line of it alone where a fault of
	/// this program's adds the rest. The original logs it and shows nothing, which leaves a player believing the game saved
	/// (<c>savegame.md</c>, section 11; <c>docs/compatibility.md</c>). A dialog still up is replaced, its lines kept.
	/// </summary>
	private void TellSavesFailed(List<string> lines)
	{
		if (_gui is null || _hud is null || !IsInsideTree())
		{
			return;
		}
		var text = new System.Text.StringBuilder();
		if (_saveFailedDialog is { IsOpen: true } standing)
		{
			text.Append(_saveFailedShown);
			standing.Close();
		}
		foreach (string line in lines)
		{
			int end = line.IndexOf('\n');
			text.Append(text.Length > 0 ? "\n" : "").Append(end < 0 ? line : line[..end].TrimEnd());
		}
		_saveFailedShown = text.ToString();
		_saveFailedDialog = CConfirmDialog.Open(_hud, _gui, "DefaultInfoDialog", _gui.Localisation.Localise("SM_ALERT"),
			_saveFailedShown);
	}

	/// <summary>The text of <see cref="_saveFailedDialog"/>, to keep where another failure replaces it.</summary>
	private string _saveFailedShown = "";

	private CMinimapView? _minimap;
	private CMessageLogView? _modeButtons;
	private int _shownModeButton = -1;
	private long _diplomacyColoured;
	private long _diplomacyFigure;
	private long _diplomacyAskedAt = -1;
	private long _navalMissions;
	private bool _fogOfWarShown = true;

	/// <summary>
	/// The mode each map mode button sets, by its number from one (<c>docs/mechanics/minimap.md</c>, section 4).
	/// </summary>
	private static CMapView.MapMode? ModeOfButton(int button) => button switch
	{
		1 => CMapView.MapMode.Terrain,
		2 => CMapView.MapMode.Political,
		3 => CMapView.MapMode.Weather,
		4 => CMapView.MapMode.Intel,
		5 => CMapView.MapMode.Revolt,
		6 => CMapView.MapMode.Diplomatic,
		7 => CMapView.MapMode.Region,
		8 => CMapView.MapMode.Supply,
		9 => CMapView.MapMode.Infrastructure,
		10 => CMapView.MapMode.VictoryPoints,
		11 => CMapView.MapMode.Theatre,
		12 => CMapView.MapMode.Strength,
		13 => CMapView.MapMode.Resources,
		14 => CMapView.MapMode.SimplifiedTerrain,
		15 => CMapView.MapMode.Air,
		16 => CMapView.MapMode.Naval,
		_ => null,
	};

	/// <summary>The button that is down in a mode: of the convoy map mode the Naval one, whose list it is in.</summary>
	private static int MapModeButton(CMapView.MapMode mode)
	{
		if (mode == CMapView.MapMode.Convoy)
		{
			mode = CMapView.MapMode.Naval;
		}
		for (int button = 1; button <= Interface.Map.CMapModeButtons.Count; button++)
		{
			if (ModeOfButton(button) == mode)
			{
				return button;
			}
		}
		return 0;
	}

	private CCustomMapModes? _customMapModes;
	private CNativePages? _nativePages;

	/// <summary>Whether the country screen a native page names as its host is open, by the name the page gives it.</summary>
	/// <summary>A country screen by its name, as a page's host names it - a mod's own screen by its own name; null for any other.</summary>
	private CCountryView? ScreenNamed(string host) => host.ToLowerInvariant() switch
	{
		"production" => _production,
		"technology" => _technology,
		"diplomacy" => _diplomacy,
		"politics" => _politics,
		"intelligence" => _espionage,
		"theatres" => _theatres,
		_ => _modScreens.FirstOrDefault(view => view.ScreenName.Equals(host, System.StringComparison.OrdinalIgnoreCase)),
	};

	/// <summary>What an offer's popup is put aside for: the country screen that is open, the Statistics, the strategic warfare or a page's own window.</summary>
	private object? ScreenUp()
	{
		foreach (CCountryView? screen in AllScreens)
		{
			if (screen is { IsOpen: true })
			{
				return screen;
			}
		}
		return _statistics?.IsOpen == true ? _statistics : _warfare?.IsOpen == true ? _warfare : _nativePages?.OwnWindowOpen == true ? _nativePages : null;
	}

	/// <summary>Whether one of them is open, whichever: a declaration's <c>screen_open = any</c>, asked each frame.</summary>
	private bool AnyScreenOpen()
	{
		IReadOnlyList<CCountryView?> screens = AllScreens;
		for (int i = 0; i < screens.Count; i++)
		{
			if (screens[i] is { IsOpen: true })
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>The six country screens and a mod's own (nativepages.md, section 8), each a screen in all the ways a screen is.</summary>
	private IReadOnlyList<CCountryView?> AllScreens
	{
		get
		{
			// One list kept, made again only where a screen has changed: asked every frame.
			int count = 6 + _modScreens.Count;
			if (_allScreens.Length != count || !ReferenceEquals(_allScreens[0], _production) || !ReferenceEquals(_allScreens[1], _technology)
				|| !ReferenceEquals(_allScreens[2], _diplomacy) || !ReferenceEquals(_allScreens[3], _politics)
				|| !ReferenceEquals(_allScreens[4], _espionage) || !ReferenceEquals(_allScreens[5], _theatres)
				|| !ModScreensKept())
			{
				_allScreens = new CCountryView?[count];
				_allScreens[0] = _production;
				_allScreens[1] = _technology;
				_allScreens[2] = _diplomacy;
				_allScreens[3] = _politics;
				_allScreens[4] = _espionage;
				_allScreens[5] = _theatres;
				for (int i = 0; i < _modScreens.Count; i++)
				{
					_allScreens[6 + i] = _modScreens[i];
				}
			}
			return _allScreens;
		}
	}

	private CCountryView?[] _allScreens = System.Array.Empty<CCountryView?>();

	/// <summary>Whether the list kept holds the mod's screens as they are, in their order.</summary>
	private bool ModScreensKept()
	{
		for (int i = 0; i < _modScreens.Count; i++)
		{
			if (!ReferenceEquals(_allScreens[6 + i], _modScreens[i]))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>A mod's own screens: one for each native page that names a <c>screen</c>.</summary>
	private readonly System.Collections.Generic.List<CModScreenView> _modScreens = new();

	private bool ModScreenOpen
	{
		get
		{
			foreach (CModScreenView view in _modScreens)
			{
				if (view.IsOpen)
				{
					return true;
				}
			}
			return false;
		}
	}

	/// <summary>Where a docked page's window goes: its host's window - the top bar for <c>hud</c> - where its declaration places it.</summary>
	private Gui.CGuiWindow? DockIn(string host, string window)
	{
		return host.Equals(CNativePages.HudHost, System.StringComparison.OrdinalIgnoreCase)
			? _topBar?.DockFor(window)
			: ScreenNamed(host)?.DockFor(window);
	}

	/// <summary>A country screen opened by its name, as its tab opens it; nothing where it is open. False for no such screen.</summary>
	private bool OpenScreenNamed(string name)
	{
		if (ScreenNamed(name) is not { } view)
		{
			return false;
		}
		if (!view.IsOpen)
		{
			Toggle(view);
		}
		return true;
	}

	private bool HostScreenOpen(string host)
	{
		CCountryView? view = ScreenNamed(host);
		// A window a unit is ordered from stands over the production screen: what a page put on that screen goes
		// with it, as if the screen were shut.
		return view is { IsOpen: true } && !(view == _production && _production?.BuilderOpen == true);
	}

	/// <summary>
	/// Whether a window of the host screen's own stands over part of it - the production screen's convoy windows and
	/// its confirm dialog, the technology screen's panel for one technology where a mod lays it over the screen: a page's opener, which is drawn over the screen, is put away while one is up, and comes back
	/// with the page's window as it was.
	/// </summary>
	private bool HostScreenCovered(string host)
	{
		return host.Equals("production", System.StringComparison.OrdinalIgnoreCase) && _production is { IsOpen: true, DialogOpen: true }
			|| host.Equals("technology", System.StringComparison.OrdinalIgnoreCase) && _technology is { IsOpen: true, PanelOver: true };
	}

	/// <summary>A map mode button pressed: its mode set, as the game has it - a custom source goes.</summary>
	private void ChooseMapMode(int button)
	{
		_customMapModes?.CloseList();
		_mapView.ClearCustom();
		if (ModeOfButton(button) is { } mode)
		{
			// A mode chosen clicks unless it is already on (sound.md, section 7).
			if (_mapView.Mode != mode)
			{
				Sounds?.PlayUnlessPlaying("click");
			}
			_mapView.Mode = mode;
		}
	}

	/// <summary>What a frame does after the game's hours: the counters, the map's colours and the province shown.</summary>
	private void ProcessAfterHours()
	{
		if (_unitsReadFailed is { } failed)
		{
			_unitsReadFailed = null;
			GD.PushError($"map: the counters could not be read beside the frame, so the frame works them out: {failed}");
		}
		// The outliner steps aside while a country screen is up (outliner.md, section 1), and the minimap is hidden
		// (minimap.md, section 1).
		bool covered = AllScreens
			.Any(view => view is { IsOpen: true });
		_outliner?.SetCovered(covered && Backdrop is null);
		if (_minimap is not null)
		{
			_minimap.Visible = !covered || Backdrop is not null;
			_minimap.SetHour(State.Hour);
		}
		// The button of the map's mode down, whoever set it (minimap.md, section 4) - but in one of the game's own modes,
		// which no button has, the last pressed stays down, as the original presses none entering them.
		int button = MapModeButton(_mapView.Mode);
		if (button != _shownModeButton && !_mapView.InOwnMode)
		{
			_shownModeButton = button;
			_modeButtons?.ShowModeButton(button);
		}
		// And the supply mode's greyed in the Arcade game mode, each frame as the original's is.
		_modeButtons?.GreyModeButtons(State.GamePlay);

		// The counters are worked out again when a day has gone by, a unit of the
		// player's has been placed or ordered, or an hour has gone by with a unit on the
		// march - and once a frame at most.
		int waiting = Player?.Deployments.Count ?? 0;
		// And whenever a command has run, paused or not: a unit renamed, reorganised, merged or split changes its counter at
		// once in the original, not at the next hour (mapunits.md, section 3).
		if (_simulation.Executed != _executedSeen)
		{
			_executedSeen = _simulation.Executed;
			_unitsMoved = true;
		}
		// The weather's pictures follow the hour; its colours do not (weather.md, section 6) - but an enhanced game's
		// figures of it do (custommapmodes.md, section 9).
		if (_hourPassed)
		{
			_mapView.Counters?.RefreshWeather();
			_mapView.HourPassed();
		}
		if (_ordered || _hourPassed)
		{
			// The hour a unit arrives it is on the march no longer, and that hour is the
			// one its counter has to change province in: so whether one was moving before
			// counts as much as whether one is now.
			// A battle wears its units down hour by hour, and its last hour sends them
			// away: so a battle counts as movement does.
			// And a unit that is given a way and gets to its end inside one hour is on the
			// march neither before nor after it: so where every unit is counts too.
			bool moving = AnyUnitMoving() || State.Combats.Count > 0;
			long whereabouts = Whereabouts();
			if (_ordered || moving || _wasMoving || whereabouts != _whereabouts)
			{
				_unitsMoved = true;
			}
			_wasMoving = moving;
			_whereabouts = whereabouts;
		}
		_ordered = false;
		_hourPassed = false;
		// The map is coloured by who holds what, so it is coloured again when that changes.
		// The resources, region, simplified terrain and naval modes are not: the original colours those only as they are
		// chosen (mapmodes.md, section 1).
		CMapView.MapMode mode = _mapView.Mode;
		bool chosenOnly = mode is CMapView.MapMode.Resources or CMapView.MapMode.Region
			or CMapView.MapMode.SimplifiedTerrain or CMapView.MapMode.Naval;
		if (State.ControlChanges != _controlChanges)
		{
			_controlChanges = State.ControlChanges;
			if (!chosenOnly)
			{
				_mapView.RefreshColours();
			}
			_unitsMoved = true;
		}
		// The modes the original's refresh follows diplomacy for: again when a war, an alliance, a pact, military access or
		// a faction changes. The supply mode among them - an alliance or a faction changes what the player knows of its
		// friends' land, which its colours ask (supplymap.md, section 2).
		if (mode is CMapView.MapMode.Political or CMapView.MapMode.Diplomatic or CMapView.MapMode.Intel
			or CMapView.MapMode.Theatre or CMapView.MapMode.Infrastructure or CMapView.MapMode.VictoryPoints
			or CMapView.MapMode.Strength or CMapView.MapMode.Supply or CMapView.MapMode.Convoy)
		{
			// The figure walks every country beside every other: asked where a command has run since, and not each frame.
			if (_diplomacyAskedAt != _simulation.Executed)
			{
				_diplomacyAskedAt = _simulation.Executed;
				_diplomacyFigure = CMapModeTriggers.DiplomacyFigure(State);
			}
			if (_diplomacyFigure != _diplomacyColoured)
			{
				_diplomacyColoured = _diplomacyFigure;
				_mapView.RefreshColours();
			}
		}
		// The naval mode's, when one of the player's patrols, raids or escorts starts or goes.
		if (mode == CMapView.MapMode.Naval)
		{
			long naval = CNavalMapColours.Figure(State, _mapView.Subject);
			if (naval != _navalMissions)
			{
				_navalMissions = naval;
				_mapView.RefreshColours();
			}
		}
		// The fog of war turned off or on: what everyone knows is made again with it, so the map and its counters follow.
		if (State.FogOfWar != _fogOfWarShown)
		{
			_fogOfWarShown = State.FogOfWar;
			_mapView.RefreshColours();
			_unitsMoved = true;
		}
		// The supply map mode is coloured by the day's carrying, so again each day.
		long day = State.TotalHours / CGameState.HoursPerDay;
		if (day != _dayColoured)
		{
			_dayColoured = day;
			// And the revolt map mode by the day's revolt risk (ours: when the original colours it again was not read), and the
			// intel mode by the day's intelligence (ours: the original follows the edge of what the player's units see, by a
			// pass whose caller was not found - mapmodes.md, section 9).
			// And the air mode each day too under an enhanced game's fix fresh_screens, where the original's colours are
			// made only as a fighter order starts or goes (airmap.md, oddity 1).
			if (_mapView.Mode is CMapView.MapMode.Supply or CMapView.MapMode.Revolt or CMapView.MapMode.Intel
				|| (_mapView.Mode == CMapView.MapMode.Air && State.Rules.Has(Sim.Rules.EFix.FreshScreens)))
			{
				_mapView.RefreshColours();
			}
			// The air and naval map modes' rings, pictures and icons are made again each day.
			_mapView.RefreshModeIcons();
			// And the country names' factions, which no change of hands marks.
			_mapView.RefreshNames();
			// And the counters and buildings by the day's intelligence, which decides what of each the player sees
			// (mapunits.md, section 3): below, once, where they were worked out twice in the frame a day turned.
			_unitsMoved = true;
		}
		// Its colours, when one of the player's fighter missions has started or gone.
		if (_mapView.Mode == CMapView.MapMode.Air)
		{
			long missions = CAirMapColours.Figure(State, _mapView.Subject);
			if (missions != _airMissions)
			{
				_airMissions = missions;
				_mapView.RefreshColours();
			}
		}
		// With show_unit_names off a near counter carries its leader's name, and the original writes it again the moment a
		// leader is put on or taken off (mapunits.md, section 2): so a change of leader counts, paused or not.
		// The figure walks every unit of the game: it is worked out only where a command has run since it last was - an hour
		// is one - as nothing else changes a leader (docs/performance.md, section 14).
		if (_mapView.Counters is { ShowUnitNames: false }
			&& (_simulation.Executed != _leadersExecuted || !ReferenceEquals(State, _leadersState)))
		{
			_leadersExecuted = _simulation.Executed;
			_leadersState = State;
			long leaders = Leaders();
			if (leaders != _leaders)
			{
				_leaders = leaders;
				_unitsMoved = true;
			}
		}
		if (_unitsMoved || waiting != _waiting)
		{
			_unitsMoved = false;
			_waiting = waiting;
			// From what was read beside the frame after the hours, where nothing has run since (CMapUnitsRead.Fits).
			_mapView.Counters?.Refresh(_unitsRead, _simulation.Executed);
			ShowProvince(_shownProvince);
		}
		_unitsRead = null;
	}

	/// <summary>
	/// The counters and buildings read on the hours' own thread after the last hours beside the frame, for the frame that
	/// collects them to take rather than work out (<see cref="CSimulation.AfterHoursBeside"/>); null once taken or passed by.
	/// </summary>
	private CMapUnitsRead? _unitsRead;

	/// <summary>What went wrong reading them beside the frame, said on this thread; null where nothing did.</summary>
	private string? _unitsReadFailed;

	/// <summary>
	/// On the hours' own thread, after the hours and before they are collected: the counters and buildings read for the
	/// frame. It reads only the game and the counters' own settings, touching nothing of the engine's; what it throws is
	/// kept and said by the frame, which then works them out itself.
	/// </summary>
	private void ReadAfterHours()
	{
		_unitsRead = null;
		// --hash's figure after an hour that turned the day, for the midnight's line the frame prints as the day is told.
		if (_hashEachDay && State.Hour == 0 && _dayHash?.Hours != State.TotalHours)
		{
			try
			{
				_dayHash = (State.TotalHours, _simulation.Executed, CStateHash.Of(State));
			}
			catch (System.Exception)
			{
				// Worked out by the frame instead, where what it throws is thrown as it always was.
				_dayHash = null;
			}
		}
		if (_mapView.Counters is not { } counters)
		{
			return;
		}
		try
		{
			_unitsRead = counters.ReadUnits(_simulation.Executed);
		}
		catch (System.Exception failed)
		{
			_unitsReadFailed = failed.ToString();
		}
	}

	/// <summary>Whether <c>--hash</c> asks for the game's hash each midnight.</summary>
	private bool _hashEachDay;

	/// <summary>
	/// The hash worked out on the hours' own thread after an hour that turned the day, with the hour and how many commands
	/// had run: null where none is kept.
	/// </summary>
	private (long Hours, long Executed, ulong[] Parts)? _dayHash;

	/// <summary>
	/// The game's hash for <c>--hash</c>'s line: the one worked out after the hours where nothing has run since - the same
	/// game, so the same hash - and otherwise worked out now, as it always was (docs/performance.md, section 24).
	/// </summary>
	private ulong[] DayHash()
	{
		if (_dayHash is { } kept && kept.Hours == State.TotalHours && kept.Executed == _simulation.Executed)
		{
			return kept.Parts;
		}
		return CStateHash.Of(State);
	}

	private long _leaders;

	/// <summary>How many commands had run, and in which game, when <see cref="Leaders"/> was last worked out.</summary>
	private long _leadersExecuted = -1;
	private CGameState? _leadersState;

	/// <summary>How many commands had run when the counters last looked (<c>CSimulation.Executed</c>).</summary>
	private long _executedSeen;

	/// <summary>A figure that changes when any unit has another leader than it had.</summary>
	private long Leaders()
	{
		long figure = 17;
		foreach (CCountry country in State.Countries)
		{
			foreach (CUnit unit in country.AllUnits())
			{
				figure = unchecked(figure * 31 + unit.Id * 7919L + (unit.Leader?.Id ?? 0));
			}
		}
		return figure;
	}

	/// <summary>A figure that changes when any unit is in another province than it was.</summary>
	private long Whereabouts()
	{
		long figure = 17;
		foreach (CCountry country in State.Countries)
		{
			foreach (CUnit unit in country.AllUnits())
			{
				figure = unchecked(figure * 31 + unit.Id * 7919L + unit.Location);
			}
		}
		return figure;
	}

	private bool AnyUnitMoving()
	{
		foreach (CCountry country in State.Countries)
		{
			foreach (CUnit unit in country.AllUnits())
			{
				if (unit.IsMoving)
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// A right click on the map with units selected: each is given it in turn, in the order selected. A fleet or an
	/// air unit that would bring the orders window up finds it up already for the first and does nothing, so without
	/// Shift several fleets move nobody and several air units never do - but one in a battle is still sent straight
	/// there, wherever it comes in the selection (selection.md, section 3).
	/// </summary>
	private void OrderUnits(IReadOnlyList<CUnit> units, int province, bool append)
	{
		if (Player is null)
		{
			return;
		}
		// While a window of orders is up the click is the window's: the air one aims or
		// moves its area with it, the naval one does nothing.
		if (_orders is { IsOpen: true })
		{
			_orders.MapRightClick(province, append);
			return;
		}
		foreach (CUnit unit in units)
		{
			OrderUnit(unit, province, append);
		}
	}

	/// <summary>
	/// The orders window brought up for a unit - nothing where the click has brought it up already for a unit before
	/// this one, as the original's <c>CInGameIdler::OpenOrdersView</c> does nothing where a window of that kind is up
	/// (selection.md, section 3).
	/// </summary>
	private void OpenOrders(CUnit unit, int province)
	{
		if (_orders is { IsOpen: false })
		{
			_orders.Open(unit, province);
		}
	}

	/// <summary>
	/// The right click for one unit. Only the player's own units take it. Sent to where it already stands a unit is
	/// halted - unless the order is to be added to a path it has, when it is one more leg of that.
	/// </summary>
	private void OrderUnit(CUnit unit, int province, bool append)
	{
		if (Player is null || unit.Owner != Player.Tag)
		{
			return;
		}
		int unitId = unit.Id;
		CCommand command;
		// A unit in a battle is never added to (movement.md, section 1).
		if (unit.IsFighting)
		{
			append = false;
		}
		// A unit with no brigades and one falling back take no order at all, not even the halt that would end the retreat
		// (movement.md, section 1).
		if (unit.SubUnits.Count == 0 || unit.IsRetreating)
		{
			return;
		}
		// A headquarters' own agent takes the click for its plan; a unit under an agent above it takes no order at all
		// (mapunits.md, section 12).
		if (CPlanRowsText.AgentAboveItsOwn(unit))
		{
			return;
		}
		if (CMovementRules.IsLandUnit(unit) && unit.Kind != EUnitKind.Division && unit.Plan.Active)
		{
			if (!append)
			{
				_simulation.Post(new CTogglePlanObjectiveCommand(Player.Tag, unitId, province));
			}
			else if (CRouteFinder.Find(State, Player, unit, unit.Location, province) is { } route)
			{
				_simulation.Post(new CSetPlanAxisCommand(Player.Tag, unitId, route, new List<int>()));
			}
			else
			{
				// An axis with no way to it: the original's click ends there, unheard and unmarked (movement.md, section 7).
				return;
			}
			Sounds?.PlayUnlessPlaying(CSelectionSounds.Moved(unit));
			_mapView.ShowOrderMark(unit, province, legal: true);
			return;
		}
		if (unit.Kind == EUnitKind.Air)
		{
			// An air unit in no battle is asked what it is to do there, Shift or not; one in a battle is sent straight
			// there, marked sent with nothing asked. Either sounds its move (fleetsandair.md, section 4; sound.md, section 7).
			if (!unit.IsFighting)
			{
				OpenOrders(unit, province);
			}
			else
			{
				_mapView.ShowOrderMark(unit, province, legal: true);
				_simulation.Post(new CMoveUnitCommand(Player.Tag, unitId, province, append));
				_ordered = true;
			}
			Sounds?.PlayUnlessPlaying(CSelectionSounds.Moved(unit));
			return;
		}
		// A land unit with Ctrl held is asked too, in the land window (landorders.md, section 1).
		if (CMovementRules.IsLandUnit(unit) && Input.IsKeyPressed(Key.Ctrl))
		{
			OpenOrders(unit, province);
			return;
		}
		if (unit.Kind == EUnitKind.Navy)
		{
			// A fleet where it is, while under way, halts. Otherwise a plain click asks
			// what it is to do there, and one with shift sends it straight there.
			bool connected = CMovementRules.SeaConnected(State, Player, State.Province(province), CMovementRules.OwnSea(State, unit));
			if (unit.IsMoving && province == unit.Location)
			{
				command = new CCancelMovementCommand(Player.Tag, unitId);
			}
			else if (!connected && (append || unit.IsFighting
				|| !CTransportText.OpensOrdersOnCoast(State, Player, unit, State.Province(province))))
			{
				// Where the sea does not reach, refused before anything else - the window coming up only for a coast what the
				// fleet carries may land on, without shift and out of a battle (transport.md, section 12): marked and erring,
				// its move unheard (movement.md, section 7).
				GD.Print($"{unit.Name} cannot reach {State.Province(province).Name} by sea.");
				_mapView.ShowOrderMark(unit, province, legal: false);
				Sounds?.PlayUnlessPlaying(CSelectionSounds.Refused);
				return;
			}
			else if (!append && !unit.IsFighting)
			{
				OpenOrders(unit, province);
				return;
			}
			else
			{
				// With shift, or out of a battle, it is simply sent - and a fleet in a
				// battle then counts four hours before it goes. Its move sounds before its range is asked.
				command = new CMoveUnitCommand(Player.Tag, unitId, province, append);
				Sounds?.PlayUnlessPlaying(CSelectionSounds.Moved(unit));
			}
		}
		else
		{
			command = province == unit.Location && (!append || !unit.IsMoving)
				? new CCancelMovementCommand(Player.Tag, unitId)
				: new CMoveUnitCommand(Player.Tag, unitId, province, append);
		}
		bool land = unit.Kind != EUnitKind.Navy;
		// A land unit's click asks the original's whole test of where it may be sent, a unit in a battle sent only where it
		// may fall back among it; the command asks less (movement.md, section 1).
		bool refused = land && command is CMoveUnitCommand
			&& !CMovementRules.MayMoveTo(State, Player, unit, State.Province(province));
		if (refused || !command.MayExecute(State))
		{
			GD.Print($"{unit.Name} may not go to {State.Province(province).Name}.");
			// A land unit refused errs; a fleet has sounded its move already. Either is marked refused (movement.md,
			// section 7).
			if (command is CMoveUnitCommand)
			{
				_mapView.ShowOrderMark(unit, province, legal: false);
			}
			if (land)
			{
				Sounds?.PlayUnlessPlaying(CSelectionSounds.Refused);
			}
			return;
		}
		// A land unit halted where it stands is silent and unmarked; one sent sounds its move, and is marked sent.
		if (command is CMoveUnitCommand)
		{
			_mapView.ShowOrderMark(unit, province, legal: true);
			if (land)
			{
				Sounds?.PlayUnlessPlaying(CSelectionSounds.Moved(unit));
			}
		}
		_simulation.Post(command);
		_ordered = true;
	}

	/// <summary>Space or Pause stops and starts time; plus and minus change its speed.</summary>
	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is not InputEventKey { Pressed: true } key)
		{
			return;
		}
		// A held key repeats only the speed keys: the others are switches, which a repeat would flick on and off.
		if (key.Echo && key.Keycode is not (Key.KpAdd or Key.Plus or Key.Equal or Key.KpSubtract or Key.Minus))
		{
			return;
		}
		if (Debug.CDebugMenu.IsMenuKey(key))
		{
			_debugMenu?.Toggle();
			return;
		}
		// The AI debugger on Shift and 5, once --aidebug or the console has made it (docs/aidebug.md, section 1).
		if (_aiDebug is not null && Debug.AiDebug.CAiDebugWindow.IsWindowKey(key))
		{
			_aiDebug.Toggle();
			return;
		}
		if (_console is not null && CConsoleView.IsConsoleKey(key))
		{
			_console.Toggle();
			return;
		}
		// An enhanced game's window of the mod's own pages, on the key the player chose for it - Insert until he
		// chooses another - before the game's own keys, so that a key of theirs given to it is its own
		// (modwindows.md, sections 5 and 6.4).
		if (_modWindowsView is { } modWindows && key.Keycode == modWindows.ToggleKey)
		{
			modWindows.Toggle();
			return;
		}
		// The game stands still behind the end-of-game screen until Exit (endgame.md, section 3): no key starts the clock
		// or opens a screen of the game under it.
		if (_endGame is not null)
		{
			return;
		}
		switch (key.Keycode)
		{
			case Key.Space or Key.Pause:
				_simulation.Pace.TogglePause();
				break;
			case Key.Escape:
				// What nothing took first - the map lets a selection go on the first, a shown button with the shortcut
				// takes its own - shuts the Wiki or the mod window where one is shown though it was not clicked last
				// (the user's word; wiki.md, section 5), and else opens the in-game menu, or closes it
				// (ingamemenu.md, section 1).
				if (!HideAWindow())
				{
					_menu?.Toggle();
				}
				break;
			case Key.KpAdd or Key.Plus or Key.Equal:
				// A change of speed clicks, by key as by button (sound.md, section 7).
				if (_simulation.Pace.ChangeSpeed(1))
				{
					Sounds?.PlayUnlessPlaying("click");
				}
				break;
			case Key.KpSubtract or Key.Minus:
				if (_simulation.Pace.ChangeSpeed(-1))
				{
					Sounds?.PlayUnlessPlaying("click");
				}
				break;
			case Key.Home:
				// The map to the player's acting capital, at the height it stands at (selection.md, section 7).
				if (Player is { ActingCapital: > 0 } home)
				{
					_mapView.CentreOn(home.ActingCapital);
				}
				break;
			case Key.H:
				// The original's key for its render_hierarchy setting.
				if (_mapView.Counters is { } counters)
				{
					counters.HierarchyShown = !counters.HierarchyShown;
				}
				break;
			default:
				return;
		}
	}

	/// <summary>
	/// The Wiki or the mod window hidden, whichever is shown - both, the one that had the focus later, which stands in
	/// front: one an Escape. Answers whether one was.
	/// </summary>
	private bool HideAWindow()
	{
		CWikiWindow? wiki = _wikiView is { IsShown: true } shownWiki ? shownWiki : null;
		CModWindows? mod = _modWindowsView is { IsShown: true } shownMod ? shownMod : null;
		if (wiki is not null && (mod is null || wiki.FocusedFrame >= mod.FocusedFrame))
		{
			wiki.Hide();
			return true;
		}
		if (mod is not null)
		{
			mod.Hide();
			return true;
		}
		return false;
	}

	/// <summary>
	/// Whether a script drives this run - <c>--click=</c> or <c>--screenshot=</c> - whose pointer lies wherever it was
	/// left: the map's scrolling at the screen's edge is off in it, in the lobby and in a game.
	/// </summary>
	internal static bool IsScriptedRun()
	{
		return UserArguments().Any(argument => argument.StartsWith("--click=") || argument.StartsWith("--screenshot="));
	}

	/// <summary>
	/// The switches given after <c>--</c> on the command line, one each. A launch that
	/// asks for them in one box hands all of them over as a single argument, so an
	/// argument is cut wherever a space is followed by <c>--</c> - and nowhere else,
	/// which leaves a path with a space in it whole.
	/// </summary>
	internal static IEnumerable<string> UserArguments()
	{
		foreach (string argument in OS.GetCmdlineUserArgs())
		{
			foreach (string one in System.Text.RegularExpressions.Regex.Split(argument.Trim(), @"\s+(?=--)"))
			{
				if (one.Length > 0)
				{
					yield return WithFullPath(one);
				}
			}
		}
	}

	/// <summary>The switches whose value is a file, which a relative path names in the folder the game was started in.</summary>
	private static readonly string[] PathSwitches = { "--screenshot=", "--loadingshot=", "--record=", "--replay=", "--load=" };

	/// <summary>
	/// The folder the game was started in, kept before the working folder is made the install's (<c>Main</c>;
	/// docs/mechanics/mods.md, section 6), or null while it has not been changed.
	/// </summary>
	internal static string? LaunchFolder { get; set; }

	/// <summary>A path switch's relative value made whole against the folder the game was started in.</summary>
	private static string WithFullPath(string argument)
	{
		foreach (string name in PathSwitches)
		{
			if (LaunchFolder is not null && argument.StartsWith(name, System.StringComparison.Ordinal) && argument.Length > name.Length)
			{
				string value = argument[name.Length..];
				return System.IO.Path.IsPathRooted(value) ? argument : name + System.IO.Path.GetFullPath(value, LaunchFolder);
			}
		}
		return argument;
	}

	/// <summary>
	/// The frame's hours, but where a replay reaches the end of its recording: the clock is stopped there for good and
	/// that is said, the hour it ended in being left part run (docs/replay.md, section 6).
	/// </summary>
	/// <summary>Real time owed to the clock since hours were last started: a frame's, or every frame's an hour ran beside.</summary>
	private double _owedSeconds;

	/// <summary>Whether what runs beside the frame is the Wiki making a page (<see cref="CSimulation.BeginReading"/>), whose time the clock is not owed.</summary>
	private bool _readingBeside;

	/// <summary>
	/// After a frame is drawn, with nothing running and the replay not run out: the hours the time owed makes due started
	/// beside the frames that follow (<see cref="CSimulation.BeginAdvance"/>) - drawn first, so that nothing drawing this
	/// frame reads the game while they run - or, with none due, the orders queued drained beside those frames the same way.
	/// A page the Wiki wants made goes first, in the hours' place (<see cref="CSimulation.BeginReading"/>).
	/// </summary>
	private void StartHours()
	{
		if (_simulation.IsBusy || !IsInsideTree())
		{
			return;
		}
		// An autosave decided on waits for the frame just drawn, which shows its notice, and no hour runs meanwhile. Then it,
		// and a save the menu asked for, are made one at a time beside the frames that follow in the hours' place, before
		// any page or hour (docs/mechanics/savegame.md, section 11).
		bool autosaveTaken = false;
		if (_heldAutosaves.Waiting)
		{
			_heldAutosaves.FrameDrawn();
			autosaveTaken = TakeHeldAutosaves(shownOrNot: false);
		}
		if (_savesWanted.TryTake(out var wanted))
		{
			// The frame's thread wrote an autosave at the start of the frame after its notice's, that frame's time owed; the
			// menu's save it wrote as the click was handled, before the frame's own time was counted (ProcessFrame).
			_saveFramesOwed = autosaveTaken ? 1 : 0;
			BeginSaving(wanted);
			return;
		}
		// A page the Wiki wants made is made beside the frames that follow in the hours' place, the game held for it as for
		// them, and no hour starts until it is collected (docs/mechanics/tick.md, section 2) - in a replay run out too, and
		// not while another game is being loaded in this one's place.
		if (Net is not { Loading: true } && _wikiView?.TakeMaking() is { } making)
		{
			_readingBeside = true;
			_simulation.BeginReading(making);
			return;
		}
		if (_replayEnded)
		{
			return;
		}
		// A video the Wiki makes holds the clock: no hour and no order runs, and a player's resume is taken back, until it is
		// done or cancelled (docs/mechanics/video.md, section 8). Only in a game of one machine, as the dialog makes one only
		// there: between machines a client's hours are the host's, and a host's pause would stop every player's.
		if (Net is null && _wikiView?.HoldsClock == true)
		{
			_owedSeconds = 0;
			_simulation.Pace.Pause();
			return;
		}
		// A client's hours are the host's, started as they have come; and a game another is being loaded in place of runs none.
		if (Net is { IsHost: false } or { Loading: true })
		{
			if (Net is { Loading: false })
			{
				Net.StartHours();
			}
			return;
		}
		double owed = _owedSeconds;
		_owedSeconds = 0;
		var startStart = Debug.CFrameSections.Start();
		UnlessTheReplayEnds(() => _simulation.BeginAdvance(owed));
		Debug.CFrameSections.Stop(StartSection, startStart);
	}

	/// <summary>
	/// How the hours come, for what flows between them on the map (<see cref="Map.CUnitCounters.Hours"/>): of the clock alone,
	/// the time of the frames since hours last started counted in.
	/// </summary>
	private (Interface.Map.EHourPace, bool, float) HoursNow()
	{
		CClock clock = _simulation.Clock;
		bool stands = clock.Paused || _replayEnded || _overAsCollected;
		return Net is { IsHost: false }
			? (Interface.Map.EHourPace.Follows, false, 0f)
			: (clock.IsTopSpeed ? Interface.Map.EHourPace.Bursts : Interface.Map.EHourPace.Timed, stands, (float)System.Math.Max(clock.SecondsUntilDue - _owedSeconds, 0));
	}

	/// <summary>The hours started after the frame is drawn - and, with none due, the queue drained (docs/performance.md, section 15).</summary>
	private static readonly int StartSection = Debug.CFrameSections.Register("start hours");

	/// <summary>
	/// The hours run beside the frame collected where they are done - with <paramref name="finish"/>, waited for - and how
	/// many there were. Collected always, a run-out replay's last ones among them: until it is, nothing reads the game.
	/// </summary>
	private int CollectHours(bool finish)
	{
		try
		{
			return finish ? _simulation.Finish() : _simulation.Collect();
		}
		catch (CReplayEndedException ended)
		{
			if (!_replayEnded)
			{
				ReplayRanOut(ended);
			}
			return 0;
		}
		catch (CReplayStoppedException stopped)
		{
			ReplayStopped(stopped);
			return 0;
		}
	}

	/// <summary>
	/// Whether the game is the hours' running beside the frame, or the Wiki's making a page in their place: nothing may
	/// read it until they are collected.
	/// </summary>
	public bool GameBusy => _simulation?.IsBusy == true;

	/// <summary>
	/// The AI debugger, made the first time it is asked for: a child of the session, its writing a child of the map
	/// (docs/aidebug.md). Between machines only the host keeps the AI's state.
	/// </summary>
	private Debug.AiDebug.CAiDebugWindow AiDebugWindow()
	{
		if (_aiDebug is null)
		{
			_aiDebug = new Debug.AiDebug.CAiDebugWindow();
			_aiDebug.Setup(() => State, () => GameBusy, _mapView, Map, Net is null || Net.IsHost);
			AddChild(_aiDebug);
		}
		return _aiDebug;
	}

	/// <summary>
	/// The interface held while hours run beside the frame: the screens, the HUD and the tooltips keep what they last
	/// showed and do nothing, and the map moves its camera and reads nothing of the game. Let go once they are collected.
	/// </summary>
	private void HoldInterface(bool held)
	{
		if (held == _interfaceHeld)
		{
			return;
		}
		_interfaceHeld = held;
		ProcessModeEnum mode = held ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;
		if (_hud is not null)
		{
			_hud.ProcessMode = mode;
		}
		if (_tooltips is not null)
		{
			_tooltips.ProcessMode = mode;
		}
		_mapView.GameBusy = held;
		Gui.CGuiWindow.HoldCalls(held);
	}

	private bool _interfaceHeld;

	/// <summary>What was pressed or typed while hours ran beside the frame, in its order: given to the interface once they are collected.</summary>
	private readonly List<(InputEvent Event, CUnit? Under)> _heldInput = new();

	/// <summary>
	/// While hours run beside the frame, every event but those that only move the camera - the pointer moving, the wheel
	/// over the map, the middle button, a press on the minimap - is held, and given out again in its order once they are collected: what it
	/// would do asks the game.
	/// </summary>
	public override void _Input(InputEvent @event)
	{
		if (!GameBusy || MovesOnlyTheCamera(@event))
		{
			// A press given to the interface has its release there too, whatever became of the one before it.
			_minimapPress &= GameBusy;
			if (!GameBusy && WikiClick(@event))
			{
				GetViewport().SetInputAsHandled();
			}
			return;
		}
		GetViewport().SetInputAsHandled();
		if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, AltPressed: false } button)
		{
			// A press on the minimap moves the camera alone, as the player's own hand on the map: at once, its release with it.
			bool taken = button.Pressed ? _minimap?.PressWhileHeld(button) == true : _minimapPress;
			_minimapPress = button.Pressed && taken;
			if (taken)
			{
				return;
			}
		}
		if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Right } right)
		{
			// The right button may be a hand on the map, which moves the camera alone: at once. A click waits as any other.
			if (right.Pressed && GetViewport().GuiGetHoveredControl() is null)
			{
				_mapView.HandDown(right.Position);
			}
			else if (!right.Pressed && _mapView.HandUp())
			{
				return;
			}
		}
		_heldInput.Add((@event, _mapView.UnderClick(@event)));
	}

	/// <summary>The right button has begun to drag the map: where its press is held still for the hours to end, it is let go of.</summary>
	private void ForgetRightPress()
	{
		int last = _heldInput.FindLastIndex(held => held.Event is InputEventMouseButton { ButtonIndex: MouseButton.Right });
		if (last >= 0 && _heldInput[last].Event.IsPressed())
		{
			_heldInput.RemoveAt(last);
		}
	}

	/// <summary>Whether the left button went down on the minimap while hours ran: its coming up is nobody else's.</summary>
	private bool _minimapPress;

	/// <summary>Whether the left button went down with Alt on something the Wiki took: its coming up is the Wiki's too.</summary>
	private bool _wikiPress;

	/// <summary>
	/// An enhanced game's Alt and a left click on an element of the screens that marks a page (<see cref="CWikiClicks"/>):
	/// the Wiki opened there, and the press and its release kept from everything under it - nothing selected, ordered or
	/// pressed, the map given nothing. On an element that marks none it is the click it was; the map asks its own
	/// (<see cref="CMapView.WikiClicked"/>). A game with no Wiki takes nothing (wiki.md, section 1).
	/// </summary>
	private bool WikiClick(InputEvent @event)
	{
		if (_wikiView is null || @event is not InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
		{
			return false;
		}
		if (!button.Pressed)
		{
			bool taken = _wikiPress;
			_wikiPress = false;
			return taken;
		}
		// A release is taken only for the press just before it: one the window consumed - it opened under the pointer and
		// had the release for its own - leaves the flag set, and the next plain click's release would be kept from the
		// screens under it.
		_wikiPress = false;
		// The element under the pointer, where the press is: one held while hours ran is given out after the pointer may
		// have moved on, and then it is the click it was.
		Control? under = GetViewport().GuiGetHoveredControl();
		if (!button.AltPressed || under is null
			|| !new Rect2(Vector2.Zero, under.Size).HasPoint(under.GetGlobalTransformWithCanvas().AffineInverse() * button.Position)
			|| CWikiClicks.At(under) is not { } page)
		{
			return false;
		}
		_wikiPress = true;
		OpenWiki(page);
		return true;
	}

	/// <summary>
	/// The Wiki shown at a page - every Alt and click's one way in (wiki.md, section 1); nothing in a game with no Wiki.
	/// The page is made by the window once no hours run, so this reads nothing of the game.
	/// </summary>
	public bool OpenWiki(Interface.Wiki.CWikiAddress address)
	{
		if (_wikiView is null)
		{
			return false;
		}
		_wikiView.Show(address);
		return true;
	}

	private bool MovesOnlyTheCamera(InputEvent @event) => @event switch
	{
		InputEventMouseMotion => true,
		InputEventMouseButton { ButtonIndex: MouseButton.Middle } => true,
		// The wheel over the interface scrolls what it is over, which waits; over the map it zooms.
		InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } => GetViewport().GuiGetHoveredControl() is null,
		_ => false,
	};

	/// <summary>The held events given out, in their order, now that nothing runs beside the frame.</summary>
	private void ReplayHeldInput()
	{
		if (_heldInput.Count == 0)
		{
			return;
		}
		List<(InputEvent Event, CUnit? Under)> held = new(_heldInput);
		_heldInput.Clear();
		_mapView.GivesOutHeld = true;
		foreach ((InputEvent @event, CUnit? under) in held)
		{
			// A click for a counter is for the one that was under it, wherever it is by now (mapunits.md, section 13).
			_mapView.UnderHeldClick = under;
			GetViewport().PushInput(@event, true);
		}
		_mapView.UnderHeldClick = null;
		_mapView.GivesOutHeld = false;
	}

	/// <summary>
	/// Runs hours some way - a frame's, or a developer switch's - unless a replay has run out of its recording, and
	/// answers whether it may go on. Where it runs out, the clock is stopped for good and that is said.
	/// </summary>
	private bool UnlessTheReplayEnds(System.Action run)
	{
		if (_replayEnded)
		{
			return false;
		}
		try
		{
			run();
			return true;
		}
		catch (CReplayEndedException ended)
		{
			ReplayRanOut(ended);
			return false;
		}
		catch (CReplayStoppedException stopped)
		{
			ReplayStopped(stopped);
			return false;
		}
	}

	/// <summary>
	/// The playback's previous and next save, as the replay bar's buttons ask for them (docs/replay.md, section 18): -1 or
	/// +1, answered by whoever owns the playback's chain of recordings.
	/// </summary>
	public System.Action<int>? SeekSave { get; set; }

	/// <summary>A save chosen from the replay bar's list, by the number of its place (docs/replay.md, section 18).</summary>
	public System.Action<int>? SeekTo { get; set; }

	/// <summary>Where the previous and the next save would go, where the playback stands among its places, and when each stands.</summary>
	public System.Func<Interface.Screens.CReplaySeekView?>? SeekState { get; set; }

	/// <summary>Told where the playback has come to the save it was asked to stop at.</summary>
	public System.Action? SeekStopped { get; set; }

	/// <summary>
	/// The playback run on at the top speed, nothing pausing by itself on the way, as far as that save of its recording -
	/// or, with none, to its end, where it goes on into the next recording.
	/// </summary>
	public void RunToSave(int? mark)
	{
		if (State.Replay is not { IsReplaying: true } replay || _replayEnded)
		{
			return;
		}
		replay.StopAtMark = mark;
		_simulation.Pace.Seeking = true;
		_simulation.Pace.Set(paused: false, Sim.CClock.SpeedCount - 1);
	}

	/// <summary>A seek over: the clock stopped where the playback stands, at the speed given.</summary>
	public void EndSeek(int speed)
	{
		if (State.Replay is { } replay)
		{
			replay.StopAtMark = null;
		}
		_simulation.Pace.Seeking = false;
		_simulation.Pace.Set(paused: true, speed);
	}

	/// <summary>The speed the clock runs at, for a seek to give back once it is over.</summary>
	public int Speed => _simulation.Pace.Speed;

	/// <summary>Whether a playback has come to its end, or stopped where it no longer fits: no hour runs any more.</summary>
	public bool ReplayOver => _replayEnded;

	/// <summary>
	/// The playback stopped for good here, nothing more run or said, because another game is being loaded in this
	/// session's place - a start of a recording, for a seek back or on past a load.
	/// </summary>
	public void GiveWayToReload()
	{
		_replayEnded = true;
		_crossing = true;
		_simulation.Pace.Seeking = false;
		_simulation.Pace.Stop();
	}

	/// <summary>A playback come to the save a seek asked for: the clock stopped there, and the seek's owner told.</summary>
	private void ReplayStopped(CReplayStoppedException stopped)
	{
		GD.Print($"--replay: {stopped.Message}.");
		_simulation.Pace.Seeking = false;
		_simulation.Pace.Stop();
		SeekStopped?.Invoke();
	}

	/// <summary>
	/// Asked, once the frame has ended, where a playback has come to the end of its recording: whether another follows -
	/// the game played on from a save written here - in which case whoever answers loads it in this session's place
	/// (docs/replay.md, section 10).
	/// </summary>
	public System.Func<bool>? NextRecording { get; set; }

	/// <summary>A playback at the end of its recording: on into the next where one follows, else the clock stopped for good.</summary>
	private void ReplayRanOut(CReplayEndedException ended)
	{
		_replayEnded = true;
		// Whoever answers yes has begun loading the next in this session's place, which gives way once the frame has ended.
		bool parted = ended is CReplayOutOfStepException;
		if (!parted && NextRecording?.Invoke() == true)
		{
			_crossing = true;
			return;
		}
		_simulation.Pace.Stop();
		GD.Print($"--replay: {ended.Message}; the clock stops here.");
		// Said on the screen too, and left there: the game stands at its last hour to be looked at.
		var said = new Loading.CScreenNotice { Name = "ReplayEnded", Band = 0.3f };
		said.Setup(_directories);
		said.Line = parted
			? Interface.Screens.CReplayText.Text(_localisation.Localise, Interface.Screens.CReplayText.PartedKey,
				Interface.Screens.CReplayText.Parted)
			: Interface.Screens.CReplayText.Text(_localisation.Localise, Interface.Screens.CReplayText.EndedKey,
				Interface.Screens.CReplayText.Ended);
		AddChild(said);
	}

	/// <summary>Whether this session's playback goes on in another, being loaded: nothing more is asked of this one.</summary>
	private bool _crossing;

	/// <summary>
	/// The seed a new game is made with: <c>--seed=N</c>'s, or else one taken from the clock as Play is pressed, as the
	/// original takes one - so two games of one start differ, and one played again with its seed given is the same game
	/// (<c>docs/mechanics/frontend.md</c>, *Ours*). It is printed, so a game can be had again.
	/// </summary>
	internal static uint NewGameSeed()
	{
		if (Argument("--seed=") is { } text && uint.TryParse(text, out uint given))
		{
			GD.Print($"--seed: the new game is seeded with {given}.");
			return given;
		}
		long ticks = System.DateTime.UtcNow.Ticks;
		uint seed = unchecked((uint)ticks ^ (uint)(ticks >> 32));
		GD.Print($"The new game is seeded with {seed}, from the clock; --seed={seed} makes it again.");
		return seed;
	}

	/// <summary>What follows a switch on the command line - the recording of <c>--replay=</c> or <c>--record=</c> - or null.</summary>
	internal static string? Argument(string switchName)
	{
		foreach (string argument in UserArguments())
		{
			if (argument.StartsWith(switchName) && argument.Length > switchName.Length)
			{
				return argument[switchName.Length..];
			}
		}
		return null;
	}

	/// <summary>
	/// The tag given with <c>--country=</c> on the command line, or null. A tag is upper
	/// case in every file, so one typed in lower case is taken for the same country.
	/// </summary>
	internal static string? PlayerArgument()
	{
		foreach (string argument in UserArguments())
		{
			if (argument.StartsWith("--country=")
				&& CCountryTag.TryParse(argument["--country=".Length..].ToUpperInvariant(), out CCountryTag tag))
			{
				return tag.Value;
			}
		}
		return null;
	}

	private void ShowProvince(int provinceId)
	{
		_shownProvince = provinceId;
		// The readout stands where the deploy menu does, and gives way to it - and to
		// the window of orders, which comes up over it.
		if (provinceId == 0 || _deployMenu is { IsOpen: true } || _orders is { IsOpen: true })
		{
			_provinceLabel.Text = "";
			return;
		}

		// With the unit panel up the readout stands beside it.
		bool panelUp = _unitPanel is { IsOpen: true } || _combat is { IsOpen: true };
		_provinceLabel.Position = new Vector2(panelUp ? ReadoutBesidePanel : ReadoutAtEdge, 96);

		CProvince province = State.Province(provinceId);
		string text = $"{province.Name}  ({province.Id})";
		// What the panel does not say yet, the original keeping it for a tooltip: where
		// the selected unit's way ends, and when it will be there.
		if (_mapView.Units.First is { IsMoving: true } selected && State.Country(selected.Owner) is { } mover)
		{
			long hours = CMovement.HoursToArrive(State, mover, selected);
			text = $"{selected.Name} to {State.Province(selected.Path[^1]).Name}"
				+ (hours < 0 ? "" : $", there in {hours / 24} days {hours % 24} hours") + "\n" + text;
		}
		var here = new System.Collections.Generic.List<string>();
		foreach (CCountry country in State.Countries)
		{
			foreach (CUnit unit in country.AllUnits())
			{
				if (unit.Location == provinceId)
				{
					here.Add(unit.Name);
				}
			}
		}
		if (here.Count > 0)
		{
			text += "\nUnits: " + string.Join(", ", here.Take(6)) + (here.Count > 6 ? $" and {here.Count - 6} more" : "");
		}
		// Ours, until the original's battle marker and its window are built: who is
		// fighting whom here, how long for, and how many stand on each front.
		if (CCombats.In(State, provinceId, ECombatKind.Naval) is { } atSea)
		{
			text += $"\nBattle at sea, hour {atSea.Duration}: "
				+ $"{string.Join(", ", atSea.Attacker.Countries.Select(tag => CountryName(tag)))} with "
				+ $"{atSea.Attacker.Units.Sum(fleet => fleet.SubUnits.Count)} ships ({atSea.Attacker.Sunk.Count} sunk) against "
				+ $"{string.Join(", ", atSea.Defender.Countries.Select(tag => CountryName(tag)))} with "
				+ $"{atSea.Defender.Units.Sum(fleet => fleet.SubUnits.Count)} ({atSea.Defender.Sunk.Count} sunk)";
		}
		if (CBombing.In(State, provinceId) is { } bombing)
		{
			string what = bombing.Kind == ECombatKind.GroundBombing ? "of the ground"
				: bombing.Kind == ECombatKind.NavalBombing ? "of ships" : "of land units";
			text += $"\nBombing {what}, hour {bombing.Duration}: "
				+ $"{string.Join(", ", bombing.Attacker.Countries.Select(tag => CountryName(tag)))} with "
				+ $"{bombing.Attacker.Units.Sum(unit => unit.SubUnits.Count)} wings against "
				+ $"{string.Join(", ", bombing.Defender.Countries.Select(tag => CountryName(tag)))} with "
				+ $"{bombing.Defender.Units.Count} units";
		}
		if (CCombats.In(State, provinceId, ECombatKind.Air) is { } inTheAir)
		{
			text += $"\nBattle in the air, hour {inTheAir.Duration}: "
				+ $"{string.Join(", ", inTheAir.Attacker.Countries.Select(tag => CountryName(tag)))} with "
				+ $"{inTheAir.Attacker.Units.Sum(unit => unit.SubUnits.Count)} wings against "
				+ $"{string.Join(", ", inTheAir.Defender.Countries.Select(tag => CountryName(tag)))} with "
				+ $"{inTheAir.Defender.Units.Sum(unit => unit.SubUnits.Count)}";
		}
		if (CCombats.In(State, provinceId) is { } combat)
		{
			text += $"\nBattle, hour {combat.Duration}: "
				+ $"{string.Join(", ", combat.Attacker.Countries.Select(tag => CountryName(tag)))} attacking with "
				+ $"{combat.Attacker.Front.Count} of {combat.Attacker.Units.Count}, "
				+ $"{string.Join(", ", combat.Defender.Countries.Select(tag => CountryName(tag)))} defending with "
				+ $"{combat.Defender.Front.Count} of {combat.Defender.Units.Count}";
		}
		if (_mapView.Units.First is { } chosen && (chosen.IsFighting || chosen.IsRetreating
			|| chosen.AttackDelay > CFixedPoint.Zero))
		{
			text += $"\n{chosen.Name}: "
				+ (chosen.IsFighting ? "fighting" : chosen.IsRetreating ? "falling back" : "resting")
				+ (chosen.AttackDelay > CFixedPoint.Zero ? $", {chosen.AttackDelay.ToInt()} hours before it may attack again" : "");
		}
		if (province.IsSea)
		{
			text += "\nSea";
		}
		else
		{
			if (province.Terrain is not null)
			{
				text += "\nTerrain: " + _localisation.Localise(province.Terrain.Name);
			}
			// Ours, until there is a supply map mode: where the province draws from.
			CSupplyNetwork supply = CSupplyNetworks.Refresh(State);
			int depot = supply.DepotOf(provinceId);
			text += "\nSupply: " + (depot == 0 ? "draws on no depot"
				: depot == provinceId ? "a depot"
				: $"draws on {State.Province(depot).Name}, {supply.DistanceOf(provinceId)} away")
				+ $"; passes {CSupplyFigures.Capacity(State, province)} a day, a load loses {CSupplyFigures.Loss(State, province)}";
			// And what lies there for the units, what they ask for in a day, and what the
			// day asked of the province and took through it.
			text += $"\nSupplies {province.Pool[EGoods.Supplies]}, fuel {province.Pool[EGoods.Fuel]}"
				+ $" (its units ask {province.SupplyNeed[EGoods.Supplies]} and {province.SupplyNeed[EGoods.Fuel]} a day)"
				+ $"; asked of it today {province.SupplyDrawn[EGoods.Supplies]} and {province.SupplyDrawn[EGoods.Fuel]}"
				+ $", passed on {province.SupplyThroughput[EGoods.Supplies]} and {province.SupplyThroughput[EGoods.Fuel]}";
			text += "\nOwner: " + CountryName(province.Owner);
			if (State.Country(province.Owner) is { } owner)
			{
				text += $"   (IC {owner.TotalIc}, base {owner.BaseIc})";
			}
			if (State.Country(province.Owner) is { } producer && producer.HomeProduced.ToString() is { Length: > 0 } home)
			{
				text += "\nHome production: " + home;
			}
			if (State.Country(province.Owner) is { } holder && State.Stockpile(holder)?.ToString() is { Length: > 0 } stockpile)
			{
				text += "\nStockpile: " + stockpile + (State.IsAtWar(holder.Tag) ? "   (at war)" : "");
			}
			if (State.Country(province.Owner) is { } spender)
			{
				text += "\nShares of IC: " + string.Join("  ", spender.ProductionShares.Select(share => share.ToString()));
				if (spender.Usage.ToString() is { Length: > 0 } usage)
				{
					text += "\nUsed today: " + usage;
				}
				if (spender.Dissent > CFixedPoint.Zero)
				{
					text += "\nDissent: " + spender.Dissent;
				}
				text += $"\nManpower: {spender.Manpower}   ({spender.MonthlyManpower} a month)";
				if (spender.StrategicResources.Count > 0)
				{
					text += "\nStrategic resources: " + string.Join(", ", spender.StrategicResources
						.Where(held => held.Value > CFixedPoint.Zero)
						.Select(held => $"{_localisation.Localise(held.Key)} {held.Value}"));
				}
				text += $"\nLeadership: {spender.TotalLeadership}   (research projects {CLeadership.ResearchSlots(spender)})";
				text += $"\nOfficers {spender.Officers}   Influence {spender.DiplomaticInfluence}   Free spies {spender.FreeSpies}";
				if (spender.ResearchQueue.Count > 0)
				{
					text += "\nResearching: " + string.Join(", ", spender.ResearchQueue.Take(4)
						.Select(name => $"{_localisation.Localise(name)} " +
							(spender.ResearchProgress.TryGetValue(name, out CFixed15 progress) ? progress : CFixed15.Zero)))
						+ (spender.ResearchQueue.Count > 4 ? $" and {spender.ResearchQueue.Count - 4} more" : "");
				}
			}
			string built = string.Join(", ", State.Buildings
				.Where(building => province.BuildingLevel(building) > CFixedPoint.Zero)
				.Select(building => $"{_localisation.Localise(building.Key)} {province.BuildingLevel(building).ToInt()}"));
			if (built.Length > 0)
			{
				text += "\n" + built;
			}
			if (!Equals(province.Owner, province.Controller))
			{
				text += "\nController: " + CountryName(province.Controller);
			}
			if (province.Cores.Count > 0)
			{
				text += "\nCores: " + string.Join(", ", province.Cores.Select(core => CountryName(core)));
			}
		}
		_provinceLabel.Text = text;
	}

	private string CountryName(CCountryTag? tag)
	{
		if (tag is null)
		{
			return "nobody";
		}
		return State.Country(tag)?.Name ?? tag.Value.Value;
	}

	/// <summary>
	/// Arguments after <c>--</c> on the command line, for looking at the map without
	/// driving it by hand - each of them only in a game one of <c>--country=</c>, <c>--load=</c> or <c>--replay=</c>
	/// started, the main menu coming up without (<c>Main.SaysWhatToPlay</c>):
	/// <c>--mod=BlackICE GitHub</c> lays that mod of the install's <c>tfh/mod</c> over the install - and so does the original
	/// launcher's own <c>-mod=</c> - the main menu included, a game or none (read before anything is, by <c>Main</c>, not
	/// here; <c>docs/mechanics/mods.md</c>, section 3),
	/// <c>--nocull</c> draws every mesh of the map's surface, the camera seeing it or not, to set beside the culled picture
	/// (read as the surface is made; <c>docs/mechanics/mapdraw.md</c>, section 6), <c>--stillwater</c> holds the water's, the
	/// rivers' and the surf's clock at nought, so that two runs' pictures can be set beside each other pixel for pixel
	/// (<c>docs/performance.md</c>, section 18),
	/// <c>--lua=5.1.4</c> runs the install's Lua on the original's Lua 5.1.4 and not on LuaJIT, for the comparisons that want
	/// a table's <c>pairs</c> in the original's order (read before anything is, by <c>Main</c>; <c>docs/mechanics/lua.md</c>, section 1),
	/// <c>--install=C:\Games\Hearts of Iron 3</c> plays that install, wherever the engine stands - how the launcher starts it
	/// (read before anything is, by <c>Main</c>; <c>docs/launcher.md</c>, section 5),
	/// <c>--centre=1861</c> puts a province in the middle and selects it,
	/// <c>--country=ENG</c> plays that country and not Germany, <c>--date=1939.9.1</c> begins its game at that date as the
	/// lobby's bookmark of it would (read as the game is made, not here), <c>--seed=12345</c> makes a new game - the
	/// lobby's too - with that seed and not one from the clock (read as the game is made; a replay takes its recording's),
	/// <c>--record=path.gz</c> records the game played - the player's orders and the AI's - and <c>--replay=path.gz</c>
	/// plays a recording back, played by whoever played it and taking no orders, the map alone shown where nobody did, the
	/// clock stopping where the recording ends (<c>docs/replay.md</c>, sections 6 and 8; both read as the session loads,
	/// not here), <c>--replay=save.hoi3</c> plays back the game that led to a save through every save and load on the way,
	/// <c>--recordreplay</c> records an enhanced game beside its saves as the lobby's rule does (both read by
	/// <c>Main</c>; <c>docs/replay.md</c>, section 10) and <c>--save=name</c> saves the game now under that name,
	/// <c>--wiki-intel=on</c> or <c>off</c> turns an enhanced game's Wiki fog of war on or off, as the lobby's Wiki
	/// behaviour or <c>wiki_intel</c> tick does, over a save's or a new game's on - <c>yes</c> and <c>no</c> too, another name left aside
	/// (read by <c>Main</c> as the game is made; <c>docs/mechanics/wiki.md</c>, section 10),
	/// <c>--observe=GER</c> starts a game nobody plays, or with <c>--load=</c> goes on with a save so, looked at through that
	/// country first, the mod's set-up answering as its file says (<c>docs/mechanics/observer.md</c>, section 6),
	/// <c>--hash</c> prints the game's hash each midnight,
	/// <c>--memory-report</c> writes a memory report into the logs folder once what stands before it is done
	/// (<c>docs/mechanics/logs.md</c>, section 7),
	/// <c>--trees</c> plants the map's trees whatever settings.txt's <c>renderTrees</c> says (read as the map is made, not here),
	/// <c>--unitnames=no</c> or <c>--unitnames=yes</c> gives the counters that <c>show_unit_names</c> for the run, the file
	/// left as it is (read as the map is made, not here),
	/// <c>--zoom=4</c> sets the zoom, <c>--mode=terrain</c> starts on the terrain map (<c>--mode=weather</c> on the weather map,
	/// <c>--mode=political</c> on the political)
	/// (<c>supply</c>, <c>air</c>, <c>revolt</c> and an enhanced game's <c>convoy</c> on those),
	/// <c>--screen=production</c> or <c>--screen=technology</c> opens that screen and
	/// <c>--screen=deploy</c> the menu a finished unit is placed from,
	/// <c>--days=7</c> runs that many days before anything after it is done,
	/// <c>--research=key,key</c> puts technologies on the research queue,
	/// <c>--all-units</c> lets the country played order every unit type that can be built
	/// (and <c>--own-units</c> says the opposite, which is how it is anyway: a launch
	/// that asks has to pass something for either answer),
	/// <c>--war=GER:POL</c> puts those two countries at war, and nobody else,
	/// <c>--occupy=GER:POL</c> gives the first every province the second owns to hold, as a capture would,
	/// <c>--underground=POL:1440:0</c> finishes an underground of that country in that province, with an action,
	/// <c>--money=GER:500</c> sets that country's money, so that it may pay for a law,
	/// <c>--neutrality=GER:0</c> sets that country's neutrality, so that it may declare a war,
	/// <c>--election</c> holds an election in the played country at once,
	/// <c>--declare=TUR:IRQ</c> has the first declare war on the second with the first goal it has,
	/// <c>--sail=ENG:10531</c> sends the strongest fleet of that country that can reach it
	/// to that sea province,
	/// <c>--mission=ENG:patrol:10531</c> gives such a fleet a mission there - reserve,
	/// patrol, intercept, sortie or convoyraid, with <c>:passive</c> or <c>:defensive</c>
	/// after the province where it is not to be aggressive - and
	/// <c>--mission=GER:airsuperiority:2313</c> or <c>airintercept</c> gives the country's
	/// best fighters that mission over the province, with <c>:300</c> after it for every
	/// province within that distance as well - and likewise a bombing mission, for the
	/// air unit with the most of what it fires: <c>groundattack</c>, <c>interdiction</c>,
	/// <c>navalstrike</c>, <c>strategicbombing</c>, <c>logisticalstrike</c>,
	/// <c>runwaycratering</c>, <c>installationstrike</c> or <c>portstrike</c>,
	/// <c>--order=type,type</c> orders one unit made of those brigades, ships or wings,
	/// <c>--builder=division:type,type</c> (or <c>ship:</c>, <c>air:</c>, <c>brigade:</c> and one
	/// type) opens the window that orders one, with that in it,
	/// <c>--technology=key</c> chooses one on the technology screen,
	/// <c>--screen=politics</c> the politics screen, <c>--screen=wiki:wiki://country/GER@900</c> the Wiki at a page, scrolled 900 down - and <c>--wikitry=</c> steps played in it, read by the Wiki window itself (docs/mechanics/wiki.md, section 5) - <c>--screen=intelligence</c> the intelligence screen, <c>--screen=diplomacy</c> opens the diplomacy screen with its decisions, <c>--screen=strategiceffects</c> the Strategic Effects window, <c>--screen=battleplans</c> the battle plans window, <c>--screen=goto</c> the go-to box, <c>--event=2602</c>
	/// fires that event for the player, its trigger not asked, <c>--event=2602:1861</c> for a province of his and
	/// <c>--event=2001:SPR</c> for another country, which answers it as the AI does,
	/// <c>--lock=Supplies</c> locks that slider of the production screen,
	/// <c>--combat=land</c> (or <c>naval</c>, <c>air</c>) brings up the window of the game's first battle of that kind,
	/// <c>--select=Luftflotte II</c> selects the player's unit of that name, and with several apart by | each in turn,
	/// <c>--click=700,310;r1240,886;h48</c> clicks at those points of the canvas, in turn -
	/// with r the right button, with s shift held, with c Ctrl held, with a Alt held, with t1.5: before the point
	/// the button held down 1.5 seconds of real time, and h48 lets 48 hours go by, m460,40 moves
	/// the pointer there without clicking, alt+ holds Alt down until alt- lets it go, d700,310>900,500 drags from the one point to the
	/// other - sd with shift held as it lets go, D holding on at the end - ck1 presses Ctrl and 1, esc presses Escape,
	/// key:Tab presses any other key by the engine's name of it, type:Text types the text into the edit box that has the keyboard, bs, del, left, right, home, end and enter press
	/// those keys, battle:land brings up the first battle of that kind as <c>--combat=</c> does, select:Luftflotte II selects as <c>--select=</c> does (select: alone nothing), who says in the log what the pointer stands on, tip what the tooltip shows, tips every key and icon seen that says nothing in one, cuts every text drawn cut, small every text drawn smaller than its style asks, cut:2 moves the pointer to the second of those, look:compact puts a density of the declared interface's in force, look:theme=name a theme and look:theme=name,compact both at once - with c, s or cs before the name with Ctrl, Shift or both held (csleft, cbs) - and cka Ctrl and A,
	/// <c>memory</c> writes a memory report at that place in the script (docs/mechanics/logs.md, section 7),
	/// size:1024x768 makes the window that large, shot:/folder/name.png saves what is on screen there,
	/// drawn:/folder/name.txt writes what every element on it shows, where and by what picture (uilanguage.md, section 8.4),
	/// film:/folder/name,1.2,0.03 a picture every 0.03 seconds for 1.2 of them, while the steps after it are played,
	/// wheel:900,500:+8@60,-8@60 turns the wheel there by the clock, eight notches in 60 ms apart and eight out, and
	/// cam:/folder/name.csv writes each frame's time and how the map's camera stands in it until cam:end,
	/// units:/folder/name.csv likewise where the unit counters that move are drawn until units:end, counter:Luftflotte II clicks
	/// that unit's counter where it is drawn in that frame and scounter: with Shift,
	/// press:window/button presses the button of that name by the interface files, wherever it stands, and click:, dclick:, rclick: and over:
	/// click, double-click, right-click and point at the middle of whatever has the name - #2 after it the second such seen, #-1 the last, @France the one whose window says France -
	/// a key a declared window draws itself by the name its declaration gives it,
	/// and w2 waits two seconds of real time, which is
	/// what a tooltip's second half waits on - once everything else is done,
	/// <c>--run</c> starts the clock at the top speed instead of paused,
	/// <c>--host</c> or <c>--host=port</c> hosts the game for other machines - with <c>--otherfiles</c>, letting in a
	/// machine whose files are not the host's (docs/multiplayer.md, section 15) - and <c>--join=address[:port]</c> joins one,
	/// asking for the country of <c>--country=</c> under the name of <c>--name=</c>, with <c>--netlog</c> writing each new
	/// day to the log and <c>--netpart=1936.3.10</c> on a client putting its game out of step from that day (docs/multiplayer.md, section 6),
	/// <c>--say=text|text</c> typing those lines into the chat in play once, three days in (docs/mechanics/chat.md),
	/// <c>--aidebug</c> opens the AI debugger from the first frame and <c>--aidebug=GER</c> opens it on that country, Shift and
	/// 5 showing and hiding it afterwards, a part <c>:sectors</c> or <c>:selected</c> drawing the corps' sectors or the
	/// selected units' alone, a last part <c>:full</c> or <c>:min</c> leaving it as its title bar's buttons
	/// would (docs/aidebug.md, section 1),
	/// <c>--perf=60</c> writes once a second where a frame's time goes - the game's hours,
	/// the session's own work, the drawing - and quits after sixty seconds with the sums, the screen's refresh not waited
	/// on; with it a <c>--click=</c> script's <c>perf:still</c> measures a phase so named until the next, written as the
	/// median, 95th and 99th hundredths and the worst of the frame, the main thread's work, the drawing and each part of the
	/// frame timed (<c>Debug/CFrameSections</c>), with what each allocates, and <c>perf:end</c> writes the last and quits
	/// (docs/performance.md, section 14),
	/// <c>--uiscale=0.75</c> draws the interface at that scale, which a run with <c>--click=</c> or
	/// <c>--screenshot=</c> otherwise leaves at 1 whatever the player's file says (<c>Main._Ready</c>;
	/// docs/mechanics/gameoptions.md, section 3),
	/// <c>--uicheck</c>, in place of any game and of the main menu, makes every window the mod declares in the interface
	/// language under every theme and density, says what it built, laid out, drew and found, and quits - 1 where a fault
	/// was found - headless too (<c>Ui/CUiCheckRun</c>); <c>--uiwatch</c> reads the interface language's files again as
	/// one is saved, restyling what is on screen in place, and Ctrl+Shift+U shows its inspector
	/// (docs/mechanics/uilanguage.md, sections 20.2 and 20.4),
	/// <c>--export-video=war.mp4</c> writes a video of the war from an enhanced game's record and quits - a frame every so
	/// many hours of the war, each side's land in its faction's colour, the front, the armies' men, the date and a caption of what happened; the clock
	/// stopped, nothing of the game run - <c>.webm</c> written by the engine itself, <c>.mp4</c> by ffmpeg or else Windows'
	/// own encoder (1 where neither is there), no sound, a folder (<c>frames/</c>, the slash written) a PNG a frame, and any
	/// other name refused with 1; with <c>--video-from=1939-09-01</c> and
	/// <c>--video-to=1945-05-08</c> its first and last day (by default 1 September 1939, or the record's first day, and the
	/// game's day) - where the Wiki's rule on intelligence restricts the country played, never past a year before the game's
	/// day, and refused with 1 where the record is younger than that (docs/mechanics/video.md, section 8) - <c>--video-area=europe</c> its view (<c>world</c>, <c>east</c>, <c>mediterranean</c>, <c>asia</c>,
	/// <c>pacific</c>, <c>campaign:5336</c> or <c>war:1</c> fitted to its fighting, or <c>x,y,width,height</c> in map pixels),
	/// <c>--video-zoom=100</c> the view zoomed about its middle (50 to 200 hundredths; 150 closer), <c>--video-speed=8</c> the war's days a second (1 to 60),
	/// <c>--video-fps=30</c> the film's frames a second (1 to 120; as many as the days, a frame a day) - either out of
	/// bounds refused with 1 - <c>--video-size=1920x1080</c>, <c>--video-caption=2.6</c> the seconds a caption is held, <c>--video-shading=factions</c>
	/// how the land is coloured (<c>mixed</c>, <c>political</c>), <c>--video-overlay=numbers</c> what is drawn over it
	/// (<c>counters</c>, <c>counters-and-numbers</c>, <c>nothing</c>) - a name of none refused with 1 - <c>--video-preset=normal</c>
	/// an MP4's compression (<c>quality</c>, <c>low</c>, <c>discord</c>; a name of none refused with 1), <c>--video-estimate</c>
	/// printing its size estimated by samples first and <c>--video-estimate-only</c> making no film, <c>--video-discord-limit=</c>
	/// a lower limit than Discord's, in bytes, to try its packing, and <c>--video-ffmpeg=</c>
	/// the ffmpeg an MP4 is made by (docs/mechanics/video.md), and
	/// <c>--screenshot=path.png</c> saves what is on screen after a few frames and quits - with 3 and no picture where the
	/// Wiki's steps or a video of its own still hold the game after five minutes.
	/// </summary>
	/// <summary>The developer switches a game between several machines takes: those that only look at it.</summary>
	private static readonly string[] NetSwitches =
	{
		"--screenshot=", "--click=", "--centre=", "--hash", "--perf=", "--mode=", "--zoom=", "--select=", "--aidebug", "--combat=",
	};

	private async void RunDeveloperArguments()
	{
		string? screenshot = null;
		string? clicks = null;
		string? select = null;
		string? combatKind = null;
		string? aiDebug = null;
		string? exportVideo = null;
		int centre = 0;
		float? zoom = null;
		foreach (string argument in UserArguments())
		{
			// Between several machines only the switches that look are taken, and the host's --run: the others change the
			// game from outside its commands, on this machine alone.
			if (Net is { } net && !NetSwitches.Any(argument.StartsWith) && !(net.IsHost && argument == "--run"))
			{
				continue;
			}
			// The script goes on from the session before: its clicks and its picture are not this one's to begin.
			if (Script?.Takes(argument) == false)
			{
				continue;
			}
			if (argument.StartsWith("--screenshot="))
			{
				screenshot = argument["--screenshot=".Length..];
			}
			else if (argument.StartsWith("--click="))
			{
				clicks = argument["--click=".Length..];
			}
			else if (argument.StartsWith("--centre="))
			{
				int.TryParse(argument["--centre=".Length..], NumberStyles.Integer,
					CultureInfo.InvariantCulture, out centre);
			}
			else if (argument == "--hash")
			{
				// Each midnight, the game's hash part by part, as the headless run's hash writes it: a recording and its
				// replay should print the same lines (docs/replay.md, section 5). Worked out on the hours' own thread after an
				// hour that turned the day (ReadAfterHours), where the frame's thread spent 160-200 ms on it in a 1960 game.
				_hashEachDay = true;
				_simulation.DayPassed += () =>
				{
					ulong[] parts = DayHash();
					GD.Print($"{State.Date} hash {CStateHash.Whole(parts):x16} " +
						string.Join(" ", parts.Select((part, i) => $"{CStateHash.Parts[i]} {part:x16}")));
				};
			}
			else if (argument.StartsWith("--perf="))
			{
				// Where a frame's time goes, once a second, and the game quits after so many seconds (Debug/CFrameLog).
				if (double.TryParse(argument["--perf=".Length..], NumberStyles.Float, CultureInfo.InvariantCulture,
					out double seconds))
				{
					_frameLog = new Debug.CFrameLog(seconds, GetViewport().GetViewportRid(), GetTree());
					_simulation.DayPassed += () => _frameLog?.MarkDay();
					_simulation.MonthPassed += () => _frameLog?.MarkMonth();
				}
			}
			else if (argument.StartsWith("--speed=", System.StringComparison.Ordinal)
				&& int.TryParse(argument["--speed=".Length..], NumberStyles.Integer, CultureInfo.InvariantCulture, out int speed))
			{
				// Prototype for measuring: the clock started at that speed, 0 the slowest.
				_simulation.Pace.Set(paused: false, System.Math.Clamp(speed, 0, CClock.SpeedCount - 1));
			}
			else if (argument == "--run")
			{
				_simulation.Pace.Set(paused: false, CClock.SpeedCount - 1);
			}
			else if (argument == "--mode=terrain")
			{
				_mapView.Mode = CMapView.MapMode.Terrain;
			}
			else if (argument == "--mode=political")
			{
				_mapView.Mode = CMapView.MapMode.Political;
			}
			else if (argument == "--mode=supply")
			{
				_mapView.Mode = CMapView.MapMode.Supply;
			}
			else if (argument == "--mode=weather")
			{
				_mapView.Mode = CMapView.MapMode.Weather;
			}
			else if (argument == "--mode=air")
			{
				_mapView.Mode = CMapView.MapMode.Air;
			}
			else if (argument == "--mode=revolt")
			{
				_mapView.Mode = CMapView.MapMode.Revolt;
			}
			else if (argument.StartsWith("--mode=", System.StringComparison.Ordinal)
				&& System.Enum.TryParse(argument["--mode=".Length..], ignoreCase: true, out CMapView.MapMode named))
			{
				// Any other mode by its name: --mode=diplomatic, --mode=victorypoints, --mode=simplifiedterrain and the rest.
				_mapView.Mode = named;
			}
			else if (argument == "--screen=victory")
			{
				_victoryConditions?.Toggle();
			}
			else if (argument == "--memory-report")
			{
				// A memory report written here, as a mod's page asks for one (docs/mechanics/logs.md, section 7).
				Debug.CMemoryLog.Instance?.WriteReport("Asked for by --memory-report.");
			}
			else if (argument.StartsWith("--export-video=", System.StringComparison.Ordinal))
			{
				// A video of the war from the record, then quit (docs/mechanics/video.md); its --video-* switches read by ExportVideo.
				exportVideo = argument["--export-video=".Length..];
			}
			else if (argument == "--screen=wiki")
			{
				// the Wiki as the top bar's button shows it, on its main page (wiki.md).
				_wikiView?.Toggle();
			}
			else if (argument.StartsWith("--screen=wiki:", System.StringComparison.Ordinal))
			{
				// The same at an address: --screen=wiki:wiki://battle/2206; and scrolled down so far, for a picture of what is
				// below the top: --screen=wiki:wiki://country/GER@900.
				string asked = argument["--screen=wiki:".Length..];
				int at = asked.LastIndexOf('@');
				float scroll = at > 0 && float.TryParse(asked[(at + 1)..], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float down) ? down : 0;
				if (Interface.Wiki.CWikiAddress.Parse(at > 0 && scroll > 0 ? asked[..at] : asked) is { } address)
				{
					_wikiView?.Show(address);
					_wikiView?.ScrollTo(scroll);
				}
			}
			else if (argument == "--screen=modwindows")
			{
				// An enhanced game's menu of the mod's own windows, as the Insert key shows it (modwindows.md).
				_modWindowsView?.Toggle();
			}
			else if (argument.StartsWith("--screen=modwindows:", System.StringComparison.Ordinal))
			{
				// The same with a page open on it, by its file's name: --screen=modwindows:flags.
				_modWindowsView?.Show(argument["--screen=modwindows:".Length..]);
			}
			else if (argument.StartsWith("--screen=native:", System.StringComparison.Ordinal))
			{
				// A native page's window by the page's name, as its opener opens it: --screen=native:country_info/prodsliders.
				string wantedPage = argument["--screen=native:".Length..];
				if (_nativePages?.Toggle(wantedPage) != true)
				{
					GD.PrintErr($"--screen=native: no native page is named '{wantedPage}'");
				}
			}
			else if (argument.StartsWith("--custommap=", System.StringComparison.Ordinal))
			{
				// An enhanced game's custom map source by its kind and key, as its list would choose it:
				// --custommap=supply:days_of_supplies, --custommap=buildings:industry, --custommap=resources:energy,
				// --custommap=political:factions, --custommap=weather:temperature - with :full or :shaded after a weather figure, drawn so for the run.
				string[] parts = argument["--custommap=".Length..].Split(':');
				if (parts.Length == 3 && parts[2] is "full" or "shaded")
				{
					_mapView.CustomShaded = parts[2] == "shaded";
				}
				CMapView.MapMode? customHost = parts[0] switch
				{
					"buildings" => CMapView.MapMode.Infrastructure,
					"resources" => CMapView.MapMode.Resources,
					"supply" => CMapView.MapMode.Supply,
					"weather" => CMapView.MapMode.Weather,
					"political" => CMapView.MapMode.Political,
					_ => null,
				};
				if (_customMapModes is not null && customHost is { } mode && parts.Length >= 2 && CCustomMapModes.KindOf(mode) is { } kind
					&& Interface.Map.CCustomMapSources.Find(State, kind, parts[1]) is { } source)
				{
					_mapView.SetCustom(source, mode, _customMapModes.Palette);
				}
				else
				{
					GD.PrintErr($"--custommap: '{argument}' names no source of an enhanced game");
				}
			}
			else if (argument.StartsWith("--window=", System.StringComparison.Ordinal) && _gui is not null && _hud is not null)
			{
				// A window the interface files declare, by its name, put up as it is with nothing behind its elements:
				// for looking at a layout while it is written (builtin.md, section 6).
				string wanted = argument["--window=".Length..];
				if (Gui.CGuiWindow.Create(_gui, wanted) is { } shown)
				{
					_hud.AddChild(shown);
				}
				else
				{
					GD.PrintErr($"--window: no window is declared as '{wanted}'");
				}
			}
			else if (argument == "--screen=endgame")
			{
				ShowEndGame();
			}
			else if (argument == "--screen=vcconfirm")
			{
				ShowVictoryDialog();
			}
			else if (argument == "--screen=production")
			{
				Toggle(_production);
			}
			else if (argument == "--screen=technology")
			{
				Toggle(_technology);
			}
			else if (argument == "--screen=deploy")
			{
				_deployMenu?.Open();
			}
			else if (argument == "--screen=politics")
			{
				Toggle(_politics);
			}
			else if (argument == "--screen=intelligence")
			{
				Toggle(_espionage);
			}
			else if (argument == "--screen=warfare")
			{
				_warfare?.Toggle();
			}
			else if (argument == "--screen=statistics")
			{
				_statistics?.Toggle();
			}
			else if (argument == "--screen=theatres")
			{
				Toggle(_theatres);
			}
			else if (argument == "--screen=strategiceffects")
			{
				_strategicEffects?.SetOpen(true);
			}
			else if (argument == "--screen=battleplans")
			{
				_battlePlans?.Toggle();
			}
			else if (argument == "--screen=goto")
			{
				_gotoBox?.Show();
			}
			else if (argument == "--screen=diplomacy")
			{
				Toggle(_diplomacy);
			}
			else if (argument.StartsWith("--event=") && Player is not null)
			{
				FireBySwitch(argument["--event=".Length..]);
			}
			else if (argument.StartsWith("--days=")
				&& int.TryParse(argument["--days=".Length..], NumberStyles.Integer, CultureInfo.InvariantCulture, out int days))
			{
				// Runs that many days at once, whatever the clock says: a unit ordered or
				// under construction can then be found finished.
				UnlessTheReplayEnds(() => _simulation.RunHours(days * 24));
				if (_crossing)
				{
					// The playback goes on in the session being loaded, which runs the switches for itself.
					return;
				}
				// Hours run with no frame between them: an autosave they decided on is written at once.
				MakeWantedSavesNow();
			}
			else if (argument.StartsWith("--save="))
			{
				SaveBySwitch(argument["--save=".Length..]);
			}
			else if (argument.StartsWith("--lock=")
				&& System.Enum.TryParse(argument["--lock=".Length..], ignoreCase: true, out EProductionCategory locked))
			{
				_production?.Lock(locked);
			}
			else if (argument.StartsWith("--technology="))
			{
				_technology?.SelectByKey(argument["--technology=".Length..]);
			}
			else if (argument.StartsWith("--research=") && Player is not null)
			{
				// Queues technologies by key, in the order given: --research=a,b,c. One the
				// country may not research would have the whole queue refused, so it is
				// left out and named.
				var queue = new System.Collections.Generic.List<string>();
				foreach (string key in argument["--research=".Length..].Split(','))
				{
					if (State.Technologies.TryGetValue(key, out CTechnology? technology)
						&& CResearch.MayResearchNext(State, Player, technology))
					{
						queue.Add(key);
					}
					else
					{
						GD.Print($"--research: '{key}' is not a technology {Player.Tag} may research now.");
					}
				}
				_simulation.Post(new CSetResearchQueueCommand(Player.Tag, queue));
			}
			else if (argument == "--election")
			{
				// Holds an election in the played country at once, for a look at its popup, whose date may be years away.
				if (Player is not null)
				{
					Sim.Politics.CElections.Hold(State, Player);
				}
			}
			else if (argument.StartsWith("--war="))
			{
				// Puts two countries at war at once and nobody else, for trials: --war=GER:POL.
				// A declaration is the diplomacy screen's (war.md). Carried out before anything after it.
				string[] tags = argument["--war=".Length..].Split(':');
				if (tags.Length == 2 && CCountryTag.TryParse(tags[0], out CCountryTag first)
					&& CCountryTag.TryParse(tags[1], out CCountryTag second)
					&& new CStartWarCommand(first, second) is var war && war.MayExecute(State))
				{
					_simulation.Post(war);
					_simulation.Pump();
				}
				else
				{
					GD.Print($"--war: '{argument["--war=".Length..]}' is not two countries at peace with each other.");
				}
			}
			else if (argument.StartsWith("--occupy="))
			{
				// Gives the first country every province the second owns to hold, as a capture would and with
				// nothing damaged: --occupy=GER:POL. So that the occupied countries and their policies may be tried.
				string[] tags = argument["--occupy=".Length..].Split(':');
				if (tags.Length == 2 && CCountryTag.TryParse(tags[0], out CCountryTag holder)
					&& CCountryTag.TryParse(tags[1], out CCountryTag owner)
					&& new Sim.Commands.CHoldLandCommand(holder, owner) is var hold && hold.MayExecute(State))
				{
					_simulation.Post(hold);
					_simulation.Pump();
				}
				else
				{
					GD.Print($"--occupy: '{argument["--occupy=".Length..]}' is not two countries.");
				}
			}
			else if (argument.StartsWith("--underground="))
			{
				// An underground of the country finished in the province as a line of the queue would finish one, the
				// queue not holding buildings yet: --underground=POL:1440, and its action after a third part, 0 to 2.
				string[] parts = argument["--underground=".Length..].Split(':');
				if (parts.Length >= 2 && CCountryTag.TryParse(parts[0], out CCountryTag builder)
					&& int.TryParse(parts[1], out int province)
					&& new Sim.Commands.CPlaceUndergroundCommand(builder, province) is var place && place.MayExecute(State))
				{
					_simulation.Post(place);
					if (parts.Length >= 3 && int.TryParse(parts[2], out int action))
					{
						_simulation.Post(new Sim.Commands.CChangeUndergroundMissionCommand(province, action));
					}
					_simulation.Pump();
				}
				else
				{
					GD.Print($"--underground: '{argument["--underground=".Length..]}' is not a country and a province.");
				}
			}
			else if (argument.StartsWith("--declare="))
			{
				// One country declares war on another as the declare-war dialog would, with the first goal it
				// offers, whatever its neutrality: --declare=TUR:IRQ. So that an AI's war, and its calls to arms,
				// may be tried; the AI declares nothing yet.
				string[] tags = argument["--declare=".Length..].Split(':');
				if (tags.Length == 2 && State.Country(CCountryTag.TryParse(tags[0], out CCountryTag one) ? one : null) is { } actor
					&& State.Country(CCountryTag.TryParse(tags[1], out CCountryTag other) ? other : null) is { } recipient
					&& Sim.Wars.CWarGoals.FirstOffered(State, actor, recipient) is { } goal)
				{
					_simulation.Post(new Sim.Commands.COfferCommand(new Sim.Agreements.COffer(Sim.Agreements.EOfferKind.DeclareWar,
						actor.Tag, recipient.Tag, Sim.Agreements.EOfferStage.Accepted, true, State.TotalHours) { WarGoal = goal }));
					_simulation.Pump();
				}
				else
				{
					GD.Print($"--declare: '{argument["--declare=".Length..]}' is not two countries one has a goal against.");
				}
			}
			else if (argument.StartsWith("--neutrality="))
			{
				// Sets a country's neutrality, so that it may declare a war on a new game: --neutrality=GER:0.
				string[] parts = argument["--neutrality=".Length..].Split(':');
				if (parts.Length == 2 && CCountryTag.TryParse(parts[0], out CCountryTag neutral)
					&& CFixedPoint.TryParse(parts[1], out CFixedPoint neutrality)
					&& new CSetNeutralityCommand(neutral, neutrality) is var set && set.MayExecute(State))
				{
					_simulation.Post(set);
					_simulation.Pump();
				}
				else
				{
					GD.Print($"--neutrality: '{argument["--neutrality=".Length..]}' is not a country and a figure.");
				}
			}
			else if (argument.StartsWith("--money="))
			{
				// Sets a country's money, so that it may pay for a law on a new game: --money=GER:500.
				string[] parts = argument["--money=".Length..].Split(':');
				if (parts.Length == 2 && CCountryTag.TryParse(parts[0], out CCountryTag rich)
					&& CFixedPoint.TryParse(parts[1], out CFixedPoint money)
					&& new CSetMoneyCommand(rich, money) is var set && set.MayExecute(State))
				{
					_simulation.Post(set);
					_simulation.Pump();
				}
				else
				{
					GD.Print($"--money: '{argument["--money=".Length..]}' is not a country and a figure.");
				}
			}
			else if (argument.StartsWith("--sail="))
			{
				// Sends a country's strongest fleet to a sea province, there being no AI to
				// send one: --sail=ENG:10531. It is what gives the player's own fleet an
				// enemy to find at sea. Carried out before anything after it.
				string[] parts = argument["--sail=".Length..].Split(':');
				if (parts.Length == 2 && CCountryTag.TryParse(parts[0], out CCountryTag owner)
					&& int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int sea)
					&& State.Country(owner) is { } sailor
					&& sailor.AllUnits().Where(unit => unit.Kind == EUnitKind.Navy && unit.Location > 0)
						.OrderByDescending(unit => unit.SubUnits.Sum(ship => ship.Stats[CNavalFire.SeaAttack].Raw))
						.FirstOrDefault(unit => new CSetUnitOrderCommand(owner, unit.Id, EUnitOrder.Move, sea).MayExecute(State))
						is { } fleet)
				{
					// The strongest of its fleets that has the province within its reach.
					_simulation.Post(new CSetUnitOrderCommand(owner, fleet.Id, EUnitOrder.Move, sea));
					_simulation.Pump();
					GD.Print($"--sail: {fleet.Name} of {sailor.Name} sails for {State.Province(sea).Name}.");
				}
				else
				{
					GD.Print($"--sail: '{argument["--sail=".Length..]}' is not a country with a fleet and a sea province it can reach.");
				}
			}
			else if (argument.StartsWith("--nukes="))
			{
				// A country's bombs for a trial by hand: --nukes=GER:2.
				string[] parts = argument["--nukes=".Length..].Split(':');
				if (parts.Length == 2 && CCountryTag.TryParse(parts[0], out CCountryTag holder)
					&& int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int bombs))
				{
					_simulation.Post(new CCheatCommand(ECheat.AddNukes, holder, null, bombs * 1000L, default, 0, ""));
					_simulation.Pump();
				}
			}
			else if (argument.StartsWith("--mission="))
			{
				// Gives a country's strongest fleet that may have it a mission for a province,
				// there being no AI to give one: --mission=ENG:patrol:10531, or with a stance
				// after it, --mission=GER:convoyraid:10538:passive. The missions are reserve,
				// patrol, intercept, sortie and convoyraid. Carried out before anything after it.
				string[] parts = argument["--mission=".Length..].Split(':');
				int stance = parts.Length > 3 && parts[3].Equals("passive", System.StringComparison.OrdinalIgnoreCase) ? CMission.Passive
					: parts.Length > 3 && parts[3].Equals("defensive", System.StringComparison.OrdinalIgnoreCase) ? CMission.Defensive
					: CMission.Aggressive;
				// An air mission instead, for the country's air unit with the most air attack:
				// --mission=GER:airsuperiority:2313 or --mission=GER:airintercept:1861, with a
				// radius after the province where it is to cover more than the one.
				if (parts.Length >= 3 && CCountryTag.TryParse(parts[0], out CCountryTag flier)
					&& System.Enum.TryParse(parts[1], ignoreCase: true, out EUnitOrder airMission)
					&& (CAirMissions.IsAirMission(airMission) || CBombingOrders.IsBombingMission(airMission) || airMission == EUnitOrder.Nuke)
					&& int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int over))
				{
					// A bombing mission likewise - groundattack, interdiction, navalstrike,
					// strategicbombing, logisticalstrike, runwaycratering, installationstrike,
					// portstrike or airconvoyraid - for the air unit with the most of the attack it fires.
					string[] fired = CBombingOrders.GoesForLandUnits(airMission)
						? new[] { CUnitTotals.SoftAttack, CUnitTotals.HardAttack }
						: CBombingOrders.GoesForShips(airMission) || CBombingOrders.RaidsConvoys(airMission) ? new[] { CNavalFire.SeaAttack }
						: CBombingOrders.IsBombingMission(airMission) || airMission == EUnitOrder.Nuke ? new[] { CBombingOrders.StrategicAttack }
						: new[] { CAirMissions.AirAttack };
					CUnit? wing = State.Country(flier)?.AllUnits()
						.Where(unit => unit.Kind == EUnitKind.Air && unit.Location > 0 && unit.CarriedBy is null)
						.OrderByDescending(unit => unit.SubUnits.Sum(sub => fired.Sum(statistic => sub.Stats[statistic].Raw)))
						.FirstOrDefault(unit => over > 0 && over < State.Provinces.Count
							&& CUnitOrders.IsInRange(State, unit, airMission, State.Province(over))
							&& new CSetUnitOrderCommand(flier, unit.Id, airMission, over).MayExecute(State));
					if (wing is not null && State.Country(flier) is { } air)
					{
						List<int> area = parts.Length > 3 && int.TryParse(parts[3], NumberStyles.Integer,
								CultureInfo.InvariantCulture, out int radius)
							? CAirMissionArea.Circle(State, air, wing, airMission, over, CFixedPoint.FromInt(radius))
							: new List<int> { over };
						_simulation.Post(new CSetUnitOrderCommand(flier, wing.Id, airMission, over, provinces: area));
						_simulation.Pump();
						GD.Print($"--mission: {wing.Name} of {air.Name}, based in {State.Province(wing.Base).Name}, "
							+ $"is given {airMission} over {State.Province(over).Name} and {area.Count - 1} provinces more.");
					}
					else
					{
						GD.Print($"--mission: '{argument["--mission=".Length..]}' is not a country with an air unit that may be given that.");
					}
				}
				else if (parts.Length >= 3 && CCountryTag.TryParse(parts[0], out CCountryTag owner)
					&& System.Enum.TryParse(parts[1], ignoreCase: true, out EUnitOrder mission) && CMissions.IsMission(mission)
					&& int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int where)
					&& State.Country(owner) is { } sender
					&& sender.AllUnits().Where(unit => unit.Kind == EUnitKind.Navy && unit.Location > 0)
						.OrderByDescending(unit => unit.SubUnits.Sum(ship =>
							ship.Stats[mission == EUnitOrder.ConvoyRaid ? CConvoyRaid.ConvoyAttack : CNavalFire.SeaAttack].Raw))
						.FirstOrDefault(unit => new CSetUnitOrderCommand(owner, unit.Id, mission, where, stance).MayExecute(State))
						is { } fleet)
				{
					_simulation.Post(new CSetUnitOrderCommand(owner, fleet.Id, mission, where, stance));
					_simulation.Pump();
					GD.Print($"--mission: {fleet.Name} of {sender.Name}, in {State.Province(fleet.Location).Name}, "
						+ $"is given {mission} for {State.Province(where).Name}.");
				}
				else
				{
					GD.Print($"--mission: '{argument["--mission=".Length..]}' is not a country with a fleet, a mission it may be given and a province for it.");
				}
			}
			else if (argument == "--all-units" && Player is not null)
			{
				// Gives the country played every unit type to order, whatever technology
				// or country its file keeps it to - a carrier and its air groups in 1936.
				// Carried out at once, so that a switch after this one finds it done.
				_simulation.Post(new CUnlockEveryUnitCommand(Player.Tag));
				_simulation.Pump();
			}
			else if (argument.StartsWith("--builder="))
			{
				// Opens one of the windows a unit is ordered from over the production
				// screen: --builder=division:infantry_brigade,artillery_brigade.
				if (_production is { IsOpen: false })
				{
					Toggle(_production);
				}
				_production?.OpenBuilder(argument["--builder=".Length..]);
			}
			else if (argument.StartsWith("--order=") && Player is not null)
			{
				// Orders one unit of the brigades, ships or wings named: --order=a,b,c. Each
				// is called by its type's own name, there being no builder to name it in.
				var brigades = new System.Collections.Generic.List<(string, string)>();
				foreach (string key in argument["--order=".Length..].Split(','))
				{
					brigades.Add((key, _localisation.Localise(key)));
				}
				var order = new COrderUnitCommand(Player.Tag, brigades);
				if (order.MayExecute(State))
				{
					_simulation.Post(order);
				}
				else
				{
					GD.Print($"--order: {Player.Tag} may not order '{argument["--order=".Length..]}' now.");
				}
			}
			else if (argument.StartsWith("--zoom=")
				&& float.TryParse(argument["--zoom=".Length..], NumberStyles.Float,
					CultureInfo.InvariantCulture, out float parsed))
			{
				zoom = parsed;
			}
			else if (argument.StartsWith("--combat="))
			{
				combatKind = argument["--combat=".Length..];
			}
			else if (argument.StartsWith("--select="))
			{
				select = argument["--select=".Length..];
			}
			else if (argument == "--aidebug" || argument.StartsWith("--aidebug="))
			{
				aiDebug = argument.Length > "--aidebug=".Length ? argument["--aidebug=".Length..] : "";
			}
		}

		if (centre > 0)
		{
			_mapView.CentreOn(centre, zoom);
			_mapView.Select(centre);
			ShowProvince(centre);
		}

		// The AI debugger, open from the first frame - on a country where one is named, and on its agent of that number, from 1,
		// where one is given after a colon (docs/aidebug.md, section 1).
		if (aiDebug is not null)
		{
			string[] named = aiDebug.Split(':');
			if (CCountryTag.TryParse(named[0].ToUpperInvariant(), out CCountryTag debugged) && State.Country(debugged) is not null)
			{
				AiDebugWindow().Open(debugged,
					named.Length > 1 && int.TryParse(named[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int agent) ? agent - 1 : 0);
			}
			else
			{
				AiDebugWindow().Toggle();
			}
			// With the corps' sectors on the map from the first: a part "sectors", or "selected" for the selected units' alone.
			if (named.Contains("sectors") || named.Contains("selected"))
			{
				AiDebugWindow().ShowSectors(ofSelected: named.Contains("selected"));
			}
			// And as its title bar's buttons would leave it, for a picture of each: a last part "full" or "min".
			if (named[^1] is "full" or "min")
			{
				AiDebugWindow().SetFrame(named[^1] == "full" ? Interface.Windows.EWindowFrameState.Full : Interface.Windows.EWindowFrameState.Minimised);
			}
		}

		if (combatKind is not null)
		{
			ShowBattleBySwitch(combatKind);
		}

		// A unit of the player's by its name, for one that no click can reach - an air
		// unit at its base, whose stack lies under the land units' there.
		if (select is not null)
		{
			SelectBySwitch(select);
		}

		// The clicks of a game the front end handed over were the front end's.
		// All of it through what outlives the session, the console's tag being able to replace it half way.
		// A session a game between machines has already replaced - the host's first, as a machine in its lobby is sent
		// the game - plays nothing more.
		if (!IsInstanceValid(this) || !IsInsideTree())
		{
			return;
		}
		Node host = GetParent();
		SceneTree tree = GetTree();
		Viewport viewport = GetViewport();
		if (exportVideo is not null)
		{
			await ExportVideo(exportVideo);
			return;
		}
		if (clicks is not null && PlaysClicks)
		{
			// In a playback the steps go on in whatever session takes this one's place - back at a save, or in the next
			// recording - and so does what follows them here: the picture, and the end of the run.
			Script?.Begin();
			await Click(clicks);
			while (Script?.Waits == true)
			{
				await host.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
			}
		}

		if (screenshot is null)
		{
			return;
		}
		// Eight settled frames - none of them waiting on a page of the Wiki's being made beside the frames (wiki.md,
		// section 5) - and at most 600 frames, about ten seconds, counted from the last frame on which the Wiki still had
		// steps to play or a video it makes held the game (video.md, section 8): those restart the count, so it bounds the
		// settling after them, not the run. The run as a whole is bounded by the clock: a step that never ends, or a clock
		// held for good, is told after five minutes and the game quits with 3, writing no picture.
		var waited = Stopwatch.StartNew();
		for (int frame = 0, settled = 0; settled < 8 && frame < 600; frame++)
		{
			Screens.CWikiWindow? wiki = (Script?.Session ?? this)._wikiView;
			bool holds = wiki?.HoldsClock == true, steps = wiki?.StepsLeft == true;
			if (holds || steps)
			{
				frame = 0;
			}
			if (waited.Elapsed > System.TimeSpan.FromMinutes(5))
			{
				var still = new List<string>();
				if (steps)
				{
					still.Add("the Wiki's steps not all played");
				}
				if (holds)
				{
					still.Add("a video of the Wiki's holding the clock");
				}
				if (wiki?.PageWaits == true)
				{
					still.Add("a page of the Wiki's still being made");
				}
				GD.PrintErr($"--screenshot: gave up after five minutes, with {(still.Count == 0 ? "nothing holding at the end" : string.Join(", ", still))}; " +
					$"{screenshot} not written");
				tree.Quit(3);
				return;
			}
			await host.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
			settled = wiki?.PageWaits == true ? 0 : settled + 1;
		}
		await host.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		Error error = viewport.GetTexture().GetImage().SavePng(screenshot);
		GD.Print(error == Error.Ok ? $"Saved {screenshot}" : $"Could not save {screenshot}: {error}");
		tree.Quit();
	}

	/// <summary>
	/// <c>--export-video=</c>'s video of the war, written with the clock stopped for good - nothing of the game runs while
	/// the record is read - and then the game quits (docs/mechanics/video.md): with 1 where it was not written, the install
	/// refused or the making thrown out of, and never left running.
	/// </summary>
	private async System.Threading.Tasks.Task ExportVideo(string output)
	{
		SceneTree tree = GetTree();
		int code = 1;
		try
		{
			_simulation.Pace.Stop();
			// The format by the name's extension - .webm always, .mp4 by ffmpeg or Windows' encoder, a folder only where the
			// name ends in a slash - and anything else refused (video.md, section 1).
			OpenHOI3.Interface.Wiki.Video.CWikiVideoEncoders encoders = Screens.CWikiVideoDialog.Encoders(Argument("--video-ffmpeg="));
			if (OpenHOI3.Interface.Wiki.Video.CWikiVideoPlan.Target(output, null, encoders,
				new OpenHOI3.Interface.Wiki.CWikiWords(_localisation.Localise), out string? refused) is not { } target)
			{
				GD.PrintErr($"--export-video: {output}: {refused}");
				return;
			}
			// As the dialog's: never into the install, and never over what is there - " (2)" and on (video.md, section 1).
			if (OpenHOI3.Interface.Wiki.Video.CWikiVideoPlan.Switched(target.Path, _directories.GameRoot, System.OperatingSystem.IsWindows()) is not { } free)
			{
				GD.PrintErr($"--export-video: {output} is inside the game's install, which is never written to: choose another folder");
				return;
			}
			if (free != target.Path)
			{
				GD.Print($"--export-video: {output} is there already: writing {free}");
			}
			code = await ExportVideoTo(free, target.Format, encoders) ? 0 : 1;
		}
		catch (System.Exception failed)
		{
			GD.PrintErr($"--export-video: FAILED: {failed}");
		}
		finally
		{
			// The ordinary quit, the tree let go as any game's is: the film is closed and ffmpeg has finished by now
			// (video.md, section 7, on why no exit is forced after it).
			tree.Quit(code);
		}
	}

	/// <summary><see cref="ExportVideo"/>'s making, to the path chosen; whether every frame was written.</summary>
	private async System.Threading.Tasks.Task<bool> ExportVideoTo(string output, OpenHOI3.Interface.Wiki.Video.EWikiVideoFormat format,
		OpenHOI3.Interface.Wiki.Video.CWikiVideoEncoders encoders)
	{
		Vector2I size = new(1920, 1080);
		if (Argument("--video-size=") is { } asked && asked.Split('x') is { Length: 2 } parts
			&& int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int width)
			&& int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int height) && width >= 64 && height >= 64)
		{
			// Even, as H.264's colours ask.
			size = new Vector2I(width & ~1, height & ~1);
		}
		// The shading and what is drawn over the land, as the dialog offers them; a name of neither refused.
		string shadingName = Argument("--video-shading=") ?? "factions", overlayName = Argument("--video-overlay=") ?? "numbers";
		if (OpenHOI3.Interface.Wiki.Video.CWikiVideoPlan.ShadingNamed(shadingName) is not { } shading)
		{
			GD.PrintErr($"--video-shading={shadingName}: no such shading - mixed, political or factions");
			return false;
		}
		if (OpenHOI3.Interface.Wiki.Video.CWikiVideoPlan.OverlayNamed(overlayName) is not { } overlay)
		{
			GD.PrintErr($"--video-overlay={overlayName}: no such overlay - numbers, counters, counters-and-numbers or nothing");
			return false;
		}
		// The war's days a second and the film's frames a second, apart: a frame a day where they are the same.
		if (OpenHOI3.Interface.Wiki.Video.CWikiVideoPlan.Rate(Argument("--video-speed="), OpenHOI3.Interface.Wiki.Video.CWikiVideoPlan.DefaultDaysPerSecond,
			OpenHOI3.Interface.Wiki.Video.CWikiVideoPlan.MostDaysPerSecond) is not { } daysPerSecond)
		{
			GD.PrintErr($"--video-speed={Argument("--video-speed=")}: the days a second are a whole number from 1 to {OpenHOI3.Interface.Wiki.Video.CWikiVideoPlan.MostDaysPerSecond}");
			return false;
		}
		if (OpenHOI3.Interface.Wiki.Video.CWikiVideoPlan.Rate(Argument("--video-fps="), OpenHOI3.Interface.Wiki.Video.CWikiVideoPlan.DefaultFramesPerSecond,
			OpenHOI3.Interface.Wiki.Video.CWikiVideoPlan.MostFramesPerSecond) is not { } fps)
		{
			GD.PrintErr($"--video-fps={Argument("--video-fps=")}: the frames a second are a whole number from 1 to {OpenHOI3.Interface.Wiki.Video.CWikiVideoPlan.MostFramesPerSecond}");
			return false;
		}
		if (OpenHOI3.Interface.Wiki.Video.CWikiVideoFit.ZoomOf(Argument("--video-zoom=")) is not { } zoom)
		{
			GD.PrintErr($"--video-zoom={Argument("--video-zoom=")}: the zoom is a whole number from {OpenHOI3.Interface.Wiki.Video.CWikiVideoFit.LeastZoom} to {OpenHOI3.Interface.Wiki.Video.CWikiVideoFit.MostZoom}");
			return false;
		}
		// The MP4's preset (video.md, section 1, The presets), and the estimate by samples where asked or where Discord's
		// hangs on Low's: Discord where Low already fits is made as Low, as the dialog greys it.
		string presetName = Argument("--video-preset=") ?? "normal";
		if (OpenHOI3.Interface.Wiki.Video.CWikiVideoPresets.Named(presetName) is not { } askedPreset)
		{
			GD.PrintErr($"--video-preset={presetName}: no such preset - quality, normal, low or discord");
			return false;
		}
		bool byFfmpeg = format == OpenHOI3.Interface.Wiki.Video.EWikiVideoFormat.Mp4 && encoders.Mp4ByFfmpeg;
		OpenHOI3.Interface.Wiki.Video.EWikiVideoPreset preset = byFfmpeg ? askedPreset : OpenHOI3.Interface.Wiki.Video.EWikiVideoPreset.Normal;
		bool estimateOnly = UserArguments().Contains("--video-estimate-only");
		// The estimate by samples is ffmpeg's MP4's alone: asked for with nothing made, there is nothing to do for any
		// other film - said and refused, and not the whole film made as though the switch were not there.
		if (estimateOnly && !byFfmpeg)
		{
			GD.PrintErr("--video-estimate-only: a size is estimated by samples only for an MP4 made by ffmpeg; nothing estimated, nothing made");
			return false;
		}
		// A lower limit than Discord's, in bytes, to try the packing on a short film (video.md, section 1, The presets).
		long discordLimit = long.TryParse(Argument("--video-discord-limit="), NumberStyles.None, CultureInfo.InvariantCulture, out long limitAsked) && limitAsked > 0
			? limitAsked : OpenHOI3.Interface.Wiki.Video.CWikiVideoDiscord.Limit;
		double caption = double.TryParse(Argument("--video-caption="), NumberStyles.Float, CultureInfo.InvariantCulture, out double held) && held > 0 ? held : 2.6;
		// The country played reads the Wiki under the game's rule on its intelligence: a film of a restricted game ends a year
		// before the game's day, and one with nothing before that is refused (video.md, section 8).
		long? until = OpenHOI3.Interface.Wiki.Video.CWikiVideoPlan.LastHourFor(new OpenHOI3.Interface.Wiki.CWikiAccess(State,
			new OpenHOI3.Interface.Wiki.CWikiRecord(State, new OpenHOI3.Interface.Wiki.CWikiWords(_localisation.Localise)) { Map = Map },
			Player?.Tag.Value ?? "", endGame: false));
		Screens.CWikiVideoExport Export(OpenHOI3.Interface.Wiki.Video.EWikiVideoPreset made, int framesASecond,
			OpenHOI3.Interface.Wiki.Video.CWikiVideoDiscord? film = null, IReadOnlyList<OpenHOI3.Interface.Wiki.Video.EWikiVideoPreset>? samples = null,
			string sampleFolder = "") => new()
		{
			Preset = made,
			Discord = film,
			SamplePresets = samples,
			SampleFolder = sampleFolder,
			// The credit's checksum for a film; an estimate's samples are not kept.
			Directories = samples is null ? _directories : null,
			Zoom = zoom,
			Shading = shading,
			Overlay = overlay,
			Counters = () => _mapView?.Counters?.WikiCounters,
			State = State,
			Map = Map,
			Localise = _localisation.Localise,
			Surface = _mapView?.Surface3D,
			Output = output,
			Area = Argument("--video-area=") ?? "europe",
			From = Argument("--video-from=") ?? "",
			To = Argument("--video-to=") ?? "",
			Until = until,
			Fps = framesASecond,
			DaysPerSecond = daysPerSecond,
			Size = new Vector2I(OpenHOI3.Interface.Wiki.Video.CWikiVideoPresets.Drawn(made, size.X, size.Y).Width,
				OpenHOI3.Interface.Wiki.Video.CWikiVideoPresets.Drawn(made, size.X, size.Y).Height),
			FilmSize = size,
			CaptionSeconds = caption,
			Format = format,
			Ffmpeg = encoders.Ffmpeg,
			Busy = () => GameBusy,
		};
		OpenHOI3.Interface.Wiki.Video.CWikiVideoDiscord? discord = null;
		if (byFfmpeg && (preset == OpenHOI3.Interface.Wiki.Video.EWikiVideoPreset.Discord || estimateOnly || UserArguments().Contains("--video-estimate")))
		{
			string folder = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(output)) ?? ".",
				".openhoi-estimate-" + System.Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
			long low = 0;
			int frames = 0;
			foreach (IReadOnlyList<OpenHOI3.Interface.Wiki.Video.EWikiVideoPreset> sampled in OpenHOI3.Interface.Wiki.Video.CWikiVideoSampling.Samplings(preset))
			{
				Screens.CWikiVideoExport sampler = Export(sampled[0], fps, samples: sampled, sampleFolder: folder);
				AddChild(sampler);
				bool sampledAll;
				try
				{
					sampledAll = await sampler.Run();
				}
				finally
				{
					sampler.QueueFree();
					Screens.CWikiVideoEstimator.DropFolder(folder);
				}
				if (!sampledAll)
				{
					return false;
				}
				frames = sampler.Frames;
				if (sampler.Sampled.TryGetValue(OpenHOI3.Interface.Wiki.Video.EWikiVideoPreset.Low, out List<OpenHOI3.Interface.Wiki.Video.CMp4Frames>? lows))
				{
					low = OpenHOI3.Interface.Wiki.Video.CWikiVideoSampling.Estimate(lows, frames);
				}
			}
			preset = OpenHOI3.Interface.Wiki.Video.CWikiVideoPresets.Made(preset, low, discordLimit);
			if (preset == OpenHOI3.Interface.Wiki.Video.EWikiVideoPreset.Discord)
			{
				discord = OpenHOI3.Interface.Wiki.Video.CWikiVideoDiscord.For(frames / (double)fps, fps, size.X, size.Y, discordLimit);
				GD.Print($"--export-video: discord: low about {low:#,0} bytes, over the limit: the film {discord.Width}x{discord.Height} at {discord.Fps} a second");
			}
			else if (askedPreset == OpenHOI3.Interface.Wiki.Video.EWikiVideoPreset.Discord)
			{
				GD.Print($"--export-video: discord: low about {low:#,0} bytes already fits: made as low");
			}
			if (estimateOnly)
			{
				return true;
			}
		}
		Screens.CWikiVideoExport export = Export(preset, discord?.Fps ?? fps, discord);
		AddChild(export);
		// Nobody plays while a film is made from a save: the game's own map is not drawn beside each frame, its 3D world
		// nor its 2D layers. The film's off-screen view has a world of its own and draws on (video.md, section 6).
		Viewport window = GetViewport();
		bool drew3D = !window.Disable3D;
		window.Disable3D = true;
		bool mapShown = _mapView?.Visible == true;
		if (_mapView is not null)
		{
			_mapView.Visible = false;
		}
		try
		{
			return await export.Run();
		}
		finally
		{
			if (IsInstanceValid(window))
			{
				window.Disable3D = !drew3D;
			}
			if (_mapView is not null && IsInstanceValid(_mapView))
			{
				_mapView.Visible = mapShown;
			}
		}
	}

	/// <summary>The clicks of <c>--click=</c>, played into the session's viewport (<see cref="Debug.CClickScript"/>).</summary>
	private System.Threading.Tasks.Task Click(string points)
	{
		// This session, or in a playback the one there is by then: none where it could not be loaded.
		CSession? Now() => Script is null ? this : Script.Session;
		return new Debug.CClickScript(GetParent(), () => Now()?.RunScriptHour() == true, name => Now()?.SaveBySwitch(name),
			name => Now()?.PerfPhase(name), look => Now()?.ChooseLook(look), written => Now()?.FireBySwitch(written))
		{
			Aimed = () => Now()?._frameLog?.StartAfterWriting(),
			Waits = () => Script?.Waits == true,
		}.Run(points);
	}

	/// <summary>An hour of a script's <c>h48</c>, answering whether the game may go on.</summary>
	private bool RunScriptHour()
	{
		// A script's hours run with no frame between them: an autosave an earlier one decided on is written before the next.
		MakeWantedSavesNow();
		return UnlessTheReplayEnds(() => _simulation.RunHours(1));
	}

	/// <summary>A script's <c>look:</c>: a theme of the declared interface's, or a density.</summary>
	private void ChooseLook(string look) => _gui?.UiLanguage?.ChooseByStep(look);

	/// <summary>The player's units of those names, several apart by '|', selected in turn, the first first; none for no name.</summary>
	private void SelectBySwitch(string names)
	{
		if (Player is not { } player)
		{
			return;
		}
		if (names.Length == 0)
		{
			_mapView.ChangeUnits(selection => selection.Clear());
			return;
		}
		bool any = false;
		foreach (string name in names.Split('|'))
		{
			if (player.AllUnits().FirstOrDefault(unit => unit.Name == name) is not { } unit)
			{
				GD.Print($"--select: no unit of the player's is called '{name}'.");
				continue;
			}
			if (!any)
			{
				_mapView.SelectUnit(unit);
			}
			else
			{
				_mapView.ChangeUnits(selection => selection.Add(unit, player.Tag));
			}
			any = true;
		}
	}

	/// <summary>The first battle of a kind, its window up: <c>land</c>, <c>naval</c> or <c>air</c> (a battle with a side in the air).</summary>
	private void ShowBattleBySwitch(string kind)
	{
		CCombat? battle = State.Combats.FirstOrDefault(each => kind switch
		{
			"naval" => each.Kind == ECombatKind.Naval,
			"air" => CAirCombatText.HasAirSide(each),
			_ => each.Kind == ECombatKind.Land && !CAirCombatText.HasAirSide(each),
		});
		if (battle is null)
		{
			GD.Print($"--combat: no {kind} battle in the game.");
			return;
		}
		GD.Print($"--combat: the {kind} battle in province {battle.Province}; every battle: "
			+ string.Join(", ", State.Combats.Select(each => $"{each.Kind} {each.Province}")));
		ShowCombat(battle);
	}

	/// <summary>
	/// Fires an event for the player, its trigger not asked: <c>--event=2602</c>, or with a province of his for a province's
	/// window, <c>--event=2602:1861</c>, or for another country, which answers it as the AI does, <c>--event=2001:SPR</c>.
	/// </summary>
	private void FireBySwitch(string written)
	{
		if (Player is null)
		{
			return;
		}
		string[] parts = written.Split(':');
		int province = 0;
		CCountryTag whose = Player.Tag;
		if (parts is ["select", var names])
		{
			SelectBySwitch(names);
			return;
		}
		if (parts is ["battle", var kind])
		{
			ShowBattleBySwitch(kind);
			return;
		}
		if (parts is ["offer", var from, ..] && CCountryTag.TryParse(from.ToUpperInvariant(), out CCountryTag proposer))
		{
			var offered = Sim.Agreements.EOfferKind.NonAggressionPact;
			if (parts.Length > 2 && !System.Enum.TryParse(parts[2], ignoreCase: true, out offered))
			{
				GD.Print($"--click: no offer is a '{parts[2]}'.");
				return;
			}
			var made = new Sim.Agreements.COffer(offered, proposer, Player.Tag, Sim.Agreements.EOfferStage.Proposed, true, State.TotalHours);
			_simulation.Post(new Sim.Commands.COfferCommand(offered != Sim.Agreements.EOfferKind.Trade ? made : made with
			{
				Deal = new Sim.Trade.CTradeDeal(proposer, Player.Tag, Sim.Trade.CTradeTerms.None
					.With(fromBlock: true, Sim.Economy.EGoods.Metal, 5000).With(fromBlock: false, Sim.Economy.EGoods.Money, 500)),
			}));
			if (!GameBusy)
			{
				_simulation.Pump();
			}
			return;
		}
		if (int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int id)
			&& (parts.Length < 2
				|| int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out province)
				|| CCountryTag.TryParse(parts[1].ToUpperInvariant(), out whose)))
		{
			_simulation.Post(new CFireEventCommand(id, whose, province));
			if (!GameBusy)
			{
				_simulation.Pump();
			}
		}
	}

	/// <summary>A <c>--click=</c> script's <c>perf:name</c>: a phase of <c>--perf=</c>'s measuring, and at <c>end</c> the sums and quit.</summary>
	private void PerfPhase(string name)
	{
		if (_frameLog is not { } log)
		{
			return;
		}
		if (name == "end")
		{
			log.WriteSummary();
			_frameLog = null;
			GetTree().Quit();
			return;
		}
		log.Phase(name);
	}

	/// <summary>Saves the game now under that name in the folder of saves, as the menu's Save Game does: <c>--save=</c>'s.</summary>
	private void SaveBySwitch(string name)
	{
		string path = System.IO.Path.Combine(_directories.UserFolder, Content.Saves.CSaveFiles.FolderFor(_directories),
			Content.Saves.CSaveFiles.FileName(name) ?? "switch.hoi3");
		// A game played back drains its queue only as its recording did: it is saved as it stands (docs/replay.md, section 13).
		if (State.Replay is not { IsReplaying: true })
		{
			_simulation.Pump();
		}
		_simulation.MarkSaved();
		bool compress = Content.Settings.CEnhancedSettingsFile.CompressSaves(_directories);
		Content.Saves.CSaveFiles.Write(State, _localisation.Localise, path, compress);
		GD.Print($"--save: {path}" + (compress ? ", compressed" : "") + (State.ReplayLink is { } link ? $", at {link.Text} of its recording." : "."));
	}

	/// <summary>What the console's commands ask of the running game.</summary>
	private sealed class CConsoleHost : IConsoleHost
	{
		private const string WireframesAsked = "openhoi3_wireframes";

		private readonly CSession _session;

		public CConsoleHost(CSession session)
		{
			_session = session;
		}

		public CGameState State => _session.State;

		public CCountry? Player => _session.Player;

		public IReadOnlyList<int> SelectedProvinces => _session._mapView.SelectedProvinces;

		public bool TooltipsOn
		{
			get => _session._tooltips?.Enabled ?? true;
			set
			{
				if (_session._tooltips is not null)
				{
					_session._tooltips.Enabled = value;
				}
			}
		}

		public bool TooltipDebug
		{
			get => _session._tooltipDebug;
			set => _session._tooltipDebug = value;
		}

		public bool ContinentPainting
		{
			get => _session._mapView.ContinentPainting;
			set => _session._mapView.ContinentPainting = value;
		}

		public void Post(CCommand command)
		{
			_session._simulation.Post(command);
			_session._simulation.Pump();
		}

		public void CopyToClipboard(string text) => DisplayServer.ClipboardSet(text);

		public CUnit? SelectedUnit => _session._mapView.Units.First;

		// Not between several machines: the console's commands are no player's orders (docs/multiplayer.md, section 6).
		public bool TakesCommands => _session._simulation.TakesCommands && _session.Net is null;

		public int RenderLayers
		{
			get => _session._mapView.RenderLayers;
			set => _session._mapView.RenderLayers = value;
		}

		public int ModeLayers => _session._mapView.ModeLayers;

		public bool Fullscreen
		{
			get => DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
			set => DisplayServer.WindowSetMode(value ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
		}

		public bool Wireframe
		{
			get => _session._wireframe;
			set
			{
				_session._wireframe = value;
				// A mesh has its lines only if it is made after this, so the first time everything is made again.
				if (value && !RenderingServer.Singleton.HasMeta(WireframesAsked))
				{
					RenderingServer.Singleton.SetMeta(WireframesAsked, true);
					RenderingServer.SetDebugGenerateWireframes(true);
					_session.CallDeferred(MethodName.HandOver);
					return;
				}
				_session.GetViewport().DebugDraw = value ? Viewport.DebugDrawEnum.Wireframe : Viewport.DebugDrawEnum.Disabled;
			}
		}

		public bool EffectExists(string name)
		{
			return System.IO.File.Exists(_session._directories.Resolve(name)) || System.IO.File.Exists(_session._directories.Resolve("gfx/FX/" + name));
		}

		public void ShowCountryPlayed() => _session.CallDeferred(MethodName.HandOver);

		public void ReloadInterface()
		{
			_session._readInterfaceAgain = true;
			_session.CallDeferred(MethodName.HandOver);
		}

		public string NextSong() => _session.Music?.NextSong() ?? "";

		public void RefreshMapColours() => _session._mapView.RefreshColours();

		public void WriteDetailedLog(string name)
		{
			string path = System.IO.Path.Combine(_session._directories.UserFolder, "logs", name + ".log");
			System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
			Content.Saves.CSaveFiles.Write(_session.State, _session._localisation.Localise, path);
		}

		public void SetLeastHeight(int height) => _session._mapView.SetLeastHeight(height);

		public void Log(string line) => GD.Print(line);

		public string AiDebug(CCountry? country)
		{
			Debug.AiDebug.CAiDebugWindow window = _session.AiDebugWindow();
			if (country is not null)
			{
				window.Open(country.Tag);
				return "AI debugger on " + country.Name + " (Shift+5 shows and hides it)";
			}
			return window.Toggle() ? "AI debugger opened (Shift+5 shows and hides it)" : "AI debugger closed";
		}
	}
}
