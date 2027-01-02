using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Settings;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;

namespace OpenHOI3.Screens;

/// <summary>
/// The game options window: <c>settings.gui</c>'s <c>menu_settings_ingame</c>, which the in-game menu's Game Options
/// opens - four tabs that are plain buttons, Video first; the volumes and the gamma live as they move and everything else
/// held until Apply, which stores it all, writes the player's <c>settings.txt</c> and closes the window twice where no
/// restart is asked - the whole menu with it; Back puts the volumes back and closes it once. The rules are
/// <see cref="CGameOptions"/>'s; see <c>docs/mechanics/gameoptions.md</c>.
/// </summary>
public sealed partial class CGameOptionsWindow : Control
{
	public const string WindowName = "menu_settings_ingame";

	/// <summary>The front end's copy of it, which the main menu's Settings opens (frontend.md, section 2).</summary>
	public const string FrontEndWindowName = "menu_settings";

	private const string InfoDialogName = "DefaultInfoDialog";

	/// <summary>Which of the two windows this is.</summary>
	private string _windowName = WindowName;

	/// <summary>
	/// Where Apply writes settings that were read from no file: the player's folder of what is played
	/// (<see cref="CUserSettingsReader.DefaultPath"/>).
	/// </summary>
	public string SettingsPath { get; set; } = "";

	/// <summary>
	/// Where an enhanced game's own settings are kept (<see cref="CEnhancedSettingsFile"/>), which makes the Game tab
	/// show their rows below the autosave frequency; null in a faithful game, whose window is the original's
	/// (gameoptions.md, section 5). Set before the node enters the tree.
	/// </summary>
	public string? EnhancedPath { get; set; }

	/// <summary>
	/// This engine's own settings file in the player's folder (<see cref="CEnhancedSettingsFile"/>), in any game: where
	/// the window's mode is kept. Empty, and the mode chosen is put in force and not kept.
	/// </summary>
	public string OwnSettingsPath { get; set; } = "";

	/// <summary>The window's mode stored by Apply in a game whose own rows did not carry it, for whoever keeps a copy of the file.</summary>
	public event Action<EWindowMode>? WindowModeStored;

	/// <summary>The mode the file holds, as read at the last opening; null where the player has chosen none.</summary>
	private EWindowMode? _storedMode;

	/// <summary>The mode the window is in.</summary>
	public static EWindowMode CurrentWindowMode() => DisplayServer.WindowGetMode() switch
	{
		DisplayServer.WindowMode.ExclusiveFullscreen => EWindowMode.Fullscreen,
		DisplayServer.WindowMode.Fullscreen => EWindowMode.Borderless,
		_ => EWindowMode.Windowed,
	};

	/// <summary>
	/// The size and rate the run started at - the settings' as the start read them. A size chosen on the Video tab waits
	/// for the next start, as the original's does, so this is what the restart question compares with and what a window
	/// is made at (gameoptions.md, section 3, <i>The resolution</i>).
	/// </summary>
	public static (int Width, int Height, int Rate) Running { get; set; } = (1920, 1080, 60);

	/// <summary>
	/// The window put in a mode, at once: the screen alone for full screen, the engine's frameless window over the
	/// whole screen for borderless, and for windowed a framed window of the size the run started at (<see cref="Running"/>),
	/// centred on its screen - made as large as the screen allows where it would not fit on it. The map is then drawn at
	/// that size (<see cref="ApplyMapScale"/>). Nothing where it is in that mode already, or there is no screen.
	/// </summary>
	public static void ApplyWindowMode(EWindowMode mode)
	{
		if (DisplayServer.GetName() == "headless" || mode == CurrentWindowMode())
		{
			return;
		}
		switch (mode)
		{
			case EWindowMode.Fullscreen:
				DisplayServer.WindowSetMode(DisplayServer.WindowMode.ExclusiveFullscreen);
				break;
			case EWindowMode.Borderless:
				DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
				break;
			default:
				DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
				SizeWindow();
				break;
		}
	}

	/// <summary>
	/// The window as a run starts it: put in its mode, and a framed window made the size the run started at even where
	/// it is framed already - which <see cref="ApplyWindowMode"/> leaves alone, a window the player has sized being theirs.
	/// </summary>
	public static void StartWindow(EWindowMode mode)
	{
		if (DisplayServer.GetName() == "headless")
		{
			return;
		}
		if (mode != EWindowMode.Windowed)
		{
			ApplyWindowMode(mode);
			return;
		}
		if (DisplayServer.WindowGetMode() != DisplayServer.WindowMode.Windowed)
		{
			DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
		}
		SizeWindow();
	}

	/// <summary>
	/// A framed window made the size the run started at, centred in the room its screen leaves, or made as large as the
	/// screen allows where that size with its frame would not fit.
	/// </summary>
	private static void SizeWindow()
	{
		Rect2I room = DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen());
		DisplayServer.WindowSetSize(new Vector2I(Running.Width, Running.Height));
		Vector2I framed = DisplayServer.WindowGetSizeWithDecorations();
		if (framed.X > room.Size.X || framed.Y > room.Size.Y)
		{
			DisplayServer.WindowSetMode(DisplayServer.WindowMode.Maximized);
			return;
		}
		// The frame's own top and left, which the window's place is measured without.
		Vector2I frame = DisplayServer.WindowGetPosition() - DisplayServer.WindowGetPositionWithDecorations();
		DisplayServer.WindowSetPosition(room.Position + (room.Size - framed) / 2 + frame);
	}

	/// <summary>
	/// The map drawn at the size the run started at (<see cref="CScreenResolution.MapScale"/>): in either full screen the
	/// screen keeps its mode, which the engine cannot change, and the map's 3D is drawn that much smaller or larger and
	/// stretched to it; in a window, which is that size, as it is. The interface is drawn at the screen's own pixels
	/// whatever the size, on its canvas 1080 high (docs/compatibility.md, entry 2).
	/// </summary>
	public static void ApplyMapScale(Window root)
	{
		if (DisplayServer.GetName() == "headless")
		{
			return;
		}
		float scale = CScreenResolution.MapScale(CurrentWindowMode(), Running.Height, root.Size.Y);
		if (!Mathf.IsEqualApprox(root.Scaling3DScale, scale))
		{
			root.Scaling3DMode = Viewport.Scaling3DModeEnum.Bilinear;
			root.Scaling3DScale = scale;
		}
	}

	/// <summary>
	/// The window put on the display of a settings' adapter, at once (<see cref="CAdapterScreen"/>): the first the primary
	/// display, the rest the others in order, and one the displays do not reach the first. Nothing where it is on that
	/// display already, or there is no screen. Answers whether the displays reach the adapter.
	/// </summary>
	public static bool ApplyAdapter(int adapter)
	{
		if (DisplayServer.GetName() == "headless")
		{
			return true;
		}
		int screen = CAdapterScreen.Screen(adapter, DisplayServer.GetScreenCount(), DisplayServer.GetPrimaryScreen(),
			out bool invalid);
		if (screen != DisplayServer.WindowGetCurrentScreen())
		{
			DisplayServer.WindowSetCurrentScreen(screen);
		}
		return !invalid;
	}

	/// <summary>
	/// The settings a player with no file has on this machine (<see cref="CUserSettings.ForDesktop"/>): the original's
	/// defaults, the size the primary display's, as its constructor takes it (settings.md, section 1). Every reader of the
	/// player's file is given them. Taken by <see cref="TakeDesktop"/> as the run begins, on the main thread, for the
	/// readers that run off it; with no screen, the least size.
	/// </summary>
	public static CUserSettings Defaults { get; private set; } = CUserSettings.Default;

	/// <summary>Measures the primary display for <see cref="Defaults"/>; nothing with no screen.</summary>
	public static void TakeDesktop()
	{
		if (DisplayServer.GetName() == "headless")
		{
			return;
		}
		Vector2I desktop = DisplayServer.ScreenGetSize(DisplayServer.GetPrimaryScreen());
		Defaults = CUserSettings.ForDesktop(desktop.X, desktop.Y);
	}

	/// <summary>The player's settings in the file at <paramref name="path"/>, or <see cref="Defaults"/> where it has none.</summary>
	public static CUserSettings ReadSettings(string path)
	{
		return CUserSettingsReader.Read(path, defaults: Defaults);
	}

	/// <summary>How many adapters there are: one for each display, as the original's Direct3D 9 counts them.</summary>
	private static int Adapters() => Math.Max(1, DisplayServer.GetScreenCount());

	/// <summary>The display row's value, where a mod declares the row (<see cref="CAdapterRow"/>).</summary>
	private CGuiTextBox? _adapterValue;

	/// <summary>The adapter chosen by the display row's arrows, and the one it showed at the last opening.</summary>
	private int _adapter;

	private int _adapterOpened;

	/// <summary>The interface's scale stored by Apply in a game whose own rows did not carry it, as <see cref="WindowModeStored"/>.</summary>
	public event Action<float>? UiScaleStored;

	/// <summary>The scale the file holds, as read at the last opening; null where the player has chosen none.</summary>
	private float? _storedScale;

	/// <summary>
	/// The scale in force when the window opened, or as Apply last left it: what leaving the window puts back, the
	/// slider putting its own in force as it is let go. Null before the first opening.
	/// </summary>
	private float? _scaleBefore;

	private CGuiScrollbar? _uiScaleSlider;
	private CGuiTextBox? _uiScaleValue;

	/// <summary>The scale the interface is drawn at (<see cref="CUiScale"/>).</summary>
	public static float CurrentUiScale(Window root) => root.ContentScaleFactor;

	/// <summary>
	/// The interface drawn at a scale, at once: the canvas everything of the interface files is laid out on made that
	/// much smaller or larger against the window, so that what is anchored to an edge stays there and there is more
	/// room, or less, between. The map keeps the ground it shows (<c>CMapView</c>).
	/// </summary>
	public static void ApplyUiScale(Window root, float scale)
	{
		float held = CUiScale.Held(scale);
		if (!Mathf.IsEqualApprox(root.ContentScaleFactor, held))
		{
			root.ContentScaleFactor = held;
		}
	}

	/// <summary>The enhanced settings stored by Apply, for what of them takes effect at once.</summary>
	public event Action<CEnhancedSettings>? EnhancedApplied;

	private readonly CEnhancedOptions _enhanced = new();
	private bool _enhancedRows;

	private CGuiContext _context = null!;
	private Func<CUserSettings> _settings = null!;
	private Action<CUserSettings> _setSettings = null!;
	private (int Width, int Height, int Rate) _running;
	private CGameOptions _options = null!;
	private CGuiWindow? _window;
	private readonly Dictionary<string, CGuiWindow> _tabs = new();
	private CGuiWindow? _current;

	/// <summary>Each tab's button and the window it shows, for the mark on the one shown.</summary>
	private readonly List<(CGuiButton? Button, CGuiWindow? Shows)> _tabButtons = new();

	private void MarkTab()
	{
		foreach ((CGuiButton? button, CGuiWindow? shows) in _tabButtons)
		{
			if (button is not null)
			{
				button.Chosen = shows is not null && ReferenceEquals(shows, _current);
			}
		}
	}
	private CGuiWindow? _game;
	private CGuiWindow? _video;
	private CGuiWindow? _audio;
	private CGuiWindow? _controls;

	/// <summary>The fifth tab, ours, where a mod declares it (<see cref="CAccessibilityTab"/>).</summary>
	private CGuiWindow? _accessibility;

	/// <summary>The volumes of single sounds on the Audio tab, where a mod declares them (<see cref="CSoundVolumesRow"/>).</summary>
	private CSoundVolumesView? _soundVolumes;

	private (float Master, float Effect, float Music) _savedVolumes;
	private CConfirmDialog? _dialog;

	/// <summary>Back, and the end of Apply: the in-game menu's close, which goes back to its six buttons or shuts it.</summary>
	public event Action? CloseRequested;

	/// <summary>Settings stored by Apply, for what of them takes effect at once.</summary>
	public event Action<CUserSettings>? Applied;

	/// <summary>The gamma slider moved: the screen's brightness at once, before Apply (<see cref="CGameOptions.Brightness"/>).</summary>
	public event Action<float>? GammaPreviewed;

	public bool IsShown => _window is { IsUp: true };

	/// <summary>
	/// The resolutions offered, ours: the size and rate the settings name, the screen's rate beside it where the screen is
	/// that size, and the screen's own size where it is another. The original asks the card for every mode.
	/// </summary>
	public static List<CDisplayMode> DisplayModes(CUserSettings settings)
	{
		Vector2I screen = DisplayServer.ScreenGetSize();
		int screenRate = Mathf.RoundToInt(DisplayServer.ScreenGetRefreshRate());
		var rates = new List<int> { settings.RefreshRate };
		bool sameSize = screen.X == settings.Width && screen.Y == settings.Height;
		if (sameSize && screenRate > 0 && screenRate != settings.RefreshRate)
		{
			rates.Add(screenRate);
		}
		var modes = new List<CDisplayMode> { new(settings.Width, settings.Height, rates) };
		if (!sameSize && screen.X >= 1024 && screen.Y >= 720)
		{
			modes.Add(new CDisplayMode(screen.X, screen.Y, new[] { screenRate > 0 ? screenRate : 60 }));
		}
		return modes;
	}

	/// <summary>
	/// Has to be called before the node enters the tree. The mode the game runs at, which a changed choice asks a restart
	/// for, is the one the run started at (<see cref="Running"/>).
	/// </summary>
	public void Setup(CGuiContext context, Func<CUserSettings> settings, Action<CUserSettings> setSettings,
		IReadOnlyList<CDisplayMode> modes, string windowName = WindowName)
	{
		_windowName = windowName;
		_context = context;
		_settings = settings;
		_setSettings = setSettings;
		_running = Running;
		_options = new CGameOptions(modes, settings());
	}

	public override void _Ready()
	{
		Name = "GameOptions";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_window = CGuiWindow.Create(_context, _windowName);
		if (_window is null)
		{
			return;
		}
		AddChild(_window);
		_game = _window.FindWindow("menu_settings_GAME");
		_video = _window.FindWindow("menu_settings_VIDEO");
		_audio = _window.FindWindow("menu_settings_AUDIO");
		_controls = _window.FindWindow("menu_settings_CONTROLS");
		CGuiButton? accessibilityTab = AddAccessibilityTab(_window);
		// The sways of the interface and the camera stand on the Accessibility tab, where a mod has them there; on the Controls
		// tab, or on the Video tab where a mod's declaration of that one has a place for their window (gameoptions.md, section 3).
		if (_accessibility?.GuiType is Content.Gui.CGuiWindowType tab && CMotionRow.StandsIn(tab))
		{
			BindMotionRows(_accessibility);
		}
		else if ((_video?.PutsIn(CMotionRow.WindowName) == true ? _video : _controls) is { } motion)
		{
			AddMotionRows(motion);
		}
		Bind(_window.FindButton("BackButton"), Close);
		Bind(_window.FindButton("ApplyButton"), Apply);
		// The tabs are plain buttons: each shows its window in the current one's place, and nothing marks it chosen.
		// Ours: the button of the tab shown is marked chosen, which only a mod's look shows (frontendlook.md, section 6).
		string[] tabs = { "settings_tab_1", "settings_tab_2", "settings_tab_3", "settings_tab_4" };
		CGuiWindow?[] windows = { _game, _video, _audio, _controls };
		for (int i = 0; i < tabs.Length; i++)
		{
			CGuiWindow? shows = windows[i];
			CGuiButton? button = _window.FindButton(tabs[i]);
			_tabButtons.Add((button, shows));
			Bind(button, () => ShowTab(shows));
		}
		if (accessibilityTab is not null)
		{
			_tabButtons.Add((accessibilityTab, _accessibility));
			Bind(accessibilityTab, () => ShowTab(_accessibility));
		}
		_current = _video;

		if (_game is not null)
		{
			Bind(_game.FindButton("decrease_autosave_button"), () => StepAutosave(-1));
			Bind(_game.FindButton("increase_autosave_button"), () => StepAutosave(1));
			AddGameRows(_game);
		}
		if (_video is not null)
		{
			Bind(_video.FindButton("decrease_resolution_button"), () => Step(() => _options.StepMode(-1)));
			Bind(_video.FindButton("increase_resolution_button"), () => Step(() => _options.StepMode(1)));
			Bind(_video.FindButton("decrease_refreshrate_button"), () => Step(() => _options.StepRate(-1)));
			Bind(_video.FindButton("increase_refreshrate_button"), () => Step(() => _options.StepRate(1)));
			// The original's multisampling row is the window's mode here, under a heading of ours (gameoptions.md, section 3).
			Bind(_video.FindButton("decrease_multisample_button"), () => Step(() => _options.StepWindowMode(-1)));
			Bind(_video.FindButton("increase_multisample_button"), () => Step(() => _options.StepWindowMode(1)));
			if (_video.FindTextBox("multisample_label") is { } modeLabel)
			{
				modeLabel.Text = CGameOptions.WindowModeLabel(_context.Localisation.Localise);
			}
			AddVideoRows(_video);
			Bind(_video.FindButton("trees_checkbox"), () => _options.Trees = !_options.Trees);
			Bind(_video.FindButton("water_checkbox"), () => _options.AdvancedWater = !_options.AdvancedWater);
			Bind(_video.FindButton("hierarchy_checkbox"), () => _options.Hierarchy = !_options.Hierarchy);
			Bind(_video.FindButton("unit_name_checkbox"), () => _options.UnitNames = !_options.UnitNames);
			if (_video.FindScrollbar("gamma_slider") is { } gamma)
			{
				gamma.Moved += value => GammaPreviewed?.Invoke(CGameOptions.Brightness(Float(value)));
			}
			if (_video.FindScrollbar("counter_slider") is { } distance)
			{
				distance.Moved += value => _options.CounterDistanceMoved(Float(value));
			}
			if (_video.FindScrollbar("counter_scale_slider") is { } scale)
			{
				scale.Moved += value => _options.CounterScaleMoved(Float(value));
			}
		}
		if (_audio is not null)
		{
			// The volumes reach the settings as they move, before Apply; Back puts them back.
			foreach (string name in new[] { "mastervolume_slider", "effectvolume_slider", "musicvolume_slider" })
			{
				if (_audio.FindScrollbar(name) is { } volume)
				{
					volume.Moved += _ => _setSettings(WithVolumes(_settings(), Volumes()));
				}
			}
			_soundVolumes = EnhancedPath is null ? null : CSoundVolumesView.Make(_context, _audio);
		}
		_window.Visible = false;
	}

	/// <summary>
	/// The fifth tab and its key (<see cref="CAccessibilityTab"/>), where a mod's interface files declare both; the box for the
	/// interface's motion, in force as it is pressed, so that the player sees what it does; leaving without Apply puts it back.
	/// Answers the key.
	/// </summary>
	private CGuiButton? AddAccessibilityTab(CGuiWindow options)
	{
		if (_context.Types.FindWindow(CAccessibilityTab.WindowName) is null || _context.Types.FindWindow(CAccessibilityTab.TabWindowName) is null
			|| CGuiWindow.Create(_context, CAccessibilityTab.TabWindowName) is not { } key || CGuiWindow.Create(_context, CAccessibilityTab.WindowName) is not { } tab)
		{
			return null;
		}
		options.AddChild(key);
		options.AddChild(tab);
		_accessibility = tab;
		(_speedSlider, _speedValue) = SliderRow(tab, CAccessibilityTab.SpeedSlider, CAccessibilityTab.SpeedLabel, CAccessibilityTab.SpeedValue,
			CEnhancedSettings.MostInterfaceSpeed, speed => _speed = CEnhancedSettings.HeldInterfaceSpeed(speed));
		if (_speedSlider is { } bar)
		{
			// In force as it is let go: off, every window is taken anew, the one its slider is held in too.
			bar.Released += _ => TakeSpeed(_speed);
		}
		return key.FindButton(CAccessibilityTab.TabButton);
	}

	/// <summary>The slider for how fast the interface moves, and its figure, where a mod declares them.</summary>
	private CGuiScrollbar? _speedSlider;

	private CGuiTextBox? _speedValue;

	/// <summary>The speed as its slider stands, nought for off, and as the file held it at the last opening.</summary>
	private float _speed = CInterfaceMotion.Speed;

	private float _storedSpeed = CInterfaceMotion.Speed;

	/// <summary>How fast the interface moves, or that it does not, in force now: everything drawn taken under the look so. No other row is locked by it: what the player sets there is kept for when things move again.</summary>
	private void TakeSpeed(float speed)
	{
		CInterfaceMotion.SetSpeed(speed);
		_context.UiLanguage?.TakeMotion();
		_accessibility?.Publish(CAccessibilityTab.AnimationsFact, speed > 0f ? "yes" : "no");
	}

	/// <summary>An element of a row of ours: on the Accessibility tab where the mod has it there, else in the row's own window.</summary>
	private CGuiObject? Row(CGuiWindow? own, string name) => _accessibility?.TryFindElement(name) ?? own?.TryFindElement(name);

	/// <summary>
	/// The rows of ours on the Video tab: the window <c>openhoi_video_options</c>, which a mod's interface files declare,
	/// made as a part of the Video tab in any game (gameoptions.md, section 3). In it the interface's scale, where the
	/// original has its counters box (<see cref="CUiScaleRow"/>): its slider found by its name and given the scale's own
	/// range, and the box and its label put away. With no slider declared the box stays - ticked, the map always showing
	/// counters, greyed, and saying why. And the cursors' box (<see cref="CCursorsRow"/>), ticked for the original's own.
	/// </summary>
	private void AddVideoRows(CGuiWindow video)
	{
		AddLookRows(video);
		CGuiButton? box = video.TryFindButton(CUiScaleRow.CountersBox);
		CGuiWindow? row = _context.Types.FindWindow(CUiScaleRow.WindowName) is null ? null
			: CGuiWindow.Create(_context, CUiScaleRow.WindowName);
		_cursorsBox = Row(row, CCursorsRow.BoxName) as CGuiButton;
		_uiScaleSlider = _accessibility?.TryFindScrollbar(CUiScaleRow.SliderName) ?? row?.TryFindScrollbar(CUiScaleRow.SliderName);
		_uiScaleValue = Row(row, CUiScaleRow.ValueName) as CGuiTextBox;
		if (row is not null)
		{
			video.AddChild(row);
			// The display: its arrows step round the displays, wrapping.
			_adapterValue = row.TryFindElement(CAdapterRow.ValueName) as CGuiTextBox;
			if (_adapterValue is not null)
			{
				Bind(row.TryFindButton(CAdapterRow.DecreaseName), () => Step(() => _adapter = CAdapterRow.Step(_adapter, -1, Adapters())));
				Bind(row.TryFindButton(CAdapterRow.IncreaseName), () => Step(() => _adapter = CAdapterRow.Step(_adapter, 1, Adapters())));
			}
		}
		if (_uiScaleSlider is null)
		{
			// No scale declared: its heading and figure, where a file gives them, go, and the box stays.
			foreach (string name in new[] { CUiScaleRow.LabelName, CUiScaleRow.ValueName })
			{
				if (Row(row, name) is { } element)
				{
					element.Visible = false;
				}
			}
			_uiScaleValue = null;
			if (box is not null)
			{
				// Ticked whatever the file says, and the tick kept under the grey: the map always shows counters.
				box.KeepsTickWhileOff = true;
				box.Checked = true;
				box.Disabled = true;
				box.Tooltip = () => new CTooltip { Text = CUiScaleRow.CountersNotSupported };
			}
			return;
		}
		if (box is not null)
		{
			box.Visible = false;
		}
		if (video.TryFindElement(CUiScaleRow.CountersLabel) is { } boxLabel)
		{
			boxLabel.Visible = false;
		}
		_uiScaleSlider.SetRange(CUiScale.Fixed(CUiScale.Least), CUiScale.Fixed(CUiScale.Most));
		_uiScaleSlider.Moved += value =>
		{
			_options.UiScaleMoved(Float(value));
			ShowValues();
		};
		// In force as the slider or an end button is let go, and not while it is held: the window moves with the scale,
		// and would move under the pointer that holds its slider. Leaving without Apply puts the old one back.
		_uiScaleSlider.Released += _ => ApplyUiScale(GetTree().Root, _options.UiScale);
	}

	/// <summary>
	/// The rows of a declared interface's theme and density on the Video tab, where a mod declares their window and there is
	/// something to choose (<see cref="CInterfaceLookRow"/>). In force as an arrow is pressed, the whole interface restyled
	/// where it stands; leaving without Apply puts the old look back.
	/// </summary>
	private void AddLookRows(CGuiWindow video)
	{
		if (_context.UiLanguage is not { } language || _context.Types.FindWindow(CInterfaceLookRow.WindowName) is null)
		{
			return;
		}
		CGuiWindow own = CGuiWindow.Create(_context, CInterfaceLookRow.WindowName);
		video.AddChild(own);
		_themes = CInterfaceLookRow.Themes(language.Set);
		_densities = CInterfaceLookRow.Densities(language.Set);
		_themeValue = Choice(_themes, CInterfaceLookRow.ThemeLabel, CInterfaceLookRow.ThemeValue, CInterfaceLookRow.ThemePrevious,
			CInterfaceLookRow.ThemeNext, by => _theme = CInterfaceLookRow.Step(_themes, _theme, by));
		_densityValue = Choice(_densities, CInterfaceLookRow.DensityLabel, CInterfaceLookRow.DensityValue, CInterfaceLookRow.DensityPrevious,
			CInterfaceLookRow.DensityNext, by => _density = CInterfaceLookRow.Step(_densities, _density, by));

		CGuiTextBox? Choice(IReadOnlyList<string> names, string label, string value, string previous, string next, Action<int> step)
		{
			if (names.Count < 2)
			{
				foreach (string name in new[] { label, value, previous, next })
				{
					if (Row(own, name) is { } element)
					{
						element.Visible = false;
					}
				}
				return null;
			}
			Bind(Row(own, previous) as CGuiButton, () => Step(() => { step(-1); language.Choose(_theme, _density); }));
			Bind(Row(own, next) as CGuiButton, () => Step(() => { step(1); language.Choose(_theme, _density); }));
			return Row(own, value) as CGuiTextBox;
		}
	}

	private IReadOnlyList<string> _themes = Array.Empty<string>();
	private IReadOnlyList<string> _densities = Array.Empty<string>();
	private CGuiTextBox? _themeValue;
	private CGuiTextBox? _densityValue;

	/// <summary>The theme and the density as the rows stand, and as they were at the last opening.</summary>
	private string _theme = "", _density = "", _storedTheme = "", _storedDensity = "";

	/// <summary>
	/// The rows of ours on the Controls tab, or on the Video tab of a mod that places them there: the window <c>openhoi_controls_options</c>, which a mod's interface files declare
	/// (<see cref="CMotionRow"/>) - how much the interface sways with the camera, a slider, and whether the camera leans, a box.
	/// The sway is in force as the slider moves, so the player sees it; leaving without Apply puts it back.
	/// </summary>
	private void AddMotionRows(CGuiWindow tab)
	{
		if (_context.Types.FindWindow(CMotionRow.WindowName) is null)
		{
			return;
		}
		CGuiWindow row = CGuiWindow.Create(_context, CMotionRow.WindowName);
		tab.AddChild(row);
		BindMotionRows(row);
	}

	private void BindMotionRows(CGuiWindow row)
	{
		_unitsBox = row.TryFindButton(CMotionRow.UnitsBox);
		_battlesBox = row.TryFindButton(CMotionRow.BattlesBox);
		_alliesBox = row.TryFindButton(CMotionRow.AlliesBox);
		_rightDragBox = row.TryFindButton(CMotionRow.RightDragBox);
		(_swaySlider, _swayValue) = SliderRow(row, CMotionRow.SwaySlider, CMotionRow.SwayLabel, CMotionRow.SwayValue, 1f, sway =>
		{
			_sway = sway;
			CInterfaceMotion.Set(_sway, CInterfaceMotion.Units, CInterfaceMotion.Battles, CInterfaceMotion.Allies);
		});
		(_cameraSwaySlider, _cameraSwayValue) = SliderRow(row, CMotionRow.CameraSwaySlider, CMotionRow.CameraSwayLabel, CMotionRow.CameraSwayValue, 1f, sway =>
		{
			_cameraSway = sway;
			CInterfaceMotion.SetCameraSway(_cameraSway);
		});
	}

	/// <summary>A slider from nought to <paramref name="most"/> and its figure, told of as it is moved; with no slider declared its words are put away.</summary>
	private (CGuiScrollbar? Slider, CGuiTextBox? Value) SliderRow(CGuiWindow row, string slider, string label, string value, float most, Action<float> moved)
	{
		if (row.TryFindScrollbar(slider) is not { } bar)
		{
			foreach (string name in new[] { label, value })
			{
				if (row.TryFindElement(name) is { } element)
				{
					element.Visible = false;
				}
			}
			return (null, null);
		}
		bar.SetRange(CUiScale.Fixed(0f), CUiScale.Fixed(most));
		bar.Moved += at =>
		{
			moved(Math.Clamp(Float(at), 0f, most));
			ShowValues();
		};
		return (bar, row.TryFindElement(value) as CGuiTextBox);
	}

	/// <summary>The camera's sway's slider and figure, where a mod declares them.</summary>
	private CGuiScrollbar? _cameraSwaySlider;

	private CGuiTextBox? _cameraSwayValue;

	/// <summary>The camera's sway as its slider stands, and as the file held it at the last opening.</summary>
	private float _cameraSway = CInterfaceMotion.CameraSway;

	private float _storedCameraSway = CInterfaceMotion.CameraSway;

	/// <summary>The interface's sway's slider and figure, where a mod declares them (<see cref="CMotionRow"/>).</summary>
	private CGuiScrollbar? _swaySlider;

	private CGuiTextBox? _swayValue;

	/// <summary>The box for the counters' motion.</summary>
	private CGuiButton? _unitsBox;

	/// <summary>The box for the battles shown on the map.</summary>
	private CGuiButton? _battlesBox;

	/// <summary>The box for the allies' battles.</summary>
	private CGuiButton? _alliesBox;

	/// <summary>The box for the map dragged by the right button.</summary>
	private CGuiButton? _rightDragBox;

	private bool _storedRightDrag = true;

	/// <summary>The sway as the slider stands, and as the file held it at the last opening: what leaving without Apply puts back.</summary>
	private float _sway = CInterfaceMotion.ChosenSway;

	private float _storedSway = CInterfaceMotion.ChosenSway;

	private bool _storedUnits = true;

	private bool _storedBattles = true;

	private bool _storedAllies = true;

	/// <summary>The window up on the tab last chosen, every control but the autosave frequency's made again from the settings.</summary>
	public void Open()
	{
		if (_window is null)
		{
			return;
		}
		HideTabs();
		_window.ShowAgain();
		_current?.ShowAgain();
		MarkTab();
		Refresh();
	}

	public void HideWindow()
	{
		// By a mod's way out of it, where it declares one, with the tab it shows: the tabs are put away as it opens again.
		_window?.HideGoing();
		_soundVolumes?.PutBack();
		// How fast the interface moves goes with the window where it was not applied, as a scale does.
		if (_speedSlider is not null)
		{
			TakeSpeed(_storedSpeed);
		}
		// A scale tried and not applied goes with the window, by whatever way it is left - Back, Escape, the menu shut.
		if (_scaleBefore is { } before && IsInsideTree())
		{
			ApplyUiScale(GetTree().Root, before);
		}
		// So does a sway tried.
		CInterfaceMotion.Set(_storedSway, CInterfaceMotion.Units, CInterfaceMotion.Battles, CInterfaceMotion.Allies);
		CInterfaceMotion.SetCameraSway(_storedCameraSway);
		// And a theme or a density.
		if (_theme != _storedTheme || _density != _storedDensity)
		{
			(_theme, _density) = (_storedTheme, _storedDensity);
			_context.UiLanguage?.Choose(_theme, _density);
		}
	}

	private void HideTabs()
	{
		foreach (CGuiWindow? tab in new[] { _game, _video, _audio, _controls, _accessibility })
		{
			if (tab is not null)
			{
				tab.EndGoingInPlace();
				tab.Visible = false;
			}
		}
	}

	private void ShowTab(CGuiWindow? tab)
	{
		if (!ReferenceEquals(tab, _current))
		{
			_current?.HideGoing();                          // by a mod's way out of it, where it declares one
			_current = tab;
		}
		if (tab is { IsUp: false })
		{
			tab.ShowAgain();
		}
		MarkTab();
	}

	/// <summary>Back: the volumes as they were when the window opened, then the menu's close.</summary>
	public void Close()
	{
		_setSettings(WithVolumes(_settings(), _savedVolumes));
		CloseRequested?.Invoke();
	}

	private void Refresh()
	{
		CUserSettings settings = _settings();
		_options.Refresh(settings, _running.Width, _running.Height);
		// The window's mode: the one the player chose, else the one the window is in. The interface's scale likewise.
		CEnhancedSettings? own = OwnSettingsPath.Length > 0 ? CEnhancedSettingsFile.Read(OwnSettingsPath) : null;
		_storedMode = own?.WindowMode;
		_options.WindowMode = _storedMode ?? CurrentWindowMode();
		_storedScale = own?.UiScale;
		_scaleBefore = CurrentUiScale(GetTree().Root);
		_options.UiScale = CUiScale.Held(_storedScale ?? _scaleBefore.Value);
		if (_uiScaleSlider is not null)
		{
			_uiScaleSlider.Value = CUiScale.Fixed(_options.UiScale);
		}
		// A declared interface's theme and density as they are in force, the file's having been taken as it was loaded.
		if (_context.UiLanguage is { } language)
		{
			_theme = _storedTheme = language.ChosenTheme;
			_density = _storedDensity = language.ChosenDensity;
		}
		// The interface's sway and the camera's: the file's, or - none read - as they are in force.
		_storedSway = own?.InterfaceSway ?? CInterfaceMotion.ChosenSway;
		_storedCameraSway = own?.CameraSway ?? CInterfaceMotion.CameraSway;
		_storedUnits = own?.UnitMotion ?? CInterfaceMotion.Units;
		_storedBattles = own?.BattleEffects ?? CInterfaceMotion.Battles;
		_storedAllies = own?.AlliedBattles ?? CInterfaceMotion.Allies;
		_storedRightDrag = own?.RightDrag ?? true;
		_storedSpeed = own?.InterfaceSpeed ?? CInterfaceMotion.Speed;
		_speed = _storedSpeed;
		if (_speedSlider is not null)
		{
			_speedSlider.Value = CUiScale.Fixed(_speed);
			TakeSpeed(_speed);
		}
		_sway = _storedSway;
		if (_swaySlider is not null)
		{
			_swaySlider.Value = CUiScale.Fixed(_sway);
		}
		_cameraSway = _storedCameraSway;
		if (_cameraSwaySlider is not null)
		{
			_cameraSwaySlider.Value = CUiScale.Fixed(_cameraSway);
		}
		if (_unitsBox is not null)
		{
			_unitsBox.Checked = _storedUnits;
		}
		if (_battlesBox is not null)
		{
			_battlesBox.Checked = _storedBattles;
		}
		if (_alliesBox is not null)
		{
			_alliesBox.Checked = _storedAllies;
		}
		if (_rightDragBox is not null)
		{
			_rightDragBox.Checked = _storedRightDrag;
		}
		// The cursors: the file's choice, or - none read - the ones shown.
		_storedCursors = own?.GameCursors ?? _context.Cursors?.Enabled ?? true;
		if (_cursorsBox is not null)
		{
			_cursorsBox.Checked = _storedCursors;
		}
		// Compressed saves: the file's choice, or - none made - what the game does by itself, an enhanced one compressing.
		_storedCompress = (own ?? CEnhancedSettings.Default).Compresses(enhanced: EnhancedPath is not null);
		if (_compressBox is not null)
		{
			_compressBox.Checked = _storedCompress;
		}
		if (_portBox is not null)
		{
			_portBox.Text = CPortRow.Text(settings.Port);
		}
		// The display: the settings' adapter, or the first where the displays do not reach it.
		_adapter = CAdapterRow.Held(settings.Adapter, Adapters());
		_adapterOpened = _adapter;
		if (_video is not null)
		{
			SetChecked(_video, "trees_checkbox", _options.Trees);
			SetChecked(_video, "water_checkbox", _options.AdvancedWater);
			SetChecked(_video, "hierarchy_checkbox", _options.Hierarchy);
			SetChecked(_video, "unit_name_checkbox", _options.UnitNames);
			// The slider set and its report heard, as the original's observer is: the gamma shown, the distance's position kept.
			if (_video.FindScrollbar("gamma_slider") is { } gamma)
			{
				gamma.Value = Fixed(settings.Gamma);
				GammaPreviewed?.Invoke(CGameOptions.Brightness(Float(gamma.Value)));
			}
			if (_video.FindScrollbar("counter_slider") is { } distance)
			{
				distance.Value = Fixed(CGameOptions.CounterDistanceSlider(settings.CounterDistance));
				_options.CounterDistanceMoved(Float(distance.Value));
			}
			if (_video.FindScrollbar("counter_scale_slider") is { } scale)
			{
				scale.Value = Fixed(settings.CounterScale);
				_options.CounterScaleMoved(Float(scale.Value));
			}
		}
		if (_audio is not null)
		{
			bool off = settings.MasterVolume < -0.01f;
			SetSlider(_audio, "mastervolume_slider", settings.MasterVolume, off);
			SetSlider(_audio, "effectvolume_slider", settings.SoundFxVolume, off);
			SetSlider(_audio, "musicvolume_slider", settings.MusicVolume, off);
		}
		_savedVolumes = (settings.MasterVolume, settings.SoundFxVolume, settings.MusicVolume);
		_soundVolumes?.Remember();
		if (_enhancedRows && EnhancedPath is { } enhancedPath)
		{
			// Made again from their file at each opening, as every control but the autosave frequency's is.
			_enhanced.Refresh(CEnhancedSettingsFile.Read(enhancedPath));
		}
		if (_controls is not null)
		{
			SetSlider(_controls, "scrollspeed_slider", settings.ScrollSpeed, false);
			SetSlider(_controls, "zoomspeed_slider", settings.ZoomSpeed, false);
			// The legacy camera's box is never set from the settings: the original's starts as its file leaves it.
		}
		ShowValues();
	}

	/// <summary>
	/// The rows of ours on the Game tab: the window <c>openhoi_game_options</c>, which a mod's interface files declare,
	/// made as a part of the Game tab and its elements found by their names. An enhanced game's five rows
	/// (<see cref="CEnhancedOptionRows"/>), each stepped by its arrows - in any other game put away - and the port's
	/// (<see cref="CPortRow"/>) and the compressed saves' box (<see cref="CCompressSavesRow"/>), in any game. In an
	/// enhanced game a window no file declares is reported as any window
	/// missing is; in any other it is made only where it is declared (gameoptions.md, sections 3 and 5).
	/// </summary>
	private void AddGameRows(CGuiWindow game)
	{
		bool enhanced = EnhancedPath is not null;
		if (!enhanced && _context.Types.FindWindow(CEnhancedOptionRows.WindowName) is null)
		{
			return;
		}
		_enhancedWindow = CGuiWindow.Create(_context, CEnhancedOptionRows.WindowName);
		if (_enhancedWindow is null)
		{
			return;
		}
		game.AddChild(_enhancedWindow);
		foreach (string row in CEnhancedOptions.Rows)
		{
			string stepped = row;
			if (enhanced)
			{
				// A row that came after a mod's file was written stands only where the file declares it, untold.
				bool optional = Array.IndexOf(CEnhancedOptions.OptionalRows, row) >= 0;
				CGuiButton? Find(string name) => Row(null, name) as CGuiButton
					?? (optional ? _enhancedWindow.TryFindButton(name) : _enhancedWindow.FindButton(name));
				Bind(Find(CEnhancedOptionRows.DecreaseName(row)), () => StepEnhanced(stepped, -1));
				Bind(Find(CEnhancedOptionRows.IncreaseName(row)), () => StepEnhanced(stepped, 1));
				continue;
			}
			// Settings an enhanced game alone has: nothing of them is shown in another.
			foreach (string name in new[] { CEnhancedOptionRows.LabelName(row), CEnhancedOptionRows.ValueName(row),
				CEnhancedOptionRows.DecreaseName(row), CEnhancedOptionRows.IncreaseName(row) })
			{
				if (Row(_enhancedWindow, name) is { } element)
				{
					element.Visible = false;
				}
			}
		}
		_enhancedRows = enhanced;
		// The port: digits alone, five at most, and the keyboard given up to a press anywhere else.
		_portBox = _enhancedWindow.TryFindElement(CPortRow.ValueName) as CGuiTextBox;
		if (_portBox?.Editor is { } editor)
		{
			editor.Accepts = CPortRow.Accepts;
			editor.MostCharacters = CPortRow.MostDigits;
			_portBox.GivesUpKeyboard = true;
		}
		// Compressed saves: ticked is compressed; the box and its label say under the pointer what each way gives.
		_compressBox = _enhancedWindow.TryFindButton(CCompressSavesRow.BoxName);
		string tip = _context.Localisation.Localise(CCompressSavesRow.TipKey);
		foreach (string name in new[] { CCompressSavesRow.BoxName, CCompressSavesRow.LabelName })
		{
			if (_enhancedWindow.TryFindElement(name) is CGuiObject element)
			{
				element.Tooltip = () => new CTooltip { Text = tip };
			}
		}
	}

	private CGuiWindow? _enhancedWindow;

	/// <summary>The compressed saves' box, where a mod declares it (<see cref="CCompressSavesRow"/>).</summary>
	private CGuiButton? _compressBox;

	/// <summary>
	/// Whether saves are written compressed, as read at the last opening - the file's choice, or with none the game's
	/// own way: what Apply sets the box against, the key written only where the box says otherwise.
	/// </summary>
	private bool _storedCompress;

	/// <summary>The port's box, where a mod declares it (<see cref="CPortRow"/>).</summary>
	private CGuiTextBox? _portBox;

	/// <summary>The cursors' box, where a mod declares it (<see cref="CCursorsRow"/>).</summary>
	private CGuiButton? _cursorsBox;

	/// <summary>Whether the file holds the original's cursors, as read at the last opening: what Apply sets the box against.</summary>
	private bool _storedCursors = true;

	private void StepEnhanced(string row, int by)
	{
		_enhanced.Step(row, by);
		ShowValues();
	}

	private void StepAutosave(int by)
	{
		_options.StepAutosave(by);
		ShowValues();
	}

	private void Step(Action step)
	{
		step();
		ShowValues();
	}

	private void ShowValues()
	{
		if (_game?.FindTextBox("autosave_value") is { } autosave)
		{
			autosave.Text = _context.Localisation.Localise(_options.AutosaveKey);
		}
		if (_enhancedRows && _enhancedWindow is not null)
		{
			foreach (string row in CEnhancedOptions.Rows)
			{
				_enhancedWindow.Publish(row, CEnhancedOptionsText.Fact(row, _enhanced));
				_accessibility?.Publish(row, CEnhancedOptionsText.Fact(row, _enhanced));
				string valueName = CEnhancedOptionRows.ValueName(row);
				// A mod's declaration may draw a row of two values as a box to tick, with no words for its value.
				CGuiTextBox? value = _enhancedWindow.IsDeclared || Array.IndexOf(CEnhancedOptions.OptionalRows, row) >= 0
					? Row(_enhancedWindow, valueName) as CGuiTextBox : _enhancedWindow.FindTextBox(valueName);
				if (value is not null)
				{
					value.Text = CEnhancedOptionsText.Value(row, _enhanced, _context.Localisation.Localise);
				}
			}
		}
		if (_video is null)
		{
			return;
		}
		if (_video.FindTextBox("resolution_value") is { } resolution)
		{
			resolution.Text = _options.ModeText();
		}
		if (_video.FindTextBox("refreshrate_value") is { } rate)
		{
			rate.Text = _options.RateText();
		}
		if (_video.FindTextBox("multisample_value") is { } windowMode)
		{
			windowMode.Text = _options.WindowModeText(_context.Localisation.Localise);
		}
		if (_uiScaleValue is not null)
		{
			_uiScaleValue.Text = CUiScale.Value(_options.UiScale);
		}
		if (_context.UiLanguage is { } look)
		{
			Func<string, string> localise = _context.Localisation.Localise;
			if (_themeValue is not null)
			{
				_themeValue.Text = CInterfaceLookRow.Title(look.Set, CInterfaceLookRow.Held(_themes, _theme), density: false, localise);
			}
			if (_densityValue is not null)
			{
				_densityValue.Text = CInterfaceLookRow.Title(look.Set, CInterfaceLookRow.Held(_densities, _density), density: true, localise);
			}
		}
		if (_speedValue is not null)
		{
			_speedValue.Text = CAccessibilityTab.Speed(_speed, _context.Localisation.Localise(CAccessibilityTab.OffWord));
		}
		if (_swayValue is not null)
		{
			_swayValue.Text = CMotionRow.Value(_sway);
		}
		if (_cameraSwayValue is not null)
		{
			_cameraSwayValue.Text = CMotionRow.Value(_cameraSway);
		}
		if (_adapterValue is not null)
		{
			int screen = CAdapterScreen.Screen(_adapter, Adapters(), DisplayServer.GetPrimaryScreen(), out _);
			Vector2I size = DisplayServer.ScreenGetSize(screen);
			_adapterValue.Text = CAdapterRow.Value(_context.Localisation.Localise, _adapter, size.X, size.Y);
		}
	}

	/// <summary>
	/// Apply: every choice stored and the file written - a failure says so and leaves the window up - then a restart
	/// asked, or not: with one the window's close once, back to the menu's buttons under the notice; without, twice, which
	/// shuts the menu (gameoptions.md, section 2).
	/// </summary>
	private void Apply()
	{
		CUserSettings settings = _settings();
		var sliders = new CGameOptionsSliders(
			Slider(_video, "gamma_slider", settings.Gamma),
			Slider(_audio, "mastervolume_slider", settings.MasterVolume),
			Slider(_audio, "effectvolume_slider", settings.SoundFxVolume),
			Slider(_audio, "musicvolume_slider", settings.MusicVolume),
			Slider(_controls, "scrollspeed_slider", settings.ScrollSpeed),
			Slider(_controls, "zoomspeed_slider", settings.ZoomSpeed),
			_controls?.TryFindButton("legacy_camera_checkbox") is { Checked: true });
		(CUserSettings stored, bool restart) = _options.Apply(settings, sliders, _running.Width, _running.Height, _running.Rate);
		// The port as typed, where it is one; anything else keeps the one there was.
		if (_portBox is not null)
		{
			stored = stored with { Port = CPortRow.Parse(_portBox.Editor?.Text ?? _portBox.Text, stored.Port) };
		}
		// The display, where the row is declared and its arrows have chosen another: stored, and the window moved there at
		// once, before its mode is put in force - a full screen goes on the display the window is on.
		bool movesDisplay = _adapterValue is not null && _adapter != _adapterOpened;
		if (movesDisplay)
		{
			stored = stored with { Adapter = _adapter };
		}
		_setSettings(stored);
		_savedVolumes = (stored.MasterVolume, stored.SoundFxVolume, stored.MusicVolume);
		_soundVolumes?.Remember();
		GammaPreviewed?.Invoke(CGameOptions.Brightness(stored.Gamma));
		Applied?.Invoke(stored);
		// The window's mode, at once and with no restart. It is kept only where it is a choice: another than the one
		// stored, or - with none stored - another than the window was in.
		EWindowMode mode = _options.WindowMode;
		bool keepMode = OwnSettingsPath.Length > 0 && (_storedMode is { } was ? was != mode : mode != CurrentWindowMode());
		if (movesDisplay)
		{
			ApplyAdapter(_adapter);
			_adapterOpened = _adapter;
		}
		ApplyWindowMode(mode);
		ApplyMapScale(GetTree().Root);
		// The interface's scale, on the same terms: kept only where it is a choice - another than the one stored, or,
		// with none stored, another than the one in force when the window opened. The slider has put it in force
		// already; from here on it is what leaving the window leaves.
		float scale = _options.UiScale;
		Window root = GetTree().Root;
		bool keepScale = OwnSettingsPath.Length > 0
			&& !Mathf.IsEqualApprox(scale, CUiScale.Held(_storedScale ?? _scaleBefore ?? CurrentUiScale(root)));
		ApplyUiScale(root, scale);
		_scaleBefore = scale;
		// The cursors, at once, and kept where the box says otherwise than the file.
		bool cursors = _cursorsBox?.Checked ?? _storedCursors;
		bool keepCursors = OwnSettingsPath.Length > 0 && cursors != _storedCursors;
		if (_context.Cursors is { } shown)
		{
			shown.Enabled = cursors;
		}
		// The interface's sway and the camera's, at once, and kept where they are otherwise than the file.
		float sway = _swaySlider is null ? _storedSway : _sway;
		float cameraSway = _cameraSwaySlider is null ? _storedCameraSway : _cameraSway;
		bool units = _unitsBox?.Checked ?? _storedUnits;
		bool battles = _battlesBox?.Checked ?? _storedBattles;
		bool allies = _alliesBox?.Checked ?? _storedAllies;
		bool rightDrag = _rightDragBox?.Checked ?? _storedRightDrag;
		float speed = _speedSlider is null ? _storedSpeed : _speed;
		bool keepMotion = OwnSettingsPath.Length > 0 && (!Mathf.IsEqualApprox(sway, _storedSway) || !Mathf.IsEqualApprox(cameraSway, _storedCameraSway)
			|| units != _storedUnits || battles != _storedBattles || allies != _storedAllies || rightDrag != _storedRightDrag || !Mathf.IsEqualApprox(speed, _storedSpeed));
		CInterfaceMotion.Set(sway, units, battles, allies);
		CInterfaceMotion.SetCameraSway(cameraSway);
		// Compressed saves, kept where the box says otherwise than the file: the next save goes by the file.
		bool compress = _compressBox?.Checked ?? _storedCompress;
		bool keepCompress = OwnSettingsPath.Length > 0 && compress != _storedCompress;
		// The theme and the density, in force since they were stepped to, kept where they are otherwise than at the opening.
		bool keepLook = OwnSettingsPath.Length > 0 && (_theme != _storedTheme || _density != _storedDensity);
		(_storedTheme, _storedDensity) = (_theme, _density);
		if (!CUserSettingsWriter.WriteFile(stored, stored.Path ?? SettingsPath))
		{
			Inform("SM_ALERT", "SM_WP");
			return;
		}
		// An enhanced game's own, in their own file beside it: in force at once, and a failure told the same way. The rows
		// over the file as it stands now, not as it was at the opening: the Wiki's window and a mod's write theirs into it
		// while the options stand open, and the session's copy is set from what is written here.
		if (_enhancedRows && EnhancedPath is { } enhancedPath)
		{
			CEnhancedSettings enhanced = _enhanced.Apply(CEnhancedSettingsFile.Read(enhancedPath));
			if (keepMode)
			{
				enhanced = enhanced with { WindowMode = mode };
				_storedMode = mode;
			}
			if (keepScale)
			{
				enhanced = enhanced with { UiScale = scale };
				_storedScale = scale;
			}
			enhanced = enhanced with { GameCursors = cursors, InterfaceSway = sway, CameraSway = cameraSway, UnitMotion = units, BattleEffects = battles, AlliedBattles = allies, RightDrag = rightDrag, InterfaceSpeed = speed };
			if (keepLook)
			{
				enhanced = enhanced with { UiTheme = _theme, UiDensity = _density };
			}
			_storedCursors = cursors;
			_storedSway = sway;
			_storedCameraSway = cameraSway;
			_storedUnits = units;
			_storedBattles = battles;
			_storedAllies = allies;
			_storedRightDrag = rightDrag;
			_storedSpeed = speed;
			// Compressed saves only where the player changed the box: a key not chosen is not written, since one file may
			// be an enhanced mod's and a faithful game's alike, and the faithful game's saves stay the original's by it.
			if (keepCompress)
			{
				enhanced = enhanced with { CompressSaves = compress };
				_storedCompress = compress;
			}
			// The map's colours follow the Legacy map choice at once (shaders.md, section 2).
			_context.Effects.SetDefines(Content.Shaders.CEngineDefines.For(true, enhanced));
			EnhancedApplied?.Invoke(enhanced);
			if (!CEnhancedSettingsFile.WriteFile(enhanced, enhancedPath))
			{
				Inform("SM_ALERT", "SM_WP");
				return;
			}
		}
		else if (keepMode || keepScale || keepCursors || keepCompress || keepMotion || keepLook)
		{
			// Any other game: the keys into the file, whatever else it holds left as it is.
			CEnhancedSettings kept = CEnhancedSettingsFile.Read(OwnSettingsPath);
			if (keepLook)
			{
				kept = kept with { UiTheme = _theme, UiDensity = _density };
			}
			if (keepMotion)
			{
				_storedSway = sway;
				_storedCameraSway = cameraSway;
				_storedUnits = units;
				_storedBattles = battles;
				_storedAllies = allies;
				_storedRightDrag = rightDrag;
				_storedSpeed = speed;
				kept = kept with { InterfaceSway = sway, CameraSway = cameraSway, UnitMotion = units, BattleEffects = battles, AlliedBattles = allies, RightDrag = rightDrag, InterfaceSpeed = speed };
			}
			if (keepCursors)
			{
				_storedCursors = cursors;
				kept = kept with { GameCursors = cursors };
			}
			if (keepCompress)
			{
				_storedCompress = compress;
				kept = kept with { CompressSaves = compress };
			}
			if (keepMode)
			{
				_storedMode = mode;
				kept = kept with { WindowMode = mode };
				WindowModeStored?.Invoke(mode);
			}
			if (keepScale)
			{
				_storedScale = scale;
				kept = kept with { UiScale = scale };
				UiScaleStored?.Invoke(scale);
			}
			if (!CEnhancedSettingsFile.WriteFile(kept, OwnSettingsPath))
			{
				Inform("SM_ALERT", "SM_WP");
				return;
			}
		}
		if (restart)
		{
			Inform("RESTART_REQ", "RESTART_REQ_DESC");
			Refresh();
			Close();
			return;
		}
		Close();
		Refresh();
		Close();
	}

	/// <summary><c>DefaultInfoDialog</c>, its one button taking Enter's place and Escape's, over the menu.</summary>
	private void Inform(string title, string text)
	{
		_dialog?.Close();
		Func<string, string> localise = _context.Localisation.Localise;
		if (GetParent() is { } parent)
		{
			_dialog = CConfirmDialog.Open(parent, _context, InfoDialogName, localise(title), localise(text));
		}
	}

	private (float Master, float Effect, float Music) Volumes()
	{
		CUserSettings settings = _settings();
		return (Slider(_audio, "mastervolume_slider", settings.MasterVolume),
			Slider(_audio, "effectvolume_slider", settings.SoundFxVolume),
			Slider(_audio, "musicvolume_slider", settings.MusicVolume));
	}

	private static CUserSettings WithVolumes(CUserSettings settings, (float Master, float Effect, float Music) volumes)
	{
		return settings with { MasterVolume = volumes.Master, SoundFxVolume = volumes.Effect, MusicVolume = volumes.Music };
	}

	private static float Slider(CGuiWindow? tab, string name, float fallback)
	{
		return tab?.FindScrollbar(name) is { } slider ? Float(slider.Value) : fallback;
	}

	private static void SetSlider(CGuiWindow tab, string name, float value, bool locked)
	{
		if (tab.FindScrollbar(name) is { } slider)
		{
			slider.Value = Fixed(value);
			slider.Locked = locked;
		}
	}

	private static void SetChecked(CGuiWindow tab, string name, bool value)
	{
		if (tab.TryFindButton(name) is { } box)
		{
			box.Checked = value;
		}
	}

	private static float Float(CFixedPoint value) => value.Raw / (float)CFixedPoint.Scale;

	/// <summary>A figure as a slider's thousandths, as the original sets one: the figure plus half a thousandth, cut.</summary>
	private static CFixedPoint Fixed(float value) => new((long)MathF.Floor((value + 0.0005f) * CFixedPoint.Scale));

	private static void Bind(CGuiButton? button, Action action)
	{
		if (button is not null)
		{
			button.Pressed += action;
		}
	}
}
