using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Windows;
using OpenHOI3.Gui;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Screens;

/// <summary>
/// A mod's native pages on screen, in an enhanced game: each a window the interface files declare, filled by the
/// page's Lua. A page with a host screen has an opener put up while that screen is open, and its window goes when the
/// screen shuts. The page gathers as a page of the mod's own windows does - as its window opens, every two seconds and
/// when it asks, never while hours run - and what it orders is posted as a player's order. See
/// <c>docs/mechanics/nativepages.md</c>.
/// </summary>
public partial class CNativePages : Control
{
	/// <summary>How often an open page gathers again, in seconds, and how soon after an order of its own.</summary>
	private const double CollectEvery = 2.0;
	private const double AfterAnOrder = 0.25;

	/// <summary>The button in a page's opener window that opens and shuts the page's window.</summary>
	public const string OpenerButton = "open";

	/// <summary>The button in a page's window, where it has one, that shuts it.</summary>
	public const string CloseButton = "close";

	private sealed class CShown
	{
		public required CModPage Page { get; init; }
		public CGuiWindow? Opener { get; set; }
		public CGuiWindow? Window { get; set; }
		public CNativeWindowCanvas? Canvas { get; set; }
		public bool Gathered { get; set; }
		public ulong CollectedAt { get; set; }

		/// <summary>What its declared window was last handed, so that the same is not handed again.</summary>
		public string? Handed { get; set; }

		/// <summary>What its window's keys asked of the page, to be done where the game may be read.</summary>
		public List<(string Action, string Value)> Asked { get; } = new();

		/// <summary>Whether no file declares its window, or its opener's: asked once and not again every frame.</summary>
		public bool WindowUndeclared { get; set; }
		public bool OpenerUndeclared { get; set; }

		/// <summary>Whether its opener stands in its host's declared window, where that places it, and goes with it.</summary>
		public bool OpenerWithin { get; set; }
	}

	private CGuiContext _context = null!;
	private CSimulation _simulation = null!;
	private Func<IModPages?> _pages = () => null;
	private Func<bool> _busy = () => false;
	private Func<string, bool> _hostOpen = _ => false;
	private Func<string, bool> _hostCovered = _ => false;
	private Func<string, string, CGuiWindow?> _dockIn = (_, _) => null;
	private Func<string, CGuiWindow?> _screenWindow = _ => null;
	private CCountryTag _player;
	private List<CShown>? _shown;

	/// <param name="dockIn">
	/// The host's window a docked page's window is put in (section 7): the declared one that places it, or null where the
	/// host's does not.
	/// </param>
	public void Setup(CGuiContext context, CSimulation simulation, Func<IModPages?> pages, Func<bool> busy, Func<string, bool> hostOpen,
		Func<string, bool> hostCovered, CCountryTag player, Func<string, string, CGuiWindow?>? dockIn = null,
		Func<string, CGuiWindow?>? screenWindow = null)
	{
		_dockIn = dockIn ?? ((_, _) => null);
		_screenWindow = screenWindow ?? (_ => null);
		_context = context;
		_simulation = simulation;
		_pages = pages;
		_busy = busy;
		_hostOpen = hostOpen;
		_hostCovered = hostCovered;
		_player = player;
	}

	public override void _Ready()
	{
		Name = "NativePages";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
	}

	/// <summary>Opens a page's window by the page's name, or shuts it where it is up. Answers whether there is such a page.</summary>
	public bool Toggle(string name)
	{
		if (Pages()?.FirstOrDefault(shown => shown.Page.Name == name) is not { } page)
		{
			return false;
		}
		if (page.Window is null)
		{
			Open(page);
		}
		else
		{
			Shut(page);
		}
		return true;
	}

	private List<CShown>? Pages()
	{
		if (_shown is null && _pages() is { } pages)
		{
			_shown = pages.Pages.Where(page => page.IsNative).Select(page => new CShown { Page = page }).ToList();
		}
		return _shown;
	}

	private void Open(CShown page)
	{
		if (page.Window is not null || page.WindowUndeclared)
		{
			return;
		}
		// A window no file declares is reported once: a docked page asks for it every frame its host is up.
		if (CGuiWindow.Create(_context, page.Page.Window) is not { } window)
		{
			page.WindowUndeclared = true;
			return;
		}
		page.Window = window;
		page.Canvas = new CNativeWindowCanvas(window, _context, page.Page.Name);
		page.Gathered = false;
		page.CollectedAt = 0;
		page.Handed = null;
		page.Asked.Clear();
		CShown mine = page;
		window.PageActed += (action, value) => mine.Asked.Add((action, value));
		// A docked page's window goes in its host's, where the host's declaration places it, and moves with it. Where it does
		// not, it stands over the screen at its own position.
		if (page.Page.Dock.Length > 0 && _dockIn(page.Page.Host, page.Page.Window) is { } dock)
		{
			dock.AddChild(window);
		}
		else
		{
			(window.OwnSurface is { CoversScreen: true } && Veiled is not null ? Veiled : this).AddChild(window);
			// A page's own window raised as a screen is: an event's window that stood over the screens goes under it.
			if (Own(page))
			{
				WindowRaised?.Invoke();
			}
		}
		// Hidden until it is gathered and filled once: no frame of the bare layout.
		window.Visible = false;
		if (window.TryFindButton(CloseButton) is { } close)
		{
			close.Pressed += () => Shut(page);
			window.PutAwayBy(() => Shut(page));
		}
	}

	private void Shut(CShown page)
	{
		CGuiWindow? window = page.Window;
		page.Window = null;
		page.Canvas = null;
		page.Handed = null;
		page.Asked.Clear();
		if (window is null)
		{
			return;
		}
		// A declared window's leave plays first, the window kept on the screen that long (uilanguage.md, section 14).
		float going = IsInsideTree() ? window.GoInPlace() : 0f;
		if (going > 0f)
		{
			GetTree().CreateTimer(going).Timeout += () =>
			{
				if (IsInstanceValid(window))
				{
					window.QueueFree();
				}
			};
			return;
		}
		window.QueueFree();
	}

	/// <summary>Whether a page's window is up, by the page's name.</summary>
	public bool IsOpen(string name) => _shown?.Any(page => page.Page.Name == name && page.Window is not null) == true;

	/// <summary>Which pages' windows are up, a bit each in the pages' order: another figure, and another is open.</summary>
	public long OpenBits
	{
		get
		{
			long bits = 0;
			List<CShown> shown = _shown ?? NoneShown;
			for (int i = 0; i < shown.Count; i++)
			{
				bits |= shown[i].Window is not null ? 1L << (i & 63) : 0;
			}
			return bits;
		}
	}

	/// <summary>Whether a page's own window - one with neither a host nor a dock - is up: it stands as a screen does.</summary>
	public bool OwnWindowOpen
	{
		get
		{
			// A loop, not a query: asked every frame.
			foreach (CShown page in _shown ?? NoneShown)
			{
				if (page.Window is not null && Own(page))
				{
					return true;
				}
			}
			return false;
		}
	}

	private static readonly List<CShown> NoneShown = new();

	/// <summary>Every page's own window shut, as a country screen opens over them.</summary>
	public void ShutOwn()
	{
		foreach (CShown page in _shown ?? new List<CShown>())
		{
			if (Own(page) && page.Window is not null)
			{
				Shut(page);
			}
		}
	}

	private static bool Own(CShown page) => page.Page.Host.Length == 0 && page.Page.Dock.Length == 0 && page.Page.Screen.Length == 0;

	/// <summary>
	/// Whether a page is docked and its host is up: the in-game interface's (<c>hud</c>) always, a country screen's while it
	/// is open. A docked page's window is made as its host comes up and kept after, hidden with it, so that it goes with the
	/// screen's own way out; it is gathered only while the host is up.
	/// </summary>
	private bool DockUp(CShown page)
	{
		return page.Page.Host.Equals(HudHost, StringComparison.OrdinalIgnoreCase) || _hostOpen(page.Page.Host);
	}

	/// <summary>Where a page's window whose veil covers the screen is put, over what else hangs from the top bar; null for among the rest.</summary>
	public Control? Veiled { get; set; }

	/// <summary>A page's window that is no part of a screen has come up, over every window there is.</summary>
	public event Action? WindowRaised;

	/// <summary>The host of a page docked in the in-game interface, which is up for the whole game.</summary>
	public const string HudHost = "hud";

	public override void _Process(double delta)
	{
		if (Pages() is not { } shown || _pages() is not { } pages)
		{
			return;
		}
		foreach (CShown page in shown)
		{
			if (page.Page.Screen.Length > 0)
			{
				ProcessScreen(pages, page);
				continue;
			}
			if (page.Page.Dock.Length > 0)
			{
				ProcessDocked(pages, page);
				continue;
			}
			bool hosted = page.Page.Host.Length > 0;
			bool hostOpen = hosted && _hostOpen(page.Page.Host);
			// An opener its host's window went with is made afresh with the next.
			if (page.Opener is not null && !GodotObject.IsInstanceValid(page.Opener))
			{
				page.Opener = null;
			}
			// The opener stands while the host screen is open, and the window goes with the screen.
			if (hosted && page.Page.Opener.Length > 0)
			{
				bool fresh = false;
				if (hostOpen && page.Opener is null && !page.OpenerUndeclared)
				{
					fresh = MakeOpener(page);
				}
				else if (!hostOpen && page.Opener is not null && !page.OpenerWithin)
				{
					page.Opener.Leave();                    // by a mod's way out of it, where it declares one
					page.Opener = null;
				}
				// The opener is drawn over the host screen, so over the screen's own windows too: while one of those is
				// up - the production screen's convoy windows - it is put away, which a screen's own button would be
				// by standing under them.
				if (page.Opener is not null)
				{
					bool uncovered = page.OpenerWithin ? !page.Opener.UnderPanel : !_hostCovered(page.Page.Host);
					if (fresh)
					{
						page.Opener.Visible = uncovered;
					}
					else
					{
						// Covered and uncovered by a window of the screen's own: at once.
						page.Opener.ShowQuietly(uncovered);
					}
				}
			}
			if (hosted && !hostOpen && page.Window is not null)
			{
				Shut(page);
			}
			if (page.Window is null || page.Canvas is null)
			{
				continue;
			}
			Serve(pages, page);
		}
	}

	/// <summary>
	/// A screen's page (section 8): its window is the screen's, made and shown by the screen as a country screen's is, and
	/// served - gathered, handed what it gathered, its asking done - while the screen is open.
	/// </summary>
	private void ProcessScreen(IModPages pages, CShown page)
	{
		if (!_hostOpen(page.Page.Screen) || _screenWindow(page.Page.Screen) is not { } window)
		{
			return;
		}
		if (!ReferenceEquals(page.Window, window))
		{
			page.Window = window;
			page.Canvas = new CNativeWindowCanvas(window, _context, page.Page.Name);
			page.Gathered = false;
			page.CollectedAt = 0;
			page.Handed = null;
			page.Asked.Clear();
			CShown mine = page;
			window.PageActed += (action, value) => mine.Asked.Add((action, value));
		}
		Serve(pages, page);
	}

	/// <summary>
	/// A page's opener made and put up hidden, so that showing it plays a way in a mod gives it (frontendlook.md, section 8); false
	/// where no file declares it, which is reported once and not every frame the host is up. Where the host's declared window has a
	/// place for it, it is a part of that window, comes and goes with it and lies under what the screen puts over it; else it
	/// stands over the screen, under every page's window.
	/// </summary>
	private bool MakeOpener(CShown page)
	{
		if (CGuiWindow.Create(_context, page.Page.Opener) is not { } opener)
		{
			page.OpenerUndeclared = true;
			return false;
		}
		page.Opener = opener;
		CGuiWindow? within = _dockIn(page.Page.Host, page.Page.Opener);
		page.OpenerWithin = within is not null;
		if (within is not null)
		{
			within.AddChild(opener);
		}
		else
		{
			AddChild(opener);
			MoveChild(opener, 0);
		}
		opener.ShowQuietly(false);
		if (opener.TryFindButton(OpenerButton) is { } button)
		{
			button.Pressed += () => Toggle(page.Page.Name);
		}
		return true;
	}

	/// <summary>
	/// The pages docked in a screen made, gathered and filled once while that screen is drawn unseen behind the loading screen
	/// (<see cref="CCountryView.DrawUnseen"/>): a page's first gathering reads what the mod's files say once and for all, which
	/// held the frame the politics screen was first opened in some 90 ms.
	/// </summary>
	public void PrepareDocked(Func<string, bool> hosted)
	{
		if (Pages() is not { } shown || _pages() is not { } pages)
		{
			return;
		}
		foreach (CShown page in shown)
		{
			// An opener that is a part of the screen's window is laid out and drawn with it now, not in its first opening.
			if (page.Page.Opener.Length > 0 && page.Opener is null && !page.OpenerUndeclared && hosted(page.Page.Host)
				&& _dockIn(page.Page.Host, page.Page.Opener) is not null && MakeOpener(page))
			{
				page.Opener!.Visible = true;
			}
			if (page.Page.Dock.Length == 0 || page.Page.Screen.Length > 0 || !hosted(page.Page.Host))
			{
				continue;
			}
			Open(page);
			Serve(pages, page);                             // gathered
			Serve(pages, page);                             // and filled with it, and shown
		}
	}

	/// <summary>
	/// The pages docked in screens that are not prepared gathered once behind the loading screen, their windows not made, one at each step: what the mod's
	/// files say once and for all is read then, and not in the frame the screen is first opened in.
	/// </summary>
	public IEnumerable<string> GatherDocked(Func<string, bool> prepared)
	{
		if (Pages() is not { } shown || _pages() is not { } pages)
		{
			yield break;
		}
		foreach (CShown page in shown.ToList())
		{
			if (page.Page.Dock.Length == 0 || page.Gathered || prepared(page.Page.Host))
			{
				continue;
			}
			pages.Collect(_simulation.State, page.Page, _player);
			yield return page.Page.Name;
		}
	}

	/// <summary>A docked page: its window made as its host comes up, and served while it is up.</summary>
	private void ProcessDocked(IModPages pages, CShown page)
	{
		bool up = DockUp(page);
		// The host's window may be made again (a new game): a window whose dock went is made afresh.
		if (page.Window is not null && !GodotObject.IsInstanceValid(page.Window))
		{
			page.Window = null;
			page.Canvas = null;
		}
		if (up && page.Window is null)
		{
			Open(page);
		}
		if (!up || page.Window is null || page.Canvas is null || page.Window.UnderPanel)
		{
			return;
		}
		Serve(pages, page);
	}

	/// <summary>A page's window up: filled, handed what it gathered, its orders posted, and gathered again in time.</summary>
	private void Serve(IModPages pages, CShown page)
	{
		if (page.Window is null || page.Canvas is null)
		{
			return;
		}
		{
			if (page.Gathered)
			{
				pages.Fill(page.Page, _player, page.Canvas);
				// A screen's window is shown and hidden by its screen.
				if (page.Page.Screen.Length == 0)
				{
					page.Window.Visible = true;
				}
				if (page.Canvas.TakeClose())
				{
					Shut(page);
					return;
				}
			}
			// What it ordered as it filled is posted as a player's order, and it gathers again soon after.
			IReadOnlyList<Sim.Commands.CCommand> posted = pages.TakePosted();
			foreach (Sim.Commands.CCommand command in posted)
			{
				_simulation.Post(command);
			}
			if (posted.Count > 0)
			{
				page.CollectedAt = Time.GetTicksMsec() - (ulong)((CollectEvery - AfterAnOrder) * 1000.0);
			}
			if (pages.TakeRefresh())
			{
				page.CollectedAt = 0;
			}
			// What its keys asked is done where the game may be read, and gathered again at once to show what came of it.
			if (!_busy() && page.Asked.Count > 0)
			{
				foreach ((string action, string value) in page.Asked.ToArray())
				{
					pages.Act(_simulation.State, page.Page, _player, action, value);
				}
				page.Asked.Clear();
				foreach (Sim.Commands.CCommand command in pages.TakePosted())
				{
					_simulation.Post(command);
				}
				// Gathered again once the orders have reached the game - or at the next frame, where the page asked for that.
				page.CollectedAt = pages.TakeRefresh() ? 0 : Time.GetTicksMsec() - (ulong)((CollectEvery - AfterAnOrder) * 1000.0);
			}
			// Gathered after the frame's filling, for the next - and not while the game's hours run beside the frame.
			if (!_busy() && (!page.Gathered || Time.GetTicksMsec() - page.CollectedAt >= CollectEvery * 1000.0))
			{
				pages.Collect(_simulation.State, page.Page, _player);
				page.Gathered = true;
				// A Refresh asked for as it gathers is this page's: what it ordered has not reached the game yet.
				page.CollectedAt = pages.TakeRefresh() ? 0 : Time.GetTicksMsec();
				// A window drawn by its declaration is handed what was gathered, where it changed.
				if (page.Window.OwnSurface is { } surface && pages.Shown(page.Page) is { } json && json != page.Handed)
				{
					page.Handed = json;
					surface.TakeData(json);
				}
			}
		}
	}
}
