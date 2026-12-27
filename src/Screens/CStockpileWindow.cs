using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Screens;

/// <summary>
/// An enhanced game's window of the units a country has stored, <c>openhoi_stockpile_window</c>, which a mod declares: a tab
/// for each service; on the left its depots, one of which is shown, and under them the types there with how many are stored
/// of each, a press narrowing the middle list to one; in the middle the units, a press choosing one; on the right those
/// chosen, a press putting one back, and the button that deploys them in the depot's province. See
/// <c>docs/mechanics/unitstockpile.md</c>, section 10.
/// </summary>
public partial class CStockpileWindow : Control
{
	/// <summary>Where on the screen the player last dragged the window, kept from one window to the next.</summary>
	private static Vector2? s_place;

	private CGuiContext _context = null!;
	private CSimulation _simulation = null!;
	private CCountry _player = null!;
	private CStockpileDesign _design = null!;

	private CGuiWindow? _window;
	private Vector2 _cameUpAt;
	private bool _dirty;
	private string _signature = "";

	/// <summary>Raised when the window is about to come up, for the screens it does not stand beside to shut.</summary>
	public event Action? Opening;

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CGuiContext context, CSimulation simulation, CCountry player)
	{
		_context = context;
		_simulation = simulation;
		_player = player;
		_design = new CStockpileDesign(context.Localisation.Localise, simulation.State, player);
	}

	/// <summary>Whether the mod's files declare the window, its four kinds of line and its button; with any missing there is none of it.</summary>
	public static bool IsDeclared(CGuiContext context)
	{
		foreach (string name in new[]
		{
			CStockpileText.WindowName, CStockpileText.DepotEntryName, CStockpileText.CategoryEntryName, CStockpileText.UnitEntryName, CStockpileText.ChosenEntryName,
			CStockpileText.ButtonWindowName,
		})
		{
			if (context.Types.FindWindow(name) is null)
			{
				return false;
			}
		}
		return true;
	}

	public bool IsOpen => _window is not null;

	public override void _Ready()
	{
		Name = "stockpile";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
	}

	public void Toggle()
	{
		if (IsOpen)
		{
			Close();
		}
		else
		{
			Open();
		}
	}

	public void Open()
	{
		if (IsOpen)
		{
			return;
		}
		Opening?.Invoke();
		if (CGuiWindow.Create(_context, CStockpileText.WindowName) is not { } window)
		{
			return;
		}
		_window = window;
		AddChild(window);
		if (s_place is { } place)
		{
			window.DragTo(place);
		}
		_cameUpAt = window.GlobalPosition;
		if (window.FindButton(CStockpileText.CloseButton) is { } close)
		{
			close.Pressed += Close;
		}
		foreach ((EUnitKind kind, string name, _, _) in CStockpileText.Tabs)
		{
			if (window.FindButton(name) is { } tab)
			{
				tab.Pressed += () =>
				{
					_design.Kind = kind;
					_dirty = true;
				};
			}
		}
		Func<string, string> localise = _context.Localisation.Localise;
		if (window.FindButton(CStockpileText.DivisionTick) is { } tick)
		{
			tick.Tooltip = () => CStockpileText.DivisionTooltip(localise, _design);
			tick.Pressed += () =>
			{
				_design.WantsDivision = tick.Checked;
				_dirty = true;
			};
		}
		if (window.TryFindElement(CStockpileText.DivisionLabel) is { } label)
		{
			label.PassiveTooltip = () => CStockpileText.DivisionTooltip(localise, _design);
		}
		if (window.FindButton(CStockpileText.DeployButton) is { } deploy)
		{
			deploy.Tooltip = () => CStockpileText.DeployTooltip(localise, _simulation.State, _design);
			deploy.Pressed += Deploy;
		}
		Write();
	}

	public void Close()
	{
		if (_window is null)
		{
			return;
		}
		RememberPlace();
		_window.QueueFree();
		_window = null;
	}

	private void RememberPlace()
	{
		if (_window is not null && _window.IsInsideTree() && _window.GlobalPosition.DistanceSquaredTo(_cameUpAt) > 0.25f)
		{
			s_place = _window.GlobalPosition;
		}
	}

	public override void _Process(double delta)
	{
		if (_window is null)
		{
			return;
		}
		RememberPlace();
		if (_dirty || _design.Signature() != _signature)
		{
			Write();
		}
	}

	/// <summary>The four lists and all that goes with them, as the window opens and whenever a press or the game changes them.</summary>
	private void Write()
	{
		CGuiWindow window = _window!;
		Func<string, string> localise = _context.Localisation.Localise;
		_dirty = false;
		_signature = _design.Signature();
		foreach ((EUnitKind kind, string name, string mark, string key) in CStockpileText.Tabs)
		{
			window.FindButton(name)?.SetText(CStockpileText.Tab(localise, key, _design.Count(kind)));
			Show(mark, kind == _design.Kind);
		}

		int shown = _design.Depot;
		List<int> depots = _design.Depots();
		if (window.FindListBox(CStockpileText.DepotList) is { } list)
		{
			list.ClearKeepingPlace();
			foreach (int depot in depots)
			{
				if (CGuiWindow.CreateEntry(_context, CStockpileText.DepotEntryName) is not { } entry)
				{
					break;
				}
				Dress(entry, null, CStockpileText.Depot(localise, _simulation.State, depot, _design.CountIn(depot)), () => _design.Depot = depot);
				if (entry.TryFindElement(CStockpileText.CategoryMark) is { } mark)
				{
					mark.Visible = depot == shown;
				}
				string tip = CUnitDepots.MayUse(_simulation.State, _player, depot, CUnitDepots.Service(_design.Kind))
					? CStockpileText.DepotTipKey : CStockpileText.NoDepotTipKey;
				entry.SetTooltips(_ => new Interface.Tooltips.CTooltip { Text = localise(tip) }, CStockpileText.NameText);
				list.Add(entry);
			}
		}
		SetText(CStockpileText.LossText, CStockpileText.Loss(localise, _player));

		if (window.FindListBox(CStockpileText.CategoryList) is { } categories)
		{
			categories.ClearKeepingPlace();
			foreach ((CSubUnitType type, int count) in _design.Categories())
			{
				if (CGuiWindow.CreateEntry(_context, CStockpileText.CategoryEntryName) is not { } entry)
				{
					break;
				}
				Dress(entry, type, CStockpileText.Category(localise, type, count), () => _design.Choose(type));
				if (entry.TryFindElement(CStockpileText.CategoryMark) is { } mark)
				{
					mark.Visible = _design.Category == type;
				}
				entry.SetTooltips(_ => new Interface.Tooltips.CTooltip { Text = localise(CStockpileText.CategoryTipKey) }, CStockpileText.NameText);
				categories.Add(entry);
			}
		}
		FillUnits(CStockpileText.UnitList, CStockpileText.UnitEntryName, _design.Available(), CStockpileText.AddTipKey, _design.Add);
		FillUnits(CStockpileText.ChosenList, CStockpileText.ChosenEntryName, _design.Chosen(), CStockpileText.RemoveTipKey, _design.Remove);

		SetText(CStockpileText.EmptyText, depots.Count == 0 ? localise(CStockpileSendButton.NoDepotKey)
			: _design.CountIn(shown) == 0 ? localise(CStockpileText.EmptyKey) : "");
		SetText(CStockpileText.ChosenCount, CStockpileText.Chosen(_design));
		bool land = _design.Kind == EUnitKind.Division;
		Show(CStockpileText.DivisionTick, land);
		Show(CStockpileText.DivisionLabel, land);
		if (window.FindButton(CStockpileText.DivisionTick) is { } tick)
		{
			tick.Disabled = !_design.MayFormDivision;
			tick.Checked = _design.AsDivision;
		}
		if (window.FindButton(CStockpileText.DeployButton) is { } deploy)
		{
			deploy.Disabled = !_design.MayDeploy;
		}
	}

	private void FillUnits(string listName, string entryType, List<CUnit> units, string pressKey, Action<CUnit> pressed)
	{
		if (_window!.FindListBox(listName) is not { } list)
		{
			return;
		}
		list.ClearKeepingPlace();
		foreach (CUnit unit in units)
		{
			if (CGuiWindow.CreateEntry(_context, entryType) is not { } entry)
			{
				break;
			}
			CSubUnit brigade = unit.SubUnits[0];
			Dress(entry, brigade.Type, CStockpileText.Name(brigade), () => pressed(unit));
			if (entry.TryFindElement(CStockpileText.StrengthText) is CGuiTextBox strength)
			{
				strength.Text = CStockpileText.Strength(brigade);
			}
			entry.SetTooltips(_ => CStockpileText.Unit(_context.Localisation.Localise, _context.Localisation.Find, _simulation.State, _player,
				brigade, pressKey), CStockpileText.NameText, CStockpileText.StrengthText);
			list.Add(entry);
		}
	}

	/// <summary>What every line has: its text and what a press on it does, and all but a depot's a counter.</summary>
	private void Dress(CGuiWindow entry, CSubUnitType? type, string text, Action pressed)
	{
		if (entry.FindTextBox(CStockpileText.NameText) is { } name)
		{
			name.Text = text;
		}
		if (type is not null)
		{
			entry.TryFindIcon("counter_type")?.SetSprite(CCounterText.ListSprite + type.Key);
			entry.TryFindIcon("counter_size")?.SetFrame(1);
		}
		if (entry.FindButton(CStockpileText.SelectButton) is { } button)
		{
			button.Pressed += () =>
			{
				pressed();
				_dirty = true;
			};
		}
	}

	private void Show(string name, bool shown)
	{
		if (_window?.TryFindElement(name) is { } element)
		{
			element.Visible = shown;
		}
	}

	private void SetText(string name, string text)
	{
		if (_window?.TryFindElement(name) is CGuiTextBox box && box.Text != text)
		{
			box.Text = text;
		}
	}

	private void Deploy()
	{
		// The window stays: what has left the depot leaves its lists as the order runs.
		if (_design.Order() is { } order && order.MayExecute(_simulation.State))
		{
			_simulation.Post(order);
		}
	}
}
