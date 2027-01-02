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
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Screens;

/// <summary>
/// The panel of several selected units: the original's <c>multi_unitpanel</c> at its file's place, and under it a row
/// for each unit in the order selected - the single panel's header, <c>unitpanel</c> - from <c>unitlist_start</c>,
/// <c>unitlist_offset</c> apart, as many as fit, with a slider beside them where there are more. Laid out every
/// frame, and written again where a command has run or the selection changed; a row is made only while it is in view.
/// A mod may declare a list for the rows, which then scrolls them by the pixel (<see cref="RowsWindowName"/>).
/// See <c>docs/mechanics/selection.md</c>, section 5.
/// </summary>
public partial class CMultiUnitPanel : Control
{
	private const string WindowName = "multi_unitpanel";
	private const string SliderName = "multiunit_slider";
	private const string RowsPlace = "unitlist_start";

	/// <summary>
	/// Ours, for a mod that declares it: the window put at the rows' place whose list holds them, scrolled by the pixel as the
	/// interface's other lists are, where without it they go a whole row at a time (selection.md, section 5.1).
	/// </summary>
	private const string RowsWindowName = "openhoi_unit_rows";

	private CGuiContext _context = null!;
	private CSimulation _simulation = null!;
	private CCountry? _player;

	private CGuiWindow? _window;
	private CGuiTextBox? _desc;
	private CGuiButton? _priority;
	private CGuiButton? _reinforce;
	private CGuiButton? _upgrade;
	private CGuiButton? _load;
	private CGuiButton? _loadPlanes;
	private CGuiButton? _unmount;
	private CGuiButton? _reorganise;
	private bool _restructures;
	private CGuiButton? _merge;
	private CGuiButton? _detachAll;
	private CConfirmDialog? _disbandAsked;
	private int _disbandCount;
	private CGuiButton? _higher;
	private CGuiScrollbarType? _sliderType;
	private CGuiScrollbar? _slider;
	private CGuiScrollbar? _declaredSlider;
	private int _sliderFit;

	private Vector2 _start = new(0f, 144f);
	private Vector2 _offset = new(16f, 40f);

	private readonly List<CUnit> _units = new();

	/// <summary>The declared list that holds the rows (<see cref="RowsWindowName"/>), or null where the panel lays them out itself.</summary>
	private CGuiListBox? _list;

	/// <summary>The rows of the declared list the game has moved on from while they were out of view, written again once they are seen.</summary>
	private readonly HashSet<CUnit> _stale = new(ReferenceEqualityComparer.Instance);

	/// <summary>The units given a row, in the order selected: each selected unit whose owner is a country.</summary>
	private readonly List<CUnit> _rowUnits = new();

	/// <summary>
	/// The rows made, each for a unit of <see cref="_rowUnits"/> in view: a row is made as its unit comes into view and
	/// freed as it goes out of it, where every unit's row was made at each change of the selection and kept, shown or
	/// not - five hundred milliseconds and sixty megabytes for a box of four hundred units, and an edit box processed a
	/// frame for each (docs/performance.md, section 19). Made again, all of them, when the selection changes, as before.
	/// </summary>
	private readonly Dictionary<CUnit, CUnitHeaderEntry> _rows = new(ReferenceEqualityComparer.Instance);

	/// <summary>
	/// The commands the game had run when the panel's buttons and its rows were last written from it, and the game; a
	/// change of the selection sets <see cref="_written"/> false. All of it is the game's and the selection's alone, so it
	/// is written again only where a command has run since (docs/performance.md, sections 14 and 19).
	/// </summary>
	private long _writtenExecuted = long.MinValue;
	private CGameState? _writtenState;
	private bool _written;

	/// <summary>The rows marked with Shift, whose units alone are selected when Shift is let go.</summary>
	private readonly List<CUnit> _kept = new();

	/// <summary>What the rows' buttons asked of the selection this frame, done at the end of it.</summary>
	private readonly List<Action<CSelection>> _pending = new();

	/// <summary>The fleet or air unit the selection was ordered aboard, which it goes to once a unit of it is there.</summary>
	private CUnit? _boarding;

	/// <summary>Raised to change the units selected; the map view does it and tells everyone.</summary>
	public event Action<Action<CSelection>>? SelectionChanging;

	/// <summary>A row's leader button or portrait: the leader window for its unit.</summary>
	public event Action<CUnit>? LeaderWanted;

	/// <summary>The reorganise button: the two units, the first selected first.</summary>
	public event Action<CUnit, CUnit>? ReorganiseWanted;

	/// <summary>
	/// The reorganise button with three units or more, in an enhanced game whose mod declares the restructuring window
	/// (restructure.md): the units, in the order they were selected.
	/// </summary>
	public event Action<IReadOnlyList<CUnit>>? RestructureWanted;

	/// <summary>A new headquarters was asked for: one of its units, and the last unit number taken before it.</summary>
	public event Action<CUnit, int>? HeadquartersAsked;

	/// <summary>Raised when the panel has posted an order that changes where units stand on the map.</summary>
	public event Action? Ordered;

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CGuiContext context, CSimulation simulation, CCountry? player)
	{
		_context = context;
		_simulation = simulation;
		_player = player;
	}

	public override void _Ready()
	{
		Name = WindowName;
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		Visible = false;

		if (_context.Types.FindPosition("unitlist_start") is { } start)
		{
			_start = new Vector2(start.Position.X, start.Position.Y);
		}
		if (_context.Types.FindPosition("unitlist_offset") is { } offset)
		{
			_offset = new Vector2(offset.Position.X, offset.Position.Y);
		}

		_window = CGuiWindow.Create(_context, WindowName);
		if (_window is null)
		{
			return;
		}
		AddChild(_window);
		_desc = _window.FindTextBox("desc");
		_priority = Checkbox("prio_checkbox", EUnitSupport.Priority);
		_reinforce = Checkbox("reinf_checkbox", EUnitSupport.Reinforcement);
		_upgrade = Checkbox("upgrade_checkbox", EUnitSupport.Upgrade);
		_load = _window.FindButton("load_multiunit");
		_loadPlanes = _window.FindButton("load_on_air_multiunit");
		_unmount = _window.FindButton("unmount_multiunit");
		if (_load is not null)
		{
			_load.Pressed += Load;
		}
		if (_loadPlanes is not null)
		{
			_loadPlanes.Pressed += LoadPlanes;
		}
		if (_unmount is not null)
		{
			_unmount.Pressed += Unmount;
		}
		// Two units reorganised: the first selected on the left, the second on the right (reorganise.md, section 1).
		_reorganise = _window.FindButton("reorganizebutton");
		if (_reorganise is not null)
		{
			_reorganise.Pressed += () =>
			{
				if (CSubUnitTransfer.MayReorganise(_units))
				{
					ReorganiseWanted?.Invoke(_units[0], _units[1]);
				}
				else if (MayRestructure(_simulation.State))
				{
					RestructureWanted?.Invoke(_units.ToArray());
				}
			};
		}
		if (_window.FindButton("disband_multiunit") is { } disband)
		{
			disband.Pressed += AskDisband;
		}
		_detachAll = _window.FindButton("detach_multiunit");
		if (_detachAll is not null)
		{
			_detachAll.Pressed += DetachAll;
		}
		_higher = _window.FindButton("highercomm_multiunit");
		if (_higher is not null)
		{
			_higher.Pressed += HigherCommand;
		}
		// The selected units made one, unless an AI agent runs any of them or any unit above one (selection.md, 5.4).
		_merge = _window.FindButton("mergebutton");
		if (_merge is not null)
		{
			_merge.Pressed += Merge;
		}
		if (_window.FindButton("close_multiunit") is { } close)
		{
			close.Pressed += () => _pending.Add(selection => selection.Clear());
		}
		_upgradeAll = _window.FindButton("upgrade_all");
		if (_upgradeAll is not null)
		{
			_upgradeAll.Pressed += ToggleUpgrades;
		}
		_upgradesWindow = _window.FindWindow(UpgradesWindowName);
		_upgradesWindow?.Hide();
		if (_upgradesWindow is not null)
		{
			_upgradesWindow.CloseAsked += CloseUpgrades;
		}
		// The file's slider is the size its declaration gives; the one shown is made as long as the rows that fit.
		if (_window.FindScrollbar(SliderName) is { } fileSlider)
		{
			_sliderType = fileSlider.GuiType as CGuiScrollbarType;
			fileSlider.Visible = false;
			// Laid out by a mod's declaration, it is as long as that makes it: the one that is shown.
			_declaredSlider = fileSlider.Surface is null ? null : fileSlider;
		}
		if (_window.HasPlace(RowsPlace) && _context.Types.FindWindow(RowsWindowName) is not null
			&& CGuiWindow.CreateEntry(_context, RowsWindowName) is { } holder)
		{
			_window.AddBeside(holder, RowsPlace);
			_list = holder.FindListBox("list");
			if (_list is not null && _declaredSlider is not null)
			{
				_declaredSlider.Visible = false;
			}
		}
		_restructures = CRestructureWindow.IsDeclared(_context);
		_window.SetTooltips(element => element == "reorganizebutton" && OffersRestructure(_simulation.State)
			? CRestructureText.ButtonTooltip(_context.Localisation.Localise, MayRestructure(_simulation.State))
			: CMultiUnitTooltips.For(_context.Localisation.Localise, _simulation.State, _units, element));
	}

	/// <summary>
	/// Whether the reorganise button is the restructuring's for this selection: an enhanced game, the mod's window
	/// declared, the player's own units and three or more of them - where the original's button is always greyed.
	/// </summary>
	private bool OffersRestructure(CGameState state)
	{
		return _restructures && state.Rules.Enhanced && _player is not null && _units.Count >= CRestructure.FewestUnits
			&& _units[0].Owner == _player.Tag;
	}

	/// <summary>Whether a press brings the restructuring window up: it is offered, and the units may be restructured together.</summary>
	private bool MayRestructure(CGameState state)
	{
		return OffersRestructure(state) && CRestructure.MayRestructure(state, _units);
	}

	/// <summary>The confirmation of Disband All; it goes by itself if the selection's count changes (selection.md, section B.4).</summary>
	private void AskDisband()
	{
		if (_player is null)
		{
			return;
		}
		Func<string, string> localise = _context.Localisation.Localise;
		_disbandAsked = CConfirmDialog.Open(this, _context, "DefaultConfirm", localise("DISBAND_ALL_TITLE"),
			Interface.Text.CTextTemplate.Fill(localise("DISBAND_ALL_DESC"), ("NUM", _units.Count.ToString(System.Globalization.CultureInfo.InvariantCulture))),
			CDialogSubject.Of("DISBAND_ALL", _units));
		if (_disbandAsked is null)
		{
			return;
		}
		_disbandCount = _units.Count;
		_disbandAsked.Agreed += () =>
		{
			List<CUnit> units = CAttachText.Disbandable(_simulation.State, _units);
			SelectionChanging?.Invoke(selection => selection.Clear());
			foreach (CUnit unit in units)
			{
				Post(new CDisbandCommand(unit.Id), unit);
			}
		};
	}

	/// <summary>One command per selected unit but a theatre, in selection order; the selection stays (attaching.md, section 3).</summary>
	private void DetachAll()
	{
		if (_player is null)
		{
			return;
		}
		foreach (CUnit unit in CAttachText.Detachable(_units))
		{
			Post(new CDetachUnitCommand(unit.Owner, unit.Id), unit);
		}
	}

	/// <summary>A brigade's men for each, or nothing; else the selection cleared and one headquarters (attaching.md, section 4).</summary>
	private void HigherCommand()
	{
		if (_player is null)
		{
			return;
		}
		List<CUnit> units = CAttachText.ForHigher(_simulation.State, _units);
		CGameState state = _simulation.State;
		if (units.Count == 0 || !CAttachText.HasMenFor(state, _player, units.Count))
		{
			return;
		}
		HeadquartersAsked?.Invoke(units[0], state.LastUnitId);
		Post(new CCreateHigherCommand(_player.Tag, units.Select(unit => unit.Id).ToArray()), units[0]);
		// At once and not at the frame's end, or it would take the new headquarters with it.
		SelectionChanging?.Invoke(selection => selection.Clear());
	}

	/// <summary>Shows the panel for the units selected, two or more; for fewer it goes.</summary>
	public void Show(IReadOnlyList<CUnit> units)
	{
		_units.Clear();
		if (units.Count >= 2)
		{
			_units.AddRange(units);
		}
		Visible = _units.Count >= 2 && _window is not null;
		var selected = new HashSet<CUnit>(_units, ReferenceEqualityComparer.Instance);
		_kept.RemoveAll(unit => !selected.Contains(unit));
		if (!_rowUnits.SequenceEqual(_units))
		{
			_boarding = null;
			CloseUpgrades();
			RebuildRows();
		}
		_written = false;
		if (Visible)
		{
			Update();
		}
	}

	public override void _Process(double delta)
	{
		if (!Visible || _window is null)
		{
			return;
		}
		// The rows marked with Shift are the selection once Shift is let go, of the first one's kind.
		if (_kept.Count > 0 && !Input.IsKeyPressed(Key.Shift))
		{
			var kept = new List<CUnit>(_kept);
			_kept.Clear();
			_pending.Add(selection =>
			{
				selection.Clear();
				foreach (CUnit unit in kept)
				{
					selection.Add(unit, unit.Owner);
				}
			});
		}
		Update();
		// The selection goes to the fleet or the air unit once the commands have run, all of them in one drain of the
		// queue, so that its list is made with the units in it (transport.md, sections 3 and 13.3).
		if (_boarding is { } carrier && _units.Exists(unit => (unit.Transport ?? unit.Plane) == carrier))
		{
			_boarding = null;
			_pending.Add(selection => CTransportText.SelectOnly(selection, new[] { carrier }));
		}
		// What the rows' buttons asked, at the end of the frame's pass over the panel.
		if (_pending.Count > 0)
		{
			var pending = new List<Action<CSelection>>(_pending);
			_pending.Clear();
			SelectionChanging?.Invoke(selection =>
			{
				foreach (Action<CSelection> change in pending)
				{
					change(selection);
				}
			});
		}
	}

	/// <summary>The mouse wheel over the rows, while the slider is up: one notch, one row.</summary>
	public override void _Input(InputEvent @event)
	{
		if (_list is not null)
		{
			WheelOverHead(@event);
			return;
		}
		if (!Visible || _slider is not { Visible: true } slider || _window is null
			|| @event is not InputEventMouseButton { Pressed: true } wheel
			|| wheel.ButtonIndex is not (MouseButton.WheelUp or MouseButton.WheelDown))
		{
			return;
		}
		Rect2 panel = _window.GetGlobalRect();
		int fit = RowsThatFit();
		// Its rows stand under its file's window; one a mod declares holds them.
		float high = _window.HasPlace(RowsPlace) ? panel.Size.Y : panel.Size.Y + _offset.Y * fit;
		var area = new Rect2(panel.Position, new Vector2(panel.Size.X, high));
		if (!area.HasPoint(wheel.Position))
		{
			return;
		}
		int notches = wheel.ButtonIndex == MouseButton.WheelUp ? 1 : -1;
		float value = CMultiUnitText.Wheel(FromTop(slider), notches, _rowUnits.Count, fit);
		slider.Value = new CFixedPoint(slider.Maximum.Raw - (long)MathF.Round(value * CFixedPoint.Scale));
		GetViewport().SetInputAsHandled();
	}

	/// <summary>The wheel over the declared panel beside its list, which takes the turns over itself before they come here: the rows go by it too.</summary>
	private void WheelOverHead(InputEvent @event)
	{
		if (Visible && _window is not null && _list is { Scrolls: true } list
			&& @event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel
			&& _window.GetGlobalRect().HasPoint(wheel.Position) && !CGuiModalBlocker.IsUnderPointer(GetViewport()))
		{
			list.GlideNotches(wheel.ButtonIndex == MouseButton.WheelUp ? -1 : 1);
			GetViewport().SetInputAsHandled();
		}
	}

	/// <summary>
	/// The slider's value as the original counts it, nought at the top of the rows. A bar that runs up and down has its
	/// least value at the bottom here (<c>docs/mechanics/interface.md</c>, section 2), which is what puts its arrows the right
	/// way up; so the original's value is how far this one's is from its most, as a list box reads its own.
	/// </summary>
	private static float FromTop(CGuiScrollbar slider)
	{
		return (slider.Maximum.Raw - slider.Value.Raw) / (float)CFixedPoint.Scale;
	}

	private CGuiButton? Checkbox(string name, EUnitSupport what)
	{
		CGuiButton? box = _window!.FindButton(name);
		if (box is not null)
		{
			box.Pressed += () => SetSupport(what, box.Checked);
		}
		return box;
	}

	/// <summary>Writes the panel and lays the rows out.</summary>
	private const string UpgradesWindowName = "upgrades_window";
	private CGuiButton? _upgradeAll;
	private CGuiWindow? _upgradesWindow;

	/// <summary>The upgrade-all button: the window of what the selection's brigades may become, or shut where it is up (upgrades.md, section 6).</summary>
	private void ToggleUpgrades()
	{
		if (_upgradesWindow is not { } window || window.FindListBox("list") is not { } list)
		{
			return;
		}
		if (window.Visible)
		{
			CloseUpgrades();
			return;
		}
		if (_player is null)
		{
			return;
		}
		var targets = new List<CSubUnitType>();
		if (CBrigadeUpgrades.CountUpgradeable(_simulation.State, _player, _units, targets) == 0)
		{
			CloseUpgrades();
			return;
		}
		list.Clear();
		foreach (CSubUnitType target in window.IsDeclared ? CUpgradeListText.ByName(_context.Localisation.Localise, targets) : targets)
		{
			AddUpgradeRow(list, _context.Localisation.Localise(target.Key), target);
		}
		// A mod's list has its X and the key that opened it; the original's this line.
		if (!window.IsDeclared)
		{
			AddUpgradeRow(list, _context.Localisation.Localise("UPGRADE_CANCEL"), null);
		}
		// The rows are the panel's own children, so the window goes over them to be seen and to take the mouse.
		if (window.GetParent() != this)
		{
			window.Reparent(this, keepGlobalTransform: true);
		}
		window.MoveToFront();
		if (_upgradeAll is { } asked)
		{
			window.StandBy(asked);
		}
		window.Visible = true;
		_upgradeAll?.SetFrame(2);
	}

	private void AddUpgradeRow(CGuiListBox list, string text, CSubUnitType? target)
	{
		if (CGuiWindow.CreateEntry(_context, "select_upgrade_entry") is not { } entry || entry.TryFindButton("target") is not { } button)
		{
			return;
		}
		button.SetText(text);
		if (target is not null)
		{
			entry.Publish("from", CUpgradeListText.From(_context.Localisation.Localise, _simulation.State, _units, target));
		}
		button.Pressed += () =>
		{
			if (target is not null)
			{
				UpgradeSelection(target);
			}
			CloseUpgrades();
		};
		list.Add(entry);
	}

	/// <summary>One order for every brigade of the selection that may become the type where it stands.</summary>
	private void UpgradeSelection(CSubUnitType target)
	{
		CGameState state = _simulation.State;
		if (_player is null || CUnitAvailability.StillBuildable(state, _player, target) < 1)
		{
			return;
		}
		foreach (CUnit unit in _units)
		{
			foreach (CSubUnit brigade in unit.SubUnits)
			{
				if (CBrigadeUpgrades.MayUpgradeWhereItStands(state, brigade) && brigade.Type.UpgradeTargets.Contains(target))
				{
					var command = new CUpgradeRegimentCommand(unit.Owner, brigade.Id, target.Key);
					if (command.MayExecute(state))
					{
						_simulation.Post(command);
					}
				}
			}
		}
	}

	private void CloseUpgrades()
	{
		_upgradeAll?.SetFrame(1);
		_upgradesWindow?.Hide();
	}

	private void Update()
	{
		CGameState state = _simulation.State;
		if (_disbandAsked is { IsOpen: true } && _units.Count != _disbandCount)
		{
			_disbandAsked.Close();
		}
		// The checkboxes follow the hand as well: a click ticks one at once, and the next frame puts it back where no unit's
		// flag changed.
		Tick(_priority, EUnitSupport.Priority);
		Tick(_reinforce, EUnitSupport.Reinforcement);
		Tick(_upgrade, EUnitSupport.Upgrade);
		bool write = !_written || _simulation.Executed != _writtenExecuted || !ReferenceEquals(state, _writtenState);
		if (write)
		{
			_written = true;
			_writtenExecuted = _simulation.Executed;
			_writtenState = state;
			WriteButtons(state);
		}
		LayoutRows(write);
	}

	/// <summary>The panel's line and its buttons, the game's and the selection's alone.</summary>
	private void WriteButtons(CGameState state)
	{
		Func<string, string> localise = _context.Localisation.Localise;
		if (_detachAll is not null)
		{
			_detachAll.Disabled = _player is null || CAttachText.Detachable(_units).Count == 0;
		}
		if (_higher is not null)
		{
			_higher.Disabled = _player is null || CAttachText.ForHigher(_simulation.State, _units).Count == 0;
		}
		if (_desc is not null)
		{
			string text = CMultiUnitText.Desc(localise, _units);
			if (_desc.Text != text)
			{
				_desc.Text = text;
			}
		}
		bool carry = CMultiUnitText.CarryShown(_units);
		Carry(_load, carry, CMultiUnitText.FleetFor(state, _units) is not null);
		Carry(_loadPlanes, carry, CMultiUnitText.PlaneFor(state, _units) is not null);
		Carry(_unmount, carry, CMultiUnitText.Aboard(_units) > 0);
		if (_reorganise is not null)
		{
			_reorganise.Disabled = !CSubUnitTransfer.MayReorganise(_units) && !MayRestructure(state);
		}
		// Greyed where the rule says no; where it says yes, left as it was if an AI agent runs one of them.
		if (_merge is not null && _player is not null)
		{
			if (!CUnitMerge.MayMerge(state, _player, _units))
			{
				_merge.Disabled = true;
			}
			else if (!CUnitMerge.HasAgentAbove(_units))
			{
				_merge.Disabled = false;
			}
		}
	}

	/// <summary>Ticked where any selected unit has the flag: there is no mixed state.</summary>
	private void Tick(CGuiButton? box, EUnitSupport what)
	{
		bool ticked = CMultiUnitText.FlagCount(_units, what) > 0;
		if (box is not null && box.Checked != ticked)
		{
			box.Checked = ticked;
		}
	}

	private static void Carry(CGuiButton? button, bool shown, bool enabled)
	{
		if (button is null)
		{
			return;
		}
		button.Visible = shown;
		button.Disabled = !enabled;
	}

	private int RowsThatFit()
	{
		// A declared window's own rows, as many as there is room for with what stands under them kept on the screen.
		if (_window?.RoomFor(RowsPlace) is { } room)
		{
			float row = _rows.Count > 0 ? _rows.Values.First().Window.Size.Y : _offset.Y;
			return Math.Max(1, (int)(room / Math.Max(row, 1f)));
		}
		return CMultiUnitText.RowsThatFit((int)GetViewportRect().Size.Y, (int)_start.Y, (int)_offset.Y);
	}

	/// <summary>
	/// The rows from <c>unitlist_start</c>, as many as fit; with more, moved right for the slider at their left, and
	/// the first shown by the slider's value.
	/// </summary>
	/// <param name="write">Whether the game or the selection changed since the rows were last written: each row in view is
	/// then written again, as one is made; else only laid out.</param>
	private void LayoutRows(bool write)
	{
		if (_list is { } list)
		{
			LayoutList(list, write);
			return;
		}
		int fit = RowsThatFit();
		int rows = _rowUnits.Count;
		float x = 0f;
		int first = 0;
		if (rows > fit && fit > 0)
		{
			x += _offset.X;
			CGuiScrollbar slider = Slider(fit);
			slider.Visible = true;
			first = CMultiUnitText.FirstRow(rows, fit, FromTop(slider));
		}
		else if (_slider is not null)
		{
			_slider.Visible = false;
		}
		// The rows gone out of view are let go; those come into it made.
		int last = Math.Min(rows, first + Math.Max(fit, 0));
		if (_rows.Count > 0)
		{
			_inView.Clear();
			for (int index = first; index < last; index++)
			{
				_inView.Add(_rowUnits[index]);
			}
			_gone.Clear();
			foreach (KeyValuePair<CUnit, CUnitHeaderEntry> made in _rows)
			{
				if (!_inView.Contains(made.Key))
				{
					_gone.Add(made.Key);
				}
			}
			foreach (CUnit unit in _gone)
			{
				_rows.Remove(unit, out CUnitHeaderEntry? row);
				row!.Window.QueueFree();
			}
		}
		int shown = 0;
		for (int index = first; index < last; index++)
		{
			CUnit unit = _rowUnits[index];
			// A row made now is written as it is made.
			if (_rows.TryGetValue(unit, out CUnitHeaderEntry? row))
			{
				if (write)
				{
					row.Update();
				}
			}
			else if ((row = MakeRow(unit)) is null)
			{
				continue;
			}
			row.Window.PutAt(new Vector2(_start.X + x, _start.Y + shown * _offset.Y));
			row.SetKept(_kept.Contains(unit));
			shown++;
			_inOrder.Add(row.Window);
		}
		_window!.ArrangeBeside(_inOrder);
		_inOrder.Clear();
	}

	/// <summary>
	/// The rows in the declared list, which places them itself: those seen written again where the game moved on, the list as
	/// high as all of them - no higher than its window lets it be -, and rows long scrolled past let go.
	/// </summary>
	private void LayoutList(CGuiListBox list, bool write)
	{
		if (_rows.Count == 0)
		{
			return;
		}
		if (write)
		{
			_stale.UnionWith(_rows.Keys);
		}
		int seen = 0;
		foreach ((CUnit unit, CUnitHeaderEntry row) in _rows)
		{
			if (!row.Window.Visible)
			{
				continue;
			}
			seen++;
			if (_stale.Remove(unit))
			{
				row.Update();
			}
			row.SetKept(_kept.Contains(unit));
		}
		if (_rows.Count > seen * 3 + SpareRows)
		{
			foreach (CUnit unit in _rows.Where(made => !made.Value.Window.Visible).Select(made => made.Key).ToList())
			{
				if (!ReferenceEquals(unit, _rowUnits[0]))
				{
					_rows.Remove(unit);
					_stale.Remove(unit);
				}
			}
			ArrangeList(list);
		}
		if (list.Entries.Count > 0)
		{
			list.SetHeight(list.Count * (list.Entries[0].Size.Y + list.Gap) - list.Gap + 2f * list.Border);
		}
	}

	/// <summary>How many rows out of view the declared list keeps besides twice as many as are seen, before they are let go.</summary>
	private const int SpareRows = 12;

	/// <summary>
	/// The declared list made one row for each unit, in order: a row made already kept as it is, the first made now, which says how
	/// high all are, and every other made as it comes into view. The list stays scrolled where it was, and frees what is not among them.
	/// </summary>
	private void ArrangeList(CGuiListBox list)
	{
		var entries = new List<Control>(_rowUnits.Count);
		Control? first = null;
		foreach (CUnit unit in _rowUnits)
		{
			if (_rows.TryGetValue(unit, out CUnitHeaderEntry? made))
			{
				entries.Add(made.Window);
			}
			else if (first is not null)
			{
				entries.Add(CGuiListBox.Later(first.Size.Y, () => MakeRow(unit)?.Window, first));
			}
			else if (MakeRow(unit) is { } row)
			{
				entries.Add(row.Window);
			}
			first ??= entries.Count > 0 ? entries[0] : null;
		}
		list.Arrange(entries);
	}

	/// <summary>The units whose rows are in view, and those whose rows went out of it, made again at each laying out.</summary>
	private readonly HashSet<CUnit> _inView = new(ReferenceEqualityComparer.Instance);
	private readonly List<CUnit> _gone = new();
	private readonly List<Control> _inOrder = new();

	/// <summary>
	/// The slider beside the rows, made again when the number of rows that fit changes. The first is made at the file's
	/// <c>startValue</c> counted from the top, as the original counts it (<see cref="FromTop"/>) - nought, the top of the rows.
	/// </summary>
	private CGuiScrollbar Slider(int fit)
	{
		if (_slider is not null && _sliderFit == fit)
		{
			return _slider;
		}
		if (_declaredSlider is { } laidOut)
		{
			if (_slider is null)
			{
				laidOut.Value = laidOut.Maximum;            // the top of the rows
			}
			_sliderFit = fit;
			return _slider = laidOut;
		}
		CFixedPoint? value = _slider?.Value;
		_slider?.QueueFree();
		_slider = new CGuiScrollbar { Name = SliderName };
		if (_sliderType is not null)
		{
			_slider.Initialise(_sliderType, _context, _offset.Y * fit);
		}
		_window!.AddChild(_slider);
		_slider.Value = value ?? new CFixedPoint(_slider.Maximum.Raw - (_sliderType?.StartValue.Raw ?? 0));
		_sliderFit = fit;
		return _slider;
	}

	/// <summary>
	/// Every row let go, and the units given one listed: each selected unit whose owner is a country, none where the
	/// interface declares no row. The rows themselves are made as they come into view (<see cref="LayoutRows"/>).
	/// </summary>
	private void RebuildRows()
	{
		if (_list is { } list)
		{
			RefillList(list);
			return;
		}
		foreach (CUnitHeaderEntry row in _rows.Values)
		{
			row.Window.QueueFree();
		}
		_rows.Clear();
		_rowUnits.Clear();
		if (_units.Count == 0)
		{
			return;
		}
		if (_context.Types.FindWindow(CUnitHeaderEntry.WindowName) is null)
		{
			Content.CDiagnostics.Problem($"interface: no file declares a window named '{CUnitHeaderEntry.WindowName}'");
			return;
		}
		TakeRowUnits();
	}

	private void TakeRowUnits()
	{
		_rowUnits.Clear();
		CGameState state = _simulation.State;
		foreach (CUnit unit in _units)
		{
			if (state.Country(unit.Owner) is not null)
			{
				_rowUnits.Add(unit);
			}
		}
	}

	/// <summary>
	/// The declared list for the units selected now. The rows of units that stay selected stay, and the list where it was
	/// scrolled to: a unit gone from a selection of sixty as the clock runs moves nothing but what stood under it. With none of them
	/// left it is another selection, shown from its top.
	/// </summary>
	private void RefillList(CGuiListBox list)
	{
		var before = new HashSet<CUnit>(_rowUnits, ReferenceEqualityComparer.Instance);
		TakeRowUnits();
		bool another = !_rowUnits.Exists(before.Contains);
		var now = new HashSet<CUnit>(_rowUnits, ReferenceEqualityComparer.Instance);
		foreach (CUnit gone in _rows.Keys.Where(unit => !now.Contains(unit)).ToList())
		{
			_rows.Remove(gone);
			_stale.Remove(gone);
		}
		ArrangeList(list);
		if (another)
		{
			list.StandAt(0, 0f);
		}
	}

	/// <summary>A unit's row, made as it comes into view, under the upgrades window where that is up among the rows.</summary>
	private static readonly int RowsMadeSection = Debug.CFrameSections.Register("unit rows made");

	private CUnitHeaderEntry? MakeRow(CUnit unit)
	{
		var started = Debug.CFrameSections.Start();
		CUnitHeaderEntry? row = MakeRowCore(unit);
		Debug.CFrameSections.Stop(RowsMadeSection, started);
		return row;
	}

	private CUnitHeaderEntry? MakeRowCore(CUnit unit)
	{
		CGameState state = _simulation.State;
		if (state.Country(unit.Owner) is not { } owner
			|| CUnitHeaderEntry.Create(_context, state, owner, unit, _player?.Tag, row: true) is not { } row)
		{
			return null;
		}
		row.Deselected += () => _pending.Add(selection => selection.Remove(unit));
		row.OnlyPressed += () => OnlyPressed(unit, row);
		row.LeaderPressed += () => LeaderWanted?.Invoke(unit);
		if (_list is not null)
		{
			_rows[unit] = row;                              // the list puts it where it belongs
			return row;
		}
		if (_window!.HasPlace(RowsPlace))
		{
			_window.AddBeside(row.Window, RowsPlace);
		}
		else
		{
			AddChild(row.Window);
		}
		if (_upgradesWindow is { } upgrades && upgrades.GetParent() == row.Window.GetParent())
		{
			row.Window.GetParent().MoveChild(row.Window, upgrades.GetIndex());
		}
		_rows[unit] = row;
		return row;
	}

	/// <summary>
	/// A row's "select this": the unit alone; with Ctrl, it and every unit under it; with Shift, the row marked, or
	/// unmarked, for when Shift is let go (selection.md, section 5.1).
	/// </summary>
	private void OnlyPressed(CUnit unit, CUnitHeaderEntry row)
	{
		if (Input.IsKeyPressed(Key.Shift))
		{
			if (!_kept.Remove(unit))
			{
				_kept.Add(unit);
			}
			row.SetKept(_kept.Contains(unit));
			return;
		}
		if (Input.IsKeyPressed(Key.Ctrl))
		{
			// The unit and every unit under it at any depth; those not selected yet are selected whatever their kind.
			var command = new List<CUnit>(unit.WithAllBelow());
			var keep = new HashSet<CUnit>(command);
			_pending.Add(selection =>
			{
				selection.RemoveWhere(selected => !keep.Contains(selected));
				foreach (CUnit below in command)
				{
					selection.Force(below);
				}
			});
			return;
		}
		_pending.Add(selection =>
		{
			selection.Clear();
			selection.Force(unit);
		});
	}

	/// <summary>A checkbox clicked: every selected unit whose flag differs is set to the box's new state.</summary>
	private void SetSupport(EUnitSupport what, bool on)
	{
		foreach (CUnit unit in _units)
		{
			if (CMultiUnitText.HasFlag(unit, what) != on)
			{
				Post(new CSetUnitSupportCommand(unit.Owner, unit.Id, what, on), unit);
			}
		}
	}

	/// <summary><c>load_multiunit</c>: a load for each selected unit, all naming the fleet found.</summary>
	private void Load()
	{
		if (CMultiUnitText.FleetFor(_simulation.State, _units) is not { } fleet)
		{
			return;
		}
		foreach (CUnit unit in _units.ToList())
		{
			Post(new CLoadUnitCommand(unit.Owner, unit.Id, fleet.Id), unit);
		}
		_boarding = fleet;
	}

	/// <summary><c>load_on_air_multiunit</c>: the same with the air unit found.</summary>
	private void LoadPlanes()
	{
		if (CMultiUnitText.PlaneFor(_simulation.State, _units) is not { } plane)
		{
			return;
		}
		foreach (CUnit unit in _units.ToList())
		{
			Post(new CLoadOnPlaneCommand(unit.Owner, unit.Id, plane.Id), unit);
		}
		_boarding = plane;
	}

	/// <summary><c>unmount_multiunit</c>: first each unit aboard a plane, then each aboard a fleet, with no test of where.</summary>
	private void Unmount()
	{
		foreach (CUnit unit in _units.ToList())
		{
			if (unit.Plane is not null)
			{
				Post(new CUnloadFromPlaneCommand(unit.Owner, unit.Id), unit);
			}
		}
		foreach (CUnit unit in _units.ToList())
		{
			if (unit.Transport is not null)
			{
				Post(new CUnloadUnitCommand(unit.Owner, unit.Id), unit);
			}
		}
	}

	/// <summary><c>mergebutton</c>: one merge of every selected unit, in selection order; nothing where an AI agent runs one.</summary>
	private void Merge()
	{
		if (_player is null || _units.Count == 0 || CUnitMerge.HasAgentAbove(_units))
		{
			return;
		}
		var ids = new List<int>();
		foreach (CUnit unit in _units)
		{
			ids.Add(unit.Id);
		}
		Post(new CMergeCommand(_units[0].Owner, ids), _units[0]);
	}

	/// <summary>A command of the player's own about one of its units, posted where it may run.</summary>
	private void Post(CCommand command, CUnit unit)
	{
		if (_player is null || unit.Owner != _player.Tag || !command.MayExecute(_simulation.State))
		{
			return;
		}
		_simulation.Post(command);
		Ordered?.Invoke();
	}
}
