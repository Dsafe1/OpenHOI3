using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using OpenHOI3.Content.Frontend;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Saves;
using OpenHOI3.Content.Settings;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.FrontEnd;

/// <summary>
/// The single-player lobby, <c>lobby.gui</c>'s <c>lobby</c>, as far as one start needs: the start's tab with its one row
/// and its shields, the saved games' tab whose row loads its save at once, a country chosen by a click on the map, the
/// chosen country's panel, Play and Back. The world it offers is the front end's. See <c>docs/mechanics/frontend.md</c>,
/// section 3; <c>reversing/findings/FINDINGS-frontend.md</c>, B.
/// </summary>
public partial class CLobby : Control
{
	public const string WindowName = "lobby";
	private const string BookmarkRowName = "bookmark_entry";
	private const string SaveRowName = "savegameentry";
	private const string ShieldName = "shield";
	private const string PortraitFolder = "gfx/pictures/portraits/";

	private CFrontEnd _frontEnd = null!;
	private CGuiContext _context = null!;
	private CGuiWindow? _window;
	private CGuiButton? _newGameTab;
	private CGuiButton? _savedGamesTab;
	private CGuiWindow? _bookmarks;
	private CGuiWindow? _saves;
	private CGuiWindow? _panel;
	private CGuiButton? _play;
	private Control _shields = null!;
	private readonly List<(string Path, CGuiButton Box)> _saveBoxes = new();
	private bool _savesShown;
	private bool _startChosen;
	private CCountryTag? _chosen;
	private CGuiButton? _victoryButton;
	private CVictorySelectWindow? _victorySelect;

	/// <summary>The countries the players in the lobby of a game between machines have chosen, the host's first, as its box last showed them.</summary>
	private IReadOnlyList<CCountryTag?> _players = Array.Empty<CCountryTag?>();

	/// <summary>Back pressed: the main menu again, a loaded save let go.</summary>
	public event Action? BackPressed;

	/// <summary>
	/// The lobby going, Play pressed: nothing in it answers the mouse from now, and its window's scene, where a mod draws it
	/// with one that has <c>openhoi_leaving(seconds)</c>, is told how long it has to go (<c>frontendlook.md</c>, section 3).
	/// </summary>
	public void Leaving(float seconds)
	{
		var still = new Control { Name = "Leaving", MouseFilter = MouseFilterEnum.Stop };
		still.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(still);
		_window?.Publish("leaving", "yes");
		if (_window?.Scene is { } scene && scene.HasMethod(LeavingMethod))
		{
			scene.Call(LeavingMethod, seconds);
		}
	}

	private static readonly StringName LeavingMethod = "openhoi_leaving";

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CFrontEnd frontEnd)
	{
		_frontEnd = frontEnd;
		_context = frontEnd.Gui;
	}

	private Func<string, string> Localise => _context.Localisation.Localise;

	private CGameState World => _frontEnd.World;

	public override void _Ready()
	{
		Name = "Lobby";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		Visible = false;
		_window = CGuiWindow.Create(_context, WindowName);
		if (_window is null)
		{
			return;
		}
		AddChild(_window);
		_shields = new Control { Name = "Shields", MouseFilter = MouseFilterEnum.Ignore };
		_shields.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(_shields);
		_shields.Resized += PlaceShields;

		_newGameTab = _window.TryFindButton("newgame_tab");
		_savedGamesTab = _window.TryFindButton("savedgame_tab");
		_bookmarks = _window.FindWindow("bookmarks");
		_saves = _window.FindWindow("save_games");
		_panel = _window.FindWindow("singleplayer");
		_play = _window.TryFindButton("play_button");
		// One start, no multiplayer: the chat's box and the players' window are not offered, and the scenarios' and the
		// custom games' tabs are shown greyed, saying why (frontend.md, section 3; docs/compatibility.md, entry 17).
		// The chat's box is hidden in a game of one and shown between machines (frontend.md, section 9): Enter sends the
		// line with the white space off its ends, an empty one doing nothing, and empties the box.
		_chatEdit = _window.FindTextBox("lobby_chat_edit");
		if (_chatEdit is not null)
		{
			_chatEdit.Visible = false;
			_chatEdit.MakeEditable();
			_chatEdit.Entered += () =>
			{
				if (_chatEdit.Editor is not { } editor)
				{
					return;
				}
				string typed = editor.Text.Trim();
				if (typed.Length > 0)
				{
					ChatTyped?.Invoke(typed);
					editor.Text = "";
				}
			};
		}
		foreach ((string tab, string why) in new[]
		{
			("scenario_tab", CLobbyText.ScenariosNotOffered), ("cgm_tab", CLobbyText.CustomGamesNotOffered),
		})
		{
			if (_window.TryFindButton(tab) is { } button)
			{
				button.Disabled = true;
				button.Tooltip = () => new CTooltip { Text = why };
			}
		}
		foreach (string hidden in new[] { "scenarios", "cgm_bookmarks" })
		{
			if (_window.FindWindow(hidden) is { } panel)
			{
				panel.Visible = false;
			}
		}
		_victoryButton = _window.TryFindButton(CVictoryWindowText.SelectButtonName);
		if (_victoryButton is not null)
		{
			_victorySelect = new CVictorySelectWindow();
			_victorySelect.Setup(_context);
			AddChild(_victorySelect);
			_victoryButton.Pressed += OpenVictoryConditions;
			_victoryButton.Tooltip = () => new CTooltip
			{
				Text = CVictoryWindowText.ButtonDisabledKey(World, ChosenCountry(), _frontEnd.SaveLoaded) is { } key ? Localise(key) : "",
			};
		}
		if (_newGameTab is not null)
		{
			_newGameTab.Pressed += ShowStartTab;
		}
		if (_savedGamesTab is not null)
		{
			_savedGamesTab.Pressed += ShowSavesTab;
		}
		MakeSaveFolderButton();
		if (_window.TryFindButton("back_button") is { } back)
		{
			// Not while a save is read: the read would come back to a lobby gone (frontend.md, section 9).
			back.Pressed += () =>
			{
				if (_loadingSave is null)
				{
					BackPressed?.Invoke();
				}
			};
		}
		if (_play is not null)
		{
			_play.Pressed += Play;
			// Between machines the first reason is too few players, though Play works with one, and then the first player
			// with no country or one of no land (frontend.md, section 9).
			_play.Tooltip = () => new CTooltip
			{
				Text = HotJoinMode ? (_chosen is null ? Localise("NOT_SELECT") : "")
					: CLobbyText.FewPlayers(Localise, _frontEnd.LobbyNet is not null, _players.Count)
						?? WhyNotPlayers() ?? WhyNot() ?? "",
			};
		}
		if (_panel?.TryFindButton("player_shield") is { } shield)
		{
			shield.Pressed += () => CentreOnCapital(_chosen);
		}
		MakeBookmarkRows();
	}

	/// <summary>
	/// The lobby shown on the Historical Start tab, the file's first bookmark chosen and no country, as the original opens it
	/// (<c>docs/mechanics/bookmarks.md</c>, section 2).
	/// </summary>
	public void Open()
	{
		Stay();
		Visible = true;
		_chosen = null;
		_frontEnd.LookAtStart();
		_window?.FindListBox("chatlog")?.Clear();
		// The chat as the original's opens: connected, the first bookmark chosen, the player joined (FINDINGS-frontend.md, B.1).
		Say(Localise("CONNECTED"));
		FillPlayers();
		_savesShown = false;
		if (_saveSearch is not null)
		{
			_saveSearch.Text = "";
		}
		SetTabs();
		ChooseBookmark(_frontEnd.Bookmarks.Count > 0 ? _frontEnd.Bookmarks[0] : null);
		Say(Interface.Text.CTextTemplate.Fill(Localise("PLR_CONNECT"), ("NAME", _frontEnd.PlayerName)));
	}

	/// <summary>The players' box's version written again, once the play checksum that ends it is worked out.</summary>
	public void ShowVersion()
	{
		if (_window?.FindWindow("multiplayer")?.FindTextBox("checksum") is { } version)
		{
			version.Text = _frontEnd.LobbyVersionLabel;
		}
	}

	/// <summary>
	/// The players' box, which the original shows in a game of one too: their count, the version, and a row for the player
	/// with their country's shield once one is chosen and the settings' name.
	/// </summary>
	private void FillPlayers()
	{
		if (_window?.FindWindow("multiplayer") is not { } players)
		{
			return;
		}
		if (players.FindTextBox("num_players") is { } count)
		{
			count.Text = Interface.Text.CTextTemplate.Fill(Localise("FE_NUM_PLAYERS"), ("NUM", "1"));
		}
		// Our name where the original writes its version, then its checksum's four letters, as on the main menu.
		if (players.FindTextBox("checksum") is { } version)
		{
			version.Text = _frontEnd.LobbyVersionLabel;
		}
		if (players.FindListBox("multiplayer_list") is not { } list)
		{
			return;
		}
		list.Clear();
		_playerRow = CGuiWindow.CreateEntry(_context, PlayerRowName);
		if (_playerRow is null)
		{
			return;
		}
		if (_playerRow.FindTextBox("name") is { } name)
		{
			name.Text = _frontEnd.PlayerName;
		}
		if (_playerRow.FindTextBox("save_progress") is { } progress)
		{
			progress.Text = "";
		}
		// The rebels' flag until a country is chosen, as the original draws a shield given none.
		if (CLobbyText.UnchosenShield(World) is { } none)
		{
			_playerRow.TryFindButton("player_shield")?.SetCountry(none);
		}
		list.Add(_playerRow);
	}

	private CGuiWindow? _playerRow;
	private const string PlayerRowName = "multiplayer_entry";

	/// <summary><c>yes</c> while the lobby goes back to the main menu (<see cref="Going"/>).</summary>
	private const string AwayFact = "away";

	/// <summary>Whether it is on its way back to the main menu: seen still, and pressed no more.</summary>
	private bool _going;

	/// <summary>
	/// The lobby on its way back to the main menu, before it is closed: its window told, so that its parts go by their own
	/// declaration while the menu comes over it, and nothing in it in the pointer's way.
	/// </summary>
	public void Going()
	{
		_going = true;
		MouseBehaviorRecursive = MouseBehaviorRecursiveEnum.Disabled;
		_victorySelect?.Shut();
		if (GoesByItself)
		{
			_window!.Publish(AwayFact, "yes");
		}
	}

	/// <summary>Whether the lobby's declaration has a word for being away: its parts go by themselves then.</summary>
	private bool GoesByItself => _window is { OwnSurface: not null } window && window.FactOf(AwayFact) is not null;

	/// <summary>How much of the main menu is over it on that way, 0 to 1: a lobby with no way of its own to go fades under it.</summary>
	public void Covered(float share)
	{
		if (_going && !GoesByItself)
		{
			Modulate = Modulate with { A = 1f - share };
		}
	}

	/// <summary>Come back to, or closed: as it is declared again.</summary>
	private void Stay()
	{
		_going = false;
		MouseBehaviorRecursive = MouseBehaviorRecursiveEnum.Inherited;
		Modulate = Modulate with { A = 1f };
		if (GoesByItself)
		{
			_window!.Publish(AwayFact, "no");
		}
	}

	public void Close()
	{
		Visible = false;
		Stay();
		ClearShields();
	}

	/// <summary>A click on the map, while the lobby is up: the owner of the province chosen, where it has one.</summary>
	public void ProvinceClicked(int province)
	{
		if (!Visible || _going || province <= 0 || province >= World.Provinces.Count || World.Province(province).Owner is not { } owner)
		{
			return;
		}
		Choose(owner);
	}

	public override void _Process(double delta)
	{
		if (!Visible)
		{
			return;
		}
		if (_play is not null)
		{
			// Play cannot be pressed while the victory conditions' window is up.
			// Between machines: never on a client, whose game the host starts; and on the host not while a player has
			// chosen no country or one of no land (docs/multiplayer.md, section 7).
			// A client joining a game that runs presses it to join as the country it has chosen (section 10).
			_play.Disabled = _loadingSave is not null || (HotJoinMode ? _chosen is null
				: WhyNot() is not null || _victorySelect is { IsOpen: true } || ClientMode || WhyNotPlayers() is not null);
		}
		if (_victoryButton is not null)
		{
			// On a client the victory conditions are the host's, as the options are: the button is not shown
			// (asked for; ours - the original leaves it to a client whose country leads a faction).
			_victoryButton.Visible = !ClientMode;
			_victoryButton.Disabled = ClientMode
				|| CVictoryWindowText.ButtonDisabledKey(World, ChosenCountry(), _frontEnd.SaveLoaded) is not null;
			if (_victoryButton.Disabled)
			{
				_victorySelect?.Shut();
			}
		}
	}

	private CCountry? ChosenCountry() => _chosen is { } tag ? World.Country(tag) : null;

	/// <summary>Raised when the panel is made again, which is whenever another country or none may have been chosen.</summary>
	public event Action? ChosenChanged;

	/// <summary>The provinces the chosen country owns.</summary>
	public IReadOnlyList<int> ChosenProvinces()
	{
		return _chosen is { } tag ? World.Provinces.Where(province => province.Owner == tag).Select(province => province.Id).ToList() : Array.Empty<int>();
	}

	private void OpenVictoryConditions()
	{
		if (_victorySelect is { IsOpen: false } window && ChosenCountry() is { } country)
		{
			window.Open(World, country);
		}
	}

	private string? WhyNot()
	{
		return CLobbyText.WhyNotPlay(Localise, World, _chosen is { } tag ? World.Country(tag) : null, _savesShown,
			_frontEnd.SaveLoaded, _startChosen);
	}

	/// <summary>Between machines, why a player's choice keeps the game from being started; null in a game of one.</summary>
	private string? WhyNotPlayers()
	{
		return _frontEnd.LobbyNet is null ? null : CLobbyText.WhyNotPlayers(Localise, World, _players);
	}

	private void Play()
	{
		if (HotJoinMode)
		{
			if (_chosen is { } asked)
			{
				JoinPressed?.Invoke(asked);
			}
			return;
		}
		if (WhyNot() is null && _chosen is { } chosen)
		{
			_frontEnd.Launch(chosen);
		}
	}

	/// <summary>
	/// The Historical Start tab: its list shown, frame 2 on its tab. A world from a save is let go for the defines' start
	/// date with no bookmark chosen, so Play waits for a row to be clicked, as the original's reset leaves it; otherwise the
	/// bookmark chosen stays (<c>docs/mechanics/bookmarks.md</c>, section 2).
	/// </summary>
	private void ShowStartTab()
	{
		// While a save is read the tabs wait, as its row and Play do: a world made now would be made on the Lua the read uses.
		if (_loadingSave is not null)
		{
			SetTabs();
			return;
		}
		_savesShown = false;
		SetTabs();
		if (!_frontEnd.SaveLoaded)
		{
			return;
		}
		_frontEnd.MakeWorld();
		_chosen = null;
		_startChosen = false;
		TickSave(null);
		LightRow(null);
		ClearShields();
		RefreshPanel();
	}

	/// <summary>The saved games' tab: its list made again, newest first, nothing ticked and nothing loaded.</summary>
	/// <summary>The Saved Games list shown, read again from the folders: after replays were taken in.</summary>
	public void ShowSavedGames() => ShowSavesTab();

	private void ShowSavesTab()
	{
		if (_loadingSave is not null)
		{
			SetTabs();
			return;
		}
		_savesShown = true;
		SetTabs();
		FillSaves();
	}

	private void SetTabs()
	{
		_newGameTab?.SetFrame(_savesShown ? 1 : 2);
		_savedGamesTab?.SetFrame(_savesShown ? 2 : 1);
		if (_bookmarks is not null)
		{
			_bookmarks.Visible = !_savesShown;
		}
		if (_saves is not null)
		{
			_saves.Visible = _savesShown;
		}
		if (_saveFolder is not null)
		{
			_saveFolder.Visible = _savesShown;
		}
	}

	private CGuiWindow? _saveFolder;

	/// <summary>
	/// A window that stands beside the lobby's put up: in the lobby's own, where its declaration places it (uilanguage.md, section
	/// 11.2), else in what holds it. Answers false where it is left to its holder.
	/// </summary>
	public bool TakesIn(CGuiWindow window)
	{
		if (_window is null || window.GuiType is not { } type || !_window.PutsIn(type.Name))
		{
			return false;
		}
		_window.AddChild(window);
		return true;
	}

	private void PutUp(CGuiWindow window)
	{
		if (!TakesIn(window))
		{
			AddChild(window);
		}
	}

	/// <summary>
	/// The mod's window with the button that opens the player's folder of saves, shown with the Saved Games tab - ours
	/// (<c>docs/mechanics/frontend.md</c>, section 3). With none declared there is none. The folder is made where it is
	/// not there yet, as a first save would make it.
	/// </summary>
	private void MakeSaveFolderButton()
	{
		if (_context.Types.FindWindow(CLobbyText.SaveFolderWindowName) is null
			|| CGuiWindow.Create(_context, CLobbyText.SaveFolderWindowName) is not { } window)
		{
			return;
		}
		_saveFolder = window;
		window.Visible = false;
		PutUp(window);
		// A box beside it, where the mod's window has one: what is typed narrows the list to the saves whose name holds it.
		if (window.TryFindElement(CLobbyText.SaveSearchName) is CGuiTextBox search)
		{
			_saveSearch = search;
			search.GivesUpKeyboard = true;
			search.Typed += ListSaves;
		}
		if (window.TryFindButton(CLobbyText.SaveFolderButtonName) is not { } button)
		{
			return;
		}
		button.SetText(CLobbyText.SaveFolderText(Localise));
		button.Tooltip = () => new CTooltip { Text = CLobbyText.SaveFolderTooltip(Localise, _frontEnd.SaveFolder) };
		button.Pressed += () =>
		{
			string folder = _frontEnd.SaveFolder;
			try
			{
				Directory.CreateDirectory(folder);
			}
			catch (Exception e) when (e is IOException or UnauthorizedAccessException)
			{
				OpenHOI3.Content.CDiagnostics.Warn($"The folder of saves {folder} could not be made: {e.Message}");
				return;
			}
			OS.ShellOpen(folder);
		};
	}

	/// <summary>
	/// A row of <c>bookmark_entry</c> for each historical bookmark, in the file's order: its picture, its name and its date
	/// (<c>reversing/findings/FINDINGS-frontend.md</c>, B.2). With no bookmark read, one row of the defines' start date alone,
	/// which is ours - the original's lobby would offer nothing to press.
	/// </summary>
	private void MakeBookmarkRows()
	{
		if (_bookmarks?.FindListBox("bookmarks_list") is not { } list)
		{
			return;
		}
		IReadOnlyList<CBookmark?> rows = _frontEnd.Bookmarks.Count > 0 ? _frontEnd.Bookmarks.ToList<CBookmark?>() : new CBookmark?[] { null };
		foreach (CBookmark? bookmark in rows)
		{
			if (CGuiWindow.CreateEntry(_context, BookmarkRowName) is not { } row)
			{
				return;
			}
			if (row.TryFindButton("bookmark") is { } button)
			{
				if (bookmark is not null)
				{
					button.SetSprite(bookmark.Icon);
				}
				button.Pressed += () => ChooseBookmark(bookmark);
				_bookmarkRows.Add((bookmark, button));
			}
			if (row.FindTextBox("title") is { } title)
			{
				title.Text = bookmark is null ? "" : Localise(bookmark.Name);
			}
			if (row.FindTextBox("date") is { } date)
			{
				date.Text = CLobbyText.Date(Localise, bookmark?.Hours ?? (long)World.StartDate.DayNumber * CGameState.HoursPerDay);
			}
			list.Add(row);
		}
	}

	/// <summary>Each bookmark's row with its button, in the list's order; a null bookmark is the start date's row.</summary>
	private readonly List<(CBookmark? Bookmark, CGuiButton Button)> _bookmarkRows = new();

	/// <summary>
	/// A bookmark chosen: the world made at its date - a save's let go - the save rows unticked, its row's frame 2, a shield
	/// for each of its countries, its name and description in the chat, and the year label (<c>docs/mechanics/bookmarks.md</c>,
	/// section 2; <c>reversing/findings/FINDINGS-frontend.md</c>, B.2). The country chosen stays chosen, where it still is one.
	/// </summary>
	private void ChooseBookmark(CBookmark? bookmark, bool byHost = false)
	{
		// On a client the start is the host's to choose: a click on a row does nothing.
		if (ClientMode && !byHost)
		{
			LightRow(_frontEnd.Bookmark);
			return;
		}
		// Nor while a save is read: the bookmark's world would be built on the Lua the read is using.
		if (_loadingSave is not null && !byHost)
		{
			LightRow(null);
			return;
		}
		bool fromSave = _frontEnd.SaveLoaded;
		if (bookmark is not null)
		{
			_frontEnd.ChooseBookmark(bookmark);
		}
		else if (fromSave)
		{
			_frontEnd.MakeWorld();
		}
		if (fromSave)
		{
			_chosen = null;
		}
		TickSave(null);
		_startChosen = true;
		LightRow(bookmark);
		MakeShields();
		// Its name in yellow and its description in the chat, each time it is chosen (FINDINGS-frontend.md, B.2).
		if (bookmark is not null)
		{
			Say("§Y" + Localise(bookmark.Name) + "§W");
			Say(Localise(bookmark.Description));
		}
		RefreshPanel();
	}

	/// <summary>The chosen bookmark's row at frame 2, every other at frame 1; with none chosen, every row at frame 1.</summary>
	private void LightRow(CBookmark? chosen)
	{
		foreach ((CBookmark? bookmark, CGuiButton button) in _bookmarkRows)
		{
			button.SetFrame(_startChosen && ReferenceEquals(bookmark, chosen) ? 2 : 1);
		}
	}

	/// <summary>
	/// A line of the chat log, <c>lobby_chat_text</c> rows of one line each: the text laid out by the original's text
	/// layout in the font of the row's <c>messagelogtext</c> and its width less 10, as the message log's rows are
	/// (<see cref="Interface.Text.CTextLayoutLineBreak"/>; <c>interface.md</c>, section 6), a row for each line, the log
	/// scrolled to its end. Each row is drawn alone, so a colour does not run on into the next.
	/// </summary>
	public void Say(string text)
	{
		if (_window?.FindListBox("chatlog") is not { } chat || _context.Types.FindWindow(ChatRowName) is not { } rowType)
		{
			return;
		}
		CGuiTextBoxType? boxType = null;
		foreach (CGuiType child in rowType.Children)
		{
			if (child is CGuiTextBoxType candidate && candidate.Name == ChatTextName)
			{
				boxType = candidate;
			}
		}
		Gfx.CGuiFont? font = boxType is null ? null : _context.Fonts.Find(boxType.Font);
		IEnumerable<string> lines = font is null || boxType is null ? text.Split('\n')
			: Interface.Text.CTextLayoutLineBreak.Break(font.Shown(text), 
				// A mod's lobby may give its chat less room than the files do.
				(chat.Surface is null || chat.Size.X <= 0f ? boxType.MaxWidth : Math.Min(boxType.MaxWidth, (int)chat.Size.X)) - ChatRoomShort,
				run => Interface.Text.CTextIcons.Measure(run, font.Width));
		foreach (string line in lines)
		{
			if (CGuiWindow.CreateEntry(_context, ChatRowName) is not { } row)
			{
				return;
			}
			if (row.IsDeclared)
			{
				// A mod's row wraps the line itself, as wide as its list gives it (the game's own chat does the same).
				if (row.FindTextBox(ChatTextName) is { } whole)
				{
					whole.Text = text;
				}
				chat.Add(row);
				break;
			}
			if (row.FindTextBox(ChatTextName) is { } box)
			{
				box.Text = line;
			}
			chat.Add(row);
		}
		chat.ShowLast();
	}

	private const string ChatRowName = "lobby_chat_text";
	private const string ChatTextName = "messagelogtext";

	/// <summary>How much narrower than the row's text box the chat is laid out [exe].</summary>
	private const int ChatRoomShort = 10;

	/// <summary>
	/// A shield of <c>lobby.gui</c>'s top-level <c>shield</c> for each of the start's countries, in the bookmark's order,
	/// centred on <c>shield_position</c> from the bottom middle and <c>shield_offset</c> apart.
	/// </summary>
	private const string ShieldIndex = "shield_index";
	private CGuiPoint _shieldAt;
	private CGuiPoint _shieldOffset;
	private int _shieldCount;

	/// <summary>
	/// Each shield's corner, before it turns about its middle: the row centred on the bottom middle's offset, measured on
	/// a screenshot of the original's lobby - the middle one's middle at x 960, every one's at y 845 - and
	/// placed again whenever the screen's size changes, as the window is made full screen or the interface's scale is
	/// set (until 2026-12-17 placed once, by the size the lobby opened at).
	/// </summary>
	private void PlaceShields()
	{
		Vector2 canvas = _shields.Size;
		float first = canvas.X / 2 + _shieldAt.X - _shieldOffset.X * _shieldCount / 2f;
		foreach (Node child in _shields.GetChildren())
		{
			if (child is Control shield && shield.HasMeta(ShieldIndex))
			{
				int i = shield.GetMeta(ShieldIndex).AsInt32();
				shield.Position = new Vector2(first + _shieldOffset.X * i, canvas.Y + _shieldAt.Y);
			}
		}
	}

	private void MakeShields()
	{
		ClearShields();
		// A declared lobby lays them out itself, where it has a place for them (uilanguage.md, section 11.4).
		bool placed = _window?.HasPlace(ShieldPlace) == true;
		if (_frontEnd.Bookmark is not { } start || _context.Types.Find(ShieldName) is not CGuiButtonType type)
		{
			return;
		}
		CGuiPoint at = _context.Types.FindPosition("shield_position")?.Position ?? default;
		CGuiPoint offset = _context.Types.FindPosition("shield_offset")?.Position ?? default;
		_shieldAt = at;
		_shieldOffset = offset;
		_shieldCount = start.Countries.Count;
		for (int i = 0; i < start.Countries.Count; i++)
		{
			if (World.Country(start.Countries[i]) is not { } country)
			{
				continue;
			}
			_majors.Add(country.Tag);
			// A mod's scene that shows the majors itself has the engine lay no shield of its own (frontendlook.md, section 10).
			if (!placed && _frontEnd.Look.Lobby is { Shields: false })
			{
				continue;
			}
			var shield = new CGuiButton();
			shield.Initialise(type, _context);
			shield.Name = "shield_" + country.Tag.Value;
			if (placed)
			{
				_window!.AddBeside(shield, ShieldPlace);
				_laid.Add((shield, country.Tag));
			}
			else
			{
				_shields.AddChild(shield);
			}
			shield.SetCountry(country);
			shield.SetMeta(ShieldIndex, i);
			CCountryTag tag = country.Tag;
			shield.Pressed += () =>
			{
				Choose(tag);
				CentreOnCapital(tag);
			};
			shield.Tooltip = () => new CTooltip
			{
				Text = Interface.Text.CTextTemplate.Fill(Localise("SHORTCUT_SHIELD"), ("TAG", country.Name)),
			};
		}
		PlaceShields();
		MarkChosen();
	}

	private const string ShieldPlace = "shield_position";

	/// <summary>The shields a declared lobby has in its own place, each with its country.</summary>
	private readonly List<(CGuiButton Shield, CCountryTag Tag)> _laid = new();

	/// <summary>The country chosen marked on its shield, for a declared lobby to show it by.</summary>
	private void MarkChosen()
	{
		foreach ((CGuiButton shield, CCountryTag tag) in _laid)
		{
			shield.Chosen = _chosen is { } chosen && chosen.Equals(tag);
		}
	}

	/// <summary>The start's major nations, as its shields offer them, in their order; empty with a save chosen.</summary>
	private readonly List<CCountryTag> _majors = new();

	/// <summary>
	/// For a mod's scene (<c>docs/mechanics/frontendlook.md</c>, section 10): the start's major nations the shields offer,
	/// in their order - each its <c>tag</c>, <c>name</c>, <c>flag</c>, the shield's <c>tip</c> and whether it is the one
	/// <c>chosen</c> - so a scene may show them itself where the mod has the engine lay none (<c>shields = no</c>).
	/// </summary>
	public Godot.Collections.Array Majors()
	{
		var majors = new Godot.Collections.Array();
		foreach (CCountryTag tag in _majors)
		{
			if (World.Country(tag) is not { } country)
			{
				continue;
			}
			var major = new Godot.Collections.Dictionary
			{
				["tag"] = tag.Value,
				["name"] = country.Name,
				["tip"] = Interface.Text.CTextTemplate.Fill(Localise("SHORTCUT_SHIELD"), ("TAG", country.Name)),
				["chosen"] = _chosen is { } chosen && chosen.Equals(tag),
			};
			if (_context.Shields.Flag(country) is { } flag)
			{
				major["flag"] = flag;
			}
			majors.Add(major);
		}
		return majors;
	}

	/// <summary>For a mod's scene: a major nation chosen by its tag, as a press of its shield chooses it, the map put over its capital.</summary>
	public void ChooseMajor(string tag)
	{
		foreach (CCountryTag major in _majors)
		{
			if (major.Value == tag)
			{
				Choose(major);
				CentreOnCapital(major);
				return;
			}
		}
	}

	private void ClearShields()
	{
		_majors.Clear();
		foreach ((CGuiButton shield, _) in _laid)
		{
			shield.GetParent()?.RemoveChild(shield);
			shield.QueueFree();
		}
		_laid.Clear();
		foreach (Node shield in _shields?.GetChildren() ?? new Godot.Collections.Array<Node>())
		{
			_shields!.RemoveChild(shield);
			shield.QueueFree();
		}
	}

	/// <summary>
	/// The player's folder of saves and the install's, newest first, read again, none ticked; then, in an enhanced game,
	/// each earlier version's folder the mod says it loads the saves of, newest first in each and each row marked - a
	/// name in two folders listed from both (<c>docs/mechanics/frontend.md</c>, section 3).
	/// </summary>
	private void FillSaves()
	{
		_tickedSave = null;
		List<string> folders = SaveFolders();
		_saveFiles = SavesOf(folders, compatible: null);
		foreach (CSaveCompatFolder compatible in CSaveCompat.Folders(_frontEnd.Directories))
		{
			_saveFiles.AddRange(SavesOf(new List<string> { compatible.Folder }, compatible));
		}
		ListSaves();
	}

	private static List<(string Text, string Path, CSaveCompatFolder? Compatible)> SavesOf(List<string> folders, CSaveCompatFolder? compatible) =>
		CSaveFiles.List(folders).Select(file => (Text: CSaveFiles.RowText(file), Path: CSaveFiles.Find(folders, file)))
			.Where(save => save.Path is not null).Select(save => (save.Text, save.Path!, compatible)).ToList();

	/// <summary>
	/// A row for each save of the folders as they were last read, or for those alone whose name holds what is typed in the
	/// mod's box. The first is made at once and the others, all alike, as they come near view, each save's header read then: a
	/// folder of hundreds of saves was read through before the list came up.
	/// </summary>
	private void ListSaves()
	{
		_saveBoxes.Clear();
		if (_saves?.FindListBox("save_games_list") is not { } list)
		{
			return;
		}
		list.Clear();
		string sought = _saveSearch?.Text.Trim() ?? "";
		List<(string Text, string Path, CSaveCompatFolder? Compatible)> shown = sought.Length == 0 ? _saveFiles
			: _saveFiles.Where(save => Interface.Text.CSearchMatch.Holds(save.Text, sought)).ToList();
		// For a mod's declared list to say that it holds nothing, and why (uilanguage.md, section 13.4).
		_window?.Publish("saves", shown.Count > 0 ? "some" : _saveFiles.Count > 0 ? "none_found" : "none");
		list.Fill(() =>
		{
			float height = 0f;
			foreach ((string text, string path, CSaveCompatFolder? compatible) in shown)
			{
				if (height > 0f)
				{
					list.AddLater(height, () => MakeSaveRow(text, path, compatible));
				}
				else if (MakeSaveRow(text, path, compatible) is { } first)
				{
					list.Add(first);
					height = first.Size.Y;
				}
			}
		});
	}

	/// <summary>The saves of the folders, newest first in each: what a row says of each, its file, and the earlier version's folder it is of.</summary>
	private List<(string Text, string Path, CSaveCompatFolder? Compatible)> _saveFiles = new();

	/// <summary>The save whose row is ticked: the one chosen last, from the time its row is pressed.</summary>
	private string? _tickedSave;

	/// <summary>The box a name is typed in to narrow the list, where a mod's window has one.</summary>
	private CGuiTextBox? _saveSearch;

	/// <summary>A row of the list, marked with the mod's window where its save is an earlier version's.</summary>
	private CGuiWindow? MakeSaveRow(string text, string path, CSaveCompatFolder? compatible)
	{
		if (CGuiWindow.CreateEntry(_context, SaveRowName) is not { } row || row.TryFindButton("save_game") is not { } box)
		{
			return null;
		}
		CSaveHeader header = CSaveHeader.Read(path);
		if (compatible is not null)
		{
			MarkCompatible(row, compatible, () => ChooseSave(path, header));
		}
		if (row.FindTextBox("title") is { } title)
		{
			title.Text = text;
		}
		if (row.FindTextBox("date") is { } date)
		{
			date.Text = header.Hours is { } hours ? CLobbyText.Date(Localise, hours) : "";
		}
		CGuiButton? shield = row.TryFindButton("shield");
		if (shield is not null)
		{
			if (header.Player is { } player && World.Country(player) is { } country)
			{
				shield.SetCountry(country);
			}
			else
			{
				shield.Visible = false;
			}
		}
		box.Checked = path == _tickedSave;
		box.Pressed += () => ChooseSave(path, header);
		if (shield is not null)
		{
			shield.Pressed += () => ChooseSave(path, header);
		}
		_saveBoxes.Add((path, box));
		return row;
	}

	/// <summary>
	/// The mod's mark laid in a row whose save is an earlier version's, its tooltip naming the version: the window
	/// <c>openhoi_lobby_save_compat</c> placed by its own position and orientation in the row, its <c>save_compat</c> an
	/// icon or a button - a button pressed choosing the row's save, as the row does. None where the mod declares none.
	/// </summary>
	private void MarkCompatible(CGuiWindow row, CSaveCompatFolder compatible, Action choose)
	{
		if (_context.Types.FindWindow(CLobbyText.SaveCompatWindowName) is null
			|| CGuiWindow.Create(_context, CLobbyText.SaveCompatWindowName) is not { } mark)
		{
			return;
		}
		row.AddChild(mark);
		Func<CTooltip> tooltip = () => new CTooltip { Text = CLobbyText.SaveCompatTooltip(Localise, compatible.UserDir) };
		if (mark.TryFindButton(CLobbyText.SaveCompatMarkName) is { } button)
		{
			button.Tooltip = tooltip;
			button.Pressed += choose;
		}
		else if (mark.TryFindIcon(CLobbyText.SaveCompatMarkName) is { } icon)
		{
			icon.Tooltip = tooltip;
		}
	}

	/// <summary>The row of one save ticked and no other's, those not made yet by <see cref="_tickedSave"/>; of none with null.</summary>
	private void TickSave(string? path)
	{
		_tickedSave = path;
		foreach ((string of, CGuiButton box) in _saveBoxes)
		{
			box.Checked = of == path;
		}
	}

	/// <summary>
	/// A save chosen: the start unchosen and its shields gone, the row ticked and the others not, the save loaded at once,
	/// and its player chosen and the map put over its capital.
	/// </summary>
	/// <summary>
	/// Ours: the save being read, while it is - for a mod's scene to show (<c>LoadingSave()</c>); every save's row, the shields
	/// and Play wait meanwhile.
	/// </summary>
	private string? _loadingSave;

	/// <summary>For a mod's scene: the name of the save being read, or empty while none is.</summary>
	public string LoadingSave() => _loadingSave is { } path ? System.IO.Path.GetFileNameWithoutExtension(path) : "";

	private async void ChooseSave(string path, CSaveHeader header)
	{
		// On a client the game is the host's to choose; and one save at a time.
		if (ClientMode || _loadingSave is not null)
		{
			TickSave(_loadingSave);
			return;
		}
		TickSave(path);
		_startChosen = false;
		LightRow(null);
		ClearShields();
		_chosen = null;
		// A game of one's chat says the save's lines as the original's does, its save being sent to every player of none
		// before it is loaded; between machines the host's chat says them, as the clients come to hold it (frontend.md,
		// section 9).
		bool alone = _frontEnd.LobbyNet is null;
		if (alone)
		{
			Say(Localise("TRANSERING_SAVE"));
		}
		_loadingSave = path;
		_window?.Publish("save_name", LoadingSave());
		_window?.Publish("save_loading", "yes");
		RefreshPanel();
		bool loaded;
		try
		{
			loaded = await _frontEnd.LoadSaveAsync(path);
		}
		finally
		{
			_loadingSave = null;
			if (IsInstanceValid(this))
			{
				_window?.Publish("save_loading", "no");
			}
		}
		if (!IsInstanceValid(this))
		{
			return;
		}
		if (!loaded)
		{
			TickSave(null);
			RefreshPanel();
			return;
		}
		if (alone)
		{
			Say(Localise("SAVE_TRANSFER_DONE"));
			Say(Localise("SAVE_LOADED"));
		}
		if (header.Player is { } player && World.Country(player) is not null)
		{
			Choose(player);
			CentreOnCapital(player);
		}
		RefreshPanel();
	}

	private void Choose(CCountryTag tag)
	{
		if (_loadingSave is not null)
		{
			return;
		}
		_chosen = tag;
		RefreshPanel();
	}

	/// <summary>
	/// Whether this lobby is a client's of a game between machines (docs/multiplayer.md, section 7): it shows the host's
	/// start, and of its own only the country its player chooses.
	/// </summary>
	public bool ClientMode
	{
		get => _clientMode;
		set
		{
			_clientMode = value;
			// A client's tabs are greyed: the start is the host's to choose (frontend.md, section 9).
			foreach (CGuiButton? tab in new[] { _newGameTab, _savedGamesTab })
			{
				if (tab is not null)
				{
					tab.Disabled = value;
				}
			}
		}
	}

	private bool _clientMode;
	private CGuiTextBox? _chatEdit;

	/// <summary>A line typed in the chat's box and sent with Enter, the white space off its ends.</summary>
	public event Action<string>? ChatTyped;

	/// <summary>A row's kick or ban button pressed, on the host: the player's name, and whether it was ban.</summary>
	public event Action<string, bool>? KickPressed;

	/// <summary>
	/// Whether this client's lobby is of a game that already runs (docs/multiplayer.md, section 10): its player chooses
	/// a country on the map and joins with Play, where in a host's lobby a click is the choice and Play is the host's.
	/// </summary>
	public bool HotJoinMode { get; set; }

	/// <summary>Play pressed in a lobby of a running game: the country to join as.</summary>
	public event Action<CCountryTag>? JoinPressed;

	/// <summary>The chat's box shown, between machines, or hidden, in a game of one.</summary>
	public void ShowChatEdit(bool shown)
	{
		if (_chatEdit is not null && _chatEdit.Visible != shown)
		{
			_chatEdit.Visible = shown;
		}
		// Whether it is a game between machines, for a mod's declared lobby to head itself by (uilanguage.md, section 13.4).
		_window?.Publish("between_machines", shown || HotJoinMode ? "yes" : "no");
	}

	/// <summary>The country chosen on the map, or none.</summary>
	public CCountryTag? Chosen => _chosen;

	/// <summary>The place of the bookmark chosen among the bookmarks; -1 with none, or with a save loaded.</summary>
	public int BookmarkIndex => _frontEnd.SaveLoaded || _frontEnd.Bookmark is not { } chosen ? -1
		: _frontEnd.Bookmarks.ToList().IndexOf(chosen);

	/// <summary>On a client: the bookmark the host has chosen, by its place.</summary>
	public void ShowHostBookmark(int index)
	{
		if (index >= 0 && index < _frontEnd.Bookmarks.Count && index != BookmarkIndex)
		{
			ChooseBookmark(_frontEnd.Bookmarks[index], byHost: true);
		}
	}

	/// <summary>
	/// On a client: a game the host sent to be looked at - the save it chose in its lobby, or the game that runs -
	/// loaded as the lobby's world, as a save's row loads one; no country is chosen by it, between machines
	/// (docs/multiplayer.md, section 11).
	/// </summary>
	public void ShowHostGame(string path)
	{
		_startChosen = false;
		LightRow(null);
		ClearShields();
		_chosen = null;
		_frontEnd.LoadSave(path);
		RefreshPanel();
	}

	/// <summary>
	/// The players' box of a game between machines: a row for each player, the host's first, with the shield of the
	/// country each has chosen, and their number.
	/// </summary>
	/// <param name="host">Whether this machine hosts: the rows of the others are then <c>multiplayer_entry_server</c>, with the kick and ban buttons.</param>
	public void ShowPlayers(IReadOnlyList<(string Name, CCountryTag? Country, bool Secondary)> players, bool host = false)
	{
		_players = players.Select(player => player.Country).ToList();
		if (_window?.FindWindow("multiplayer") is not { } box || box.FindListBox("multiplayer_list") is not { } list)
		{
			return;
		}
		if (box.FindTextBox("num_players") is { } count)
		{
			count.Text = Interface.Text.CTextTemplate.Fill(Localise("FE_NUM_PLAYERS"),
				("NUM", players.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)));
		}
		list.Clear();
		_playerRow = null;
		bool first = true;
		foreach ((string name, CCountryTag? tag, bool secondary) in players)
		{
			// The host's first row is its own; the others' rows on the host carry the kick and ban buttons.
			bool server = host && !first;
			first = false;
			CGuiWindow? made = (server ? CGuiWindow.CreateEntry(_context, "multiplayer_entry_server") : null)
				?? CGuiWindow.CreateEntry(_context, PlayerRowName);
			if (made is not { } row)
			{
				return;
			}
			if (server)
			{
				string kicked = name;
				if (row.TryFindButton("button_kick") is { } kick)
				{
					kick.Pressed += () => KickPressed?.Invoke(kicked, false);
					kick.Tooltip = () => new CTooltip { Text = Localise("TIP_KICK") };
				}
				if (row.TryFindButton("button_ban") is { } ban)
				{
					ban.Pressed += () => KickPressed?.Invoke(kicked, true);
					ban.Tooltip = () => new CTooltip { Text = Localise("TIP_BAN") };
				}
			}
			if (row.FindTextBox("name") is { } label)
			{
				// The name alone, then "name (Country)" once a country is chosen.
				label.Text = (tag is { } has && World.Country(has) is { } named ? name + " (" + named.Name + ")" : name)
					// Ours: an asterisk marks a player who shares the country and is not its primary (docs/multiplayer.md, section 8).
					+ (secondary ? " *" : "");
			}
			if (row.FindTextBox("save_progress") is { } progress)
			{
				progress.Text = "";
			}
			// The country chosen, or the rebels' flag while there is none.
			if ((tag is { } chosen ? World.Country(chosen) : CLobbyText.UnchosenShield(World)) is { } country)
			{
				row.TryFindButton("player_shield")?.SetCountry(country);
			}
			list.Add(row);
		}
	}

	private void CentreOnCapital(CCountryTag? tag)
	{
		if (tag is { } chosen && World.Country(chosen) is { Capital: > 0 } country)
		{
			_frontEnd.CentreOn(country.Capital);
		}
	}

	/// <summary>The year label, and the chosen country's panel - hidden with none chosen.</summary>
	private void RefreshPanel()
	{
		ChosenChanged?.Invoke();
		MarkChosen();
		string name = _frontEnd.SaveLoaded || !_startChosen ? Localise(CLobbyText.SavedGameKey)
				: _frontEnd.Bookmark is { } start ? Localise(start.Name) : "";
		_window?.Publish("start", name);
		if (_window?.FindTextBox("year_label") is { } year)
		{
			year.Text = CLobbyText.YearLabel(Localise, name, World.Date);
		}
		if (_panel is null)
		{
			return;
		}
		CCountry? country = _chosen is { } tag ? World.Country(tag) : null;
		_panel.Visible = country is not null;
		if (Portrait() is { } photo)
		{
			photo.Visible = country is not null;
		}
		if (country is null)
		{
			return;
		}
		_panel.TryFindButton("player_shield")?.SetCountry(country);
		_playerRow?.TryFindButton("player_shield")?.SetCountry(country);
		Set("selected_nation_label", country.Name);
		Set("selected_fog", CLobbyText.Government(Localise, country));
		Set("head_of_state", CLobbyText.HeadOfState(country));
		Set("wars_label", CLobbyText.Wars(Localise, World, country));
		if (_panel.TryFindIcon("icon_factions") is { } faction)
		{
			int frame = CDiplomacyScreenText.FactionFrame(World, country);
			faction.Visible = frame > 0;
			if (frame > 0)
			{
				faction.SetFrame(frame);
			}
		}
		if (Portrait() is { } portrait
			&& country.Government.TryGetValue(CLobbyText.HeadOfStatePost, out CMinister? head) && head.Picture.Length > 0)
		{
			string picture = PortraitFolder + head.Picture + ".tga";
			if (_context.Textures.Exists(picture) && _context.Textures.LoadFromGamePath(picture) is { } texture)
			{
				portrait.ShowPicture(texture);
			}
		}
	}

	/// <summary>The head of state's picture, which stands in the country panel.</summary>
	private Gui.CGuiIcon? Portrait()
	{
		return _panel?.TryFindIcon("photo_head_of_state") ?? _window?.TryFindIcon("photo_head_of_state");
	}

	private void Set(string name, string text)
	{
		if (_panel?.FindTextBox(name) is { } box)
		{
			box.Text = text;
		}
	}

	/// <summary>The player's folder of saves, then the install's, as the save dialog lists them.</summary>
	private List<string> SaveFolders()
	{
		return _frontEnd.Directories.UserAndLayerFolders(CSaveFiles.FolderFor(_frontEnd.Directories)).ToList();
	}
}
