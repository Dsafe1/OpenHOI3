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
	private readonly HashSet<string> _open = new();
	private int _detail;
	private bool _toTop;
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
		if (ImGui.IsItemEdited())
		{
			_found = _address.StartsWith(CWikiAddress.Scheme, StringComparison.OrdinalIgnoreCase) || _gameBusy() ? new() : _wiki.Search(_simulation.State, _address, 15);
		}
		ImGui.SameLine();
		if (ImGui.Button(w.Text("WIKI_BAR_GO", "Go") + "##go") || entered)
		{
			if (CWikiAddress.Parse(_address) is { } address)
			{
				Navigate(address, remember: true);
			}
			else if (_found.Count > 0)
			{
				Navigate(_found[0].Address, remember: true);
			}
			else
			{
				_message = w.Text("WIKI_NOTHING_FOUND", "Nothing found for \"$TEXT$\".", ("TEXT", _address));
			}
		}
		ImGui.SameLine();
		if (ImGui.Button(w.Text("WIKI_BAR_COPY", "Copy link") + "##copy"))
		{
			ImGui.SetClipboardText(_current.ToString());
			_message = w.Text("WIKI_COPIED", "Copied $ADDRESS$", ("ADDRESS", _current.ToString()));
		}
		ImGui.SameLine();
		if (ImGui.Button(w.Text("WIKI_BAR_REFRESH", "Refresh") + "##refresh"))
		{
			_stale = true;
		}
		if (_found.Count > 0)
		{
			ImGui.Indent(120);
			foreach ((CWikiAddress address, string name, string kind) in _found)
			{
				if (ImGui.Selectable($"{name}##found{address}"))
				{
					_go = address;
				}
				ImGui.SameLine();
				ImGui.TextColored(Muted, kind);
			}
			ImGui.Unindent(120);
		}
		if (_message.Length > 0)
		{
			ImGui.TextDisabled(_message);
		}
	}

	// ---- The page -----------------------------------------------------------------------------------------------------

	/// <summary>A front page: its title, lead, and its sections in two columns of boxes, as an encyclopedia's main page.</summary>
	private void DrawFront(CWikiPage page)
	{
		float width = ImGui.GetContentRegionAvail().X - 12;
		ImGui.SetWindowFontScale(1.7f);
		ImGui.TextUnformatted(page.Title);
		ImGui.SetWindowFontScale(1f);
		ImGui.PushStyleColor(ImGuiCol.Text, Muted);
		DrawRuns(page.From, width);
		ImGui.PopStyleColor();
		ImGui.Separator();
		_linked.Clear();
		DrawRuns(page.Lead, width, prose: true);
		ImGui.Spacing();
		if (!ImGui.BeginTable("ohp_front", 2, ImGuiTableFlags.SizingStretchSame))
		{
			return;
		}
		ImGui.TableNextRow();
		for (int column = 0; column < 2; column++)
		{
			ImGui.TableSetColumnIndex(column);
			float inner = ImGui.GetContentRegionAvail().X - 6;
			var sections = column == 0 ? page.Sections.Take(page.SplitAt) : page.Sections.Skip(page.SplitAt);
			foreach (CWikiSection section in sections)
			{
				ImGui.PushStyleColor(ImGuiCol.ChildBg, new Vec4(1f, 1f, 1f, 0.04f));
				if (ImGui.BeginChild("box" + section.Heading, new Vec2(inner, 0), ImGuiChildFlags.Borders | ImGuiChildFlags.AutoResizeY))
				{
					BoldText(section.Heading, Amber);
					ImGui.Separator();
					_linked.Clear();
					foreach (CWikiBlock block in section.Blocks.Where(b => b.Paragraph is not null))
					{
						DrawRuns(block.Paragraph!, ImGui.GetContentRegionAvail().X - 4, prose: true);
					}
				}
				ImGui.EndChild();
				ImGui.PopStyleColor();
				ImGui.Spacing();
			}
		}
		ImGui.EndTable();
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
		const float infoboxWidth = 330f;
		if (!ImGui.BeginTable("ohp_layout", 2, ImGuiTableFlags.SizingStretchProp))
		{
			return;
		}
		ImGui.TableSetupColumn("text", ImGuiTableColumnFlags.WidthStretch);
		ImGui.TableSetupColumn("infobox", ImGuiTableColumnFlags.WidthFixed, infoboxWidth);
		ImGui.TableNextRow();
		ImGui.TableSetColumnIndex(0);
		float width = ImGui.GetContentRegionAvail().X - 12;

		ImGui.TextColored(Muted, page.Kind);
		if (page.Flag is { } titleFlag)
		{
			Flag(titleFlag, 36, 25);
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
		ImGui.Separator();
		ImGui.Spacing();
		_linked.Clear();
		DrawRuns(page.Lead, width, prose: true);
		foreach (CWikiSection section in page.Sections)
		{
			DrawSection(section, width, 1.35f);
		}
		if (page.Statistics.Count > 0)
		{
			ImGui.Spacing();
			Heading(_wiki.Words.Text("WIKI_SECTION_STATISTICS", "Statistics"), 1.5f);
			foreach (CWikiSection section in page.Statistics)
			{
				DrawSection(section, width, 1.15f);
			}
		}

		ImGui.TableSetColumnIndex(1);
		DrawInfobox(page, infoboxWidth - 8);
		ImGui.EndTable();
	}

	private static void Heading(string text, float scale)
	{
		ImGui.Spacing();
		ImGui.SetWindowFontScale(scale);
		ImGui.TextUnformatted(text);
		ImGui.SetWindowFontScale(1f);
		ImGui.Separator();
	}

	private void DrawSection(CWikiSection section, float width, float scale)
	{
		Heading(section.Heading, scale);
		_linked.Clear();
		foreach (CWikiBlock block in section.Blocks)
		{
			if (block.Subheading is not null)
			{
				ImGui.Spacing();
				ImGui.TextColored(Amber, block.Subheading);
			}
			if (block.Paragraph is not null)
			{
				DrawRuns(block.Paragraph, width, prose: true);
			}
			if (block.Table is not null)
			{
				DrawTable(block.Table);
			}
			if (block.Chart is not null)
			{
				DrawChart(block.Chart, width);
			}
			if (block.Note is not null)
			{
				ImGui.PushStyleColor(ImGuiCol.Text, Muted);
				ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
				ImGui.TextWrapped(block.Note);
				ImGui.PopTextWrapPos();
				ImGui.PopStyleColor();
			}
			ImGui.Spacing();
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

	private void Flag(string tag, float w, float h)
	{
		if (_texture($"gfx/flags/{tag}.tga") is { } flag)
		{
			Widgets.Image(flag, new Vec2(w, h));
		}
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
	/// once; in a table or the infobox, flags before countries and every link a link.
	/// </summary>
	private void DrawRuns(IReadOnlyList<CWikiRun> runs, float width, bool prose)
	{
		// Each piece placed where this keeps count - x along the line, y the line's top - and never by the library's own
		// same-line rule, which a wrapped line once drew over the line before.
		float left = ImGui.GetCursorPosX(), right = left + width;
		float x = left, y = ImGui.GetCursorPosY();
		float line = ImGui.GetTextLineHeightWithSpacing();
		bool any = false;
		void NewLine()
		{
			x = left;
			y += line;
		}
		void At(float itemWidth)
		{
			if (x > left && x + itemWidth > right + 1)
			{
				NewLine();
			}
			ImGui.SetCursorPos(new Vec2(x, y));
			any = true;
		}
		foreach (CWikiRun run in runs)
		{
			if (run.Detail is not null)
			{
				if (x > left)
				{
					NewLine();
				}
				ImGui.SetCursorPos(new Vec2(left, y));
				// Open or shut by this window alone, once, as the button goes down: the library's own tree node opens on the
				// press over its arrow and on the release over its label, so a click could open it and shut it again. Kept by
				// the page and the run's place, which do not change while the page is read.
				string key = _current + "#" + _detail++;
				bool open = _open.Contains(key);
				ImGui.PushID(key);
				ImGui.SetNextItemOpen(open, ImGuiCond.Always);
				ImGui.TreeNodeEx(run.Text, ImGuiTreeNodeFlags.SpanAvailWidth | ImGuiTreeNodeFlags.NoTreePushOnOpen);
				if (ImGui.IsItemClicked(ImGuiMouseButton.Left))
				{
					open = !open;
					if (!_open.Add(key))
					{
						_open.Remove(key);
					}
				}
				if (open)
				{
					ImGui.Indent();
					ImGui.PushStyleColor(ImGuiCol.Text, Muted);
					ImGui.PushTextWrapPos(left + width - 4);
					ImGui.TextWrapped(run.Detail);
					ImGui.PopTextWrapPos();
					ImGui.PopStyleColor();
					ImGui.Unindent();
				}
				ImGui.PopID();
				y = ImGui.GetCursorPosY();
				x = left;
				any = false;
				continue;
			}
			if (run.Flag is { } flag && !prose)
			{
				At(26);
				ImGui.SetCursorPos(new Vec2(x, y + 1));
				Flag(flag, 22, 15);
				x += 26;
			}
			// A link named again in running text is plain; the words of a link are kept to underline it whole on hover.
			CWikiAddress? link = run.Link is { } named && (!prose || _linked.Add(named)) ? named : null;
			var wordRects = new List<(Vec2 Min, Vec2 Max)>();
			bool hovered = false;
			string[] lines = run.Text.Split('\n');
			for (int l = 0; l < lines.Length; l++)
			{
				if (l > 0)
				{
					NewLine();
				}
				foreach (string word in System.Text.RegularExpressions.Regex.Split(lines[l], "(?<= )").Where(t => t.Length > 0))
				{
					float wide = ImGui.CalcTextSize(word).X;
					At(wide);
					if (link is { } target)
					{
						ImGui.TextColored(LinkColour, word);
						wordRects.Add((ImGui.GetItemRectMin(), ImGui.GetItemRectMin() + ImGui.CalcTextSize(word.TrimEnd())));
						hovered |= ImGui.IsItemHovered();
						if (ImGui.IsItemClicked(ImGuiMouseButton.Left))
						{
							_go = target;
						}
					}
					else if (run.Bold)
					{
						BoldText(word, ImGui.GetStyle().Colors[(int)ImGuiCol.Text]);
					}
					else
					{
						ImGui.TextUnformatted(word);
					}
					x += wide;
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
			}
		}
		// Below the last line, so what follows starts under it.
		ImGui.SetCursorPos(new Vec2(left, y + (any ? line : 0)));
		ImGui.Dummy(new Vec2(0, 0));
	}

	private void DrawTable(CWikiTable table)
	{
		bool headers = table.Columns.Any(c => c.Header.Length > 0);
		ImGui.PushID(_id++);
		if (ImGui.BeginTable("t", table.Columns.Count, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp))
		{
			// A column of figures as wide as its widest figure or its heading, once a page: never clipped.
			if (!_widths.TryGetValue(table, out float[]? widths))
			{
				widths = table.Columns.Select((c, i) => c.Figure ? Math.Max(ImGui.CalcTextSize(c.Header).X,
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
					ImGui.TableSetupColumn(header, ImGuiTableColumnFlags.WidthStretch);
				}
			}
			bool sortable = table.Sortable && table.Keys.Count == table.Rows.Count;
			var sorted = _sorted.TryGetValue(table, out var chosen) ? chosen : (Column: -1, Down: false, Order: Enumerable.Range(0, table.Rows.Count).ToArray());
			if (headers && !sortable)
			{
				ImGui.TableHeadersRow();
			}
			else if (headers)
			{
				// A heading sorts by its column, a second click the other way; the arrow shows which.
				ImGui.TableNextRow(ImGuiTableRowFlags.Headers);
				for (int c = 0; c < table.Columns.Count; c++)
				{
					ImGui.TableSetColumnIndex(c);
					string arrow = sorted.Column == c ? (sorted.Down ? " ▼" : " ▲") : "";
					ImGui.TableHeader(table.Columns[c].Header + arrow + "##h" + c);
					if (ImGui.IsItemClicked())
					{
						bool down = sorted.Column == c ? !sorted.Down : table.Columns[c].Figure;
						int column = c;
						var order = Enumerable.Range(0, table.Rows.Count)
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
			foreach ((List<List<CWikiRun>> cells, bool total) in sorted.Order.Select(i => table.Rows[i]))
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
						else
						{
							ImGui.TextUnformatted(text);
						}
					}
					else
					{
						DrawRuns(cells[i], ImGui.GetContentRegionAvail().X);
					}
				}
			}
			ImGui.EndTable();
		}
		ImGui.PopID();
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
