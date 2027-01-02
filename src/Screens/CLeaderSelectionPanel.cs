using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Screens;

/// <summary>
/// The window a leader is chosen in: the original's <c>leader_selection_panel</c>,
/// opened from a unit's panel. At its head the leader the unit had as it opened, with
/// the two buttons that promote and demote him; under it a row for every leader the unit
/// may be given, sorted by one of four keys and narrowed by a filter of traits; and the
/// buttons that leave the unit with nobody, take every leader of the country off its
/// unit after asking, and turn the country's own choosing of leaders off and on. A
/// leader chosen, "no leader", "remove all" and "back" each hide it, and its owner ends
/// it once hidden. See <c>docs/mechanics/leaders.md</c>, section 12.
/// </summary>
public sealed class CLeaderSelectionPanel
{
	/// <summary>The sort, which the original keeps for as long as it runs, whatever game is loaded.</summary>
	private static ELeaderSort s_sort = ELeaderSort.Name;
	private static bool s_reversed;

	/// <summary>An enhanced game's search's two ticks, kept from one window to the next while the engine runs, whatever game is loaded.</summary>
	private static bool s_searchNames = true;
	private static bool s_searchTraits = true;
	private static bool s_searchDeployed;

	private readonly CGuiContext _context;
	private readonly CSimulation _simulation;
	private readonly CCountry? _player;
	private readonly CUnit _unit;
	private readonly CCountry? _owner;
	private readonly CLeader? _leader;
	private readonly ELeaderType _type;
	private readonly Dictionary<ELeaderType, List<CTrait?>> _kept;
	private readonly CLeaderTraitFilter _filter;
	private readonly CGuiWindow _window;
	private readonly CGuiWindow? _filterWindow;
	private readonly CGuiListBox? _list;
	private readonly CGuiIcon? _rank;

	/// <summary>The leaders listed, in the list's order.</summary>
	private List<CLeader> _listed = new();

	/// <summary>The rows made, in the order they came into view: a leader's is made as the list first shows it.</summary>
	private readonly List<CLeaderEntry> _rows = new();
	private readonly List<CTraitFilterRow> _filterRows = new();

	/// <summary>The search, kept by the window's owner for each kind of leader: whether it is open and what was typed outlive the window.</summary>
	private readonly CLeaderSearch _search;
	private CGuiWindow? _searchWindow;
	private CGuiTextBox? _searchText;

	/// <summary>The mod's window that says the list is narrowed, shown while it is, and its text.</summary>
	private CGuiWindow? _activeWindow;
	private CGuiTextBox? _activeText;

	/// <summary>Raised by "remove all": whoever owns the window asks first.</summary>
	public event Action? RemoveAllPressed;

	private CLeaderSelectionPanel(Control parent, CGuiWindow window, CGuiContext context, CSimulation simulation,
		CCountry? player, CUnit unit, Dictionary<ELeaderType, List<CTrait?>> kept, Dictionary<ELeaderType, CLeaderSearch> keptSearches)
	{
		_window = window;
		_context = context;
		_simulation = simulation;
		_player = player;
		_unit = unit;
		_leader = unit.Leader;
		_type = CLeaders.TypeFor(unit);
		_kept = kept;
		_filter = CLeaderTraitFilter.Load(kept.GetValueOrDefault(_type), simulation.State.Traits);
		if (!keptSearches.TryGetValue(_type, out CLeaderSearch? search))
		{
			keptSearches[_type] = search = new CLeaderSearch();
		}
		_search = search;
		_search.Names = s_searchNames;
		_search.Traits = s_searchTraits;
		_search.Deployed = s_searchDeployed;
		_owner = simulation.State.Country(unit.Owner);
		parent.AddChild(window);
		// Before the rows and the trait icons are put in, which answer for themselves.
		if (_owner is { } owner)
		{
			window.SetTooltips(name => CLeaderWindowTooltips.Panel(context.Localisation.Localise, simulation.State, owner,
				unit, _leader, name));
		}

		Button("back_button", Close);
		Button("noleader_button", () =>
		{
			Post(new CAssignLeaderCommand(_unit.Owner, _unit.Id, null));
			Close();
		});
		Button("removeall_button", () =>
		{
			RemoveAllPressed?.Invoke();
			Close();
		});
		Button("sort_name", () => Resort(ELeaderSort.Name));
		Button("sort_skill", () => Resort(ELeaderSort.Skill));
		Button("sort_rank", () => Resort(ELeaderSort.Rank));
		Button("sort_traits", () => Resort(ELeaderSort.Traits));
		if (window.FindButton("filter_traits") is { } filter)
		{
			filter.Pressed += ToggleFilter;
			filter.RightPressed += () =>
			{
				_filter.AllOn(_simulation.State.Traits);
				ShowFilter();
				Fill();
			};
		}
		if (window.FindButton("auto_assign") is { } autoAssign)
		{
			autoAssign.Checked = _player?.AutoAssignLeaders ?? false;
			autoAssign.Pressed += () =>
			{
				if (_player is not null)
				{
					Post(new CToggleAutoAssignLeadersCommand(_player.Tag));
				}
			};
		}

		// The head: the unit's leader as the window opened, or the original's empty one.
		if (window.FindTextBox("selected_leader_name") is { } name)
		{
			name.Text = CLeaderWindowText.Name(_leader, context.Localisation.Localise);
		}
		if (window.FindTextBox("selected_leader_skill") is { } skill)
		{
			skill.Text = CLeaderWindowText.Skill(simulation.State, _leader, context.Localisation.Localise);
		}
		CTraitIconEntry.Fill(context, window.FindBox("selected_leader_traits"), _leader);
		_rank = window.FindIcon("selected_leader_rank");
		CGuiButton? promote = window.FindButton("promote");
		CGuiButton? demote = window.FindButton("demote");
		if (_leader is { } leader)
		{
			CLeaderEntry.ShowPortrait(context, window.FindIcon("selected_photo"), leader);
			if (promote is not null)
			{
				promote.Pressed += () => Promote(leader, false);
			}
			if (demote is not null)
			{
				demote.Pressed += () => Promote(leader, true);
			}
		}
		else
		{
			if (promote is not null)
			{
				promote.Disabled = true;
			}
			if (demote is not null)
			{
				demote.Disabled = true;
			}
		}

		// A replay takes no order: the window is there to be read (docs/replay.md, section 6).
		if (LooksOn)
		{
			foreach (string pressed in new[] { "noleader_button", "removeall_button", "auto_assign", "promote", "demote" })
			{
				if (window.FindButton(pressed) is { } button)
				{
					button.Disabled = true;
				}
			}
		}

		// An enhanced game's search, where the mod declares its two windows (leaders.md, section 12).
		if (simulation.State.Rules.Enhanced)
		{
			MakeSearch();
			MakeActive();
		}

		_list = window.FindListBox("leaderlist");
		Fill();

		_filterWindow = CGuiWindow.Create(context, CLeaderWindowText.FilterWindowName);
		if (_filterWindow is not null)
		{
			parent.AddChild(_filterWindow);
			_filterWindow.Visible = false;
		}
		Update();
	}

	/// <summary>Opens the window for a unit, or answers null where no file declares it.</summary>
	public static CLeaderSelectionPanel? Open(Control parent, CGuiContext context, CSimulation simulation, CCountry? player,
		CUnit unit, Dictionary<ELeaderType, List<CTrait?>> kept, Dictionary<ELeaderType, CLeaderSearch> keptSearches)
	{
		CGuiWindow? window = CGuiWindow.Create(context, CLeaderWindowText.WindowName);
		return window is null ? null : new CLeaderSelectionPanel(parent, window, context, simulation, player, unit, kept, keptSearches);
	}

	public bool IsShown => _window.Visible;

	/// <summary>Each frame: the head's rank, and every row's.</summary>
	public void Update()
	{
		CLeaderEntry.SetRankFrame(_rank, CLeaderWindowText.RankFrame(_leader));
		foreach (CLeaderEntry row in _rows)
		{
			row.Update();
		}
	}

	/// <summary>Keeps the filter for the next window and hides this one.</summary>
	public void Close()
	{
		Save();
		_window.Visible = false;
		if (_filterWindow is not null)
		{
			_filterWindow.Visible = false;
		}
	}

	/// <summary>Takes the window down for good.</summary>
	public void Destroy()
	{
		Save();
		_window.QueueFree();
		_filterWindow?.QueueFree();
	}

	private void Save()
	{
		_kept[_type] = _filter.Save();
	}

	private void Button(string name, Action pressed)
	{
		if (_window.FindButton(name) is { } button)
		{
			button.Pressed += pressed;
		}
	}

	/// <summary>A replay, or a game watched with nobody played: the window is only read (docs/replay.md, section 6).</summary>
	private bool LooksOn => _player is null || !_simulation.TakesCommands;

	private void Post(CCommand command)
	{
		if (!LooksOn && command.MayExecute(_simulation.State))
		{
			_simulation.Post(command);
		}
	}

	private void Promote(CLeader leader, bool down)
	{
		Post(new CPromoteLeaderCommand(leader.Id, down));
	}

	private void Resort(ELeaderSort pressed)
	{
		(s_sort, s_reversed) = CLeaderWindowText.Resort(s_sort, s_reversed, pressed);
		Fill();
	}

	/// <summary>
	/// The list made again from the leaders, or its rows kept where it holds the same ones in the same order. A row is
	/// made only as it comes into view: BlackICE's Germany lists hundreds, of which eight are seen.
	/// </summary>
	private void Fill()
	{
		if (_list is null)
		{
			return;
		}
		bool deployed = _search.ListsDeployed;
		List<CLeader> leaders = CLeaderWindowText.Leaders(_simulation.State, _unit, _filter, s_sort, s_reversed, deployed);
		int passed = leaders.Count;
		// After the sort, so that what the search keeps stands in the order the whole list has.
		_search.Narrow(leaders, _context.Localisation.Localise);
		ShowActive(passed, leaders.Count);
		bool same = leaders.Count == _listed.Count;
		for (int i = 0; same && i < leaders.Count; i++)
		{
			same = _listed[i] == leaders[i];
		}
		if (same)
		{
			// The rows stay, and follow the deployed tick: their buttons, and the lines under their names.
			foreach (CLeaderEntry kept in _rows)
			{
				kept.SetDeployed(_simulation.State, deployed);
			}
			return;
		}
		_list.Clear();
		_rows.Clear();
		_listed = leaders;
		var places = new List<Control>(leaders.Count);
		foreach (CLeader leader in leaders)
		{
			if (_context.Types.FindWindow(CLeaderWindowText.EntryName(leader)) is { } type)
			{
				places.Add(new CGuiLateRow(new Vector2(type.Size.X, type.Size.Y), () => MakeRow(leader)));
			}
			else
			{
				// No file declares the row's window: making one says so in the log, and there is no row.
				MakeRow(leader);
			}
		}
		_list.Arrange(places);
	}

	private Control? MakeRow(CLeader leader)
	{
		if (CLeaderEntry.Create(_context, leader, _unit, RowTooltip(leader),
			CLeaderWindowText.Skill(_simulation.State, leader, _context.Localisation.Localise)) is not { } row)
		{
			return null;
		}
		row.Chosen += chosen =>
		{
			if (LooksOn)
			{
				return;
			}
			// A deployed leader, where the search lists them, is taken off what he commands (the command's own way).
			Post(new CAssignLeaderCommand(_unit.Owner, _unit.Id, chosen.Id, onlyFree: !_search.ListsDeployed));
			Close();
		};
		row.Promoted += Promote;
		row.SetDeployed(_simulation.State, _search.ListsDeployed);
		_rows.Add(row);
		return row.Window;
	}

	/// <summary>A row's tooltips: its own, and where it says nothing the window's.</summary>
	private Func<string, CTooltip> RowTooltip(CLeader leader)
	{
		if (_owner is not { } owner)
		{
			return _ => CTooltip.Empty;
		}
		return name => CLeaderWindowTooltips.Row(_context.Localisation.Localise, _simulation.State, owner, _unit, _leader,
			leader, name);
	}

	/// <summary>The filter's rows, made as its window is first opened: most times the leader window is up it never is.</summary>
	private void MakeFilterRows()
	{
		if (_filterRows.Count > 0 || _filterWindow?.FindListBox("filterslist") is not { } list)
		{
			return;
		}
		foreach (CTrait? trait in CLeaderWindowText.FilterTraits(_simulation.State, _type))
		{
			if (CTraitFilterRow.Create(_context, trait, _filter.IsOn(trait)) is { } row)
			{
				row.Ticked += (ticked, on) =>
				{
					_filter.Set(ticked, on);
					Fill();
				};
				row.Soloed += soloed =>
				{
					_filter.Solo(soloed);
					ShowFilter();
					Fill();
				};
				_filterRows.Add(row);
				list.Add(row.Window);
			}
		}
		list.Relayout();
	}

	private void ShowFilter()
	{
		foreach (CTraitFilterRow row in _filterRows)
		{
			row.Show(_filter.IsOn(row.Trait));
		}
	}

	/// <summary>
	/// The search's two windows put into the leader window, each where its declaration places it: the button always, the
	/// search as it was left for this kind of leader, without the keyboard. Both or neither - a button with nothing to
	/// open, or a search with no way to open it, is not made.
	/// </summary>
	private void MakeSearch()
	{
		if (_context.Types.FindWindow(CLeaderSearch.ButtonWindowName) is null
			|| _context.Types.FindWindow(CLeaderSearch.WindowName) is null
			|| CGuiWindow.Create(_context, CLeaderSearch.ButtonWindowName) is not { } opener)
		{
			return;
		}
		if (CGuiWindow.Create(_context, CLeaderSearch.WindowName) is not { } search)
		{
			opener.QueueFree();
			return;
		}
		_window.AddChild(opener);
		_window.AddChild(search);
		search.Visible = _search.Open;
		_searchWindow = search;
		Func<string, string> localise = _context.Localisation.Localise;
		if (opener.TryFindButton(CLeaderSearch.ButtonName) is { } button)
		{
			button.Pressed += ToggleSearch;
			button.Tooltip = () => new CTooltip { Text = localise(CLeaderSearch.ButtonTipKey) };
		}
		if (search.TryFindButton(CLeaderSearch.NamesName) is { } names)
		{
			names.Checked = _search.Names;
			names.Pressed += () =>
			{
				_search.Names = s_searchNames = names.Checked;
				Fill();
			};
		}
		if (search.TryFindButton(CLeaderSearch.TraitsName) is { } traits)
		{
			traits.Checked = _search.Traits;
			traits.Pressed += () =>
			{
				_search.Traits = s_searchTraits = traits.Checked;
				Fill();
			};
		}
		if (search.TryFindButton(CLeaderSearch.DeployedName) is { } deployed)
		{
			deployed.Checked = _search.Deployed;
			deployed.Pressed += () =>
			{
				_search.Deployed = s_searchDeployed = deployed.Checked;
				Fill();
			};
		}
		_searchText = search.FindTextBox(CLeaderSearch.TextName);
		if (_searchText is { } box)
		{
			box.Text = _search.Text;
			box.Typed += () =>
			{
				_search.Text = box.Text;
				Fill();
			};
		}
	}

	/// <summary>
	/// The mod's window that says the list is narrowed, put into the leader window where it is declared
	/// (leaders.md, section 12). It needs no search: the trait filter narrows the list too.
	/// </summary>
	private void MakeActive()
	{
		if (_context.Types.FindWindow(CLeaderSearch.ActiveWindowName) is null
			|| CGuiWindow.Create(_context, CLeaderSearch.ActiveWindowName) is not { } active)
		{
			return;
		}
		_window.AddChild(active);
		active.Visible = false;
		_activeWindow = active;
		_activeText = active.FindTextBox(CLeaderSearch.ActiveTextName);
		if (active.TryFindButton(CLeaderSearch.ClearName) is { } clear)
		{
			clear.Pressed += ClearFilters;
			clear.Tooltip = () => new CTooltip { Text = _context.Localisation.Localise(CLeaderSearch.ClearTipKey) };
		}
	}

	/// <summary>Shows or hides that window for the list just made: how many the trait filter passed, and how many the search left.</summary>
	private void ShowActive(int passed, int shown)
	{
		if (_activeWindow is null)
		{
			return;
		}
		int all = CLeaderWindowText.Listable(_simulation.State, _unit, _search.ListsDeployed).Count;
		// A leader may hold a trait not meant for his kind, which has no row in the filter: what is hidden counts too.
		bool traits = passed < all || _filter.Narrows(CLeaderWindowText.FilterTraits(_simulation.State, _type));
		string? text = CLeaderSearch.ActiveText(_search.Narrows, traits, shown, all, _context.Localisation.Localise);
		_activeWindow.Visible = text is not null;
		if (_activeText is not null)
		{
			_activeText.Text = text ?? "";
		}
	}

	/// <summary>The list made whole: nothing searched for, and every trait on. The search stays open, its ticks as they are.</summary>
	private void ClearFilters()
	{
		_search.Text = "";
		if (_searchText is not null)
		{
			_searchText.Text = "";
		}
		_filter.AllOn(_simulation.State.Traits);
		ShowFilter();
		Fill();
	}

	/// <summary>Opens the search, its box given the keyboard, or shuts it, which leaves the list whole again.</summary>
	private void ToggleSearch()
	{
		if (_searchWindow is null)
		{
			return;
		}
		_search.Open = !_search.Open;
		_searchWindow.Visible = _search.Open;
		if (_search.Open)
		{
			_searchText?.TakeKeyboard();
		}
		Fill();
	}

	private void ToggleFilter()
	{
		if (_filterWindow is not null)
		{
			MakeFilterRows();
			_filterWindow.Visible = !_filterWindow.Visible;
		}
	}
}
