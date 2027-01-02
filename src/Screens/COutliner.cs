using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Screens;

/// <summary>
/// The outliner: the window <c>outliner</c> down the right of the in-game screen, a section each for the player's
/// battles, units, allied objectives and bombings under the nine switches at its top. Each frame it gathers what the
/// sections hold and makes its rows again only where that has changed; otherwise each row brings itself up to date. See
/// <c>docs/mechanics/outliner.md</c>.
/// </summary>
public partial class COutliner : Control
{
	private const string WindowName = "outliner";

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
	private bool _covered;
	private bool _openWhenUncovered;

	/// <summary>A unit's row was pressed.</summary>
	public event Action<CUnit>? UnitChosen;

	/// <summary>A unit's row went down: its unit may be dragged into the order of battle browser.</summary>
	public event Action<CUnit>? UnitDragStarted;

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

	public bool IsOpen => Open;

	/// <summary>
	/// Open or shut: its window shown or hidden - so that a mod's motion for the window plays as the button opens and shuts
	/// it (frontendlook.md, section 8) - where a screen covering it hides the whole of it at once (<see cref="SetCovered"/>).
	/// </summary>
	private bool Open
	{
		get => _window?.IsUp == true;
		set
		{
			if (_window is null || value == _window.IsUp)
			{
				return;
			}
			if (!IsVisibleInTree())
			{
				_window.EndGoingInPlace();                  // unseen: at once
				_window.ShowQuietly(value);
			}
			else if (value)
			{
				_window.ShowAgain();                        // called back while it went, from where it had got to
			}
			else
			{
				_window.HideGoing();
			}
		}
	}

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
		// A window a mod declares draws its own foot under the list.
		if (!_window.IsDeclared && _context.Types.Find("outliner_bottom") is CGuiIconType bottom)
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
		// Ten in the settings is the outliner open (outliner.md, section 3).
		Open = _settings.Contains(10);
	}

	/// <summary>The top bar's button: open it where it is shut, shut it where it is open.</summary>
	public void Toggle()
	{
		if (_covered)
		{
			return;
		}
		Open = !Open;
		if (Open)
		{
			_shown = null;
		}
		Remember(COutlinerSettings.Open, Open);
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
		// The whole of it hidden first and shown last, so that its window is shut and opened unseen, with no motion.
		if (covered)
		{
			Visible = false;
			_openWhenUncovered = Open;
			if (Open)
			{
				Open = false;
				Remember(COutlinerSettings.Open, false);
			}
		}
		else
		{
			if (_openWhenUncovered)
			{
				Open = true;
				_shown = null;
				Remember(COutlinerSettings.Open, true);
			}
			Visible = true;
		}
		Toggled?.Invoke();
	}

	/// <summary>Whether its button is to be shown: not while a screen covers it.</summary>
	public bool IsCovered => _covered;

	private static readonly int FrameSection = Debug.CFrameSections.Register("outliner");

	public override void _Process(double delta)
	{
		var started = Debug.CFrameSections.Start();
		ProcessFrame();
		Debug.CFrameSections.Stop(FrameSection, started);
	}

	private void ProcessFrame()
	{
		if (!Visible || !Open || _list is null)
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
		List<COutlinerRow> rows = COutlinerContents.Gather(_simulation.State, _player.Tag, wanted, IsExpanded);
		if (_shown is null || !SameRows(rows, _shown))
		{
			Rebuild(rows);
		}
		else
		{
			foreach (Action update in _updates)
			{
				update();
			}
		}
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
		CGameState state = _simulation.State;
		float height = 0f;
		foreach (COutlinerRow row in rows)
		{
			(COutlinerRow, bool) key = (row, row.Unit is not null && IsExpanded(row));
			// An objective's row says nothing of what is behind it once made, and is made each time.
			if (row.Section != EOutlinerSection.AlliedObjectives && before.Remove(key, out Made? kept))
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
				window = COutlinerTitleEntry.Create(_context, row.Section)?.Window;
			}
			else if (row.Unit is { } unit)
			{
				if (COutlinerUnitEntry.Create(_context, state, _player, row, IsExpanded(row)) is { } entry)
				{
					entry.Chosen += () => UnitChosen?.Invoke(unit);
					entry.DragStarted += () => UnitDragStarted?.Invoke(unit);
					entry.ExpandPressed += () => Expand(row);
					update = entry.Update;
					madeAgain = entry.MadeAgain;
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
		if (!_list.HasOwnHeight)
		{
			_list.SetHeight(shown);
		}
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
