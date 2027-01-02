using System;
using System.Collections.Generic;
using OpenHOI3.Content.Headless;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Frontend;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Saves;
using OpenHOI3.Content.Settings;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Lua;
using OpenHOI3.Map;
using OpenHOI3.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.FrontEnd;

/// <summary>
/// The front end: the main menu and the lobby, with the political map of the world the lobby offers behind them - hidden
/// under the main menu's backdrop, seen behind the lobby. It holds that world - the start, or a save loaded - and makes the
/// game Play asks for, handing it over with all it read. A new one each visit, as the original makes one. See
/// <c>docs/mechanics/frontend.md</c>; <c>reversing/findings/FINDINGS-frontend.md</c>.
/// </summary>
public partial class CFrontEnd : Node
{
	private CDirectorySettings _directories = null!;
	private CLocalisation _localisation = null!;
	private CCountries _countries = null!;
	private CMap _map = null!;
	private CAiScripts? _aiScripts;
	private CGuiContext _gui = null!;
	private CMapView? _mapView;
	private System.Collections.Generic.IReadOnlyList<Content.Map.CQuadTile>? _quadTiles;
	private CMapCache? _mapCache;
	private CMainMenu _menu = null!;
	private CLobby _lobby = null!;
	private CLobbyOptions? _lobbyOptions;
	private CGameOptionsWindow? _options;
	private Gfx.CBrightnessLayer? _brightness;
	private bool _handedOver;

	/// <summary>The world the lobby offers: the start's, or the save's that was chosen.</summary>
	public CGameState World { get; private set; } = null!;

	/// <summary>Whether <see cref="World"/> came from a save.</summary>
	public bool SaveLoaded { get; private set; }

	/// <summary>The historical bookmarks of <c>common/bookmarks.txt</c>, in its order: the lobby's Historical Start rows.</summary>
	public System.Collections.Generic.IReadOnlyList<CBookmark> Bookmarks { get; private set; } = Array.Empty<CBookmark>();

	/// <summary>The bookmark chosen, whose date the world stands at; null with none chosen (docs/mechanics/bookmarks.md).</summary>
	public CBookmark? Bookmark { get; private set; }

	/// <summary>The Quick Start pressed, whose game <see cref="Prepare"/> makes in place of the lobby's; null for Play.</summary>
	private CQuickStart? _quickStart;

	/// <summary>
	/// An observer game asked for, which <see cref="Prepare"/> makes with nobody playing: the mod's set-up and the answers as
	/// chosen (<c>docs/mechanics/observer.md</c>); null for any other.
	/// </summary>
	private (Content.Headless.CHeadlessSetup Setup, List<KeyValuePair<int, string>> Answers)? _observe;

	/// <summary>The window an observer game's choices are asked in.</summary>
	private CObserverSetupWindow? _observerSetup;

	/// <summary>
	/// The difficulty and game mode the Options panel has chosen: the world's as it is made or loaded, the panel's after,
	/// and the game's at Play (frontend.md, section 4).
	/// </summary>
	public Sim.Settings.CGamePlaySettings ChosenPlay { get; } = new();

	/// <summary>What the Options panel has the player hand to the AI, on the same terms as <see cref="ChosenPlay"/>.</summary>
	public Sim.Settings.CPlayerAutomation ChosenAutomation { get; } = new();

	public CGuiContext Gui => _gui;

	/// <summary>The program's keeper of the map's surface, which the game Play makes takes it from (CMapSurfaceKeeper).</summary>
	public required CMapSurfaceKeeper Surfaces { get; init; }

	public CDirectorySettings Directories => _directories;

	/// <summary>The player's settings, read as the front end comes up and written by the settings window's Apply.</summary>
	public CUserSettings Settings { get; private set; } = CUserSettings.Default;

	/// <summary>
	/// Play pressed for the country chosen: the game is to be made, by <see cref="Prepare"/> on the loading screen, and
	/// handed over (frontend.md, section 3; <c>docs/mechanics/loadingscreen.md</c>).
	/// </summary>
	public event Action<CCountryTag?>? PlayRequested;

	/// <summary>Has to be called before the node enters the tree.</summary>
	/// <param name="content">What the front end is made from, read under the loading screen.</param>
	/// <param name="first">Whether this is the front end the program came up on, which alone plays <c>--click=</c>.</param>
	public void Setup(CDirectorySettings directories, CFrontEndContent content, bool first = false)
	{
		_directories = directories;
		_content = content;
		_first = first;
	}

	private bool _first;
	private CFrontEndContent _content = null!;

	/// <summary>
	/// The main menu's version label: ours and the engine's own version, with the original's four letters, and the
	/// frontmost mod's localised name where one is played (which of several the original names is not read).
	/// </summary>
	public string VersionLabel => Interface.Screens.CVersionText.Label(_content.Checksum,
		_directories.Mods.Count > 0 ? _content.Localisation.Localise(_directories.Mods[0].Name) : null, _playChecksum,
		EngineVersion);

	/// <summary>
	/// The engine's own version, by the <c>engine.txt</c> beside the program; empty for one run from its sources. Asked
	/// once, on the main thread, the engine's calls being that thread's.
	/// </summary>
	private string EngineVersion => _engineVersion ??= Content.Launch.CEngineFile.VersionBeside(OS.GetExecutablePath());

	private string? _engineVersion;

	/// <summary>
	/// Our own play checksum as a player is shown it, after the original's letters once it is worked out - some seconds,
	/// beside the menu (checksum.md, section 8): two players who would share a game set theirs beside each other.
	/// </summary>
	private string? _playChecksum;

	/// <summary>
	/// The lobby's checksum: the name and the four letters alone, as the original writes it there - never the mod's name,
	/// which only the main menu's label carries, nor our play checksum (frontend.md, section 3).
	/// </summary>
	public string LobbyVersionLabel => Interface.Screens.CVersionText.Label(_content.Checksum);

	private System.Threading.Tasks.Task<(string Label, string Hash, System.Collections.Generic.IReadOnlyList<string> Files)>? _playChecksumWork;

	/// <summary>
	/// The play checksum worked out as the front end's files were read, in hexadecimal - what a recording keeps of the
	/// files it was made with (docs/replay.md, section 17) - or null until it is worked out.
	/// </summary>
	public string? PlayHash => _playChecksumWork is { IsCompletedSuccessfully: true } work ? work.Result.Hash : null;

	/// <summary>The files that checksum was made of, a line each (checksum.md, section 8), or null until it is worked out.</summary>
	public System.Collections.Generic.IReadOnlyList<string>? PlayFiles =>
		_playChecksumWork is { IsCompletedSuccessfully: true } work ? work.Result.Files : null;

	/// <summary>The play checksum taken as its work ends, and written on the main menu and in the lobby.</summary>
	private void ShowPlayChecksum()
	{
		// The engine's own version is asked on this thread, the engine's calls being the main thread's.
		string engineVersion = _playChecksumWork is null ? EngineVersion : "";
		_playChecksumWork ??= System.Threading.Tasks.Task.Run(() =>
		{
			// Every file that went in, with its length and its own hash, written beside the logs: two players whose
			// figures differ set the two files beside each other (checksum.md, section 8; tools/checksumdiff.py).
			var listed = new System.Collections.Generic.List<string>();
			byte[] hash = Content.Checksum.CPlayChecksum.Compute(Content.Checksum.CChecksumSearchPath.ForPlay(_directories),
				engineVersion, Content.Rules.CRulesReader.Read(_directories, _ => { }).Text, listed).Hash;
			try
			{
				string folder = Content.Logs.CLogFiles.Folder(_directories);
				System.IO.Directory.CreateDirectory(folder);
				System.IO.File.WriteAllLines(System.IO.Path.Combine(folder, "openhoi3_checksum.txt"), listed);
			}
			catch (System.Exception failed) when (failed is System.IO.IOException or System.UnauthorizedAccessException)
			{
				// The figure is shown all the same.
			}
			return (Content.Checksum.CPlayChecksum.Label(hash), System.Convert.ToHexString(hash),
				(System.Collections.Generic.IReadOnlyList<string>)listed);
		});
		if (_playChecksum is null && _playChecksumWork.IsCompletedSuccessfully)
		{
			_playChecksum = _playChecksumWork.Result.Label;
			ShownPlayChecksum = _playChecksum;
			_menu.ShowVersion(VersionLabel);

		}
	}

	/// <summary>
	/// The play checksum the main menu last showed, kept past the front end for the Wiki's page about itself
	/// (wiki.md, section 4, About the Wiki); null where no menu showed one this run.
	/// </summary>
	public static string? ShownPlayChecksum { get; private set; }

	/// <summary>
	/// The play checksum worked out again, as a lobby is hosted or a host is joined, written in the menu's place of the
	/// one worked out at the start: a file changed since then is in the figure machines are let in by, and what is
	/// shown has to be that figure (docs/multiplayer.md, section 15).
	/// </summary>
	public void ShowPlayChecksum(string token)
	{
		string digits = Sim.Multiplayer.CPlayToken.Play(token);
		if (digits.Length < 8)
		{
			return;
		}
		_playChecksum = digits[..4] + "-" + digits[4..8];
		ShownPlayChecksum = _playChecksum;
		_menu.ShowVersion(VersionLabel);
	}

	/// <summary>
	/// The world and its map made, its surface's meshes with it, before the front end enters the tree: a step of the loading
	/// screen of its own, so that the window draws a frame between it and the rest (<c>loadingscreen.md</c>, section 3).
	/// Done by entering where it was not called.
	/// </summary>
	public void PrepareMap()
	{
		if (_mapView is not null)
		{
			return;
		}
		var clock = Stopwatch.StartNew();
		Settings = _content.Settings;
		_localisation = _content.Localisation;
		_countries = _content.Countries;
		_map = _content.Map;
		_aiScripts = _content.AiScripts;
		_gui = _content.Gui;
		_mapCache = _content.Cache;
		_quadTiles = _content.Tiles;
		World = _content.TakeWorld();
		SaveLoaded = false;
		ShowOnMap(World);
		Bookmarks = _content.Bookmarks;
		Bookmark = null;
		GD.Print($"Front end's map made in {clock.ElapsedMilliseconds} ms.");
	}

	/// <summary>
	/// The next way of drawing the map's surface nothing has made yet, made now: the loading screen's step, so that the lobby
	/// does not stop on them (<c>loadingscreen.md</c>, section 3). False once all are made.
	/// </summary>
	public bool PrepareMapStep() => _mapView?.Surface3D?.PrepareNow() == true;

	/// <summary>
	/// The lobby going, as Play was pressed, over so many seconds before the loading screen comes up: nothing in it answers
	/// the mouse any more, its window plays its going (<see cref="CLobby.Leaving"/>), and the map goes down into blur and on
	/// into black, so that the loading screen comes up out of the dark (<c>frontendlook.md</c>, section 3).
	/// </summary>
	public async System.Threading.Tasks.Task Leave(float seconds)
	{
		// A way there or back not yet over is at its end: what goes now is the one that is up.
		_lobbyEntrance?.Finish();
		// Continue goes from the main menu, Play from the lobby: whichever is up plays its going.
		if (_lobbyOpen)
		{
			_lobby?.Leaving();
		}
		else
		{
			_menu.Leaving(seconds);
		}
		if (!OpenHOI3.Gui.CInterfaceMotion.Animations)
		{
			return;                                         // nothing goes: what follows is there at once
		}
		ulong start = Time.GetTicksUsec();
		while (IsInsideTree())
		{
			float t = (Time.GetTicksUsec() - start) / 1_000_000f / seconds;
			if (t >= 1f)
			{
				break;
			}
			if (_mapView is not null)
			{
				// Blurring at once, darkening slowly and then to black, the way a strike's glare goes.
				_mapView.Focus = (6f * Mathf.Min(1f, t * 2.5f), Mathf.Min(1f, t * t * 1.25f));
			}
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		}
		if (_mapView is not null)
		{
			_mapView.Focus = (6f, 1f);
		}
	}

	/// <summary>A window of the lobby's options taken into the lobby's own, where the mod's declaration of that places it.</summary>
	public bool LobbyTakesIn(Gui.CGuiWindow window) => _lobby?.TakesIn(window) == true;

	/// <summary>
	/// The lobby shown or hidden again behind the loading screen, unopened, so that its first frames - shaders compiled, faces
	/// laid out - are drawn where nobody sees them (<c>loadingscreen.md</c>, section 3).
	/// </summary>
	public void DrawLobbyUnseen(bool shown)
	{
		if (_lobby is not null)
		{
			_lobby.Visible = shown;
		}
	}

	public override void _Ready()
	{
		var clock = Stopwatch.StartNew();
		PrepareMap();
		Callable.From(() => GD.Print($"Front end ready in {clock.ElapsedMilliseconds} ms.")).CallDeferred();

		var layer = new CanvasLayer { Name = "Interface" };
		AddChild(layer);
		_menu = new CMainMenu();
		_menu.Setup(_gui, VersionLabel, LobbyVersionLabel, () =>
		{
			string path = _directories.Resolve(Interface.Screens.CCreditsText.File);
			return System.IO.File.Exists(path) ? System.IO.File.ReadAllBytes(path) : null;
		});
		// A mod's main menu, where it declares one (frontendlook.md, section 4).
		if (Look.MainMenu is { } menuLook)
		{
			_menu.SetLook(menuLook, _directories, () => Settings);
		}
		// The Quick Start panel first where the settings say simple, as the original picks its first view (bookmarks.md,
		// section 4); the toggle keeps simple in step.
		_menu.Begin(Settings.Simple);
		_menu.Switched += quick => Settings = Settings with { Simple = quick };
		_menu.QuickStartPressed += QuickStart;
		_menu.ContinuePressed += ContinueNewest;
		layer.AddChild(_menu);
		// Once the menu has made its windows, as it enters the tree.
		FillContinue();
		_lobby = new CLobby();
		_lobby.Setup(this);
		layer.AddChild(_lobby);
		_lobbyOptions = new CLobbyOptions();
		_lobbyOptions.Setup(this);
		layer.AddChild(_lobbyOptions);
		_lobbyOptions.Changed += line => _lobby.Say(line);
		if (Look.Lobby is not null)
		{
			_lobbyEntrance = new CLobbyEntrance();
			layer.AddChild(_lobbyEntrance);
		}
		_lobbyOptions.Imported += () => _lobby.ShowSavedGames();
		_observerSetup = new CObserverSetupWindow();
		_observerSetup.Setup(_gui, () => WhyNotObserve() is null && !SaveLoaded);
		layer.AddChild(_observerSetup);
		_observerSetup.Started += chosen =>
		{
			RememberObserverChoices(chosen.ToRemember());
			LaunchObserver(CHeadlessFile.Read(_directories), chosen.Answers());
		};
		_options = new CGameOptionsWindow();
		_options.Setup(_gui, () => Settings, settings => Settings = settings, CGameOptionsWindow.DisplayModes(Settings),
			CGameOptionsWindow.FrontEndWindowName);
		_options.SettingsPath = CUserSettingsReader.DefaultPath(_directories);
		_options.OwnSettingsPath = CEnhancedSettingsFile.DefaultPath(_directories);
		// An enhanced game's own options with them, kept in their own file; a game reads it as it starts (gameoptions.md, section 5).
		if (Content.Rules.CRulesReader.IsEnhanced(_directories))
		{
			_options.EnhancedPath = CEnhancedSettingsFile.DefaultPath(_directories);
			// The edge's scrolling, set there, is the lobby's map's at once.
			_options.EnhancedApplied += enhanced =>
			{
				if (_mapView is not null)
				{
					_mapView.EdgeScrolling = _lobbyOpen && enhanced.EdgeScrolling && !CSession.IsScriptedRun();
					_mapView.RightDrag = enhanced.RightDrag && Interface.Screens.CMotionRow.DeclaresRightDrag(_gui.Types.FindWindow);
				}
			};
		}
		layer.AddChild(_options);
		_options.HideWindow();
		// Closing the settings window clears simple and comes back to the main menu, as the original's does.
		_options.CloseRequested += () =>
		{
			_options.HideWindow();
			_menu.ShowMainMenu();
			_menu.ShowPanel(true);
		};
		// The player's settings are written as Apply stores them, so the game the front end hands over reads them so.
		_options.Applied += settings =>
		{
			CUserSettingsWriter.WriteFile(settings, settings.Path ?? CUserSettingsReader.DefaultPath(_directories));
			_brightness?.SetBrightness(CGameOptions.Brightness(settings.Gamma));
		};
		_options.GammaPreviewed += scale => _brightness?.SetBrightness(scale);

		_menu.SinglePlayerPressed += () =>
		{
			HostAs = null;
			OpenLobby();
		};
		// The multiplayer menu (frontend.md, section 8). Host's name given goes to the lobby there is, and the game Play
		// makes is hosted; an address given is the boot scene's to connect to, its lines written in the connect log.
		_menu.MultiplayerPressed += () => _menu.Multiplayer?.Show(Settings.LastPlayer);
		if (_menu.Multiplayer is { } multiplayer)
		{
			multiplayer.LastHost = () => Settings.LastHost;
			multiplayer.HostRequested += (player, game) =>
			{
				HostAs = player;
				HostedGameName = game;
				RememberPlayer(player);
				multiplayer.Hide();
				OpenLobby();
				// The lobby listens from the moment it is opened (docs/multiplayer.md, section 7).
				HostLobbyOpened?.Invoke();
			};
			multiplayer.JoinRequested += (player, address) =>
			{
				// The last host is set as the address is given; the file is written once a game is reached.
				Settings = Settings with { LastHost = address };
				JoinRequested?.Invoke(player, address);
			};
			multiplayer.ConnectCancelled += () => JoinCancelled?.Invoke();
		}
		_menu.SettingsPressed += () =>
		{
			_menu.ShowPanel(false);
			_options.Open();
		};
		_menu.ExitPressed += () => GetTree().Quit();
		_lobby.BackPressed += ShowMenu;
		_lobby.ChosenChanged += LightChosen;
		_lobby.ChosenChanged += ShowAreasOfChosen;
		// A client's choice of a country goes to the host, who gives it where nobody has it.
		_lobby.ChosenChanged += () =>
		{
			// Not where the game already runs: there the choice is said with Play, a click alone joining nothing.
			if (LobbyNet is Multiplayer.CNetClient client && _lobby.Chosen is { } tag && !_lobby.HotJoinMode)
			{
				client.Pick(tag);
			}
		};
		_lobby.JoinPressed += tag => (LobbyNet as Multiplayer.CNetClient)?.Pick(tag);
		// What is typed in the lobby's chat goes to every machine by way of the host, and comes back to this one's log.
		_lobby.ChatTyped += typed =>
		{
			switch (LobbyNet)
			{
				case Multiplayer.CNetHost host:
					host.SayTyped(PlayerName, typed);
					break;
				case Multiplayer.CNetClient client:
					client.SendChat(typed);
					break;
			}
		};
		_lobby.KickPressed += (name, ban) => (LobbyNet as Multiplayer.CNetHost)?.Kick(name, ban);

		var tooltips = new CTooltips();
		tooltips.Setup(_gui);
		AddChild(tooltips);
		// F11, the original front end's screenshot (docs/mechanics/screenshots.md); the map's picture is a game's.
		var pictureKeys = new Screenshots.CPictureKeys { Name = "PictureKeys" };
		pictureKeys.Setup(_directories, Localise);
		AddChild(pictureKeys);
		_brightness = new Gfx.CBrightnessLayer();
		AddChild(_brightness);
		_brightness.SetBrightness(CGameOptions.Brightness(Settings.Gamma));

		ShowMenu();
	}

	/// <summary>
	/// The front end shown, the loading screen gone: the developer's clicks played, by the first front end alone - after the
	/// screen, which would take them.
	/// </summary>
	public void Begin()
	{
		_menu?.Enter();
		if (_first)
		{
			RunClicks();
		}
	}

	/// <summary>What the mod declares of the front end's look (<c>docs/mechanics/frontendlook.md</c>); set before the node enters the tree.</summary>
	public Content.Frontend.CFrontEndLook Look { get; set; } = Content.Frontend.CFrontEndLook.None;

	/// <summary>The localisation the front end was made with, which the loading screen writes its lines from.</summary>
	public CLocalisation Localisation => _localisation;

	/// <summary>
	/// The Lua goes with the front end unless a game took it. Play takes the front end out of the tree before
	/// <see cref="Prepare"/> hands the Lua to the game, so a front end that has handed it over keeps hold of it till then.
	/// </summary>
	public override void _ExitTree()
	{
		// The surface goes on to the game, which makes what is left of it as it loads.
		if (_mapView?.Surface3D is { } surface)
		{
			surface.PrepareHeld = false;
		}
		if (_handedOver)
		{
			return;
		}
		if (_readingSave)
		{
			_scriptsGoAfterRead = true;
			return;
		}
		_aiScripts?.Dispose();
		_aiScripts = null;
	}

	/// <summary>The name the player hosts under, where Host brought the lobby up; null in a game of one.</summary>
	public string? HostAs { get; private set; }

	/// <summary>The name given the hosted game, as typed.</summary>
	public string HostedGameName { get; private set; } = "";

	/// <summary>An address given in the multiplayer menu: the player's name and the address.</summary>
	public event Action<string, string>? JoinRequested;

	/// <summary>The connect log's back pressed: a connection under way is to be dropped.</summary>
	public event Action? JoinCancelled;

	/// <summary>The multiplayer menu, whose connect log the boot scene writes in.</summary>
	public CMultiplayerMenu? Multiplayer => _menu.Multiplayer;

	/// <summary>
	/// The player's name kept as the settings' last player and the file written, once a lobby or a game is reached - where
	/// the original writes it, and the last host with it (<c>reversing/findings/FINDINGS-multiplayermenu.md</c>, section 2).
	/// </summary>
	public void RememberPlayer(string player)
	{
		Settings = Settings with { LastPlayer = player };
		CUserSettingsWriter.WriteFile(Settings, Settings.Path ?? CUserSettingsReader.DefaultPath(_directories));
	}

	/// <summary>
	/// This machine's part in the game between machines whose lobby this is (docs/multiplayer.md, section 7): a host's,
	/// set once its port is open, or a client's; null in a game of one.
	/// </summary>
	public Multiplayer.CNetGame? LobbyNet { get; set; }

	/// <summary>Host's name given and the lobby open: its port is to be opened.</summary>
	public event Action? HostLobbyOpened;

	/// <summary>The lobby of a game between machines left by its Back.</summary>
	public event Action? NetLobbyLeft;

	private int _lobbyVersionShown;
	private string _lobbyPlayersShown = "";

	/// <summary>
	/// A client's lobby: the lobby there is, showing the start the host has chosen and every player's country, its own
	/// player choosing one on the map; the options are the host's and are not shown.
	/// </summary>
	public void OpenLobbyAsClient(Multiplayer.CNetClient net, string player)
	{
		LobbyNet = net;
		_lobbyVersionShown = 0;
		RememberPlayer(player);
		_menu.Multiplayer?.Hide();
		_lobby.ClientMode = true;
		// A host whose game already runs says so in the bookmark's place: the country is then chosen here and joined
		// as with Play (docs/multiplayer.md, section 10).
		_lobby.HotJoinMode = net.LobbyBookmark == global::OpenHOI3.Multiplayer.CNetHost.RunningGame;
		OpenLobby();
		// The Options panel shows the host's choices, every arrow greyed (frontend.md, section 9).
		_lobbyOptionsShown = 0;
		if (_lobbyOptions is not null)
		{
			_lobbyOptions.ReadOnly = true;
		}
	}

	/// <summary>On a client: which of the host's sayings of its options the panel shows.</summary>
	private int _lobbyOptionsShown;

	/// <summary>The country whose player's areas the panel shows, where they are one country's: on a client, and over a save several people played.</summary>
	private CCountryTag? _areasShownFor;

	/// <summary>
	/// Another country chosen over a save several people played: the panel shows what that country's own player had handed
	/// over, and not what the save's host had (docs/multiplayer.md, section 16). A client's is <see cref="ShowHostOptions"/>'s.
	/// </summary>
	private void ShowAreasOfChosen()
	{
		if (LobbyNet is Multiplayer.CNetClient || !SaveLoaded || _lobby.Chosen is not { } chosen || chosen == _areasShownFor
			|| !Sim.Settings.CAutomation.SeveralPlayedSave(World))
		{
			return;
		}
		_areasShownFor = chosen;
		ChosenAutomation.CopyFrom(Sim.Settings.CAutomation.OfSave(World, chosen));
		_lobbyOptions?.Refresh();
	}

	/// <summary>The host's options, where it has said them, written into the panel of a client.</summary>
	private void ShowHostOptions(Multiplayer.CNetClient client)
	{
		_lobbyOptionsShown = client.LobbyOptionsVersion;
		if (client.LobbyOptions is { } values)
		{
			// The host's areas are its own player's; this machine's player has his own (docs/multiplayer.md, section 16).
			CLobbyOptions.Apply(values, ChosenPlay, new Sim.Settings.CPlayerAutomation());
		}
		_areasShownFor = _lobby.Chosen;
		ChosenAutomation.CopyFrom(_areasShownFor is { } own && Sim.Settings.CAutomation.SeveralPlayedSave(World)
			? Sim.Settings.CAutomation.OfSave(World, own) : new Sim.Settings.CPlayerAutomation());
		_lobbyOptions?.Refresh();
	}

	/// <summary>A host's lobby whose port is open: its chat names the port, for the players to be told. *Ours.*</summary>
	public void SayHosted(int port)
	{
		_lobby.Say($"Hosting on port §Y{port}§W.");
	}

	/// <summary>A host's lobby whose port could not be opened: its chat says so. *Ours.*</summary>
	public void SayNotHosted(int port, string why)
	{
		_lobby.Say($"§RPort {port} could not be opened§W: {why}");
	}

	/// <summary>
	/// A client's lobby whose host is gone, or that the host threw it out of: its chat says so once, and it stays as it
	/// is - nothing more comes, and nothing in it does anything - until its Back, as the original's does
	/// (frontend.md, section 9).
	/// </summary>
	public void SayLobbyIsDead(string key)
	{
		_lobby.Say(Localise(key));
	}

	private string Localise(string key) => _gui.Localisation.Localise(key);

	/// <summary>The chat lines that came from the other machines written in the lobby's chat log.</summary>
	private void WriteChat(System.Collections.Generic.List<Multiplayer.CLobbyChatLine> lines)
	{
		foreach (Multiplayer.CLobbyChatLine line in lines)
		{
			// A player's line is the name in yellow, the colour put back, a colon and what was typed; the lobby's own
			// lines are their keys with the player's name.
			// A country asked for that the running game has not: NOT_EXIST, with the country's name for its tag.
			string name = line.Key == "NOT_EXIST" && CCountryTag.TryParse(line.Name, out CCountryTag asked)
				? World.Country(asked)?.Name ?? line.Name : line.Name;
			// How far a save has come is yellow, and green once it is here, as the original's rows write it.
			string colour = line.Key != "SAVE_PROG" ? "" : line.Text == "100" ? "§G" : "§Y";
			_lobby.Say(line.Key is null ? "§Y" + line.Name + "§!: " + line.Text
				: colour + Interface.Text.CTextTemplate.Fill(Localise(line.Key), ("NAME", name), ("TAG", name), ("VALUE", line.Text))
					+ (colour.Length > 0 ? "§W" : ""));
		}
	}

	/// <summary>The lobby of a game between machines kept in step: a host says how its lobby stands, a client shows it.</summary>
	public override void _Process(double delta)
	{
		// The map's ways not made under a mod's animated menu, each stopping it; the lobby, where the map is seen, makes them.
		if (_mapView?.Surface3D is { } surface)
		{
			surface.PrepareHeld = Look.MainMenu?.Scene is not null && _menu is not null && _menu.Visible
				|| _lobbyEntrance?.Playing == true;
		}
		if (_lobby is null || _menu is null)
		{
			return;
		}
		ShowPlayChecksum();
		if (!_lobby.Visible)
		{
			return;
		}
		// The chat's box is shown between machines and hidden in a game of one.
		_lobby.ShowChatEdit(LobbyNet is not null && !_lobby.HotJoinMode);
		switch (LobbyNet)
		{
			case Multiplayer.CNetClient chatting:
				WriteChat(chatting.TakeChat());
				break;
			case Multiplayer.CNetHost hosting:
				WriteChat(hosting.TakeChat());
				break;
		}
		switch (LobbyNet)
		{
			case Multiplayer.CNetHost host:
			{
				host.SetLobby(_lobby.BookmarkIndex, PlayerName, _lobby.Chosen);
				host.SetOptions(CLobbyOptions.Values(ChosenPlay, ChosenAutomation));
				System.Collections.Generic.List<(string Name, CCountryTag? Country, bool Secondary)> players = host.LobbyPlayers();
				string shown = string.Join("&", players.Select(player => player.Name + "=" + player.Country?.Value + (player.Secondary ? "*" : "")));
				if (shown != _lobbyPlayersShown)
				{
					_lobbyPlayersShown = shown;
					_lobby.ShowPlayers(players, host: true);
				}
				// A save chosen here is sent to every machine in the lobby as it is chosen, as the original sends it,
				// and shown there; back on a bookmark, the lobby's line says which (docs/multiplayer.md, section 11).
				string? saved = SaveLoaded ? _loadedSavePath : null;
				if (saved != _lobbyViewPath)
				{
					_lobbyViewPath = saved;
					try
					{
						host.SetView(saved is null ? null : File.ReadAllBytes(saved), saved is null ? "" : Path.GetFileName(saved));
					}
					catch (IOException)
					{
						host.SetView(null);
					}
				}
				break;
			}
			case Multiplayer.CNetClient client:
				if (client.LobbyVersion != _lobbyVersionShown)
				{
					_lobbyVersionShown = client.LobbyVersion;
					_lobby.ShowHostBookmark(client.LobbyBookmark);
					_lobby.ShowPlayers(client.LobbyPlayers);
				}
				// A game the host sent to be looked at - its lobby's save, or the game that runs: loaded as this lobby's
				// world, its map the one a country is chosen on.
				if (client.LobbyGameVersion != _lobbyGameShown && client.LobbyGame is { } game)
				{
					_lobbyGameShown = client.LobbyGameVersion;
					string path = Path.Combine(Path.GetTempPath(), $"openhoi3_lobby_{System.Environment.ProcessId}.hoi3");
					try
					{
						File.WriteAllBytes(path, game);
						_lobby.ShowHostGame(path);
						File.Delete(path);
					}
					catch (IOException failed)
					{
						CDiagnostics.Warn($"The game the host sent for the lobby could not be shown: {failed.Message}");
					}
					// The panel is the game's as loaded - a running game's own choices - and then the host's, where its
					// lobby has said them since.
					ShowHostOptions(client);
					_lobby.ShowPlayers(client.LobbyPlayers);
				}
				if (client.LobbyOptionsVersion != _lobbyOptionsShown || _lobby.Chosen != _areasShownFor)
				{
					ShowHostOptions(client);
				}
				break;
		}
	}

	/// <summary>The save loaded into the lobby's world, where one is.</summary>
	private string? _loadedSavePath;

	/// <summary>What a recording made here is made with: the engine's version and the rules. Given by whoever owns the front end.</summary>
	public Func<string>? MadeWith { get; set; }

	/// <summary>
	/// Whether the game that led to the loaded save can be played back: null where no save is loaded, it names no
	/// recording, or its recordings cannot be followed to a start (docs/replay.md, section 11). Found as the save loads.
	/// </summary>
	public Content.Replays.CReplayProbe? LoadedReplay { get; private set; }

	/// <summary>The lobby's Watch replay: the game that led to that save is to be played back.</summary>
	public event Action<string, CCountryTag?>? ReplayRequested;

	public void WatchReplay()
	{
		if (LoadedSavePath is { } path && LoadedReplay is not null)
		{
			// Looked on through the country chosen on the lobby's map; with none chosen, through the one that played.
			ReplayRequested?.Invoke(path, _lobby?.Chosen);
		}
	}

	/// <summary>The player's own folder of saves, below which replays are exported and imported.</summary>
	public string SaveFolder => System.IO.Path.GetFullPath(
		System.IO.Path.Combine(_directories.UserFolder, CSaveFiles.FolderFor(_directories)));

	/// <summary>The file of the save loaded into the lobby, or null where its world is a new game's.</summary>
	public string? LoadedSavePath => SaveLoaded ? _loadedSavePath : null;

	/// <summary>On a host: the save last given the machines in the lobby to look at; null for none.</summary>
	private string? _lobbyViewPath;

	/// <summary>On a client: which of the games the host sent to be looked at is shown.</summary>
	private int _lobbyGameShown;

	/// <summary>The main menu on its backdrop, the lobby hidden; a loaded save is let go and the world is the start again.</summary>
	public void ShowMenu()
	{
		// A save still being read for the lobby left is not shown when it ends (LoadSaveAsync).
		_worldStamp++;
		HostAs = null;
		if (LobbyNet is not null)
		{
			// The lobby of a game between machines left: a host's closes it for every machine, a client's leaves it.
			LobbyNet = null;
			_lobby.ClientMode = false;
			_lobby.HotJoinMode = false;
			if (_lobbyOptions is not null)
			{
				_lobbyOptions.ReadOnly = false;
			}
			NetLobbyLeft?.Invoke();
		}
		bool open = _lobbyOpen;
		_lobbyOpen = false;
		if (_mapView is not null)
		{
			_mapView.EdgeScrolling = false;
		}
		// The menu comes back as the lobby came, where the mod declares that: over the lobby, which is put away once it is covered.
		if (open && Arrival is { } arrival)
		{
			_lobby.Going();
			_menu.ShowPanel(true);
			_menu.SetAway(false);
			_lobbyEntrance!.Back(arrival, _menu, _mapView, _lobby.Covered, PutLobbyAway);
			return;
		}
		_lobbyEntrance?.Finish();
		PutLobbyAway();
		_menu.SetAway(false);
		_menu.ShowPanel(true);
	}

	/// <summary>The lobby closed under the main menu, and what it showed let go.</summary>
	private void PutLobbyAway()
	{
		if (SaveLoaded)
		{
			MakeWorld();
		}
		_lobby.Close();
		if (_lobbyOptions is not null)
		{
			_lobbyOptions.Visible = false;
		}
		_observerSetup?.Shut();
		_mapView?.ClearSelection();
	}

	/// <summary>
	/// The lobby's arrival, where the mod declares one and it is played: a run a script drives has the lobby at once, unless
	/// <c>--animate</c> says otherwise.
	/// </summary>
	private CLobbyLook? Arrival => _lobbyEntrance is not null && (!CSession.IsScriptedRun() || CSession.UserArguments().Contains("--animate"))
		? Look.Lobby : null;

	/// <summary>
	/// Single Player: the main menu hidden and the lobby open on the start (frontend.md, section 3) - or, where the mod
	/// declares the lobby's arrival, the menu faded off the map as the camera comes up and the lobby's elements come in
	/// (frontendlook.md, section 7). A run a script drives has it at once, unless <c>--animate</c> says otherwise.
	/// </summary>
	private void OpenLobby()
	{
		_lobby.Open();
		_lobbyOpen = true;
		_mapView.EdgeScrolling = EdgeScrolling();
		// And by the right button, in an enhanced game whose mod declares the box for it (map.md, section 8).
		_mapView.RightDrag = Content.Rules.CRulesReader.IsEnhanced(_directories) && Interface.Screens.CMotionRow.DeclaresRightDrag(_gui.Types.FindWindow)
			&& CEnhancedSettingsFile.Read(CEnhancedSettingsFile.DefaultPath(_directories)).RightDrag;
		ShowOptions();
		if (Arrival is { } arrival)
		{
			_menu.SetAway(true);
			_lobbyEntrance!.Begin(arrival, _menu, _mapView,
				new Node[] { _lobby, _lobbyOptions ?? (Node)_lobby });
			return;
		}
		_menu.Visible = false;
	}

	/// <summary>The lobby's arrival, where the mod declares one.</summary>
	private CLobbyEntrance? _lobbyEntrance;

	/// <summary>
	/// The Options panel shown with the world's choices, as the original's shows it as the lobby opens and after each save
	/// loaded (<c>reversing/findings/FINDINGS-frontend.md</c>, C.1 and C.3).
	/// </summary>
	private void ShowOptions()
	{
		TakeOptions();
		if (_lobbyOptions is not null)
		{
			_lobbyOptions.Refresh();
			_lobbyOptions.Visible = true;
		}
	}

	/// <summary>The lobby's choices taken from the world shown, as its Options panel shows them; touches no engine object.</summary>
	private void TakeOptions()
	{
		// The rule on other files is the host's session's and in no save: it stays as it was chosen.
		bool otherFiles = ChosenPlay.AllowOtherFiles;
		bool recorded = ChosenPlay.RecordReplay;
		ChosenPlay.CopyFrom(World.GamePlay);
		ChosenPlay.AllowOtherFiles = otherFiles;
		// Whether the game is recorded is in no save either: a loaded save's is shown by whether it names a recording,
		// and a new game's stays as it was chosen (docs/replay.md, section 10).
		ChosenPlay.RecordReplay = SaveLoaded ? World.ReplayLink is not null : recorded;
		ChosenAutomation.CopyFrom(World.Automation);
		_areasShownFor = null;
	}

	/// <summary>
	/// The world at the defines' start date, made as for a new game up to its setting-up, and shown on the map, no bookmark
	/// chosen: what the start's tab makes of a save's world, as the original's reset does (bookmarks.md, section 2).
	/// </summary>
	public void MakeWorld()
	{
		MakeWorldAt(null);
		Bookmark = null;
	}

	/// <summary>
	/// A bookmark chosen: the world made at its date, held between the defines' start and end dates, as the original's
	/// lobby holds it, and shown on the map - unless the world from no save stands at that hour already (bookmarks.md,
	/// section 2).
	/// </summary>
	public void ChooseBookmark(CBookmark bookmark)
	{
		long first = (long)World.StartDate.DayNumber * CGameState.HoursPerDay;
		long last = (long)World.EndDate.DayNumber * CGameState.HoursPerDay;
		long hours = Math.Clamp(bookmark.Hours, first, Math.Max(first, last));
		Bookmark = bookmark;
		if (!SaveLoaded && World.TotalHours == hours)
		{
			return;
		}
		MakeWorldAt(hours);
	}

	/// <summary>
	/// The world made as for a new game up to its setting-up, at an hour or the defines' start date, from countries read
	/// afresh - the history is written onto them, so a world at another date cannot be made on the last one's - and shown.
	/// </summary>
	private void MakeWorldAt(long? hours)
	{
		var clock = Stopwatch.StartNew();
		CGameState before = World;
		bool fromSave = SaveLoaded;
		_worldStamp++;
		World = BuildWorldAt(hours);
		SaveLoaded = false;
		// The Wiki's fog of war is a game's own, and a save's says what that game was played by - off, for one made
		// before the rule. Looked at in the lobby and left for a new game, its word is not the new game's: back to what
		// a new world has, on, where it stayed off and a mod with no control of it showed nothing of that.
		if (fromSave && ChosenPlay.WikiIntel != World.GamePlay.WikiIntel)
		{
			ChosenPlay.WikiIntel = World.GamePlay.WikiIntel;
			_lobbyOptions?.Refresh();
		}
		ShowOnMap(World);
		LetGo(before);
		GD.Print($"World made at {World.Date}.{World.Hour} in {clock.ElapsedMilliseconds} ms.");
	}

	/// <summary>
	/// A world the lobby showed and shows no more: its playthrough record let go, the record's file closed and deleted
	/// (playthrough.md, section 4.3). A save looked at in the lobby brings its whole record with it, and left to the
	/// collector each one clicked would keep its file on disk and mapped until its store was finalised.
	/// </summary>
	private void LetGo(CGameState? shownBefore)
	{
		if (shownBefore is not null && !ReferenceEquals(shownBefore, World))
		{
			shownBefore.Playthrough.Dispose();
		}
	}

	/// <summary>The world at an hour, or at the defines' start date, on countries read afresh, which become the front end's.</summary>
	private CGameState BuildWorldAt(long? hours)
	{
		_countries = CCountries.Load(_directories, _localisation);
		CDate? date = hours is { } at ? CDate.FromDayNumber((int)(at / CGameState.HoursPerDay)) : null;
		CGameState world = CGameStateLoader.BuildWorld(_directories, _map, _localisation, _countries, CDiagnostics.Problem, _aiScripts, date);
		if (hours is { } exact)
		{
			world.SetClock(exact);
		}
		return world;
	}

	/// <summary>
	/// A Quick Start pressed: a game at its hour for its country, with no lobby - made by <see cref="Prepare"/> on the loading
	/// screen, as Play's is, with the five areas handed to the AI and the tech minister on sliders and research
	/// (<c>docs/mechanics/bookmarks.md</c>, section 4).
	/// </summary>
	/// <summary>The newest save, its path and its header, where the main menu offers to continue it.</summary>
	private (string Path, Content.Saves.CSaveHeader Header)? _newest;

	/// <summary>
	/// The main menu's section that continues the newest save, where the mod declares one (frontendlook.md, section 4.2):
	/// the newest of the saves the lobby lists, its player's flag, name and date written in; hidden where there is none, or
	/// its player is no country of the world.
	/// </summary>
	private void FillContinue()
	{
		_newest = null;
		if (_menu?.ContinueWindow is not { } window)
		{
			return;
		}
		System.Collections.Generic.List<string> folders = _directories.UserAndLayerFolders(Content.Saves.CSaveFiles.FolderFor(_directories)).ToList();
		System.Collections.Generic.IReadOnlyList<string> saves = Content.Saves.CSaveFiles.List(folders);
		string? path = saves.Count > 0 ? Content.Saves.CSaveFiles.Find(folders, saves[0]) : null;
		Content.Saves.CSaveHeader? header = path is null ? null : Content.Saves.CSaveHeader.Read(path);
		if (path is null || header is not { Player: { } player } || World.Country(player) is not { } country)
		{
			_menu.SetContinuable(false);
			return;
		}
		_newest = (path, header);
		// A key or an icon: an icon may be drawn smaller (its scale), under the section's key.
		window.SetFlag("continue_flag", country);
		window.SetText("continue_country", country.Name);
		window.SetText("continue_date", header.Hours is { } hours ? CLobbyText.Day(Localise, hours) : "");
		_menu.SetContinuable(true);
	}

	/// <summary>The newest save loaded into the front end's world and played at once as its player, as Play after its row.</summary>
	private void ContinueNewest()
	{
		if (_newest is not { Header.Player: { } player } newest || !File.Exists(newest.Path))
		{
			FillContinue();                                 // gone since the menu came up: the next newest offered, or none
			return;
		}
		// Read behind the loading screen, in Prepare: read here, the menu stood still for the whole of the save's load before
		// the loading screen came up. The lobby's map is never shown for it, so nothing of the read needs the engine.
		_continuePath = newest.Path;
		Launch(player);
	}

	/// <summary>The save Continue chose, read as the game is prepared; null where none is waiting.</summary>
	private string? _continuePath;

	private void QuickStart(CQuickStart start)
	{
		if (_aiScripts is null)
		{
			return;
		}
		_quickStart = start;
		var automation = new Sim.Settings.CPlayerAutomation();
		foreach (Sim.Settings.EAutomation area in new[]
		{
			Sim.Settings.EAutomation.Diplomacy, Sim.Settings.EAutomation.Production, Sim.Settings.EAutomation.Technology,
			Sim.Settings.EAutomation.Politics, Sim.Settings.EAutomation.Intelligence,
		})
		{
			automation.Flags[(int)area] = 1;
		}
		automation.Technology = 1;
		ChosenAutomation.CopyFrom(automation);
		_handedOver = true;
		PlayRequested?.Invoke(start.Tag);
	}

	/// <summary>A save loaded at once into the lobby's world, as the original's row loads it; answers whether it loaded.</summary>
	public bool LoadSave(string path)
	{
		CGameState before = World;
		if (!ReadSave(path))
		{
			return false;
		}
		ShowOnMap(World);
		ShowOptions();
		LetGo(before);
		return true;
	}

	/// <summary>
	/// A save read into the front end's world, on countries read afresh, as every world the front end makes is - nothing
	/// shown, so it touches no engine object and may run on the loading screen's thread; answers whether it loaded.
	/// </summary>
	private bool ReadSave(string path) => ReadSaveFile(path) is { } read && TakeSave(path, read);

	/// <summary>A save read into a world of its own, on countries read afresh, setting nothing: null where it did not load.</summary>
	private (CGameState State, CCountries Countries)? ReadSaveFile(string path)
	{
		try
		{
			CCountries countries = CCountries.Load(_directories, _localisation);
			(CGameState state, CSaveReport _) = CSaveLoader.Load(_directories, _map, _localisation, countries, path,
				aiScripts: _aiScripts);
			return (state, countries);
		}
		catch (Exception failed) when (failed is IOException or InvalidDataException or FormatException)
		{
			CDiagnostics.Warn($"Could not load '{path}': {failed.Message}");
			return null;
		}
	}

	/// <summary>
	/// Ours: a save chosen in the lobby read on a thread of its own, the lobby going on drawing - a late game's save takes
	/// seconds - then shown on the main thread as <see cref="LoadSave"/> shows it (frontend.md, section 9).
	/// </summary>
	public async Task<bool> LoadSaveAsync(string path)
	{
		int stamp = _worldStamp;
		var clock = Stopwatch.StartNew();
		_readingSave = true;
		(CGameState State, CCountries Countries)? read;
		try
		{
			read = await Task.Run(() => ReadSaveFile(path));
		}
		finally
		{
			_readingSave = false;
			// A front end gone while the read used its Lua lets the Lua go now.
			if (_scriptsGoAfterRead)
			{
				_aiScripts?.Dispose();
				_aiScripts = null;
			}
		}
		if (read is not { } taken)
		{
			return false;
		}
		// The lobby moved on while the save was read - another world shown, the lobby left, the front end gone: what the
		// read made is let go, not shown.
		if (stamp != _worldStamp || !IsInstanceValid(this) || !IsInsideTree())
		{
			taken.State.Playthrough.Dispose();
			return false;
		}
		CGameState before = World;
		TakeSave(path, taken);
		long readMs = clock.ElapsedMilliseconds;
		clock.Restart();
		ShowOnMap(World);
		ShowOptions();
		LetGo(before);
		GD.Print($"Save read in {readMs} ms on a worker, shown in {clock.ElapsedMilliseconds} ms.");
		return true;
	}

	/// <summary>
	/// Ours: counts the worlds the front end has shown and the times the lobby was left, so a save read on a thread that
	/// comes back after either is dropped rather than shown (<see cref="LoadSaveAsync"/>).
	/// </summary>
	private int _worldStamp;

	/// <summary>Whether a save is being read on a thread, on the front end's Lua.</summary>
	private bool _readingSave;

	/// <summary>Whether the front end left the tree while a save was read, its Lua to go once the read is done.</summary>
	private bool _scriptsGoAfterRead;

	/// <summary>The world read from a save made the front end's.</summary>
	private bool TakeSave(string path, (CGameState State, CCountries Countries) read)
	{
		_worldStamp++;
		World = read.State;
		_countries = read.Countries;
		SaveLoaded = true;
		_loadedSavePath = path;
		LoadedReplay = World.ReplayLink is { } link && System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path)) is { } folder
			? Content.Replays.CReplayStore.Probe(Content.Replays.CReplayStore.Folder(folder), link, MadeWith?.Invoke() ?? "")
			: null;
		return true;
	}

	/// <summary>
	/// The political map of a world, a new view for each world, under the interface - its camera where the last view's
	/// stood: the original keeps one camera for the front end, so a save loaded leaves the lobby's fixed zoom as it was.
	/// </summary>
	private void ShowOnMap(CGameState state)
	{
		(Vector2 Centre, float Zoom)? kept = null;
		if (_mapView is not null)
		{
			kept = _mapView.View;
			RemoveChild(_mapView);
			_mapView.QueueFree();
		}
		_mapView = new CMapView { Name = "Map" };
		_mapView.Setup(_map, state);
		// A province clicked in the lobby clicks, as a country chosen there does in the original (sound.md, section 7).
		_mapView.Sounds = _gui.Sounds;
		// The quad cache read once for every world the front end shows.
		_mapCache ??= CMapView.OpenCache(_directories, _map);
		_quadTiles ??= CQuadCache.Load(_mapCache, problem => GD.PushWarning($"map: {problem}"));
		_mapView.SetupSurface(_gui, _directories, _mapCache, Settings.SimpleWater, Settings.Waves, Settings.RenderTrees, Surfaces,
			_quadTiles);
		// The countries to choose from by their colours: the original's front end sets the political style, where a game
		// starts in the terrain mode (reversing/findings/FINDINGS-frontend.md, A.2; minimap.md, section 3). Set before the
		// view enters the tree, so that its surface is made in that style alone and not in the terrain's first, which the
		// lobby never draws - 0.6 s of a still window (loadingscreen.md, section 3).
		_mapView.IsLobby = true;
		// Still behind the main menu: the map moves with the pointer at the screen's edge only once the lobby is open, or a
		// pointer resting at an edge scrolls the hidden map under the menu, each step of it a stall of the menu's frames.
		_mapView.EdgeScrolling = false;
		// A country chosen glides the camera to it under a mod's map look (CMapViewTransitions) - not in a scripted run.
		_mapView.Glides = !CSession.IsScriptedRun() || CSession.UserArguments().Contains("--animate");
		_mapView.Mode = CMapView.MapMode.Political;
		AddChild(_mapView);
		MoveChild(_mapView, 0);
		if (kept is { } view)
		{
			_mapView.View = view;
		}
		_mapView.ProvinceSelected += province =>
		{
			_lobby?.ProvinceClicked(province);
			LightChosen();
		};
	}

	/// <summary>
	/// Whether the lobby's map moves with the pointer at the screen's edge, as a game's does: always in a faithful game,
	/// as the enhanced game's option says in an enhanced one, and never in a run a script drives.
	/// </summary>
	/// <summary>Whether the lobby is open over the map: only then does the map follow the pointer to the screen's edge.</summary>
	private bool _lobbyOpen;

	private bool EdgeScrolling()
	{
		bool wanted = !Content.Rules.CRulesReader.IsEnhanced(_directories)
			|| CEnhancedSettingsFile.Read(CEnhancedSettingsFile.DefaultPath(_directories)).EdgeScrolling;
		return wanted && !CSession.IsScriptedRun();
	}

	/// <summary>Every province the chosen country owns lit on the map, in place of the one clicked.</summary>
	private void LightChosen()
	{
		_mapView?.Light(_lobby?.ChosenProvinces() ?? Array.Empty<int>());
	}

	/// <summary>The map put over a province, as a shield or a save's country does.</summary>
	public void CentreOn(int province)
	{
		_mapView?.CentreOn(province);
	}

	/// <summary>
	/// The camera where the original's front end puts it as the lobby opens: over the map's (2900, 1600), its rows counted
	/// from the bottom (<c>reversing/findings/FINDINGS-frontend.md</c>, A.2) - at a zoom of ours, measured on the
	/// a screenshot of the original's lobby, Europe from Ireland to Turkey across the screen.
	/// </summary>
	public void LookAtStart()
	{
		_mapView?.LookAt(StartCameraX, StartCameraRow, StartZoom);
	}

	private const float StartCameraX = 2900f;
	private const int StartCameraRow = 1600;
	private const float StartZoom = 1.43f;

	/// <summary>The player's name, the settings' <c>lastplayer</c>, which the lobby's players box and chat show.</summary>
	public string PlayerName => Settings.LastPlayer.Length > 0 ? Settings.LastPlayer : "Player";

	/// <summary>
	/// Play: the lobby put away and the game asked for, which <see cref="Prepare"/> makes on the loading screen
	/// (frontend.md, section 3).
	/// </summary>
	public void Launch(CCountryTag chosen) => LaunchGame(chosen);

	/// <summary>Why the lobby's Observer game may not be pressed; null where it may.</summary>
	public string? WhyNotObserve() => _lobby?.WhyNotObserve();

	/// <summary>
	/// The lobby's Observer game: a new game's choices asked first, where the mod's set-up has any; a loaded save, which did
	/// its set-up when it was new, watched at once (<c>docs/mechanics/observer.md</c>).
	/// </summary>
	public void Observe()
	{
		if (WhyNotObserve() is not null || LobbyNet is not null)
		{
			return;
		}
		Content.Headless.CHeadlessSetup setup = CHeadlessFile.Read(_directories);
		if (SaveLoaded)
		{
			LaunchObserver(setup, setup.Answers);
			return;
		}
		IReadOnlyDictionary<int, string>? last = CEnhancedSettingsFile.Read(CEnhancedSettingsFile.DefaultPath(_directories), _ => { }).ObserverChoices;
		var asked = new Interface.Screens.CObserverSetup(World, setup, last, CDiagnostics.Warn);
		if (asked.Rows.Count == 0 || _observerSetup?.Open(asked) != true)
		{
			LaunchObserver(setup, setup.Answers);
		}
	}

	private void LaunchObserver(Content.Headless.CHeadlessSetup setup, List<KeyValuePair<int, string>> answers)
	{
		_observe = (setup, answers);
		LaunchGame(null);
	}

	/// <summary>What was chosen otherwise than the mod does, kept for the next observer game.</summary>
	private void RememberObserverChoices(IReadOnlyDictionary<int, string>? choices)
	{
		string path = CEnhancedSettingsFile.DefaultPath(_directories);
		CEnhancedSettingsFile.WriteFile(CEnhancedSettingsFile.Read(path, _ => { }) with { ObserverChoices = choices }, path);
	}

	private void LaunchGame(CCountryTag? chosen)
	{
		if (_lobbyOptions is not null)
		{
			_lobbyOptions.Visible = false;
		}
		if (_aiScripts is null)
		{
			return;
		}
		// Pressed once: the lobby may take a moment to go (Leave), and a second press must not start a second game.
		if (_handedOver)
		{
			return;
		}
		// The Lua goes with the game from here: the front end leaves the tree as the game is made, and keeps it alive.
		_handedOver = true;
		// An observer game's look is the nation's the mod has it looked at through; the session takes the one it then is.
		Ui.CUiEarly.Nation = (chosen ?? _observe?.Setup.Watch)?.ToString() ?? "";
		_arriving = (LobbyNet as Multiplayer.CNetHost)?.Arriving ?? Array.Empty<CCountryTag>();
		PlayRequested?.Invoke(chosen);
	}

	/// <summary>The countries the lobby's other players had chosen as Play was pressed, read then: they are the main thread's.</summary>
	private System.Collections.Generic.IReadOnlyList<CCountryTag> _arriving = Array.Empty<CCountryTag>();

	/// <summary>
	/// The game Play asked for: a new game set up from the start's world with the country chosen played, or the save's world
	/// going on with the country chosen played in its player's place. Touches no engine object, so it runs on the loading
	/// screen's thread; what was read goes with it, and the session owns the Lua from then.
	/// </summary>
	/// <param name="played">The country chosen; null for an observer game, which nobody plays.</param>
	public CPreparedGame Prepare(CCountryTag? played)
	{
		if (_observe is { } observed)
		{
			return PrepareObserved(observed.Setup, observed.Answers);
		}
		CCountryTag chosen = played!.Value;
		if (_quickStart is { } quick)
		{
			// A Quick Start's world at its own hour, with no hold to the defines' range; its game chooses no victory conditions
			// and takes the lobby's options at a fresh world's, the automation its own (bookmarks.md, section 4).
			var clock = Stopwatch.StartNew();
			CGameState world = BuildWorldAt(quick.Hours);
			world.Automation.CopyFrom(ChosenAutomation);
			CGameState made = CGameStateLoader.StartNewGame(_directories, world, _countries, new[] { chosen },
				chooseVictoryConditions: false, seed: CSession.NewGameSeed());
			GD.Print($"Quick Start as {chosen} at {made.Date}.{made.Hour} set up in {clock.ElapsedMilliseconds} ms.");
			_handedOver = true;
			return new CPreparedGame(made, _map, _localisation, _gui, _aiScripts!, _mapCache, _quadTiles);
		}
		// Continue's save, read now behind the loading screen; a save that will not read fails the start as a load would.
		if (_continuePath is { } continuing)
		{
			_continuePath = null;
			CGameState shown = World;
			if (!ReadSave(continuing))
			{
				throw new IOException($"Could not load '{continuing}'.");
			}
			TakeOptions();
			LetGo(shown);
		}
		CGameState state = World;
		// The Options panel's choices are the game's from Play, a loaded save's too (frontend.md, section 4).
		state.GamePlay.CopyFrom(ChosenPlay);
		if (SaveLoaded)
		{
			Sim.Commands.CSetPlayedCommand.TakeUpLoaded(state, chosen, () => state.Automation.CopyFrom(ChosenAutomation));
			// The rule to collect statistics as the lobby left it: the save's record dropped where it was turned off, or
			// begun now where it was turned on (playthrough.md, section 1).
			state.Playthrough.FollowRule(state);
		}
		else
		{
			state.Automation.CopyFrom(ChosenAutomation);
			var clock = Stopwatch.StartNew();
			state = CGameStateLoader.StartNewGame(_directories, World, _countries, new[] { chosen }, seed: CSession.NewGameSeed(),
				arriving: _arriving);
			GD.Print($"New game as {chosen} set up in {clock.ElapsedMilliseconds} ms.");
		}
		_handedOver = true;
		return new CPreparedGame(state, _map, _localisation, _gui, _aiScripts!, _mapCache, _quadTiles);
	}

	/// <summary>
	/// The observer game asked for (<c>docs/mechanics/observer.md</c>): a new game with nobody playing, entered and set up by its
	/// stand-in, or the loaded save going on without its player. On the loading screen's thread, as <see cref="Prepare"/> is.
	/// </summary>
	private CPreparedGame PrepareObserved(Content.Headless.CHeadlessSetup setup, List<KeyValuePair<int, string>> answers)
	{
		var clock = Stopwatch.StartNew();
		CGameState state = World;
		state.GamePlay.CopyFrom(ChosenPlay);
		CSimulation? simulation = null;
		if (SaveLoaded)
		{
			Sim.Observer.CObserverGame.TakeUpLoaded(state, setup.Player, answers, () => { });
			state.Playthrough.FollowRule(state);
		}
		else
		{
			simulation = CObserverStart.New(_directories, state, _countries, setup, answers, CSession.NewGameSeed(), CDiagnostics.Warn);
			state = simulation.State;
		}
		GD.Print($"Observer game at {state.Date} set up in {clock.ElapsedMilliseconds} ms, "
			+ (state.StandIns.Count > 0 ? $"{string.Join(", ", state.StandIns)} in a person's place." : "nobody in a person's place."));
		_handedOver = true;
		return new CPreparedGame(state, _map, _localisation, _gui, _aiScripts!, _mapCache, _quadTiles, simulation);
	}

	/// <summary>
	/// <c>--click=</c>, where no switch started a game: played into the front end - and <c>--screenshot=path.png</c> after
	/// it, what is on screen saved a few frames on and the program ended.
	/// </summary>
	private async void RunClicks()
	{
		string? clicks = CSession.UserArguments().FirstOrDefault(argument => argument.StartsWith("--click=", StringComparison.Ordinal));
		string? screenshot = CSession.UserArguments()
			.FirstOrDefault(argument => argument.StartsWith("--screenshot=", StringComparison.Ordinal));
		if (clicks is not null)
		{
			// As in a game: --perf= measures the frames, by the script's perf: steps, and look: chooses a density or a theme.
			Debug.CFrameWatch? watch = null;
			if (CSession.UserArguments().FirstOrDefault(argument => argument.StartsWith("--perf=", StringComparison.Ordinal)) is { } perf
				&& double.TryParse(perf["--perf=".Length..], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double seconds))
			{
				AddChild(watch = new Debug.CFrameWatch(seconds));
			}
			await new Debug.CClickScript(this, perf: watch is null ? null : watch.Phase, look: look => _gui.UiLanguage?.ChooseByStep(look)).Run(clicks["--click=".Length..]);
		}
		if (screenshot is null || !IsInsideTree())
		{
			return;
		}
		for (int frame = 0; frame < 8; frame++)
		{
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		}
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		string path = screenshot["--screenshot=".Length..];
		Error error = GetViewport().GetTexture().GetImage().SavePng(path);
		GD.Print(error == Error.Ok ? $"Saved {path}" : $"Could not save {path}: {error}");
		GetTree().Quit();
	}
}
