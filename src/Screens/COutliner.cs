using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Screens;

/// <summary>
/// The outliner: the window <c>outliner</c> down the right of the in-game screen, a section each for the player's
/// battles, units, allied objectives and bombings under the nine switches at its top. Each frame it gathers what the
/// sections hold and makes its rows again only where that has changed; otherwise each row brings itself up to date. See
/// <c>docs/mechanics/outliner.md</c>.
///
/// In an enhanced game whose mod declares the windows for it, the fleets and the air units stand in the player's own
/// order and groups, which he makes, names and drags here, or where he chooses that under their headquarters (section 10).
/// </summary>
public partial class COutliner : Control, ITooltipOwner
{
	private const string WindowName = "outliner";

	/// <summary>How far right of the others a unit in a group stands.</summary>
	public const float Indent = 10f;

	private CGuiContext _context = null!;
	private CSimulation _simulation = null!;
	private CCountry _player = null!;
	private IReadOnlyList<int> _settings = Array.Empty<int>();

	private CGuiWindow? _window;
	private CGuiListBox? _list;
	private CGuiIcon? _bottom;
	private readonly Dictionary<EOutlinerSection, CGuiButton> _switches = new();
	/// <summary>The units expanded, all under the land section but in a hierarchy, where each section has its own.</summary>
	private readonly HashSet<(EOutlinerSection Section, CUnit Unit)> _expanded = new();
	/// <summary>The rows shown; none until the first frame after it opens, which always lays the list out - an empty one too.</summary>
	private List<COutlinerRow>? _shown;
	private readonly List<Action> _updates = new();
	private readonly HashSet<CUnit> _selected = new();

	/// <summary>The player's groups: none of the four where the game or the mod has none.</summary>
	private COutlinerDragging? _dragging;
	private COutlinerNaming? _naming;
	private COutlinerMenu? _menu;
	private COutlinerMenu? _headquartersMenu;
	private bool _covered;
	private bool _openWhenUncovered;

	/// <summary>A unit's row was pressed.</summary>
	public event Action<CUnit>? UnitChosen;

	/// <summary>A unit's row went down: its unit may be dragged into the order of battle browser.</summary>
	public event Action<CUnit>? UnitDragStarted;

	/// <summary>Whether the order of battle browser is up, and whether a point is over it: a unit dragged there is its own.</summary>
	public Func<bool>? BrowserOpen { get; set; }
	public Func<Vector2, bool>? OverBrowser { get; set; }

	/// <summary>The units selected on the map, whose rows are marked and which are dragged together (section 10).</summary>
	public Func<IReadOnlyList<CUnit>>? Selection { get; set; }

	/// <summary>Ctrl and a click on a fleet's, an air unit's or a group's row: units join or leave the selection.</summary>
	public event Action<Action<CSelection>>? SelectionChanging;

	/// <summary>A battle's or a bombing's row was pressed.</summary>
	public event Action<CCombat>? CombatChosen;

	/// <summary>An allied objective's row was pressed: the map is to centre on the province.</summary>
	public event Action<int>? ProvinceChosen;

	/// <summary>Raised when it opens or shuts, for the top bar's button.</summary>
	public event Action? Toggled;

	/// <summary>
	/// The settings' <c>outliner</c> list as it now stands, raised whenever a switch or opening and shutting changes it,
	/// as the original changes its settings' at once; the file is written with it as the game is left
	/// (outliner.md, section 3).
	/// </summary>
	public event Action<IReadOnlyList<int>>? SettingsChanged;

	/// <summary>Has to be called before the node enters the tree: the player's settings say what is switched on, and whether it is open.</summary>
	public void Setup(CGuiContext context, CSimulation simulation, CCountry player, IReadOnlyList<int> settings)
	{
		_context = context;
		_simulation = simulation;
		_player = player;
		_settings = settings;
	}

	public bool IsOpen => Visible;

	public override void _Ready()
	{
		Name = WindowName;
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_window = CGuiWindow.Create(_context, WindowName);
		if (_window is null)
		{
			Visible = false;
			return;
		}
		AddChild(_window);
		_window.MouseFilter = MouseFilterEnum.Ignore;
		_list = _window.FindListBox("outliner_list");
		if (_context.Types.Find("outliner_bottom") is CGuiIconType bottom)
		{
			_bottom = new CGuiIcon();
			_bottom.Initialise(bottom, _context);
			_window.AddChild(_bottom);
		}
		foreach (EOutlinerSection section in Enum.GetValues<EOutlinerSection>())
		{
			if (_window.FindButton(COutlinerText.SwitchName(section)) is not { } checkbox)
			{
				continue;
			}
			checkbox.Checked = _settings.Contains((int)section);
			EOutlinerSection named = section;
			checkbox.Tooltip = () => new CTooltip { Text = COutlinerText.Title(_context.Localisation.Localise, named) };
			_switches[section] = checkbox;
		}
		SetUpGroups();
		// Ten in the settings is the outliner open (outliner.md, section 3).
		Visible = _settings.Contains(10);
	}

	/// <summary>
	/// While a row is dragged or a group's menu is open no row says what it is: the box would lie over where the row may
	/// land, or over the menu.
	/// </summary>
	public CTooltip? Answer(CGuiObject element)
	{
		return _dragging?.IsDragging == true || _menu?.IsOpen == true || _headquartersMenu?.IsOpen == true ? CTooltip.Empty : null;
	}

	private void SetUpGroups()
	{
		if (_list is null || !_simulation.State.Rules.Enhanced || _context.Types.FindWindow(COutlinerGroupText.GroupWindow) is null)
		{
			return;
		}
		_dragging = new COutlinerDragging { BrowserOpen = () => BrowserOpen?.Invoke() == true, OverBrowser = at => OverBrowser?.Invoke(at) == true };
		_dragging.Setup(_context, _simulation, _player, _list);
		_naming = new COutlinerNaming();
		_naming.Setup(_context);
		_menu = new COutlinerMenu();
		_menu.Setup(_context, COutlinerGroupText.MenuWindow);
		_headquartersMenu = new COutlinerMenu();
		_headquartersMenu.Setup(_context, COutlinerGroupText.HeadquartersMenuWindow);
		AddChild(_dragging);
		AddChild(_naming);
		AddChild(_menu);
		AddChild(_headquartersMenu);
		VisibilityChanged += () =>
		{
			if (!Visible)
			{
				_dragging.Cancel();
				_naming.Done();
				_menu.Shut();
				_headquartersMenu.Shut();
			}
		};
	}

	/// <summary>The top bar's button: open it where it is shut, shut it where it is open.</summary>
	public void Toggle()
	{
		if (_covered)
		{
			return;
		}
		Visible = !Visible;
		if (Visible)
		{
			_shown = null;
		}
		Remember(COutlinerSettings.Open, Visible);
		Toggled?.Invoke();
	}

	/// <summary>A number of the settings' list on or off, and the list told where that changes it.</summary>
	private void Remember(int number, bool on)
	{
		IReadOnlyList<int> changed = COutlinerSettings.With(_settings, number, on);
		if (!ReferenceEquals(changed, _settings))
		{
			_settings = changed;
			SettingsChanged?.Invoke(changed);
		}
	}

	/// <summary>
	/// Whether a country screen or the ledger is up: the outliner is shut while one is, and opens again after where it
	/// was shut so (outliner.md, section 1).
	/// </summary>
	public void SetCovered(bool covered)
	{
		if (covered == _covered)
		{
			return;
		}
		_covered = covered;
		// Shut and opened as the button shuts and opens it, the settings' list with it: a game left while a screen covers
		// the outliner is written with it shut, as the original's is (outliner.md, section 1).
		if (covered)
		{
			_openWhenUncovered = Visible;
			if (Visible)
			{
				Visible = false;
				Remember(COutlinerSettings.Open, false);
			}
		}
		else if (_openWhenUncovered)
		{
			Visible = true;
			_shown = null;
			Remember(COutlinerSettings.Open, true);
		}
		Toggled?.Invoke();
	}

	/// <summary>Whether its button is to be shown: not while a screen covers it.</summary>
	public bool IsCovered => _covered;

	private static readonly int FrameSection = Debug.CFrameSections.Register("outliner");

	public override void _Process(double delta)
	{
		var started = Debug.CFrameSections.Start();
		ProcessFrame(delta);
		Debug.CFrameSections.Stop(FrameSection, started);
	}

	private void ProcessFrame(double delta)
	{
		if (!Visible || _list is null)
		{
			return;
		}
		var wanted = new HashSet<EOutlinerSection>();
		foreach ((EOutlinerSection section, CGuiButton checkbox) in _switches)
		{
			if (checkbox.Checked)
			{
				wanted.Add(section);
			}
			// The settings' list follows the switch the frame it changes (outliner.md, section 3).
			Remember((int)section, checkbox.Checked);
		}
		List<COutlinerRow> rows = COutlinerContents.Gather(_simulation.State, _player.Tag, wanted, IsExpanded,
			arranged: _dragging is not null);
		if (_shown is null || !SameRows(rows, _shown))
		{
			Rebuild(rows);
		}
		else
		{
			ReadSelection();
			foreach (Action update in _updates)
			{
				update();
			}
		}
		_dragging?.Update(delta, _shown!);
		_naming?.Update();
	}

	private void ReadSelection()
	{
		_selected.Clear();
		if (_dragging is not null && Selection?.Invoke() is { } units)
		{
			_selected.UnionWith(units);
		}
	}

	/// <summary>
	/// What a drag of a unit takes along: with a selected one all the selected, which are of one kind, else itself. By
	/// headquarters it is only those under the same one, as nothing here moves a unit to another.
	/// </summary>
	private IReadOnlyList<CUnit> Together(CUnit unit)
	{
		if (!_selected.Contains(unit))
		{
			return new[] { unit };
		}
		bool byHeadquarters = _player.OutlinerLayout(unit.Kind)?.ByHeadquarters == true;
		return _selected.Where(other => !byHeadquarters
			|| ReferenceEquals(COutlinerLayout.HeadquartersOf(other), COutlinerLayout.HeadquartersOf(unit))).ToList();
	}

	/// <summary>Units added to the selection, or taken out where every one is in it (<see cref="COutlinerSelection"/>).</summary>
	private void ToggleSelected(IReadOnlyList<CUnit> units)
	{
		SelectionChanging?.Invoke(selection => COutlinerSelection.Toggle(selection, units, _player.Tag));
	}

	private void Arrange(EOutlinerSection section, EOutlinerChange change, int group = 0, string name = "")
	{
		if (COutlinerGroupText.KindOf(section) is { } kind)
		{
			_simulation.Post(new CArrangeOutlinerCommand(_player.Tag, kind, change, group, name));
		}
	}

	/// <summary>The row in the list that stands for a section's title, or for a group; none where it is no longer there.</summary>
	private Control? RowOf(EOutlinerSection section, COutlinerGroup? group)
	{
		int at = _shown?.FindIndex(row => row.Section == section
			&& (group is null ? row.IsTitle : row.IsGroup && ReferenceEquals(row.Group, group))) ?? -1;
		return at >= 0 && at < _list!.Entries.Count ? _list.Entries[at] : null;
	}

	/// <summary>
	/// A section's title; those of the fleets and the air units close it, and have the button that changes between groups
	/// and headquarters and, in groups, the one for a new group.
	/// </summary>
	private CGuiWindow? MakeTitle(COutlinerRow row)
	{
		EOutlinerSection section = row.Section;
		COutlinerTitleEntry? entry = COutlinerTitleEntry.Create(_context, section);
		if (_naming is { } naming && COutlinerGroupText.KindOf(section) is not null)
		{
			if (row.Held is not null && entry?.AddSection(_context, row,
				() => Arrange(section, row.IsClosed ? EOutlinerChange.OpenSection : EOutlinerChange.CloseSection)) is { } update)
			{
				_updates.Add(update);
			}
			entry?.AddSwitch(_context, row.ByHeadquarters,
				() => Arrange(section, row.ByHeadquarters ? EOutlinerChange.ShowGroups : EOutlinerChange.ShowHeadquarters));
			if (!row.ByHeadquarters)
			{
				entry?.AddNewGroup(_context, () => naming.Ask("", () => RowOf(section, null),
					name => Arrange(section, EOutlinerChange.AddGroup, name: name)));
			}
		}
		return entry?.Window;
	}

	/// <summary>
	/// A group's row or a headquarters': pressed it opens or closes, the right button asks what to do with it, and it may
	/// be dragged.
	/// </summary>
	private CGuiWindow? MakeGroup(COutlinerRow row)
	{
		if (COutlinerGroupEntry.Create(_context, row) is not { } entry)
		{
			return null;
		}
		entry.Chosen += ctrl =>
		{
			if (_dragging!.JustEnded)
			{
				return;
			}
			if (ctrl)
			{
				ToggleSelected(row.Held!.Units);
			}
			else
			{
				Arrange(row.Section, row.IsGroupOpen ? EOutlinerChange.CloseGroup : EOutlinerChange.OpenGroup, row.GroupId);
			}
		};
		entry.DragStarted += () => _dragging!.Begin(row, Array.Empty<CUnit>());
		entry.MenuAsked += () => (row.Headquarters is null ? _menu : _headquartersMenu)!.Open(
			(COutlinerGroupText.RenameButton, () => _naming!.Ask(row.GroupName, () => RowOf(row.Section, row.Group),
				name => Arrange(row.Section, EOutlinerChange.RenameGroup, row.GroupId, name))),
			(COutlinerGroupText.SortNameButton, () => Arrange(row.Section, EOutlinerChange.SortGroupByName, row.GroupId)),
			(COutlinerGroupText.SortSizeButton, () => Arrange(row.Section, EOutlinerChange.SortGroupBySize, row.GroupId)),
			(COutlinerGroupText.DeleteButton, () => Arrange(row.Section, EOutlinerChange.DeleteGroup, row.GroupId)));
		_updates.Add(entry.Update);
		return entry.Window;
	}

	/// <summary>The same rows, allied objectives counted and not compared, as the original compares them.</summary>
	private static bool SameRows(List<COutlinerRow> rows, List<COutlinerRow> shown)
	{
		if (rows.Count != shown.Count)
		{
			return false;
		}
		for (int i = 0; i < rows.Count; i++)
		{
			if (rows[i].Section == EOutlinerSection.AlliedObjectives && shown[i].Section == EOutlinerSection.AlliedObjectives
				&& rows[i].IsTitle == shown[i].IsTitle)
			{
				continue;
			}
			if (rows[i] != shown[i])
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>A row as it was made: its window, what each frame does to it, and what a remaking of the list does to it.</summary>
	private sealed record Made(CGuiWindow Window, Action? Update = null, Action? MadeAgain = null);

	/// <summary>The rows in the list, by what each stands for and whether it was made expanded.</summary>
	private Dictionary<(COutlinerRow Row, bool Expanded), Made> _made = new();

	/// <summary>
	/// The list made as these rows. Ours: a row that is still there is kept, where the original makes every one again - a
	/// row costs far more to make here, and in a war one bombing or another starts or ends nearly every hour
	/// (<c>docs/performance.md</c>, section 41).
	/// </summary>
	private void Rebuild(List<COutlinerRow> rows)
	{
		// Opened again, every row is made anew.
		Dictionary<(COutlinerRow Row, bool Expanded), Made> before = _shown is null ? new() : _made;
		_made = new();
		_shown = rows;
		_updates.Clear();
		var windows = new List<Control>(rows.Count);
		ReadSelection();
		CGameState state = _simulation.State;
		float height = 0f;
		foreach (COutlinerRow row in rows)
		{
			(COutlinerRow, bool) key = (row, row.Unit is not null && IsExpanded(row));
			// An objective's row says nothing of what is behind it once made, and is made each time; so are a group's and,
			// where there are groups, a title's, whose name, arrow and buttons are as the group is when they are made.
			bool keeps = row.Section != EOutlinerSection.AlliedObjectives && !row.IsGroup && !(row.IsTitle && _dragging is not null);
			if (keeps && before.Remove(key, out Made? kept))
			{
				kept.MadeAgain?.Invoke();
				if (kept.Update is not null)
				{
					_updates.Add(kept.Update);
				}
				_made[key] = kept;
				windows.Add(kept.Window);
				height += kept.Window.Size.Y;
				continue;
			}
			CGuiWindow? window = null;
			Action? update = null;
			Action? madeAgain = null;
			if (row.IsTitle)
			{
				window = MakeTitle(row);
			}
			else if (row.IsGroup)
			{
				window = MakeGroup(row);
			}
			else if (row.Unit is { } unit)
			{
				if (COutlinerUnitEntry.Create(_context, state, _player, row, IsExpanded(row)) is { } entry)
				{
					update = entry.Update;
					madeAgain = entry.MadeAgain;
					// The rows the player arranges: not land units, nor one listed under its commander.
					bool arranged = _dragging is not null && row.Depth == 0 && COutlinerGroupText.KindOf(row.Section) is not null;
					entry.Chosen += ctrl =>
					{
						if (_dragging?.JustEnded == true)
						{
							return;
						}
						if (ctrl && arranged)
						{
							ToggleSelected(new[] { unit });
						}
						else
						{
							UnitChosen?.Invoke(unit);
						}
					};
					entry.DragStarted += () =>
					{
						UnitDragStarted?.Invoke(unit);
						if (arranged)
						{
							_dragging!.Begin(row, Together(unit));
						}
					};
					if (arranged)
					{
						void Mark() => entry.ShowSelected(_context, _selected.Contains(unit));
						Mark();
						update += Mark;
					}
					entry.ExpandPressed += () => Expand(row);
					window = entry.Window;
				}
			}
			else if (row.Combat is { } combat)
			{
				if (COutlinerCombatEntry.Create(_context, state, combat, _player.Tag) is { } entry)
				{
					entry.Chosen += () => CombatChosen?.Invoke(combat);
					update = entry.Update;
					window = entry.Window;
				}
			}
			else if (COutlinerObjectiveEntry.Create(_context, state, _player.Tag, row.Province, row.AskedOfPlayer) is { } entry)
			{
				int province = row.Province;
				entry.Chosen += () => ProvinceChosen?.Invoke(province);
				window = entry.Window;
			}
			if (window is not null)
			{
				if (update is not null)
				{
					_updates.Add(update);
				}
				_made[key] = new Made(window, update, madeAgain);
				windows.Add(window);
				height += window.Size.Y;
			}
		}
		// It stays scrolled where it was, as the original puts its scrollbar back (docs/mechanics/interface.md, section 2).
		_list!.Arrange(windows);
		// As high as its rows, up to a part of the screen; and its foot under it (outliner.md, section 1).
		float most = Mathf.Max(0f, Mathf.Floor((GetViewportRect().Size.Y - 358f) / 16f) * 16f - 48f);
		float shown = Mathf.Min(height, most);
		_list.SetHeight(shown);
		if (_bottom is not null)
		{
			_bottom.Position = new Vector2(0f, _list.Position.Y + shown);
		}
	}

	/// <summary>A unit's expand button: its subordinates shown or hidden, which the next frame's gathering sees.</summary>
	private void Expand(COutlinerRow row)
	{
		if (!_expanded.Remove(ExpandedKey(row)))
		{
			_expanded.Add(ExpandedKey(row));
		}
	}

	private bool IsExpanded(COutlinerRow row) => _expanded.Contains(ExpandedKey(row));

	/// <summary>
	/// The original's state is the unit's, whichever section shows it; in a hierarchy a theatre stands in up to three, and
	/// opening it in one leaves it shut in the others.
	/// </summary>
	private (EOutlinerSection, CUnit) ExpandedKey(COutlinerRow row)
	{
		return (COutlinerContents.InHierarchy(_simulation.State) ? row.Section : EOutlinerSection.LandUnits, row.Unit!);
	}
}
