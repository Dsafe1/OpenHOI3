using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Script;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Modifiers;

namespace OpenHOI3.Screens;

/// <summary>
/// The Strategic Effects window, <c>modifier_window</c>: a row for every triggered modifier the player's country might
/// have, in file order, filled as it opens and again once a game day while it is open. The bottom bar's
/// <c>menubar_modifiers_button</c> opens and shuts it, its <c>close_button</c> shuts it. In an enhanced game whose mod
/// declares the two tabs, they stand in the heading's place and the second shows the event modifiers the country holds;
/// and whose mod declares the search, a box narrows either view to the rows whose name or values hold what is typed.
/// See <c>docs/mechanics/strategiceffects.md</c>.
/// </summary>
public sealed partial class CStrategicEffectsView : Control
{
	private CGuiContext _context = null!;
	private CSimulation _simulation = null!;
	private CCountry _player = null!;
	private CGuiWindow? _window;
	private CGuiListBox? _list;
	/// <summary>The list's rows, each null until it is made: only what comes near the view is.</summary>
	private readonly List<CStrategicEffectsEntry?> _rows = new();

	/// <summary>What fills a row with what stands at its place, as the list was last filled.</summary>
	private Action<CStrategicEffectsEntry, int> _show = (_, _) => { };
	private CDate? _filledOn;

	/// <summary>The two tabs, where the mod declares them in an enhanced game.</summary>
	private CGuiButton? _strategicTab;
	private CGuiButton? _eventTab;

	/// <summary>Whether the event modifiers are shown, the second tab chosen; kept while the window is shut.</summary>
	private bool _events;

	/// <summary>Whether the rows were last made for the event modifiers, so that a change of tab makes them again.</summary>
	private bool _rowsForEvents;

	/// <summary>An enhanced game's search's box, where the mod declares the search, and what says what it is for.</summary>
	private CGuiTextBox? _searchText;
	private Control? _searchHint;

	/// <summary>What the search's box holds; kept while the window is shut, as the box keeps it.</summary>
	private string _search = "";

	/// <summary>The search's two keys, where the mod declares them: the effects in force alone, and those that are not; pressed again, all.</summary>
	private CGuiButton? _onlyActive;
	private CGuiButton? _onlyInactive;

	/// <summary>Which are listed: those in force, those not in force, or both where null; kept as the text is.</summary>
	private bool? _inForce;

	public void Setup(CGuiContext context, CSimulation simulation, CCountry player)
	{
		_context = context;
		_simulation = simulation;
		_player = player;
	}

	public bool IsOpen => _window is { IsUp: true };

	public override void _Ready()
	{
		Name = "StrategicEffects";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_window = CGuiWindow.Create(_context, CStrategicEffectsText.WindowName);
		if (_window is null)
		{
			return;
		}
		AddChild(_window);
		_list = _window.FindListBox("modifier_list");
		if (_window.TryFindButton("close_button") is { } close)
		{
			close.Pressed += () => SetOpen(false);
		}
		if (_simulation.State.Rules.Enhanced)
		{
			MakeTabs(_window);
			MakeSearch(_window);
		}
		_window.Visible = false;
	}

	/// <summary>
	/// An enhanced game's search, the mod's window put into this one, its corner measured from this one's: a box that
	/// narrows both views to the rows whose name or values hold what is typed (section 9). A press anywhere else gives
	/// the keyboard back, the window standing open while the game is played.
	/// </summary>
	private void MakeSearch(CGuiWindow window)
	{
		if (_context.Types.FindWindow(CModifierSearch.WindowName) is null
			|| CGuiWindow.Create(_context, CModifierSearch.WindowName) is not { } search)
		{
			return;
		}
		window.AddChild(search);
		_searchHint = search.TryFindElement(CModifierSearch.HintName);
		_searchText = search.FindTextBox(CModifierSearch.TextName);
		_onlyActive = search.TryFindButton(CModifierSearch.ActiveName);
		_onlyInactive = search.TryFindButton(CModifierSearch.InactiveName);
		if (_onlyActive is not null)
		{
			_onlyActive.Pressed += () => Only(true);
		}
		if (_onlyInactive is not null)
		{
			_onlyInactive.Pressed += () => Only(false);
		}
		ShowOnly();
		if (_searchText is not { } box)
		{
			return;
		}
		box.Searches = true;
		box.Typed += () =>
		{
			_search = box.Text;
			ShowHint();
			if (IsOpen)
			{
				Fill();
				// What is kept is shown from its top: the place the whole list was scrolled to says nothing of it.
				_list?.ScrollTo(0);
			}
		};
		ShowHint();
	}

	/// <summary>One of the two keys pressed: those effects alone, or all of them again.</summary>
	private void Only(bool inForce)
	{
		_inForce = _inForce == inForce ? null : inForce;
		ShowOnly();
		if (IsOpen)
		{
			Fill();
			_list?.ScrollTo(0);
		}
	}

	/// <summary>The key of what is listed lit; both off over the events' effects, which are all in force.</summary>
	private void ShowOnly()
	{
		foreach ((CGuiButton? key, bool inForce) in new[] { (_onlyActive, true), (_onlyInactive, false) })
		{
			if (key is not null)
			{
				key.Chosen = !_events && _inForce == inForce;
				key.Disabled = _events;
			}
		}
	}

	/// <summary>The search's hint shown while nothing is typed.</summary>
	private void ShowHint()
	{
		if (_searchHint is not null)
		{
			_searchHint.Visible = _search.Length == 0;
		}
	}

	/// <summary>
	/// An enhanced game's two tabs, the mod's window put into this one, its corner measured from this one's: the heading
	/// put away, the first tab the window's own view, the second the event modifiers (section 7).
	/// </summary>
	private void MakeTabs(CGuiWindow window)
	{
		if (_context.Types.FindWindow(CEventEffectsText.TabsWindowName) is null
			|| CGuiWindow.Create(_context, CEventEffectsText.TabsWindowName) is not { } tabs)
		{
			return;
		}
		window.AddChild(tabs);
		_strategicTab = tabs.FindButton(CEventEffectsText.StrategicTabName);
		_eventTab = tabs.FindButton(CEventEffectsText.EventTabName);
		if (_strategicTab is not null)
		{
			_strategicTab.Pressed += () => Choose(false);
		}
		if (_eventTab is not null)
		{
			_eventTab.Pressed += () => Choose(true);
		}
		if (window.TryFindElement(CEventEffectsText.HeadingName) is { } heading)
		{
			heading.Visible = false;
		}
		ShowTabs();
	}

	/// <summary>A tab chosen: the window filled again with its view.</summary>
	private void Choose(bool events)
	{
		if (_events == events)
		{
			return;
		}
		_events = events;
		ShowTabs();
		ShowOnly();
		if (IsOpen)
		{
			Fill();
		}
	}

	/// <summary>The chosen tab in its sprite's first frame and the other in its second, as the original's tabs are drawn.</summary>
	private void ShowTabs()
	{
		_window?.Publish("effects", _events ? "events" : "triggered");
		_strategicTab?.SetFrame(_events ? 2 : 1);
		_eventTab?.SetFrame(_events ? 1 : 2);
	}

	/// <summary>Opens it where it is shut, filled at once, and shuts it where it is open.</summary>
	public void Toggle()
	{
		SetOpen(!IsOpen);
	}

	public void SetOpen(bool open)
	{
		if (_window is null)
		{
			return;
		}
		// One a mod declares with a way out takes it first (uilanguage.md, section 14).
		if (!open)
		{
			_window.HideGoing();
			if (_searchText is not null && _context.KeyboardFocus == _searchText)
			{
				// Shut, the search's box gives the keyboard up, so that it does not type again unasked as the window opens.
				_context.KeyboardFocus = null;
			}
			return;
		}
		_window.ShowAgain();
		Fill();
	}

	/// <summary>Once a game day while it is open.</summary>
	public override void _Process(double delta)
	{
		if (IsOpen && _filledOn != _simulation.State.Date)
		{
			Fill();
		}
	}

	private void Fill()
	{
		if (_list is null)
		{
			FillRows();
			return;
		}
		_list.Fill(FillRows);                               // laid out once at the end, not at every row
	}

	private void FillRows()
	{
		CGameState state = _simulation.State;
		_filledOn = state.Date;
		if (_list is null)
		{
			return;
		}
		Func<string, string> localise = _context.Localisation.Localise;
		bool narrows = CModifierSearch.Narrows(_search);
		if (_events)
		{
			List<CTimedModifier> given = CEventEffectsText.Rows(_player);
			if (narrows)
			{
				given.RemoveAll(one => !CModifierSearch.Passes(_search, CEventEffectsText.Name(localise, one),
					CEventEffectsText.Effect(localise, one)));
			}
			ShowRows(given.Count, true, (row, i) => row.ShowTimed(state, given[i]));
			return;
		}
		List<CStrategicEffectRow> rows = CStrategicEffectsText.Rows(state, _player);
		if (_inForce is { } wanted)
		{
			rows.RemoveAll(row => row.Present != wanted);
		}
		if (narrows)
		{
			rows.RemoveAll(row => !CModifierSearch.Passes(_search, CStrategicEffectsText.Name(localise, row.Entry),
				CStrategicEffectsText.Effect(localise, row.Entry, _player)));
		}
		ShowRows(rows.Count, false, (row, i) => row.Show(rows[i]));
	}

	/// <summary>
	/// The list's rows, made again only where their number has changed - or the view has, so that no row keeps what the
	/// other view set on it -, each as it comes near what the list shows; those there are filled again.
	/// </summary>
	private void ShowRows(int count, bool events, Action<CStrategicEffectsEntry, int> show)
	{
		_show = show;
		if (count == _rows.Count && events == _rowsForEvents)
		{
			for (int i = 0; i < count; i++)
			{
				if (_rows[i] is { } there)
				{
					show(there, i);
				}
			}
			return;
		}
		_list!.Clear();
		_rows.Clear();
		_rowsForEvents = events;
		float height = 0f;
		for (int i = 0; i < count; i++)
		{
			int at = i;
			_rows.Add(null);
			if (i > 0)
			{
				_list.AddLater(height, () => MakeRow(at));
			}
			else if (MakeRow(0) is { } first)
			{
				_list.Add(first);
				height = first.Size.Y;
			}
			else
			{
				return;
			}
		}
	}

	private CGuiWindow? MakeRow(int at)
	{
		if (CStrategicEffectsEntry.Create(_context, Words, _player, _simulation.State.Rules.Enhanced) is not { } row)
		{
			return null;
		}
		_rows[at] = row;
		_show(row, at);
		return row.Window;
	}

	private CScriptWords Words() => new(_context.Localisation.Localise, _simulation.State, _player.Tag);
}
