using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using ImGuiGodot;
using ImGuiNET;
using OpenHOI3.Content.Windows;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.Screens;

/// <summary>
/// the Wiki, the in-game encyclopedia of the playthrough (<c>docs/mechanics/wiki.md</c>), drawn with Dear ImGui as
/// the mod window is: a browser's bar - back, forward, the player's country, an address box that takes an address
/// (<c>wiki://battle/2206</c>) or a name to search for, and a button that copies the address to share - over the page,
/// its title and text on the left and its infobox on the right, its statistics a chapter at its end. What a page says
/// is <see cref="CWiki"/>'s; it is made only while the game runs no hours (<see cref="Setup"/>'s gameBusy), and kept
/// and drawn every frame. F9 shows and hides it, and a button on the top bar (<c>CSession</c>).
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
	private CWikiAddress _current;
	private CWikiPage? _page;
	private bool _stale = true;
	private readonly Stack<CWikiAddress> _back = new();
	private readonly Stack<CWikiAddress> _forward = new();
	private string _address = "";
	private string _message = "";
	private List<(CWikiAddress Address, string Name, string Kind)> _found = new();
	private CWikiAddress? _go;
	private int _id;
	private int _mapWanted;

	/// <summary>Centres the map on a province: the session's map, given when the window is made.</summary>
	public Action<int>? ShowOnMap { get; set; }
	/// <summary>The runs with a text behind them that are open, by page and their place among such runs on it.</summary>
	/// <summary>The parts of pages flipped from how they open - folds, capped lists and tables, events' texts - by page and place.</summary>
	private readonly HashSet<string> _expanded = new();
	private int _detail;
	private int _part;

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
	private bool _toTop;

	/// <summary>How far down the page is to be shown once it is drawn - a developer's switch, for a picture.</summary>
	private float _scrollTo;

	public void ScrollTo(float down) => _scrollTo = down;
	private readonly Dictionary<CWikiTable, float[]> _widths = new(ReferenceEqualityComparer.Instance);
	/// <summary>A sortable table's order as its reader chose it, by a heading's click: the column, and whether down.</summary>
	private readonly Dictionary<CWikiTable, (int Column, bool Down, int[] Order)> _sorted = new(ReferenceEqualityComparer.Instance);

	private static readonly Vec4 Amber = new(0.886f, 0.635f, 0.149f, 1f);
	private static readonly Vec4 LinkColour = new(0.60f, 0.76f, 1f, 1f);
	private static readonly Vec4 Muted = new(0.62f, 0.64f, 0.52f, 1f);
	/// <summary>The two sides' colours, red and blue, as the draw list takes them (ABGR); worked out with no library context.</summary>
	private static readonly uint[] Sides = { 0xFF6673F2u, 0xFFF2B380u, 0xFF73D98Cu, 0xFF52C2F2u };

	/// <summary>The key that shows and hides it.</summary>
	public static readonly Key ToggleKey = Key.F9;

	/// <summary>Has to be called before the node enters the tree.</summary>
	/// <summary>The mods' pages and articles the Wiki shows as its own (<c>docs/mechanics/wiki.md</c>, section 6).</summary>
	private Func<IModPages?> _modPages = () => null;

	/// <summary>The canvas a mod's page draws on here, as in the mod's window; its settings are that window's, where there is one.</summary>
	private readonly CImGuiCanvas _canvas = new();

	/// <summary>Which mod page last gathered, and when: it gathers every two seconds while shown, never while hours run.</summary>
	private string? _modGathered;
	private ulong _modCollectedAt;
	private const double ModCollectEvery = 2.0;

	/// <summary>The mods' pages and articles, and the mod window's settings a page may read and set.</summary>
	public void SetMods(Func<IModPages?> pages, Func<IModWiki?> wiki, Func<string, string>? setting, Action<string, string>? setSetting)
	{
		_modPages = pages;
		_wiki.ModPages = pages;
		_wiki.ModWiki = wiki;
		_canvas.Setting = setting;
		_canvas.SetSetting = setSetting;
	}

	public void Setup(Func<string, string> localise, Func<bool> gameBusy, CSimulation simulation, string player, Func<string, Texture2D?> texture)
	{
		_gameBusy = gameBusy;
		_simulation = simulation;
		_player = player;
		_wiki = new CWiki(localise);
		_texture = texture;
		_canvas.Texture = texture;
		_current = CWiki.Home;
		_address = _current.ToString();
	}

	public override void _Ready()
	{
		Name = "Wiki";
		ProcessMode = ProcessModeEnum.Always;
		// The library's typeface and look as the mod window sets them, where no mod window does - a game enhanced by the
		// save it was loaded from and not by its folders has none.
		CImGuiTypeface.Ensure();
		if (GetParent()?.GetChildren().OfType<CModWindows>().Any() != true)
		{
			CModWindows.ArmyGreen();
		}
	}

	public bool IsShown => _shown;

	/// <summary>Whether its address box is being typed into: the keys are then its own.</summary>
	public bool IsTyping => _shown && ImGui.GetIO().WantTextInput;

	public void Toggle()
	{
		_shown = !_shown;
		_stale = true;
	}

	/// <summary>The window shown at an address: a link from elsewhere, or a run a script drives.</summary>
	public void Show(CWikiAddress address)
	{
		_shown = true;
		Navigate(address, remember: true);
	}

	private void Navigate(CWikiAddress address, bool remember)
	{
		if (remember && !address.Equals(_current))
		{
			_back.Push(_current);
			_forward.Clear();
		}
		_current = address;
		_address = address.ToString();
		_found.Clear();
		_message = "";
		_stale = true;
		_toTop = true;
	}

	/// <summary>
	/// The mouse over the window is the window's alone, as the mod window has it (<see cref="CModWindows._Input"/>), which
	/// the user's hand tried on 2026-11-22. A scripted click (<c>--click=</c>) does not reach the library's window
	/// (<c>modwindows.md</c>, section 8): what is clicked inside it is tried by hand.
	/// </summary>
	public override void _Input(InputEvent @event)
	{
		if (_shown && @event is InputEventMouse && ImGui.GetIO().WantCaptureMouse)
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
		}
	}

	/// <summary>Back through the pages read, or forward again.</summary>
	private void Step(bool forward)
	{
		Stack<CWikiAddress> from = forward ? _forward : _back, to = forward ? _back : _forward;
		if (from.Count > 0)
		{
			to.Push(_current);
			Navigate(from.Pop(), remember: false);
		}
	}

	public override void _Process(double delta)
	{
		// A mod's page, here or in its own window, asks for a page of the Wiki's: the Wiki opens at it.
		if (_modPages() is { } asked && asked.TakeWikiOpen() is { } wanted && CWikiAddress.Parse(wanted) is { } address)
		{
			Show(address);
		}
		if (!_shown)
		{
			return;
		}
		// The last child is the first asked for input; the mod window keeps that place while it is shown.
		if (GetParent() is { } parent && GetIndex() != parent.GetChildCount() - 1 && parent.GetChild(parent.GetChildCount() - 1) is not CModWindows)
		{
			parent.MoveChild(this, -1);
		}
		// The page is made while the game runs no hours; meanwhile the last one is drawn.
		if (_stale && !_gameBusy())
		{
			_page = _wiki.Page(_simulation.State, _current, _player);
			_stale = false;
			_widths.Clear();
			_sorted.Clear();
			if (_page is null)
			{
				_message = _wiki.Words.Text("WIKI_NO_PAGE", "There is no page at $ADDRESS$.", ("ADDRESS", _current.ToString()));
			}
		}

		bool open = true;
		ImGui.SetNextWindowPos(new Vec2(80, 110), ImGuiCond.FirstUseEver);
		ImGui.SetNextWindowSize(new Vec2(1040, 760), ImGuiCond.FirstUseEver);
		if (ImGui.Begin("Wiki###openhoiwiki", ref open))
		{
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
			_detail = 0;
			_part = 0;
			// Alt and an arrow, back and forward, while the window has the keys and nothing is typed.
			if (ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows) && !ImGui.GetIO().WantTextInput && ImGui.GetIO().KeyAlt)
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
			DrawBar();
			ImGui.Separator();
			if (ImGui.BeginChild("ohp_page", Vec2.Zero, ImGuiChildFlags.None))
			{
				// A new page opens at its top, not where the last one was left.
				if (_toTop && !_stale)
				{
					ImGui.SetScrollY(0);
					_toTop = false;
				}
				else if (_scrollTo > 0 && !_stale && _page is not null && ImGui.GetScrollMaxY() > 0)
				{
					ImGui.SetScrollY(Math.Min(_scrollTo, ImGui.GetScrollMaxY()));
					_scrollTo = 0;
				}
				if (_page is not null)
				{
					DrawPage(_page);
				}
				else
				{
					ImGui.TextDisabled(_message.Length > 0 ? _message : "…");
				}
			}
			ImGui.EndChild();
			// Over the page, so drawn after it.
			DrawFound();
		}
		ImGui.End();
		if (!open)
		{
			_shown = false;
		}
		ServeModPage(_shown ? _page?.ModPage : null);
		if (_go is { } go)
		{
			_go = null;
			Navigate(go, remember: true);
		}
		if (_mapWanted > 0)
		{
			int province = _mapWanted;
			_mapWanted = 0;
			_shown = false;
			ShowOnMap?.Invoke(province);
		}
	}

	// ---- The bar ------------------------------------------------------------------------------------------------------

	private void DrawBar()
	{
		CWikiWords w = _wiki.Words;
		ImGui.BeginDisabled(_back.Count == 0);
		if (ImGui.Button("<##back"))
		{
			Step(forward: false);
		}
		ImGui.EndDisabled();
		ImGui.SameLine();
		ImGui.BeginDisabled(_forward.Count == 0);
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
		float buttons = ImGui.CalcTextSize(w.Text("WIKI_BAR_GO", "Go") + w.Text("WIKI_BAR_COPY", "Copy link") + w.Text("WIKI_BAR_REFRESH", "Refresh")).X + 80;
		ImGui.SetNextItemWidth(Math.Max(160, ImGui.GetContentRegionAvail().X - buttons));
		bool entered = ImGui.InputTextWithHint("##address", w.Text("WIKI_BAR_HINT", "An address, or a name to search for"), ref _address, 256,
			ImGuiInputTextFlags.EnterReturnsTrue);
		_searching = ImGui.IsItemActive();
		_foundAt = new Vec2(ImGui.GetItemRectMin().X, ImGui.GetItemRectMax().Y + 2) - ImGui.GetWindowPos();
		_foundWidth = ImGui.GetItemRectSize().X;
		if (ImGui.IsItemEdited())
		{
			_foundIndex = -1;
			if (_gameBusy() && !_address.StartsWith(CWikiAddress.Scheme, StringComparison.OrdinalIgnoreCase))
			{
				Toast(w.Text("WIKI_SEARCH_WAITS", "The search waits while the game runs."));
			}
			_found = _address.StartsWith(CWikiAddress.Scheme, StringComparison.OrdinalIgnoreCase) || _gameBusy() || _address.Trim().Length == 0
				? new() : _wiki.Search(_simulation.State, _address, 10);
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
				Toast(w.Text("WIKI_NOTHING_FOUND", "Nothing found for \"$TEXT$\".", ("TEXT", _address)));
			}
		}
		ImGui.SameLine();
		if (ImGui.Button(w.Text("WIKI_BAR_COPY", "Copy link") + "##copy"))
		{
			ImGui.SetClipboardText(_current.ToString());
			Toast(w.Text("WIKI_COPIED", "Copied $ADDRESS$", ("ADDRESS", _current.ToString())));
		}
		ImGui.SameLine();
		if (ImGui.Button(w.Text("WIKI_BAR_REFRESH", "Refresh") + "##refresh"))
		{
			_stale = true;
		}
		if (_toast.Length > 0 && Time.GetTicksMsec() - _toastAt > 3000)
		{
			_toast = "";
		}
		if (_toast.Length > 0)
		{
			ImGui.TextDisabled(_toast);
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
			for (int i = 0; i < _found.Count; i++)
			{
				(CWikiAddress address, string name, string kind) = _found[i];
				float y = ImGui.GetCursorPosY();
				if (ImGui.Selectable($"{name}##found{address}", i == _foundIndex))
				{
					_go = address;
				}
				ImGui.SetCursorPos(new Vec2(Math.Max(ImGui.CalcTextSize(name).X + 16, inner - ImGui.CalcTextSize(kind).X), y));
				ImGui.TextColored(Muted, kind);
			}
			_overFound = ImGui.IsWindowHovered();
		}
		ImGui.EndChild();
		ImGui.PopStyleColor();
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
		ImGui.SetWindowFontScale(1.7f);
		ImGui.TextUnformatted(page.Title);
		ImGui.SetWindowFontScale(1f);
		ImGui.PushStyleColor(ImGuiCol.Text, Muted);
		DrawRuns(page.From, width);
		ImGui.PopStyleColor();
		Rule(width, 0.35f);
		ImGui.Dummy(new Vec2(0, 4));
		_linked.Clear();
		DrawRuns(page.Lead, width, prose: true);
		ImGui.Dummy(new Vec2(0, 6));
		bool two = width >= 820;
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
			BoldText(section.Heading, Amber);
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
		ImGui.TextColored(Muted, page.Kind);
		ImGui.SetWindowFontScale(1.7f);
		ImGui.TextUnformatted(page.Title);
		ImGui.SetWindowFontScale(1f);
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
			ImGui.TextDisabled(_wiki.Words.Text("WIKI_MOD_PAGE_NEEDS_PLAYER", "A mod's page is drawn for the country played; in a game watched there is none."));
			return;
		}
		// The page's name is the part's own, so that each keeps its own scrolling; a page not yet gathered waits, undrawn.
		if (ImGui.BeginChild("modpage_" + modPage.Name, Vec2.Zero) && _modGathered == modPage.Name)
		{
			pages.Draw(modPage, new CCountryTag(_player), _canvas);
		}
		ImGui.EndChild();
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
		}
	}

	private void DrawPage(CWikiPage page)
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
		const float boxWidth = 300f;
		float avail = ImGui.GetContentRegionAvail().X - 12;
		bool infobox = page.HasInfobox;
		bool floating = infobox && avail >= 640;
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

		ImGui.TextColored(Muted, page.Kind);
		if (page.Flag is { } titleFlag && Flag(titleFlag, 36, 25))
		{
			ImGui.SameLine();
		}
		ImGui.SetWindowFontScale(1.7f);
		ImGui.TextUnformatted(page.Title);
		ImGui.SetWindowFontScale(1f);
		// A page with a place: the map centred on it, and the window stepped aside to show it; F9 brings the page back.
		if (page.MapProvince > 0 && ShowOnMap is not null)
		{
			string label = _wiki.Words.Text("WIKI_SHOW_ON_MAP", "Show on map");
			ImGui.SameLine(Math.Max(ImGui.GetCursorPosX() + 12, width - ImGui.CalcTextSize(label).X - 8));
			if (ImGui.Button(label + "##map"))
			{
				_mapWanted = page.MapProvince;
			}
			if (ImGui.IsItemHovered())
			{
				ImGui.SetTooltip(_wiki.Words.Text("WIKI_SHOW_ON_MAP_TIP", "Centre the map here and step the window aside; F9 brings this page back."));
			}
		}
		ImGui.PushStyleColor(ImGuiCol.Text, Muted);
		DrawRuns(page.From, width);
		ImGui.PopStyleColor();
		Rule(width, 0.35f);
		ImGui.Dummy(new Vec2(0, 4));
		_linked.Clear();
		DrawRuns(page.Lead, BodyWidth(), prose: true);
		if (infobox && !floating)
		{
			ImGui.Dummy(new Vec2(0, 6));
			float box = Math.Min(avail, 340);
			ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(0, (avail - box) / 2));
			DrawInfobox(page, box);
		}
		foreach (CWikiSection section in page.Sections)
		{
			DrawSection(section, 1.35f, rule: true);
		}
		if (page.Statistics.Count > 0)
		{
			ImGui.Dummy(new Vec2(0, 6));
			Heading(_wiki.Words.Text("WIKI_SECTION_STATISTICS", "Statistics"), 1.5f, BodyWidth(), rule: true);
			foreach (CWikiSection section in page.Statistics)
			{
				DrawSection(section, 1.15f, rule: false);
			}
		}
		// A page shorter than its infobox still scrolls to the box's foot.
		if (ImGui.GetCursorPosY() < _floatBottom)
		{
			ImGui.SetCursorPosY(_floatBottom);
			ImGui.Dummy(Vec2.Zero);
		}
		_floatBottom = 0;
	}

	/// <summary>A section's heading, larger, with a faint rule under it at the body's width; a statistic's has none.</summary>
	private static void Heading(string text, float scale, float width, bool rule)
	{
		ImGui.Dummy(new Vec2(0, rule ? 10 : 6));
		ImGui.SetWindowFontScale(scale);
		ImGui.TextUnformatted(text);
		ImGui.SetWindowFontScale(1f);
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

	private void DrawSection(CWikiSection section, float scale, bool rule)
	{
		Heading(section.Heading, scale, BodyWidth(), rule);
		_linked.Clear();
		DrawBlocks(section.Blocks, BodyWidth);
	}

	/// <summary>The width of the body where the next block starts: narrower beside the floating infobox.</summary>
	private float BodyWidth() => ImGui.GetCursorPosY() < _floatBottom ? _narrowWidth : _fullWidth;

	/// <summary>Whether a part of the page shown - a fold, a list or a table's rows, an event's text - has been flipped from how it opens.</summary>
	private bool Expanded(string what) => _expanded.Contains(_current + "#" + what);

	private void Flip(string what)
	{
		string key = _current + "#" + what;
		if (!_expanded.Add(key))
		{
			_expanded.Remove(key);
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
				ImGui.TextColored(Amber, block.Subheading);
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
			if (block.Note is not null)
			{
				ImGui.PushStyleColor(ImGuiCol.Text, Muted);
				ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width());
				ImGui.TextWrapped(block.Note);
				ImGui.PopTextWrapPos();
				ImGui.PopStyleColor();
			}
			ImGui.Dummy(new Vec2(0, 3));
		}
	}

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
		ImGui.TextColored(LinkColour, label);
		if (ImGui.IsItemHovered())
		{
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
		}
		if (ImGui.IsItemClicked(ImGuiMouseButton.Left))
		{
			Flip(what);
		}
	}

	/// <summary>A heading that opens and shuts the blocks under it: a triangle, the label in amber, a muted count.</summary>
	private void DrawFold(CWikiFold fold, Func<float> width)
	{
		string what = "fold" + _part++;
		bool open = fold.Open != Expanded(what);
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
		draw.AddText(at + new Vec2(line + 4, 1), ImGui.GetColorU32(Amber), fold.Label);
		if (fold.Count.Length > 0)
		{
			draw.AddText(at + new Vec2(line + 14 + ImGui.CalcTextSize(fold.Label).X, 1), ImGui.GetColorU32(Muted), fold.Count);
		}
		if (open)
		{
			DrawBlocks(fold.Blocks, width);
		}
	}

	/// <summary>
	/// Dated entries as two columns - the date muted, left blank where the entry before gave it, and the entry hanging
	/// beside it - with no gap between them. An entry with a text opens to it below, under a triangle; shut, it costs no line.
	/// </summary>
	private void DrawTimeline(CWikiTimeline timeline, float width)
	{
		string what = "timeline" + _part++;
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
				ImGui.PushStyleColor(ImGuiCol.Text, Muted);
				ImGui.PushTextWrapPos(left + when - 6);
				ImGui.TextWrapped(entry.When);
				ImGui.PopTextWrapPos();
				ImGui.PopStyleColor();
				whenBottom = ImGui.GetCursorPosY();
			}
			last = entry.When;
			float text = left + when;
			ImGui.SetCursorPos(new Vec2(text, y));
			if (entry.Detail is { } detail)
			{
				string key = "detail" + _detail++;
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
					DrawDetail(detail, text + line + 2, left + width);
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

	/// <summary>A longer text opened under its entry: muted, wrapped, from a column to the right edge, a faint bar beside it.</summary>
	private static void DrawDetail(string detail, float from, float to)
	{
		ImGui.SetCursorPosX(from + 8);
		Vec2 top = ImGui.GetCursorScreenPos();
		ImGui.PushStyleColor(ImGuiCol.Text, Muted);
		ImGui.PushTextWrapPos(to - 4);
		ImGui.TextWrapped(detail);
		ImGui.PopTextWrapPos();
		ImGui.PopStyleColor();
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
		string what = "list" + _part++;
		bool capped = list.Cap > 0 && list.Items.Count > list.Cap;
		bool all = !capped || Expanded(what);
		var items = all ? list.Items : list.Items.Take(list.Cap).ToList();
		float left = ImGui.GetCursorPosX();
		if (list.Inline)
		{
			var runs = new List<CWikiRun>();
			for (int i = 0; i < items.Count; i++)
			{
				if (i > 0)
				{
					runs.Add(CWikiRun.Plain(", "));
				}
				runs.AddRange(items[i]);
			}
			DrawRuns(runs, width);
			if (capped)
			{
				string label = all ? " " + _wiki.Words.Text("WIKI_SHOW_FEWER", "Show fewer")
					: " " + _wiki.Words.Text("WIKI_AND_N_MORE", "and $N$ more", ("N", CWikiWords.Figure(list.Items.Count - items.Count)));
				float wide = ImGui.CalcTextSize(label).X;
				Vec2 at = _endX + wide > left + width ? new Vec2(left, _endY + ImGui.GetTextLineHeightWithSpacing()) : new Vec2(_endX, _endY);
				ImGui.SetCursorPos(at);
				ImGui.TextColored(LinkColour, label);
				if (ImGui.IsItemHovered())
				{
					ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
				}
				if (ImGui.IsItemClicked(ImGuiMouseButton.Left))
				{
					Flip(what);
				}
				ImGui.SetCursorPosX(left);
			}
			return;
		}
		foreach (List<CWikiRun> item in items)
		{
			float y = ImGui.GetCursorPosY();
			ImGui.TextColored(Muted, "•");
			ImGui.SetCursorPos(new Vec2(left + 14, y));
			DrawRuns(item, width - 14);
			ImGui.SetCursorPosX(left);
		}
		if (capped)
		{
			ImGui.SetCursorPosX(left + 14);
			ShowMore(what, list.Items.Count, all);
		}
	}

	private void DrawInfobox(CWikiPage page, float width)
	{
		ImGui.PushStyleColor(ImGuiCol.ChildBg, new Vec4(1f, 1f, 1f, 0.04f));
		if (ImGui.BeginChild("ohp_infobox", new Vec2(width, 0), ImGuiChildFlags.Borders | ImGuiChildFlags.AutoResizeY))
		{
			float inner = ImGui.GetContentRegionAvail().X;
			ImGui.SetWindowFontScale(1.15f);
			float titleWide = ImGui.CalcTextSize(page.InfoboxTitle).X;
			ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(0, (inner - titleWide) / 2));
			BoldText(page.InfoboxTitle, Amber);
			ImGui.SetWindowFontScale(1f);
			if (page.InfoboxFlag is { } flag)
			{
				ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (inner - 138) / 2);
				Flag(flag, 138, 96);
			}
			if (page.Picture is { } picture && _texture(picture) is { } texture)
			{
				// A counter's symbol without its frame, as a text draws one (CCounterIcons); a portrait whole, 150 high.
				Vector2 size = texture.GetSize();
				Vec2 uv0 = page.PictureSymbol ? new Vec2(CCounterIcons.Left, CCounterIcons.Top) : Vec2.Zero;
				Vec2 uv1 = page.PictureSymbol ? new Vec2(CCounterIcons.Right, CCounterIcons.Bottom) : Vec2.One;
				float aspect = size.X * (uv1.X - uv0.X) / Math.Max(1f, size.Y * (uv1.Y - uv0.Y));
				Vec2 shown = page.PictureSymbol ? new Vec2(120, 120 / aspect) : new Vec2(150 * aspect, 150);
				ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(0, (inner - shown.X) / 2));
				Widgets.Image(texture, shown, uv0, uv1);
			}
			foreach (CWikiInfoRow row in page.Infobox)
			{
				if (row.Band)
				{
					ImGui.Spacing();
					Centred(row.Label, Amber);
				}
				else if (row.Left is not null && row.Right is not { Count: > 0 })
				{
					// A row with nothing on its right - a list in the main page's box - takes the box's width.
					DrawRuns(row.Left, inner);
				}
				else if (row.Left is not null)
				{
					float half = inner / 2 - 6;
					ImGui.BeginGroup();
					DrawRuns(row.Left, half);
					ImGui.EndGroup();
					ImGui.SameLine(inner / 2 + 6);
					ImGui.BeginGroup();
					DrawRuns(row.Right!, half);
					ImGui.EndGroup();
				}
				else
				{
					BoldText(row.Label, ImGui.GetStyle().Colors[(int)ImGuiCol.Text]);
					// A label too long for its column - "Territorial changes" - has its value under it, indented.
					if (ImGui.CalcTextSize(row.Label).X + 8 < inner * 0.38f)
					{
						ImGui.SameLine(inner * 0.38f);
					}
					else
					{
						ImGui.SetCursorPosX(ImGui.GetCursorPosX() + inner * 0.38f);
					}
					ImGui.BeginGroup();
					DrawRuns(row.Value!, inner * 0.62f);
					ImGui.EndGroup();
				}
			}
		}
		ImGui.EndChild();
		ImGui.PopStyleColor();
	}

	private static void Centred(string text, Vec4 colour)
	{
		float inner = ImGui.GetContentRegionAvail().X;
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(0, (inner - ImGui.CalcTextSize(text).X) / 2));
		ImGui.TextColored(colour, text);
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
	/// Runs as flowing text, wrapped at a width: word by word, a link's words each a link, a flag before a country's name,
	/// a run with a longer text behind it a node that opens to it.
	/// </summary>
	/// <summary>
	/// The pages linked so far in the paragraph group being drawn: in running text a page is linked the first time it is
	/// named, as an encyclopedia does, and plain after.
	/// </summary>
	private readonly HashSet<CWikiAddress> _linked = new();

	/// <summary>A text drawn bold: the typeface has no bold of its own, so drawn twice, a pixel apart.</summary>
	private static void BoldText(string text, Vec4 colour)
	{
		Vec2 at = ImGui.GetCursorScreenPos();
		ImGui.TextColored(colour, text);
		ImGui.GetWindowDrawList().AddText(at + new Vec2(1, 0), ImGui.GetColorU32(colour), text);
	}

	private void DrawRuns(IReadOnlyList<CWikiRun> runs, float width) => DrawRuns(runs, width, prose: false);

	/// <summary>
	/// Runs as flowing text. In <paramref name="prose"/> - a lead or a section's paragraphs - no flags, and each page linked
	/// once; in a table, a list, a timeline or the infobox, flags before countries and every link a link. A run with a
	/// longer text is a triangle and its words, inline; opened, its text is drawn under the paragraph. With
	/// <paramref name="toggle"/>, a click on words that are no link is noted (<see cref="_plainClicked"/>) for the caller.
	/// </summary>
	private void DrawRuns(IReadOnlyList<CWikiRun> runs, float width, bool prose, bool toggle = false)
	{
		// Each piece placed where this keeps count - x along the line, y the line's top - and never by the library's own
		// same-line rule, which a wrapped line once drew over the line before.
		float left = ImGui.GetCursorPosX(), right = left + width;
		float x = left, y = ImGui.GetCursorPosY();
		float line = ImGui.GetTextLineHeightWithSpacing();
		bool any = false;
		_plainClicked = false;
		List<string>? opened = null;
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
			// A country as its flag alone, its name on hover: for a narrow column.
			if (run.FlagOnly && run.Flag is { } only && _texture($"gfx/flags/{only}.tga") is not null)
			{
				At(26);
				ImGui.SetCursorPos(new Vec2(x, y + 1));
				Flag(only, 22, 15);
				if (ImGui.IsItemHovered())
				{
					ImGui.SetTooltip(run.Text);
					if (run.Link is not null)
					{
						ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
					}
				}
				if (run.Link is { } flagLink && ImGui.IsItemClicked(ImGuiMouseButton.Left))
				{
					_go = flagLink;
				}
				x += 26;
				continue;
			}
			if (run.Flag is { } flag && !prose)
			{
				At(26);
				ImGui.SetCursorPos(new Vec2(x, y + 1));
				Flag(flag, 22, 15);
				x += 26;
			}
			// An entry that opens to a longer text: a triangle before its words, which open and shut it. Kept by the page and
			// the run's place, which do not change while the page is read.
			string? detailKey = null;
			bool detailOpen = false;
			if (run.Detail is not null)
			{
				detailKey = "detail" + _detail++;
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
			bool hovered = false, clicked = false;
			string[] lines = run.Text.Split('\n');
			for (int l = 0; l < lines.Length; l++)
			{
				if (l > 0)
				{
					NewLine();
				}
				bool first = l == 0;
				foreach (string word in System.Text.RegularExpressions.Regex.Split(lines[l], "(?<= )").Where(t => t.Length > 0))
				{
					float wide = ImGui.CalcTextSize(word).X;
					// A stop or a comma after a link stays on the link's line.
					At(wide, glued: first && ".,;:)!?".Contains(word[0]));
					first = false;
					if (link is not null || detailKey is not null)
					{
						ImGui.TextColored(LinkColour, word);
						wordRects.Add((ImGui.GetItemRectMin(), ImGui.GetItemRectMin() + ImGui.CalcTextSize(word.TrimEnd())));
						hovered |= ImGui.IsItemHovered();
						clicked |= ImGui.IsItemClicked(ImGuiMouseButton.Left);
					}
					else
					{
						if (run.Bold)
						{
							BoldText(word, run.Muted ? Muted : ImGui.GetStyle().Colors[(int)ImGuiCol.Text]);
						}
						else if (run.Muted)
						{
							ImGui.TextColored(Muted, word);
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
				}
			}
			if (clicked && link is { } target)
			{
				_go = target;
			}
			else if (clicked && detailKey is not null)
			{
				Flip(detailKey);
				detailOpen = !detailOpen;
			}
			if (detailOpen)
			{
				(opened ??= new()).Add(run.Detail!);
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
			}
		}
		_endX = x;
		_endY = y;
		// Below the last line, so what follows starts under it; then the texts opened in it.
		ImGui.SetCursorPos(new Vec2(left, y + (any ? line : 0)));
		ImGui.Dummy(new Vec2(0, 0));
		foreach (string detail in opened ?? Enumerable.Empty<string>())
		{
			DrawDetail(detail, left + 8, right);
			ImGui.SetCursorPosX(left);
		}
	}

	private void DrawTable(CWikiTable table, float width)
	{
		// A table with no rows says nothing: not drawn, not even its headings.
		if (table.Rows.Count == 0)
		{
			return;
		}
		bool headers = table.Columns.Any(c => c.Header.Length > 0);
		string what = "table" + _part++;
		ImGui.PushID(_id++);
		ImGuiTableFlags flags = ImGuiTableFlags.BordersOuterH | ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.RowBg | ImGuiTableFlags.PadOuterX
			| (table.Fit ? ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.NoHostExtendX : ImGuiTableFlags.SizingStretchProp);
		int[] body = Enumerable.Range(0, table.Rows.Count).Where(i => !table.Rows[i].Total).ToArray();
		bool capped = table.Cap > 0 && body.Length > table.Cap;
		bool all = !capped || Expanded(what);
		if (ImGui.BeginTable("t", table.Columns.Count, flags, new Vec2(table.Fit ? 0 : width, 0)))
		{
			// A column of figures as wide as its widest figure or its heading, once a page: never clipped.
			if (!_widths.TryGetValue(table, out float[]? widths))
			{
				widths = table.Columns.Select((c, i) => c.Figure ? Math.Max(ImGui.CalcTextSize(c.Header).X + 12,
					table.Rows.Select(r => i < r.Cells.Count ? ImGui.CalcTextSize(string.Concat(r.Cells[i].Select(x => x.Text))).X : 0).DefaultIfEmpty(0).Max()) + 14 : 0f).ToArray();
				_widths[table] = widths;
			}
			for (int c = 0; c < table.Columns.Count; c++)
			{
				(string header, bool figure) = table.Columns[c];
				if (figure)
				{
					ImGui.TableSetupColumn(header, ImGuiTableColumnFlags.WidthFixed, widths[c]);
				}
				else
				{
					ImGui.TableSetupColumn(header, table.Fit ? ImGuiTableColumnFlags.WidthFixed : ImGuiTableColumnFlags.WidthStretch);
				}
			}
			bool sortable = table.Sortable && table.Keys.Count == table.Rows.Count;
			// The rows in their order, a heading's sort applied; the totals after them, whatever the order.
			var sorted = _sorted.TryGetValue(table, out var chosen) ? chosen : (Column: -1, Down: false, Order: body);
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
						int column = c;
						var order = body
							.OrderBy(i => table.Keys[i][column], Comparer<IComparable>.Create((a, b) => a is string x && b is string y
								? string.Compare(x, y, StringComparison.CurrentCultureIgnoreCase) : a.CompareTo(b))).ToArray();
						if (down)
						{
							Array.Reverse(order);
						}
						sorted = (c, down, order);
						_sorted[table] = sorted;
					}
				}
			}
			var shown = (all ? sorted.Order : sorted.Order.Take(table.Cap)).Concat(Enumerable.Range(0, table.Rows.Count).Where(i => table.Rows[i].Total));
			foreach ((List<List<CWikiRun>> cells, bool total) in shown.Select(i => table.Rows[i]))
			{
				ImGui.TableNextRow();
				if (total)
				{
					ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg0, ImGui.GetColorU32(new Vec4(1f, 1f, 1f, 0.07f)));
				}
				for (int i = 0; i < cells.Count && i < table.Columns.Count; i++)
				{
					ImGui.TableSetColumnIndex(i);
					if (table.Columns[i].Figure)
					{
						string text = string.Concat(cells[i].Select(r => r.Text));
						ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize(text).X);
						if (total)
						{
							ImGui.TextColored(Amber, text);
						}
						else if (cells[i].All(r => r.Muted))
						{
							ImGui.TextColored(Muted, text);
						}
						else
						{
							ImGui.TextUnformatted(text);
						}
					}
					else
					{
						// A fitted table's columns are as wide as their words: nothing in them wraps.
						DrawRuns(cells[i], table.Fit ? 4000f : ImGui.GetContentRegionAvail().X);
					}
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

	/// <summary>A chart at the page's width: its value axis with gridlines, its time axis by months or years as its span suits, a line a side.</summary>
	private void DrawChart(CWikiChart chart, float width)
	{
		if (chart.Points.Count < 2)
		{
			return;
		}
		const float height = 210f, L = 64, R = 12, T = 14, B = 26;
		Vec2 origin = ImGui.GetCursorScreenPos();
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		uint grid = ImGui.GetColorU32(new Vec4(1f, 1f, 1f, 0.12f)), label = ImGui.GetColorU32(Muted), ink = ImGui.GetColorU32(ImGuiCol.Text);
		int x0 = chart.Points[0].Day, x1 = chart.Points[^1].Day;
		long most = Math.Max(1, chart.Points.Max(p => p.Values.Max()));
		double magnitude = Math.Pow(10, Math.Floor(Math.Log10(most / 4.0)));
		double step = new[] { 1, 2, 2.5, 5, 10 }.Select(m => m * magnitude).First(s => most / s <= 5);
		double top = Math.Ceiling(most / step) * step;
		float X(int day) => origin.X + L + (width - L - R) * (day - x0) / Math.Max(1, x1 - x0);
		float Y(double v) => origin.Y + T + (height - T - B) * (float)(1 - v / top);
		for (double v = 0; v <= top + 1e-9; v += step)
		{
			draw.AddLine(new Vec2(origin.X + L, Y(v)), new Vec2(origin.X + width - R, Y(v)), grid);
			var invariant = System.Globalization.CultureInfo.InvariantCulture;
			string text = v >= 1e6 ? (v / 1e6).ToString("0.#", invariant) + "M" : v >= 1e4 ? (v / 1e3).ToString("0", invariant) + "k" : v.ToString("0", invariant);
			draw.AddText(new Vec2(origin.X + L - 8 - ImGui.CalcTextSize(text).X, Y(v) - 8), label, text);
		}
		// Time ticks: every month, every three or six, or every year, as many as the width takes.
		double months = (x1 - x0) / 30.44;
		int room = Math.Max(1, (int)((width - L - R) / 70));
		int every = new[] { 1, 2, 3, 6, 12, 24 }.FirstOrDefault(n => months / n <= room, 48);
		CDate first = CDate.FromDayNumber(x0);
		int lastYear = -1;
		for (int m = first.Year * 12 + first.Month - 1; ; m++)
		{
			var tick = new CDate(m / 12, m % 12 + 1, 1);
			if (tick.DayNumber > x1)
			{
				break;
			}
			if (tick.DayNumber < x0 || m % every != 0)
			{
				continue;
			}
			// A month by its first three letters, or whole where it has fewer.
			string month = _wiki.Words.Month(tick.Month) is { Length: > 3 } named ? named[..3] : _wiki.Words.Month(tick.Month);
			string text = every >= 12 ? tick.Year.ToString() : lastYear != tick.Year ? $"{month} {tick.Year}" : month;
			lastYear = tick.Year;
			draw.AddLine(new Vec2(X(tick.DayNumber), origin.Y + T), new Vec2(X(tick.DayNumber), origin.Y + height - B), grid);
			draw.AddText(new Vec2(X(tick.DayNumber) - ImGui.CalcTextSize(text).X / 2, origin.Y + height - B + 6), label, text);
		}
		draw.AddLine(new Vec2(origin.X + L, origin.Y + height - B), new Vec2(origin.X + width - R, origin.Y + height - B), ink);
		for (int line = 0; line < chart.Lines.Count; line++)
		{
			uint colour = Sides[chart.Lines[line].Colour % Sides.Length];
			for (int i = 1; i < chart.Points.Count; i++)
			{
				draw.AddLine(new Vec2(X(chart.Points[i - 1].Day), Y(chart.Points[i - 1].Values[line])), new Vec2(X(chart.Points[i].Day), Y(chart.Points[i].Values[line])), colour, 2.5f);
			}
			if (chart.Lines.Count > 1)
			{
				string name = chart.Lines[line].Label;
				draw.AddText(new Vec2(origin.X + width - R - 4 - ImGui.CalcTextSize(name).X, origin.Y + T + line * 17), colour, name);
			}
		}
		draw.AddText(new Vec2(origin.X + L + 6, origin.Y + T), ink, chart.Unit);
		ImGui.Dummy(new Vec2(width, height));
	}
}
