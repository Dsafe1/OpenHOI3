using System;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;

namespace OpenHOI3.FrontEnd;

/// <summary>
/// The main menu: <c>temp_frontend.gui</c>'s <c>country_selection_panel</c> - its backdrop over the whole of the map, the
/// engine's logo and the version - with <c>mainmenu_panel</c> on it. Single Player opens the lobby, Settings the front end's
/// settings window, Exit ends the program at once; what is not built is greyed and what is not offered hidden. See
/// <c>docs/mechanics/frontend.md</c>, section 2.
/// </summary>
public partial class CMainMenu : Control
{
	public const string WindowName = "country_selection_panel";
	public const string PanelName = "mainmenu_panel";

	/// <summary>
	/// Ours, a mod's own (frontendlook.md, section 4.2): a section beside the main menu's entries that continues the newest
	/// save - its <c>continue_button</c> (and <c>continue_flag</c>) start it, the front end writing its country's flag into
	/// <c>continue_flag</c>, its name into <c>continue_country</c> and its date into <c>continue_date</c> - shown only where a
	/// save is there to continue.
	/// </summary>
	public const string ContinueName = "openhoi_menu_continue";

	/// <summary>
	/// Ours, a mod's own: a section whose <c>credits_key</c> rolls the credits over the main menu as it stands and puts
	/// them away again, its words the mod's <c>OPENHOI_MENU_HIDE_CREDITS</c> while they roll - named apart from the
	/// panel's own <c>credits_button</c>, which a mod's look may hide by its name.
	/// </summary>
	public const string CreditsSideName = "openhoi_menu_credits";

	private CGuiWindow? _continue;
	private CGuiWindow? _creditsSide;
	private bool _continuable;

	/// <summary>The section that continues the newest save, where the mod declares one.</summary>
	public CGuiWindow? ContinueWindow => _continue;

	/// <summary>The section's key pressed: the newest save to be started.</summary>
	public event Action? ContinuePressed;

	/// <summary>Whether there is a save to continue: the section is shown with the menu only then.</summary>
	public void SetContinuable(bool continuable)
	{
		_continuable = continuable;
		ShowPanel(_panelShown);
	}

	// ---- what a declared panel is told (docs/mechanics/uilanguage.md, section 13.4) ------

	/// <summary><c>yes</c> once the menu has come on, on its first strike.</summary>
	private const string EnteredFact = "entered";

	/// <summary><c>yes</c> while something is opened over the menu - the options, the multiplayer menu - and it stays under that.</summary>
	private const string DimmedFact = "dimmed";

	/// <summary><c>yes</c> once Continue was pressed and the menu is on its way out.</summary>
	private const string LeavingFact = "leaving";

	/// <summary>
	/// <c>yes</c> from the moment the menu goes for the lobby until it comes back: a panel whose declaration has a word for it goes
	/// and comes by itself, and stays solid while the rest of the menu fades (<see cref="Fade"/>).
	/// </summary>
	private const string AwayFact = "away";

	/// <summary><c>yes</c> while there is a save to continue.</summary>
	private const string ContinuableFact = "continuable";

	/// <summary><c>yes</c> while the credits roll over the menu: a look whose picture is bright darkens it under them.</summary>
	private const string CreditsFact = "credits";

	private CGuiWindow? Panel => _window?.FindWindow(PanelName);

	/// <summary>Whether the panel's declaration has a word for being under something: then it stays there, and is not hidden.</summary>
	private static bool StaysUnder(CGuiWindow panel) => panel.OwnSurface is not null && panel.FactOf(DimmedFact) is not null;

	/// <summary>The panels of the window other than the main menu, which the original shows as other views.</summary>
	private static readonly string[] OtherPanels =
	{
		"easymode_panel", "tutorial_panel", "multiplayer_menu", "multiplayer_connect_menu", "settings",
	};

	private CGuiContext _context = null!;
	private CGuiWindow? _window;

	public event Action? SinglePlayerPressed;

	/// <summary>Multi Player pressed, the main menu's panel hidden: the multiplayer menu is to be shown.</summary>
	public event Action? MultiplayerPressed;

	/// <summary>The multiplayer menu; made as the node enters the tree.</summary>
	public CMultiplayerMenu? Multiplayer { get; private set; }
	public event Action? SettingsPressed;
	public event Action? ExitPressed;

	private string _versionLabel = Interface.Screens.CVersionText.Name;

	/// <summary>The label the box is placed for: our name and the original's letters, which its file leaves room for.</summary>
	private string _versionReference = Interface.Screens.CVersionText.Name;

	/// <summary>How far left of where the file puts it the version's box stands, for a longer label.</summary>
	private float _versionMoved;

	/// <summary>The version label written again, once the play checksum that ends it is worked out.</summary>
	public void ShowVersion(string label)
	{
		_versionLabel = label;
		if (_window?.FindTextBox(VersionName) is { } version)
		{
			version.Text = label;
			PlaceVersion(version);
		}
	}

	private const string VersionName = "version_label";

	/// <summary>The style a theme may write the lines in the menu's upper corners in (<c>frontendlook.md</c>, section 4.1).</summary>
	private const string CornerStyle = "menu_corner";

	/// <summary>The corners' lines - the version, and what a mod says of its own - each with the font its file gives it.</summary>
	private readonly System.Collections.Generic.Dictionary<CGuiTextBox, Gfx.CGuiFont?> _corners = new();

	/// <summary>The corners' lines in the letters of the theme now in force, or in their files' own where it has none for them.</summary>
	private void StyleCorners()
	{
		if (_window is null)
		{
			return;
		}
		if (_corners.Count == 0)
		{
			foreach (Node node in _window.GetChildren())
			{
				if (node is CGuiTextBox line)
				{
					_corners[line] = line.Font;
				}
			}
		}
		foreach ((CGuiTextBox line, Gfx.CGuiFont? own) in _corners)
		{
			if (Ui.CUiBoxStyle.Take(line, _context, CornerStyle) is null && own is not null && line.Font != own)
			{
				line.ChangeFont(own);
			}
			if (line == _window.FindTextBox(VersionName))
			{
				PlaceVersion(line);
			}
		}
	}

	/// <summary>
	/// Where the scene's first picture lies told to what is laid on it, and how many times as high as the screen it is, which
	/// the panel's declaration may ask as the fact <see cref="SceneHighFact"/>: on a wide screen a picture that covers it is
	/// higher, while one of <c>fit = height</c> - the name - is not (<c>frontendlook.md</c>, section 4.2).
	/// </summary>
	private void TellScene(Rect2 rect)
	{
		_context.TellDrawnAt(Ui.CUiFrontScene.Name, rect);
		float high = Mathf.Snapped(rect.Size.Y / Math.Max(1f, GetViewport().GetVisibleRect().Size.Y), 0.001f);
		if (!Mathf.IsEqualApprox(high, _sceneHigh) && _window?.FindWindow(PanelName) is { } panel)
		{
			_sceneHigh = high;
			panel.Publish(SceneHighFact, high.ToString(System.Globalization.CultureInfo.InvariantCulture));
		}
	}

	private const string SceneHighFact = "scene_high";
	private float _sceneHigh;

	/// <summary>
	/// The box begins at a fixed place and its text runs to the right, off the screen where it is longer than the file left
	/// room for: it is moved left by what the label is longer than our name and the letters, so that it ends where they
	/// would - the engine's version, the play checksum and a mod's name all kept on the screen (frontend.md, <i>Ours</i>).
	/// A box a mod has made to end its text at its right (<c>format = right</c>) does so by itself, and is moved only by what
	/// the label is wider than the box.
	/// </summary>
	private void PlaceVersion(CGuiTextBox version)
	{
		float longer = 0;
		if (version.GuiType is OpenHOI3.Content.Gui.CGuiTextBoxType type && version.Font is not null)
		{
			float room = type.Format == OpenHOI3.Content.Gui.EGuiTextFormat.Right ? type.MaxWidth
				: version.Measure(_versionReference);
			longer = Mathf.Max(0, version.Measure(_versionLabel) - room);
		}
		// From where it stands now, for the window may have another size than when it was last placed.
		version.Position += new Vector2(_versionMoved - longer, 0);
		_versionMoved = longer;
	}

	/// <summary>Has to be called before the node enters the tree.</summary>
	/// <param name="versionReference">The label the version box's place is made for: our name and the original's letters.</param>
	/// <param name="readCredits">Reads <c>interface/credits.txt</c> as the layers give it, or answers null.</param>
	public void Setup(CGuiContext context, string versionLabel, string versionReference, Func<byte[]?>? readCredits = null)
	{
		_context = context;
		_versionLabel = versionLabel;
		_versionReference = versionReference;
		_readCredits = readCredits ?? (() => null);
	}

	private Func<byte[]?> _readCredits = () => null;

	private Content.Frontend.CMainMenuLook? _look;
	private Content.CDirectorySettings? _directories;
	private Func<Content.Settings.CUserSettings> _settings = () => Content.Settings.CUserSettings.Default;

	/// <summary>
	/// A mod's main menu (<c>docs/mechanics/frontendlook.md</c>, sections 4 and 5): the Quick Start panel kept away, the
	/// elements hidden, the scene and the entrance. Has to be given before the node enters the tree, where there is one.
	/// </summary>
	public void SetLook(Content.Frontend.CMainMenuLook look, Content.CDirectorySettings directories, Func<Content.Settings.CUserSettings> settings)
	{
		_look = look;
		_directories = directories;
		_settings = settings;
	}

	/// <summary>The mod's scene, where it declares one.</summary>
	private CMenuScene? _scene;

	/// <summary>The entrance's elements, each with the place it comes to and whether the mouse may reach it there.</summary>
	private readonly System.Collections.Generic.List<(Control Element, Vector2 Place, MouseFilterEnum Filter)> _entering = new();
	private Interface.Frontend.CEntrance? _entrance;
	private ulong _enteredAt;

	/// <summary>The scene under the theme of the declared interface now in force (<c>frontendlook.md</c>, section 4.2).</summary>
	private Content.Frontend.CMenuSceneLook? SceneNow() => _look?.SceneFor(_context.UiLanguage?.Look.Themes ?? System.Array.Empty<string>());

	/// <summary>Another theme chosen in the options over the menu: its scene, or its pictures in the scene.</summary>
	private void TakeLook()
	{
		if (_scene is not null && SceneNow() is { } scene)
		{
			_scene.Show(scene);
		}
		StyleCorners();
		ShowQuickToggle();
	}

	/// <summary>The keys between the menu and the Quick Start panel, there only where the panel is offered.</summary>
	private void ShowQuickToggle()
	{
		if (_window is null)
		{
			return;
		}
		foreach (Node node in _window.FindChildren(QuickToggleName, "", true, false))
		{
			if (node is CanvasItem toggle)
			{
				toggle.Visible = QuickStartOffered;
			}
		}
	}

	/// <summary>What the mod's look asks of the menu, once its window is made.</summary>
	private void ApplyLook()
	{
		if (_look is not { } look || _window is null)
		{
			return;
		}
		// Every element of the name: the Quick Start panel has a tutorial button and a toggle of its own too.
		foreach (string name in look.Hide)
		{
			Godot.Collections.Array<Node> found = _window.FindChildren(name, "", true, false);
			// One a declared panel leaves out by its <c>omit</c> is no problem.
			if (found.Count == 0 && Panel is not { OwnSurface: not null })
			{
				Content.CDiagnostics.Problem(Content.Frontend.CFrontEndLookReader.FileName, 0, $"the main menu has no element '{name}'");
			}
			foreach (Node node in found)
			{
				if (node is CanvasItem hidden)
				{
					hidden.Visible = false;
				}
			}
		}
		if (!look.QuickStart)
		{
			ShowQuickToggle();
		}
		StyleCorners();
		if (SceneNow() is { } scene && _directories is not null)
		{
			_scene = new CMenuScene();
			_scene.Setup(scene, look.Entrance, _directories, _settings, name => _context.UiLanguage?.Look.Picture(name) ?? name);
			if (_context.UiLanguage is { } language)
			{
				language.LookChanged += TakeLook;
				TreeExiting += () => language.LookChanged -= TakeLook;
			}
			_scene.Lies = TellScene;
			// In the backdrop's place, which it hides: over the map, under every panel.
			if (_window.FindChild(BackdropName, true, false) is Control backdrop)
			{
				backdrop.Visible = false;
				backdrop.AddSibling(_scene);
			}
			else
			{
				_window.AddChild(_scene);
				_window.MoveChild(_scene, 0);
			}
		}
		if (look.Entrance is { } entrance)
		{
			foreach (string name in entrance.Elements)
			{
				if (Element(name) is { } element)
				{
					_entering.Add((element, element.Position, element.MouseFilter));
					element.Modulate = new Color(element.Modulate, 0f);
					element.MouseFilter = MouseFilterEnum.Ignore;
				}
			}
		}
	}

	private const string BackdropName = "frontend_backdrop";

	/// <summary>An element by name - the main menu panel's own first, then the window's at any depth; reported where there is none.</summary>
	private Control? Element(string name)
	{
		if (_window?.FindWindow(PanelName)?.FindChild(name, true, false) is Control own)
		{
			return own;
		}
		if (_window?.FindChild(name, true, false) is Control found)
		{
			return found;
		}
		Content.CDiagnostics.Problem(Content.Frontend.CFrontEndLookReader.FileName, 0, $"the main menu has no element '{name}'");
		return null;
	}

	/// <summary>
	/// The main menu going, as Continue was pressed: nothing in it answers the mouse from now, its declared panel is told
	/// by the fact <see cref="LeavingFact"/>, and the mod's scene strikes and goes into black (<c>frontendlook.md</c>, section 3).
	/// </summary>
	public void Leaving(float seconds)
	{
		var still = new Control { Name = "Leaving", MouseFilter = MouseFilterEnum.Stop };
		still.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(still);
		Panel?.Publish(LeavingFact, "yes");
		_scene?.Leave(seconds);
	}

	/// <summary>The menu going for the lobby, or coming back from it: said to its panel, which may have a way of its own to.</summary>
	public void SetAway(bool away)
	{
		if (!away)
		{
			Visible = true;
		}
		if (GoesByItself)
		{
			Panel!.Publish(AwayFact, away ? "yes" : "no");
		}
	}

	/// <summary>Whether the panel's declaration has a word for being away.</summary>
	private bool GoesByItself => Panel is { OwnSurface: not null } panel && panel.FactOf(AwayFact) is not null;

	/// <summary>What is faded while the menu is, and the colour each has at rest: nothing at rest.</summary>
	private readonly System.Collections.Generic.List<(CanvasItem Item, Color Own)> _faded = new();

	/// <summary>
	/// How much of the menu is there over the map, 1 to 0. All of it fades together - but a panel that goes by its own
	/// declaration (<see cref="AwayFact"/>), over which this has no say: everything else of the menu fades beside it then.
	/// </summary>
	public void Fade(float shown)
	{
		if (_faded.Count == 0)
		{
			if (GoesByItself)
			{
				for (Node at = Panel!; at != this && at.GetParent() is { } over; at = over)
				{
					foreach (Node beside in over.GetChildren())
					{
						if (beside != at && beside is CanvasItem item)
						{
							_faded.Add((item, item.Modulate));
						}
					}
				}
			}
			else
			{
				_faded.Add((this, Modulate));
			}
		}
		foreach ((CanvasItem item, Color own) in _faded)
		{
			if (IsInstanceValid(item))
			{
				item.Modulate = shown >= 1f ? own : own with { A = own.A * shown };
			}
		}
		if (shown >= 1f)
		{
			_faded.Clear();
		}
	}

	/// <summary>Faded away: hidden, whatever of it was faded solid again for when it is next seen.</summary>
	public void Gone()
	{
		Visible = false;
		HideCredits();
		Fade(1f);
	}

	/// <summary>
	/// The main menu comes on: the entrance begun and the scene's first strike, where the mod declares them
	/// (<c>docs/mechanics/frontendlook.md</c>, section 5).
	/// </summary>
	public void Enter()
	{
		_scene?.Enter();
		Panel?.Publish(EnteredFact, "yes");
		if (_look?.Entrance is { } entrance && _entering.Count > 0)
		{
			// A run a script drives presses at once: its elements are there from the start.
			_entrance = new Interface.Frontend.CEntrance(CSession.IsScriptedRun() || !CInterfaceMotion.Animations ? entrance with { Delay = 0f, Stagger = 0f, Time = 0f } : entrance);
			_enteredAt = Time.GetTicksUsec();
			SetProcess(true);
		}
	}

	public override void _Process(double delta)
	{
		if (_entrance is null)
		{
			SetProcess(false);
			return;
		}
		double seconds = (Time.GetTicksUsec() - _enteredAt) / 1_000_000d;
		for (int k = 0; k < _entering.Count; k++)
		{
			(Control element, Vector2 place, MouseFilterEnum filter) = _entering[k];
			(System.Numerics.Vector2 offset, float alpha, bool arrived) = _entrance.Element(k, seconds);
			element.Position = place + new Vector2(offset.X, offset.Y);
			element.Modulate = new Color(element.Modulate, alpha);
			element.MouseFilter = arrived ? filter : MouseFilterEnum.Ignore;
		}
		if (_entrance.Over(seconds))
		{
			_entrance = null;
			SetProcess(false);
		}
	}

	/// <summary>The credits, made with the menu and shown by its button (frontend.md, section 10).</summary>
	public CCreditsScreen? Credits { get; private set; }

	public override void _Ready()
	{
		Name = "MainMenu";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_window = CGuiWindow.Create(_context, WindowName);
		if (_window is null)
		{
			return;
		}
		AddChild(_window);
		foreach (string name in OtherPanels)
		{
			if (_window.FindWindow(name) is { } panel)
			{
				panel.Visible = false;
			}
		}
		// Our name where the original writes its version, then the four letters of its file checksum (checksum.md, section 5).
		if (_window.FindTextBox("version_label") is { } version)
		{
			version.Text = _versionLabel;
			PlaceVersion(version);
		}
		if (_window.FindWindow(PanelName) is not { } menuPanel)
		{
			return;
		}
		// The multiplayer menu, whose panels are this window's and already hidden (frontend.md, section 8).
		Multiplayer = new CMultiplayerMenu(_context, _window, this);
		Multiplayer.BackPressed += () =>
		{
			// Back clears simple and comes to the main menu, as closing the settings window does.
			ShowMainMenu();
			ShowPanel(true);
		};
		Bind(menuPanel, "multi_player_button", () =>
		{
			ShowPanel(false);
			MultiplayerPressed?.Invoke();
		});
		// The credits: the panel hidden under them, and Back to the main menu, never to Quick Start.
		Credits = new CCreditsScreen(_context, _readCredits);
		AddChild(Credits);
		Credits.BackPressed += () =>
		{
			ShowMainMenu();
			ShowPanel(true);
		};
		Bind(menuPanel, "credits_button", () =>
		{
			ShowPanel(false);
			Credits.Open();
		});
		// A mod's sections beside the entries, made as parts of the menu's window, so its entrance can bring them in.
		_continue = CGuiWindow.CreateDeclared(_context, ContinueName);
		if (_continue is not null)
		{
			PutUp(_continue, menuPanel);
			Bind(_continue, "continue_button", () => ContinuePressed?.Invoke());
			Bind(_continue, "continue_flag", () => ContinuePressed?.Invoke());
		}
		_creditsSide = CGuiWindow.CreateDeclared(_context, CreditsSideName);
		if (_creditsSide is not null)
		{
			PutUp(_creditsSide, menuPanel);
			Bind(_creditsSide, "credits_key", ToggleCredits);
		}
		Bind(menuPanel, "single_player_button", () => SinglePlayerPressed?.Invoke());
		Bind(menuPanel, "settings_button", () => SettingsPressed?.Invoke());
		Bind(menuPanel, "exit_button", () => ExitPressed?.Invoke());
		Bind(menuPanel, QuickToggleName, () => Switch(quick: true));
		BindQuickStart();
		ShowPanel(true);
		// Hidden as the original always hides it; then what is not built greyed, and what is not offered hidden.
		foreach (string hidden in new[]
		{
			"nudge_button", "homepage_button", "forum_button", "facebook_button", "twitter_button",
		})
		{
			if (menuPanel.TryFindButton(hidden) is { } button)
			{
				button.Visible = false;
			}
		}
		var greyedButtons = new System.Collections.Generic.List<string> { "tutorial_button" };
		if (!Multiplayer.Exists)
		{
			greyedButtons.Add("multi_player_button");
		}
		if (!Credits.Exists)
		{
			greyedButtons.Add("credits_button");
		}
		foreach (string greyed in greyedButtons)
		{
			if (menuPanel.TryFindButton(greyed) is { } button)
			{
				button.Disabled = true;
			}
		}
		// The DLC store is shown, greyed, saying why it is not offered (docs/compatibility.md, entry 17; frontend.md, Ours).
		if (menuPanel.TryFindButton("gg_micro_button") is { } store)
		{
			store.Disabled = true;
			store.Tooltip = () => new CTooltip { Text = CLobbyText.StoreNotOffered };
		}
		ApplyLook();
		// Its keys' sounds are read behind the loading screen, not as the first is pointed at.
		Panel?.OwnSurface?.LoadSounds();
		SetProcess(false);
	}

	/// <summary>
	/// The Quick Start panel, <c>easymode_panel</c>: each of its four buttons starts its game with no lobby, Custom Start
	/// goes back to the main menu, Exit ends the program, and the tutorial is greyed as on the main menu
	/// (<c>docs/mechanics/bookmarks.md</c>, section 4).
	/// </summary>
	private void BindQuickStart()
	{
		if (_window?.FindWindow(QuickPanelName) is not { } quickPanel)
		{
			return;
		}
		foreach (CQuickStart start in CQuickStart.All)
		{
			CQuickStart pressed = start;
			Bind(quickPanel, start.ButtonName, () => QuickStartPressed?.Invoke(pressed));
		}
		Bind(quickPanel, QuickToggleName, () => Switch(quick: false));
		Bind(quickPanel, "exit_button", () => ExitPressed?.Invoke());
		if (quickPanel.TryFindButton("tutorial_button") is { } tutorial)
		{
			tutorial.Disabled = true;
		}
	}

	private const string QuickPanelName = "easymode_panel";
	private const string QuickToggleName = "toggle_quick_normal";

	/// <summary>
	/// Whether the Quick Start panel is the one shown, in place of the main menu: the settings' <c>simple</c> at the start, and
	/// kept in step with it as the toggle moves between the two (<c>reversing/findings/FINDINGS-frontend.md</c>, A.1).
	/// </summary>
	public bool QuickShown { get; private set; }

	/// <summary>A Quick Start button pressed, with the start it names.</summary>
	public event Action<CQuickStart>? QuickStartPressed;

	/// <summary>The toggle moved the menu to the Quick Start panel or back: the settings' <c>simple</c> follows it.</summary>
	public event Action<bool>? Switched;

	/// <summary>The panel the front end opens on, by the settings' <c>simple</c>; has to be set before the node enters the tree.</summary>
	public void Begin(bool simple)
	{
		QuickShown = simple && QuickStartOffered;
	}

	/// <summary>
	/// Whether the Quick Start panel may be shown: always, unless a mod's look keeps it away - and then all the same under a theme whose own
	/// menu has its key.
	/// </summary>
	private bool QuickStartOffered => _look?.QuickStart != false || Panel?.OwnSurface?.PlacesNow(QuickToggleName) == true;

	/// <summary>The main menu, not the Quick Start panel, next time a panel is shown: what closing the settings window does.</summary>
	public void ShowMainMenu()
	{
		if (QuickShown)
		{
			QuickShown = false;
			Switched?.Invoke(false);
		}
	}

	private void Switch(bool quick)
	{
		if (quick && !QuickStartOffered)
		{
			return;
		}
		QuickShown = quick;
		Switched?.Invoke(quick);
		ShowPanel(true);
	}

	/// <summary>
	/// The panel the menu is on - the main menu's or the Quick Start's - shown or hidden on its backdrop, as the original
	/// hides it for another view; the other of the two hidden either way.
	/// </summary>
	public void ShowPanel(bool shown)
	{
		_panelShown = shown;
		// A declared panel that has a word for being under something stays, dimmed, under what is opened over the menu - the
		// options, the multiplayer menu - and comes back up as it closes.
		bool dims = false;
		if (_window?.FindWindow(PanelName) is { } panel)
		{
			dims = !QuickShown && StaysUnder(panel);
			panel.Visible = (shown || dims) && !QuickShown;
			panel.Publish(DimmedFact, shown ? "no" : "yes");
			panel.Publish(ContinuableFact, _continuable ? "yes" : "no");
		}
		// Its sections stay with it, dimmed as it is.
		bool sections = shown || dims;
		if (_window?.FindWindow(QuickPanelName) is { } quickPanel)
		{
			quickPanel.Visible = shown && QuickShown;
		}
		if (_continue is not null)
		{
			_continue.Visible = sections && !QuickShown && _continuable;
		}
		if (_creditsSide is not null)
		{
			_creditsSide.Visible = sections && !QuickShown;
		}
		if (!shown && _creditsSide is not null)
		{
			HideCredits();
		}
	}

	/// <summary>Whether the menu's panel was last shown rather than put away under something opened over it.</summary>
	private bool _panelShown = true;

	/// <summary>The key's words while the credits roll in place, where the mod gives them.</summary>
	public const string HideCreditsKey = "OPENHOI_MENU_HIDE_CREDITS";

	private string? _creditsWords;

	/// <summary>The credits rolled over the menu, or put away: the side key's words follow.</summary>
	private void ToggleCredits()
	{
		if (Credits is null || _creditsSide is not { } side)
		{
			return;
		}
		if (Credits.IsOpen)
		{
			HideCredits();
			return;
		}
		Credits.Open(inPlace: true);
		Panel?.Publish(CreditsFact, "yes");
		_creditsWords ??= side.GetText("credits_key");
		if (_context.Localisation.Find(HideCreditsKey) is { } hide)
		{
			side.SetText("credits_key", hide);
		}
	}

	/// <summary>Credits rolling in place put away, the key's words back - as the menu goes, too.</summary>
	private void HideCredits()
	{
		if (Credits is { IsOpen: true })
		{
			Credits.Hide();
			Panel?.Publish(CreditsFact, "no");
		}
		if (_creditsWords is { } words && _creditsSide is { } side)
		{
			side.SetText("credits_key", words);
		}
	}

	/// <summary>A section made beside the entries: in the panel where its declaration places it (uilanguage.md, section 11.2), else in the menu's window.</summary>
	private void PutUp(CGuiWindow section, CGuiWindow panel)
	{
		if (section.GuiType is { } type && panel.PutsIn(type.Name))
		{
			panel.AddChild(section);
		}
		else
		{
			_window!.AddChild(section);
		}
	}

	/// <summary>A key's press bound, where the window has the key.</summary>
	private static void Bind(CGuiWindow window, string name, Action pressed)
	{
		if (window.TryFindButton(name) is { } button)
		{
			button.Pressed += pressed;
		}
	}
}
