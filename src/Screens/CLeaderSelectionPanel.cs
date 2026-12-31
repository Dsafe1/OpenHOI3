using System;
using System.Collections.Generic;
using System.Linq;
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

	/// <summary>An enhanced game's search's two ticks, kept from one window to the next while the engine runs; its text is not.</summary>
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
	private readonly List<CLeaderEntry> _rows = new();

	/// <summary>
	/// The leaders the list shows, in its order; its rows are made for the first of them at once and for the rest a few a
	/// frame (<see cref="RowsAtOnce"/>, <see cref="RowsAFrame"/>), so that a long list - a hundred and fifty generals - does
	/// not hold the frame it opens in (leaders.md, section 12).
	/// </summary>
	private List<CLeader> _shown = new();

	/// <summary>The rows made at once: more than the list shows.</summary>
	private const int RowsAtOnce = 14;

	/// <summary>
	/// The rows made in the frame a mod's declared window opens in, which has the window itself to make: the list has the rest
	/// it shows a frame or two later, while the window is still coming in.
	/// </summary>
	private const int RowsAsItOpens = 5;
	private bool _opened;

	/// <summary>The rows made each frame after: a frame's few milliseconds.</summary>
	private const int RowsAFrame = 8;
	private readonly List<CTraitFilterRow> _filterRows = new();

	/// <summary>
	/// The traits the filter's rows are made for, a few a frame once the list's are made (<see cref="RowsAFrame"/>): a
	/// trait filter of a hundred rows made with the window held the frame it opens in. Opening the filter makes the rest.
	/// </summary>
	private List<CTrait?> _filterTraits = new();
	private readonly CLeaderSearch _search = new() { Names = s_searchNames, Traits = s_searchTraits, Deployed = s_searchDeployed };
	private CGuiWindow? _searchWindow;
	private CGuiButton? _searchKey;
	private CGuiTextBox? _searchText;

	/// <summary>Raised by "remove all": whoever owns the window asks first.</summary>
	public event Action? RemoveAllPressed;

	private CLeaderSelectionPanel(Control parent, CGuiWindow window, CGuiContext context, CSimulation simulation,
		CCountry? player, CUnit unit, Dictionary<ELeaderType, List<CTrait?>> kept)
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
		_owner = simulation.State.Country(unit.Owner);
		parent.AddChild(window);
		// Before the rows and the trait icons are put in, which answer for themselves.
		if (_owner is { } owner)
		{
			window.SetTooltips(name => CLeaderWindowTooltips.Panel(context.Localisation.Localise, simulation.State, owner,
				unit, _leader, name));
		}

		Button("back_button", Close);
		window.PutAwayBy(Close);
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
		}

		_list = window.FindListBox("leaderlist");
		ShowSort();
		Fill();

		_filterWindow = CGuiWindow.Create(context, CLeaderWindowText.FilterWindowName);
		if (_filterWindow is not null)
		{
			parent.AddChild(_filterWindow);
			_filterTraits = CLeaderWindowText.FilterTraits(_simulation.State, _type).ToList();
			_filterWindow.Visible = false;
			// A mod's X in the filter's corner shuts it as the key that opened it does.
			_filterWindow.CloseAsked += ToggleFilter;
			MakeFilterKeys(_filterWindow);
		}
		// What the head says besides, for a mod's declaration: whether there is a leader, his rank's name, and whether he is on
		// the way to a trait.
		window.Publish("leader", _leader is null ? "no" : "yes");
		window.Publish("rank_name", _leader is null ? "" : CLeaderTooltip.RankName(context.Localisation.Localise, _leader));
		window.Publish("gains", _leader is not null && CLeaderTooltip.IsGaining(_leader) ? "yes" : "no");
		TellFilter();
		Update();
	}

	/// <summary>Opens the window for a unit, or answers null where no file declares it.</summary>
	public static CLeaderSelectionPanel? Open(Control parent, CGuiContext context, CSimulation simulation, CCountry? player,
		CUnit unit, Dictionary<ELeaderType, List<CTrait?>> kept)
	{
		CGuiWindow? window = CGuiWindow.Create(context, CLeaderWindowText.WindowName);
		return window is null ? null : new CLeaderSelectionPanel(parent, window, context, simulation, player, unit, kept);
	}

	public bool IsShown => _window.Visible;

	/// <summary>Each frame: the head's rank, and every row's.</summary>
	public void Update()
	{
		if (_rows.Count < _shown.Count)
		{
			MakeRows(RowsAFrame);
			_list?.Relayout();
		}
		else if (_filterRows.Count < _filterTraits.Count)
		{
			MakeFilterRows(RowsAFrame);
		}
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
		Hide(_window);
		if (_filterWindow is not null)
		{
			Hide(_filterWindow);
		}
	}

	/// <summary>
	/// A window hidden: where a mod's declaration gives it a leave, after its going, shown still and the mouse let through it
	/// while it goes (uilanguage.md, section 14); else at once.
	/// </summary>
	private static void Hide(CGuiWindow window)
	{
		if (!window.Visible)
		{
			return;
		}
		float going = window.GoInPlace();
		if (going <= 0f || !window.IsInsideTree())
		{
			window.Visible = false;
			return;
		}
		window.GetTree().CreateTimer(going + 0.02f).Timeout += () =>
		{
			if (GodotObject.IsInstanceValid(window))
			{
				window.EndGoingInPlace();
			}
		};
	}

	/// <summary>Takes the window down for good.</summary>
	public void Destroy()
	{
		Save();
		// A window with a way out goes before it is freed (CGuiWindow.Leave); any other is freed at once.
		LetGo(_window, _list);
		if (_filterWindow is not null)
		{
			LetGo(_filterWindow, _filterWindow.TryFindListBox("filterslist"));
		}
	}

	/// <summary>A window still shown goes its way out and is freed after; one hidden, as each is once closed, a few rows a frame.</summary>
	private static void LetGo(CGuiWindow window, CGuiListBox? list)
	{
		if (window.Visible)
		{
			window.Leave();
			return;
		}
		CFreeBySteps.Take(window, list);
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
		ShowSort();
		Fill();
	}

	/// <summary>
	/// The key the list is sorted by marked chosen, and which way published as the fact <c>sort_reversed</c>, for a mod's
	/// declared window (uilanguage.md, section 13.4). The original's keys show neither.
	/// </summary>
	private void ShowSort()
	{
		foreach ((string name, ELeaderSort sort) in new[]
			{ ("sort_name", ELeaderSort.Name), ("sort_skill", ELeaderSort.Skill), ("sort_rank", ELeaderSort.Rank), ("sort_traits", ELeaderSort.Traits) })
		{
			if (_window.TryFindButton(name) is { } key && key.Chosen != (sort == s_sort))
			{
				key.Chosen = sort == s_sort;
			}
		}
		_window.Publish("sort_reversed", s_reversed ? "yes" : "no");
	}

	/// <summary>
	/// The list made again from the leaders, keeping the rows whose leaders stay in
	/// their places.
	/// </summary>
	private void Fill()
	{
		if (_list is null)
		{
			return;
		}
		bool deployed = _search.ListsDeployed;
		List<CLeader> leaders = CLeaderWindowText.Leaders(_simulation.State, _unit, _filter, s_sort, s_reversed, deployed);
		// After the sort, so that what the search keeps stands in the order the whole list has.
		_search.Narrow(leaders, _context.Localisation.Localise);
		bool same = leaders.Count == _shown.Count;
		for (int i = 0; same && i < leaders.Count; i++)
		{
			same = _shown[i] == leaders[i];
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
		_shown = leaders;
		MakeRows(_opened || !_window.IsDeclared ? RowsAtOnce : RowsAsItOpens);
		_opened = true;
		_list.Relayout();
	}

	/// <summary>The next rows of the list made, as many as given or as are left.</summary>
	private void MakeRows(int count)
	{
		if (_list is null)
		{
			return;
		}
		bool deployed = _search.ListsDeployed;
		int end = System.Math.Min(_shown.Count, _rows.Count + count);
		for (int i = _rows.Count; i < end; i++)
		{
			CLeader leader = _shown[i];
			if (CLeaderEntry.Create(_context, leader, _unit, RowTooltip(leader),
				CLeaderWindowText.Skill(_simulation.State, leader, _context.Localisation.Localise)) is not { } row)
			{
				// A row the files cannot make is left out of the count: the list goes on without it.
				_shown.RemoveAt(i);
				i--;
				end = System.Math.Min(_shown.Count, end);
				continue;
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
			row.SetDeployed(_simulation.State, deployed);
			_rows.Add(row);
			_list.Add(row.Window);
		}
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

	private void MakeFilterRows(int count)
	{
		if (_filterWindow?.FindListBox("filterslist") is not { } list)
		{
			return;
		}
		int end = System.Math.Min(_filterTraits.Count, _filterRows.Count + count);
		for (int i = _filterRows.Count; i < end; i++)
		{
			CTrait? trait = _filterTraits[i];
			if (CTraitFilterRow.Create(_context, trait, _filter.IsOn(trait)) is not { } row)
			{
				_filterTraits.RemoveAt(i);
				i--;
				end = System.Math.Min(_filterTraits.Count, end);
				continue;
			}
			row.Ticked += (ticked, on) =>
			{
				_filter.Set(ticked, on);
				TellFilter();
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
		list.Relayout();
	}

	private void ShowFilter()
	{
		foreach (CTraitFilterRow row in _filterRows)
		{
			row.Show(_filter.IsOn(row.Trait));
		}
		TellFilter();
	}

	/// <summary>Whether any trait of this kind's is let out, the fact <c>filtering</c>: a mod's key for the filter shows it.</summary>
	private void TellFilter()
	{
		_window.Publish("filtering", _filterTraits.TrueForAll(_filter.IsOn) ? "no" : "yes");
	}

	/// <summary>The mod's window put into the filter, where it places it: a key that ticks every trait, one that unticks them, and a box to find one in.</summary>
	private const string FilterKeysName = "openhoi_trait_filter_keys";

	private void MakeFilterKeys(CGuiWindow filter)
	{
		if (!filter.PutsIn(FilterKeysName) || _context.Types.FindWindow(FilterKeysName) is null
			|| CGuiWindow.Create(_context, FilterKeysName) is not { } keys)
		{
			return;
		}
		filter.AddChild(keys);
		void SetAll(bool on)
		{
			foreach (CTrait? trait in _filterTraits)
			{
				_filter.Set(trait, on);
			}
			ShowFilter();
			Fill();
		}
		if (keys.TryFindButton("all_on") is { } all)
		{
			all.Pressed += () => SetAll(true);
		}
		if (keys.TryFindButton("all_off") is { } none)
		{
			none.Pressed += () => SetAll(false);
		}
		if (keys.FindTextBox(CLeaderSearch.TextName) is { } box && filter.FindListBox("filterslist") is { } list)
		{
			box.Searches = true;
			box.Typed += () =>
			{
				string sought = box.Text.Trim();
				if (sought.Length == 0)
				{
					list.ClearFilter();
					return;
				}
				var kept = new HashSet<Control>();
				foreach (CTraitFilterRow row in _filterRows)
				{
					if (Interface.Text.CSearchMatch.Holds(CLeaderWindowText.FilterName(row.Trait, _context.Localisation.Localise), sought))
					{
						kept.Add(row.Window);
					}
				}
				list.Filter(Callable.From((Control entry) => kept.Contains(entry)));
			};
		}
	}

	/// <summary>
	/// The search's two windows put into the leader window, each where its declaration places it: the button always, the
	/// search shut. Both or neither - a button with nothing to open, or a search with no way to open it, is not made.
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
		search.Visible = false;
		_searchWindow = search;
		search.PutAwayBy(ToggleSearch);
		Func<string, string> localise = _context.Localisation.Localise;
		if (opener.TryFindButton(CLeaderSearch.ButtonName) is { } button)
		{
			_searchKey = button;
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
			box.Searches = true;
			box.Typed += () =>
			{
				_search.Text = box.Text;
				Fill();
			};
		}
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
		if (_searchKey is not null)
		{
			_searchKey.Chosen = _search.Open;
		}
		if (_search.Open)
		{
			_searchText?.TakeKeyboard();
		}
		Fill();
	}

	private void ShowFilterOpen(bool open)
	{
		if (_window.TryFindButton("filter_traits") is { } key)
		{
			key.Chosen = open;
		}
	}

	private void ToggleFilter()
	{
		if (_filterWindow is null)
		{
			return;
		}
		if (_filterWindow.Visible && !_filterWindow.GoingInPlace)
		{
			Hide(_filterWindow);
			ShowFilterOpen(false);
		}
		else
		{
			ShowFilterOpen(true);
			// Every row of it made before it shows.
			MakeFilterRows(_filterTraits.Count);
			_filterWindow.EndGoingInPlace();
			_filterWindow.Visible = true;
		}
	}
}
