using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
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

	private CUnit? _placing;
	private CBuildingDeployment? _placingBuilding;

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
	/// Raised when the unit being placed changes: with the unit when a line is chosen,
	/// and with null when it has been placed or the menu closes.
	/// </summary>
	public event Action<CUnit?>? PlacingChanged;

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
	}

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
	}

	/// <summary>Ours: nothing is being placed any more, and the list is all that wait again.</summary>
	private void Back()
	{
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
		_simulation.Post(new CDeployBuildingCommand(_player.Tag, deployment.Id, province));
		SetPlacingBuilding(null);
		_listStale = true;
		return true;
	}

	/// <summary>
	/// The map's answer: the unit being placed goes in that province, if it may. The
	/// order is the command's to refuse; the menu only stops waiting.
	/// </summary>
	public void PlaceIn(int province)
	{
		if (_placing is not { } unit)
		{
			return;
		}
		var command = new CDeployUnitCommand(_player.Tag, unit.Id, province);
		if (!command.MayExecute(_simulation.State))
		{
			return;
		}
		_simulation.Post(command);
		Placed();
	}

	public override void _Process(double delta)
	{
		if (_open && _window is not null)
		{
			Refresh();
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
			if (_player.Deployments.Contains(unit))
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
		if (_placing is not null && !_player.Deployments.Contains(_placing))
		{
			Placed();                                        // it went somewhere, or is no longer waiting
		}
		if (_placingBuilding is not null && !_player.BuildingDeployments.Contains(_placingBuilding))
		{
			SetPlacingBuilding(null);
		}

		if (!_choosingTarget)
		{
			if (_listStale || !_listed.SequenceEqual(_player.Deployments) || !_listedBuildings.SequenceEqual(_player.BuildingDeployments))
			{
				BuildList();
			}
			if (_player.Deployments.Count == 0 && _player.BuildingDeployments.Count == 0)
			{
				Close();                                     // an empty list closes itself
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

	private void BuildList()
	{
		_listStale = false;
		Set(_title, CDeployMenuText.Title(_context.Localisation.Localise, choosingTarget: false));
		// The original puts the menu's scrollbar back where it was (docs/mechanics/interface.md, section 2).
		_list!.ClearKeepingPlace();
		_listed.Clear();
		_lines.Clear();
		foreach (CUnit unit in _player.Deployments)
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
		foreach (CBuildingDeployment deployment in _player.BuildingDeployments)
		{
			_listedBuildings.Add(deployment);
			if (CDeploymentEntry.Create(_context, deployment) is { } line)
			{
				line.Selected += () => ChooseBuilding(deployment);
				_lines.Add(line);
				_list.Add(line.Window);
			}
		}
		TellPlacing();
	}

	/// <summary>
	/// Ours, for a mod's look: the line of what the map waits to be shown a place for marked the chosen, and what that is
	/// published as the window's fact <c>placing</c> - <c>unit</c>, <c>building</c>, or <c>join</c> while the list is the units
	/// it may join.
	/// </summary>
	private void TellPlacing()
	{
		foreach (CDeploymentEntry line in _lines)
		{
			line.Mark(line.Unit is { } unit && ReferenceEquals(unit, _placing)
				|| line.Building is { } building && ReferenceEquals(building, _placingBuilding));
		}
		Set(_placingName, _placingBuilding is { } waiting ? _context.Localisation.Localise(waiting.Building.Key) : _placing?.Name ?? "");
		_window?.Publish("placing", _placingBuilding is not null ? "building" : _placing is null ? "none" : _choosingTarget ? "join" : "unit");
	}

	/// <summary>A building's line chosen: the map shows where it may go, and the menu stays on its list.</summary>
	private void ChooseBuilding(CBuildingDeployment deployment)
	{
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
		SetPlacingBuilding(null);
		_choosingTarget = true;
		_targetsStale = true;
		SetPlacing(unit);
	}

	private void Join(CUnit unit, CUnit target)
	{
		var command = new CDeployUnitCommand(_player.Tag, unit.Id, 0, target.Id);
		if (command.MayExecute(_simulation.State))
		{
			_simulation.Post(command);
		}
		Placed();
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
		if (ReferenceEquals(unit, _placing))
		{
			return;
		}
		_placing = unit;
		TellPlacing();
		PlacingChanged?.Invoke(unit);
	}

	private static void Set(CGuiTextBox? box, string text)
	{
		if (box is not null)
		{
			box.Text = text;
		}
	}
}
