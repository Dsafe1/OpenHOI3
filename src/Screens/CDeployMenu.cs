using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Screens;

/// <summary>
/// The menu a finished unit is put on the map from: the original's
/// <c>sidebar_deploy</c>. Its list is the units waiting, until one is chosen; then it is
/// the units in the field that one may join, and the map takes a click on a province
/// it may be placed in. See <c>docs/mechanics/mapunits.md</c>, section 6. The buildings waiting are listed after the
/// units; one chosen colours the map, and a click where it may go places it (<c>buildinglines.md</c>, section 6).
/// </summary>
public partial class CDeployMenu : Control
{
	private const string WindowName = "sidebar_deploy";

	private CGuiContext _context = null!;
	private CSimulation _simulation = null!;
	private CCountry _player = null!;

	private CGuiWindow? _window;
	private CGuiListBox? _list;
	private CGuiTextBox? _title;
	private readonly List<CUnit> _listed = new();
	private readonly List<CBuildingDeployment> _listedBuildings = new();
	private readonly List<CDeploymentEntry> _lines = new();
	private bool _open;

	/// <summary>A mod's part of the menu, <c>interface/openhoi/deployment.gui</c> (<c>docs/mechanics/mapunits.md</c>, section 6).</summary>
	private const string PlacingWindowName = "openhoi_deploy_placing";
	private CGuiTextBox? _placingName;

	/// <summary>What has been ordered placed and still waits, which the list leaves out.</summary>
	private CSentDeployments _sent = null!;

	private CUnit? _placing;
	private CBuildingDeployment? _placingBuilding;

	/// <summary>A mod's three keys that place all the land, air or sea units waiting in one province, with a line for those that stayed.</summary>
	private const string AllWindowName = "openhoi_deploy_all";
	private static readonly (string Name, EUnitBranch Kind)[] AllKeys =
	{
		("land", EUnitBranch.Land), ("air", EUnitBranch.Air), ("sea", EUnitBranch.Naval),
	};
	private readonly List<(CGuiButton Key, EUnitBranch Kind)> _allKeys = new();
	private readonly Dictionary<EUnitBranch, (int Count, bool Anywhere)> _waiting = new();
	private long _waitingHour = long.MinValue;
	private CGuiWindow? _all;
	private CGuiTextBox? _stayedText;

	/// <summary>The kind all of which the map waits to be shown a place for, or null.</summary>
	private EUnitBranch? _placingAll;

	/// <summary>The units ordered placed all at once and not yet asked, by the province; and why those that stayed did.</summary>
	private readonly Dictionary<int, int> _sentTogether = new();
	private readonly List<EDeployRefusal> _stayed = new();

	/// <summary>A unit's line pressed and not yet handed to the order of battle browser.</summary>
	private CUnit? _pressed;
	private Vector2 _mouse;

	/// <summary>Whether the order of battle browser is open, asked each frame the menu is up.</summary>
	public Func<bool>? BrowserOpen { get; set; }

	/// <summary>Whether a point is inside the order of battle browser's window.</summary>
	public Func<Vector2, bool>? OverBrowser { get; set; }

	/// <summary>Raised when a pressed line's unit is handed to the order of battle browser as a drag.</summary>
	public event Action<CUnit>? DraggedIntoBrowser;
	private bool _choosingTarget;
	private bool _targetsStale;
	private bool _listStale;

	/// <summary>
	/// How many seconds until the first of the units meant by a key for all of a kind is brought into view, nought for none: by
	/// then the list stands in the room the press left it, and the map's last frame, the menu in it, has faded behind it.
	/// </summary>
	private double _reveal;
	private const double RevealAfter = 0.3;

	/// <summary>
	/// Raised when what is being placed changes: with the unit when a line is chosen, with all
	/// the units of a kind when their key is, and with null when it has been placed or the menu closes.
	/// </summary>
	public event Action<IReadOnlyList<CUnit>?>? PlacingChanged;

	/// <summary>Raised when the menu goes up or comes down.</summary>
	public event Action? Toggled;

	/// <summary>
	/// Raised when the building being placed changes: with it when its line is chosen, with null when it has been placed
	/// or the menu closes (<c>docs/mechanics/buildinglines.md</c>, section 6).
	/// </summary>
	public event Action<CBuildingDeployment?>? BuildingPlacingChanged;

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CGuiContext context, CSimulation simulation, CCountry player)
	{
		_context = context;
		_simulation = simulation;
		_player = player;
		_sent = new CSentDeployments(player);
		// Told as the orders run, beside the frame it may be; the list is looked at again in the next frame.
		simulation.CommandRan += OrderAsked;
	}

	public override void _ExitTree()
	{
		_simulation.CommandRan -= OrderAsked;
	}

	private void OrderAsked(CCommand command, bool ran)
	{
		if (_sent.Concerns(command))
		{
			_simulation.OnMain(() =>
			{
				_sent.Asked(command);
				if (command is CDeployUnitCommand order && _sentTogether.Remove(order.Unit, out int province) && !ran)
				{
					Refused(order.Unit, province);
				}
			});
		}
	}

	/// <summary>One of the units placed together was refused, the game having changed since the click: it is said with those that stayed.</summary>
	private void Refused(int id, int province)
	{
		if (_open && _player.Deployments.Find(unit => unit.Id == id) is { } unit)
		{
			_stayed.Add(CDeployment.Refusal(_simulation.State, _player, unit, province));
			TellStayed();
		}
	}

	/// <summary>An order to place this unit has been posted: its line goes now, and comes back if the order is refused.</summary>
	public void Sent(CUnit unit) => _sent.Send(unit);

	/// <summary>The unit the map is waiting for a place for, or null.</summary>
	public CUnit? Placing => _placing;

	public bool IsOpen => _open;

	/// <summary>How wide the menu's window is - 256 by its file - which the browser and the unit panel stand beside.</summary>
	public float Width => _window?.Size.X ?? 0f;

	public override void _Ready()
	{
		Name = WindowName;
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

		_window = CGuiWindow.Create(_context, WindowName);
		if (_window is null)
		{
			return;
		}
		_window.ShowQuietly(false);
		AddChild(_window);
		_window.MouseFilter = MouseFilterEnum.Ignore;
		_list = _window.FindListBox("deployment_queue");
		_title = _window.FindTextBox("title_view_deploy");
		if (_window.FindButton("close") is { } close)
		{
			close.Pressed += Close;
		}
		// What is being placed goes back first, as by the key beside its name.
		_window.PutAwayBy(() => (_placing is null && _placingAll is null && _placingBuilding is null ? (Action)Close : Back)());
		// Ours, where a mod's files have the window: what is being placed by its name, and the way back to the list.
		if (_context.Types.FindWindow(PlacingWindowName) is not null && CGuiWindow.Create(_context, PlacingWindowName) is { } placing)
		{
			_window.AddChild(placing);
			_placingName = placing.FindTextBox("placing_name");
			if (placing.TryFindButton("back") is { } back)
			{
				back.Pressed += Back;
			}
		}
		if (_context.Types.FindWindow(AllWindowName) is not null && CGuiWindow.Create(_context, AllWindowName) is { } all)
		{
			_all = all;
			_window.AddChild(all);
			_stayedText = all.FindTextBox("stayed");
			foreach ((string name, EUnitBranch kind) in AllKeys)
			{
				if (all.TryFindButton(name) is { } key)
				{
					key.Pressed += () => ChooseAll(kind);
					key.Tooltip = () => AllTip(kind);
					_allKeys.Add((key, kind));
				}
			}
			TellStayed();
		}
	}

	private CTooltip AllTip(EUnitBranch kind)
	{
		(int count, bool anywhere) = _waiting.GetValueOrDefault(kind);
		return new CTooltip { Text = CDeployAllText.Tip(_context.Localisation.Localise, kind, count, anywhere) };
	}

	/// <summary>
	/// How many of each kind wait and whether any province takes them, which is what makes a key pressable: looked at again
	/// with the list and each hour, as ground, ports and airfields change hands.
	/// </summary>
	private void CountWaiting(IReadOnlyList<CUnit> units)
	{
		if (_allKeys.Count == 0)
		{
			return;
		}
		_waitingHour = _simulation.State.TotalHours;
		HashSet<int>? home = units.Count == 0 ? null : CDeployment.HomeArea(_simulation.State, _player);
		foreach ((CGuiButton key, EUnitBranch kind) in _allKeys)
		{
			List<CUnit> waiting = CDeployAllText.Of(units, kind);
			bool anywhere = waiting.Count > 0 && CDeployment.Places(_simulation.State, _player, waiting, home).Count > 0;
			_waiting[kind] = (waiting.Count, anywhere);
			key.Disabled = !anywhere;
		}
	}

	/// <summary>All the units of a kind chosen: the map shows where they may go, and the menu stays on its list.</summary>
	private void ChooseAll(EUnitBranch kind)
	{
		List<CUnit> units = CDeployAllText.Of(_sent.Units, kind);
		if (units.Count == 0)
		{
			return;
		}
		SetPlacingBuilding(null);
		SetPlacing(null);
		ForgetStayed();
		_listStale |= _choosingTarget;                       // from the units one may join back to all that wait
		_choosingTarget = false;
		_targetsStale = false;
		_placingAll = kind;
		TellPlacing();
		PlacingChanged?.Invoke(units);
		_reveal = RevealAfter;
	}

	/// <summary>
	/// All the units of the kind chosen placed in the province, each by the order a single one is placed by. One that may not
	/// go there stays in the list, and is said with the reason; where none may, the click does nothing.
	/// </summary>
	private void PlaceAllIn(EUnitBranch kind, int province)
	{
		HashSet<int> home = CDeployment.HomeArea(_simulation.State, _player);
		var going = new List<CUnit>();
		var staying = new List<EDeployRefusal>();
		foreach (CUnit unit in CDeployAllText.Of(_sent.Units, kind))
		{
			EDeployRefusal refusal = CDeployment.Refusal(_simulation.State, _player, unit, province, home);
			if (refusal == EDeployRefusal.None)
			{
				going.Add(unit);
			}
			else
			{
				staying.Add(refusal);
			}
		}
		if (going.Count == 0)
		{
			return;
		}
		foreach (CUnit unit in going)
		{
			if (_simulation.Post(new CDeployUnitCommand(_player.Tag, unit.Id, province)))
			{
				_sentTogether[unit.Id] = province;
				Sent(unit);
			}
		}
		Placed();
		_stayed.AddRange(staying);
		TellStayed();
		Refresh();
	}

	private void ForgetStayed()
	{
		_stayed.Clear();
		TellStayed();
	}

	/// <summary>What is said of those that stayed, and the menu's fact <c>stayed</c>, by which a mod's look has room for it.</summary>
	private void TellStayed()
	{
		string text = CDeployAllText.Stayed(_context.Localisation.Localise, _stayed);
		Set(_stayedText, text);
		_all?.Publish("stayed", text.Length == 0 ? "no" : "yes");
	}

	/// <summary>Ours: nothing is being placed any more, and the list is all that wait again.</summary>
	private void Back()
	{
		ForgetStayed();
		SetPlacingBuilding(null);
		Placed();
	}

	public void Open()
	{
		if (_window is null || _open)
		{
			return;
		}
		_open = true;
		_choosingTarget = false;
		_targetsStale = false;
		_listStale = true;
		Refresh();
		if (_open)
		{
			_window.ShowAgain();
		}
		Toggled?.Invoke();
	}

	public void Close()
	{
		if (!_open)
		{
			return;
		}
		_open = false;
		_window?.HideGoing();
		_targetsStale = false;
		SetPlacing(null);
		SetPlacingBuilding(null);
		ForgetStayed();
		Toggled?.Invoke();
	}

	/// <summary>
	/// The map's question while a building is being placed: where it may go, the click places it and answers yes;
	/// elsewhere it answers no and the click goes on as an ordinary one, the line staying chosen.
	/// </summary>
	public bool PlaceBuilding(int province)
	{
		if (_placingBuilding is not { } deployment || province <= 0
			|| !CBuildingLines.CanDeployIn(_simulation.State, _player, deployment.Building, _simulation.State.Province(province)))
		{
			return false;
		}
		if (_simulation.Post(new CDeployBuildingCommand(_player.Tag, deployment.Id, province)))
		{
			_sent.Send(deployment);
		}
		SetPlacingBuilding(null);
		_listStale = true;
		Refresh();
		return true;
	}

	/// <summary>
	/// The map's answer: the unit being placed goes in that province, if it may. The
	/// order is the command's to refuse; the menu only stops waiting.
	/// </summary>
	public void PlaceIn(int province)
	{
		if (_placingAll is { } kind)
		{
			PlaceAllIn(kind, province);
			return;
		}
		if (_placing is not { } unit)
		{
			return;
		}
		var command = new CDeployUnitCommand(_player.Tag, unit.Id, province);
		if (!command.MayExecute(_simulation.State))
		{
			return;
		}
		if (_simulation.Post(command))
		{
			Sent(unit);
		}
		// Now and not in the menu's next frame: the clicks held while an hour ran are given out together, and the next one
		// is for the list as it is after this one.
		Placed();
		Refresh();
	}

	public override void _Process(double delta)
	{
		if (_open && _window is not null)
		{
			Refresh();
			// A long frame counts for a thirtieth, as in that fade.
			if (_reveal > 0 && (_reveal -= Math.Min(delta, 1.0 / 30)) <= 0 && _placingAll is { } kind
				&& _lines.Find(line => line.Unit is { } unit && CDeployment.Service(unit) == kind) is { } first)
			{
				Ui.CUiScrollHold.Reveal(first.Window);
			}
		}
	}

	public override void _Input(InputEvent input)
	{
		// The event's own point, so that the developer switches drag too, as the browser takes it.
		if (input is InputEventMouse mouse)
		{
			_mouse = mouse.Position;
		}
	}

	/// <summary>
	/// The original's mouse observer, first each frame the menu is up: with the browser closed a pressed line is forgotten;
	/// with it open, a pressed line and the pointer inside its window hand the line's unit to it as a drag. No button is
	/// asked - the browser's own drag lets a press whose button is up go (<c>docs/mechanics/mapunits.md</c>, section 6).
	/// </summary>
	private void WatchDrag()
	{
		if (BrowserOpen?.Invoke() != true)
		{
			_pressed = null;
			return;
		}
		if (_pressed is { } unit && OverBrowser?.Invoke(_mouse) == true)
		{
			_pressed = null;
			if (_sent.Units.Contains(unit))
			{
				DraggedIntoBrowser?.Invoke(unit);
			}
		}
	}

	/// <summary>Every frame while it is up, as the original's does.</summary>
	private void Refresh()
	{
		if (_list is null)
		{
			return;
		}
		WatchDrag();
		IReadOnlyList<CUnit> units = _sent.Units;
		IReadOnlyList<CBuildingDeployment> buildings = _sent.Buildings;
		if (_placing is not null && !units.Contains(_placing))
		{
			Placed();                                        // it went somewhere, or is no longer waiting
		}
		if (_placingBuilding is not null && !buildings.Contains(_placingBuilding))
		{
			SetPlacingBuilding(null);
		}
		if (_placingAll is { } kind && CDeployAllText.Of(units, kind).Count == 0)
		{
			Placed();                                        // the last of them went another way
		}
		if (_waitingHour != _simulation.State.TotalHours)
		{
			CountWaiting(units);
		}

		if (!_choosingTarget)
		{
			if (_listStale || !_listed.SequenceEqual(units) || !_listedBuildings.SequenceEqual(buildings))
			{
				BuildList(units, buildings);
			}
			if (_player.Deployments.Count == 0 && _player.BuildingDeployments.Count == 0)
			{
				Close();                                     // an empty list closes itself, once nothing sent may come back
			}
			return;
		}

		if (_targetsStale && _placing is { } unit)
		{
			_targetsStale = false;
			if (!BuildTargets(unit))
			{
				// Nothing it may join: the plain list again, and the map still waits.
				_choosingTarget = false;
				_listStale = true;
			}
		}
	}

	private void BuildList(IReadOnlyList<CUnit> units, IReadOnlyList<CBuildingDeployment> buildings)
	{
		_listStale = false;
		Set(_title, CDeployMenuText.Title(_context.Localisation.Localise, choosingTarget: false));
		// The original puts the menu's scrollbar back where it was (docs/mechanics/interface.md, section 2).
		_list!.ClearKeepingPlace();
		_listed.Clear();
		_lines.Clear();
		foreach (CUnit unit in units)
		{
			_listed.Add(unit);
			if (CDeploymentEntry.Create(_context, unit) is { } line)
			{
				// A click chooses the line and forgets a press; a press marks it for the drag into the browser.
				line.Selected += () =>
				{
					_pressed = null;
					Choose(unit);
				};
				line.DragStarted += () => _pressed = unit;
				_lines.Add(line);
				_list.Add(line.Window);
			}
		}
		// The buildings after the units, each in the order it was finished (ours: the original keeps one list of both).
		_listedBuildings.Clear();
		foreach (CBuildingDeployment deployment in buildings)
		{
			_listedBuildings.Add(deployment);
			if (CDeploymentEntry.Create(_context, deployment) is { } line)
			{
				line.Selected += () => ChooseBuilding(deployment);
				_lines.Add(line);
				_list.Add(line.Window);
			}
		}
		CountWaiting(units);
		TellPlacing();
	}

	/// <summary>
	/// Ours, for a mod's look: the line of what the map waits to be shown a place for marked the chosen, and what that is
	/// published as the window's fact <c>placing</c> - <c>unit</c>, <c>building</c>, <c>join</c> while the list is the units
	/// it may join, or <c>all</c> while it is all the units of a kind, each of their lines marked.
	/// </summary>
	private void TellPlacing()
	{
		foreach (CDeploymentEntry line in _lines)
		{
			line.Mark(line.Unit is { } unit && (ReferenceEquals(unit, _placing) || CDeployment.Service(unit) == _placingAll)
				|| line.Building is { } building && ReferenceEquals(building, _placingBuilding));
		}
		foreach ((CGuiButton key, EUnitBranch kind) in _allKeys)
		{
			key.Chosen = kind == _placingAll;
		}
		if (_placingAll is { } all)
		{
			Set(_placingName, CDeployAllText.Placing(_context.Localisation.Localise, all, CDeployAllText.Of(_sent.Units, all).Count));
			_window?.Publish("placing", "all");
			return;
		}
		Set(_placingName, _placingBuilding is { } waiting ? _context.Localisation.Localise(waiting.Building.Key) : _placing?.Name ?? "");
		_window?.Publish("placing", _placingBuilding is not null ? "building" : _placing is null ? "none" : _choosingTarget ? "join" : "unit");
	}

	/// <summary>A building's line chosen: the map shows where it may go, and the menu stays on its list.</summary>
	private void ChooseBuilding(CBuildingDeployment deployment)
	{
		ForgetStayed();
		SetPlacing(null);
		_choosingTarget = false;
		SetPlacingBuilding(deployment);
	}

	private void SetPlacingBuilding(CBuildingDeployment? deployment)
	{
		if (ReferenceEquals(deployment, _placingBuilding))
		{
			return;
		}
		_placingBuilding = deployment;
		TellPlacing();
		BuildingPlacingChanged?.Invoke(deployment);
	}

	/// <summary>Lists the units the one being placed may join, and answers whether there is any.</summary>
	private bool BuildTargets(CUnit unit)
	{
		List<CUnit> targets = CDeployment.Targets(_simulation.State, _player, unit);
		if (targets.Count == 0)
		{
			return false;
		}
		Set(_title, CDeployMenuText.Title(_context.Localisation.Localise, choosingTarget: true));
		_list!.ClearKeepingPlace();
		_listed.Clear();
		_lines.Clear();
		foreach (CUnit target in targets)
		{
			if (CDeploymentTargetEntry.Create(_context, _simulation.State, target) is { } line)
			{
				line.Selected += () => Join(unit, target);
				_list.Add(line.Window);
			}
		}
		return true;
	}

	private void Choose(CUnit unit)
	{
		ForgetStayed();
		SetPlacingBuilding(null);
		_choosingTarget = true;
		_targetsStale = true;
		SetPlacing(unit);
	}

	private void Join(CUnit unit, CUnit target)
	{
		var command = new CDeployUnitCommand(_player.Tag, unit.Id, 0, target.Id);
		if (command.MayExecute(_simulation.State) && _simulation.Post(command))
		{
			Sent(unit);
		}
		Placed();
		Refresh();
	}

	/// <summary>The unit being placed has its place, or lost it: back to the list of those waiting.</summary>
	private void Placed()
	{
		_choosingTarget = false;
		_targetsStale = false;
		_listStale = true;
		SetPlacing(null);
	}

	private void SetPlacing(CUnit? unit)
	{
		if (ReferenceEquals(unit, _placing) && _placingAll is null)
		{
			return;
		}
		_placingAll = null;
		_placing = unit;
		TellPlacing();
		PlacingChanged?.Invoke(unit is null ? null : new[] { unit });
	}

	private static void Set(CGuiTextBox? box, string text)
	{
		if (box is not null)
		{
			box.Text = text;
		}
	}
}
