using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using ImGuiGodot;
using ImGuiNET;
using OpenHOI3.Content.Windows;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.Screens;

/// <summary>
/// the Wiki, the in-game encyclopedia of the playthrough (<c>docs/mechanics/wiki.md</c>), drawn with Dear ImGui as
/// the mod window is: a browser's bar - back, forward, the player's country, an address box that takes an address
/// (<c>wiki://battle/2206</c>) or a name to search for, a button that copies the address to share, the text's size -
/// over tabs (<see cref="CWikiTab"/>), find in page, and the page, its title and text on the left and its infobox on
/// the right, its statistics a chapter at its end. What a page says is <see cref="CWiki"/>'s; it is made beside the
/// frames in the hours' place, the game held for it (<see cref="TakeMaking"/>) - a page of the mods' own at once while
/// no hours run (<see cref="Setup"/>'s gameBusy) - kept among the last few made, and drawn every frame. A button on the
/// top bar shows and hides it, and an Alt and a click on something in the game opens its page (<c>CSession</c>).
/// </summary>
public sealed partial class CWikiWindow : Node
{
	private Func<bool> _gameBusy = null!;
	private CSimulation _simulation = null!;
	/// <summary>The country played, or empty in a game watched.</summary>
	private string _player = "";
	private CWiki _wiki = null!;
	private Func<string, Texture2D?> _texture = _ => null;

	private bool _shown;
	private string _address = "";
	private List<(CWikiAddress Address, string Name, string Kind)> _found = new();
	private CWikiAddress? _go;
	private int _id;
	private int _mapWanted;

	/// <summary>The tabs, in the bar's order, and which is shown; a tab to be chosen in the bar once it is drawn.</summary>
	private readonly List<CWikiTab> _tabs = new();
	private int _active;
	private int _nextTab;
	private CWikiTab? _selectTab;
	private CWikiTab Tab => _tabs[_active];

	/// <summary>A link opened in a tab of its own - Ctrl and a click, or the middle button - with its words; brought to the front with Shift too.</summary>
	private (CWikiAddress Address, string Text, bool Front)? _goNew;

	/// <summary>
	/// The pages made last, the newest first, each with the day it was made on, null where an address names none: eight
	/// a tab, and eight for the previews of links. A page made today is shown again at once - a step back, a tab, a
	/// preview - and not made again; one made on another day is.
	/// </summary>
	private readonly List<(CWikiAddress Address, int Day, CWikiPage? Page)> _built = new();
	private const int BuiltPerTab = 8;
	/// <summary>The game's day as last read while no hours ran: what the pages kept are of.</summary>
	private int _today = -1;

	/// <summary>Centres the map on a province: the session's map, given when the window is made.</summary>
	public Action<int>? ShowOnMap { get; set; }

	/// <summary>The player's folder, below which the bar's "Save" writes (<see cref="CWikiExport"/>).</summary>
	public string UserFolder { get; set; } = "";

	/// <summary>
	/// Whether the console or the chat is open: the keys are theirs then - the console's history and caret, the chat's -
	/// though the Wiki was clicked last. The session's, given when the window is made.
	/// </summary>
	public Func<bool> KeysElsewhere { get; set; } = () => false;

	private CWikiExport? _export;
	private CWikiExport Export => _export ??= new CWikiExport(this, _wiki.Words, _texture, () => _map, () => UserFolder, Toast) { TalkOf = TalkOfPage, ShareItems = DrawShareItems };

	/// <summary>The game's day a tab's page was made on, as a date: what a saved page is dated and named by.</summary>
	private static CDate MadeOn(CWikiTab tab) => CDate.FromDayNumber(Math.Max(0, tab.Day));

	/// <summary>The page being drawn, by whose address what is open on it is kept.</summary>
	private CWikiPage? _drawing;

	/// <summary>Where the floating infobox ends (the page's own y), and the body's width beside it and below it.</summary>
	private float _floatBottom, _narrowWidth, _fullWidth;

	/// <summary>Where the last runs drawn ended - the x after the last word, and its line's top - and whether words in them that are no link were clicked.</summary>
	private float _endX, _endY;
	private bool _plainClicked;

	/// <summary>A word of the bar's that goes after a while - "Copied ..." - and when it was said.</summary>
	private string _toast = "";
	private ulong _toastAt;

	/// <summary>The search's list under the address box: the row chosen with the arrows, whether the box or the list has the mouse or the keys, and where the list goes.</summary>
	private int _foundIndex = -1;
	private bool _searching, _overFound;
	private Vec2 _foundAt;
	private float _foundWidth;

	/// <summary>What is measured once a page - and again at another text size - by part: a table's figure columns' widths, its body rows, a sorted order, a cell's text, a run's words.</summary>
	private ConditionalWeakTable<CWikiTable, float[]> _widths = new();
	private readonly ConditionalWeakTable<CWikiTable, int[]> _bodies = new();
	private readonly ConditionalWeakTable<CWikiTable, Tuple<int, bool, int[]>> _orders = new();
	private readonly ConditionalWeakTable<List<CWikiRun>, string> _cellTexts = new();
	private readonly ConditionalWeakTable<CWikiRun, string[][]> _words = new();
	private readonly ConditionalWeakTable<object, List<CWikiRun>> _plainTexts = new();

	/// <summary>The map a page's small maps are painted from, and each frame's picture, painted once and kept with its page.</summary>
	private OpenHOI3.Content.Map.CMap? _map;
	private readonly ConditionalWeakTable<CWikiMapFrame, ImageTexture> _mapPictures = new();
	/// <summary>The renderer of a page's maps that are scenes, and the mode they are shown in, for as long as the window lasts.</summary>
	private CWikiMapRenderer? _mapRenderer;
	// Mixed first: the holders' colours read at once, the page's roles laid over them (wiki.md, section 5a).
	private EWikiMapMode _mapMode = EWikiMapMode.Mixed;
	/// <summary>A small map's picture in pixels, 3:2: about twice its width at the normal text size, so it stays sharp when larger.</summary>
	private const int MapPictureWidth = 960, MapPictureHeight = 640;
	/// <summary>The parts of a page that open and shut, numbered (<see cref="CWikiFind.Parts"/>).</summary>
	private readonly ConditionalWeakTable<CWikiPage, Dictionary<object, int>> _parts = new();

	/// <summary>The keys the window takes from the game while it has them: Ctrl+F, Ctrl+W, Home, End, Escape over the find bar.</summary>
	private bool _hasKeys, _clickedOutside;
	private bool _keyFind, _keyClose, _keyNewTab, _keyHome, _keyEnd, _keyEscape;

	/// <summary>Find in page: whether the bar is shown, what it finds, the places found on the page shown and the one gone to.</summary>
	private bool _finding, _findFocus, _findSelectAll;
	private string _findText = "";
	private List<CWikiFindMatch> _matches = new();
	private Dictionary<(object Holder, EWikiFindIn In), List<int>> _matchesAt = new();
	private int _match = -1;
	private CWikiPage? _matchedPage;
	/// <summary>Whether the page is to scroll to the place gone to once it is drawn, and where that place was drawn this frame.</summary>
	private bool _findScroll;
	private int _findScrollFrames;
	private float? _matchY;

	/// <summary>Where the place gone to stood the frame before, while the page is scrolled to it: it is followed until it stands still.</summary>
	private float? _findSettle;
	/// <summary>The page's top, on the screen, as the frame began: what a place drawn is measured down the page from.</summary>
	private float _pageScreenTop;

	/// <summary>The link under the mouse this frame and the last, and since when it has been: its preview shows after half a second.</summary>
	private (CWikiAddress Address, string Text)? _hoverNow, _hoverLast;
	private ulong _hoverSince;
	private const ulong PreviewAfterMs = 500;

	/// <summary>How deep in folds the blocks drawn are: a fold inside another is drawn a step in.</summary>
	private int _foldDepth;

	/// <summary>The steps of the developer's <c>--wikitry=</c>, played one at a time once the page is drawn; a preview it holds open.</summary>
	private readonly Queue<string> _try = new();
	private int _tryWait;
	private CWikiAddress? _forcedPreview;
	private bool _forcedTabTip;
	private int _perfFrames;
	private double _perfMost, _perfSum;

	private static readonly Vec4 Amber = new(0.886f, 0.635f, 0.149f, 1f);
	private static readonly Vec4 LinkColour = new(0.60f, 0.76f, 1f, 1f);
	private static readonly Vec4 Muted = new(0.62f, 0.64f, 0.52f, 1f);
	/// <summary>A place found, and the one gone to, as the draw list takes them: amber, faint and strong.</summary>
	private const uint FoundInk = 0x5526A2E2u, CurrentInk = 0xB026A2E2u;
	/// <summary>How far a fold inside another is drawn in, at the normal text size.</summary>
	private const float FoldIndent = 16f;

	// Text is drawn as it is, never as a format: ImGui.NET hands the string of TextColored, TextDisabled, TextWrapped
	// and SetTooltip on as printf's format, and a page's text, a mod's localisation or what is typed in the address box
	// may hold a %. Every text of the window's goes through these four, which draw it with TextUnformatted; the window
	// calls none of those four functions itself (wiki.md, section 5).

	/// <summary>Text in a colour of its own.</summary>
	private static void Coloured(Vec4 colour, string text)
	{
		ImGui.PushStyleColor(ImGuiCol.Text, colour);
		ImGui.TextUnformatted(text);
		ImGui.PopStyleColor();
	}

	/// <summary>Text in the style's disabled colour.</summary>
	private static void Disabled(string text) => Coloured(ImGui.GetStyle().Colors[(int)ImGuiCol.TextDisabled], text);

	/// <summary>Text wrapped at a position in the window, or at its content region's right edge where none is given.</summary>
	private static void Wrapped(string text, float wrapAt = 0f)
	{
		ImGui.PushTextWrapPos(wrapAt);
		ImGui.TextUnformatted(text);
		ImGui.PopTextWrapPos();
	}

	/// <summary>A tooltip of one text, for the item just drawn.</summary>
	private static void Tooltip(string text)
	{
		if (ImGui.BeginTooltip())
		{
			ImGui.TextUnformatted(text);
			ImGui.EndTooltip();
		}
	}

	/// <summary>The mods' pages and articles the Wiki shows as its own (<c>docs/mechanics/wiki.md</c>, section 6).</summary>
	private Func<IModPages?> _modPages = () => null;
	/// <summary>The same, only where the screens' Lua state is already made: never makes it.</summary>
	private Func<IModPages?> _madeModPages = () => null;

	/// <summary>The canvas a mod's page draws on here, as in the mod's window; its settings are that window's, where there is one.</summary>
	private readonly CImGuiCanvas _canvas = new();

	/// <summary>Which mod page last gathered, and when: it gathers every two seconds while shown, never while hours run.</summary>
	private string? _modGathered;
	private ulong _modCollectedAt;
	private const double ModCollectEvery = 2.0;

	/// <summary>The text size against the normal one: what the window's own measures - the infobox's width, a flag's - grow by.</summary>
	private static float Em => _cardEm ?? CImGuiTypeface.WikiSizes[CImGuiTypeface.WikiSize] / 16f;

	/// <summary>
	/// The mods' pages and articles - the pages made when first asked, and as they stand, which a frame's poll asks without
	/// making the Lua state - and the mod window's settings a page may read and set.
	/// </summary>
	public void SetMods(Func<IModPages?> pages, Func<IModPages?> madePages, Func<IModWiki?> wiki, Func<string, string>? setting, Action<string, string>? setSetting)
	{
		_modPages = pages;
		_madeModPages = madePages;
		_wiki.ModPages = pages;
		_wiki.ModWiki = wiki;
		_canvas.Setting = setting;
		_canvas.SetSetting = setSetting;
	}

	/// <summary>The map, which a page's small maps are framed and painted from: none drawn without it. It never changes, so it is read while hours run.</summary>
	public void SetMap(OpenHOI3.Content.Map.CMap map)
	{
		_map = map;
		_wiki.Map = map;
		// The maps of scenes are drawn through the map's own surface where there is one, else flat from its provinces
		// (wiki.md, section 5a).
		_mapRenderer?.QueueFree();
		_mapRenderer = new CWikiMapRenderer
		{
			Map = map,
			Surface = () => MapSurface?.Invoke(),
			Counters = () => MapCounters?.Invoke(),
			Picture = name => _texture(name),
		};
		AddChild(_mapRenderer);
	}

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(Func<string, string> localise, Func<bool> gameBusy, CSimulation simulation, string player, Func<string, Texture2D?> texture)
	{
		_gameBusy = gameBusy;
		_simulation = simulation;
		_player = player;
		_wiki = new CWiki(localise);
		_videoLocalise = localise;
		_texture = texture;
		_canvas.Texture = texture;
		_tabs.Add(new CWikiTab(_nextTab++, CWiki.Home));
		_address = Tab.Current.ToString();
	}

	public override void _Ready()
	{
		Name = "Wiki";
		ProcessMode = ProcessModeEnum.Always;
		// The library's typeface and look as the mod window sets them, where no mod window does - a game enhanced by the
		// save it was loaded from and not by its folders has none.
		CImGuiTypeface.Ensure();
		CImGuiTypeface.WikiSizeChanged += Remeasure;
		if (GetParent()?.GetChildren().OfType<CModWindows>().Any() != true)
		{
			CModWindows.ArmyGreen();
		}
		// A developer's steps, for a picture of what the mouse and the keys do here, which --click= cannot reach.
		foreach (string argument in OS.GetCmdlineUserArgs())
		{
			if (argument.StartsWith("--wikitry=", StringComparison.Ordinal))
			{
				foreach (string step in argument["--wikitry=".Length..].Split(';', StringSplitOptions.RemoveEmptyEntries))
				{
					_try.Enqueue(step);
				}
			}
		}
	}

	public override void _ExitTree() => CImGuiTypeface.WikiSizeChanged -= Remeasure;

	/// <summary>What was measured in the fonts of another size, measured again.</summary>
	private void Remeasure()
	{
		_widths = new();
		_cellWidths = new();
		_rowHeights = new();
	}

	public bool IsShown => _shown;

	/// <summary>
	/// Whether the window is shown and its tab's page is still to be made, a map on it still to be drawn, or a step of
	/// <c>--wikitry=</c> still to be played: a picture of it waits (<c>--screenshot=</c>).
	/// </summary>
	public bool PageWaits => _shown && _tabs.Count > 0 && (Tab.Stale || _mapRenderer?.Waits == true || _try.Count > 0) || HoldsClock;

	/// <summary>Whether its address box or its find box is being typed into: the keys are then its own.</summary>
	public bool IsTyping => _shown && ImGui.GetIO().WantTextInput;

	public void Toggle()
	{
		_shown = !_shown;
		if (_shown)
		{
			Load(Tab);
		}
	}

	/// <summary>The window shown at an address: a link from elsewhere, or a run a script drives.</summary>
	public void Show(CWikiAddress address)
	{
		_shown = true;
		Navigate(address, remember: true);
	}

	/// <summary>How far down the page is to be shown once it is drawn - a developer's switch, for a picture.</summary>
	public void ScrollTo(float down) => Tab.ScrollWanted = down;

	private void Navigate(CWikiAddress address, bool remember)
	{
		CWikiTab tab = Tab;
		if (remember && !address.Equals(tab.Current))
		{
			tab.Back.Push((tab.Current, tab.Scroll));
			tab.Forward.Clear();
		}
		tab.Current = address;
		tab.Named = "";
		_address = address.ToString();
		_found.Clear();
		Load(tab);
		// A new page opens at its top, not where the last one was left.
		tab.ScrollWanted = 0;
	}

	/// <summary>A tab's page from those kept, where it was made today; else it is to be made, and the page before is drawn until it is.</summary>
	private void Load(CWikiTab tab)
	{
		if (Kept(tab.Current, out CWikiPage? page))
		{
			SetPage(tab, page);
		}
		else
		{
			tab.Want();
		}
	}

	private void SetPage(CWikiTab tab, CWikiPage? page)
	{
		tab.Page = page;
		// Kept or made, a page set is made today.
		tab.Day = _today;
		tab.Stale = false;
		tab.DrawnFrames = 0;
		tab.HeadingY.Clear();
		tab.Message = page is null
			? _wiki.Words.Text("WIKI_NO_PAGE", "There is no page at $ADDRESS$.", ("ADDRESS", tab.Current.ToString()))
			: "";
	}

	/// <summary>A page kept, made today, newest first after it is asked for; false where none is.</summary>
	private bool Kept(CWikiAddress address, out CWikiPage? page)
	{
		for (int i = 0; i < _built.Count; i++)
		{
			if (_built[i].Address.Equals(address) && _built[i].Day == _today && !_previewOnly.Contains(address))
			{
				var kept = _built[i];
				_built.RemoveAt(i);
				_built.Insert(0, kept);
				page = kept.Page;
				return true;
			}
		}
		page = null;
		return false;
	}

	/// <summary>A page made at once, on the frame's thread, and kept: only while the game runs no hours - a page of the mods' own (<see cref="CWiki.MadeBeside"/>).</summary>
	private CWikiPage? Build(CWikiAddress address)
	{
		CWikiPage? page = _wiki.Page(_simulation.State, address, _player);
		Keep(address, _today, page);
		return page;
	}

	/// <summary>A page made kept, the newest first, among the last so many.</summary>
	private void Keep(CWikiAddress address, int day, CWikiPage? page)
	{
		_built.RemoveAll(b => b.Address.Equals(address));
		_failures.Remove(address);
		_previewOnly.Remove(address);
		_built.Insert(0, (address, day, page));
		int most = BuiltPerTab * (_tabs.Count + 1);
		if (_built.Count > most)
		{
			_built.RemoveRange(most, _built.Count - most);
		}
	}

	/// <summary>Whether a page made today is kept, without putting it first.</summary>
	private bool Has(CWikiAddress address) => _built.Any(b => b.Address.Equals(address) && b.Day == _today) && !_previewOnly.Contains(address);

	/// <summary>
	/// The pages kept that were made for a link's preview alone, without the stories told on them (<see cref="CWikiMaking.Preview"/>):
	/// a preview shows them, a tab does not - it has its page made whole.
	/// </summary>
	private readonly HashSet<CWikiAddress> _previewOnly = new();

	/// <summary>A page kept today for a preview: one made whole, or made for a preview alone.</summary>
	private bool KeptForPreview(CWikiAddress address, out CWikiPage? page)
	{
		if (Kept(address, out page))
		{
			return true;
		}
		foreach (var b in _built)
		{
			if (b.Address.Equals(address) && b.Day == _today)
			{
				page = b.Page;
				return true;
			}
		}
		return false;
	}

	/// <summary>Why the page at an address could not be made today, or null where it was not tried or was made.</summary>
	private string? Failure(CWikiAddress address) =>
		_failures.TryGetValue(address, out var failed) && failed.Day == _today ? failed.Why : null;

	// ---- Pages made beside the frame (docs/mechanics/wiki.md, section 5) -----------------------------------------------

	/// <summary>The pages that could not be made, by address, each with the day it was tried on and why: not tried again that day but on Refresh.</summary>
	private readonly Dictionary<CWikiAddress, (int Day, string Why)> _failures = new();

	/// <summary>Which page is made beside the frame next, and whether one made is still wanted.</summary>
	private readonly CWikiMakingQueue _queue = new();

	/// <summary>The page being made beside the frame, and the day it is of; null with none.</summary>
	private CWikiMaking? _making;
	private int _makingDay;

	/// <summary>The link whose preview waits for its page this frame: a page wanted after the tab's.</summary>
	private CWikiAddress? _previewWanted;

	/// <summary>Whether a search typed while the game was held waits to be run once it is not.</summary>
	private bool _searchOwed;

	/// <summary>Whether the address box was clicked into while the game was held, its search's index still to be made afresh.</summary>
	private bool _warmOwed;

	/// <summary>Whether a step of the record's warming runs beside the frame (<see cref="TakeWarming"/>), and what it threw.</summary>
	private bool _warming;
	private string? _warmingFailure;

	/// <summary>
	/// With no page to make: a step of making the record's indexes ahead of the pages (<see cref="CWiki.Warm"/>), as the
	/// reader the session runs beside the frames in the hours' place, the game held for it as for a page - only while the
	/// window is shown and the clock stopped, so that the first page after the hours played costs what one made warm does.
	/// Shown and stopped only: a hidden window's warming would hold the game, the interface with it, just as the player
	/// stops the clock to give orders; and with the clock running the record grows each hour and what was made is thrown
	/// away. Null with none to make.
	/// </summary>
	private Action? TakeWarming()
	{
		if (!_shown || HoldsClock || !_simulation.Pace.Paused || !_wiki.WarmWanted(_simulation.State))
		{
			return null;
		}
		_warming = true;
		CWiki wiki = _wiki;
		CGameState state = _simulation.State;
		return () =>
		{
			try
			{
				wiki.Warm(state);
			}
			catch (Exception failed)
			{
				_warmingFailure = failed.ToString();
			}
		};
	}

	/// <summary>A step of warming collected, once the game is no longer held for it: what it threw said here, on the frame's thread.</summary>
	private void TakeWarmed()
	{
		if (!_warming || _gameBusy())
		{
			return;
		}
		_warming = false;
		if (_warmingFailure is { } failure)
		{
			_warmingFailure = null;
			GD.PushError($"Wiki: the record's indexes could not be made ahead of the pages: {failure}");
		}
	}

	/// <summary>
	/// The page the window wants made beside the frame now, or null: its tab's, where that is still to be made, else a
	/// link's preview held under the mouse - neither where it is kept or failed today, or is one of the mods' own.
	/// </summary>
	private CWikiAddress? Wanted()
	{
		if (!_shown)
		{
			return null;
		}
		if (Tab.Stale && Beside(Tab.Current))
		{
			return Tab.Current;
		}
		return _previewWanted is { } preview && Beside(preview) && !KeptForPreview(preview, out _) ? preview : null;
	}

	/// <summary>Whether a page is to be made beside the frame: one of the Wiki's own, not kept or failed today.</summary>
	private bool Beside(CWikiAddress address) => CWiki.MadeBeside(address) && !Has(address) && Failure(address) is null;

	/// <summary>
	/// After a frame is drawn, with no hour running and none started yet (<c>CSession.StartHours</c>): the page the window
	/// wants made, as the reader the session runs beside the frames that follow in the hours' place
	/// (<see cref="CSimulation.BeginReading"/>) - or null with none to make, and the hours go on. The mods' pages and
	/// articles are gathered here, on the frame's thread; the reader runs no Lua and catches what it throws, for the
	/// window to say.
	/// </summary>
	public Action? TakeMaking()
	{
		if (_making is not null || _warming)
		{
			return null;
		}
		if (_queue.Start() is not { } address)
		{
			return TakeWarming();
		}
		CWikiMaking making;
		try
		{
			making = _wiki.Prepare(_simulation.State, address, _player);
			// Made for a preview alone unless it is the tab's page wanted: no stories sifted for it.
			making.Preview = !(_tabs.Count > 0 && Tab.Stale && Tab.Current.Equals(address));
		}
		catch (Exception failed)
		{
			_queue.Done(address);
			Failed(address, _today, failed);
			return null;
		}
		_making = making;
		_makingDay = _today;
		CWiki wiki = _wiki;
		return () =>
		{
			try
			{
				wiki.Make(making);
			}
			catch (Exception failed)
			{
				making.Failure = failed.ToString();
			}
		};
	}

	/// <summary>
	/// The page made beside the frame taken, once the session has collected its reader (the game no longer held): finished
	/// here - what the mods' articles add, whose Lua is this thread's - and kept. One that could not be made is kept as
	/// failed for the day whether still wanted or not - a preview the pointer has since left - so that hovering its link
	/// again does not hold the game to fail again; its tab says so, and Refresh clears it.
	/// </summary>
	private void TakeMade()
	{
		if (_making is not { } making || _gameBusy())
		{
			return;
		}
		_making = null;
		_queue.Done(making.Address);
		if (making.Failure is null)
		{
			try
			{
				Keep(making.Address, _makingDay, _wiki.Finish(making));
				if (making.Preview)
				{
					_previewOnly.Add(making.Address);
				}
				return;
			}
			catch (Exception failed)
			{
				making.Failure = failed.ToString();
			}
		}
		GD.PushError($"Wiki: the page at {making.Address} could not be made: {making.Failure}");
		_failures[making.Address] = (_makingDay, FailureText(making.Failure!));
	}

	/// <summary>A page that could not be made on the frame's thread, said and kept as failed for the day.</summary>
	private void Failed(CWikiAddress address, int day, Exception failed)
	{
		GD.PushError($"Wiki: the page at {address} could not be made: {failed}");
		_failures[address] = (day, FailureText(failed.ToString()));
	}

	/// <summary>What a tab says of a page that could not be made: the first line of what was thrown.</summary>
	private string FailureText(string thrown) =>
		_wiki.Words.Text("WIKI_PAGE_FAILED", "The page could not be made: $WHY$", ("WHY", thrown.Split('\n')[0].Trim()));

	/// <summary>
	/// A tab's page still to be made: the one kept, else why it could not be made, else - one of the mods' own - made at
	/// once while no hours run; else it waits to be made beside the frame (<see cref="Wanted"/>).
	/// </summary>
	private void Arrive(CWikiTab tab)
	{
		if (Kept(tab.Current, out CWikiPage? page))
		{
			SetPage(tab, page);
		}
		else if (Failure(tab.Current) is { } why)
		{
			SetPage(tab, null);
			tab.Message = why;
		}
		else if (!CWiki.MadeBeside(tab.Current) && !_gameBusy())
		{
			try
			{
				SetPage(tab, Build(tab.Current));
			}
			catch (Exception failed)
			{
				Failed(tab.Current, _today, failed);
			}
		}
	}

	/// <summary>
	/// The page area's sign that its page is being made, over the page before, which is drawn faded beneath: a turning
	/// arc and "Loading…", at the top of the area wherever it is scrolled.
	/// </summary>
	private void DrawSpinner()
	{
		string word = _wiki.Words.Text("WIKI_LOADING", "Loading…");
		float radius = 7f * Em, pad = 8f * Em;
		Vec2 text = ImGui.CalcTextSize(word);
		Vec2 size = new(radius * 2 + pad * 3 + text.X, Math.Max(radius * 2, text.Y) + pad * 2);
		Vec2 corner = ImGui.GetWindowPos() + new Vec2(Math.Max(0, (ImGui.GetWindowWidth() - size.X) / 2), 24f * Em);
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		draw.AddRectFilled(corner, corner + size, ImGui.GetColorU32(ImGuiCol.PopupBg), 6f);
		draw.AddRect(corner, corner + size, ImGui.GetColorU32(ImGuiCol.Border), 6f);
		Vec2 centre = corner + new Vec2(pad + radius, size.Y / 2);
		float turn = (float)(Time.GetTicksMsec() % 1000 / 1000.0 * Math.PI * 2);
		draw.PathArcTo(centre, radius, turn, turn + (float)(Math.PI * 1.5), 24);
		draw.PathStroke(ImGui.GetColorU32(Amber), ImDrawFlags.None, 2.5f * Em);
		draw.AddText(corner + new Vec2(pad * 2 + radius * 2, (size.Y - text.Y) / 2), ImGui.GetColorU32(ImGuiCol.Text), word);
	}

	/// <summary>
	/// The mouse over the window is the window's alone, as the mod window has it (<see cref="CModWindows._Input"/>), which
	/// the user's hand tried on 2026-11-22. A scripted click (<c>--click=</c>) does not reach the library's window
	/// (<c>modwindows.md</c>, section 8): what is clicked inside it is tried by hand. While the window has the keyboard -
	/// it was clicked last, and nothing outside it since - Ctrl+F, Ctrl+W, and Home and End where nothing is typed, are
	/// its own and reach neither the library nor the game: the game is not to scroll its map on Home while the page does -
	/// unless the console or the chat is open (<see cref="KeysElsewhere"/>), whose they are then.
	/// </summary>
	public override void _Input(InputEvent @event)
	{
		// An arrow's release always reaches the library, the window shown or not, and is not taken: an arrow it saw pressed
		// is never left held in it - held in the search list as the window was shut, it ran on in the next box.
		if (@event is InputEventKey { Pressed: false, Keycode: Key.Left or Key.Right or Key.Up or Key.Down })
		{
			ImGuiController.WindowInputCallback(@event);
			return;
		}
		if (!_shown)
		{
			return;
		}
		if (@event is InputEventMouseButton { Pressed: true })
		{
			_clickedOutside = !ImGui.GetIO().WantCaptureMouse;
		}
		if (@event is InputEventMouse && ImGui.GetIO().WantCaptureMouse)
		{
			// The mouse's own back and forward buttons, as a browser takes them.
			if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Xbutton1 or MouseButton.Xbutton2 } side)
			{
				Step(side.ButtonIndex == MouseButton.Xbutton2);
				GetViewport().SetInputAsHandled();
				return;
			}
			ImGuiController.WindowInputCallback(@event);
			GetViewport().SetInputAsHandled();
			return;
		}
		// The arrows are given to the library here, as the mod window gives them (CModWindows._Input): Main stops every
		// arrow before the library's own layer could have it. Three things of the window's ask for them - a box typed into
		// (the address and its search list, the find box), Alt with an arrow (back and forward), and a mod's page shown in
		// it, whose lists walk by them as in the mod window - so a press is taken only for those, while the window takes
		// keys (TakesKeys); any other arrow is the game's, the console's or the chat's. Its release went to the library
		// above.
		if (@event is InputEventKey { Keycode: Key.Left or Key.Right or Key.Up or Key.Down } arrow)
		{
			if (TakesKeys && (ImGui.GetIO().WantTextInput || arrow.AltPressed || Tab.Page?.ModPage is not null))
			{
				ImGuiController.WindowInputCallback(@event);
				GetViewport().SetInputAsHandled();
			}
			return;
		}
		// Ctrl+F, W and T, Home, End and Escape likewise, only while the window takes keys - Ctrl+W typed in the chat had
		// closed a tab, Home moved the page and not the console's caret.
		if (@event is InputEventKey { Pressed: true } key && TakesKeys)
		{
			bool typing = ImGui.GetIO().WantTextInput;
			bool ctrl = key.CtrlPressed || key.MetaPressed;
			if (ctrl && key.Keycode == Key.F)
			{
				_keyFind |= !key.Echo;
			}
			else if (ctrl && key.Keycode == Key.W)
			{
				_keyClose |= !key.Echo;
			}
			else if (ctrl && key.Keycode == Key.T)
			{
				_keyNewTab |= !key.Echo;
			}
			else if (ctrl && key.Keycode == Key.S && typing && _noteEditing is not null)
			{
				_keySaveNote |= !key.Echo;
			}
			else if (typing && _noteEditing is not null && key.Keycode == Key.Escape)
			{
				// Taken from the library, whose box would put back the text it was entered with: "Done" (_keyNoteDone).
				_keyNoteDone |= !key.Echo;
			}
			else if (!typing && !ctrl && key.Keycode == Key.Home)
			{
				_keyHome = true;
			}
			else if (!typing && !ctrl && key.Keycode == Key.End)
			{
				_keyEnd = true;
			}
			else if (!typing && _finding && key.Keycode == Key.Escape)
			{
				_keyEscape = true;
			}
			else
			{
				return;
			}
			GetViewport().SetInputAsHandled();
		}
	}

	/// <summary>
	/// Whether the window's keys are its own: it has the focus, nothing outside it was clicked since, and the console or
	/// the chat is not open - or one is, and a box of the window's is typed into: its letters are the window's then (the
	/// game's boxes stand aside, <c>TypingElsewhere</c>), and so are its arrows and its keys.
	/// </summary>
	private bool TakesKeys => _hasKeys && !_clickedOutside && (!KeysElsewhere() || ImGui.GetIO().WantTextInput);

	/// <summary>
	/// Whether the window takes the arrows from the map now: a mod's page shown in it, whose lists walk by them, while it
	/// takes keys - as the mod window holds the map's arrows while it has the keyboard (<c>CSession</c>'s scroll keys).
	/// </summary>
	public bool HoldsArrows => _shown && Tab.Page?.ModPage is not null && TakesKeys;

	/// <summary>Back through the pages read, or forward again, each where it was left.</summary>
	private void Step(bool forward)
	{
		CWikiTab tab = Tab;
		Stack<(CWikiAddress Address, float Scroll)> from = forward ? tab.Forward : tab.Back, to = forward ? tab.Back : tab.Forward;
		if (from.Count > 0)
		{
			to.Push((tab.Current, tab.Scroll));
			(CWikiAddress address, float scroll) = from.Pop();
			Navigate(address, remember: false);
			tab.ScrollWanted = scroll;
		}
	}

	public override void _Process(double delta)
	{
		// A page made beside the frames before, its reader collected: taken first, shown or not.
		TakeMade();
		TakeWarmed();
		_previewWanted = null;
		Frame();
		KeepNoteWritten();
		MakeCard();
		_video?.Draw();
		// The page wanted now, the tab's or a preview's as this frame asked: begun after the frame is drawn (TakeMaking).
		_queue.Want(Wanted());
	}

	/// <summary>The window's frame: what it reads of the game while it may, its page set where one has come, and the window drawn.</summary>
	private void Frame()
	{
		if (!_gameBusy())
		{
			// The day the pages kept are of, read while the game runs no hours: a page made on another is made again when shown.
			_today = _simulation.State.Date.DayNumber;
			// A mod's page, here or in its own window, asks for a page of the Wiki's: the Wiki opens at it. Only a Lua state
			// already made is asked - a page that asked was drawn, and drawing it made the state - and only while no hours
			// run, Show going on to make the page; the ask waits in the state until then.
			if (_madeModPages() is { } asked && asked.TakeWikiOpen() is { } wanted && CWikiAddress.Parse(wanted) is { } address)
			{
				Show(address);
			}
		}
		if (!_shown)
		{
			// Hidden, it has no keys: Home, End and Ctrl+W go to the game.
			_hasKeys = false;
			return;
		}
		// The last child is the first asked for input; the mod window keeps that place while it is shown.
		if (GetParent() is { } parent && GetIndex() != parent.GetChildCount() - 1 && parent.GetChild(parent.GetChildCount() - 1) is not CModWindows)
		{
			parent.MoveChild(this, -1);
		}
		// The page is made beside the frame, the game held for it, or at once for a mod's own; meanwhile the last one is
		// drawn, faded under a spinner once it has been waited for a moment.
		if (Tab.Stale)
		{
			Arrive(Tab);
		}
		// A search typed while the game was held, run now that it is not.
		if (_searchOwed && !_gameBusy())
		{
			_searchOwed = false;
			if (_searching)
			{
				AddressEdited();
			}
		}
		Try();

		bool open = true;
		ImGui.SetNextWindowPos(new Vec2(80, 110), ImGuiCond.FirstUseEver);
		ImGui.SetNextWindowSize(new Vec2(1040, 760), ImGuiCond.FirstUseEver);
		bool began = ImGui.Begin("Wiki###openhoiwiki", ref open);
		// A press over the window is a click on it, whether or not its event came here: with the mod window shown, that
		// window is asked first and hands the library every press over any of the library's windows, so the Wiki's _Input
		// never saw a click on itself and the keys, once lost to a click on the map, never came back. Asked of the
		// pointer, not the focus, which the library gives later in the frame: the focus would answer for the window
		// focused before the click, wherever it landed - a right click on the map kept the keys. Collapsed too, its title
		// bar clicked.
		if ((ImGui.IsMouseClicked(ImGuiMouseButton.Left) || ImGui.IsMouseClicked(ImGuiMouseButton.Right)
			|| ImGui.IsMouseClicked(ImGuiMouseButton.Middle))
			&& ImGui.IsWindowHovered(ImGuiHoveredFlags.RootAndChildWindows | ImGuiHoveredFlags.AllowWhenBlockedByActiveItem
				| ImGuiHoveredFlags.AllowWhenBlockedByPopup))
		{
			_clickedOutside = false;
		}
		if (began)
		{
			PushFont(EWikiFont.Body);
			// Kept on the screen: the library remembers where the window stood and how large it was, which on a smaller
			// screen than the last put it partly off it.
			Vec2 screen = ImGui.GetIO().DisplaySize, at = ImGui.GetWindowPos(), size = ImGui.GetWindowSize();
			Vec2 fitted = new(Math.Min(size.X, screen.X), Math.Min(size.Y, screen.Y));
			Vec2 placed = new(Math.Clamp(at.X, 0, Math.Max(0, screen.X - fitted.X)), Math.Clamp(at.Y, 0, Math.Max(0, screen.Y - fitted.Y)));
			if (fitted != size)
			{
				ImGui.SetWindowSize(fitted);
			}
			if (placed != at)
			{
				ImGui.SetWindowPos(placed);
			}
			_id = 0;
			_hasKeys = ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows);
			// Alt and an arrow, back and forward, while the window has the keys and nothing is typed.
			if (_hasKeys && !ImGui.GetIO().WantTextInput && ImGui.GetIO().KeyAlt)
			{
				if (ImGui.IsKeyPressed(ImGuiKey.LeftArrow, false))
				{
					Step(forward: false);
				}
				else if (ImGui.IsKeyPressed(ImGuiKey.RightArrow, false))
				{
					Step(forward: true);
				}
			}
			TakeKeys();
			DrawBar();
			DrawTabs();
			if (_finding)
			{
				DrawFindBar();
			}
			ImGui.Separator();
			CWikiTab tab = Tab;
			if (ImGui.BeginChild("ohp_page" + tab.Id, Vec2.Zero, ImGuiChildFlags.None))
			{
				_pageScreenTop = ImGui.GetWindowPos().Y - ImGui.GetScrollY();
				// Where the page is to stand - its top for a new page, where it was left for one stepped back to - once it
				// has been drawn once, for its height to be known; its top at once.
				if (tab.ScrollWanted is { } down && !tab.Stale && (tab.DrawnFrames >= 1 || down <= 0))
				{
					ImGui.SetScrollY(Math.Max(0, Math.Min(down, ImGui.GetScrollMaxY())));
					tab.ScrollWanted = null;
				}
				if (_finding && !ReferenceEquals(_matchedPage, tab.Page))
				{
					Refind(go: false);
				}
				_matchY = null;
				_hoverNow = null;
				long started = Stopwatch.GetTimestamp();
				bool spinning = tab.Spinning;
				if (spinning)
				{
					ImGui.PushStyleVar(ImGuiStyleVar.Alpha, 0.35f);
				}
				if (tab.Page is not null)
				{
					_drawing = tab.Page;
					DrawPage(tab.Page);
					_drawing = null;
				}
				else if (!spinning)
				{
					Disabled(tab.Message.Length > 0 && !tab.Stale ? tab.Message : "…");
				}
				if (spinning)
				{
					ImGui.PopStyleVar();
					DrawSpinner();
				}
				Measure(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
				tab.Scroll = ImGui.GetScrollY();
				tab.DrawnFrames++;
				ScrollToMatch();
			}
			ImGui.EndChild();
			// Over the page, so drawn after it.
			DrawFound();
			DrawHoverPreview();
			DrawCardMenu();
			ImGui.PopFont();
		}
		else
		{
			// Collapsed to its title bar, it has no keys either, focused or not: nothing of it takes them.
			_hasKeys = false;
		}
		ImGui.End();
		if (!open)
		{
			_shown = false;
			_hasKeys = false;
		}
		ServeModPage(_shown ? Tab.Page?.ModPage : null);
		if (_go is { } go)
		{
			_go = null;
			Navigate(go, remember: true);
		}
		if (_goNew is { } goNew)
		{
			_goNew = null;
			OpenTab(goNew.Address, goNew.Text, goNew.Front);
		}
		if (_mapWanted > 0)
		{
			int province = _mapWanted;
			_mapWanted = 0;
			_shown = false;
			ShowOnMap?.Invoke(province);
		}
	}

	/// <summary>A font of the Wiki's pushed, or the one drawn in again where the typeface did not load, so that a pop always matches.</summary>
	private static void PushFont(EWikiFont font) => ImGui.PushFont(CImGuiTypeface.Wiki(font) ?? ImGui.GetFont());

	/// <summary>The keys <see cref="_Input"/> took for the window, acted on inside its frame.</summary>
	private void TakeKeys()
	{
		if (_keyFind)
		{
			_finding = true;
			_findFocus = _findSelectAll = true;
			Refind(go: false);
		}
		if (_keyClose)
		{
			CloseTab(Tab);
		}
		if (_keyNewTab)
		{
			NewTab();
		}
		if (_keyEscape)
		{
			CloseFind();
		}
		if (_keyHome)
		{
			Tab.ScrollWanted = 0;
		}
		if (_keyEnd)
		{
			Tab.ScrollWanted = float.MaxValue;
		}
		_keyFind = _keyClose = _keyNewTab = _keyEscape = _keyHome = _keyEnd = false;
	}

	// ---- The tabs -----------------------------------------------------------------------------------------------------

	/// <summary>A tab opened after the one shown, at a link; shown at once with <paramref name="front"/>, else left behind it as a browser does.</summary>
	private void OpenTab(CWikiAddress address, string text, bool front)
	{
		var tab = new CWikiTab(_nextTab++, address) { Named = text, ScrollWanted = 0 };
		Load(tab);
		_tabs.Insert(_active + 1, tab);
		if (front)
		{
			_active++;
			_selectTab = tab;
			TabShown();
		}
	}

	/// <summary>A tab closed; the last one closed hides the window, as a browser's does, and is kept for the top bar's button.</summary>
	private void CloseTab(CWikiTab tab)
	{
		if (_tabs.Count == 1)
		{
			_shown = false;
			return;
		}
		int index = _tabs.IndexOf(tab);
		if (index < 0)
		{
			return;
		}
		_tabs.RemoveAt(index);
		if (index < _active || _active == _tabs.Count)
		{
			_active--;
		}
		_selectTab = Tab;
		TabShown();
	}

	/// <summary>Another tab shown: the address box says its address.</summary>
	private void TabShown()
	{
		_address = Tab.Current.ToString();
		_found.Clear();
		Load(Tab);
	}

	/// <summary>A new tab at the main page, in front: the bar's "+", or Ctrl+T.</summary>
	private void NewTab() => OpenTab(CWiki.Home, _wiki.Words.Text("WIKI_KIND_MAIN", "Main page"), front: true);

	/// <summary>
	/// The tabs above the page, as a browser's: each titled by its page's title, shortened, its address on hover; a click
	/// shows one, its cross or the middle button closes it; a "+" after them opens a new one at the main page.
	/// </summary>
	private void DrawTabs()
	{
		if (!ImGui.BeginTabBar("ohp_tabs", ImGuiTabBarFlags.FittingPolicyScroll | ImGuiTabBarFlags.TabListPopupButton))
		{
			return;
		}
		CWikiTab? close = null;
		int shown = -1;
		for (int i = 0; i < _tabs.Count; i++)
		{
			CWikiTab tab = _tabs[i];
			bool open = true;
			string title = tab.Title.Length > 30 ? tab.Title[..29].TrimEnd() + "…" : tab.Title;
			// A tab whose page is being made, and has been a moment: its title faded after an ellipsis.
			bool spinning = tab.Spinning;
			if (spinning)
			{
				title = "… " + title;
				ImGui.PushStyleColor(ImGuiCol.Text, Muted);
			}
			// The library's own tooltip of a clipped tab is not shown: the window's below says the title already, and its address.
			ImGuiTabItemFlags flags = ImGuiTabItemFlags.NoTooltip | (tab == _selectTab ? ImGuiTabItemFlags.SetSelected : ImGuiTabItemFlags.None);
			bool selected = ImGui.BeginTabItem(title + "###wikitab" + tab.Id, ref open, flags);
			if (spinning)
			{
				ImGui.PopStyleColor();
			}
			if (ImGui.IsItemHovered() || _forcedTabTip && tab == Tab)
			{
				Tooltip(tab.Title + "\n" + tab.Current + (spinning ? "\n" + _wiki.Words.Text("WIKI_LOADING", "Loading…") : ""));
				if (ImGui.IsMouseReleased(ImGuiMouseButton.Middle))
				{
					close = tab;
				}
			}
			if (selected)
			{
				shown = i;
				ImGui.EndTabItem();
			}
			if (!open)
			{
				close = tab;
			}
		}
		bool plus = ImGui.TabItemButton("+##newtab", ImGuiTabItemFlags.Trailing | ImGuiTabItemFlags.NoTooltip);
		if (ImGui.IsItemHovered())
		{
			Tooltip(_wiki.Words.Text("WIKI_NEW_TAB", "New tab (Ctrl+T)"));
		}
		ImGui.EndTabBar();
		// A tab the window chose is shown once the bar has it chosen; until then what the bar says is the frame before's.
		if (_selectTab is not null)
		{
			if (shown >= 0 && _tabs[shown] == _selectTab)
			{
				_selectTab = null;
			}
		}
		else if (shown >= 0 && shown != _active)
		{
			_active = shown;
			TabShown();
		}
		if (close is not null)
		{
			CloseTab(close);
		}
		if (plus)
		{
			NewTab();
		}
	}

	// ---- The bar ------------------------------------------------------------------------------------------------------

	private void DrawBar()
	{
		CWikiWords w = _wiki.Words;
		CWikiTab tab = Tab;
		ImGui.BeginDisabled(tab.Back.Count == 0);
		if (ImGui.Button("<##back"))
		{
			Step(forward: false);
		}
		ImGui.EndDisabled();
		ImGui.SameLine();
		ImGui.BeginDisabled(tab.Forward.Count == 0);
		if (ImGui.Button(">##forward"))
		{
			Step(forward: true);
		}
		ImGui.EndDisabled();
		ImGui.SameLine();
		if (ImGui.Button(w.Text("WIKI_BAR_HOME", "Home") + "##home"))
		{
			Navigate(CWiki.Home, remember: true);
		}
		ImGui.SameLine();
		DrawRandom();
		ImGui.SameLine();
		float buttons = ImGui.CalcTextSize(w.Text("WIKI_BAR_GO", "Go") + w.Text("WIKI_BAR_COPY", "Copy link") + w.Text("WIKI_BAR_REFRESH", "Refresh") + "Aa"
			+ w.Text("WIKI_BAR_SAVE", "Save") + w.Text("WIKI_BAR_NEW_NOTE", "New article")).X + 12 * ImGui.GetStyle().FramePadding.X + 6 * ImGui.GetStyle().ItemSpacing.X + 4;
		ImGui.SetNextItemWidth(Math.Max(160, ImGui.GetContentRegionAvail().X - buttons));
		bool entered = ImGui.InputTextWithHint("##address", w.Text("WIKI_BAR_HINT", "An address, or a name to search for"), ref _address, 256,
			ImGuiInputTextFlags.EnterReturnsTrue);
		_searching = ImGui.IsItemActive();
		// The search's index made as the box is clicked into, not at the first letter typed: the one wait is at the click.
		// A click on a frame the game is held - hours running, or a page being made - owes it to the first frame it is free.
		if (ImGui.IsItemActivated())
		{
			_warmOwed = true;
		}
		if (_warmOwed && !_gameBusy())
		{
			_warmOwed = false;
			_wiki.WarmSearch(_simulation.State);
		}
		_foundAt = new Vec2(ImGui.GetItemRectMin().X, ImGui.GetItemRectMax().Y + 2) - ImGui.GetWindowPos();
		_foundWidth = ImGui.GetItemRectSize().X;
		if (ImGui.IsItemEdited())
		{
			AddressEdited();
		}
		if (_searching && _found.Count > 0)
		{
			if (ImGui.IsKeyPressed(ImGuiKey.DownArrow))
			{
				_foundIndex = Math.Min(_found.Count - 1, _foundIndex + 1);
			}
			else if (ImGui.IsKeyPressed(ImGuiKey.UpArrow))
			{
				_foundIndex = Math.Max(-1, _foundIndex - 1);
			}
			else if (ImGui.IsKeyPressed(ImGuiKey.Escape))
			{
				_found.Clear();
			}
		}
		ImGui.SameLine();
		if (ImGui.Button(w.Text("WIKI_BAR_GO", "Go") + "##go") || entered)
		{
			GoToAddress();
		}
		ImGui.SameLine();
		if (ImGui.Button(w.Text("WIKI_BAR_COPY", "Copy link") + "##copy"))
		{
			ImGui.SetClipboardText(tab.Current.ToString());
			Toast(w.Text("WIKI_COPIED", "Copied $ADDRESS$", ("ADDRESS", tab.Current.ToString())));
		}
		ImGui.SameLine();
		if (ImGui.Button(w.Text("WIKI_BAR_REFRESH", "Refresh") + "##refresh"))
		{
			_built.RemoveAll(b => b.Address.Equals(tab.Current));
			_failures.Remove(tab.Current);
			tab.Want();
		}
		ImGui.SameLine();
		DrawSizeMenu();
		// Save: the page as a web page, or a picture of the window (CWikiExport) - not the page before while one is made.
		ImGui.SameLine();
		Export.Draw(tab.Stale ? null : tab.Page, MadeOn(tab));
		ImGui.SameLine();
		DrawNewArticle();
		if (_toast.Length > 0 && Time.GetTicksMsec() - _toastAt > 3000)
		{
			_toast = "";
		}
		if (_toast.Length > 0)
		{
			Disabled(_toast);
		}
	}

	/// <summary>The address box's text changed: the search's names under it, ten, while no hours run.</summary>
	private void AddressEdited()
	{
		_foundIndex = -1;
		if (_gameBusy() && !_address.StartsWith(CWikiAddress.Scheme, StringComparison.OrdinalIgnoreCase))
		{
			// Run once the game is not held; said only where hours hold it, a page being made being a moment's wait.
			_searchOwed = true;
			if (_making is null)
			{
				Toast(_wiki.Words.Text("WIKI_SEARCH_WAITS", "The search waits while the game runs."));
			}
		}
		_found = _address.StartsWith(CWikiAddress.Scheme, StringComparison.OrdinalIgnoreCase) || _gameBusy() || _address.Trim().Length == 0
			? new() : _wiki.Search(_simulation.State, _address, 10);
	}

	/// <summary>Enter in the address box, or Go: the address's page, else the name chosen or of that name, else the search's results.</summary>
	private void GoToAddress()
	{
		string asked = _address.Trim();
		if (CWikiAddress.Parse(asked) is { } address)
		{
			Navigate(address, remember: true);
		}
		else if (_foundIndex >= 0 && _foundIndex < _found.Count)
		{
			Navigate(_found[_foundIndex].Address, remember: true);
		}
		else if (_found.FirstOrDefault(f => string.Equals(f.Name, asked, StringComparison.CurrentCultureIgnoreCase)) is { Name: not null } named)
		{
			Navigate(named.Address, remember: true);
		}
		else if (asked.Length > 0 && CWikiAddress.Parse(CWikiAddress.Scheme + "search/" + asked) is { } results)
		{
			Navigate(results, remember: true);
		}
		else if (_found.Count > 0)
		{
			Navigate(_found[0].Address, remember: true);
		}
		else
		{
			Toast(_wiki.Words.Text("WIKI_NOTHING_FOUND", "Nothing found for \"$TEXT$\".", ("TEXT", _address)));
		}
	}

	/// <summary>"Aa": the text's size, small, normal or large, for every page; kept for the program's run (<see cref="CImGuiTypeface.WikiSize"/>).</summary>
	private void DrawSizeMenu()
	{
		CWikiWords w = _wiki.Words;
		if (ImGui.Button("Aa##textsize"))
		{
			ImGui.OpenPopup("ohp_textsize");
		}
		if (ImGui.IsItemHovered())
		{
			Tooltip(w.Text("WIKI_BAR_TEXT_SIZE", "The text's size"));
		}
		if (ImGui.BeginPopup("ohp_textsize"))
		{
			string[] names =
			{
				w.Text("WIKI_TEXT_SMALL", "Small"), w.Text("WIKI_TEXT_NORMAL", "Normal"), w.Text("WIKI_TEXT_LARGE", "Large"),
			};
			for (int i = 0; i < names.Length; i++)
			{
				if (ImGui.Selectable(names[i] + "##size" + i, CImGuiTypeface.WikiSize == i))
				{
					CImGuiTypeface.SetWikiSize(i);
				}
			}
			ImGui.EndPopup();
		}
	}

	private void Toast(string text)
	{
		_toast = text;
		_toastAt = Time.GetTicksMsec();
	}

	/// <summary>
	/// The names found for what is typed, in a list over the page under the address box while the box or the list has
	/// the keys or the mouse: a row a page, its kind on the right; the arrows choose one, Enter or a click opens it.
	/// </summary>
	private void DrawFound()
	{
		if (_found.Count == 0 || !(_searching || _overFound))
		{
			_overFound = false;
			return;
		}
		ImGui.SetCursorPos(_foundAt);
		ImGui.PushStyleColor(ImGuiCol.ChildBg, ImGui.GetStyle().Colors[(int)ImGuiCol.PopupBg]);
		if (ImGui.BeginChild("ohp_found", new Vec2(_foundWidth, 0), ImGuiChildFlags.Borders | ImGuiChildFlags.AutoResizeY))
		{
			float inner = ImGui.GetContentRegionAvail().X;
			bool held = false;
			for (int i = 0; i < _found.Count; i++)
			{
				(CWikiAddress address, string name, string kind) = _found[i];
				float y = ImGui.GetCursorPosY();
				if (ImGui.Selectable($"{name}##found{address}", i == _foundIndex))
				{
					_go = address;
				}
				held |= ImGui.IsItemActive();
				ImGui.SetCursorPos(new Vec2(Math.Max(ImGui.CalcTextSize(name).X + 16, inner - ImGui.CalcTextSize(kind).X), y));
				Coloured(Muted, kind);
			}
			// Kept while a row is held, until its release opens it. The press takes the keys from the address box, so the
			// list stands on this alone; and the library's plain hover answers no while an item - the row pressed - is held.
			_overFound = held || ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
		}
		ImGui.EndChild();
		ImGui.PopStyleColor();
	}

	// ---- Find in page -------------------------------------------------------------------------------------------------

	/// <summary>
	/// The find bar, under the address bar: a box, "3 of 17", the previous and the next, and a cross. Enter goes to the
	/// next place, Shift and Enter the one before, Escape shuts it; each place gone to is opened - its fold, its table's
	/// rest, its event's text - and scrolled to.
	/// </summary>
	private void DrawFindBar()
	{
		CWikiWords w = _wiki.Words;
		if (_findFocus)
		{
			ImGui.SetKeyboardFocusHere();
			_findFocus = false;
		}
		bool escape = ImGui.IsKeyPressed(ImGuiKey.Escape, false);
		ImGui.SetNextItemWidth(260 * Em);
		bool entered = ImGui.InputTextWithHint("##find", w.Text("WIKI_FIND_HINT", "Find in page"), ref _findText, 128,
			ImGuiInputTextFlags.EnterReturnsTrue | (_findSelectAll ? ImGuiInputTextFlags.AutoSelectAll : ImGuiInputTextFlags.None));
		if (ImGui.IsItemActive())
		{
			_findSelectAll = false;
		}
		if (escape && (ImGui.IsItemActive() || ImGui.IsItemDeactivated()))
		{
			CloseFind();
			return;
		}
		if (ImGui.IsItemEdited())
		{
			Refind(go: true);
		}
		if (entered)
		{
			FindStep(ImGui.GetIO().KeyShift ? -1 : 1);
			// Enter lets the box go; it keeps the keys, for the next Enter.
			_findFocus = true;
		}
		ImGui.SameLine();
		if (ImGui.ArrowButton("##findprevious", ImGuiDir.Up))
		{
			FindStep(-1);
		}
		ImGui.SameLine();
		if (ImGui.ArrowButton("##findnext", ImGuiDir.Down))
		{
			FindStep(1);
		}
		ImGui.SameLine();
		if (_matches.Count > 0)
		{
			ImGui.TextUnformatted(w.Text("WIKI_FIND_OF", "$N$ of $COUNT$", ("N", CWikiWords.Figure(_match + 1)), ("COUNT", CWikiWords.Figure(_matches.Count))));
		}
		else if (_findText.Trim().Length > 0)
		{
			Coloured(Muted, w.Text("WIKI_FIND_NONE", "Not found"));
		}
		ImGui.SameLine();
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(8, ImGui.GetContentRegionAvail().X - ImGui.GetFrameHeight()));
		if (ImGui.Button("x##findclose", new Vec2(ImGui.GetFrameHeight(), 0)))
		{
			CloseFind();
		}
	}

	private void CloseFind()
	{
		_finding = false;
		_matches.Clear();
		_matchesAt.Clear();
		_match = -1;
		_matchedPage = null;
	}

	/// <summary>The places found on the page shown, again: as the text changes, going to the first; as the page changes, staying.</summary>
	private void Refind(bool go)
	{
		CWikiPage? page = Tab.Page;
		_matchedPage = page;
		_matches = page is null ? new() : CWikiFind.Find(page, _findText);
		_matchesAt = new Dictionary<(object Holder, EWikiFindIn In), List<int>>(EqualityComparer<(object Holder, EWikiFindIn In)>.Create(
			(a, b) => ReferenceEquals(a.Holder, b.Holder) && a.In == b.In, k => HashCode.Combine(RuntimeHelpers.GetHashCode(k.Holder), k.In)));
		for (int i = 0; i < _matches.Count; i++)
		{
			(object, EWikiFindIn) key = (_matches[i].Holder, _matches[i].In);
			if (!_matchesAt.TryGetValue(key, out List<int>? list))
			{
				_matchesAt[key] = list = new List<int>();
			}
			list.Add(i);
		}
		_match = _matches.Count > 0 ? 0 : -1;
		if (go && _match >= 0)
		{
			GoToMatch();
		}
	}

	private void FindStep(int by)
	{
		if (_matches.Count == 0)
		{
			return;
		}
		_match = ((_match + by) % _matches.Count + _matches.Count) % _matches.Count;
		GoToMatch();
	}

	/// <summary>The place found gone to: what hides it opened - its folds, its timeline's, list's or table's rest, its event's text - and the page scrolled to it once drawn.</summary>
	private void GoToMatch()
	{
		CWikiFindMatch match = _matches[_match];
		CWikiPage? page = Tab.Page;
		if (page is null)
		{
			return;
		}
		_drawing = page;
		foreach (object part in match.Opens)
		{
			string key = PartKey(part);
			switch (part)
			{
				case CWikiFold fold:
					if (fold.Open == Expanded(key))
					{
						Flip(key);
					}
					break;
				case CWikiTable table:
					// A row past the cap in the order shown, sorted or not; a total row is always shown.
					int[] order = Order(table, key);
					int at = Array.IndexOf(order, match.Row);
					if (table.Cap > 0 && order.Length > table.Cap && at >= table.Cap && !Expanded(key))
					{
						Flip(key);
					}
					break;
				default:
					if (!Expanded(key))
					{
						Flip(key);
					}
					break;
			}
		}
		_drawing = null;
		_findScroll = true;
		_findScrollFrames = 0;
		_findSettle = null;
	}

	/// <summary>The page scrolled to the place gone to, once it has been drawn, where it is not in sight already.</summary>
	private void ScrollToMatch()
	{
		if (!_findScroll)
		{
			return;
		}
		if (_matchY is { } y)
		{
			float top = ImGui.GetScrollY(), height = ImGui.GetWindowHeight();
			if (y < top + 8 || y > top + height - 3 * ImGui.GetTextLineHeightWithSpacing())
			{
				ImGui.SetScrollY(Math.Max(0, y - height * 0.3f));
			}
			// Followed until it stands still two frames running: in a long table rows above it drawn for the first time
			// take their wrapped heights and push it down after the first scroll.
			if (_findSettle is { } before && Math.Abs(before - y) < 1 || ++_findScrollFrames > 30)
			{
				_findScroll = false;
				_findSettle = null;
			}
			else
			{
				_findSettle = y;
			}
		}
		else if (++_findScrollFrames > 30)
		{
			_findScroll = false;
		}
	}

	/// <summary>The places found in a text of a part, as ranges of its characters, and whether each is the one gone to; null with none.</summary>
	private List<(int Start, int End, bool Current)>? Marks(object holder, EWikiFindIn @in)
	{
		if (_carding || !_finding || _matches.Count == 0 || !_matchesAt.TryGetValue((holder, @in), out List<int>? found))
		{
			return null;
		}
		return found.Select(i => (_matches[i].Start, _matches[i].Start + _matches[i].Length, i == _match)).ToList();
	}

	/// <summary>
	/// The places found in a piece of text about to be drawn at a point - a word, from a character of its part's text -
	/// marked behind it, amber, the one gone to stronger; and where that one is, noted for the scroll.
	/// </summary>
	private void Mark(List<(int Start, int End, bool Current)>? marks, string piece, int from, Vec2 at)
	{
		if (marks is null)
		{
			return;
		}
		float height = ImGui.GetTextLineHeight();
		foreach ((int start, int end, bool current) in marks)
		{
			int a = Math.Max(start, from), b = Math.Min(end, from + piece.Length);
			if (a >= b)
			{
				continue;
			}
			float x0 = ImGui.CalcTextSize(piece[..(a - from)]).X, x1 = ImGui.CalcTextSize(piece[..(b - from)]).X;
			ImGui.GetWindowDrawList().AddRectFilled(at + new Vec2(x0 - 1, 0), at + new Vec2(x1 + 1, height), current ? CurrentInk : FoundInk, 2f);
			if (current && a == start)
			{
				_matchY = at.Y - _pageScreenTop;
			}
		}
	}

	/// <summary>A line of plain text of a part, marked where it was found, before it is drawn at a point in the font pushed.</summary>
	private void MarkLine(object holder, EWikiFindIn @in, string text, Vec2 at) => Mark(Marks(holder, @in), text, 0, at);

	// ---- The preview of a link ----------------------------------------------------------------------------------------

	/// <summary>The words for a kind of page, for a link's preview while its page cannot be made.</summary>
	private string KindWord(EWikiKind kind)
	{
		string name = kind.ToString();
		return _wiki.Words.Text("WIKI_PREVIEW_KIND_" + name.ToUpperInvariant(), name);
	}

	/// <summary>A link held under the mouse half a second: its page's card, as an encyclopedia shows one.</summary>
	private void DrawHoverPreview()
	{
		if (_forcedPreview is { } forced)
		{
			Vec2 corner = ImGui.GetWindowPos() + new Vec2(ImGui.GetWindowWidth() * 0.35f, 160);
			ImGui.SetNextWindowPos(corner);
			DrawPreview(forced, forced.ToString());
			return;
		}
		if (_hoverNow is not { } now)
		{
			_hoverLast = null;
			return;
		}
		if (_hoverLast is not { } last || !last.Address.Equals(now.Address))
		{
			_hoverLast = now;
			_hoverSince = Time.GetTicksMsec();
			return;
		}
		if (Time.GetTicksMsec() - _hoverSince >= PreviewAfterMs && !ImGui.IsMouseDown(ImGuiMouseButton.Left))
		{
			DrawPreview(now.Address, now.Text);
		}
	}

	/// <summary>
	/// A page's card: its kind, its flag or picture, its title, the first two lines of its lead and a few rows of its
	/// infobox. The page is the one kept, else made now - once, while the game runs no hours; meanwhile the link's
	/// words and the kind of page it goes to.
	/// </summary>
	private void DrawPreview(CWikiAddress address, string text)
	{
		bool known = KeptForPreview(address, out CWikiPage? page) || Failure(address) is not null;
		if (!known && !CWiki.MadeBeside(address) && !_gameBusy())
		{
			// A mod's own page, made at once as a tab's is.
			try
			{
				page = Build(address);
			}
			catch (Exception failed)
			{
				Failed(address, _today, failed);
			}
			known = true;
		}
		else if (!known)
		{
			// Made beside the frame, after the tab's page where that is wanted too (Wanted).
			_previewWanted = address;
		}
		float width = 340 * Em;
		ImGui.BeginTooltip();
		if (page is null)
		{
			Coloured(Muted, KindWord(address.Kind));
			PushFont(EWikiFont.Minor);
			ImGui.TextUnformatted(text);
			ImGui.PopFont();
			if (!known)
			{
				// Hours hold it, or it is being made, or is to be: said so.
				Disabled(_gameBusy() && _making is null
					? _wiki.Words.Text("WIKI_PREVIEW_WAITS", "The preview waits while the game runs.")
					: _wiki.Words.Text("WIKI_LOADING", "Loading…"));
			}
			ImGui.EndTooltip();
			return;
		}
		Coloured(Muted, page.Kind);
		if ((page.Flag ?? page.InfoboxFlag) is { } tag && _texture($"gfx/flags/{tag}.tga") is { } flag)
		{
			Widgets.Image(flag, new Vec2(69, 48) * Em);
		}
		else if (page.Picture is { } picture && _texture(picture) is { } texture)
		{
			Vector2 size = texture.GetSize();
			Vec2 uv0 = page.PictureSymbol ? new Vec2(CCounterIcons.Left, CCounterIcons.Top) : Vec2.Zero;
			Vec2 uv1 = page.PictureSymbol ? new Vec2(CCounterIcons.Right, CCounterIcons.Bottom) : Vec2.One;
			float aspect = size.X * (uv1.X - uv0.X) / Math.Max(1f, size.Y * (uv1.Y - uv0.Y));
			float high = (page.PictureSymbol ? 56 : 90) * Em;
			Widgets.Image(texture, new Vec2(high * aspect, high), uv0, uv1);
		}
		PushFont(EWikiFont.Minor);
		ImGui.TextUnformatted(page.Title);
		ImGui.PopFont();
		foreach (string line in Lines(CWikiFind.RunsText(page.Lead), width, 2))
		{
			ImGui.TextUnformatted(line);
		}
		var rows = page.Infobox.Where(r => !r.Band && r.Left is null && r.Value is { Count: > 0 } && r.Label.Length > 0).Take(4).ToList();
		if (rows.Count > 0)
		{
			ImGui.Dummy(new Vec2(0, 2));
		}
		// The labels' column as wide as the widest of them, up to half the card.
		PushFont(EWikiFont.Bold);
		float labels = Math.Min(width * 0.5f, rows.Select(r => ImGui.CalcTextSize(r.Label).X).DefaultIfEmpty(0).Max() + 12);
		ImGui.PopFont();
		foreach (CWikiInfoRow row in rows)
		{
			float start = ImGui.GetCursorPosX();
			PushFont(EWikiFont.Bold);
			ImGui.TextUnformatted(row.Label);
			ImGui.PopFont();
			ImGui.SameLine(Math.Max(start + labels, ImGui.GetItemRectMax().X - ImGui.GetWindowPos().X + 8));
			ImGui.TextUnformatted(Lines(CWikiFind.RunsText(row.Value!).Replace('\n', ' '), width - labels, 1).FirstOrDefault() ?? "");
		}
		ImGui.Dummy(new Vec2(width, 0));
		ImGui.EndTooltip();
	}

	/// <summary>A text broken into lines of a width at its spaces, at most so many, the last ending "…" where more was left.</summary>
	private static List<string> Lines(string text, float width, int most)
	{
		var lines = new List<string>();
		string[] words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		string line = "";
		int i = 0;
		for (; i < words.Length && lines.Count < most; i++)
		{
			string longer = line.Length == 0 ? words[i] : line + " " + words[i];
			if (line.Length > 0 && ImGui.CalcTextSize(longer).X > width)
			{
				lines.Add(line);
				line = lines.Count < most ? words[i] : "";
				continue;
			}
			line = longer;
		}
		if (line.Length > 0 && lines.Count < most)
		{
			lines.Add(line);
		}
		bool more = i < words.Length || (lines.Count == most && line.Length > 0 && lines[^1] != line);
		if (more && lines.Count > 0)
		{
			string last = lines[^1];
			while (last.Length > 1 && ImGui.CalcTextSize(last + "…").X > width)
			{
				last = last[..^1];
			}
			lines[^1] = last.TrimEnd(' ', ',', ';', ':') + "…";
		}
		return lines;
	}

	// ---- The developer's steps ----------------------------------------------------------------------------------------

	/// <summary>
	/// <c>--wikitry=</c>: steps apart by ';', one each few frames once the page is drawn - <c>tab:ADDRESS</c> opens a tab
	/// behind, <c>front:ADDRESS</c> one in front, <c>go:ADDRESS</c> follows a link, <c>back</c>, <c>forward</c>,
	/// <c>close</c> closes the tab shown, <c>find:TEXT</c>, <c>next</c>, <c>previous</c>, <c>preview:ADDRESS</c> holds a
	/// link's card open, <c>size:0</c> to <c>2</c>, <c>contents:N</c> clicks the contents' Nth line, <c>home</c>,
	/// <c>end</c>, <c>scroll:Y</c>, <c>open:N</c> flips the Nth part that opens, <c>perf</c> writes how long the page took
	/// to draw over the next 60 frames, <c>save:html</c> and <c>save:png</c> save the page as the bar's "Save" does,
	/// <c>mapmode:political</c> shows the maps in that mode, <c>note:edit</c> and the rest the player's notes (<c>TryNote</c>),
	/// <c>video</c> opens the video export's dialog for the page and <c>video:region=east,from=1941-06-22</c>,
	/// <c>video:export</c> and the rest set its boxes and press its buttons (<see cref="CWikiVideoDialog.Try"/>), and
	/// <c>shot:PATH</c> saves a picture of the screen as it stands.
	/// </summary>
	private void Try()
	{
		if (_try.Count == 0 || Tab.Stale || _gameBusy() || ++_tryWait < 12)
		{
			return;
		}
		// While a video is made the next step waits for it, but those that look at or stop the making.
		if (HoldsClock && !(_try.Peek().StartsWith("video:snap=", StringComparison.Ordinal) || _try.Peek() is "video:cancel" or "video:leave"))
		{
			return;
		}
		_tryWait = 0;
		string step = _try.Dequeue();
		int colon = step.IndexOf(':');
		string verb = colon < 0 ? step : step[..colon], rest = colon < 0 ? "" : step[(colon + 1)..];
		GD.Print($"Wiki try: {step}");
		switch (verb)
		{
			case "tab" or "front" when CWikiAddress.Parse(rest) is { } address:
				OpenTab(address, "", verb == "front");
				break;
			case "go" when CWikiAddress.Parse(rest) is { } address:
				Navigate(address, remember: true);
				break;
			case "back":
				Step(forward: false);
				break;
			case "forward":
				Step(forward: true);
				break;
			case "close":
				_keyClose = true;
				break;
			case "find":
				_finding = true;
				_findText = rest;
				Refind(go: true);
				break;
			case "next":
				FindStep(1);
				break;
			case "previous":
				FindStep(-1);
				break;
			case "preview":
				_forcedPreview = CWikiAddress.Parse(rest);
				break;
			case "address":
				// What is typed into the address box, and Enter: --click's keys reach the box only once a hand has clicked it.
				_address = rest;
				AddressEdited();
				GoToAddress();
				break;
			case "tabtip":
				_forcedTabTip = true;
				break;
			case "size" when int.TryParse(rest, out int size):
				CImGuiTypeface.SetWikiSize(size);
				break;
			case "contents" when int.TryParse(rest, out int heading) && heading >= 0 && heading < Tab.HeadingY.Count:
				Tab.ScrollWanted = Math.Max(0, Tab.HeadingY[heading] - 4);
				break;
			case "home":
				_keyHome = true;
				break;
			case "end":
				_keyEnd = true;
				break;
			case "scroll" when float.TryParse(rest, System.Globalization.CultureInfo.InvariantCulture, out float down):
				Tab.ScrollWanted = down;
				break;
			case "open" when int.TryParse(rest, out int part) && Tab.Page is { } page:
				_drawing = page;
				Flip("p" + part);
				_drawing = null;
				break;
			case "perf":
				_perfFrames = 60;
				_perfMost = _perfSum = 0;
				break;
			case "save" when rest == "html" && Tab.Page is { } saved:
				Export.SavePage(saved, MadeOn(Tab));
				break;
			case "save" when rest == "png" && Tab.Page is { } pictured:
				Export.AskPicture(pictured, MadeOn(Tab));
				break;
			case "mapmode" when Enum.TryParse(rest, ignoreCase: true, out EWikiMapMode mode):
				_mapMode = mode;
				_mapModeChosen = true;
				break;
			case "note":
				TryNote(rest);
				break;
			case "card" when Tab.Page is { } carded && CWikiCard.Has(carded):
				// A card as the menus make it; "card:bare" without pictures.
				_cardsBare = rest == "bare";
				_cardWanted = (carded, MadeOn(Tab), _cardsBare);
				break;
			case "cardmenu":
				_cardMenuWanted = true;
				break;
			case "squares" when Tab.Page?.Squares is { } squares:
				DisplayServer.ClipboardSet(squares);
				GD.Print($"Wiki squares copied:\n{squares}");
				break;
			case "video":
				Video.Try(rest, Tab.Page);
				break;
			case "shot":
				TryShot(rest);
				break;
		}
	}

	/// <summary>How long the page took to draw, written once over the frames <c>perf</c> asked for.</summary>
	private void Measure(double ms)
	{
		if (_perfFrames <= 0)
		{
			return;
		}
		_perfMost = Math.Max(_perfMost, ms);
		_perfSum += ms;
		if (--_perfFrames == 0)
		{
			GD.Print($"Wiki try: the page drew in {_perfSum / 60:0.00} ms a frame, at most {_perfMost:0.00} ms.");
		}
	}

	// ---- The page -----------------------------------------------------------------------------------------------------

	/// <summary>
	/// A front page: its title, lead, and its sections as boxes - in two columns, the first the wider, where the window is
	/// wide enough for both, else one under another - as an encyclopedia's main page.
	/// </summary>
	private void DrawFront(CWikiPage page)
	{
		float width = ImGui.GetContentRegionAvail().X - 12;
		_floatBottom = 0;
		_fullWidth = _narrowWidth = width;
		Title(page);
		ImGui.PushStyleColor(ImGuiCol.Text, Muted);
		DrawRuns(page.From, width);
		ImGui.PopStyleColor();
		DateBar(page);
		Rule(width, 0.35f);
		ImGui.Dummy(new Vec2(0, 4));
		_linked.Clear();
		DrawRuns(page.Lead, width, prose: true);
		ImGui.Dummy(new Vec2(0, 6));
		bool two = width >= 820 * Em;
		if (!two)
		{
			foreach (CWikiSection section in page.Sections)
			{
				Box(section, width);
			}
			return;
		}
		if (!ImGui.BeginTable("ohp_front", 2, ImGuiTableFlags.SizingStretchProp))
		{
			return;
		}
		ImGui.TableSetupColumn("left", ImGuiTableColumnFlags.WidthStretch, 0.58f);
		ImGui.TableSetupColumn("right", ImGuiTableColumnFlags.WidthStretch, 0.42f);
		ImGui.TableNextRow();
		for (int column = 0; column < 2; column++)
		{
			ImGui.TableSetColumnIndex(column);
			float inner = ImGui.GetContentRegionAvail().X - 6;
			foreach (CWikiSection section in column == 0 ? page.Sections.Take(page.SplitAt) : page.Sections.Skip(page.SplitAt))
			{
				Box(section, inner);
			}
		}
		ImGui.EndTable();
	}

	/// <summary>A page's title, in its own font, marked where it was found, wrapped at the content region's right edge.</summary>
	private void Title(CWikiPage page) => Title(page, ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X);

	/// <summary>A box of a front page: its heading on an amber band, and every kind of block under it.</summary>
	private void Box(CWikiSection section, float width)
	{
		ImGui.PushStyleColor(ImGuiCol.ChildBg, new Vec4(1f, 1f, 1f, 0.04f));
		if (ImGui.BeginChild("box" + section.Heading, new Vec2(width, 0), ImGuiChildFlags.Borders | ImGuiChildFlags.AutoResizeY))
		{
			float inner = ImGui.GetContentRegionAvail().X;
			Vec2 at = ImGui.GetCursorScreenPos();
			float band = ImGui.GetTextLineHeight() + 6;
			ImGui.GetWindowDrawList().AddRectFilled(at - new Vec2(4, 2), at + new Vec2(inner + 4, band - 2), ImGui.GetColorU32(new Vec4(Amber.X, Amber.Y, Amber.Z, 0.16f)));
			ImGui.SetCursorPosY(ImGui.GetCursorPosY() + 1);
			BoldText(section.Heading, Amber, section, EWikiFindIn.Heading);
			ImGui.Dummy(new Vec2(0, 4));
			_linked.Clear();
			DrawBlocks(section.Blocks, () => ImGui.GetContentRegionAvail().X - 4, box: true);
		}
		ImGui.EndChild();
		ImGui.PopStyleColor();
		ImGui.Spacing();
	}

	/// <summary>A mod window's page as a page of the Wiki: its title, and its body drawn by its own Lua, as in its window.</summary>
	private void DrawModPage(CWikiPage page, CModPage modPage)
	{
		float width = ImGui.GetContentRegionAvail().X - 12;
		Coloured(Muted, page.Kind);
		Title(page);
		ImGui.PushStyleColor(ImGuiCol.Text, Muted);
		DrawRuns(page.From, width);
		ImGui.PopStyleColor();
		ImGui.Separator();
		if (_modPages() is not { } pages)
		{
			return;
		}
		if (_player.Length == 0)
		{
			Disabled(_wiki.Words.Text("WIKI_MOD_PAGE_NEEDS_PLAYER", "A mod's page is drawn for the country played; in a game watched there is none."));
			return;
		}
		// The page's name is the part's own, so that each keeps its own scrolling; a page not yet gathered waits, undrawn.
		// It draws in the mod window's font, as in its window.
		ImGui.PushFont(ImGui.GetIO().Fonts.Fonts[0]);
		if (ImGui.BeginChild("modpage_" + modPage.Name, Vec2.Zero) && _modGathered == modPage.Name)
		{
			pages.Draw(modPage, new CCountryTag(_player), _canvas);
		}
		ImGui.EndChild();
		ImGui.PopFont();
	}

	/// <summary>
	/// The mod's page shown gathers what it shows - at once when it is new, and again every two seconds, never while the
	/// game's hours run - and what it ordered as it drew is posted as the player's orders are, as its window does.
	/// </summary>
	private void ServeModPage(CModPage? showing)
	{
		if (showing is null || _modPages() is not { } pages || _player.Length == 0)
		{
			return;
		}
		foreach (OpenHOI3.Sim.Commands.CCommand command in pages.TakePosted())
		{
			_simulation.Post(command);
		}
		if (pages.TakeRefresh())
		{
			_modCollectedAt = 0;
		}
		if (_gameBusy())
		{
			return;
		}
		if (_modGathered != showing.Name || Time.GetTicksMsec() - _modCollectedAt >= ModCollectEvery * 1000.0)
		{
			pages.Collect(_simulation.State, showing, new CCountryTag(_player));
			_modGathered = showing.Name;
			_modCollectedAt = Time.GetTicksMsec();
			// Gathered afresh, the page shows today: a picture of it saved is dated so, not by the day the tab was set.
			Tab.Day = _today;
		}
	}

	private void DrawPage(CWikiPage page)
	{
		// The "Article" and "Talk" tabs over the page; a page of the player's notes drawn whole (CWikiWindowNotes).
		if (DrawNotes(page))
		{
			return;
		}
		if (page.ModPage is { } modPage)
		{
			DrawModPage(page, modPage);
			return;
		}
		if (page.SplitAt > 0)
		{
			DrawFront(page);
			return;
		}
		// The infobox floats at the top right, as an encyclopedia's does: what starts beside it is as wide as what is left,
		// what starts below it takes the page's width. In a narrow window it comes after the lead, centred.
		// About an encyclopedia's 22 em, so that a label and its value seldom wrap.
		float boxWidth = 340f * Em;
		float avail = ImGui.GetContentRegionAvail().X - 12;
		bool infobox = page.HasInfobox;
		bool floating = infobox && avail >= 700 * Em;
		Vec2 top = ImGui.GetCursorPos();
		_fullWidth = avail;
		_narrowWidth = floating ? avail - boxWidth - 16 : avail;
		_floatBottom = 0;
		if (floating)
		{
			ImGui.SetCursorPos(new Vec2(top.X + avail - boxWidth, top.Y));
			DrawInfobox(page, boxWidth);
			_floatBottom = ImGui.GetCursorPosY();
			ImGui.SetCursorPos(top);
		}
		float width = BodyWidth();

		Coloured(Muted, page.Kind);
		if (page.Flag is { } titleFlag && Flag(titleFlag, 36 * Em, 25 * Em))
		{
			ImGui.SameLine();
		}
		// The title wraps at the body's right edge; the map's button stands at that edge, beside the title's last line where
		// that leaves room, else on a line of its own under it - never over the title.
		float right = top.X + width;
		float titleEnd = Title(page, right);
		// A page with a place: the map centred on it, and the window stepped aside to show it; the top bar's button brings the page back.
		if (page.MapProvince > 0 && ShowOnMap is not null)
		{
			string label = _wiki.Words.Text("WIKI_SHOW_ON_MAP", "Show on map");
			float buttonAt = Math.Max(top.X, right - ImGui.CalcTextSize(label).X - ImGui.GetStyle().FramePadding.X * 2);
			if (titleEnd + 12 <= buttonAt)
			{
				ImGui.SameLine(buttonAt);
			}
			else
			{
				ImGui.SetCursorPosX(buttonAt);
			}
			if (ImGui.Button(label + "##map"))
			{
				_mapWanted = page.MapProvince;
			}
			if (ImGui.IsItemHovered())
			{
				Tooltip(_wiki.Words.Text("WIKI_SHOW_ON_MAP_TIP", "Centre the map here and step the window aside; the Wiki button on the top bar brings this page back."));
			}
		}
		ImGui.PushStyleColor(ImGuiCol.Text, Muted);
		DrawRuns(page.From, width);
		ImGui.PopStyleColor();
		DateBar(page);
		Rule(width, 0.35f);
		ImGui.Dummy(new Vec2(0, 4));
		_linked.Clear();
		DrawRuns(page.Lead, BodyWidth(), prose: true);
		if (infobox && !floating)
		{
			ImGui.Dummy(new Vec2(0, 6));
			float box = Math.Min(avail, 340 * Em);
			ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(0, (avail - box) / 2));
			DrawInfobox(page, box);
		}
		DrawContents(page);
		int heading = 0;
		foreach (CWikiSection section in page.Sections)
		{
			DrawSection(section, heading++, statistic: false);
		}
		if (page.Statistics.Count > 0)
		{
			ImGui.Dummy(new Vec2(0, 6));
			Heading(_wiki.Words.Text("WIKI_SECTION_STATISTICS", "Statistics"), EWikiFont.Section, BodyWidth(), rule: true, null, heading++);
			foreach (CWikiSection section in page.Statistics)
			{
				DrawSection(section, heading++, statistic: true);
			}
		}
		// The Trivia chapter, after the statistics and drawn as they are (CWikiPage.Trivia).
		if (page.Trivia.Count > 0)
		{
			ImGui.Dummy(new Vec2(0, 6));
			Heading(CWikiTrivia.Heading(_wiki.Words), EWikiFont.Section, BodyWidth(), rule: true, null, heading++);
			foreach (CWikiSection section in page.Trivia)
			{
				DrawSection(section, heading++, statistic: true);
			}
		}
		// Its succession and navigation boxes, under no heading, after the trivia (CWikiPage.Footer).
		if (page.Footer.Count > 0)
		{
			ImGui.Dummy(new Vec2(0, 10));
			DrawBlocks(page.Footer, BodyWidth);
		}
		// Its categories, a line at its foot under a faint rule, as an encyclopedia's (CWikiPage.Categories).
		if (page.Categories.Count > 0)
		{
			ImGui.Dummy(new Vec2(0, 10));
			Rule(BodyWidth(), 0.25f);
			var line = new List<CWikiRun> { new(_wiki.Words.Text("WIKI_CATEGORIES", "Categories: "), Muted: true) };
			line.AddRange(page.Categories);
			DrawRuns(line, BodyWidth());
		}
		// A page shorter than its infobox still scrolls to the box's foot.
		if (ImGui.GetCursorPosY() < _floatBottom)
		{
			ImGui.SetCursorPosY(_floatBottom);
			ImGui.Dummy(Vec2.Zero);
		}
		_floatBottom = 0;
	}

	/// <summary>The item just drawn as a link: the hand over it; a click follows it, a middle or Ctrl click opens it in a tab.</summary>
	private void Clickable(CWikiAddress target, string title)
	{
		if (ImGui.IsItemHovered())
		{
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
		}
		if (ImGui.IsItemClicked(ImGuiMouseButton.Middle) || (ImGui.GetIO().KeyCtrl && ImGui.IsItemClicked(ImGuiMouseButton.Left)))
		{
			_goNew = (target, title, ImGui.GetIO().KeyShift);
		}
		else if (ImGui.IsItemClicked(ImGuiMouseButton.Left))
		{
			_go = target;
		}
	}

	/// <summary>
	/// The contents, under the lead: a box that folds, its sections numbered and the statistics' under theirs, a click on
	/// one scrolling to its heading where it was last drawn. Shut on a short page, open on one of five sections or more,
	/// and as its reader left it after; none on a page of fewer than two.
	/// </summary>
	private void DrawContents(CWikiPage page)
	{
		int count = page.Sections.Count + page.Statistics.Count + page.Trivia.Count;
		if (count < 2)
		{
			return;
		}
		CWikiWords w = _wiki.Words;
		bool open = (count >= 5) != Expanded("contents");
		ImGui.Dummy(new Vec2(0, 6));
		string label = w.Text("WIKI_CONTENTS", "Contents");
		float wide = Math.Min(BodyWidth(), Math.Max(260 * Em, page.Sections.Concat(page.Statistics).Concat(page.Trivia)
			.Select(s => ImGui.CalcTextSize(s.Heading).X).DefaultIfEmpty(0).Max() + 70 * Em));
		ImGui.PushStyleColor(ImGuiCol.ChildBg, new Vec4(1f, 1f, 1f, 0.04f));
		if (ImGui.BeginChild("ohp_contents", new Vec2(wide, 0), ImGuiChildFlags.Borders | ImGuiChildFlags.AutoResizeY))
		{
			float line = ImGui.GetTextLineHeight();
			Vec2 at = ImGui.GetCursorScreenPos();
			PushFont(EWikiFont.Bold);
			float labelWide = ImGui.CalcTextSize(label).X;
			ImGui.PopFont();
			if (ImGui.InvisibleButton("contents", new Vec2(line + 4 + labelWide, line + 2)))
			{
				Flip("contents");
				open = !open;
			}
			if (ImGui.IsItemHovered())
			{
				ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
			}
			Triangle(at + new Vec2(1, line * 0.2f + 1), line * 0.6f, open, ImGui.GetColorU32(Amber));
			PushFont(EWikiFont.Bold);
			ImGui.GetWindowDrawList().AddText(at + new Vec2(line + 4, 1), ImGui.GetColorU32(ImGuiCol.Text), label);
			ImGui.PopFont();
			if (open)
			{
				int heading = 0;
				void Entry(string number, string text, float indent)
				{
					int index = heading++;
					ImGui.SetCursorPosX(ImGui.GetCursorPosX() + indent);
					Coloured(Muted, number);
					ImGui.SameLine(ImGui.GetCursorPosX() + indent + 34 * Em);
					Coloured(LinkColour, text);
					if (ImGui.IsItemHovered())
					{
						ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
					}
					if (ImGui.IsItemClicked(ImGuiMouseButton.Left) && index < Tab.HeadingY.Count)
					{
						Tab.ScrollWanted = Math.Max(0, Tab.HeadingY[index] - 4);
					}
				}
				for (int i = 0; i < page.Sections.Count; i++)
				{
					Entry((i + 1).ToString(), page.Sections[i].Heading, 0);
				}
				if (page.Statistics.Count > 0)
				{
					int chapter = page.Sections.Count + 1;
					Entry(chapter.ToString(), w.Text("WIKI_SECTION_STATISTICS", "Statistics"), 0);
					for (int i = 0; i < page.Statistics.Count; i++)
					{
						Entry($"{chapter}.{i + 1}", page.Statistics[i].Heading, 16 * Em);
					}
				}
				if (page.Trivia.Count > 0)
				{
					int chapter = page.Sections.Count + (page.Statistics.Count > 0 ? 2 : 1);
					Entry(chapter.ToString(), CWikiTrivia.Heading(w), 0);
					for (int i = 0; i < page.Trivia.Count; i++)
					{
						Entry($"{chapter}.{i + 1}", page.Trivia[i].Heading, 16 * Em);
					}
				}
			}
		}
		ImGui.EndChild();
		ImGui.PopStyleColor();
	}

	/// <summary>
	/// A heading, in its font, with a faint rule under it at the body's width where it is a section's; where it stands
	/// down the page noted, for the contents.
	/// </summary>
	private void Heading(string text, EWikiFont font, float width, bool rule, CWikiSection? section, int index)
	{
		ImGui.Dummy(new Vec2(0, rule ? 10 : 6));
		float y = ImGui.GetCursorScreenPos().Y - _pageScreenTop;
		List<float> headings = Tab.HeadingY;
		while (headings.Count <= index)
		{
			headings.Add(0);
		}
		headings[index] = y;
		PushFont(font);
		if (section is not null)
		{
			MarkLine(section, EWikiFindIn.Heading, text, ImGui.GetCursorScreenPos());
		}
		ImGui.TextUnformatted(text);
		ImGui.PopFont();
		if (rule)
		{
			Rule(width, 0.35f);
		}
	}

	/// <summary>A faint line across a width, not across the window: the infobox may stand beside it.</summary>
	private static void Rule(float width, float alpha)
	{
		Vec2 at = ImGui.GetCursorScreenPos();
		ImGui.GetWindowDrawList().AddLine(at, at + new Vec2(width, 0), ImGui.GetColorU32(new Vec4(1f, 1f, 1f, alpha)));
		ImGui.Dummy(new Vec2(0, 3));
	}

	/// <summary>A section: a heading with a rule under it, or a statistic's, smaller and bold with none; its blocks under it.</summary>
	private void DrawSection(CWikiSection section, int index, bool statistic)
	{
		Heading(section.Heading, statistic ? EWikiFont.Minor : EWikiFont.Section, BodyWidth(), rule: !statistic, section, index);
		_linked.Clear();
		DrawBlocks(section.Blocks, BodyWidth);
	}

	/// <summary>The width of the body where the next block starts: narrower beside the floating infobox.</summary>
	private float BodyWidth() => ImGui.GetCursorPosY() < _floatBottom ? _narrowWidth : _fullWidth;

	/// <summary>
	/// A part of the page that opens and shuts, by its number on the page (<see cref="CWikiFind.Parts"/>): the same for the
	/// same part however much else is open, and when the page is made again as it was.
	/// </summary>
	private string PartKey(object part)
	{
		if (_drawing is { } page && _parts.GetValue(page, CWikiFind.Parts).TryGetValue(part, out int number))
		{
			return "p" + number;
		}
		return "x" + RuntimeHelpers.GetHashCode(part);
	}

	/// <summary>Whether a part of the page drawn - a fold, a list or a table's rows, an event's text, the contents - has been flipped from how it opens.</summary>
	private bool Expanded(string what) => _drawing is { } page && Tab.Expanded.Contains(page.Address + "#" + what);

	private void Flip(string what)
	{
		if (_drawing is not { } page)
		{
			return;
		}
		string key = page.Address + "#" + what;
		if (!Tab.Expanded.Add(key))
		{
			Tab.Expanded.Remove(key);
		}
	}

	/// <summary>A section's blocks in order, each at the width it starts at, a small gap after each.</summary>
	private void DrawBlocks(IEnumerable<CWikiBlock> blocks, Func<float> width, bool box = false)
	{
		foreach (CWikiBlock block in blocks)
		{
			// A front page's box is no article: each paragraph of it links what it names, "Full article…" too.
			if (box)
			{
				_linked.Clear();
			}
			if (block.Subheading is not null)
			{
				ImGui.Dummy(new Vec2(0, 2));
				MarkLine(block, EWikiFindIn.Subheading, block.Subheading, ImGui.GetCursorScreenPos());
				Coloured(Amber, block.Subheading);
			}
			if (block.Headline is { } headline)
			{
				// A paper's headline: the lead's in a section heading's face, the others' a size below.
				ImGui.Dummy(new Vec2(0, headline.Lead ? 2 : 6));
				PushFont(headline.Lead ? EWikiFont.Section : EWikiFont.Minor);
				DrawRuns(headline.Runs, width());
				ImGui.PopFont();
				ImGui.Dummy(new Vec2(0, 1));
			}
			if (block.Paragraph is not null)
			{
				DrawRuns(block.Paragraph, width(), prose: true);
			}
			if (block.Timeline is { } timeline)
			{
				DrawTimeline(timeline, width());
			}
			if (block.List is { } list)
			{
				DrawList(list, width());
			}
			if (block.Table is not null)
			{
				DrawTable(block.Table, width());
			}
			if (block.Chart is not null)
			{
				DrawChart(block.Chart, width());
			}
			if (block.Fold is { } fold)
			{
				DrawFold(fold, width);
			}
			if (block.MapStrip is { } strip)
			{
				DrawMapStrip(strip, width());
			}
			if (block.MapSlider is { } slider)
			{
				DrawMapSlider(slider, width());
			}
			if (block.Note is not null)
			{
				DrawRuns(PlainText(block, block.Note), width(), holder: block, @in: EWikiFindIn.Note);
			}
			ImGui.Dummy(new Vec2(0, 3));
		}
	}

	/// <summary>A plain text of a part - a note, an event's text - as one muted run, made once a page, to be drawn and marked as runs are.</summary>
	private List<CWikiRun> PlainText(object holder, string text) =>
		_plainTexts.GetValue(holder, _ => new List<CWikiRun> { new(text, Muted: true) });

	/// <summary>A small triangle, pointing right (shut) or down (open), in a square of a size at a point of the screen.</summary>
	private static void Triangle(Vec2 at, float size, bool open, uint colour)
	{
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		if (open)
		{
			draw.AddTriangleFilled(at + new Vec2(0, size * 0.25f), at + new Vec2(size, size * 0.25f), at + new Vec2(size / 2, size * 0.9f), colour);
		}
		else
		{
			draw.AddTriangleFilled(at + new Vec2(size * 0.2f, 0), at + new Vec2(size * 0.2f, size), at + new Vec2(size * 0.95f, size / 2), colour);
		}
	}

	/// <summary>"Show all N" under what shows some of its rows first, "Show fewer" once it shows them all: a click flips it.</summary>
	private void ShowMore(string what, int count, bool all)
	{
		string label = all ? _wiki.Words.Text("WIKI_SHOW_FEWER", "Show fewer")
			: _wiki.Words.Text("WIKI_SHOW_ALL", "Show all $N$", ("N", CWikiWords.Figure(count)));
		Coloured(LinkColour, label);
		if (ImGui.IsItemHovered())
		{
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
		}
		if (ImGui.IsItemClicked(ImGuiMouseButton.Left))
		{
			Flip(what);
		}
	}

	/// <summary>
	/// A heading that opens and shuts the blocks under it: a triangle, the label in amber, a muted count. A fold inside
	/// another's blocks is drawn a step in, with what it holds, so that a tree of them - an order of battle - reads as one.
	/// </summary>
	private void DrawFold(CWikiFold fold, Func<float> width)
	{
		string what = PartKey(fold);
		bool open = fold.Open != Expanded(what);
		bool nested = _foldDepth > 0;
		float indent = FoldIndent * Em;
		if (nested)
		{
			ImGui.Indent(indent);
		}
		ImGui.Dummy(new Vec2(0, 2));
		float line = ImGui.GetTextLineHeight();
		Vec2 at = ImGui.GetCursorScreenPos();
		float wide = line + 4 + ImGui.CalcTextSize(fold.Label).X + (fold.Count.Length > 0 ? 10 + ImGui.CalcTextSize(fold.Count).X : 0);
		if (ImGui.InvisibleButton(what, new Vec2(Math.Max(wide, 1), line + 2)))
		{
			Flip(what);
			open = !open;
		}
		if (ImGui.IsItemHovered())
		{
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
		}
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		Triangle(at + new Vec2(1, line * 0.2f + 1), line * 0.6f, open, ImGui.GetColorU32(Amber));
		MarkLine(fold, EWikiFindIn.Label, fold.Label, at + new Vec2(line + 4, 1));
		draw.AddText(at + new Vec2(line + 4, 1), ImGui.GetColorU32(Amber), fold.Label);
		if (fold.Count.Length > 0)
		{
			draw.AddText(at + new Vec2(line + 14 + ImGui.CalcTextSize(fold.Label).X, 1), ImGui.GetColorU32(Muted), fold.Count);
		}
		// A fold that has a page of its own - a year's, a navbox row's - links to it after its count; its heading still opens
		// and shuts it. The link does not say the heading's words again: "Polish campaign · main article".
		if (fold.Link is { } foldPage)
		{
			Vec2 next = ImGui.GetCursorScreenPos();
			ImGui.SetCursorScreenPos(at + new Vec2(wide + 14, 1));
			string see = _wiki.Words.Text("WIKI_FOLD_MAIN_ARTICLE", "· main article");
			Coloured(LinkColour, see);
			Clickable(foldPage, fold.Label);
			ImGui.SetCursorScreenPos(next);
		}
		if (open)
		{
			_foldDepth++;
			DrawBlocks(fold.Blocks, nested ? () => width() - indent : width);
			_foldDepth--;
		}
		if (nested)
		{
			ImGui.Unindent(indent);
		}
	}

	/// <summary>
	/// Dated entries as two columns - the date muted, left blank where the entry before gave it, and the entry hanging
	/// beside it - with no gap between them. An entry with a text opens to it below, under a triangle; shut, it costs no line.
	/// </summary>
	private void DrawTimeline(CWikiTimeline timeline, float width)
	{
		string what = PartKey(timeline);
		bool all = timeline.Cap <= 0 || Expanded(what);
		// At least as wide as the widest day of a month, so that the years of one history line up one under another.
		float when = Math.Min(width * 0.4f, Math.Max(ImGui.CalcTextSize("30 September").X,
			timeline.Entries.Select(e => ImGui.CalcTextSize(e.When).X).DefaultIfEmpty(0).Max()) + 14);
		float left = ImGui.GetCursorPosX(), line = ImGui.GetTextLineHeight();
		string? last = null;
		int shown = 0;
		foreach (CWikiEntry entry in timeline.Entries)
		{
			if (!all && shown == timeline.Cap)
			{
				break;
			}
			shown++;
			float y = ImGui.GetCursorPosY(), whenBottom = y;
			if (entry.When != last)
			{
				ImGui.PushStyleColor(ImGuiCol.Text, entry.WhenLink is null ? Muted : LinkColour);
				Wrapped(entry.When, left + when - 6);
				ImGui.PopStyleColor();
				if (entry.WhenLink is { } whenPage)
				{
					Clickable(whenPage, entry.When);
				}
				whenBottom = ImGui.GetCursorPosY();
			}
			last = entry.When;
			float text = left + when;
			ImGui.SetCursorPos(new Vec2(text, y));
			if (entry.Detail is { } detail)
			{
				string key = PartKey(entry);
				bool open = Expanded(key);
				Vec2 at = ImGui.GetCursorScreenPos();
				ImGui.Dummy(new Vec2(line, line));
				bool clicked = ImGui.IsItemClicked(ImGuiMouseButton.Left);
				Triangle(at + new Vec2(1, line * 0.2f), line * 0.6f, open, ImGui.GetColorU32(LinkColour));
				ImGui.SetCursorPos(new Vec2(text + line + 2, y));
				DrawRuns(entry.Runs, width - when - line - 2, prose: false, toggle: true);
				if (clicked || _plainClicked)
				{
					Flip(key);
					open = !open;
				}
				if (open)
				{
					DrawDetail(entry, detail, text + line + 2, left + width);
				}
			}
			else
			{
				DrawRuns(entry.Runs, width - when);
			}
			if (ImGui.GetCursorPosY() < whenBottom)
			{
				ImGui.SetCursorPosY(whenBottom);
				ImGui.Dummy(Vec2.Zero);
			}
			ImGui.SetCursorPosX(left);
		}
		if (timeline.Cap > 0 && timeline.Entries.Count > timeline.Cap)
		{
			ImGui.SetCursorPosX(left + when);
			ShowMore(what, timeline.Entries.Count, all);
		}
	}

	/// <summary>A longer text opened under its entry or run: muted, wrapped, from a column to the right edge, a faint bar beside it.</summary>
	private void DrawDetail(object holder, string detail, float from, float to)
	{
		ImGui.SetCursorPosX(from + 8);
		Vec2 top = ImGui.GetCursorScreenPos();
		DrawRuns(PlainText(holder, detail), to - 4 - (from + 8), holder: holder, @in: EWikiFindIn.Detail);
		float bottom = ImGui.GetCursorScreenPos().Y - 2;
		ImGui.GetWindowDrawList().AddLine(new Vec2(top.X - 6, top.Y), new Vec2(top.X - 6, bottom), ImGui.GetColorU32(new Vec4(1f, 1f, 1f, 0.18f)), 2f);
		ImGui.Dummy(new Vec2(0, 3));
	}

	/// <summary>
	/// Items: inline, one flowing line of them, the rest behind "and N more"; or a bullet each, hanging, with no gap
	/// between them, the rest behind "Show all". Names in them are links, countries with their flags.
	/// </summary>
	private void DrawList(CWikiList list, float width)
	{
		string what = PartKey(list);
		bool capped = list.Cap > 0 && list.Items.Count > list.Cap;
		bool all = !capped || Expanded(what);
		var items = all ? list.Items : list.Items.Take(list.Cap).ToList();
		float left = ImGui.GetCursorPosX();
		if (list.Inline)
		{
			// The items one after another, each its own runs, so that what is found in one is marked in it.
			float x = left;
			for (int i = 0; i < items.Count; i++)
			{
				if (i > 0)
				{
					ImGui.SetCursorPos(new Vec2(_endX, _endY));
					ImGui.TextUnformatted(",");
					x = _endX + ImGui.CalcTextSize(", ").X;
					ImGui.SetCursorPos(new Vec2(x, _endY));
				}
				DrawInline(items[i], left, width);
			}
			if (capped)
			{
				string label = all ? " " + _wiki.Words.Text("WIKI_SHOW_FEWER", "Show fewer")
					: " " + _wiki.Words.Text("WIKI_AND_N_MORE", "and $N$ more", ("N", CWikiWords.Figure(list.Items.Count - items.Count)));
				float wide = ImGui.CalcTextSize(label).X;
				Vec2 at = _endX + wide > left + width ? new Vec2(left, _endY + ImGui.GetTextLineHeightWithSpacing()) : new Vec2(_endX, _endY);
				ImGui.SetCursorPos(at);
				_endY = at.Y;
				Coloured(LinkColour, label);
				if (ImGui.IsItemHovered())
				{
					ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
				}
				if (ImGui.IsItemClicked(ImGuiMouseButton.Left))
				{
					Flip(what);
				}
			}
			ImGui.SetCursorPos(new Vec2(left, _endY + ImGui.GetTextLineHeightWithSpacing()));
			ImGui.Dummy(Vec2.Zero);
			return;
		}
		float bullet = 14 * Em;
		foreach (List<CWikiRun> item in items)
		{
			float y = ImGui.GetCursorPosY();
			Coloured(Muted, "•");
			ImGui.SetCursorPos(new Vec2(left + bullet, y));
			DrawRuns(item, width - bullet);
			ImGui.SetCursorPosX(left);
		}
		if (capped)
		{
			ImGui.SetCursorPosX(left + bullet);
			ShowMore(what, list.Items.Count, all);
		}
	}

	/// <summary>An inline list's item, from where the item before ended, wrapping at the list's left: drawn as runs from that point.</summary>
	private void DrawInline(List<CWikiRun> item, float left, float width)
	{
		float startX = ImGui.GetCursorPosX();
		DrawRuns(item, width, startX: startX, wrapLeft: left);
	}

	private void DrawInfobox(CWikiPage page, float width)
	{
		ImGui.PushStyleColor(ImGuiCol.ChildBg, new Vec4(1f, 1f, 1f, 0.04f));
		if (ImGui.BeginChild("ohp_infobox", new Vec2(width, 0), ImGuiChildFlags.Borders | ImGuiChildFlags.AutoResizeY))
		{
			float inner = ImGui.GetContentRegionAvail().X;
			// Its title wrapped inside the box, each line centred.
			PushFont(EWikiFont.Minor);
			WrappedLines(page, EWikiFindIn.InfoboxTitle, page.InfoboxTitle, inner, centre: true, Amber);
			ImGui.PopFont();
			if (page.InfoboxFlag is { } flag)
			{
				ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (inner - 138 * Em) / 2);
				Flag(flag, 138 * Em, 96 * Em);
			}
			if (page.Picture is { } picture && _texture(picture) is { } texture)
			{
				// A counter's symbol without its frame, as a text draws one (CCounterIcons); a portrait whole, 150 high.
				Vector2 size = texture.GetSize();
				Vec2 uv0 = page.PictureSymbol ? new Vec2(CCounterIcons.Left, CCounterIcons.Top) : Vec2.Zero;
				Vec2 uv1 = page.PictureSymbol ? new Vec2(CCounterIcons.Right, CCounterIcons.Bottom) : Vec2.One;
				float aspect = size.X * (uv1.X - uv0.X) / Math.Max(1f, size.Y * (uv1.Y - uv0.Y));
				Vec2 shown = page.PictureSymbol ? new Vec2(120, 120 / aspect) * Em : new Vec2(150 * aspect, 150) * Em;
				// A wide picture - an event's, some twice as wide as high - no wider than the box.
				if (shown.X > inner)
				{
					shown *= inner / shown.X;
				}
				ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(0, (inner - shown.X) / 2));
				Widgets.Image(texture, shown, uv0, uv1);
			}
			// Its map under the picture or the flag, as an encyclopedia's location map comes under its image.
			if (page.InfoboxMap is { } map && !(_carding && _cardMapLeft))
			{
				DrawInfoboxMap(map, inner);
			}
			// The labels' column as wide as its widest label, within a third and nearly half the box: "Industrial Capacity"
			// beside its figure, not over it; a label longer still has its value under it.
			PushFont(EWikiFont.Bold);
			float widestLabel = page.Infobox.Where(r => !r.Band && r.Left is null && r.Label.Length > 0)
				.Select(r => ImGui.CalcTextSize(r.Label).X).DefaultIfEmpty(0).Max();
			ImGui.PopFont();
			float labels = Math.Clamp((widestLabel + 12 * Em) / Math.Max(1, inner), 0.30f, 0.47f);
			// Columns are placed from the box's inside edge, not its outer one: a value's column once began its padding short.
			float left = ImGui.GetCursorPosX();
			foreach (CWikiInfoRow row in page.Infobox)
			{
				if (row.Band)
				{
					ImGui.Spacing();
					float bandWide = ImGui.CalcTextSize(row.Label).X;
					ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(0, (inner - bandWide) / 2));
					MarkLine(row, EWikiFindIn.InfoLabel, row.Label, ImGui.GetCursorScreenPos());
					Coloured(Amber, row.Label);
				}
				else if (row.Left is not null && row.Right is not { Count: > 0 })
				{
					// A row with nothing on its right - a list in the main page's box - takes the box's width.
					DrawRuns(row.Left, inner);
				}
				else if (row.Left is not null)
				{
					float half = inner / 2 - 6 * Em;
					ImGui.BeginGroup();
					DrawRuns(row.Left, half);
					ImGui.EndGroup();
					ImGui.SameLine(left + inner / 2 + 6 * Em);
					ImGui.BeginGroup();
					DrawRuns(row.Right!, half);
					ImGui.EndGroup();
				}
				else
				{
					PushFont(EWikiFont.Bold);
					float labelWide = ImGui.CalcTextSize(row.Label).X;
					ImGui.PopFont();
					BoldText(row.Label, ImGui.GetStyle().Colors[(int)ImGuiCol.Text], row, EWikiFindIn.InfoLabel);
					// A label too long for its column - "Territorial changes" - has its value under it, indented. A gap of
					// a quarter of the text's size is enough: "Head of government" once went under at twice that.
					if (labelWide + 4 * Em < inner * labels)
					{
						ImGui.SameLine(left + inner * labels);
					}
					else
					{
						ImGui.SetCursorPosX(ImGui.GetCursorPosX() + inner * labels);
					}
					ImGui.BeginGroup();
					DrawRuns(row.Value!, inner * (1 - labels));
					ImGui.EndGroup();
				}
			}
			// A right click on it offers its card.
			if (!_carding && ImGui.IsMouseClicked(ImGuiMouseButton.Right) && ImGui.IsWindowHovered(ImGuiHoveredFlags.ChildWindows | ImGuiHoveredFlags.AllowWhenBlockedByActiveItem))
			{
				_cardMenuWanted = true;
			}
		}
		ImGui.EndChild();
		ImGui.PopStyleColor();
	}

	private bool Flag(string tag, float w, float h)
	{
		if (_texture($"gfx/flags/{tag}.tga") is { } flag)
		{
			Widgets.Image(flag, new Vec2(w, h));
			return true;
		}
		return false;
	}

	/// <summary>
	/// The pages linked so far in the paragraph group being drawn: in running text a page is linked the first time it is
	/// named, as an encyclopedia does, and plain after.
	/// </summary>
	private readonly HashSet<CWikiAddress> _linked = new();

	/// <summary>A text drawn bold, in the bold of the typeface, marked where it was found.</summary>
	private void BoldText(string text, Vec4 colour, object? holder = null, EWikiFindIn @in = EWikiFindIn.Heading)
	{
		PushFont(EWikiFont.Bold);
		if (holder is not null)
		{
			MarkLine(holder, @in, text, ImGui.GetCursorScreenPos());
		}
		Coloured(colour, text);
		ImGui.PopFont();
	}

	/// <summary>A run's words, by its lines: each word with the space after it, split once a page.</summary>
	private string[][] Words(CWikiRun run) => _words.GetValue(run, r => r.Text.Split('\n')
		.Select(line => System.Text.RegularExpressions.Regex.Split(line, "(?<= )").Where(t => t.Length > 0).ToArray()).ToArray());

	/// <summary>
	/// Runs as flowing text, wrapped at a width: word by word, a link's words each a link, a flag before a country's name,
	/// a run with a longer text behind it a node that opens to it. In <paramref name="prose"/> - a lead or a section's
	/// paragraphs - no flags, and each page linked once; in a table, a list, a timeline or the infobox, flags before
	/// countries and every link a link. A run with a longer text is a triangle and its words, inline; opened, its text is
	/// drawn under the paragraph. With <paramref name="toggle"/>, a click on words that are no link is noted
	/// (<see cref="_plainClicked"/>) for the caller. A link's click follows it; with Ctrl, or the middle button, it opens
	/// in a tab of its own; held under the mouse, its preview shows. What find in page found in the runs - their texts
	/// read as one, <paramref name="holder"/>'s - is marked behind the words. <paramref name="startX"/> starts the first
	/// line further along than <paramref name="wrapLeft"/>, where the lines after it start: an inline list's item.
	/// </summary>
	private void DrawRuns(IReadOnlyList<CWikiRun> runs, float width, bool prose = false, bool toggle = false, object? holder = null,
		EWikiFindIn @in = EWikiFindIn.Runs, float startX = float.NaN, float wrapLeft = float.NaN)
	{
		// Each piece placed where this keeps count - x along the line, y the line's top - and never by the library's own
		// same-line rule, which a wrapped line once drew over the line before.
		float left = float.IsNaN(wrapLeft) ? ImGui.GetCursorPosX() : wrapLeft, right = left + width;
		float x = float.IsNaN(startX) ? left : startX, y = ImGui.GetCursorPosY();
		float line = ImGui.GetTextLineHeightWithSpacing();
		float flagWide = 26 * Em;
		bool any = false;
		_plainClicked = false;
		List<string>? opened = null;
		List<object>? openedBy = null;
		List<(int Start, int End, bool Current)>? marks = Marks(holder ?? runs, @in);
		bool ctrl = ImGui.GetIO().KeyCtrl;
		int offset = 0;
		void NewLine()
		{
			x = left;
			y += line;
		}
		void At(float itemWidth, bool glued = false)
		{
			if (!glued && x > left && x + itemWidth > right + 1)
			{
				NewLine();
			}
			ImGui.SetCursorPos(new Vec2(x, y));
			any = true;
		}
		foreach (CWikiRun run in runs)
		{
			// A sparkline: the figure before it over time, a word's size, what it is on hover.
			if (run.Spark is { } spark)
			{
				float wide = (float)CWikiSpark.Width * Em, high = ImGui.GetTextLineHeight();
				// On the figure's line where it fits; else the next line, never out past the column into the infobox.
				At(wide + 6 * Em);
				CWikiChartPainter.Spark(spark, ImGui.GetCursorScreenPos() + new Vec2(3 * Em, high * 0.15f), wide, high * 0.75f);
				ImGui.Dummy(new Vec2(wide + 6 * Em, high));
				if (ImGui.IsItemHovered())
				{
					Tooltip(spark.Tip);
				}
				x += wide + 6 * Em;
				continue;
			}
			// A country as its flag alone, its name on hover: for a narrow column. It counts for nothing in what find reads.
			if (run.FlagOnly && run.Flag is { } only && _texture($"gfx/flags/{only}.tga") is not null)
			{
				At(flagWide);
				ImGui.SetCursorPos(new Vec2(x, y + 1));
				Flag(only, 22 * Em, 15 * Em);
				if (ImGui.IsItemHovered())
				{
					Tooltip(run.Text);
					if (run.Link is not null)
					{
						ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
					}
				}
				if (run.Link is { } flagLink)
				{
					if (ImGui.IsItemClicked(ImGuiMouseButton.Middle) || (ctrl && ImGui.IsItemClicked(ImGuiMouseButton.Left)))
					{
						_goNew = (flagLink, run.Text, ImGui.GetIO().KeyShift);
					}
					else if (ImGui.IsItemClicked(ImGuiMouseButton.Left))
					{
						_go = flagLink;
					}
				}
				x += flagWide;
				continue;
			}
			// A flag alone with no flag to draw is its name, which find does not read: not marked, and counted for nothing.
			bool counted = !run.FlagOnly;
			if (run.Flag is { } flag && !prose)
			{
				At(flagWide);
				ImGui.SetCursorPos(new Vec2(x, y + 1));
				Flag(flag, 22 * Em, 15 * Em);
				x += flagWide;
			}
			// An entry that opens to a longer text: a triangle before its words, which open and shut it. Kept by the page and
			// the run's place, which do not change while the page is read.
			string? detailKey = null;
			bool detailOpen = false;
			if (run.Detail is not null)
			{
				detailKey = PartKey(run);
				detailOpen = Expanded(detailKey);
				float size = ImGui.GetTextLineHeight();
				At(size + 2 + ImGui.CalcTextSize(run.Text.Split(' ')[0]).X);
				Triangle(ImGui.GetCursorScreenPos() + new Vec2(1, size * 0.2f), size * 0.6f, detailOpen, ImGui.GetColorU32(LinkColour));
				ImGui.Dummy(new Vec2(size, size));
				if (ImGui.IsItemClicked(ImGuiMouseButton.Left))
				{
					Flip(detailKey);
					detailOpen = !detailOpen;
				}
				x += size + 2;
			}
			// A link named again in running text is plain; the words of a link are kept to underline it whole on hover.
			CWikiAddress? link = run.Link is { } named && (!prose || _linked.Add(named)) ? named : null;
			var wordRects = new List<(Vec2 Min, Vec2 Max)>();
			bool hovered = false, clicked = false, middle = false;
			bool bold = run.Bold && link is null && detailKey is null;
			if (bold)
			{
				PushFont(EWikiFont.Bold);
			}
			string[][] lines = Words(run);
			int at = offset;
			for (int l = 0; l < lines.Length; l++)
			{
				if (l > 0)
				{
					NewLine();
					at++;
				}
				bool first = l == 0;
				foreach (string word in lines[l])
				{
					float wide = ImGui.CalcTextSize(word).X;
					// A stop or a comma after a link stays on the link's line, and so does a possessive: "Germany's".
					At(wide, glued: first && ".,;:)!?'’".Contains(word[0]));
					first = false;
					if (counted)
					{
						Mark(marks, word, at, ImGui.GetCursorScreenPos());
					}
					if (link is not null || detailKey is not null)
					{
						Coloured(LinkColour, word);
						wordRects.Add((ImGui.GetItemRectMin(), ImGui.GetItemRectMin() + ImGui.CalcTextSize(word.TrimEnd())));
						hovered |= ImGui.IsItemHovered();
						clicked |= ImGui.IsItemClicked(ImGuiMouseButton.Left);
						middle |= ImGui.IsItemClicked(ImGuiMouseButton.Middle);
					}
					else
					{
						if (run.Change != 0)
						{
							// A line a comparison shows changed, on red where gone and on green where new (section 9).
							Vec2 corner = ImGui.GetCursorScreenPos();
							ImGui.GetWindowDrawList().AddRectFilled(corner, corner + ImGui.CalcTextSize(word), ImGui.GetColorU32(run.Change < 0 ? DiffGone : DiffNew));
						}
						if (run.Muted)
						{
							Coloured(Muted, word);
						}
						else
						{
							ImGui.TextUnformatted(word);
						}
						if (toggle)
						{
							_plainClicked |= ImGui.IsItemClicked(ImGuiMouseButton.Left);
							if (ImGui.IsItemHovered())
							{
								ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
							}
						}
					}
					x += wide;
					at += word.Length;
				}
			}
			offset += counted ? run.Text.Length : 0;
			if (bold)
			{
				ImGui.PopFont();
			}
			if (link is { } target && (middle || (clicked && ctrl)))
			{
				_goNew = (target, run.Text, ImGui.GetIO().KeyShift);
			}
			else if (clicked && link is { } followed)
			{
				_go = followed;
			}
			else if (clicked && detailKey is not null)
			{
				Flip(detailKey);
				detailOpen = !detailOpen;
			}
			if (detailOpen)
			{
				(opened ??= new()).Add(run.Detail!);
				(openedBy ??= new()).Add(run);
			}
			if (hovered)
			{
				ImDrawListPtr draw = ImGui.GetWindowDrawList();
				uint under = ImGui.GetColorU32(LinkColour);
				foreach ((Vec2 min, Vec2 max) in wordRects)
				{
					draw.AddLine(new Vec2(min.X, max.Y), new Vec2(max.X, max.Y), under);
				}
				ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
				if (link is { } previewed)
				{
					_hoverNow = (previewed, run.Text);
				}
			}
		}
		_endX = x;
		_endY = y;
		// Below the last line, so what follows starts under it; then the texts opened in it.
		ImGui.SetCursorPos(new Vec2(left, y + (any ? line : 0)));
		ImGui.Dummy(new Vec2(0, 0));
		for (int i = 0; i < (opened?.Count ?? 0); i++)
		{
			DrawDetail(openedBy![i], opened![i], left + 8, right);
			ImGui.SetCursorPosX(left);
		}
	}

	/// <summary>A table's rows that are no total, in its order: the rows shown first, and sorted.</summary>
	private int[] Body(CWikiTable table) =>
		_bodies.GetValue(table, t => Enumerable.Range(0, t.Rows.Count).Where(i => !t.Rows[i].Total).ToArray());

	/// <summary>
	/// Where a table's sort is kept: the page, the table's place on it and its headings - so that a sort left on one table
	/// is not taken up by another that comes to stand in its place, as when the page gains a part before it.
	/// </summary>
	private string SortKey(CWikiTable table, string what) =>
		(_drawing is { } page ? page.Address + "#" : "") + what + "#" + _headings.GetValue(table, t => string.Join("|", t.Columns.Select(c => c.Header)));

	/// <summary>Each sortable table's headings joined, made once a table and not at each frame's draw.</summary>
	private readonly System.Runtime.CompilerServices.ConditionalWeakTable<CWikiTable, string> _headings = new();

	/// <summary>A table's body rows in the order shown: as its reader sorted it, kept by the page and the table's place, else as made.</summary>
	private int[] Order(CWikiTable table, string key)
	{
		int[] body = Body(table);
		bool sortable = table.Sortable && table.Keys.Count == table.Rows.Count;
		if (!sortable || _drawing is null || !Tab.Sorted.TryGetValue(SortKey(table, key), out var sorted))
		{
			return body;
		}
		if (_orders.TryGetValue(table, out Tuple<int, bool, int[]>? kept) && kept.Item1 == sorted.Column && kept.Item2 == sorted.Down)
		{
			return kept.Item3;
		}
		int column = sorted.Column;
		// A kept sort by a column the table does not have sorts nothing: never a key read past a row's end.
		if (column < 0 || column >= table.Columns.Count || body.Any(i => column >= table.Keys[i].Length))
		{
			return body;
		}
		int[] order = body
			.OrderBy(i => table.Keys[i][column], Comparer<IComparable>.Create((a, b) => a is string x && b is string y
				? string.Compare(x, y, StringComparison.CurrentCultureIgnoreCase) : a.CompareTo(b))).ToArray();
		if (sorted.Down)
		{
			Array.Reverse(order);
		}
		_orders.AddOrUpdate(table, Tuple.Create(sorted.Column, sorted.Down, order));
		return order;
	}

	/// <summary>A cell's text as one string, made once a page: a figure's.</summary>
	private string CellText(List<CWikiRun> cell) => _cellTexts.GetValue(cell, c => string.Concat(c.Select(r => r.Text)));

	private unsafe void DrawTable(CWikiTable table, float width)
	{
		// A table with no rows says nothing: not drawn, not even its headings.
		if (table.Rows.Count == 0)
		{
			return;
		}
		bool headers = table.Columns.Any(c => c.Header.Length > 0);
		string what = PartKey(table);
		ImGui.PushID(_id++);
		int[] body = Body(table);
		bool capped = table.Cap > 0 && body.Length > table.Cap;
		bool all = !capped || Expanded(what);
		int count = all ? body.Length : Math.Min(body.Length, table.Cap);
		// A long table draws only the rows in sight (below), striped by its own hand so that a row keeps its shade.
		bool clipped = count > ClipRowsOver;
		ImGuiTableFlags flags = ImGuiTableFlags.BordersOuterH | ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.PadOuterX | ImGuiTableFlags.SizingFixedFit
			| (clipped ? ImGuiTableFlags.None : ImGuiTableFlags.RowBg) | (table.Fit ? ImGuiTableFlags.NoHostExtendX : ImGuiTableFlags.None);
		if (ImGui.BeginTable("t", table.Columns.Count, flags, new Vec2(table.Fit ? 0 : width, 0)))
		{
			// Every column's width worked out here from every row, and set fixed each frame - a fixed column of a table that
			// cannot be resized keeps the width asked - not left to the library, which fits a column to the rows drawn: a
			// long table's columns moved as it scrolled, and a table took the widths of the one drawn in its place before.
			// Figures as wide as their widest; words as wide as theirs while the page has room, else sharing what is left
			// and wrapping; a table not fitted fills the page.
			if (!_widths.TryGetValue(table, out float[]? natural))
			{
				natural = NaturalWidths(table);
				_widths.AddOrUpdate(table, natural);
			}
			float[] widths = ColumnWidths(table, natural, width);
			for (int c = 0; c < table.Columns.Count; c++)
			{
				ImGui.TableSetupColumn(table.Columns[c].Header, ImGuiTableColumnFlags.WidthFixed, widths[c]);
			}
			float bodyTop = ImGui.GetCursorPosY() + (headers ? RowEstimate : 0);
			bool sortable = table.Sortable && table.Keys.Count == table.Rows.Count;
			string sortKey = SortKey(table, what);
			(int Column, bool Down) sorted = Tab.Sorted.TryGetValue(sortKey, out var chosen) ? chosen : (-1, false);
			if (headers)
			{
				// The headings drawn here, so that a column of figures has its heading at its right as its figures are, and a
				// sorted one an arrow; a click sorts by its column, a second the other way.
				ImGui.TableNextRow(ImGuiTableRowFlags.Headers);
				for (int c = 0; c < table.Columns.Count; c++)
				{
					ImGui.TableSetColumnIndex(c);
					(string header, bool figure) = table.Columns[c];
					bool arrow = sortable && sorted.Column == c;
					float labelWide = ImGui.CalcTextSize(header).X + (arrow ? 14 : 0);
					if (figure)
					{
						ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(0, ImGui.GetContentRegionAvail().X - labelWide));
					}
					Vec2 at = ImGui.GetCursorScreenPos();
					ImGui.TableHeader(header + "##h" + c);
					if (arrow)
					{
						float size = ImGui.GetTextLineHeight() * 0.5f;
						Vec2 a = at + new Vec2(ImGui.CalcTextSize(header).X + 5, ImGui.GetTextLineHeight() * 0.25f);
						uint ink = ImGui.GetColorU32(ImGuiCol.Text);
						if (sorted.Down)
						{
							ImGui.GetWindowDrawList().AddTriangleFilled(a, a + new Vec2(size, 0), a + new Vec2(size / 2, size), ink);
						}
						else
						{
							ImGui.GetWindowDrawList().AddTriangleFilled(a + new Vec2(0, size), a + new Vec2(size, size), a + new Vec2(size / 2, 0), ink);
						}
					}
					if (sortable && ImGui.IsItemClicked())
					{
						bool down = sorted.Column == c ? !sorted.Down : figure;
						sorted = (c, down);
						Tab.Sorted[sortKey] = sorted;
					}
				}
			}
			int[] order = Order(table, what);
			if (clipped)
			{
				// A long table shown in full - a war's every battle - draws only the rows in sight, wrapped as any other: a
				// row's height as last drawn is kept (one line's where it has not been drawn yet), and the rows out of sight
				// above and below stand as one empty row each of their heights together. The row of the place found gone to
				// is drawn wherever it is, for the page to scroll to it.
				int found = _findScroll && _match >= 0 && ReferenceEquals(_matches[_match].Opens.LastOrDefault(), table)
					? Array.IndexOf(order, _matches[_match].Row, 0, count) : -1;
				float[] heights = RowHeights(table, width);
				float[][] cellWide = _cellWidths.GetValue(table, t => MeasureCells(t).Cells);
				float seenTop = ImGui.GetScrollY() - RowEstimate * 3, seenBottom = ImGui.GetScrollY() + ImGui.GetWindowHeight() + RowEstimate * 3;
				float at = bodyTop, gap = 0, lastTop = 0;
				int last = -1;
				uint stripe = ImGui.GetColorU32(ImGuiCol.TableRowBgAlt);
				for (int i = 0; i < count; i++)
				{
					int row = order[i];
					float high = heights[row] > 0 ? heights[row] : EstimateRow(table, cellWide[row], widths);
					if (at + high >= seenTop && at <= seenBottom || i == found)
					{
						// A row drawn is as high as from its top to the top of what follows it, a row or a gap.
						if (gap > 0)
						{
							float gapTop = Gap(gap);
							if (last >= 0)
							{
								heights[last] = gapTop - lastTop;
							}
							last = -1;
							gap = 0;
						}
						float top = DrawRow(table, row, oneLine: false, i % 2 == 1 ? stripe : 0);
						if (last >= 0)
						{
							heights[last] = top - lastTop;
						}
						(last, lastTop) = (row, top);
					}
					else
					{
						gap += high;
					}
					at += high;
				}
				if (gap > 0)
				{
					float gapTop = Gap(gap);
					if (last >= 0)
					{
						heights[last] = gapTop - lastTop;
					}
				}
			}
			else
			{
				for (int i = 0; i < count; i++)
				{
					DrawRow(table, order[i], oneLine: false);
				}
			}
			for (int r = 0; r < table.Rows.Count; r++)
			{
				if (table.Rows[r].Total)
				{
					DrawRow(table, r, oneLine: false);
				}
			}
			ImGui.EndTable();
		}
		ImGui.PopID();
		if (capped)
		{
			ShowMore(what, body.Length, all);
		}
	}

	/// <summary>A table shown with more rows than this draws only those in sight.</summary>
	private const int ClipRowsOver = 100;

	/// <summary>A row of one line, its padding with it, as a cell's runs end it: a line and its spacing.</summary>
	private static float RowEstimate => ImGui.GetTextLineHeightWithSpacing() + ImGui.GetStyle().CellPadding.Y * 2;

	/// <summary>
	/// A row not yet drawn, as high as its widest-wrapping cell's lines at its column's width: so that a long table's
	/// rows in sight stand where they will once drawn, and its height does not grow as it is scrolled.
	/// </summary>
	private static float EstimateRow(CWikiTable table, float[] cells, float[] widths)
	{
		int lines = 1;
		for (int c = 0; c < cells.Length && c < widths.Length; c++)
		{
			if (!table.Columns[c].Figure && widths[c] > 1)
			{
				lines = Math.Max(lines, (int)Math.Ceiling(cells[c] / widths[c]));
			}
		}
		return lines * ImGui.GetTextLineHeightWithSpacing() + ImGui.GetStyle().CellPadding.Y * 2;
	}

	/// <summary>An empty row standing for rows out of sight, <paramref name="height"/> high; its top, in the window's content.</summary>
	private static float Gap(float height)
	{
		// The row's least height is the whole row's, its padding in it.
		ImGui.TableNextRow(ImGuiTableRowFlags.None, Math.Max(0, height));
		ImGui.TableSetColumnIndex(0);
		return ImGui.GetCursorPosY();
	}

	/// <summary>A long table's rows' heights as last drawn, for a page's width: none known again at another.</summary>
	private float[] RowHeights(CWikiTable table, float width)
	{
		if (!_rowHeights.TryGetValue(table, out Tuple<float, float[]>? kept) || Math.Abs(kept.Item1 - width) > 0.5f
			|| kept.Item2.Length != table.Rows.Count)
		{
			kept = Tuple.Create(width, new float[table.Rows.Count]);
			_rowHeights.AddOrUpdate(table, kept);
		}
		return kept.Item2;
	}

	private ConditionalWeakTable<CWikiTable, Tuple<float, float[]>> _rowHeights = new();

	/// <summary>Each row's cells' widths on one line, once a page and a text size: a long table's rows not yet drawn are estimated by them.</summary>
	private ConditionalWeakTable<CWikiTable, float[][]> _cellWidths = new();

	/// <summary>
	/// Each column's width as its widest cell or its heading asks, from every row, once a page and a text size; and each
	/// cell's own (<see cref="MeasureCells"/>).
	/// </summary>
	private float[] NaturalWidths(CWikiTable table)
	{
		(float[] natural, float[][] cells) = MeasureCells(table);
		_cellWidths.AddOrUpdate(table, cells);
		return natural;
	}

	/// <summary>
	/// Every cell's width on one line as <see cref="DrawRuns"/> lays it: a run's words in its own face (bold where it is
	/// drawn bold), a flag's width where the flag's picture is there - a flag alone with none shows its name - and an
	/// entry's triangle; a figure as its text. And each column's widest, or its heading's, with a little to spare.
	/// </summary>
	private (float[] Natural, float[][] Cells) MeasureCells(CWikiTable table)
	{
		float flag = 26 * Em, triangle = ImGui.GetTextLineHeight() + 2;
		bool HasFlag(string tag) => _texture($"gfx/flags/{tag}.tga") is not null;
		float Words(CWikiRun r)
		{
			if (!r.Bold || r.Link is not null || r.Detail is not null)
			{
				return ImGui.CalcTextSize(r.Text).X;
			}
			PushFont(EWikiFont.Bold);
			float wide = ImGui.CalcTextSize(r.Text).X;
			ImGui.PopFont();
			return wide;
		}
		float Run(CWikiRun r) => r.FlagOnly && r.Flag is { } only && HasFlag(only) ? flag
			: Words(r) + (r.Flag is { } tag && HasFlag(tag) ? flag : 0) + (r.Detail is not null ? triangle : 0);
		float[][] cells = table.Rows.Select(row => table.Columns.Select((c, i) => i >= row.Cells.Count ? 0
			: c.Figure ? ImGui.CalcTextSize(CellText(row.Cells[i])).X : row.Cells[i].Sum(Run)).ToArray()).ToArray();
		float[] natural = table.Columns.Select((c, i) => Math.Max(ImGui.CalcTextSize(c.Header).X + (c.Figure ? 12 : 18),
			cells.Where((_, r) => !table.Rows[r].Total || c.Figure).Select(row => row[i]).DefaultIfEmpty(0).Max()) + (c.Figure ? 14 : 8)).ToArray();
		return (natural, cells);
	}

	/// <summary>
	/// The columns' widths at a page's width: figures as they ask; each word column but the widest its own width up to
	/// three tenths of the room, the widest what is left (a third of the room at least, the others giving way), wrapping
	/// where it must; a table not fitted then gives what is still left to its word columns by their widths.
	/// </summary>
	private static float[] ColumnWidths(CWikiTable table, float[] natural, float width)
	{
		int n = table.Columns.Count;
		float pad = ImGui.GetStyle().CellPadding.X * 2;
		float left = Math.Max(0, width - pad * (n + 1) - 4);
		var widths = new float[n];
		var words = new List<int>();
		for (int c = 0; c < n; c++)
		{
			if (table.Columns[c].Figure)
			{
				widths[c] = natural[c];
				left -= natural[c];
			}
			else
			{
				words.Add(c);
			}
		}
		left = Math.Max(0, left);
		words.Sort((a, b) => natural[a].CompareTo(natural[b]));
		// The widest word column - a trait's effects, an event's text - takes what the others leave; each other is as
		// wide as its words up to three tenths of the room, so that a name or a date does not wrap beside a column of
		// long text with room to spare. Where that would leave the widest less than a third of the room, the others give
		// way by their widths.
		if (words.Count > 0)
		{
			int widest = words[^1];
			var others = words.Take(words.Count - 1).ToList();
			foreach (int c in others)
			{
				widths[c] = Math.Max(1, Math.Min(natural[c], left * 0.3f));
			}
			float theirs = others.Sum(c => widths[c]);
			float least = Math.Min(natural[widest], left * 0.35f);
			if (others.Count > 0 && left - theirs < least && theirs > 0)
			{
				float scale = Math.Max(0, left - least) / theirs;
				foreach (int c in others)
				{
					widths[c] = Math.Max(1, widths[c] * scale);
				}
				theirs = others.Sum(c => widths[c]);
			}
			widths[widest] = Math.Max(1, Math.Min(natural[widest], left - theirs));
		}
		float room = Math.Max(0, left - words.Sum(c => widths[c]));
		float asked = words.Sum(c => widths[c]);
		if (!table.Fit && room > 0 && asked > 0)
		{
			foreach (int c in words)
			{
				widths[c] += room * widths[c] / asked;
			}
		}
		return widths;
	}

	/// <summary>
	/// A table's row: its figures at the right of their columns, its other cells as runs, wrapped unless
	/// <paramref name="oneLine"/>; shaded where <paramref name="shade"/> is given. Its top, in the window's content.
	/// </summary>
	private float DrawRow(CWikiTable table, int index, bool oneLine, uint shade = 0)
	{
		(List<List<CWikiRun>> cells, bool total) = table.Rows[index];
		ImGui.TableNextRow();
		ImGui.TableSetColumnIndex(0);
		float top = ImGui.GetCursorPosY();
		if (total)
		{
			ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg0, ImGui.GetColorU32(new Vec4(1f, 1f, 1f, 0.07f)));
		}
		else if (shade != 0)
		{
			ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg0, shade);
		}
		for (int i = 0; i < cells.Count && i < table.Columns.Count; i++)
		{
			ImGui.TableSetColumnIndex(i);
			if (table.Columns[i].Figure)
			{
				string text = CellText(cells[i]);
				ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize(text).X);
				MarkLine(cells[i], EWikiFindIn.Runs, text, ImGui.GetCursorScreenPos());
				if (total)
				{
					Coloured(Amber, text);
				}
				else if (cells[i].All(r => r.Muted))
				{
					Coloured(Muted, text);
				}
				else
				{
					ImGui.TextUnformatted(text);
				}
			}
			else
			{
				// Wrapped at its column, whose width is set from every row (ColumnWidths): a fitted table's words wrap too
				// where the page has not the room for them.
				DrawRuns(cells[i], oneLine ? 4000f : ImGui.GetContentRegionAvail().X);
			}
		}
		return top;
	}

	/// <summary>
	/// A strip of small maps at the page's width (<c>wiki.md</c>, sections 5 and 5a): over it the map's modes, the one shown
	/// marked; its frames one under another, 3:2, each with its caption under it, muted; then the legend of the mode, a
	/// swatch and a label for each shade. A frame of a scene is drawn by the renderer at its size on the screen - through
	/// the map's own surface where there is one - framed on the scene's view, the scene's overlays over it; a frame of roles
	/// alone is painted once, from the map alone, and kept with its page.
	/// </summary>
	private void DrawMapStrip(CWikiMapStrip strip, float width)
	{
		if (_map is null || strip.Frames.Count == 0)
		{
			return;
		}
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		// Below the floating infobox, as an encyclopedia's large picture clears it, so that it has the page's width.
		if (ImGui.GetCursorPosY() < _floatBottom)
		{
			ImGui.SetCursorPosY(_floatBottom + 6 * Em);
			width = _fullWidth;
		}
		// A column of the frames, each four fifths of the width and centred, its caption under it: large enough to read.
		float frameWidth = width * 0.8f;
		float frameHeight = frameWidth / (float)CWikiMapPainter.Aspect;
		float indent = (width - frameWidth) / 2;
		ImGui.PushID(RuntimeHelpers.GetHashCode(strip));
		EWikiMapMode shownMode = ModeOf(strip.Scene);
		if (strip.Scene is not null)
		{
			ImGui.SetCursorScreenPos(ImGui.GetCursorScreenPos() + new Vec2(indent, 0));
			DrawMapModes(shownMode);
		}
		Vec2 origin = ImGui.GetCursorScreenPos();
		float y = origin.Y;
		uint edge = ImGui.GetColorU32(new Vec4(1f, 1f, 1f, 0.25f));
		bool busy = _gameBusy();
		for (int index = 0; index < strip.Frames.Count; index++)
		{
			CWikiMapFrame frame = strip.Frames[index];
			var at = new Vec2(origin.X + indent, y);
			var size = new Vec2(frameWidth, frameHeight);
			ImGui.SetCursorScreenPos(at);
			if (strip.Scene is { } scene && frame.Moment is { } moment && _mapRenderer is not null)
			{
				DrawMapFrame(scene, moment, shownMode, size, busy);
			}
			else
			{
				ImageTexture picture = _mapPictures.GetValue(frame, f => ImageTexture.CreateFromImage(Image.CreateFromData(MapPictureWidth, MapPictureHeight,
					false, Image.Format.Rgba8, CWikiMapPainter.Paint(_map, strip, f, MapPictureWidth, MapPictureHeight))));
				Widgets.Image(picture, size);
			}
			draw.AddRect(at, at + size, edge);
			// Its caption under it, centred.
			float captionWide = Math.Min(frameWidth, ImGui.CalcTextSize(frame.Caption).X);
			ImGui.SetCursorScreenPos(at + new Vec2((frameWidth - captionWide) / 2, frameHeight + 4));
			ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + frameWidth);
			Coloured(Muted, frame.Caption);
			ImGui.PopTextWrapPos();
			y = ImGui.GetCursorScreenPos().Y + 10 * Em;
		}
		ImGui.PopID();
		ImGui.SetCursorScreenPos(new Vec2(origin.X + indent, y - 6 * Em));
		DrawMapLegend(strip.Scene is { } shown
			? shown.LegendIn(shownMode).Select(entry => (CWikiMapPainter.Colour(entry.Shade), entry.Label)).ToList()
			: strip.Legend.Select(entry => (CWikiMapPainter.Colour(entry.Role), entry.Label)).ToList(), frameWidth);
	}

	/// <summary>
	/// A map's legend at the cursor, wrapping at a width: a swatch a shade the mode shows, edged so that the lightest shows on
	/// the window's dark, and its words, muted.
	/// </summary>
	private void DrawMapLegend(List<((byte R, byte G, byte B) Colour, string Label)> legend, float frameWidth)
	{
		if (legend.Count == 0)
		{
			return;
		}
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		uint edge = ImGui.GetColorU32(new Vec4(1f, 1f, 1f, 0.25f));
		float line = ImGui.GetTextLineHeight();
		float swatch = line * 0.75f, drop = (line - swatch) / 2;
		uint muted = ImGui.GetColorU32(Muted);
		Vec2 start = ImGui.GetCursorScreenPos();
		float x = 0, legendY = 0;
		foreach (((byte r, byte g, byte b), string label) in legend)
		{
			float wide = swatch + 6 + ImGui.CalcTextSize(label).X;
			if (x > 0 && x + wide > frameWidth)
			{
				x = 0;
				legendY += line + 2;
			}
			Vec2 here = start + new Vec2(x, legendY);
			draw.AddRectFilled(here + new Vec2(0, drop), here + new Vec2(swatch, drop + swatch), ImGui.GetColorU32(new Vec4(r / 255f, g / 255f, b / 255f, 1f)));
			draw.AddRect(here + new Vec2(0, drop), here + new Vec2(swatch, drop + swatch), edge);
			draw.AddText(here + new Vec2(swatch + 6, 0), muted, label);
			x += wide + 18 * Em;
		}
		ImGui.Dummy(new Vec2(frameWidth, legendY + line));
	}

	/// <summary>
	/// The map's modes over a strip, the one shown marked (<c>wiki.md</c>, section 5a): a click on another shows every map
	/// of the window in it, for as long as the window lasts.
	/// </summary>
	private void DrawMapModes() => DrawMapModes(_mapMode);

	/// <summary>The map's modes as <see cref="DrawMapModes()"/>, <paramref name="shown"/> the one marked: the mode the map under them is drawn in.</summary>
	private void DrawMapModes(EWikiMapMode shown)
	{
		(EWikiMapMode Mode, string Label, string Tip)[] modes =
		{
			(EWikiMapMode.Roles, _wiki.Words.Text("WIKI_MAP_MODE_ROLES", "Roles"),
				_wiki.Words.Text("WIKI_MAP_MODE_ROLES_TIP", "The land of each side in grey, others' light, the page's own in red.")),
			(EWikiMapMode.Political, _wiki.Words.Text("WIKI_MAP_MODE_POLITICAL", "Political"),
				_wiki.Words.Text("WIKI_MAP_MODE_POLITICAL_TIP", "Each province in the colour of the country that held it.")),
			(EWikiMapMode.Mixed, _wiki.Words.Text("WIKI_MAP_MODE_MIXED", "Mixed"),
				_wiki.Words.Text("WIKI_MAP_MODE_MIXED_TIP", "The political colours, paler, with the page's own in red over them.")),
			(EWikiMapMode.Factions, _wiki.Words.Text("WIKI_MAP_MODE_FACTIONS", "Factions"),
				_wiki.Words.Text("WIKI_MAP_MODE_FACTIONS_TIP", "Each side in one clear colour, as the war's video draws it: its leading country's alliance's, the Axis grey, the Allies blue, the Comintern red.")),
		};
		ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vec2(6, 1) * Em);
		foreach ((EWikiMapMode mode, string label, string tip) in modes)
		{
			bool on = mode == shown;
			if (on)
			{
				ImGui.PushStyleColor(ImGuiCol.Button, ImGui.GetColorU32(ImGuiCol.ButtonActive));
			}
			if (ImGui.Button($"{label}##mapmode{(int)mode}"))
			{
				_mapMode = mode;
				_mapModeChosen = true;
			}
			if (on)
			{
				ImGui.PopStyleColor();
			}
			if (ImGui.IsItemHovered(ImGuiHoveredFlags.DelayNormal))
			{
				Tooltip(tip);
			}
			ImGui.SameLine(0, 4 * Em);
		}
		ImGui.NewLine();
		ImGui.PopStyleVar();
		ImGui.Dummy(new Vec2(0, 2 * Em));
	}

	/// <summary>
	/// A chart at the page's width, laid out once a width (<see cref="CWikiChartLayout"/>) and painted
	/// (<see cref="CWikiChartPainter"/>); the shape under the mouse tells its figures, and one with a page opens it.
	/// </summary>
	private void DrawChart(CWikiChart chart, float width)
	{
		if (!CWikiChartLayout.Drawable(chart))
		{
			return;
		}
		float scale = Em;
		if (!_chartLayouts.TryGetValue(chart, out var laid) || laid.Item1 != width)
		{
			laid = Tuple.Create(width, CWikiChartLayout.Lay(chart, width / scale, _wiki.Words));
			_chartLayouts.AddOrUpdate(chart, laid);
		}
		CWikiChartDrawing drawing = laid.Item2;
		Vec2 origin = ImGui.GetCursorScreenPos();
		var chartSize = new Vec2(width, (float)drawing.Height * scale);
		// Painted only in sight: a chart scrolled out of the window adds nothing to the frame's draw list.
		if (ImGui.IsRectVisible(origin, origin + chartSize))
		{
			CWikiChartPainter.Paint(drawing, origin, scale, Muted);
		}
		ImGui.Dummy(chartSize);
		if (!ImGui.IsItemHovered())
		{
			return;
		}
		Vec2 mouse = ImGui.GetMousePos() - origin;
		if (drawing.At(mouse.X / scale, mouse.Y / scale) is not { } shape)
		{
			return;
		}
		if (shape.Tip is { } tip)
		{
			Tooltip(tip);
		}
		if (shape.Link is { } link)
		{
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
			if (ImGui.IsMouseClicked(ImGuiMouseButton.Middle) || (ImGui.GetIO().KeyCtrl && ImGui.IsMouseClicked(ImGuiMouseButton.Left)))
			{
				_goNew = (link, shape.Tip?.Split('\n')[0] ?? link.ToString(), ImGui.GetIO().KeyShift);
			}
			else if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
			{
				_go = link;
			}
		}
	}

	/// <summary>Each chart laid out at the width it was last drawn at.</summary>
	private readonly ConditionalWeakTable<CWikiChart, Tuple<float, CWikiChartDrawing>> _chartLayouts = new();

	/// <summary>
	/// The map's surface, where the install has one and the game's map view holds it, which the maps of scenes are drawn
	/// through (<c>wiki.md</c>, section 5a); null, or none given, draws them flat.
	/// </summary>
	public Func<OpenHOI3.Map.CMapSurface?>? MapSurface { get; set; }

	/// <summary>
	/// The counter the game's map draws its units with and the interface its pictures are in, which a map's counters are
	/// drawn as (<c>wiki.md</c>, section 5a); null, or none given, draws them plainly.
	/// </summary>
	public Func<(OpenHOI3.Map.CCounterKind Kind, OpenHOI3.Gui.CGuiContext Gui)?>? MapCounters { get; set; }

	/// <summary>
	/// A map at the top of the infobox (<see cref="CWikiPage.InfoboxMap"/>; <c>wiki.md</c>, section 5a): the scene's first
	/// moment at the box's width, 3:2, in the scene's own mode, edged; its caption under it, muted and wrapped. Drawn by the
	/// renderer as a strip's frames are - only in sight and only while no hours run, an empty block until it has been.
	/// </summary>
	private void DrawInfoboxMap(CWikiMapScene scene, float width)
	{
		if (_mapRenderer is null || scene.Moments.Count == 0)
		{
			return;
		}
		CWikiMapMoment moment = scene.Moments[0];
		EWikiMapMode mode = scene.Mode ?? ModeOf(scene);
		var size = new Vec2(width, MathF.Round(width / (float)CWikiMapPainter.Aspect));
		Vec2 at = ImGui.GetCursorScreenPos();
		// A card's map is a picture of its own, at the card's size, not the window's redrawn under it; and the infobox's is
		// its own too, not keyed by its moment - a war's is the last of its fronts strip's, drawn at another size.
		DrawMapFrame(scene, moment, mode, size, _gameBusy(), _carding ? ("card", scene) : ("infobox", scene));
		ImGui.GetWindowDrawList().AddRect(at, at + size, ImGui.GetColorU32(new Vec4(1f, 1f, 1f, 0.25f)));
		if (moment.Caption.Length > 0)
		{
			ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
			Coloured(Muted, moment.Caption);
			ImGui.PopTextWrapPos();
		}
		DrawMapLegend(scene.LegendIn(mode).Select(entry => (CWikiMapPainter.Colour(entry.Shade), entry.Label)).ToList(), width);
		ImGui.Spacing();
	}

	/// <summary>
	/// A moment of a scene drawn by the renderer at the cursor, so large - only while in sight, an empty block until it has
	/// been - its overlays in the picture. A marker with a page is told by a tooltip under the mouse and opened by a click
	/// (<see cref="CWikiMapMarker.Link"/>). <paramref name="key"/> keeps one picture for several moments: a slider's.
	/// </summary>
	private void DrawMapFrame(CWikiMapScene scene, CWikiMapMoment moment, EWikiMapMode mode, Vec2 size, bool busy, object? key = null)
	{
		if (_mapRenderer is not { } renderer)
		{
			ImGui.Dummy(size);
			return;
		}
		Vec2 at = ImGui.GetCursorScreenPos();
		renderer.Em = Em;
		IWikiMapPicture? picture = ImGui.IsRectVisible(at, at + size)
			? renderer.Draw(scene, moment, mode, new Vector2I((int)MathF.Round(size.X), (int)MathF.Round(size.Y)), busy, key)
			: null;
		if (picture is null)
		{
			// A card waits for its map's picture: painted again on a later frame, once the renderer has drawn it.
			_cardMapMissing |= _carding;			ImGui.GetWindowDrawList().AddRectFilled(at, at + size, ImGui.GetColorU32(new Vec4(0.12f, 0.13f, 0.16f, 1f)));
			ImGui.Dummy(size);
			return;
		}
		Widgets.Image(picture.Texture, size);
		if (ImGui.IsItemHovered())
		{
			Vec2 mouse = ImGui.GetMousePos() - at;
			if (renderer.LinkAt(picture, new Vector2(mouse.X, mouse.Y)) is { } link)
			{
				// Its page's card, as a link's in the text.
				ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
				_hoverNow = (link, link.ToString());
				if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
				{
					Navigate(link, remember: true);
				}
			}
		}
	}

	/// <summary>Where each slider stands: its moment, whether it plays, and the time of its next step.</summary>
	private readonly ConditionalWeakTable<CWikiMapScene, StrongBox<(int Index, bool Playing, double Due)>> _sliders = new();

	/// <summary>How long a slider that plays shows each moment, in seconds.</summary>
	private const double SliderStep = 0.6;

	/// <summary>
	/// A map stepped through by a slider (<see cref="CWikiBlock.MapSlider"/>; <c>wiki.md</c>, section 5a): over it the map's
	/// modes and the moment's caption; one frame of four fifths of the width, centred, through one picture that shows the
	/// moment chosen, drawn anew at each step; under it the buttons - first, back, play or pause, on, last - and a slider
	/// over the moments' places, not hours, their steps being uneven in time; then the legend. Playing steps on every
	/// <see cref="SliderStep"/> seconds while no hours run, and stops at the last.
	/// </summary>
	private void DrawMapSlider(CWikiMapScene scene, float width)
	{
		int count = scene.Moments.Count;
		if (_map is null || count == 0)
		{
			return;
		}
		if (ImGui.GetCursorPosY() < _floatBottom)
		{
			ImGui.SetCursorPosY(_floatBottom + 6 * Em);
			width = _fullWidth;
		}
		StrongBox<(int Index, bool Playing, double Due)> state = _sliders.GetValue(scene, _ => new((0, false, 0)));
		(int index, bool playing, double due) = state.Value;
		index = Math.Clamp(index, 0, count - 1);
		bool busy = _gameBusy();
		double now = Time.GetTicksMsec() / 1000.0;
		if (playing && !busy && now >= due)
		{
			if (index < count - 1)
			{
				index++;
				due = now + SliderStep;
			}
			else
			{
				playing = false;
			}
		}
		float frameWidth = width * 0.8f, indent = (width - frameWidth) / 2;
		ImGui.PushID(RuntimeHelpers.GetHashCode(scene));
		ImGui.SetCursorScreenPos(ImGui.GetCursorScreenPos() + new Vec2(indent, 0));
		DrawMapModes(ModeOf(scene));
		CWikiMapMoment moment = scene.Moments[index];
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + indent);
		ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + frameWidth);
		PushFont(EWikiFont.Bold);
		ImGui.TextUnformatted(moment.Caption.Length > 0 ? moment.Caption : " ");
		ImGui.PopFont();
		ImGui.PopTextWrapPos();
		var size = new Vec2(frameWidth, MathF.Round(frameWidth / (float)CWikiMapPainter.Aspect));
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + indent);
		Vec2 at = ImGui.GetCursorScreenPos();
		DrawMapFrame(scene, moment, ModeOf(scene), size, busy, key: scene);
		ImGui.GetWindowDrawList().AddRect(at, at + size, ImGui.GetColorU32(new Vec4(1f, 1f, 1f, 0.25f)));

		// The buttons and the slider, one row the frame's width.
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + indent);
		ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vec2(6, 2) * Em);
		void Step(string label, string tip, int to)
		{
			ImGui.BeginDisabled(to == index || to < 0 || to >= count);
			if (ImGui.Button(label))
			{
				index = Math.Clamp(to, 0, count - 1);
				playing = false;
			}
			ImGui.EndDisabled();
			if (ImGui.IsItemHovered(ImGuiHoveredFlags.DelayNormal | ImGuiHoveredFlags.AllowWhenDisabled))
			{
				Tooltip(tip);
			}
			ImGui.SameLine(0, 4 * Em);
		}
		float rowStart = ImGui.GetCursorPosX();
		Step("|<##first", _wiki.Words.Text("WIKI_MAP_SLIDER_FIRST", "The first step"), 0);
		Step("<##back", _wiki.Words.Text("WIKI_MAP_SLIDER_BACK", "A step back"), index - 1);
		string play = playing ? _wiki.Words.Text("WIKI_MAP_SLIDER_PAUSE", "Pause") : _wiki.Words.Text("WIKI_MAP_SLIDER_PLAY", "Play");
		if (ImGui.Button(play + "##play"))
		{
			playing = !playing;
			if (playing && index == count - 1)
			{
				index = 0;
			}
			due = now + SliderStep;
		}
		ImGui.SameLine(0, 4 * Em);
		Step(">##on", _wiki.Words.Text("WIKI_MAP_SLIDER_ON", "A step on"), index + 1);
		Step(">|##last", _wiki.Words.Text("WIKI_MAP_SLIDER_LAST", "The last step"), count - 1);
		ImGui.SetNextItemWidth(Math.Max(60 * Em, frameWidth - (ImGui.GetCursorPosX() - rowStart)));
		int chosen = index + 1;
		if (ImGui.SliderInt("##step", ref chosen, 1, count, $"%d / {count}"))
		{
			index = Math.Clamp(chosen - 1, 0, count - 1);
			playing = false;
		}
		ImGui.PopStyleVar();
		ImGui.PopID();
		state.Value = (index, playing, due);

		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + indent);
		DrawMapLegend(scene.LegendIn(ModeOf(scene)).Select(entry => (CWikiMapPainter.Colour(entry.Shade), entry.Label)).ToList(), frameWidth);
		ImGui.Spacing();
	}

	/// <summary>
	/// The window's own generator for "Random article", seeded by the runtime: never the game's, whose draws a replay and
	/// every machine of a game must share (<c>wiki.md</c>, section 5).
	/// </summary>
	private readonly Random _random = new();

	/// <summary>Whether "Random article" was pressed while the game was held: its page is drawn once it is not.</summary>
	private bool _randomOwed;

	/// <summary>"Random article" in the bar: a random article opened, now or on the first frame the game is free.</summary>
	private void DrawRandom()
	{
		if (ImGui.Button(_wiki.Words.Text("WIKI_BAR_RANDOM", "Random article") + "##random"))
		{
			_randomOwed = true;
		}
		if (_randomOwed && !_gameBusy())
		{
			_randomOwed = false;
			if (_wiki.RandomArticle(_simulation.State, _random) is { } address)
			{
				Navigate(address, remember: true);
			}
		}
	}

	// Cards and squares (wiki.md, section 5, "Cards and squares"): a page's infobox, its lead's first sentence and a footer
	// painted off the screen by the window's own drawing, saved and, where the system lets the game, put on the clipboard;
	// a war's squares copied as text.

	/// <summary>A card's width in the window's units at the normal text size; it is painted <see cref="CWikiCardPainter.Scale"/> times that.</summary>
	private const float CardWidth = 400;

	/// <summary>The text size's measure while a card is drawn, in place of the window's; null while the window is.</summary>
	private static float? _cardEm;

	/// <summary>Whether a card is being drawn: find's marks and the infobox's right click are the window's alone.</summary>
	private bool _carding;

	/// <summary>Whether cards are painted with no pictures - no flag, portrait or event picture: kept for the program's run, as the text's size is.</summary>
	private static bool _cardsBare;

	/// <summary>A card asked for in the frame, with the day its page was made on, painted once the frame is done; and the infobox's menu to open.</summary>
	private (CWikiPage Page, CDate Day, bool Bare)? _cardWanted;
	private bool _cardMenuWanted;

	private CWikiCardPainter? _cardPainter;

	private CWikiCardPainter CardPainter
	{
		get
		{
			if (_cardPainter is null)
			{
				_cardPainter = new CWikiCardPainter();
				AddChild(_cardPainter);
			}
			return _cardPainter;
		}
	}

	/// <summary>
	/// What a page shares: its card, the choice of cards without pictures, and a war's squares - in the bar's Save menu and in
	/// the menu a right click on the infobox opens.
	/// </summary>
	private void DrawShareItems(CWikiPage? page)
	{
		CWikiWords w = _wiki.Words;
		bool card = page is not null && CWikiCard.Has(page) && !Tab.Stale;
		ImGui.BeginDisabled(!card || _cardPainter?.Busy == true);
		if (ImGui.Selectable(w.Text("WIKI_CARD_COPY", "Copy as card") + "##card") && card)
		{
			_cardWanted = (page!, MadeOn(Tab), _cardsBare);
		}
		ImGui.EndDisabled();
		if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
		{
			Tooltip(card
				? w.Text("WIKI_CARD_COPY_TIP", "A picture of the infobox, the lead's first sentence and the page's address and day, saved beside the Wiki's other saves and put on the clipboard where the system lets the game")
				: w.Text("WIKI_CARD_NONE", "This page has no infobox to make a card of"));
		}
		if (ImGui.MenuItem(w.Text("WIKI_CARD_BARE", "Cards without pictures") + "##cardbare", "", _cardsBare))
		{
			_cardsBare = !_cardsBare;
		}
		if (ImGui.IsItemHovered())
		{
			Tooltip(w.Text("WIKI_CARD_BARE_TIP", "No flag, portrait or event picture on a card: a country is named where its flag would be"));
		}
		if (page?.Squares is { } squares)
		{
			if (ImGui.Selectable(w.Text("WIKI_SQUARES_COPY", "Copy the war in squares") + "##squares"))
			{
				DisplayServer.ClipboardSet(squares);
				Toast(w.Text("WIKI_SQUARES_COPIED", "Copied the war in squares"));
			}
			if (ImGui.IsItemHovered())
			{
				Tooltip(squares);
			}
		}
		DrawVideoItems(page);
	}

	/// <summary>The mods laid over the install, each a page of the Wiki's (<c>wiki://mod/</c>): given when the window is made, after its setup.</summary>
	public void SetLaidMods(IReadOnlyList<OpenHOI3.Content.Mods.CMod> mods) => _wiki.LaidMods = mods;

	/// <summary>The menu a right click on the infobox opens, at the window's level so that it outlives the infobox's child.</summary>
	private void DrawCardMenu()
	{
		if (_cardMenuWanted)
		{
			_cardMenuWanted = false;
			ImGui.OpenPopup("ohp_card_menu");
		}
		if (ImGui.BeginPopup("ohp_card_menu"))
		{
			DrawShareItems(Tab.Stale ? null : Tab.Page);
			ImGui.EndPopup();
		}
	}

	/// <summary>
	/// The card asked for, painted once the window's frame is done, in a context of the card's own: the window's drawing of
	/// the page's model and pictures alone, so it reads nothing of the game and may be made while hours run.
	/// </summary>
	private void MakeCard()
	{
		if (_cardWanted is not { } wanted || _cardPainter?.Busy == true)
		{
			return;
		}
		(CWikiPage page, CDate day, bool bare) = wanted;
		ulong now = Engine.GetProcessFrames();
		if (!_cardAsked.Equals(wanted))
		{
			// A new card: its map, where its infobox has one, not yet seen drawn. A card with no pictures has none - the map is
			// drawn from the install's.
			_cardAsked = wanted;
			_cardSince = now;
			_cardMapSince = null;
			_cardMapLeft = bare;
		}
		string footer = CWikiCard.Footer(_wiki.Words, page.Address, day);
		Vec4 ground = ImGui.GetStyle().Colors[(int)ImGuiCol.WindowBg];
		bool? painting = CardPainter.Paint(CardWidth * CWikiCardPainter.Scale, 4000 * CWikiCardPainter.Scale, new Color(ground.X, ground.Y, ground.Z),
			() =>
			{
				Func<string, Texture2D?> pictures = _texture;
				_carding = true;
				_cardEm = CWikiCardPainter.Scale;
				_cardMapMissing = false;
				if (bare)
				{
					_texture = _ => null;
				}
				try
				{
					float end = DrawCard(page, footer);
					// Its map's picture drawn, and rendered since - two frames after it was first found - else painted again
					// later. Only the context's last frame counts: on its first the infobox's child is still hidden, its map not
					// asked for. The picture, once drawn, is kept under the card's key.
					bool mapped = page.InfoboxMap is not null && !_cardMapLeft;
					if (mapped && !_cardMapMissing)
					{
						_cardMapSince ??= now;
					}
					return !mapped || (!_cardMapMissing && now - _cardMapSince >= 2) ? end : null;
				}
				finally
				{
					_texture = pictures;
					_cardEm = null;
					_carding = false;
				}
			},
			picture => Export.SaveCard(picture, page, day, bare));
		if (painting is null)
		{
			// Its map not drawn after three seconds - no map to draw it from, or hours running all the while: left out.
			if (now - _cardSince > CardMapWaitFrames)
			{
				_cardMapLeft = true;
			}
			return;
		}
		_cardWanted = null;
		_cardAsked = null;
		if (painting == false)
		{
			Toast(_wiki.Words.Text("WIKI_CARD_FAILED", "The card could not be made"));
		}
	}

	/// <summary>
	/// The card being waited for, the frame it was first tried on, and its map: the frame its picture was first seen drawn,
	/// whether a paint found it missing, and whether it is left out - a card with no pictures, or one waited for too long.
	/// </summary>
	private (CWikiPage Page, CDate Day, bool Bare)? _cardAsked;
	private ulong _cardSince;
	private ulong? _cardMapSince;
	private bool _cardMapMissing, _cardMapLeft;

	/// <summary>How long a card waits for its map's picture before it is painted without it: three seconds.</summary>
	private const ulong CardMapWaitFrames = 180;

	/// <summary>The card's face, in the card's context: the page's kind, its infobox, its lead's first sentence, a rule and the footer. Where it ends.</summary>
	private float DrawCard(CWikiPage page, string footer)
	{
		float pad = 14 * Em, inner = CardWidth * Em - 2 * pad;
		PushFont(EWikiFont.Body);
		ImGui.SetCursorPos(new Vec2(pad, pad));
		ImGui.BeginGroup();
		if (page.Kind.Length > 0)
		{
			Coloured(Muted, page.Kind);
		}
		DrawInfobox(page, inner);
		ImGui.Dummy(new Vec2(0, 4 * Em));
		_linked.Clear();
		DrawRuns(CWikiCard.LeadSentence(page.Lead), inner, prose: true);
		_linked.Clear();
		ImGui.Dummy(new Vec2(0, 4 * Em));
		Rule(inner, 0.2f);
		Coloured(Muted, footer);
		ImGui.EndGroup();
		float end = ImGui.GetCursorPosY() - ImGui.GetStyle().ItemSpacing.Y + pad;
		ImGui.PopFont();
		return end;
	}

	// ---- The Wiki on any date (wiki.md, section 9) -------------------------------------------------------------------

	/// <summary>A line a comparison shows gone, and one it shows new: the backgrounds of their words.</summary>
	private static readonly Vec4 DiffGone = new(0.78f, 0.22f, 0.22f, 0.40f), DiffNew = new(0.22f, 0.66f, 0.28f, 0.40f);

	/// <summary>
	/// The day typed into a page's date field, and the page and day it was typed for: a page as it stands is shown under a
	/// new day as the game goes on, and its field then shows that day.
	/// </summary>
	private string _asOfText = "";
	private (CWikiAddress Address, int Day)? _asOfFor;

	/// <summary>
	/// Under the line of a page kept for past days, its date as a control: back and on a month, the day as a field to type
	/// another into, "Today" for a past page, then "View history" and, for a past page, "Compare with today".
	/// </summary>
	private void DateBar(CWikiPage page)
	{
		CWikiAddress address = page.Address;
		if (!CWikiAsOf.Kept(address.Kind) || address.Kind == EWikiKind.Redirect || _today <= 0)
		{
			return;
		}
		CWikiWords w = _wiki.Words;
		int day = address.AsOfDay > 0 ? address.AsOfDay : _today;
		if (!Equals(_asOfFor, (address, day)))
		{
			_asOfFor = (address, day);
			_asOfText = CWikiAsOf.DayText(day);
		}
		CWikiAddress At(int wanted) => address.Present with { AsOfDay = wanted >= _today ? 0 : wanted };
		CDate date = CDate.FromDayNumber(day);
		ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vec2(4, 1));
		if (ImGui.SmallButton("< " + w.Text("WIKI_ASOF_MONTH_BACK", "Month") + "##asofback"))
		{
			Navigate(At(date.AddMonths(-1).DayNumber), remember: true);
		}
		if (ImGui.IsItemHovered())
		{
			Tooltip(w.Text("WIKI_ASOF_BACK_TIP", "This page as it read a month earlier"));
		}
		ImGui.SameLine();
		ImGui.SetNextItemWidth(ImGui.CalcTextSize("0000-00-00").X + 12);
		if (ImGui.InputText("##asof", ref _asOfText, 32, ImGuiInputTextFlags.EnterReturnsTrue))
		{
			if (CDate.TryParse(_asOfText.Trim().Replace('-', '.'), out CDate typed))
			{
				Navigate(At(typed.DayNumber), remember: true);
			}
			else
			{
				Toast(w.Text("WIKI_ASOF_BAD_DATE", "\"$TEXT$\" is not a date: write 1938-03-09.", ("TEXT", _asOfText)));
			}
		}
		if (ImGui.IsItemHovered())
		{
			Tooltip(w.Text("WIKI_ASOF_FIELD_TIP", "The day this page is read as of: type another and press Enter"));
		}
		ImGui.SameLine();
		bool past = address.AsOfDay > 0;
		ImGui.BeginDisabled(!past);
		if (ImGui.SmallButton(w.Text("WIKI_ASOF_MONTH_ON", "Month") + " >##asofon"))
		{
			Navigate(At(date.AddMonths(1).DayNumber), remember: true);
		}
		ImGui.SameLine();
		if (ImGui.SmallButton(w.Text("WIKI_ASOF_TODAY", "Today") + "##asoftoday"))
		{
			Navigate(address.Present, remember: true);
		}
		ImGui.EndDisabled();
		ImGui.SameLine();
		if (ImGui.SmallButton(w.Text("WIKI_ASOF_HISTORY", "View history") + "##asofhistory"))
		{
			Navigate(CWikiHistoryPage.Address(address), remember: true);
		}
		if (past)
		{
			ImGui.SameLine();
			if (ImGui.SmallButton(w.Text("WIKI_ASOF_COMPARE", "Compare with today") + "##asofcompare"))
			{
				Navigate(CWikiComparePage.Address(day, _today, address), remember: true);
			}
		}
		ImGui.PopStyleVar();
	}

	/// <summary>
	/// A page's title in its own font, marked where it was found, wrapped at a right edge in the window's coordinates;
	/// where its last line ends, in the same coordinates.
	/// </summary>
	private float Title(CWikiPage page, float right)
	{
		PushFont(EWikiFont.Title);
		float left = ImGui.GetCursorPosX();
		float last = WrappedLines(page, EWikiFindIn.Title, page.Title, Math.Max(1f, right - left), centre: false, null);
		ImGui.PopFont();
		return left + last;
	}

	/// <summary>
	/// A plain text of a part, in the font pushed, broken at its spaces into lines no wider than a width - a word wider
	/// still alone on its line - each marked where it was found and drawn from where the cursor stands, or centred in the
	/// width; the width of its last line.
	/// </summary>
	private float WrappedLines(object holder, EWikiFindIn @in, string text, float width, bool centre, Vec4? colour)
	{
		List<(int Start, int End, bool Current)>? marks = Marks(holder, @in);
		float x = ImGui.GetCursorPosX(), last = 0;
		foreach ((int start, int length) in Breaks(text, width))
		{
			string line = text.Substring(start, length);
			last = ImGui.CalcTextSize(line).X;
			ImGui.SetCursorPosX(x + (centre ? Math.Max(0, (width - last) / 2) : 0));
			Mark(marks, line, start, ImGui.GetCursorScreenPos());
			if (colour is { } ink)
			{
				Coloured(ink, line);
			}
			else
			{
				ImGui.TextUnformatted(line);
			}
		}
		return last;
	}

	/// <summary>
	/// A text broken at its spaces into lines no wider than a width in the font pushed, each its first character and its
	/// length, the spaces between lines dropped; an empty text is one empty line.
	/// </summary>
	private static List<(int Start, int Length)> Breaks(string text, float width)
	{
		var lines = new List<(int Start, int Length)>();
		int start = 0, end = 0, i = 0;
		while (i < text.Length)
		{
			int wordStart = i;
			while (wordStart < text.Length && text[wordStart] == ' ')
			{
				wordStart++;
			}
			int wordEnd = wordStart;
			while (wordEnd < text.Length && text[wordEnd] != ' ')
			{
				wordEnd++;
			}
			if (wordStart == wordEnd)
			{
				break;
			}
			if (end > start && ImGui.CalcTextSize(text[start..wordEnd]).X > width)
			{
				lines.Add((start, end - start));
				start = wordStart;
			}
			end = wordEnd;
			i = wordEnd;
		}
		lines.Add((start, Math.Max(0, end - start)));
		return lines;
	}

	// ---- A video ------------------------------------------------------------------------------------------------------

	/// <summary>The install, which a video is never written into: the session's, given when the window is made.</summary>
	public string InstallFolder { get; set; } = "";

	/// <summary>The localisation the window was set up with, which a video's words are read through.</summary>
	private Func<string, string> _videoLocalise = key => key;

	/// <summary>The video export's dialog and its making (<c>docs/mechanics/video.md</c>, section 8), made when first asked for.</summary>
	private CWikiVideoDialog? _video;

	private CWikiVideoDialog Video => _video ??= new CWikiVideoDialog(this, _wiki.Words, _videoLocalise, () => _simulation.State, () => _map, _gameBusy, () => _simulation.Pace)
	{
		Surface = () => MapSurface?.Invoke(),
		UserFolder = () => UserFolder,
		InstallFolder = () => InstallFolder,
		Directories = () => VideoDirectories,
	};

	/// <summary>Whether a video is asked for or being made: the session starts no hour meanwhile, and the clock stays paused.</summary>
	public bool HoldsClock => _video?.HoldsClock == true;

	/// <summary>Whether steps of <c>--wikitry=</c> are still to be played: a picture of the end waits for them however long a page takes.</summary>
	public bool StepsLeft => _try.Count > 0;

	/// <summary>
	/// The Save menu's video items: a campaign's or a war's page exported as its own film, and a film of a region over any
	/// days from any page - the dialog filled for the one and for the other (<see cref="CWikiVideoDialog"/>).
	/// </summary>
	private void DrawVideoItems(CWikiPage? page)
	{
		CWikiWords w = _wiki.Words;
		bool offered = Video.Offered && !Video.HoldsClock && !Tab.Stale;
		string why = Video.HoldsClock ? w.Text("WIKI_VIDEO_BUSY", "A video is being made.")
			: _simulation.Pace.Multiplayer ? w.Text("WIKI_VIDEO_SHARED", "A video is not made in a game between several machines: it would stop the game for everyone.")
			: "";
		ImGui.Separator();
		string? subject = page?.Address.Kind switch
		{
			EWikiKind.Campaign => w.Text("WIKI_VIDEO_EXPORT_CAMPAIGN", "Export this campaign as a video"),
			EWikiKind.War => w.Text("WIKI_VIDEO_EXPORT_WAR", "Export this war as a video"),
			_ => null,
		};
		ImGui.BeginDisabled(!offered);
		if (subject is not null && page is not null && Interface.Wiki.Video.CWikiVideoPlan.ViewOf(page) is not null
			&& ImGui.Selectable(subject + "##videosubject") && offered)
		{
			Video.Open(page);
		}
		if (ImGui.Selectable(w.Text("WIKI_VIDEO_EXPORT_REGION", "Export a video of a region…") + "##videoregion") && offered)
		{
			Video.Open(page, general: true);
		}
		ImGui.EndDisabled();
		if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
		{
			Tooltip(why.Length > 0 ? why : w.Text("WIKI_VIDEO_EXPORT_TIP", "A film of the war over a region and a span of days, a frame a day, made from the record with the game paused"));
		}
	}

	/// <summary><c>--wikitry=</c>'s <c>shot:PATH</c>: a picture of the screen as it was last drawn, saved there - the making of a video seen half way.</summary>
	private void TryShot(string path)
	{
		using Image? screen = GetViewport()?.GetTexture()?.GetImage();
		Error error = screen is null ? Error.Unavailable : screen.SavePng(path);
		GD.Print(error == Error.Ok ? $"Wiki try: saved {path}" : $"Wiki try: could not save {path}: {error}");
	}
	/// <summary>Whether the reader has chosen a map mode - a button over a map, or <c>--wikitry=mapmode:</c> - which every map then takes.</summary>
	private bool _mapModeChosen;

	/// <summary>
	/// The mode a map offering a choice is drawn in (<c>wiki.md</c>, section 5a): the reader's, once one is chosen; else the
	/// scene's own preference - a campaign's and a war's the factions' - else the window's.
	/// </summary>
	private EWikiMapMode ModeOf(CWikiMapScene? scene) => _mapModeChosen ? _mapMode : scene?.Prefers ?? _mapMode;

	/// <summary>The session's folders, which a video's credit names the engine's files and the mod by (<c>video.md</c>, section 6).</summary>
	public OpenHOI3.Content.CDirectorySettings? VideoDirectories { get; set; }
}
