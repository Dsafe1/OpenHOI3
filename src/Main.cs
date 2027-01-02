using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Launch;
using OpenHOI3.Content.Mods;
using OpenHOI3.Content.Music;
using OpenHOI3.Loading;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Replay;

namespace OpenHOI3;

/// <summary>
/// Entry point, and the boot scene.
///
/// It finds the install and brings up the front end - the main menu and the lobby - which hands over the game Play makes;
/// a game resigned brings the front end back. A developer switch that says what to play starts that game at once. A game
/// is a <see cref="CSession"/> this node creates, frees and creates again (<c>docs/mechanics/frontend.md</c>, section 1).
/// Each of them is read and made under the loading screen (<c>docs/mechanics/loadingscreen.md</c>).
/// </summary>
public partial class Main : Control
{
	private CSession? _session;
	private FrontEnd.CFrontEnd? _frontEnd;
	private CDirectorySettings _directories = null!;

	/// <summary>The soundtrack, one for the whole run (docs/mechanics/music.md).</summary>
	private Audio.CMusic _music = null!;

	private Audio.CSoundEffects _sounds = null!;

	/// <summary>The original's mouse cursors, one for the whole run (docs/mechanics/cursors.md).</summary>
	private Gui.CGameCursors _cursors = null!;

	/// <summary>The map's 3D surface, kept from the main menu's map to the game's and on, one for the whole run (CMapSurfaceKeeper).</summary>
	private Map.CMapSurfaceKeeper _surfaces = null!;

	/// <summary>
	/// The player's settings the music goes by while no screen holds them: the file's as the program starts, then whatever the
	/// front end or the session last held as it went - its options window may have changed them.
	/// </summary>
	private Content.Settings.CUserSettings _startSettings = Content.Settings.CUserSettings.Default;

	/// <summary>
	/// The language every localisation of the run is read in: the settings' <c>gui</c> <c>language</c> as the run began,
	/// as the original reads its tables once, at its start (<c>docs/mechanics/localisation.md</c>, section 1).
	/// </summary>
	private CLocalisation.Language _language = CLocalisation.Language.English;

	/// <summary>The switches that say what game to play, which start it without the front end.</summary>
	private static readonly string[] GameSwitches = { "--country=", "--load=", "--replay=", "--join=", "--observe=" };

	/// <summary>
	/// This machine's part in a game between several machines - a host's with <c>--host</c>, a client's with
	/// <c>--join=</c> - kept across the sessions of it; null in a game of one (docs/multiplayer.md, section 6).
	/// </summary>
	private Multiplayer.CNetGame? _net;

	/// <summary>The addresses of the machines this host has banned, kept across the games it hosts while the program runs.</summary>
	private readonly HashSet<string> _banned = new();

	/// <summary>
	/// The port of the player's settings, <c>openhoi3_port</c>: the one a game is hosted on, and the one an address that
	/// names none is joined at (docs/multiplayer.md, section 13).
	/// </summary>
	private int SettingsPort => (_session?.Settings ?? _frontEnd?.Settings ?? _startSettings).Port;

	/// <summary>The connections looked after every frame, whatever is on screen; and a game the host has left, ended.</summary>
	public override void _Process(double delta)
	{
		if (_net is not { } net)
		{
			return;
		}
		net.SaveFolder ??= System.IO.Path.Combine(_directories.UserFolder, Content.Saves.CSaveFiles.FolderFor(_directories));
		net.Pump();
		// A game that parts is written beside the logs, each machine's own figures, and said in the log.
		net.DumpFolder ??= Content.Logs.CLogFiles.Folder(_directories);
		foreach (string note in net.TakeNotes())
		{
			GD.Print("Multiplayer: " + note);
		}
		// A game being sent to take the place of the one on screen: how far it has come, said over it. Ours.
		if (net is Multiplayer.CNetClient { Progress: { } percent } && _session is not null && percent != _progressSaid)
		{
			// It stands until the game is here, however long a slow connection takes over one percent.
			ShowNotice(SyncingText(Syncing, percent), seconds: double.PositiveInfinity);
			_progressSaid = percent;
		}
		// The game being sent to another machine while this one, which has it, loads it: the same over the loading screen.
		if (_syncing is { } label && IsInstanceValid(label))
		{
			string text = SyncingText(_syncingOver, net.OthersProgress);
			if (label.Text != text)
			{
				label.Text = text;
			}
		}
		if (net.Ended is { } why && _session is not null && !net.Loading)
		{
			GD.Print($"Multiplayer: {why}");
			// The host gone, a client keeps what was played: the game as it stands here goes to its saves.
			if (!net.IsHost)
			{
				string? saved = _session.SaveAsTheHostIsLost();
				GD.Print(saved is null ? "Multiplayer: the game could not be saved." : $"Multiplayer: the game saved as {saved}.");
				// Said on screen too, over the way back to the main menu and a while on it.
				ShowNotice(why + "\n" + (saved is null ? "The game could not be saved."
					: "The game was saved as " + System.IO.Path.GetFileName(saved)), seconds: 20);
			}
			LeaveNet();
			_music.LeaveGame();
			CallDeferred(MethodName.ShowFrontEnd);
		}
	}

	/// <summary>
	/// A few words over everything for a while - the loading screen and the main menu that follows among it: what a
	/// player has to be told as a game between machines ends under him. Ours; one at a time, a new one in the old's place.
	/// </summary>
	/// <param name="seconds">How long it stands; without end, until another takes its place or the game is loaded or left.</param>
	private void ShowNotice(string text, double seconds)
	{
		_progressSaid = -1;
		_notice?.QueueFree();
		var layer = new CanvasLayer { Name = "Notice", Layer = 200 };
		var label = new Label
		{
			Text = text,
			HorizontalAlignment = HorizontalAlignment.Center,
			AnchorRight = 1f,                                      // across the canvas, whatever its width
			OffsetTop = 140f,
			OffsetBottom = 260f,
			MouseFilter = MouseFilterEnum.Ignore,
		};
		label.AddThemeFontSizeOverride("font_size", 36);
		label.AddThemeColorOverride("font_outline_color", Colors.Black);
		label.AddThemeConstantOverride("outline_size", 10);
		layer.AddChild(label);
		AddChild(layer);
		_notice = layer;
		if (double.IsPositiveInfinity(seconds))
		{
			return;
		}
		GetTree().CreateTimer(seconds).Timeout += () =>
		{
			if (_notice == layer)
			{
				_notice = null;
			}
			if (IsInstanceValid(layer))
			{
				layer.QueueFree();
			}
		};
	}

	private CanvasLayer? _notice;

	/// <summary>The percentage of a game being sent that the notice on screen says; -1 where it says none.</summary>
	private int _progressSaid = -1;

	/// <summary>What stands over a game being played that is to be loaded again to bring the machines into step.</summary>
	private const string Syncing = "Syncing games...";

	/// <summary>That line over the loading screen, freed with it, and its words without the figure.</summary>
	private Label? _syncing;

	private string _syncingOver = "";

	/// <summary>The line with how far the sending has come, where one is under way.</summary>
	private static string SyncingText(string over, int? percent) => percent is { } figure ? $"{over} {figure}%" : over;

	/// <summary>The game between machines left: its connections closed.</summary>
	private void LeaveNet()
	{
		// Left while a game was coming: what said how far goes with it.
		if (_progressSaid >= 0)
		{
			_progressSaid = -1;
			_notice?.QueueFree();
			_notice = null;
		}
		_net?.Dispose();
		_net = null;
	}

	/// <summary>
	/// The arrow keys stop here, after everything under this node has had them - a text box or the console takes its own
	/// first - and before Godot's own interface. That answers an arrow, bound to its <c>ui_left</c> and the others, by
	/// looking through the whole tree for a control to give the focus to, when none has it; with some 21,000 nodes that
	/// took 26 ms an event, and a held arrow's repeats, thirty a second, took the map from 90 frames a second to 20
	/// (2026-11-12). Nothing here uses Godot's focus, and the map scrolls by asking whether a key is down, which a handled
	/// event leaves as it is.
	/// </summary>
	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventKey { Keycode: Key.Left or Key.Right or Key.Up or Key.Down })
		{
			GetViewport().SetInputAsHandled();
		}
	}

	/// <summary>
	/// The termination signal answered as the window's close button is: kept, never disposed, so that one sent while the
	/// program is already ending is answered the same (<see cref="AnswerTermination"/>).
	/// </summary>
	private System.Runtime.InteropServices.PosixSignalRegistration? _termination;

	/// <summary>How many termination signals have come: the first quits as the window's close does, a second ends at once.</summary>
	private int _terminations;

	/// <summary>
	/// SIGTERM - <c>kill</c>'s signal, a session's logout, a service manager's stop - asks the program to quit, as closing
	/// its window does (docs/mechanics/ingamemenu.md, section 7). Left to the .NET runtime, which answers it by shutting
	/// itself down and calling <c>exit</c> on a thread of its own while the engine's main thread runs on, the program froze:
	/// the engine's static names were destroyed under the frame being drawn, the main thread's next call into the runtime
	/// waited for ever, and the window stayed, its close button doing nothing. The answer is on the runtime's signal thread
	/// and only asks the main thread to quit; a second signal, should the first's quitting not end, ends the program at
	/// once. Not on Windows, which sends a window's program no such signal.
	/// </summary>
	private void AnswerTermination()
	{
		if (System.OperatingSystem.IsWindows())
		{
			return;
		}
		_termination = System.Runtime.InteropServices.PosixSignalRegistration.Create(
			System.Runtime.InteropServices.PosixSignal.SIGTERM, context =>
			{
				// The runtime's own answer never runs: it is what froze the program.
				context.Cancel = true;
				if (System.Threading.Interlocked.Increment(ref _terminations) > 1)
				{
					System.Diagnostics.Process.GetCurrentProcess().Kill();
					return;
				}
				Callable.From(QuitOnTermination).CallDeferred();
			});
	}

	/// <summary>The main thread's part of a termination signal: the program quit, as the window's close button quits it.</summary>
	private void QuitOnTermination()
	{
		if (!IsInstanceValid(this) || !IsInsideTree())
		{
			return;
		}
		GD.Print("Termination signal: quitting.");
		GetTree().Quit();
	}

	/// <summary>The kept surface given back to the engine as the program ends.</summary>
	public override void _ExitTree()
	{
		_surfaces?.Release();
		_net?.Dispose();
	}

	public override void _Ready()
	{
		// The content library reports to standard error until told otherwise, because
		// it has no engine in it. From here on its diagnostics reach Godot's own log.
		//
		// A warning is printed as a plain line and an error is pushed. Godot attaches a
		// stack trace to anything pushed, which is worth having for an error and is
		// noise for a warning: these describe the install's files, and where in our
		// code the line was written says nothing about them.
		CDiagnostics.WarnSink = message => GD.Print(Debug.CFileLog.WarningWord + message);
		CDiagnostics.ErrorSink = message => GD.PushError(message);
		// A fault in the install's or the mods' own files goes to the validation log, one to a line (docs/mechanics/logs.md).
		CDiagnostics.ProblemSink = Debug.CValidationLog.Instance.Write;
		// Everything printed from here on goes to the log file too, once its folder is known (docs/mechanics/logs.md).
		Debug.CFileLog.Install();
		// An exception nothing catches - a crash inside the engine among them - is written beside the logs.
		Debug.CCrashLog.Install();

		GD.Print("OpenHOI3 starting.");
		GD.Print(Content.Memory.CGcSettings.Line());
		// The machine and the graphics said once, and the memory from here on (docs/mechanics/logs.md, section 6).
		Debug.CMemoryLog.Install(this);
		AnswerTermination();
		MouseFilter = MouseFilterEnum.Ignore;
		ChooseLua();
		ChooseRecordStore();
		if (CSession.UserArguments().FirstOrDefault(a => a.StartsWith(Debug.CShaderCompileCheck.Switch)) is { } shaderCheck)
		{
			Debug.CShaderCompileCheck.Run(shaderCheck[Debug.CShaderCompileCheck.Switch.Length..], GetTree());
			return;
		}
		if (CSession.UserArguments().FirstOrDefault(a => a.StartsWith(Debug.CTextureCheck.Switch)) is { } textureCheck)
		{
			string? textureOut = CSession.UserArguments().FirstOrDefault(a => a.StartsWith(Debug.CTextureCheck.OutSwitch));
			Debug.CTextureCheck.Run(textureCheck[Debug.CTextureCheck.Switch.Length..],
				textureOut?[Debug.CTextureCheck.OutSwitch.Length..], GetTree());
			return;
		}

		CDirectorySettings? directories = FindInstall();
		if (directories is null)
		{
			return;
		}
		GD.Print($"Install: {directories.GameRoot}");
		// The mod is known before anything is read: the main menu is the mod's interface too (docs/mechanics/mods.md).
		directories = WithModsNamed(directories);
		_directories = directories;
		// The log in the player's folder's logs, the mod's with a mod, where the original keeps its own - under our own name,
		// the runs before it kept (docs/mechanics/logs.md); a crash's file beside it.
		string logs = Content.Logs.CLogFiles.Folder(directories);
		Debug.CFileLog.Instance?.Open(Content.Logs.CLogFiles.Start(logs));
		Debug.CValidationLog.Instance.Open(Content.Logs.CLogFiles.Validation(logs));
		Debug.CCrashLog.Folder = logs;
		if (Debug.CMemoryLog.Instance is { } memoryLog)
		{
			memoryLog.Folder = logs;
		}
		// The install is the working folder, as the original's launcher starts it: a mod's script opens its files by paths
		// written against it (docs/mechanics/mods.md, section 6). A path switch is kept against the folder started in.
		CSession.LaunchFolder = System.IO.Directory.GetCurrentDirectory();
		System.IO.Directory.SetCurrentDirectory(directories.GameRoot);
		// The first start of a new version of a mod: the settings of the version before it, ahead of their first reading
		// (docs/mechanics/settings.md, section 3).
		if (Content.Settings.CSettingsCarry.Carry(directories) is { } carried)
		{
			GD.Print($"Settings: the first start of this version, so {string.Join(", ", carried.Files)} taken over from {carried.Folder}");
		}
		// The battle plans saved in it with them, where this version has none yet (docs/mechanics/battleplans.md, section 15).
		if (Content.BattlePlans.CBattlePlanCarry.Carry(directories) is { } plans)
		{
			GD.Print($"Battle plans: {plans.Plans} saved ones taken over from {plans.Folder}");
		}
		// The title theme from the load's first moment, as the original starts it before its first loading frame
		// (docs/mechanics/music.md, section 3). The settings it is played by are the screen's that has them, else the file's.
		// A player with no file has the primary display's size, as the original's (settings.md, section 1).
		Screens.CGameOptionsWindow.TakeDesktop();
		_startSettings = Screens.CGameOptionsWindow.ReadSettings(Content.Settings.CUserSettingsReader.DefaultPath(directories));
		_language = CLocalisation.LanguageOf(_startSettings.Language);
		// The window as the player last chose it on the game options' Video tab, and with none chosen as the settings'
		// fullScreen has it, a window of the settings' size; the map drawn at that size in a full screen
		// (docs/mechanics/gameoptions.md, section 3, The resolution). Not in a developer's run - under the editor or one a
		// script drives - which stays the window it was opened as; and a test game's window that takes no focus is never
		// made to cover the screen, a window of the settings' size instead.
		Content.Settings.CEnhancedSettings ownSettings =
			Content.Settings.CEnhancedSettingsFile.Read(Content.Settings.CEnhancedSettingsFile.DefaultPath(directories));
		ApplyGraphicsSettings(_startSettings);
		bool scripted = CSession.UserArguments().Any(argument => argument.StartsWith("--click=") || argument.StartsWith("--screenshot="));
		Screens.CGameOptionsWindow.Running = (_startSettings.Width, _startSettings.Height, _startSettings.RefreshRate);
		if (!OS.HasFeature("editor") && !scripted)
		{
			Content.Settings.EWindowMode startMode =
				Interface.Screens.CScreenResolution.StartMode(ownSettings.WindowMode, _startSettings.FullScreen);
			if (ProjectSettings.GetSetting("display/window/size/no_focus").AsBool())
			{
				startMode = Content.Settings.EWindowMode.Windowed;
			}
			Screens.CGameOptionsWindow.StartWindow(startMode);
		}
		Window root = GetTree().Root;
		Ui.CUiCanvasScale.Follow(root);
		root.SizeChanged += () => Screens.CGameOptionsWindow.ApplyMapScale(root);
		Screens.CGameOptionsWindow.ApplyMapScale(root);
		if (DisplayServer.GetName() != "headless")
		{
			GD.Print($"Window: {DisplayServer.WindowGetSize().X}x{DisplayServer.WindowGetSize().Y}, "
				+ $"{Screens.CGameOptionsWindow.CurrentWindowMode()}; settings {_startSettings.Width}x{_startSettings.Height}, "
				+ $"the map drawn at {root.Scaling3DScale.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)} of it.");
		}
		// The interface's scale as the player chose it there, in any run - but not one a script drives, whose clicks
		// are points of the canvas as it is with no scale: such a run takes the scale --uiscale= gives it, or none.
		string? scaleSwitch = CSession.UserArguments().LastOrDefault(argument => argument.StartsWith(UiScaleSwitch));
		float? uiScale = scaleSwitch is null ? (scripted ? null : ownSettings.UiScale)
			: float.TryParse(scaleSwitch[UiScaleSwitch.Length..], System.Globalization.NumberStyles.AllowDecimalPoint,
				System.Globalization.CultureInfo.InvariantCulture, out float asked) ? asked : null;
		if (uiScale is { } scale)
		{
			Screens.CGameOptionsWindow.ApplyUiScale(GetTree().Root, scale);
			GD.Print($"Interface scale: {Interface.Screens.CUiScale.Percent(scale)}%.");
		}
		_music = new Audio.CMusic { Name = "Music" };
		_music.Setup(directories, () => _session?.Settings ?? _frontEnd?.Settings ?? _startSettings);
		_music.GameBusy = () => _session?.GameBusy == true;
		AddChild(_music);
		// What the mod declares of the front end's look: its slideshow, its title music, its main menu (frontendlook.md).
		_look = Content.Frontend.CFrontEndLookReader.Read(directories);
		if (_look.Slideshow is not null)
		{
			Ui.CUiEarly.Begin(directories);                 // for the loading screen, read by the time it is up
		}
		_music.SetTitle(_look.TitleMusic);
		_music.SetGameStart(_look.GameStart);
		// The sound effects, by the same settings (docs/mechanics/sound.md); every screen's files are given them.
		_sounds = new Audio.CSoundEffects { Name = "SoundEffects" };
		_sounds.Setup(directories, () => _session?.Settings ?? _frontEnd?.Settings ?? _startSettings);
		// How loud the player set single sounds, an enhanced game's: laid over the file as it stands when they are kept,
		// and over the copy a running game holds of it (sound.md, section 9).
		if (Content.Rules.CRulesReader.IsEnhanced(directories))
		{
			_sounds.SetVolumes(ownSettings.SoundVolumes);
			_sounds.VolumesChanged += volumes =>
			{
				string path = Content.Settings.CEnhancedSettingsFile.DefaultPath(directories);
				Content.Settings.CEnhancedSettingsFile.WriteFile(
					Content.Settings.CEnhancedSettingsFile.Read(path, _ => { }) with { SoundVolumes = volumes }, path);
				if (_session is { } session && IsInstanceValid(session))
				{
					session.TakeSoundVolumes(volumes);
				}
			};
		}
		AddChild(_sounds);
		// The battles' sounds muffled with the music while a hushing window is up (frontendlook.md, section 8.4).
		_music.Hushed = _sounds.FollowHush;
		// The original's cursors, read once as its start reads them, or the system's arrow by the player's own setting
		// (docs/mechanics/cursors.md); every screen's files are given them.
		_cursors = new Gui.CGameCursors(directories, ownSettings.GameCursors);
		Ui.CUiEarly.Cursors = _cursors;
		// And how the interface and the camera move, by the same file (gameoptions.md, section 3).
		Gui.CInterfaceMotion.SetSpeed(ownSettings.InterfaceSpeed);
		Gui.CInterfaceMotion.Set(ownSettings.InterfaceSway, ownSettings.UnitMotion, ownSettings.BattleEffects, ownSettings.AlliedBattles);
		Gui.CInterfaceMotion.SetCameraSway(ownSettings.CameraSway);
		AddChild(_cursors);
		_surfaces = new Map.CMapSurfaceKeeper(this);
		// The map inspector instead of a game, in silence (docs/mapinspector.md, section 6).
		if (CLaunchContract.WantsMapInspector(CSession.UserArguments()))
		{
			Guarded(ShowMapInspector());
			return;
		}
		// The interface language's check instead of a game: the interface files read and every declared window made, with
		// no front end and no map - which runs headless too (docs/mechanics/uilanguage.md, section 20.2).
		if (CSession.UserArguments().Contains(Ui.CUiCheckRun.Switch))
		{
			Guarded(Ui.CUiCheckRun.RunAlone(this, directories, _language, _sounds, _cursors));
			return;
		}
		PlayTitleOnFirstFrame();
		if (CSession.UserArguments().Any(SaysWhatToPlay))
		{
			Guarded(StartSwitched());
		}
		else
		{
			// The game's switches want a game, which nothing has said to play; the front end plays only the clicks.
			string[] unused = CSession.UserArguments()
				.Where(argument => argument.StartsWith("--") && !FrontEndSwitches.Any(argument.StartsWith) && !CModSwitch.Is(argument)
					&& !CLaunchContract.Is(argument) && !argument.StartsWith(LuaSwitch))
				.ToArray();
			if (unused.Length > 0)
			{
				GD.Print($"No --country=, --load= or --replay=, so the main menu; left aside: {string.Join(" ", unused)}");
			}
			ShowFrontEnd();
		}
	}

	/// <summary>The developer's switch that runs the install's Lua on the original's interpreter: <c>--lua=5.1.4</c>.</summary>
	private const string LuaSwitch = "--lua=";

	/// <summary>
	/// The interpreter the install's Lua runs on, for the whole run: LuaJIT, or the original's Lua 5.1.4 that
	/// <c>--lua=5.1.4</c> or <c>OPENHOI3_LUA=5.1.4</c> chooses (docs/mechanics/lua.md, section 1). Before anything loads Lua.
	/// </summary>
	private static void ChooseLua()
	{
		if (CSession.UserArguments().LastOrDefault(argument => argument.StartsWith(LuaSwitch)) is { } lua
			&& !OpenHOI3.Lua.Native.CLuaInterpreter.Choose(lua[LuaSwitch.Length..]))
		{
			GD.PushError($"{lua} names no interpreter; it may be --lua=luajit or --lua=5.1.4. LuaJIT runs the scripts.");
		}
		GD.Print($"Lua: {OpenHOI3.Lua.Native.CLuaInterpreter.Description}");
	}

	/// <summary>
	/// Where a game's playthrough record is kept, for the whole run: a file of each game's own in the user's cache folder,
	/// or memory with <c>OPENHOI3_RECORD=memory</c> (docs/mechanics/playthrough.md, section 4.3) - and the files a game
	/// that died left there deleted. Before any game is made.
	/// </summary>
	private static void ChooseRecordStore()
	{
		string? folder = Sim.Playthrough.CPlaythroughStoreFolder.Chosen(fileByDefault: true);
		Sim.Playthrough.CPlaythroughStore.Folder = folder;
		if (folder is null)
		{
			GD.Print("Playthrough record: in memory.");
			return;
		}
		int swept = Sim.Playthrough.CPlaythroughStoreFolder.Sweep(folder);
		GD.Print($"Playthrough record: a file of each game's own in {folder}" + (swept > 0 ? $"; {swept} left by a game that ended unclosed deleted." : "."));
	}

	/// <summary>
	/// The title theme once the first frame of ours is drawn - the loading screen, or the main menu - and not while the
	/// engine's own splash still stands, which it does until <c>_Ready</c> has made the first screen (docs/mechanics/music.md,
	/// section 3).
	/// </summary>
	private async void PlayTitleOnFirstFrame()
	{
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		_music.PlayTitle();
	}

	/// <summary>
	/// The install to play, or null with the reason shown. The one the launcher names with <c>--install=</c>, first
	/// (<c>docs/launcher.md</c>, section 5); else, run from the editor, it is found by walking up from the project; an
	/// exported build plays the install it was placed in, the folder of its executable
	/// (<see cref="CDirectorySettings.BesideExecutable"/>).
	/// </summary>
	private CDirectorySettings? FindInstall()
	{
		if (CLaunchContract.Install(CSession.UserArguments()) is { } named)
		{
			CDirectorySettings? given = CDirectorySettings.Named(named);
			if (given is null)
			{
				ShowMessage("OpenHOI3 was told to play the Hearts of Iron 3 install at\n\n" + named
					+ "\n\nand this is not one: it has no interface, gfx and localisation folders.");
			}
			return given;
		}
		if (!OS.HasFeature("editor"))
		{
			string executable = OS.GetExecutablePath();
			CDirectorySettings? beside = CDirectorySettings.BesideExecutable(executable);
			if (beside is null)
			{
				ShowMessage("OpenHOI3 plays the Hearts of Iron 3 install it is placed in, and this is not one:\n\n" +
					System.IO.Path.GetDirectoryName(executable) +
					"\n\nStart it from the OpenHOI3 launcher, or put OpenHOI3.exe and its data folder beside hoi3_tfh.exe.");
			}
			return beside;
		}
		string projectDirectory = ProjectSettings.GlobalizePath("res://");
		CDirectorySettings? directories = CDirectorySettings.Discover(projectDirectory);
		// Off Windows, then the Steam libraries, where Steam's Linux client puts the game (CInstallSearch).
		var steamInstalls = new List<string>();
		if (directories is null && !System.OperatingSystem.IsWindows())
		{
			steamInstalls = CInstallSearch.SteamLibraries(CInstallSearch.SteamFolderOffWindows())
				.Select(library => System.IO.Path.Combine(library, "steamapps", "common", CInstallSearch.SteamFolder)).ToList();
			if (CInstallSearch.Find(steamInstalls) is { } steamInstall)
			{
				directories = CDirectorySettings.Named(steamInstall);
			}
		}
		if (directories is null)
		{
			ShowMessage("No Hearts of Iron 3 install was found. Looked in:\n\n" +
				string.Join("\n", CDirectorySettings.SearchedLocations(projectDirectory).Concat(steamInstalls)));
		}
		return directories;
	}

	/// <summary>
	/// The install with the mods the command line selects laid over it (docs/mechanics/mods.md, section 3): the original's
	/// own reading of the engine's arguments - the original launcher starts it with <c>-mod=mod/&lt;file&gt;.mod</c>, and
	/// <c>-userdir=</c> moves the player's folder - and the developer's <c>--mod=&lt;name&gt;</c> after <c>--</c>. A mod
	/// named that is not there, or not valid, is played without, as the original plays it; here it is said.
	/// </summary>
	private static CDirectorySettings WithModsNamed(CDirectorySettings directories)
	{
		// The engine's own arguments, up to the user's after "--", joined back into the line the launcher wrote.
		string commandLine = string.Join(" ", OS.GetCmdlineArgs().TakeWhile(argument => argument != "--"));
		(List<string> values, string? userDir) = CModSwitch.Parse(commandLine);
		if (userDir is not null)
		{
			directories = directories.WithDocumentsFolder(userDir);
		}
		values.AddRange(CModSwitch.DeveloperNames(CSession.UserArguments())
			.Select(name => CModReader.VirtualPathFor(directories.GameRoot, directories.DocumentsFolder, name)));
		if (values.Count == 0)
		{
			return directories;
		}
		IReadOnlyList<CMod> mods = CModReader.Select(directories.GameRoot, directories.DocumentsFolder, values);
		if (mods.Count == 0)
		{
			CDiagnostics.Warn("No mod is selected, so the install is played as it is");
			return directories;
		}
		CDirectorySettings modded = directories.WithMods(mods);
		GD.Print($"Mods: {string.Join(", ", mods.Select(mod => mod.Name))} - {string.Join(", ", modded.Layers)}; "
			+ $"the player's folder {modded.UserFolder}");
		return modded;
	}

	/// <summary>The switches the front end plays itself, and the empty <c>--country=</c> that brought it up.</summary>
	private static readonly string[] FrontEndSwitches =
		{ "--click=", "--screenshot=", "--country=", "--loadingshot=", UiScaleSwitch, "--uiwatch" };

	/// <summary>
	/// <c>--uiscale=0.75</c>: the interface drawn at that scale for this run, whatever the player's file says - and the
	/// one way a run a script drives gets a scale at all (docs/mechanics/gameoptions.md, section 3).
	/// </summary>
	private const string UiScaleSwitch = "--uiscale=";

	/// <summary>
	/// The settings' <c>graphics</c> keys the original makes its device by, as the run begins (docs/mechanics/settings.md,
	/// section 1): <c>vsync</c> - on, a frame waits for the screen's refresh, off it does not - and <c>adapter</c>, the
	/// display the game is on, where the file names one; the first, which the file never writes, is where the system
	/// opens the window, its primary screen. No window of the original's changes either; the game options' Video tab of
	/// ours changes the display where a mod declares its row (<see cref="Screens.CGameOptionsWindow.ApplyAdapter"/>).
	/// </summary>
	private static void ApplyGraphicsSettings(Content.Settings.CUserSettings settings)
	{
		if (DisplayServer.GetName() == "headless")
		{
			return;
		}
		DisplayServer.WindowSetVsyncMode(settings.Vsync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
		if (settings.Adapter == 0 || OS.HasFeature("editor"))
		{
			return;
		}
		if (!Screens.CGameOptionsWindow.ApplyAdapter(settings.Adapter))
		{
			GD.PushWarning(Interface.Screens.CAdapterScreen.Invalid);
		}
	}

	/// <summary>
	/// Whether an argument says what game to play: one of <see cref="GameSwitches"/> with something after it. An empty
	/// <c>--country=</c> - a launch configuration's prompt left empty - says nothing, and the main menu comes up.
	/// </summary>
	private static bool SaysWhatToPlay(string argument)
	{
		return GameSwitches.Any(name => argument.StartsWith(name) && argument[name.Length..].Trim().Length > 0);
	}

	/// <summary>A loading screen over everything, its lines written from the localisation given where one is read.</summary>
	/// <summary>Seconds the loading screen takes to go to black before a game opens from it under the new map look.</summary>
	private const float OpeningFadeOut = 0.9f;

	private CLoadingScreen OpenLoadingScreen(CLocalisation? localisation = null)
	{
		var screen = new CLoadingScreen { Name = "LoadingScreen" };
		// The pictures of the theme the player has chosen, where the mod gives it its own (frontendlook.md, section 2).
		string theme = _look.ThemedSlideshows.Count == 0 ? "" : Content.Settings.CEnhancedSettingsFile.Read(
			Content.Settings.CEnhancedSettingsFile.DefaultPath(_directories), _ => { }).UiTheme;
		screen.Setup(_directories, firstOnly: _menuReached, _look.SlideshowFor(theme));
		AddChild(screen);
		// Busy while anything loads, as the original's is through its load and a game's launch (cursors.md, section 2).
		_cursors.Show(Content.Cursors.ECursor.Busy);
		screen.Localisation = localisation;
		return screen;
	}

	private MapInspector.CMapInspector? _inspector;

	/// <summary>
	/// The map inspector read and shown under the loading screen - and, as its window asks for a reload, read again and put in
	/// the place of the one there was, which keeps what it was looking at (docs/mapinspector.md, section 6).
	/// </summary>
	private async Task ShowMapInspector(MapInspector.CMapInspectorContent? before = null, MapInspector.CMapInspectorKept? kept = null)
	{
		CLoadingScreen screen = OpenLoadingScreen(before?.Localisation);
		await screen.Drawn();
		if (_inspector is { } old)
		{
			_inspector = null;
			RemoveChild(old);
			old.QueueFree();
		}
		// The map of the folder it is edited in, where that is not the mod's own (docs/mapeditor.md, section 3).
		CDirectorySettings directories = kept?.Folder is { } folder && _directories.Mods.Count > 0
			? _directories.WithMods(_directories.Mods.Select((mod, place) => place == 0 ? mod with { Folder = folder } : mod).ToList()) : _directories;
		MapInspector.CMapInspectorContent content = await MapInspector.CMapInspectorContent.Load(screen, directories, _surfaces, _language, before);
		content.Gui.Cursors = _cursors;
		var inspector = new MapInspector.CMapInspector();
		inspector.Setup(directories, content, _surfaces, kept);
		inspector.ReloadRequested += now => Guarded(ShowMapInspector(content, now));
		await screen.OnMain(CLoadingSteps.World, () =>
		{
			AddChild(inspector);
			MoveChild(inspector, 0);
		}, steps: 2);
		_inspector = inspector;
		await screen.Settled();
		screen.QueueFree();
		_cursors.Show(Content.Cursors.ECursor.Normal);
		_menuReached = true;
		if (kept is null && CLaunchContract.InspectedProvince(CSession.UserArguments()) is { } province)
		{
			inspector.GoTo(province);
		}
	}

	/// <summary>A new front end, any game ended first; called deferred, at the end of a frame.</summary>
	private void ShowFrontEnd()
	{
		Guarded(ShowFrontEndLoaded());
	}

	/// <summary>The front end read and made under the loading screen (<c>docs/mechanics/loadingscreen.md</c>).</summary>
	private async Task ShowFrontEndLoaded()
	{
		CLocalisation? known = _session?.Localisation;
		if (_session is not null)
		{
			RemoveChild(_session);
			_session.QueueFree();
			_session = null;
		}
		Ui.CUiEarly.Nation = "";
		CLoadingScreen screen = OpenLoadingScreen(known);
		Ui.CUiUnseenAhead? ahead = null;
		FrontEnd.CFrontEndContent content = await FrontEnd.CFrontEndContent.Load(screen, _directories, _surfaces, _language, gui =>
		{
			gui.Sounds = _sounds;
			_sounds.InPlace = name => gui.UiLanguage?.Look.Heard(name) ?? name;
			// The declared windows drawn once while the rest is read, so that no game's loading has to (loadingscreen.md, section 4).
			if (gui.UiLanguage is { } language && DisplayServer.GetName() != "headless")
			{
				AddChild(ahead = new Ui.CUiUnseenAhead(language, screen));
			}
		});
		content.Gui.Cursors = _cursors;
		var frontEnd = new FrontEnd.CFrontEnd { Name = "FrontEnd", Surfaces = _surfaces, Look = _look };
		frontEnd.Setup(_directories, content, first: !_frontEndShown);
		_frontEndShown = true;
		frontEnd.PlayRequested += chosen => Guarded(Play(chosen));
		frontEnd.MadeWith = MadeWith;
		frontEnd.ReplayRequested += (path, look) => Guarded(WatchReplay(path, look));
		frontEnd.JoinRequested += (player, address) => Guarded(JoinFromMenu(frontEnd, player, address));
		frontEnd.JoinCancelled += () =>
		{
			_joinAttempt++;
			LeaveNet();
		};
		frontEnd.HostLobbyOpened += () => Guarded(HostLobby(frontEnd));
		frontEnd.NetLobbyLeft += () =>
		{
			_joinAttempt++;
			LeaveNet();
		};
		// The map made under "Creating the World...", the original stepping the pictures at the province names too - in two
		// pieces on the main thread, the map's surface and then the rest, with a frame drawn between (loadingscreen.md, section 3).
		await screen.OnMain(CLoadingSteps.World, frontEnd.PrepareMap, steps: 2);
		await screen.OnMain(CLoadingSteps.World, () =>
		{
			AddChild(frontEnd);
			MoveChild(frontEnd, 0);
		});
		_frontEnd = frontEnd;
		await screen.Settled();
		// Every way the map's surface is drawn made now, under the loading screen, as a game's loading makes them: made later,
		// once the lobby lets them be made, each held a frame some 140 ms as the lobby's camera came down
		// (loadingscreen.md, section 3).
		var ways = System.Diagnostics.Stopwatch.StartNew();
		// The lobby drawn behind the loading screen meanwhile, so that its first showing compiles no shader and lays out no
		// face at a new size: drawn first as it opened, that held its first frame some 115 ms.
		frontEnd.DrawLobbyUnseen(true);
		await screen.Drawn();
		while (frontEnd.PrepareMapStep())
		{
			await screen.Drawn();
			await screen.Breathe();
		}
		await screen.Drawn();
		frontEnd.DrawLobbyUnseen(false);
		if (IsInstanceValid(ahead))
		{
			ahead!.QueueFree();                             // what it has not come to is left to the game's loading: nothing of it runs behind the menu
		}
		GD.Print($"Front end's map ways made in {ways.ElapsedMilliseconds} ms.");
		// What the loading let go of collected behind the loading screen - and a game left, its session freed by now and
		// nothing of it reached (docs/performance.md, section 12). Left to the collector, the first collection came as the
		// lobby opened, a pause of some 40 ms in its first frame.
		GD.Print(await screen.Work("", Content.Memory.CMemoryReturn.GiveBack));
		// A mod's title music: the loading's part faded out with the screen, and the drop with the menu's entrance
		// (frontendlook.md, sections 3 and 5).
		if (_look.TitleMusic is { } title && _music.IntroPlaying && Gui.CInterfaceMotion.Animations)
		{
			await System.Threading.Tasks.Task.WhenAll(_music.EndIntro(), screen.FadeToBlack(title.FadeOut));
		}
		// From the drop to the hit the screen stays black, the track's own lead-in heard, and the entrance comes on the hit.
		// Where nothing of the interface moves there is no entrance to wait for.
		if (_music.Drop() && _look.TitleMusic is { } cue && cue.Hit > cue.Drop && Gui.CInterfaceMotion.Animations)
		{
			ulong until = Time.GetTicksMsec() + (ulong)((cue.Hit - cue.Drop + 1f) * 1000f);
			while ((_music.TitlePosition ?? cue.Hit) < cue.Hit && Time.GetTicksMsec() < until)
			{
				await screen.Drawn();
			}
		}
		screen.QueueFree();
		// The front end's own cursor, normal, set as it becomes the screen (cursors.md, section 2).
		_cursors.Show(Content.Cursors.ECursor.Normal);
		_menuReached = true;
		frontEnd.Begin();
		// The recordings no save leads to any more, cleared at the main menu, where nothing of this run's records - on a
		// worker, the saves' tops read (docs/replay.md, section 10.1).
		string saveFolder = frontEnd.SaveFolder;
		if (Content.Rules.CRulesReader.IsEnhanced(_directories))
		{
			MakeReplayFolders(saveFolder);
		}
		_ = Task.Run(() => ClearRecordings(saveFolder));
	}

	/// <summary>
	/// Makes the folders a replay is put in and written to (docs/replay.md, section 17): an enhanced game's alone, whose
	/// lobby has the buttons - a faithful game's folder of saves is the original's too.
	/// </summary>
	private static void MakeReplayFolders(string saveFolder)
	{
		try
		{
			Content.Replays.CReplayArchive.MakeFolders(saveFolder);
		}
		catch (System.Exception failed) when (failed is System.IO.IOException or System.UnauthorizedAccessException)
		{
			CDiagnostics.Warn($"Replays: the import and export folders were not made: {failed.Message}");
		}
	}

	/// <summary>Clears the recordings beside a folder of saves that no save leads to, and says what it took.</summary>
	private static void ClearRecordings(string saveFolder)
	{
		try
		{
			Content.Replays.CReplayCleared cleared = Content.Replays.CReplayClearing.Clear(saveFolder, System.DateTime.UtcNow,
				problem => GD.Print($"Replays: {problem}"));
			if (cleared.Recordings > 0)
			{
				GD.Print($"Replays: {cleared.Recordings} recordings no save leads to cleared, "
					+ $"{Interface.Screens.CLobbyRulesText.Size(cleared.Bytes)}.");
			}
		}
		catch (System.Exception failed) when (failed is System.IO.IOException or System.UnauthorizedAccessException)
		{
			CDiagnostics.Warn($"Replays: the recordings were not cleared: {failed.Message}");
		}
	}

	/// <summary>What the mod declares of the front end's look, read once for the run (<c>docs/mechanics/frontendlook.md</c>).</summary>
	private Content.Frontend.CFrontEndLook _look = Content.Frontend.CFrontEndLook.None;

	/// <summary>Whether a front end has been shown, the first alone playing the developer's clicks.</summary>
	private bool _frontEndShown;

	/// <summary>
	/// Whether the first main menu has come up: the original lets every loading picture but the first go then, so every
	/// loading screen after it shows the first (docs/mechanics/loadingscreen.md, section 1).
	/// </summary>
	private bool _menuReached;

	/// <summary>
	/// Play pressed: the loading screen up, the front end put away, the game made on the screen's thread and played; the
	/// front end freed.
	/// </summary>
	/// <summary>Seconds the loading screen takes to come up out of the black the lobby went into as Play was pressed.</summary>
	private const float LoadingFromBlack = 1.2f;

	private async Task Play(CCountryTag? chosen)
	{
		if (_frontEnd is not { } frontEnd)
		{
			return;
		}
		// A mod's game start: its sound, and its song under the loading screen (frontendlook.md, section 3).
		_music.StartGame();
		// And the lobby going before the loading screen comes up, where the mod gives it the time: its window told, the map
		// taken down into blur and black.
		bool left = false;
		if (_look.GameStart is { Leave: > 0f } start)
		{
			await frontEnd.Leave(start.Leave);
			left = true;
		}
		CLoadingScreen screen = OpenLoadingScreen(frontEnd.Localisation);
		// Out of the dark the lobby went into, the loading screen comes up rather than cutting in.
		if (left)
		{
			screen.FadeFromBlack(LoadingFromBlack);
		}
		await screen.Drawn();
		_startSettings = frontEnd.Settings;
		_frontEnd = null;
		RemoveChild(frontEnd);
		FrontEnd.CPreparedGame game;
		try
		{
			game = await screen.Work(CLoadingSteps.AdaptingHistory, () => frontEnd.Prepare(chosen));
		}
		finally
		{
			frontEnd.QueueFree();
		}
		// What the rest asks of the front end, read now: the front end is let go of here, and the worlds it made with it,
		// so that nothing of them is held while the game is loaded again to be recorded (docs/performance.md).
		string? hostAs = frontEnd.HostAs;
		string? loadedFrom = frontEnd.LoadedSavePath;
		// The files the front end read, as their checksum was worked out beside the menu (docs/replay.md, section 17).
		string? files = frontEnd.PlayHash;
		frontEnd = null!;
		// A game the lobby's rule says to record is recorded beside its saves from here (docs/replay.md, section 10).
		CReplayFile? recording = null;
		if (_net is null && hostAs is null && game.State.Rules.Enhanced && game.State.GamePlay.RecordReplay
			&& (game.State.Played.Count > 0 || game.State.Observed))
		{
			recording = await screen.Work("", () => BeginRecording(ref game, loadedFrom, files));
		}
		if (hostAs is not null && game.State.Played.Count > 0)
		{
			// Host brought the lobby up (frontend.md, section 8): the game is hosted from its first frame. The machines
			// in the lobby wait to join it with the countries they chose, and are sent it at that frame
			// (docs/multiplayer.md, section 7).
			if (_net is Multiplayer.CNetHost lobby)
			{
				lobby.SetHostCountry(game.State.Played.First());
			}
			else
			{
				await Host(screen, game.State.Played.First(), SettingsPort);
			}
			// The lobby's rule to record: the host's game is sent again at its first frame, to the host too, and recorded
			// from the game loaded then (docs/replay.md, section 14).
			if (_net is Multiplayer.CNetHost hosted && game.State.Rules.Enhanced && game.State.GamePlay.RecordReplay)
			{
				hosted.RecordWanted = true;
				hosted.ReplayOptions = FrontEnd.CLobbyOptions.Values(game.State.GamePlay, game.State.Automation);
			}
		}
		await StartSession(screen, game, replayFile: recording, arriving: (_net as Multiplayer.CNetHost)?.Arriving, newGame: loadedFrom is null);
	}

	/// <summary>The lobby's Watch replay: the game that led to the save played back in the front end's place.</summary>
	private async Task WatchReplay(string savePath, CCountryTag? look)
	{
		_replayLook = look;
		if (_frontEnd is not { } frontEnd)
		{
			return;
		}
		CLoadingScreen screen = OpenLoadingScreen(frontEnd.Localisation);
		await screen.Drawn();
		if (!await PlaySaveRecording(screen, savePath, switched: false))
		{
			screen.QueueFree();
		}
	}

	/// <summary>The folder of recordings beside this machine's saves.</summary>
	private string ReplayStore => Content.Replays.CReplayStore.Folder(
		System.IO.Path.Combine(_directories.UserFolder, Content.Saves.CSaveFiles.FolderFor(_directories)));

	/// <summary>What a recording is made with and plays back on: the engine's version and the rules.</summary>
	private string MadeWith() => Content.Launch.CEngineFile.VersionBeside(OS.GetExecutablePath()) + " "
		+ Content.Rules.CRulesReader.Read(_directories, _ => { }).Text;

	/// <summary>
	/// A game Play made, recorded from here (docs/replay.md, section 10). The game recorded is always one loaded from a
	/// save, with the install's Lua begun afresh, because that is what a playback can make again: a new game is entered
	/// - its first frame run - written as a save, kept as the recording's start, and loaded; a save played on is loaded
	/// again. A save that names its
	/// place in a recording that is still there goes on from it; any other begins a recording of its own. Touches no
	/// engine object.
	/// </summary>
	/// <param name="game">
	/// The game Play made, given up once its save is in hand - its Lua closed, and nothing of it held here or by the
	/// caller - so that it and the game loaded again are never held at once, which for a big save was most of the
	/// load's peak (docs/performance.md); the game recorded in its place on the way out.
	/// </param>
	/// <param name="playChecksum">
	/// The play checksum of the files the game was made from, in hexadecimal, kept in the recording's header; worked out
	/// here where none is given (docs/replay.md, section 17).
	/// </param>
	private CReplayFile BeginRecording(ref FrontEnd.CPreparedGame game, string? loadedFrom, string? playChecksum = null)
	{
		if (playChecksum is null)
		{
			PlayChecksum();
			playChecksum = _playHash ?? "";
		}
		Sim.CGameState? made = game.State;
		string store = ReplayStore;
		// Nobody's in a game watched, whose stand-in and answers are kept in the recording instead (docs/replay.md, section 19).
		CCountryTag? chosen = made.Observed ? null : made.Played.First();
		bool observed = made.Observed;
		List<CCountryTag>? standIns = observed ? made.StandIns.ToList() : null;
		List<KeyValuePair<int, string>>? answers = observed ? made.StandInAnswers.ToList() : null;
		List<int> options = FrontEnd.CLobbyOptions.Values(made.GamePlay, made.Automation);
		CReplayLink? parent = loadedFrom is not null && made.ReplayLink is { } link
			&& System.IO.File.Exists(Content.Replays.CReplayStore.PathOf(store, link.Segment)) ? link : null;
		string name = Content.Replays.CReplayStore.NewName();
		byte[]? save;
		if (parent is not null)
		{
			// The save's text, a compressed save's taken out of its archive: a recording's start is kept as text.
			save = Content.Saves.CSaveArchive.ReadBytes(loadedFrom!);
			// The save the game goes on from kept beside the recording as its start, as a new game's is: a playback may
			// begin here, at the load the player made, without playing what came before (docs/replay.md, section 18).
			Content.Replays.CReplayStore.WriteStart(store, name, save);
		}
		else
		{
			if (!made.LoadedFromSave && game.Simulation is null)
			{
				// A new game is entered before it is written: its first frame is where every country's units are put under
				// the theatres they stand in (agents.md, section 2.1), and a save keeps nothing of a sort still owed - a
				// game loaded from one written before it leaves those units under no headquarters for good.
				_ = new Sim.CSimulation(made);
			}
			save = System.Text.Encoding.Latin1.GetBytes(Content.Saves.CSaveWriter.Write(made, game.Localisation.Localise));
			Content.Replays.CReplayStore.WriteStart(store, name, save);
		}
		var scripts = new OpenHOI3.Lua.CAiScripts(_directories);
		// The game made given up, and the save's bytes with it once on disk, before the save is loaded again: its Lua, and
		// its playthrough record and the record's file (playthrough.md, section 4.3) - the game read again is the one played.
		game.AiScripts.Dispose();
		made.Playthrough.Dispose();
		game = game with { State = null!, AiScripts = null!, Simulation = null };
		made = null;
		string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"openhoi3_replay_{System.Environment.ProcessId}.hoi3");
		System.IO.File.WriteAllBytes(path, save);
		save = null;
		Sim.CGameState state;
		try
		{
			state = LoadRecorded(path, parent is null ? chosen : null, game.Localisation, game.Map, scripts, standIns, answers);
		}
		finally
		{
			System.IO.File.Delete(path);
		}
		var header = new CReplayHeader(chosen is { } who ? new[] { who } : System.Array.Empty<CCountryTag>(), state.Seed, name, parent,
			MadeWith(), options, PlayChecksum: playChecksum, StandIns: standIns, StandInAnswers: answers, Observed: observed);
		void ApplyOptions() => FrontEnd.CLobbyOptions.Apply(options, state.GamePlay, state.Automation);
		if (parent is not null && observed)
		{
			Sim.Observer.CObserverGame.TakeUpLoaded(state, header, ApplyOptions);
		}
		else if (parent is not null && chosen is { } player)
		{
			Sim.Commands.CSetPlayedCommand.TakeUpLoaded(state, player, ApplyOptions);
		}
		else
		{
			ApplyOptions();
		}
		// The save read again carries the rule it was written with: the record follows the lobby's, as Play made it.
		state.Playthrough.FollowRule(state);
		state.ReplayLink = parent;
		(CReplayFile file, CReplay recording) = Content.Replays.CReplayStore.Begin(store, header with { Played = state.Played.ToList() });
		state.Replay = recording;
		GD.Print($"Replay: recording {name}" + (parent is null ? ", from a start of its own." : $", on from {parent.Text}."));
		game = game with { State = state, AiScripts = scripts };
		return file;
	}

	/// <summary>
	/// A host's recording of the game it has just loaded - the bytes every machine was sent (docs/replay.md, section 14):
	/// on from the place those bytes were saved at where that is in a recording still there, else with the bytes as
	/// its start. The host's session records to it as it binds. Touches no engine object.
	/// </summary>
	private CReplayFile? BeginNetRecording(Multiplayer.CNetHost host, Sim.CGameState state, byte[] bytes, IReadOnlyList<CCountryTag> played)
	{
		if (!state.Rules.Enhanced)
		{
			host.RecordWanted = false;
			return null;
		}
		string store = ReplayStore;
		CReplayLink? parent = host.ReplayParent is { } link
			&& System.IO.File.Exists(Content.Replays.CReplayStore.PathOf(store, link.Segment)) ? link : null;
		string name = Content.Replays.CReplayStore.NewName();
		// Kept as its start on from a place too, as every recording's is (docs/replay.md, section 18).
		Content.Replays.CReplayStore.WriteStart(store, name, bytes);
		(CReplayFile file, _) = Content.Replays.CReplayStore.Begin(store,
			new CReplayHeader(played.ToList(), state.Seed, name, parent, MadeWith(), host.ReplayOptions, Net: true,
				PlayChecksum: _playHash ?? ""));
		host.ReplayOptions = null;
		host.Record = (file.Write, name);
		state.ReplayLink = parent;
		GD.Print($"Replay: recording {name} of the game hosted, {string.Join(", ", played)} played" +
			(parent is null ? ", from a start of its own." : $", on from {parent.Text}."));
		return file;
	}

	/// <summary>A save's file loaded as a game, played by <paramref name="played"/> or else by the save's own player.</summary>
	private Sim.CGameState LoadRecorded(string path, CCountryTag? played, CLocalisation localisation, Content.Map.CMap map,
		OpenHOI3.Lua.CAiScripts scripts, IEnumerable<CCountryTag>? standIns, IEnumerable<KeyValuePair<int, string>>? answers)
	{
		Content.Definitions.CCountries countries = Content.Definitions.CCountries.Load(_directories, localisation);
		return Content.Saves.CSaveLoader.Load(_directories, map, localisation, countries, path, played, scripts,
			standIns: standIns, standInAnswers: answers).State;
	}

	/// <summary>The recordings a playback of a save goes through, and which of them is being played.</summary>
	private List<Content.Replays.CReplaySegment>? _replayChain;
	private int _replayAt;

	/// <summary>Whether the developer switches started the game, and whether the session made next runs them again.</summary>
	private bool _switchedStart;
	private bool _runSwitchesAgain;

	/// <summary>The country a playback is looked on through, chosen in the lobby; null for the one that played (docs/replay.md, section 15).</summary>
	private CCountryTag? _replayLook;

	/// <summary>Whether the developer switches asked for the playback, and not the lobby's button.</summary>
	private bool _replaySwitched;

	/// <summary>The switches' script in a playback, one for the run, across the sessions it goes through (docs/replay.md, section 18).</summary>
	private readonly Content.Replays.CPlaybackScript<CSession> _script = new();

	/// <summary>
	/// <c>--replay=</c> with a save: the game that led to it played back from its start, through every save and load on
	/// the way (docs/replay.md, section 10). Answers whether there was anything to play.
	/// </summary>
	private async Task<bool> PlaySaveRecording(CLoadingScreen screen, string savePath, bool switched = true)
	{
		string store = Content.Replays.CReplayStore.Folder(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(savePath))!);
		CReplayLink? link = System.IO.File.Exists(savePath)
			? Content.Replays.CReplayStore.LinkOf(Content.Saves.CSaveArchive.ReadText(savePath)) : null;
		List<Content.Replays.CReplaySegment>? chain = link is null ? null
			: Content.Replays.CReplayStore.Chain(store, link, problem => GD.Print($"--replay: {problem}"));
		byte[]? start = chain is null ? null : Content.Replays.CReplayStore.ReadStart(store, chain[0].Header.Segment ?? "");
		if (chain is null || start is null)
		{
			GD.Print($"--replay: {savePath} " + (link is null ? "names no recording." : chain is null
				? "names a recording that cannot be followed back to its start." : "names a recording whose start is missing."));
			return false;
		}
		string made = MadeWith();
		foreach (Content.Replays.CReplaySegment segment in chain.Where(segment => segment.Header.Made != made))
		{
			GD.Print($"--replay: the recording {segment.Header.Segment} was made with '{segment.Header.Made}' and this is " +
				$"'{made}': it may not fit.");
		}
		GD.Print($"--replay: {chain.Count} recordings lead to {savePath}.");
		_replayChain = chain;
		_replayAt = 0;
		_replaySwitched = switched;
		_replayStore = store;
		_replayPlaces = new Content.Replays.CReplayPlaces(chain.Select(segment => segment.Until).ToList());
		_seekTarget = null;
		_standing = (0, -1);
		// When each place stands and which saves name it, read beside the playback for the bar (section 18).
		_replayTimeline = null;
		Content.Replays.CReplayPlaces places = _replayPlaces;
		string saveFolder = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(savePath))!;
		_ = Task.Run(() =>
		{
			try
			{
				Content.Replays.CReplayTimeline read = Content.Replays.CReplayTimeline.Read(chain, places, start, saveFolder);
				if (ReferenceEquals(_replayChain, chain))
				{
					_replayTimeline = read;
				}
			}
			catch (System.Exception failed) when (failed is System.IO.IOException or System.UnauthorizedAccessException)
			{
				GD.Print($"--replay: when the saves stand could not be read: {failed.Message}");
			}
		});
		await PlayRecording(screen, start);
		return true;
	}

	/// <summary>When each place of the playback stands and the saves that name it; null until read.</summary>
	private Content.Replays.CReplayTimeline? _replayTimeline;

	/// <summary>The folder of the recordings being played back, and the places a seek may go to (docs/replay.md, section 18).</summary>
	private string? _replayStore;
	private Content.Replays.CReplayPlaces? _replayPlaces;

	/// <summary>The place a seek runs to, while one does.</summary>
	private int? _seekTarget;

	/// <summary>
	/// The place the playback last stopped at, and the game's hours then - so that a playback still standing there goes
	/// back past it, and one played on from it back to it. Hours of -1 until a session of the playback has begun.
	/// </summary>
	private (int Place, long Hours) _standing;

	/// <summary>The speed the clock ran at before a seek, given back once it is over.</summary>
	private int? _seekSpeed;

	/// <summary>Where the playback stands among its places: the place it is at, or the last it passed.</summary>
	private int SeekAt(CSession session) =>
		_replayPlaces!.IndexOf(_replayAt, session.State.Replay?.LastMark ?? 0);

	/// <summary>
	/// Whether the playback stands at a place it stopped at, no hour run since - or at the save being watched, where it
	/// ended.
	/// </summary>
	private bool Standing(CSession session, int at) =>
		_standing.Place == at && _standing.Hours == session.State.TotalHours
		|| session.ReplayOver && at == _replayPlaces!.Count - 1;

	/// <summary>
	/// What the replay bar shows: where its previous and next save would go, where the playback stands, how many saves
	/// there are, and when each place stands - null while hours run beside the frame.
	/// </summary>
	private Interface.Screens.CReplaySeekView? SeekState(CSession session)
	{
		if (_replayPlaces is not { } places || session.GameBusy)
		{
			return null;
		}
		int at = _seekTarget ?? SeekAt(session);
		bool standing = _seekTarget is not null || Standing(session, at);
		Content.Replays.CReplayTimeline? timeline = _replayTimeline;
		return new Interface.Screens.CReplaySeekView(places.Previous(at, standing), places.Next(at), at, places.Count - 1,
			timeline?.Hours, timeline?.Saves, place => places[place].Mark == 0 && HasStart(places[place].Recording));
	}

	/// <summary>The replay bar's previous (-1) or next (+1) save (docs/replay.md, section 18), a second press moving a seek's target on.</summary>
	private void SeekSave(CSession session, int direction)
	{
		if (SeekState(session) is not { } view || (direction > 0 ? view.Next : view.Previous) is not { } to)
		{
			return;
		}
		SeekTo(session, to);
	}

	/// <summary>
	/// The playback moved to a place (docs/replay.md, section 18). Behind - or the place it last passed, where it has
	/// played on from it - the nearest start at or before the place is loaded, the recording's own where it has one, and
	/// the playback runs on from it to the place. Ahead the same where the player loaded a save on the way and its start
	/// is kept: the hours up to it are not played. Ahead with none on the way, it runs on at the top speed from where it
	/// stands. The place it stands at: nothing.
	/// </summary>
	private void SeekTo(CSession session, int to)
	{
		if (_replayPlaces is not { } places || session.GameBusy || to < 0 || to >= places.Count)
		{
			return;
		}
		if (_seekTarget is null && to == SeekAt(session) && Standing(session, to))
		{
			return;
		}
		_seekSpeed ??= session.Speed;
		_seekTarget = to;
		// A start at or before the place, loaded in this session's place: back, or on past a load the player made.
		int? from = places.LoadFor(to, SeekAt(session), _replayAt, HasStart);
		byte[]? start = from is null ? null
			: Content.Replays.CReplayStore.ReadStart(_replayStore!, _replayChain![from.Value].Header.Segment ?? "");
		// A place still ahead - the next, or a seek's target moved back but not past where the playback stands - is run to
		// where no start kept lies on the way, or it cannot be read.
		if (start is null && to > SeekAt(session))
		{
			RunTowardsTarget(session);
			return;
		}
		if (start is null)
		{
			GD.Print("--replay: no start of a recording at or before that save is kept; the playback stays where it is.");
			_seekTarget = null;
			return;
		}
		_replayAt = from!.Value;
		GD.Print($"--replay: to save {to}; from the start of recording {_replayAt + 1} of {_replayChain!.Count}.");
		session.GiveWayToReload();
		Guarded(PlayRecording(null, start));
	}

	/// <summary>Whether the save a recording of the chain begins from is kept beside it.</summary>
	private bool HasStart(int recording) => System.IO.File.Exists(
		Content.Replays.CReplayStore.StartPathOf(_replayStore!, _replayChain![recording].Header.Segment ?? ""));

	/// <summary>The playback set running to the seek's target: to its mark where it is in this recording, else to the recording's end.</summary>
	private void RunTowardsTarget(CSession session)
	{
		if (_seekTarget is not { } to || _replayPlaces is not { } places)
		{
			return;
		}
		(int recording, int mark) = places[to];
		if (recording == _replayAt && mark == 0)
		{
			SeekReached(session);
			return;
		}
		session.RunToSave(recording == _replayAt ? mark : null);
	}

	/// <summary>
	/// A playback session begun - from a start or across a load - going on with a seek where one runs; the playback's
	/// first stands at its start.
	/// </summary>
	private void ContinueSeek(CSession session)
	{
		if (_seekTarget is not null)
		{
			RunTowardsTarget(session);
		}
		else if (_standing.Hours < 0)
		{
			_standing = (_standing.Place, session.State.TotalHours);
		}
	}

	/// <summary>The seek's save reached: the clock stopped there at the speed it had before, and the place remembered.</summary>
	private void SeekReached(CSession session)
	{
		if (_seekTarget is not { } to)
		{
			return;
		}
		_standing = (to, session.State.TotalHours);
		_seekTarget = null;
		GD.Print($"--replay: at save {to} of {_replayPlaces!.Count - 1}, {session.State.Date} {session.State.Hour}h; the clock stopped.");
		session.EndSeek(_seekSpeed ?? session.Speed);
		_seekSpeed = null;
	}

	/// <summary>The recording at <see cref="_replayAt"/> played back from the save it begins at.</summary>
	private async Task PlayRecording(CLoadingScreen? screen, byte[] save)
	{
		Content.Replays.CReplaySegment segment = _replayChain![_replayAt];
		// A recording with a start of its own, and every recording of a game between machines, is of a game loaded with
		// the countries its header names; a single player's played on from a save is that save's game taken up.
		bool first = segment.Header.Parent is null || segment.Header.Net;
		CLocalisation? texts = _session?.Localisation ?? screen?.Localisation;
		await LoadNetGame(save, segment.Header.Played, screen, over: _replayAt == 0 ? null : Interface.Screens.CReplayText.Text(
			key => texts?.Localise(key) ?? key, Interface.Screens.CReplayText.LoadingKey,
			Interface.Screens.CReplayText.Loading), taken: state =>
		{
			void ApplyOptions()
			{
				if (segment.Header.Options is { } options)
				{
					FrontEnd.CLobbyOptions.Apply(options, state.GamePlay, state.Automation);
				}
			}
			if (!first && segment.Header.Observed)
			{
				Sim.Observer.CObserverGame.TakeUpLoaded(state, segment.Header, ApplyOptions);
			}
			else if (!first && segment.Header.Played.Count > 0)
			{
				Sim.Commands.CSetPlayedCommand.TakeUpLoaded(state, segment.Header.Played[0], ApplyOptions);
			}
			else
			{
				ApplyOptions();
				if (segment.Header.Net && segment.Header.Options is not null)
				{
					// The lobby's choices change who does a country's work and what it is played at.
					Sim.Settings.CAutomation.SetMinisters(state);
					Sim.Modifiers.CCountryModifiers.Rebuild(state);
				}
			}
			// The record as the lobby's rule to collect statistics had it, as the game recorded did (playthrough.md, section 1).
			state.Playthrough.FollowRule(state);
			CReplayFile file = CReplayFile.Open(segment.Path, state);
			state.Replay = CReplay.Replaying(file, segment.Until);
			return file;
		}, switched: _replaySwitched, asSaved: !first, recorded: segment.Header);
	}

	/// <summary>
	/// A playback at the end of its recording: where it stands at the save the next recording was begun from, the next is
	/// played back from that save - the load the player made. The save as the player loaded it where the next recording
	/// keeps it as its start (docs/replay.md, section 18), else the game written as that save here.
	/// </summary>
	private bool CrossToNextRecording()
	{
		if (_replayChain is null || _session is not { } session || _replayAt + 1 >= _replayChain.Count
			|| session.State.Replay?.StandsAt(_replayChain[_replayAt].Until) != true)
		{
			return false;
		}
		byte[] save = (_replayStore is null ? null
				: Content.Replays.CReplayStore.ReadStart(_replayStore, _replayChain[_replayAt + 1].Header.Segment ?? ""))
			?? System.Text.Encoding.Latin1.GetBytes(Content.Saves.CSaveWriter.Write(session.State, session.Localisation.Localise));
		_replayAt++;
		GD.Print($"--replay: on {session.State.Date} the game was saved and loaded; recording {_replayAt + 1} of {_replayChain.Count}.");
		Guarded(PlayRecording(null, save));
		return true;
	}

	/// <summary>
	/// A host's lobby opened: its port opened as soon as the play checksum is worked out, and the front end handed the
	/// host's part, through which it says how the lobby stands and hears what the others choose.
	/// </summary>
	private async Task HostLobby(FrontEnd.CFrontEnd frontEnd)
	{
		int attempt = ++_joinAttempt;
		string checksum = await Task.Run(PlayChecksum);
		if (attempt != _joinAttempt || _frontEnd != frontEnd || frontEnd.HostAs is null)
		{
			return;
		}
		// The files as they are now, which may be other than at the start: the menu shows the figure machines are let in by.
		frontEnd.ShowPlayChecksum(checksum);
		int port = frontEnd.Settings.Port;
		Multiplayer.CNetHost net;
		try
		{
			net = new Multiplayer.CNetHost(port, checksum, country: null, _banned, _playFiles) { AllowOtherFiles = () => AllowOtherFiles };
		}
		catch (System.Net.Sockets.SocketException failed)
		{
			// Taken by another program, or not this user's to open: said in the lobby's chat, which then hosts nothing.
			GD.PushWarning($"Multiplayer: port {port} could not be opened: {failed.Message}");
			frontEnd.SayNotHosted(port, failed.Message);
			return;
		}
		net.GameToLoad += (game, played) => Guarded(LoadNetGame(game, played));
		_net = net;
		frontEnd.LobbyNet = net;
		frontEnd.SayHosted(net.Port);
		GD.Print($"Multiplayer: the lobby hosted on port {net.Port}, play checksum {checksum[..8]}.");
	}

	/// <summary>The game about to be played hosted: its port opened, and machines let in by the play checksum.</summary>
	private async Task Host(CLoadingScreen screen, CCountryTag country, int port)
	{
		string checksum = await screen.Work("", PlayChecksum);
		var net = new Multiplayer.CNetHost(port, checksum, country, _banned, _playFiles) { AllowOtherFiles = () => AllowOtherFiles };
		net.GameToLoad += (game, played) => Guarded(LoadNetGame(game, played));
		_net = net;
		GD.Print($"Multiplayer: hosting on port {net.Port}, play checksum {checksum[..8]}.");
	}

	/// <summary>Counts the joins begun from the menu and cancelled, so that one cancelled knows it when its work comes back.</summary>
	private int _joinAttempt;

	/// <summary>
	/// An address given in the multiplayer menu (frontend.md, section 8): the connect log shown, up to three attempts to
	/// reach the host, then "Connecting..." - after them, as the original writes it - and the line that says how it went.
	/// A host that lets this machine in sends its game, which is loaded in the front end's place. The address may end in
	/// a colon and a port. *Ours*: the original's is the whole text, its port fixed.
	/// </summary>
	private async Task JoinFromMenu(FrontEnd.CFrontEnd frontEnd, string player, string address)
	{
		if (frontEnd.Multiplayer is not { } menu)
		{
			return;
		}
		int attempt = ++_joinAttempt;
		menu.ShowConnecting();
		// A name or an IPv4 address with a port after a colon, or an IPv6 address, bare or in brackets (CNetAddress).
		(address, int port) = Sim.Multiplayer.CNetAddress.Parse(address, SettingsPort);
		string checksum = await Task.Run(PlayChecksum);
		Sim.Multiplayer.CLineLink? link = null;
		for (int tries = 0; tries < 3 && link is null && address.Length > 0; tries++)
		{
			try
			{
				link = await Task.Run(() => Sim.Multiplayer.CLineLink.Connect(address, port));
			}
			catch (System.Exception failed) when (failed is System.Net.Sockets.SocketException or System.IO.IOException)
			{
				// Tried again; said below where none came through.
			}
		}
		if (attempt != _joinAttempt || _frontEnd != frontEnd)
		{
			link?.Dispose();
			return;
		}
		frontEnd.ShowPlayChecksum(checksum);
		menu.Log("CONNECTING");
		if (link is null)
		{
			menu.Log("GAME_NOT_FOUND");
			return;
		}
		var net = new Multiplayer.CNetClient(link, checksum, player, wanted: null, _playFiles) { FilesDiffered = WriteOtherFiles };
		bool came = false;
		bool admitted = false;
		net.GameToLoad += (game, played) =>
		{
			if (!came && _frontEnd == frontEnd)
			{
				// A game is reached: the player's name and the last host are kept, as the original keeps them on reaching a lobby.
				frontEnd.RememberPlayer(player);
			}
			came = true;
			Guarded(LoadNetGame(game, played));
		};
		_net = net;
		GD.Print($"Multiplayer: joining {address}:{port} as {player}; play checksum {checksum[..8]}.");
		while (!came && attempt == _joinAttempt && _net == net)
		{
			if (net.Admitted && !admitted)
			{
				admitted = true;
				menu.Log("HOTJOIN_ACCEPTED");
			}
			// The host is in its lobby: this machine goes to the same lobby, and waits there for the host's Play.
			if (net.LobbyVersion > 0 && frontEnd.LobbyNet != net)
			{
				frontEnd.OpenLobbyAsClient(net, player);
			}
			if (net.Ended is not null)
			{
				string key = net.EndedKey ?? "CONNECTION_FAILED";
				if (frontEnd.LobbyNet == net)
				{
					// The lobby stays up, dead, with one line in its chat, until its Back - the original's way.
					frontEnd.SayLobbyIsDead(key is "YOUKICKED" or "BANNED" ? key : "SERVER_LOST");
				}
				else
				{
					menu.Log(key);
					// Refused for its files: which differ, in a line; the whole list is beside the logs.
					if (net.OtherFiles is { } other)
					{
						menu.Log(other.Summary(3));
					}
				}
				LeaveNet();
				return;
			}
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		}
	}

	/// <summary>
	/// A game the developer switches say, made from them on the loading screen's thread (<see cref="CSwitchedGame"/>): the
	/// localisation first, so that the screen's lines can be written.
	/// </summary>
	private async Task StartSwitched()
	{
		CLoadingScreen screen = OpenLoadingScreen();
		CLocalisation localisation = await screen.Work("", () => CLocalisation.Load(_directories, _language));
		screen.Localisation = localisation;
		if (CSession.Argument("--join=") is { } address)
		{
			await Join(screen, address);
			return;
		}
		// --replay= with a save: the game that led to it, played back through its saves and loads.
		if (CSession.Argument("--replay=") is { } saved && saved.EndsWith(Content.Saves.CSaveFiles.Extension, System.StringComparison.OrdinalIgnoreCase))
		{
			// --country= with it: the country looked through.
			_replayLook = CSession.PlayerArgument() is { } looked ? new CCountryTag(looked) : null;
			if (!await PlaySaveRecording(screen, saved))
			{
				screen.QueueFree();
				ShowFrontEnd();
			}
			return;
		}
		_switchedStart = true;
		CSwitchedGame made = await screen.Work(CLoadingSteps.History, () => CSwitchedGame.Make(_directories, localisation), steps: 2);
		// --wiki-intel=on or off: the Wiki's fog of war, as the lobby's Wiki behaviour chooses it, over a save's or a new
		// game's on (docs/mechanics/wiki.md, section 10).
		if (CSession.Argument("--wiki-intel=") is { } intel)
		{
			if (Sim.Settings.CWikiIntelRuleNames.Named(intel) is not { } rule)
			{
				GD.PrintErr($"--wiki-intel={intel}: neither on nor off; left aside.");
			}
			else if (!made.State.Rules.Enhanced)
			{
				GD.Print("--wiki-intel: only an enhanced game keeps the record the Wiki reads; left aside.");
			}
			else
			{
				made.State.GamePlay.WikiIntel = rule;
				GD.Print($"--wiki-intel: the Wiki's fog of war is {Sim.Settings.CWikiIntelRuleNames.Name(rule)}");
			}
		}
		Gui.CGuiContext gui = null!;
		await screen.OnMain(CLoadingSteps.GuiDefinitions, () => gui = Gui.CGuiContext.Load(_directories, made.Localisation));
		if (CSession.UserArguments().FirstOrDefault(argument => argument == "--host" || argument.StartsWith("--host=")) is { } host
			&& made.State.Played.Count > 0)
		{
			await Host(screen, made.State.Played.First(),
				host.Length > "--host=".Length && int.TryParse(host["--host=".Length..], out int named) ? named
					: SettingsPort);
		}
		var prepared = new FrontEnd.CPreparedGame(made.State, made.Map, made.Localisation, gui, made.AiScripts,
			Simulation: made.Simulation);
		if (made.State.Observed && CSession.Argument("--observe=") is { } watched && CCountryTag.TryParse(watched.ToUpperInvariant(), out CCountryTag look))
		{
			_replayLook = look;
		}
		CReplayFile? file = made.ReplayFile;
		// Before it may be loaded again to be recorded, which makes any game one loaded from a save.
		bool newGame = !made.State.LoadedFromSave;
		// The game is the prepared one's from here: nothing else holds it while it may be loaded again to be recorded.
		made = null!;
		// --recordreplay: the game recorded beside its saves, as the lobby's rule has it (docs/replay.md, section 10).
		if (_net is Multiplayer.CNetHost switchedHost && CSession.UserArguments().Contains("--recordreplay") && prepared.State.Rules.Enhanced)
		{
			// Hosted by --host: recorded as the lobby's rule has a hosted game recorded.
			switchedHost.RecordWanted = true;
		}
		if (file is null && _net is null && CSession.UserArguments().Contains("--recordreplay")
			&& (prepared.State.Played.Count > 0 || prepared.State.Observed))
		{
			if (prepared.State.Rules.Enhanced)
			{
				prepared.State.GamePlay.RecordReplay = true;
				string? loadedFrom = CSession.Argument("--load=");
				file = await screen.Work("", () => BeginRecording(ref prepared, loadedFrom));
			}
			else
			{
				GD.Print("--recordreplay: only an enhanced game is recorded beside its saves; left aside.");
			}
		}
		await StartSession(screen, prepared, replayFile: file, switched: true, newGame: newGame);
	}

	/// <summary>This machine's play checksum, in hexadecimal (docs/mechanics/checksum.md, section 8). Takes some seconds.</summary>
	private string PlayChecksum()
	{
		string engine = Content.Launch.CEngineFile.VersionBeside(OS.GetExecutablePath());
		string rules = Content.Rules.CRulesReader.Read(_directories, _ => { }).Text;
		var listed = new List<string>();
		(byte[] hash, _) = Content.Checksum.CPlayChecksum.Compute(Content.Checksum.CChecksumSearchPath.ForPlay(_directories),
			engine, rules, listed);
		_playFiles = listed;
		_playHash = System.Convert.ToHexString(hash);
		// With it, after a slash, what two machines may share while their files differ - the engine, the rules and the
		// original's file checksum - which a host's rule may let a machine in by (docs/multiplayer.md, section 15).
		return Sim.Multiplayer.CPlayToken.Of(System.Convert.ToHexString(hash),
			Content.Checksum.CPlayChecksum.Base(engine, rules, FrontEnd.CFrontEndContent.WorkOutChecksum(_directories)));
	}

	/// <summary>The files the play checksum last worked out was made of, a line each (checksum.md, section 8).</summary>
	private IReadOnlyList<string>? _playFiles;

	/// <summary>That play checksum in hexadecimal: what a host's recording keeps of its files (docs/replay.md, section 17).</summary>
	private string? _playHash;

	/// <summary>
	/// The host's rule on other files, as it stands now: the game's that runs, else the lobby's choice - and an
	/// enhanced game's alone, a faithful game letting nobody in by it whatever is chosen.
	/// </summary>
	private bool AllowOtherFiles => Content.Rules.CRulesReader.IsEnhanced(_directories)
		&& (CSession.UserArguments().Contains("--otherfiles")
			|| (_session?.State.GamePlay ?? _frontEnd?.ChosenPlay)?.AllowOtherFiles == true);

	/// <summary>
	/// A machine told its files are not the host's: which, written whole beside the logs and said in a line there.
	/// </summary>
	private void WriteOtherFiles(Sim.Multiplayer.CFileListDifference other)
	{
		GD.Print("Multiplayer: this machine's files are not the host's - " + other.Summary(8) + ".");
		try
		{
			string folder = Content.Logs.CLogFiles.Folder(_directories);
			System.IO.Directory.CreateDirectory(folder);
			System.IO.File.WriteAllLines(System.IO.Path.Combine(folder, "openhoi3_checksum_diff.txt"), other.Report());
		}
		catch (System.Exception failed) when (failed is System.IO.IOException or System.UnauthorizedAccessException)
		{
			// Said in the log all the same.
		}
	}

	/// <summary>
	/// <c>--join=address[:port]</c>: the host reached, this machine let in by its play checksum with the name of
	/// <c>--name=</c> and the country of <c>--country=</c> asked for, and the game the host then sends waited for under
	/// the loading screen; it is loaded as every game the host sends after it (<see cref="LoadNetGame"/>).
	/// </summary>
	private async Task Join(CLoadingScreen screen, string address)
	{
		string checksum = await screen.Work("", PlayChecksum);
		// A name or an IPv4 address with a port after a colon, or an IPv6 address, bare or in brackets (CNetAddress).
		(address, int port) = Sim.Multiplayer.CNetAddress.Parse(address, SettingsPort);
		string name = CSession.Argument("--name=") ?? System.Environment.UserName;
		var wanted = new CCountryTag(CSession.PlayerArgument() ?? CSwitchedGame.DefaultPlayer);
		Sim.Multiplayer.CLineLink link = await screen.Work("", () => Sim.Multiplayer.CLineLink.Connect(address, port));
		var net = new Multiplayer.CNetClient(link, checksum, name, wanted, _playFiles) { FilesDiffered = WriteOtherFiles };
		bool came = false;
		net.GameToLoad += (game, played) =>
		{
			// The first comes under the screen that waited for it; a later one opens its own.
			Guarded(LoadNetGame(game, played, came ? null : screen));
			came = true;
		};
		_net = net;
		GD.Print($"Multiplayer: joining {address}:{port} as {name}, asking for {wanted.Value}; play checksum {checksum[..8]}.");
		// The host sends the game at its next frame that is free to; _Process takes the lines as they come.
		while (!came)
		{
			if (net.Ended is { } why)
			{
				LeaveNet();
				throw new System.InvalidOperationException(why);
			}
			await screen.Drawn();
		}
	}

	/// <summary>
	/// A game the host sent - or, on the host, the one it sent the others - loaded in place of whatever is played, with
	/// Lua states made now, and played on: what a machine joining and a machine whose game has parted both come down to
	/// (docs/multiplayer.md, sections 2 and 4.1). The save names the host's country as its player; the others played are
	/// taken up before the game is entered, so that every machine enters the same game.
	/// </summary>
	/// <param name="over">What is written over the loading screen where a game being played gives way; null for nothing.</param>
	/// <param name="taken">Run on the game as loaded, before it is entered: answers the recording the session is to own.</param>
	/// <param name="asSaved">Whether the save is loaded with its own player, the countries given taken up by <paramref name="taken"/>.</param>
	/// <param name="recorded">The recording about to be played back, whose headless game's stand-ins the game is loaded with.</param>
	private async Task LoadNetGame(byte[] bytes, IReadOnlyList<CCountryTag> played, CLoadingScreen? screen = null,
		string? over = Syncing, System.Func<Sim.CGameState, CReplayFile?>? taken = null, bool switched = false,
		bool asSaved = false, CReplayHeader? recorded = null)
	{
		CSession? old = _session;
		if (_replayChain is not null)
		{
			_script.GiveWay();
		}
		// A new game the host sent at its first frame, its players' opening events still owed (frontendlook.md, section 3).
		bool newGame = _net?.TakeOpening() == true;
		// The game is here whole: what said how far it had come gives way to the loading screen's own line.
		_progressSaid = -1;
		if (_notice is { } said && IsInstanceValid(said))
		{
			said.QueueFree();
		}
		_notice = null;
		(FrontEnd.CPreparedGame Read, Debug.CSessionCarry Carry)? left = old?.LeaveForLoad();
		// Joined from the multiplayer menu, the front end is what the game takes the place of.
		FrontEnd.CFrontEnd? frontEnd = _frontEnd;
		screen ??= OpenLoadingScreen(left?.Read.Localisation ?? frontEnd?.Localisation);
		// Over the loading screen, what it is for: a game already being played is loaded again only to bring the
		// machines into step - a machine joined, or one was out of step. Ours (asked for).
		if (old is not null && over is not null)
		{
			var syncing = new Label
			{
				Name = "Syncing",
				Text = SyncingText(over, _net?.OthersProgress),
				HorizontalAlignment = HorizontalAlignment.Center,
				AnchorRight = 1f,
				OffsetTop = 140f,
				OffsetBottom = 200f,
				MouseFilter = MouseFilterEnum.Ignore,
				ZIndex = 100,
			};
			syncing.AddThemeFontSizeOverride("font_size", 40);
			syncing.AddThemeColorOverride("font_outline_color", Colors.Black);
			syncing.AddThemeConstantOverride("outline_size", 10);
			screen.AddChild(syncing);
			_syncing = syncing;
			_syncingOver = over;
		}
		GD.Print(taken is null
			? $"Multiplayer: loading the game sent, {bytes.Length / 1024} KiB, played by {string.Join(", ", played)}."
			: $"Replay: loading the game to play back, {bytes.Length / 1024} KiB, played by {(played.Count == 0 ? "nobody" : string.Join(", ", played))}.");
		CReplayFile? takenFile = null;
		// A host whose game is to be recorded begins a recording with each game it loads (docs/replay.md, section 14).
		if (taken is null && _net is Multiplayer.CNetHost recordingHost && recordingHost.RecordWanted)
		{
			taken = state => BeginNetRecording(recordingHost, state, bytes, played);
			// Each of them, where the switches started the game: a machine may join before the first has run them.
			_runSwitchesAgain = _switchedStart;
		}
		// The frame that said so ends first: it may be the old session's own.
		await screen.Drawn();
		if (frontEnd is not null)
		{
			_startSettings = frontEnd.Settings;
			_frontEnd = null;
			RemoveChild(frontEnd);
			frontEnd.QueueFree();
			frontEnd = null;
		}
		// The player's notes are this machine's, and stay as they were: a game sent carries none (docs/mechanics/wiki.md, section 8).
		// So too in a playback, by intent: crossing into its next recording or seeking keeps the notes it has - the first save's
		// and what the viewer wrote since - not those of the save loaded on the way. A replay is watched in one session, and
		// its notes are the viewer's, not each recording's (docs/replay.md, section 18).
		Sim.Notes.CPlayerNotes? notes = left?.Read.State.Notes;
		if (old is not null)
		{
			RemoveChild(old);
			old.QueueFree();
			_session = null;
			// The game given way to is held by nothing here while the next is loaded - of a big game, two at once are most
			// of the load's peak (docs/performance.md): what is kept of it is what was read to make it, and the music,
			// which plays on, picks no song until it is given the game loaded.
			old = null;
			left = (left!.Value.Read with { State = null!, AiScripts = null! }, left.Value.Carry);
			_music.LoadingInPlace();
		}
		CLocalisation localisation = left?.Read.Localisation ?? screen.Localisation
			?? await screen.Work("", () => CLocalisation.Load(_directories, _language));
		screen.Localisation = localisation;
		(Sim.CGameState State, Content.Map.CMap Map, OpenHOI3.Lua.CAiScripts Scripts) made = await screen.Work(CLoadingSteps.History, () =>
		{
			string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"openhoi3_net_{System.Environment.ProcessId}.hoi3");
			System.IO.File.WriteAllBytes(path, bytes);
			Content.Definitions.CCountries countries = Content.Definitions.CCountries.Load(_directories, localisation);
			Content.Map.CMap map = left?.Read.Map ?? Content.Map.CMap.Load(_directories);
			var scripts = new OpenHOI3.Lua.CAiScripts(_directories);
			(Sim.CGameState state, _) = Content.Saves.CSaveLoader.Load(_directories, map, localisation, countries, path,
				played.Count > 0 && !asSaved ? played[0] : null, scripts, standIns: recorded?.StandIns, standInAnswers: recorded?.StandInAnswers);
			foreach (CCountryTag other in asSaved ? Enumerable.Empty<CCountryTag>() : played.Skip(1))
			{
				if (!state.Played.Contains(other) && state.Country(other) is { } country)
				{
					Sim.Commands.CSetPlayedCommand.Take(state, country);
				}
			}
			System.IO.File.Delete(path);
			// The notes of the game played, kept (above).
			if (notes is not null)
			{
				state.Notes = notes;
			}
			takenFile = taken?.Invoke(state);
			return (state, map, scripts);
		}, steps: 2);
		Gui.CGuiContext? gui = left?.Read.Gui;
		if (gui is null)
		{
			await screen.OnMain(CLoadingSteps.GuiDefinitions, () => gui = Gui.CGuiContext.Load(_directories, localisation));
		}
		await StartSession(screen, new FrontEnd.CPreparedGame(made.State, made.Map, localisation, gui!, made.Scripts,
			left?.Read.Cache, left?.Read.Tiles), left?.Carry, takenFile, switched, newGame: newGame);
		_music.LoadedInPlace(made.State);
	}

	/// <summary>
	/// A game played: the session made under the loading screen - the map and the interface, then every map mode's surface -
	/// and the screen taken away.
	/// </summary>
	/// <param name="switched">Whether the developer switches made the game, rather than the front end: the switches' clicks
	/// are then the game's to play, where the front end played them itself.</param>
	/// <param name="arriving">The countries of players waiting to join a game its host has just begun.</param>
	private async Task StartSession(CLoadingScreen screen, FrontEnd.CPreparedGame game, Debug.CSessionCarry? carried = null,
		CReplayFile? replayFile = null, bool switched = false, IReadOnlyList<CCountryTag>? arriving = null, bool newGame = false)
	{
		if (game.State.Replay is null && _net is not Multiplayer.CNetHost { RecordWanted: true })
		{
			// Not recorded: it goes another way from here than the recording its save came of, and its own saves name none. A
			// host's to be recorded is so from the game sent at its first frame, and names the place as its parent then.
			game.State.ReplayLink = null;
		}
		// The songs, read against the game's own names; a session made again around the same game keeps the music as it is.
		IReadOnlyList<CSong>? songs = null;
		if (carried is null)
		{
			songs = await screen.Work(CLoadingSteps.Sounds, () => CSongReader.Load(_directories, game.State, CDiagnostics.Problem));
		}
		_session?.QueueFree();
		// Nothing is heard while a game's screen is being built, as the original switches its sound off then; the files the
		// game's screens are built from are given the sounds.
		_sounds.Enabled = false;
		game.Gui.Sounds = _sounds;
		_sounds.InPlace = name => game.Gui.UiLanguage?.Look.Heard(name) ?? name;
		game.Gui.Cursors = _cursors;
		// A game the switches started and hosted, loaded again at once to be recorded: the switches are that game's.
		bool switchesAgain = _runSwitchesAgain;
		_runSwitchesAgain = false;
		var session = new CSession
		{
			Name = "Session", Music = _music, PlaysClicks = switched, Surfaces = _surfaces, Net = _net,
			SwitchesAgain = switched && _replayChain is not null && (_replayAt > 0 || _script.Begun) || switchesAgain,
			Script = _replayChain is null ? null : _script,
			LookThrough = _replayLook, Arriving = arriving ?? System.Array.Empty<CCountryTag>(),
			OpeningEvent = _look.GameStart?.OpeningEvent ?? 0,
			NewGame = newGame,
		};
		session.Setup(_directories, game, carried, replayFile);
		session.LookChosen += tag => _replayLook = tag;
		session.Resigned += () =>
		{
			// Left without the end-of-game screen, which plays its own track: the music stopped, as on every road out.
			_startSettings = session.Settings;
			// A playback left is over: the next game is nobody's recording.
			_replayChain = null;
			_replayPlaces = null;
			_replayTimeline = null;
			_seekTarget = null;
			_seekSpeed = null;
			_replayLook = null;
			_music.LeaveGame();
			// A game between machines is left with it: a host's leaving ends it for every machine.
			LeaveNet();
			CallDeferred(MethodName.ShowFrontEnd);
		};
		session.Replaced += (made, kept) =>
		{
			RemoveChild(session);
			session.QueueFree();
			_session = null;
			Guarded(StartSession(OpenLoadingScreen(made.Localisation), made, kept));
		};
		_session = session;
		if (_replayChain is not null)
		{
			session.NextRecording = CrossToNextRecording;
			// The replay bar's previous and next save (docs/replay.md, section 18).
			session.SeekSave = direction => SeekSave(session, direction);
			session.SeekTo = place => SeekTo(session, place);
			session.SeekState = () => SeekState(session);
			session.SeekStopped = () => SeekReached(session);
		}
		// "Loading Graphics..." steps the pictures as the original's does on entering a game - which after the first main menu
		// has the first picture alone to show.
		await screen.OnMain(CLoadingSteps.Graphics, () =>
		{
			AddChild(session);
			MoveChild(session, 0);
			// A playback's seek goes on in the session made across a load or from a start (docs/replay.md, section 18) -
			// as it takes the clock up from the one before, and before the frames drawn under the loading screen, which
			// would run an hour of a clock carried running.
			if (_replayChain is not null)
			{
				ContinueSeek(session);
			}
		}, steps: 1);
		await session.PrepareMapModes(screen);
		// What the load used and let go of given back, behind the loading screen and before the session's hours begin: the
		// collection stops every managed thread for a second or two after a long game's load (docs/performance.md, section 12).
		// Not while a playback's seek crosses from save to save, which loads one after another and would wait for each.
		if (_seekTarget is null)
		{
			GD.Print(await screen.Work("", Content.Memory.CMemoryReturn.GiveBack));
		}
		// Ours, under an enhanced mod's map look: the loading screen goes to black, and the game comes up from it
		// (CSession.Begin).
		if (session.OpensFromBlack)
		{
			await screen.FadeToBlack(OpeningFadeOut);
		}
		screen.QueueFree();
		// The game's first frame: the title theme stopped and a song picked, in whichever country is played then.
		if (songs is not null)
		{
			_music.EnterGame(game.State, PlayedCountry, songs);
		}
		_sounds.Enabled = true;
		if (_replayChain is not null)
		{
			_script.TakeOver(session);
		}
		session.Begin();
	}

	/// <summary>
	/// The country played in the session there is, which the music picks its songs for: a method of its own, as a lambda
	/// here shared the closure that holds the game made, and the music kept that game alive after it was left - through
	/// the next load, two games at once (docs/performance.md).
	/// </summary>
	private Sim.Countries.CCountry? PlayedCountry() => _session?.Player;

	/// <summary>
	/// Runs a loading sequence, which nothing awaits: a failure in it is shown and logged rather than lost, since the
	/// loading screen would otherwise stand for ever.
	/// </summary>
	private async void Guarded(Task sequence)
	{
		try
		{
			await sequence;
		}
		catch (System.Exception failed)
		{
			GD.PushError(failed.ToString());
			_script.Fail();
			foreach (Node child in GetChildren())
			{
				if (child is CLoadingScreen screen)
				{
					screen.QueueFree();
				}
			}
			ShowMessage("OpenHOI3 could not load:\n\n" + failed.Message);
		}
	}

	private void ShowMessage(string text)
	{
		var label = new Label
		{
			Text = text,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			MouseFilter = MouseFilterEnum.Ignore,
		};
		label.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(label);
	}
}
