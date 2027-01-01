using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Messages;
using OpenHOI3.Gfx;

namespace OpenHOI3.Gui;

/// <summary>
/// What a live element needs to build itself: the interface declarations, the sprites,
/// textures and fonts they name, and the string table. Passed down rather than reached
/// for globally, so that a game owns its own and a second can be loaded beside it.
/// </summary>
public sealed class CGuiContext
{
	public required CLocalisation Localisation { get; init; }

	public required CGuiTypes Types { get; init; }
	public required CSpriteTypes Sprites { get; init; }
	public required CTextureManager Textures { get; init; }
	public required CGuiFonts Fonts { get; init; }
	public required CShields Shields { get; init; }

	/// <summary>The message types of <c>interface/messagetypes.txt</c>: <c>docs/mechanics/messages.md</c>.</summary>
	public required CMessageTypes MessageTypes { get; init; }

	/// <summary>
	/// The player's own message settings, <c>messagetypes_custom.txt</c> in the player's folder of what is played - the
	/// base game's or a mod's (<see cref="CDirectorySettings.UserFolder"/>).
	/// </summary>
	public required string MessageTypesPath { get; init; }

	/// <summary>
	/// The edit box that has the keyboard: the last one clicked or given it, kept until another is - hiding it, Enter and
	/// Escape take nothing away, as the original's (<c>docs/mechanics/interface.md</c>, section 8).
	/// </summary>
	public CGuiTextBox? KeyboardFocus { get; set; }

	/// <summary>
	/// Whether something that is no element of these files is being typed into - a text box of a mod's own window
	/// (<c>docs/mechanics/modwindows.md</c>, section 7): the edit box that has the keyboard then takes no key, the
	/// original's rule of keeping it until another is given it knowing nothing of such a box. Null where there is none.
	/// </summary>
	public System.Func<bool>? TypingElsewhere { get; set; }

	/// <summary>
	/// Brings a dialog in front of every window, set by the game that is played (<see cref="Screens.CRaisedDialogs"/>); null
	/// where there is none, as on the main menu, and a dialog then comes in front of what stands beside it.
	/// </summary>
	public System.Action<CGuiWindow>? RaiseDialog { get; set; }

	/// <summary>
	/// The same for the cards of a deck of declared dialogs, by what holds each (<c>docs/mechanics/uilanguage.md</c>, section 11.8):
	/// the holder is a card's place in the interface's order, so it goes with its window.
	/// </summary>
	public System.Action<System.Collections.Generic.IReadOnlyList<Godot.Control>>? RaiseHolders { get; set; }

	/// <summary>
	/// Asks the player whether a whole deck of declared windows is to close, by its name and what holds its cards, the top one first
	/// (<c>docs/mechanics/uilanguage.md</c>, section 11.8), and closes what may be; set by the game (<see cref="Screens.CDeckCloser"/>).
	/// </summary>
	public System.Action<string, System.Collections.Generic.IReadOnlyList<Ui.IUiDeckHolder>>? CloseDeck { get; set; }

	/// <summary>The sound effects the screens built from these files play (<c>docs/mechanics/sound.md</c>); none in a tool.</summary>
	public Audio.CSoundEffects? Sounds { get; set; }

	/// <summary>The original's mouse cursors, one for the whole run, which a screen shows one of by number (cursors.md).</summary>
	public CGameCursors? Cursors
	{
		get => _cursors;
		set
		{
			_cursors = value;
			if (UiLanguage is { } language)
			{
				language.LookChanged -= TakeCursors;
				language.LookChanged += TakeCursors;
				TakeCursors();
			}
		}
	}

	private CGameCursors? _cursors;

	/// <summary>The cursors the theme in force names, taken anew with each switch (cursors.md, section 5).</summary>
	private void TakeCursors()
	{
		if (_cursors is { } cursors && GodotObject.IsInstanceValid(cursors) && UiLanguage is { } language)
		{
			cursors.Take(language.Look.Cursors);
		}
	}

	/// <summary>A country screen opened by its name, for a declared key (<c>open_screen</c>; uilanguage.md, section 13.5); set by the game.</summary>
	public Func<string, bool>? OpenScreen { get; set; }

	/// <summary>A country screen - a mod's own too - opened or shut by its name, as its tab does, for a declared key; set by the game.</summary>
	public Func<string, bool>? ToggleScreen { get; set; }

	/// <summary>Whether a country screen - a mod's own too - is open, by its name, for a declaration's <c>screen_open</c>; set by the game.</summary>
	public Func<string, bool>? ScreenOpen { get; set; }

	/// <summary>Whether a native page's window is up, by the page's name, for a declaration's <c>page_open</c>; set by the game.</summary>
	public Func<string, bool>? PageOpen { get; set; }

	/// <summary>A native page's window opened or shut by the page's name, for a declared key; set by the game.</summary>
	public Func<string, bool>? TogglePage { get; set; }

	/// <summary>The install's effect files as Godot shaders, a mod's over the install's (<c>docs/mechanics/shaders.md</c>).</summary>
	public required CEffectShaders Effects { get; init; }

	/// <summary>
	/// A mod's looks for the buttons drawn with a sprite, <c>interface/openhoi/buttons.txt</c> (<c>docs/mechanics/frontendlook.md</c>,
	/// section 6); none in a faithful game.
	/// </summary>
	public Content.Frontend.CButtonLooks ButtonLooks { get; init; } = Content.Frontend.CButtonLooks.None;

	private Content.Map.CMapLook? _mapLook;

	/// <summary>How an enhanced game's mod would have the map's surface drawn, under any theme of its declared interface.</summary>
	public Content.Map.CMapLooks MapLooks { get; init; } = Content.Map.CMapLooks.None;

	/// <summary>It under the theme now in force (<c>docs/mechanics/mapdraw.md</c>, section 9).</summary>
	public Content.Map.CMapLook MapLook => _mapLook ?? MapLooks.Plain;

	/// <summary>Another theme is in force and the map is drawn otherwise under it.</summary>
	public event Action? MapLookChanged;

	/// <summary>The map's look taken for the theme now in force; told only where it is another.</summary>
	private void TakeMapLook()
	{
		Content.Map.CMapLook look = MapLooks.For(UiLanguage?.Look.Themes ?? System.Array.Empty<string>());
		bool changed = !ReferenceEquals(look, MapLook);
		_mapLook = look;
		if (changed)
		{
			MapLookChanged?.Invoke();
		}
	}

	/// <summary>
	/// Manpower on every screen as the top bar has it, where the mod has that short and the theme now in force does not
	/// keep the original's figures (<c>docs/mechanics/topbar.md</c>, section 15).
	/// </summary>
	private void TakeManpower() =>
		Interface.Text.CManpowerText.Short = HudLook.ShortManpower && UiLanguage?.Look.ManpowerAsWritten != true;

	/// <summary>
	/// A mod's motions for its windows as they are shown and hidden, <c>interface/openhoi/windows.txt</c>
	/// (<c>docs/mechanics/frontendlook.md</c>, section 8); none in a faithful game.
	/// </summary>
	public Content.Frontend.CWindowMotions WindowMotions { get; init; } = Content.Frontend.CWindowMotions.None;

	/// <summary>
	/// A mod's windows declared in the interface language, <c>interface/openhoi/ui/**/*.ui</c>, in an enhanced game
	/// (<c>docs/mechanics/uilanguage.md</c>); null where no layer has the folder, and every window is built as declared.
	/// </summary>
	public Ui.CUiClient? UiLanguage { get; internal set; }

	/// <summary>Where windows are drawn on the screen, by their names, as their surfaces told (<see cref="TellDrawnAt"/>).</summary>
	public System.Collections.Generic.Dictionary<string, Rect2> DrawnAt { get; } = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>A window is drawn somewhere else: raised with its name, for the declared windows that stand by it.</summary>
	public event Action<string>? DrawnAtChanged;

	public void TellDrawnAt(string name, Rect2 rect)
	{
		if (DrawnAt.TryGetValue(name, out Rect2 known) && known.IsEqualApprox(rect))
		{
			return;
		}
		DrawnAt[name] = rect;
		DrawnAtChanged?.Invoke(name);
	}

	/// <summary>
	/// Where a declared window whose veil covers the screen is put up, over the whole interface but the tooltips
	/// (<see cref="CGuiWindow.PutUp"/>); set by the game, none on the main menu.
	/// </summary>
	public Godot.Control? OverAll { get; set; }

	/// <summary>A mod's choices for how the in-game interface writes its figures, <c>interface/openhoi/hud.txt</c>.</summary>
	public Content.Frontend.CHudLook HudLook { get; init; } = Content.Frontend.CHudLook.None;

	private CButtonShader? _buttonShader;

	/// <summary>What draws a button under the mouse, held down and switched off: <c>buttonstate.fx</c>.</summary>
	public CButtonShader ButtonShader => _buttonShader ??= new CButtonShader(Effects);

	private CProgressBars? _progressBars;

	/// <summary>What draws a progress bar: the effect its sprite names, <c>progress.fx</c>.</summary>
	public CProgressBars ProgressBars => _progressBars ??= new CProgressBars(Effects);

	private CTextIconTextures? _textIcons;

	/// <summary>The flags and counters a text draws in its line.</summary>
	public CTextIconTextures TextIcons => _textIcons ??= new CTextIconTextures(Textures, Sprites);

	/// <summary>
	/// A context with nothing of the install's in it but its files at hand: for the loading screen, which is up before any of it
	/// is read (<see cref="Ui.CUiEarly"/>). No window of the <c>.gui</c> files, no sprite, no font of theirs, no words.
	/// </summary>
	public static CGuiContext Early(CDirectorySettings directories)
	{
		var textures = new CTextureManager(directories);
		var effects = new CEffectShaders(directories);
		return new CGuiContext
		{
			MessageTypesPath = "",
			Localisation = new CLocalisation(),
			Types = CGuiTypes.Parse(""),
			Sprites = new CSpriteTypes(),
			Textures = textures,
			Fonts = CGuiFonts.None(directories),
			Shields = new CShields(textures, effects),
			MessageTypes = CMessageTypes.Read(Content.Clausewitz.ClausewitzParser.Parse("")),
			Effects = effects,
		};
	}

	public static CGuiContext Load(CDirectorySettings directories, CLocalisation localisation)
	{
		var textures = new CTextureManager(directories);
		var effects = new CEffectShaders(directories);
		// The engine's names for the effect files, by the player's settings (shaders.md, section 2).
		effects.SetDefines(Content.Shaders.CEngineDefines.For(Content.Rules.CRulesReader.IsEnhanced(directories),
			Content.Settings.CEnhancedSettingsFile.Read(Content.Settings.CEnhancedSettingsFile.DefaultPath(directories))));
		string messageTypesPath = System.IO.Path.Combine(directories.UserFolder, CMessageTypes.CustomFile);
		var context = new CGuiContext
		{
			MessageTypesPath = messageTypesPath,
			Localisation = localisation,
			Types = CGuiTypes.Load(directories),
			Sprites = CSpriteTypes.Load(directories),
			Textures = textures,
			Fonts = CGuiFonts.Load(directories),
			Shields = new CShields(textures, effects),
			// The player's choices over the install's, as the original reads them at every start (ingamemenu.md, section 5).
			MessageTypes = CMessageTypes.Load(directories, messageTypesPath),
			Effects = effects,
			// A mod's looks for the buttons of a sprite, in an enhanced game (frontendlook.md, section 6).
			ButtonLooks = Content.Frontend.CButtonLookReader.Read(directories),
			// And how it would have the map's surface drawn (mapdraw.md, section 9).
			MapLooks = Content.Map.CMapLookReader.Read(directories),
			// And how its windows come in and go out (frontendlook.md, section 8).
			WindowMotions = Content.Frontend.CWindowMotionReader.Read(directories),
			// And how its in-game interface writes its figures (topbar.md, section 15).
			HudLook = Content.Frontend.CHudLookReader.Read(directories),
		};
		textures.BuiltInStyles = context.Types.BuiltInStyles;
		textures.SpriteOf = context.Sprites.Find;
		// And the windows it declares in the interface language, checked against the .gui files and the
		// window_motions of the same windows (uilanguage.md, sections 6 and 20.1).
		context.UiLanguage = Ui.CUiClient.Load(directories, context);
		// The map as the player's theme has it, and taken anew with each switch.
		context.TakeMapLook();
		context.TakeManpower();
		if (context.UiLanguage is { } language)
		{
			language.LookChanged += context.TakeMapLook;
			language.LookChanged += context.TakeManpower;
		}
		// Which fonts are drawn from their own glyphs and which by a stand-in, into the run's log once (interface.md, section 6).
		context.Fonts.Report();
		// The Dear ImGui windows - the Wiki, a mod's pages, the AI debugger - read the game's text as its interface does.
		Screens.CImGuiText.UseChinese(context.Fonts.Chinese);
		return context;
	}
}
