using Godot;
using OpenHOI3.Gfx;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;

namespace OpenHOI3.Screens;

/// <summary>
/// The bar across the top of the screen: the window <c>topbar</c> from the original's
/// interface files, with our code behind the names the original's code used. What goes
/// in each element is <see cref="CTopBarText"/>; this finds the elements and keeps them
/// filled. See <c>docs/mechanics/topbar.md</c>.
/// </summary>
public partial class CTopBar : Control
{
	private CGuiContext _context = null!;
	private CSimulation _simulation = null!;
	private CGuiWindow? _window;

	/// <summary>Told to a mod's bar as the fact <c>veiled</c>: the blur of an offer's popup lies under the bar (<see cref="COfferStage"/>).</summary>
	public void TellVeiled(bool veiled) => _window?.Publish("veiled", veiled ? "yes" : "no");

	/// <summary>
	/// Where a docked page's window is put in the bar (<c>nativepages.md</c>, section 7): the bar itself, where a mod's
	/// declaration of it places the window by its name; else null.
	/// </summary>
	public CGuiWindow? DockFor(string window) => _window?.PutsIn(window) == true ? _window : null;

	private CGuiTextBox? _energy;
	private CGuiTextBox? _metal;
	private CGuiTextBox? _rareMaterials;
	private CGuiTextBox? _crudeOil;
	private CGuiTextBox? _fuel;
	private CGuiTextBox? _supplies;
	private CGuiTextBox? _money;
	private CGuiTextBox? _ic;
	private CGuiTextBox? _date;
	private CGuiTextBox? _dissent;
	private CGuiTextBox? _nationalUnity;
	private CGuiTextBox? _diplomacy;
	private CGuiTextBox? _manpower;
	private CGuiTextBox? _leadership;
	private CGuiTextBox? _espionage;
	private CGuiTextBox? _countryName;
	private CGuiIcon? _flag;
	private CGuiButton? _speedIndicator;
	private CGuiButton? _pauseBar;
	private CCountry? _shown;

	/// <summary>The country the bar is about; none where nobody is played, and only the date and the clock are written.</summary>
	public CCountry? Player { get; set; }

	/// <summary>
	/// The country whose picture the bar takes, once, as it is made: the one played unless set after <see cref="Setup"/>.
	/// The session sets the country the game was entered with, which a <c>tag</c> does not change (<c>topbar.md</c>,
	/// section 1).
	/// </summary>
	public CCountryTag? SkinCountry { get; set; }

	/// <summary>Raised when the buttons that open the production and technology screens are pressed.</summary>
	public event System.Action? ProductionPressed;
	public event System.Action? TechnologyPressed;

	/// <summary>Raised when the button that opens the diplomacy screen is pressed.</summary>
	public event System.Action? DiplomacyPressed;

	/// <summary>Raised when the button that opens the politics screen is pressed.</summary>
	public event System.Action? PoliticsPressed;

	/// <summary>Raised when the button that opens the intelligence screen is pressed.</summary>
	public event System.Action? IntelligencePressed;
	public event System.Action? TheatresPressed;
	public event System.Action? StatisticsPressed;

	/// <summary>the Wiki's button pressed (<c>docs/mechanics/wiki.md</c>, section 5).</summary>
	public event System.Action? WikiPressed;

	/// <summary>The button a mod's interface may declare in the top bar's window for the Wiki.</summary>
	public const string WikiButtonName = "topbarbutton_openhoiwiki";

	/// <summary>The sound a click on the top bar's button of that name makes, or an empty string where it has none.</summary>
	public string ButtonSound(string name) => _window?.TryFindButton(name)?.ClickSound ?? "";

	/// <summary>
	/// In a game with no Wiki - a faithful one, or one whose rule to collect statistics is off - a mod's declared button
	/// put away, as a row of ours with nothing to do is (wiki.md, section 1); the engine adds none of its own.
	/// </summary>
	public void HideWikiButton()
	{
		if (DeclaredWikiButton() is { } declared)
		{
			declared.Visible = false;
		}
	}

	/// <summary>
	/// the Wiki's button: a mod's own where its interface declares <c>topbarbutton_openhoiwiki</c> in the top bar's
	/// window, bound as the bar's other buttons are; else, by this fork's choice (<c>docs/compatibility.md</c>, entry 41),
	/// one the engine adds itself, a serif W in the screen's top right corner in the look of the game's alert icons, the
	/// small square buttons under its top bar, and their size. Called once the bar is made.
	/// </summary>
	public void AddWikiButton(string label, string tooltip)
	{
		if (_window is null)
		{
			return;
		}
		if (DeclaredWikiButton() is { } declared)
		{
			Bind(declared, () => WikiPressed?.Invoke());
			// Its tooltip is the engine's, as every tooltip is a screen's own (tooltips.md): the same words as the engine's
			// button, telling of the Alt and a click (wiki.md, section 1).
			declared.Tooltip = () => new CTooltip { Text = tooltip };
			return;
		}
		// The engine's own, in the screen's top right corner: its letter the encyclopedia's serif W.
		var button = new Button
		{
			Name = "openhoiwiki_button",
			Text = label,
			TooltipText = tooltip,
			FocusMode = FocusModeEnum.None,
			MouseFilter = MouseFilterEnum.Stop,
		};
		if (GD.Load<FontFile>("res://fonts/EBGaramond-Variable.ttf") is { } serif)
		{
			button.AddThemeFontOverride("font", serif);
		}
		Vector2 size = DressWikiButton(button) ?? DressWikiButtonPlainly(button);
		button.SetAnchorsPreset(LayoutPreset.TopRight);
		button.OffsetLeft = -10 - size.X;
		button.OffsetRight = -10;
		button.OffsetTop = 8;
		button.OffsetBottom = 8 + size.Y;
		button.Pressed += () => WikiPressed?.Invoke();
		AddChild(button);
	}

	/// <summary>
	/// Ours: a window a mod declares in its own interface files, <c>openhoi_topbar</c>, laid over the top bar in this
	/// engine alone - where a mod puts what the original should not show, such as its Wiki key (<c>wiki.md</c>, section 1).
	/// </summary>
	public const string ExtraWindowName = "openhoi_topbar";

	private CGuiWindow? _extra;

	/// <summary>The Wiki key a mod declares: in the top bar's window, else in its <see cref="ExtraWindowName"/>.</summary>
	private CGuiButton? DeclaredWikiButton() => _window?.TryFindButton(WikiButtonName) ?? _extra?.TryFindButton(WikiButtonName);

	/// <summary>
	/// Ours: the screen open, by the name of its tab's button - the tab then marked chosen, for a mod's button look to show
	/// (<c>frontendlook.md</c>, section 6); the original marks none, and a look with no <c>chosen</c> shows nothing of it.
	/// </summary>
	public System.Func<string?>? OpenScreen { get; set; }

	private string? _chosenTab;

	private static readonly string[] ScreenTabs =
	{
		"topbarbutton_diplo", "topbarbutton_prod", "topbarbutton_tech", "topbarbutton_politics",
		"topbarbutton_intelligence", "topbarbutton_theatre",
	};

	private void MarkOpenScreen()
	{
		string? open = OpenScreen?.Invoke();
		if (open == _chosenTab || _window is null)
		{
			return;
		}
		_chosenTab = open;
		foreach (string name in ScreenTabs)
		{
			if (_window.FindButton(name) is { } tab)
			{
				tab.Chosen = name == open;
			}
		}
	}

	/// <summary>The sprite of the alert icons, the game's small square buttons under its top bar (<c>alerts.md</c>).</summary>
	private const string AlertSprite = "GFX_alerticons";

	/// <summary>
	/// The engine's Wiki button in the look of the game's alert icons: a frame of their strip with nothing on it
	/// (<see cref="CWikiButtonFace"/>), the size of one of them, drawn up, under the mouse and held down as the game's
	/// buttons are (<c>buttonstate.fx</c>), the W in the colour of their pictures and lightened and darkened with it by the
	/// same tenth. Its size, or null where the strip cannot be read.
	/// </summary>
	private Vector2? DressWikiButton(Button button)
	{
		if (_context.Sprites.Find(AlertSprite) is not { } sprite)
		{
			return null;
		}
		CWikiButtonFace? face;
		// The strip is read once for its face and let go: nothing keeps it.
		using (Image? strip = _context.Textures.LoadImage(sprite.TextureFile, sprite.File, sprite.TextureFileLine))
		{
			if (strip is null)
			{
				return null;
			}
			if (strip.IsCompressed())
			{
				strip.Decompress();
			}
			strip.Convert(Image.Format.Rgba8);
			face = CWikiButtonFace.From(strip.GetData(), strip.GetWidth(), strip.GetHeight(), sprite.FrameCount);
		}
		if (face is null)
		{
			return null;
		}
		ImageTexture faceTexture;
		using (Image faceImage = Image.CreateFromData(face.Width, face.Height, false, Image.Format.Rgba8, face.Pixels))
		{
			faceTexture = ImageTexture.CreateFromImage(faceImage);
		}
		ShaderMaterial material = _context.ButtonShader.Material(sprite);
		var frame = new TextureRect
		{
			Name = "Sprite",
			Texture = faceTexture,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale,
			MouseFilter = MouseFilterEnum.Ignore,
			ShowBehindParent = true,
			Material = material,
		};
		frame.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		button.AddChild(frame);
		var empty = new StyleBoxEmpty();
		foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed", "focus", "disabled" })
		{
			button.AddThemeStyleboxOverride(state, empty);
		}
		Color mark = face.Mark.ToGodot();
		Color lighter = new(Mathf.Min(mark.R + 0.1f, 1f), Mathf.Min(mark.G + 0.1f, 1f), Mathf.Min(mark.B + 0.1f, 1f));
		Color darker = new(Mathf.Max(mark.R - 0.1f, 0f), Mathf.Max(mark.G - 0.1f, 0f), Mathf.Max(mark.B - 0.1f, 0f));
		button.AddThemeColorOverride("font_color", mark);
		button.AddThemeColorOverride("font_hover_color", lighter);
		button.AddThemeColorOverride("font_pressed_color", darker);
		button.AddThemeColorOverride("font_hover_pressed_color", darker);
		button.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(face.Height * 0.62f));
		bool hovered = false, held = false;
		void Look() => _context.ButtonShader.Set(material, held && hovered ? EButtonLook.Down : hovered ? EButtonLook.Over : EButtonLook.Up);
		button.MouseEntered += () => { hovered = true; Look(); };
		button.MouseExited += () => { hovered = false; Look(); };
		button.ButtonDown += () => { held = true; Look(); };
		button.ButtonUp += () => { held = false; Look(); };
		return new Vector2(face.Width, face.Height);
	}

	/// <summary>
	/// The engine's Wiki button where the alert icons' strip cannot be read: a square in the look of the engine's own
	/// windows - olive, an amber edge.
	/// </summary>
	private static Vector2 DressWikiButtonPlainly(Button button)
	{
		var look = new StyleBoxFlat { BgColor = new Color(0.16f, 0.18f, 0.11f, 0.94f), BorderColor = new Color(0.89f, 0.64f, 0.15f, 0.95f) };
		look.SetBorderWidthAll(2);
		look.SetCornerRadiusAll(8);
		look.ShadowColor = new Color(0f, 0f, 0f, 0.45f);
		look.ShadowSize = 4;
		var hover = (StyleBoxFlat)look.Duplicate();
		hover.BgColor = new Color(0.30f, 0.34f, 0.20f, 0.96f);
		var pressed = (StyleBoxFlat)look.Duplicate();
		pressed.BgColor = new Color(0.66f, 0.46f, 0.10f, 0.96f);
		button.AddThemeStyleboxOverride("normal", look);
		button.AddThemeStyleboxOverride("hover", hover);
		button.AddThemeStyleboxOverride("pressed", pressed);
		button.AddThemeColorOverride("font_color", new Color(0.93f, 0.90f, 0.78f));
		button.AddThemeColorOverride("font_hover_color", new Color(1f, 0.86f, 0.45f));
		button.AddThemeFontSizeOverride("font_size", 30);
		return new Vector2(44, 44);
	}
	public event System.Action? StrategicWarfarePressed;

	/// <summary>Raised when the button that opens and shuts the outliner is pressed.</summary>
	public event System.Action? OutlinerPressed;

	/// <summary>Raised when <c>topbar_menubutton</c> is pressed, which opens and shuts the in-game menu (<c>ingamemenu.md</c>).</summary>
	public event System.Action? MenuPressed;

	private CGuiButton? _outlinerButton;

	/// <summary>
	/// The outliner's button as the outliner stands: frame 2 while it is open and 1 while it is shut, and hidden while a
	/// screen covers it (<c>docs/mechanics/outliner.md</c>, section 1).
	/// </summary>
	public void ShowOutliner(bool open, bool shown)
	{
		if (_outlinerButton is null)
		{
			return;
		}
		_outlinerButton.SetFrame(open ? 2 : 1);
		_outlinerButton.Visible = shown;
	}

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CGuiContext context, CSimulation simulation, CCountry? player)
	{
		_context = context;
		_simulation = simulation;
		Player = player;
		SkinCountry = player?.Tag;
	}

	public override void _Ready()
	{
		Name = "TopBar";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

		_window = CGuiWindow.Create(_context, "topbar");
		if (_window is null)
		{
			return;
		}
		AddChild(_window);
		if (_context.Types.FindWindow(ExtraWindowName) is not null)
		{
			_extra = CGuiWindow.Create(_context, ExtraWindowName);
			if (_extra is not null)
			{
				AddChild(_extra);
			}
		}

		_energy = _window.FindTextBox("energy_number");
		_metal = _window.FindTextBox("metal_number");
		_rareMaterials = _window.FindTextBox("raremat_number");
		_crudeOil = _window.FindTextBox("oil_number");
		_fuel = _window.FindTextBox("fuel_number");
		_supplies = _window.FindTextBox("supplies_number");
		_money = _window.FindTextBox("money_number");
		_ic = _window.FindTextBox("ic_number");
		_date = _window.FindTextBox("DateText");
		_dissent = _window.FindTextBox("dissent_number");
		_nationalUnity = _window.FindTextBox("national_unity_number");
		_diplomacy = _window.FindTextBox("diplomacy_number");
		_manpower = _window.FindTextBox("manpower_number");
		_leadership = _window.FindTextBox("leadership_number");
		_espionage = _window.FindTextBox("espionage_number");
		_countryName = _window.FindTextBox("CountryName");
		_flag = _window.FindIcon("player_flag");
		// An enhanced game's Alt and a click on the flag: the country's page (wiki.md, section 1).
		CWikiClicks.Mark(_flag, () => CWikiTargets.Country(_shown?.Tag));

		// The indicator and the bar behind the date share one handler in the original,
		// which is why clicking either stops and starts time.
		_speedIndicator = _window.FindButton("speed_indicator");
		_pauseBar = _window.FindButton("pause_bg");
		Bind(_speedIndicator, TogglePause);
		Bind(_pauseBar, TogglePause);
		Bind(_window.FindButton("button_speedup"), () => _simulation.Pace.ChangeSpeed(1));
		Bind(_window.FindButton("button_speeddown"), () => _simulation.Pace.ChangeSpeed(-1));

		Bind(_window.FindButton("topbarbutton_prod"), () => ProductionPressed?.Invoke());
		Bind(_window.FindButton("topbarbutton_tech"), () => TechnologyPressed?.Invoke());
		Bind(_window.FindButton("topbarbutton_diplo"), () => DiplomacyPressed?.Invoke());
		Bind(_window.FindButton("topbarbutton_politics"), () => PoliticsPressed?.Invoke());
		Bind(_window.FindButton("topbarbutton_intelligence"), () => IntelligencePressed?.Invoke());
		Bind(_window.FindButton("topbarbutton_theatre"), () => TheatresPressed?.Invoke());
		Bind(_window.FindButton("topbarbutton_statistics"), () => StatisticsPressed?.Invoke());
		Bind(_window.FindButton("swm_open"), () => StrategicWarfarePressed?.Invoke());
		_outlinerButton = _window.FindButton("topbar_outlinerbutton");
		Bind(_outlinerButton, () => OutlinerPressed?.Invoke());
		Bind(_window.FindButton("topbar_menubutton"), () => MenuPressed?.Invoke());

		ShowSkin();
		// The bar answers for its elements by name, as the original's does. With nobody played it is all there, its
		// figures and name empty - the file's own sample text would name Germany - and nothing said of them.
		if (Player is null)
		{
			foreach (CGuiTextBox? box in new[] { _energy, _metal, _rareMaterials, _crudeOil, _fuel, _supplies, _money, _ic,
				_dissent, _nationalUnity, _diplomacy, _manpower, _leadership, _espionage, _countryName })
			{
				Set(box, "");
			}
		}
		else
		{
			CCountry player = Player;
			foreach (string name in CTopBarTooltips.Elements())
			{
				if (_window.TryFindElement(name) is { } element)
				{
					element.Tooltip = () => CTopBarTooltips.For(_context.Localisation.Localise, _simulation.State, player, name);
				}
			}
		}

		Refresh();
	}

	/// <summary>
	/// Every frame, as the original does. A text box set to what it already shows does
	/// nothing, so only what changed is drawn again.
	/// </summary>
	private static readonly int FrameSection = Debug.CFrameSections.Register("top bar");

	public override void _Process(double delta)
	{
		var started = Debug.CFrameSections.Start();
		Refresh();
		MarkOpenScreen();
		Debug.CFrameSections.Stop(FrameSection, started);
	}

	private void Refresh()
	{
		if (_window is null)
		{
			return;
		}
		CGameState state = _simulation.State;
		Set(_date, CTopBarText.Date(state, _context.Localisation.Localise));
		CClock clock = _simulation.Clock;
		_speedIndicator?.SetFrame(CTopBarText.SpeedFrame(clock.Paused, clock.Speed, _speedIndicator.FrameCount, state.Rules.Enhanced));
		_pauseBar?.SetFrame(CTopBarText.PauseFrame(clock.Paused));

		if (Player is not { } country)
		{
			return;
		}
		Set(_energy, CTopBarText.Goods(state, country, EGoods.Energy));
		Set(_metal, CTopBarText.Goods(state, country, EGoods.Metal));
		Set(_rareMaterials, CTopBarText.Goods(state, country, EGoods.RareMaterials));
		Set(_crudeOil, CTopBarText.Goods(state, country, EGoods.CrudeOil));
		Set(_fuel, CTopBarText.Goods(state, country, EGoods.Fuel));
		Set(_supplies, CTopBarText.Goods(state, country, EGoods.Supplies));
		Set(_money, CTopBarText.Goods(state, country, EGoods.Money));
		Set(_ic, CTopBarText.Ic(state, country));
		Set(_dissent, CTopBarText.Dissent(state, country));
		Set(_nationalUnity, CTopBarText.NationalUnity(country));
		Set(_diplomacy, CTopBarText.Diplomacy(country));
		Set(_manpower, _context.HudLook.ShortManpower ? CTopBarText.ShortManpower(country.Manpower) : CTopBarText.Manpower(country));
		Set(_leadership, CTopBarText.OfficerRatio(country));
		Set(_espionage, CTopBarText.Spies(country));

		// The flag and the name only when the country changes.
		if (!ReferenceEquals(country, _shown))
		{
			_shown = country;
			_flag?.SetCountry(country);
			Set(_countryName, country.Name);
		}
	}

	/// <summary>
	/// The bar's picture is the country's own where the install has one - <c>gfx/interface/skins/topbar_TAG.dds</c> - and
	/// otherwise what its sprite names, set once as the game is entered (<c>docs/mechanics/topbar.md</c>, section 1) - by
	/// <see cref="SkinCountry"/>, so a bar made again for a <c>tag</c> keeps the first country's. The icon is asked for only
	/// where the file is there, as the original asks for it; one the window lacks is named in the log, where the original's
	/// would fail.
	/// </summary>
	private void ShowSkin()
	{
		if (SkinCountry is not { } tag)
		{
			return;
		}
		string file = CTopBarText.SkinFile(tag);
		if (!_context.Textures.Exists(file) || _window?.FindIcon(CTopBarText.SkinIcon) is not { } icon)
		{
			return;
		}
		if (_context.Textures.LoadFromGamePath(file) is { } skin)
		{
			icon.ShowPicture(skin);
		}
	}

	private void TogglePause()
	{
		_simulation.Pace.TogglePause();
	}

	private static void Set(CGuiTextBox? box, string text)
	{
		if (box is not null)
		{
			box.Text = text;
		}
	}

	private static void Bind(CGuiButton? button, System.Action handler)
	{
		if (button is not null)
		{
			button.Pressed += handler;
		}
	}
}
