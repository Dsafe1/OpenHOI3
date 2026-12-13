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
/// declares the two tabs, they stand in the heading's place and the second shows the event modifiers the country holds.
/// See <c>docs/mechanics/strategiceffects.md</c>.
/// </summary>
public sealed partial class CStrategicEffectsView : Control
{
	private CGuiContext _context = null!;
	private CSimulation _simulation = null!;
	private CCountry _player = null!;
	private CGuiWindow? _window;
	private CGuiListBox? _list;
	private readonly List<CStrategicEffectsEntry> _rows = new();
	private CDate? _filledOn;

	/// <summary>The two tabs, where the mod declares them in an enhanced game.</summary>
	private CGuiButton? _strategicTab;
	private CGuiButton? _eventTab;

	/// <summary>Whether the event modifiers are shown, the second tab chosen; kept while the window is shut.</summary>
	private bool _events;

	/// <summary>Whether the rows were last made for the event modifiers, so that a change of tab makes them again.</summary>
	private bool _rowsForEvents;

	public void Setup(CGuiContext context, CSimulation simulation, CCountry player)
	{
		_context = context;
		_simulation = simulation;
		_player = player;
	}

	public bool IsOpen => _window is { Visible: true };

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
		}
		_window.Visible = false;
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
		if (IsOpen)
		{
			Fill();
		}
	}

	/// <summary>The chosen tab in its sprite's first frame and the other in its second, as the original's tabs are drawn.</summary>
	private void ShowTabs()
	{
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
		_window.Visible = open;
		if (open)
		{
			Fill();
		}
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
		CGameState state = _simulation.State;
		_filledOn = state.Date;
		if (_list is null)
		{
			return;
		}
		if (_events)
		{
			List<CTimedModifier> given = CEventEffectsText.Rows(_player);
			if (MakeRows(given.Count, true))
			{
				for (int i = 0; i < given.Count; i++)
				{
					_rows[i].ShowTimed(state, given[i]);
				}
			}
			return;
		}
		List<CStrategicEffectRow> rows = CStrategicEffectsText.Rows(state, _player);
		if (MakeRows(rows.Count, false))
		{
			for (int i = 0; i < rows.Count; i++)
			{
				_rows[i].Show(rows[i]);
			}
		}
	}

	/// <summary>
	/// The list's rows, made again only where their number has changed - or the view has, so that no row keeps what the
	/// other view set on it. Answers false where a row could not be made.
	/// </summary>
	private bool MakeRows(int count, bool events)
	{
		if (count == _rows.Count && events == _rowsForEvents)
		{
			return true;
		}
		_list!.Clear();
		_rows.Clear();
		_rowsForEvents = events;
		for (int i = 0; i < count; i++)
		{
			if (CStrategicEffectsEntry.Create(_context, Words, _player, _simulation.State.Rules.Enhanced) is not { } row)
			{
				return false;
			}
			_rows.Add(row);
			_list.Add(row.Window);
		}
		return true;
	}

	private CScriptWords Words() => new(_context.Localisation.Localise, _simulation.State, _player.Tag);
}
