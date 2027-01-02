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

	/// <summary>Whether the link followed (<see cref="_go"/>) or opened in a tab (<see cref="_goNew"/>) is one a mod's text gave (<see cref="CWikiRun.ByMod"/>).</summary>
	private bool _goByMod, _goNewByMod;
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

	/// <summary>Whether the Wiki is opened from the end-of-game screen, unlocking every intelligence restriction.</summary>
	private bool _endGame;

	/// <summary>The intelligence visibility key the cached pages (<see cref="_built"/>) were made under.</summary>
	private CWikiAccessKey? _builtAccessKey;

	/// <summary>Whether the Wiki is opened from the end-of-game screen (<see cref="CWiki.EndGame"/>).</summary>
	public bool EndGame
	{
		get => _endGame;
		set
		{
			if (_endGame != value)
			{
				_endGame = value;
				if (_wiki is not null)
				{
					_wiki.EndGame = value;
				}
				InvalidateAccessCache();
			}
		}
	}

	/// <summary>Clears cached pages, failures and search results when visibility changes (e.g. fog of war, spy cheat, espionage or end-of-game).</summary>
	private void InvalidateAccessCache()
	{
		_built.Clear();
		_previewOnly.Clear();
		_failures.Clear();
		_found.Clear();
		foreach (CWikiTab tab in _tabs)
		{
			tab.Stale = true;
		}
	}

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
	private CWikiExport Export => _export ??= new CWikiExport(this, _wiki.Words, _texture, () => _map, () => UserFolder, Toast) { TalkOf = TalkOfPage, ShareItems = DrawShareItems, Colours = SavedColours };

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

	/// <summary>
	/// The keys the window takes from the game while it has them: Ctrl+F, Ctrl+W, Home, End, Escape over the find bar -
	/// and Escape over nothing else, which shuts the window (<see cref="_keyShut"/>).
	/// </summary>
	private bool _hasKeys, _clickedOutside;
	private bool _keyFind, _keyClose, _keyNewTab, _keyHome, _keyEnd, _keyEscape, _keyShut;

	/// <summary>
	/// The frame the window last had the focus in, as the library gives it: of it and the mod window, both shown and
	/// neither clicked last, the one focused later stands in front and is shut first by an Escape the game left
	/// (<c>CSession._UnhandledInput</c>).
	/// </summary>
	public ulong FocusedFrame { get; private set; }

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

	/// <summary>
	/// The link under the mouse this frame and the last - whether a mod's text gave it, which a command's preview says - and
	/// since when it has been: its preview shows after half a second.
	/// </summary>
	private (CWikiAddress Address, string Text, bool ByMod)? _hoverNow, _hoverLast;
	private ulong _hoverSince;
	private const ulong PreviewAfterMs = 500;

	/// <summary>How deep in folds the blocks drawn are: a fold inside another is drawn a step in.</summary>
	private int _foldDepth;

	/// <summary>The steps of the developer's <c>--wikitry=</c>, played one at a time once the page is drawn; a preview it holds open.</summary>
	private readonly Queue<string> _try = new();
	private int _tryWait;
	/// <summary>The real time, in ms, before which no step of <c>--wikitry=</c> is played: <c>wait:</c>.</summary>
	private ulong _tryUntil;
	private CWikiAddress? _forcedPreview;
	private bool _forcedTabTip;
	private int _perfFrames;
	private double _perfMost, _perfSum;

	// A page's colours, the look's (CWikiPalette): read from it as they are drawn, never written here.

	/// <summary>A mark: a fold's triangle, the spinner, the law in force, the tab shown. Amber in the Classic look.</summary>
	private Vec4 MarkInk => Look.Mark;
	/// <summary>The headings drawn in a colour of their own: a box's, the infobox's, a fold's. Amber in the Classic look.</summary>
	private Vec4 HeadingInk => Look.Heading;
	/// <summary>A warning's words: a preview not saved. Amber in the Classic look.</summary>
	private Vec4 WarningInk => Look.Warning;
	private Vec4 LinkColour => Look.Link;
	private Vec4 Muted => Look.Muted;
	/// <summary>A box's ground: a front page's box, the infobox, the contents.</summary>
	private Vec4 BoxGround => Look.BoxGround;

	/// <summary>Markup of the player's notes that could not be read, shown as typed (<c>wiki.md</c>, section 8.1).</summary>
	private Vec4 BrokenColour => Look.Broken;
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

	/// <summary>
	/// A tooltip of one text, for the item just drawn, wrapped at some 36 of the font's sizes; a muted line under it where
	/// one is given (a hint's "Click to keep it open").
	/// </summary>
	private void Tooltip(string text, string? foot = null)
	{
		if (ImGui.BeginTooltip())
		{
			ImGui.PushTextWrapPos(ImGui.GetFontSize() * 36);
			ImGui.TextUnformatted(text);
			if (foot is not null)
			{
				Coloured(Muted, foot);
			}
			ImGui.PopTextWrapPos();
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
		// In a Chinese game every text the Wiki hands out is read as it is drawn (CImGuiText; interface.md, section 6).
		_wiki = new CWiki(localise, CImGuiText.Reading) { EndGame = _endGame };
		_videoLocalise = localise;
		_texture = texture;
		_canvas.Texture = texture;
		_tabs.Add(new CWikiTab(_nextTab++, CWiki.Home));
		_address = Tab.Current.ToString();
	}

	/// <summary>
	/// The country its pages are read as from now on: a game watched, looked at through another. The page shown stays, and
	/// those kept are made anew when next asked for.
	/// </summary>
	public void LookThrough(string player)
	{
		_player = player;
		_built.Clear();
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

	public override void _ExitTree()
	{
		CImGuiTypeface.WikiSizeChanged -= Remeasure;
		// A move or a resize not yet let go of as the game ends is kept all the same.
		if (_keeper.Take() is { } place)
		{
			KeepPlace(place);
		}
	}

	/// <summary>What was measured in the fonts of another size, measured again.</summary>
	private void Remeasure()
	{
		_widths = new();
		_cellWidths = new();
		_rowHeights = new();
	}

	public bool IsShown => _shown;

	/// <summary>The mod's motion for the window (<c>window_motion</c> for <c>openhoi_wiki</c>); none, shown and hidden at once.</summary>
	public Content.Frontend.CWindowMotionLook? Motion
	{
		set => _motion.Use(value);
	}

	private readonly CImGuiWindowMotion _motion = new();
	private System.Numerics.Vector2 _motionHome;
	private double _delta;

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
			// Shown, the library gives it the focus, and so its keys: a click outside it before it was hidden does not count.
			_clickedOutside = false;
			Load(Tab);
		}
	}

	/// <summary>The window shut, as its cross shuts it: an Escape that nothing else took (<c>CSession._UnhandledInput</c>).</summary>
	public void Hide()
	{
		_shown = false;
		_hasKeys = false;
	}

	/// <summary>
	/// The window shown at an address: a link from elsewhere, or a run a script drives; <paramref name="byMod"/> where a mod's
	/// page asked for it, whose command saves only through the system's save dialog (<see cref="RunCommand"/>).
	/// </summary>
	public void Show(CWikiAddress address, bool byMod = false)
	{
		_shown = true;
		Navigate(address, remember: true, byMod);
	}

	/// <summary>How far down the page is to be shown once it is drawn - a developer's switch, for a picture.</summary>
	public void ScrollTo(float down) => Tab.ScrollWanted = down;

	private void Navigate(CWikiAddress address, bool remember, bool byMod = false)
	{
		// A command is run, not shown (CWikiWindowCommands).
		if (address.Kind == EWikiKind.Export)
		{
			RunCommand(address, byMod);
			return;
		}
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
		// Over the width the lead is centred in, so that a centred title stands over its lines.
		Title(page, ImGui.GetCursorPosX() + width);
		DrawFrom(page, width);
		DrawRevision(page, width);
		Rule(width, 0.35f);
		ImGui.Dummy(new Vec2(0, 4));
		_linked.Clear();
		if (page.LeadCentred)
		{
			CentredRuns(page.Lead, ImGui.GetCursorPosX(), width);
		}
		else
		{
			DrawRuns(page.Lead, width, prose: true);
		}
		ImGui.Dummy(new Vec2(0, 6));
		bool two = width >= CWikiWindowPlacing.FrontTwoColumns * Em;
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

	/// <summary>
	/// A box of a front page: its heading on a band - amber in the Classic look; in the others an encyclopedia's main
	/// page's, green for a featured box and blue for the rest, each band over a rule in its box's edge and on its tinted
	/// body - and every kind of block under it.
	/// </summary>
	private void Box(CWikiSection section, float width)
	{
		CWikiPalette.CBoxLook? tone = section.Featured ? Look.FeaturedBox : Look.FrontBox;
		ImGui.PushStyleColor(ImGuiCol.ChildBg, tone?.Ground ?? BoxGround);
		// The edge is drawn as the box begins: its colour is pushed for that alone, not for what is drawn inside.
		if (tone is not null)
		{
			ImGui.PushStyleColor(ImGuiCol.Border, tone.Border);
		}
		bool shown = ImGui.BeginChild("box" + section.Heading, new Vec2(width, 0), ImGuiChildFlags.Borders | ImGuiChildFlags.AutoResizeY);
		if (tone is not null)
		{
			ImGui.PopStyleColor();
		}
		if (shown)
		{
			float inner = ImGui.GetContentRegionAvail().X;
			Vec2 at = ImGui.GetCursorScreenPos();
			float band = ImGui.GetTextLineHeight() + 6;
			ImGui.GetWindowDrawList().AddRectFilled(at - new Vec2(4, 2), at + new Vec2(inner + 4, band - 2), ImGui.GetColorU32(tone?.Band ?? Look.Band));
			if (Look.BandRule)
			{
				ImGui.GetWindowDrawList().AddLine(at + new Vec2(-4, band - 2), at + new Vec2(inner + 4, band - 2),
					ImGui.GetColorU32(tone?.Border ?? Look.RuleInk(0.35f)));
			}
			ImGui.SetCursorPosY(ImGui.GetCursorPosY() + 1);
			BoldText(section.Heading, tone?.Ink ?? HeadingInk, section, EWikiFindIn.Heading);
			ImGui.Dummy(new Vec2(0, 4));
			_linked.Clear();
			DrawBlocks(section.Blocks, () => ImGui.GetContentRegionAvail().X - 4, box: true);
		}
		ImGui.EndChild();
		ImGui.PopStyleColor();
		ImGui.Spacing();
	}

	/// <summary>
	/// What a draw puts in a box's inside width, laid on the look's band where its headings need one
	/// (<see cref="CWikiPalette.HeaderBands"/>): the infobox's title and its bands, as an encyclopedia's infobox has its
	/// headers on a stronger grey than its body. Drawn as it is in the Classic look, whose amber tells them apart.
	/// </summary>
	private void OnBand(float inner, Action draw)
	{
		if (!Look.HeaderBands)
		{
			draw();
			return;
		}
		ImDrawListPtr list = ImGui.GetWindowDrawList();
		Vec2 at = ImGui.GetCursorScreenPos();
		list.ChannelsSplit(2);
		list.ChannelsSetCurrent(1);
		try
		{
			draw();
			float bottom = ImGui.GetCursorScreenPos().Y - ImGui.GetStyle().ItemSpacing.Y;
			list.ChannelsSetCurrent(0);
			list.AddRectFilled(at - new Vec2(4, 2), new Vec2(at.X + inner + 4, bottom + 2), ImGui.GetColorU32(Look.Band));
		}
		finally
		{
			// Merged whatever the draw did: a list left split draws nothing more of the window right.
			list.ChannelsSetCurrent(0);
			list.ChannelsMerge();
		}
	}

	/// <summary>A mod window's page as a page of the Wiki: its title, and its body drawn by its own Lua, as in its window.</summary>
	private void DrawModPage(CWikiPage page, CModPage modPage)
	{
		float width = ImGui.GetContentRegionAvail().X - 12;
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
		// And in the mod window's colours on its background, whatever the Wiki's look: its Lua chose its colours for them.
		(int, int) under = PushUnderPage();
		if (Look.OwnPage)
		{
			ImGui.PushStyleColor(ImGuiCol.ChildBg, _pageBackdrop);
			under.Item1++;
		}
		try
		{
			if (ImGui.BeginChild("modpage_" + modPage.Name, Vec2.Zero) && _modGathered == modPage.Name)
			{
				pages.Draw(modPage, new CCountryTag(_player), _canvas);
			}
			ImGui.EndChild();
		}
		finally
		{
			Pop(under);
			ImGui.PopFont();
		}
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
		_hintsDrawn = 0;
		// The "Article" and "Talk" tabs over the page; a page of the player's notes being edited drawn whole (CWikiWindowNotes).
		if (DrawNotes(page))
		{
			return;
		}
		DrawArticle(page);
	}

	/// <summary>A page's body as every page of the Wiki's is drawn: a page of notes and its preview too (section 8.1).</summary>
	private void DrawArticle(CWikiPage page)
	{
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

		// No word of the page's kind over its title: the tab row and the title say what the page is.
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
		DrawFrom(page, width);
		DrawRevision(page, width);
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
		if (page.Filters is { } filters)
		{
			DrawFilters(filters, BodyWidth());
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
		// Its categories, a line at its foot under a faint rule, as an encyclopedia's (CWikiPage.Categories), set against the
		// page's right edge: the label and its links one block, each line it wraps into flush right.
		if (page.Categories.Count > 0)
		{
			ImGui.Dummy(new Vec2(0, 10));
			Rule(BodyWidth(), 0.25f);
			List<CWikiRun> line = _categoryLines.GetValue(page.Categories, categories =>
			{
				var runs = new List<CWikiRun> { new(_wiki.Words.Text("WIKI_CATEGORIES", "Categories: "), Muted: true) };
				runs.AddRange(categories);
				return runs;
			});
			CentredRuns(line, ImGui.GetCursorPosX(), BodyWidth(), flushRight: true);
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
		int count = page.Sections.Count(s => s.Heading.Length > 0) + page.Statistics.Count + page.Trivia.Count;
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
		ImGui.PushStyleColor(ImGuiCol.ChildBg, BoxGround);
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
			Triangle(at + new Vec2(1, line * 0.2f + 1), line * 0.6f, open, ImGui.GetColorU32(MarkInk));
			PushFont(EWikiFont.Bold);
			ImGui.GetWindowDrawList().AddText(at + new Vec2(line + 4, 1), ImGui.GetColorU32(ImGuiCol.Text), label);
			ImGui.PopFont();
			if (open)
			{
				int heading = 0;
				// The headings stand in one column after the widest number, so "10.10" does not run into its heading.
				int last = page.Sections.Count + 2;
				float column = Math.Max(34 * Em, 6 * Em + new[] { $"{last}", $"{last}.{page.Statistics.Count}", $"{last}.{page.Trivia.Count}" }
					.Max(n => ImGui.CalcTextSize(n).X));
				void Entry(string number, string text, float indent)
				{
					int index = heading++;
					ImGui.SetCursorPosX(ImGui.GetCursorPosX() + indent);
					Coloured(Muted, number);
					ImGui.SameLine(ImGui.GetCursorPosX() + indent + column);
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
				int number = 0;
				for (int i = 0; i < page.Sections.Count; i++)
				{
					if (page.Sections[i].Heading.Length == 0)
					{
						heading++;
						continue;
					}
					Entry((++number).ToString(), page.Sections[i].Heading, 0);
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
					// A section of trivia with no heading - a country's list - has no line, its place among the headings kept.
					int numbered = 0;
					for (int i = 0; i < page.Trivia.Count; i++)
					{
						if (page.Trivia[i].Heading.Length == 0)
						{
							heading++;
							continue;
						}
						Entry($"{chapter}.{++numbered}", page.Trivia[i].Heading, 16 * Em);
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
		// A section of a page of notes with no heading - what stood before its first - has none drawn (section 8.1).
		if (text.Length == 0)
		{
			return;
		}
		PushFont(font);
		if (section is not null)
		{
			MarkLine(section, EWikiFindIn.Heading, text, ImGui.GetCursorScreenPos());
		}
		ImGui.TextUnformatted(text);
		if (section?.Hint is { } hint)
		{
			ImGui.SameLine(0, 0);
			HintMarker(section, hint);
		}
		ImGui.PopFont();
		if (rule)
		{
			Rule(width, 0.35f);
		}
	}

	/// <summary>
	/// A faint line across a width, not across the window: the infobox may stand beside it. White at the share given in
	/// the Classic look, the borders' colour in the others (<see cref="CWikiPalette.RuleInk"/>).
	/// </summary>
	private void Rule(float width, float alpha)
	{
		Vec2 at = ImGui.GetCursorScreenPos();
		ImGui.GetWindowDrawList().AddLine(at, at + new Vec2(width, 0), ImGui.GetColorU32(Look.RuleInk(alpha)));
		ImGui.Dummy(new Vec2(0, 3));
	}

	/// <summary>
	/// A section: a heading with a rule under it, or a statistic's, smaller and bold with none; its blocks under it; its
	/// hint, where pinned, last, where its note stood.
	/// </summary>
	private void DrawSection(CWikiSection section, int index, bool statistic)
	{
		Heading(section.Heading, statistic ? EWikiFont.Minor : EWikiFont.Section, BodyWidth(), rule: !statistic, section, index);
		_linked.Clear();
		DrawBlocks(section.Blocks, BodyWidth);
		if (section.Hint is { } hint && HintPinned(section))
		{
			DrawHintText(section, hint, BodyWidth());
			ImGui.Dummy(new Vec2(0, 3));
		}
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
				// Bold where the look's heading ink is near the text's (CWikiPalette.HeaderBands).
				if (Look.HeaderBands)
				{
					PushFont(EWikiFont.Bold);
				}
				MarkLine(block, EWikiFindIn.Subheading, block.Subheading, ImGui.GetCursorScreenPos());
				Coloured(HeadingInk, block.Subheading);
				if (Look.HeaderBands)
				{
					ImGui.PopFont();
				}
				if (block.Hint is { } subHint)
				{
					ImGui.SameLine(0, 0);
					HintMarker(block, subHint);
				}
			}
			else if (block.Hint is { } topHint)
			{
				BlockHintMarker(block, topHint, width());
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
			if (block.Table is { Gallery: { } gallery })
			{
				DrawGallery(block.Table, gallery, width);
			}
			else if (block.Table is not null)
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
			if (block.Rule)
			{
				ImGui.Dummy(new Vec2(0, 4));
				Rule(width(), 0.35f);
			}
			if (block.Card is { } card)
			{
				DrawCardBlock(card, block.CardFooter ?? "", width());
			}
			if (block.Hint is { } pinnedHint && HintPinned(block))
			{
				DrawHintText(block, pinnedHint, width());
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
		// The label bold where the look's heading ink is near the text's (CWikiPalette.HeaderBands).
		bool bold = Look.HeaderBands;
		if (bold)
		{
			PushFont(EWikiFont.Bold);
		}
		float labelWide = ImGui.CalcTextSize(fold.Label).X;
		if (bold)
		{
			ImGui.PopFont();
		}
		float wide = line + 4 + labelWide + (fold.Count.Length > 0 ? 10 + ImGui.CalcTextSize(fold.Count).X : 0);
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
		Triangle(at + new Vec2(1, line * 0.2f + 1), line * 0.6f, open, ImGui.GetColorU32(MarkInk));
		if (bold)
		{
			PushFont(EWikiFont.Bold);
		}
		MarkLine(fold, EWikiFindIn.Label, fold.Label, at + new Vec2(line + 4, 1));
		draw.AddText(at + new Vec2(line + 4, 1), ImGui.GetColorU32(HeadingInk), fold.Label);
		if (bold)
		{
			ImGui.PopFont();
		}
		if (fold.Count.Length > 0)
		{
			draw.AddText(at + new Vec2(line + 14 + labelWide, 1), ImGui.GetColorU32(Muted), fold.Count);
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
		ImGui.GetWindowDrawList().AddLine(new Vec2(top.X - 6, top.Y), new Vec2(top.X - 6, bottom), ImGui.GetColorU32(Look.RuleInk(0.18f)), 2f);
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
		float bullet = 14 * Em, step = 18 * Em;
		for (int i = 0; i < items.Count; i++)
		{
			// A list of the player's notes: an item a step in at each depth, a number where it is numbered (section 8.1).
			string marker = list.Marker(i);
			float indent = list.DepthOf(i) * step, room = Math.Max(bullet, ImGui.CalcTextSize(marker).X + 5 * Em);
			float y = ImGui.GetCursorPosY();
			ImGui.SetCursorPosX(left + indent);
			Coloured(Muted, marker);
			ImGui.SetCursorPos(new Vec2(left + indent + room, y));
			DrawRuns(items[i], width - indent - room);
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
		ImGui.PushStyleColor(ImGuiCol.ChildBg, BoxGround);
		if (ImGui.BeginChild("ohp_infobox", new Vec2(width, 0), ImGuiChildFlags.Borders | ImGuiChildFlags.AutoResizeY))
		{
			float inner = ImGui.GetContentRegionAvail().X;
			// Its title wrapped inside the box, each line centred.
			PushFont(EWikiFont.Minor);
			OnBand(inner, () => WrappedLines(page, EWikiFindIn.InfoboxTitle, page.InfoboxTitle, inner, centre: true, HeadingInk));
			ImGui.PopFont();
			if (page.InfoboxFlag is { } flag)
			{
				ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (inner - 138 * Em) / 2);
				Flag(flag, 138 * Em, 96 * Em);
			}
			// Its own picture, else the one shown where it has none (a province's terrain).
			if (((page.Picture is { } picture ? _texture(picture) : null) ?? (page.PictureOr is { } other ? _texture(other) : null)) is { } texture)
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
					OnBand(inner, () =>
					{
						float bandWide = ImGui.CalcTextSize(row.Label).X;
						ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(0, (inner - bandWide) / 2));
						MarkLine(row, EWikiFindIn.InfoLabel, row.Label, ImGui.GetCursorScreenPos());
						Coloured(HeadingInk, row.Label);
					});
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

	/// <summary>A country's flag at the cursor, so large; edged thinly where the look asks, so that a white one shows on a white page.</summary>
	private bool Flag(string tag, float w, float h)
	{
		if (_texture($"gfx/flags/{tag}.tga") is { } flag)
		{
			Widgets.Image(flag, new Vec2(w, h));
			if (Look.FlagEdge is { } edge)
			{
				ImGui.GetWindowDrawList().AddRect(ImGui.GetItemRectMin(), ImGui.GetItemRectMax(), ImGui.GetColorU32(edge));
			}
			return true;
		}
		return false;
	}

	/// <summary>The face a run's words are drawn in where it is no link: bold, italic or both; null for the body's.</summary>
	private static EWikiFont? FaceOf(CWikiRun run) => (run.Bold, run.Italic) switch
	{
		(true, true) => EWikiFont.BoldItalic,
		(true, false) => EWikiFont.Bold,
		(false, true) => EWikiFont.Italic,
		_ => null,
	};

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

	/// <summary>
	/// A run's words, by its lines: each word with the space after it, split once a page - and Chinese, written without
	/// spaces, between the characters a line may be broken between (<see cref="CWideText.Pieces"/>).
	/// </summary>
	private string[][] Words(CWikiRun run) => _words.GetValue(run, r => r.Text.Split('\n').Select(CWideText.Pieces).ToArray());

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
		List<CWikiRun>? hinted = null;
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
			// A web address outside the Wiki, an http or https one alone: drawn as a link, its address on hover, opened in the
			// system's browser.
			string? web = link is null && CWikiRun.IsWebAddress(run.Url) ? run.Url : null;
			var wordRects = new List<(Vec2 Min, Vec2 Max)>();
			bool hovered = false, clicked = false, middle = false;
			EWikiFont? face = link is null && web is null && detailKey is null ? FaceOf(run) : null;
			bool bold = face is not null;
			if (bold)
			{
				PushFont(face!.Value);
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
					if (link is not null || web is not null || detailKey is not null)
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
						if (run.Broken is { } why)
						{
							Coloured(BrokenColour, word);
							if (ImGui.IsItemHovered())
							{
								Tooltip(why);
							}
						}
						else if (run.Muted)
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
				_goNewByMod = run.ByMod;
			}
			else if (clicked && link is { } followed)
			{
				_go = followed;
				_goByMod = run.ByMod;
			}
			else if (clicked && web is not null)
			{
				OS.ShellOpen(web);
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
			// A "[?]" after the run's words, glued to the last; pinned, its text is printed under the paragraph.
			if (run.Hint is { } runHint && !_carding)
			{
				float markWide = HintWidth();
				At(markWide, glued: true);
				HintMarker(run, runHint);
				x += markWide;
				if (HintPinned(run))
				{
					(hinted ??= new()).Add(run);
				}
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
					_hoverNow = (previewed, run.Text, run.ByMod);
				}
				else if (web is not null)
				{
					Tooltip(web);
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
		foreach (CWikiRun pinned in hinted ?? new List<CWikiRun>())
		{
			ImGui.SetCursorPosX(left);
			DrawHintText(pinned, pinned.Hint!, right - left);
		}
	}
}
