using System;
using System.Collections.Generic;
using System.Text;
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
/// An enhanced game's restructuring window, <c>openhoi_restructure_window</c>, which a mod declares: on the left what the
/// selected units hold, a line a type - or a combined arms base group, where the tick has those taken as one; in the
/// middle the template the lines are clicked into; on the right how many units of it to form, what that would do, and
/// the button that orders it. It shuts where the selection is no longer its units or they may no longer be
/// restructured. After its order has run, the units that are not of the template stay selected, and the window with
/// them where they may be restructured again. See <c>docs/mechanics/restructure.md</c>.
/// </summary>
public partial class CRestructureWindow : Control
{
	private const string CounterPrefix = "GFX_counter_";

	/// <summary>How many frames an order is waited for before the window gives it up as refused.</summary>
	private const int WaitFrames = 600;

	/// <summary>The tick, kept from one window to the next.</summary>
	private static bool s_grouped = true;

	/// <summary>
	/// Where on the screen the player last dragged the window, kept from one window to the next as the tick is; nothing
	/// until one is dragged, and the window comes up where its file puts it.
	/// </summary>
	private static Vector2? s_place;

	/// <summary>Where this window came up: one that is elsewhere as it shuts was dragged.</summary>
	private Vector2 _cameUpAt;

	/// <summary>
	/// The province last chosen to send the units formed to, and the province the units stood in: the next window
	/// brought up for units standing there comes up with it - the one for what an order left over first of all.
	/// </summary>
	private (int From, int To) _chosen;

	private CGuiContext _context = null!;
	private CSimulation _simulation = null!;
	private CCountry _player = null!;

	private CGuiWindow? _window;
	private CGuiListBox? _availableList;
	private CGuiListBox? _templateList;
	private CRestructureDesign? _design;
	private bool _dirty;
	private string _signature = "";

	private CRestructurePlan? _ordered;
	private (CSubUnit SubUnit, CUnit From)? _orderedMove;
	private long _orderedAt;
	private int _waited;

	/// <summary>The units selected on the map: the window shuts when they are no longer its own.</summary>
	public Func<IReadOnlyList<CUnit>>? Selection { get; set; }

	/// <summary>Raised to change the units selected; the map view does it and tells everyone.</summary>
	public event Action<Action<CSelection>>? SelectionChanging;

	/// <summary>Raised to have the map mark the province the units formed are to be sent to, as seen from a unit of theirs.</summary>
	public event Action<CUnit, int>? DestinationMarked;

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CGuiContext context, CSimulation simulation, CCountry player)
	{
		_context = context;
		_simulation = simulation;
		_player = player;
	}

	/// <summary>Whether the mod's files declare the window and its two kinds of line; with any missing there is no restructuring.</summary>
	public static bool IsDeclared(CGuiContext context)
	{
		return context.Types.FindWindow(CRestructureText.WindowName) is not null
			&& context.Types.FindWindow(CRestructureText.EntryName) is not null
			&& context.Types.FindWindow(CRestructureText.TemplateEntryName) is not null;
	}

	public bool IsOpen => _window is not null;

	public override void _Ready()
	{
		Name = "restructure";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
	}

	/// <summary>Brings the window up for the units, in place of any that is up.</summary>
	public void Open(IReadOnlyList<CUnit> units)
	{
		Close();
		if (!IsDeclared(_context) || CGuiWindow.Create(_context, CRestructureText.WindowName) is not { } window)
		{
			return;
		}
		_window = window;
		int chosen = units.Count > 0 && units[0].Location == _chosen.From ? _chosen.To : 0;
		_design = new CRestructureDesign(_simulation.State, _player, units, s_grouped, chosen);
		AddChild(window);
		if (s_place is { } place && !window.IsDeclared)    // a declared one remembers its place itself
		{
			window.DragTo(place);
		}
		_cameUpAt = window.GlobalPosition;
		_availableList = window.FindListBox(CRestructureText.AvailableList);
		_templateList = window.FindListBox(CRestructureText.TemplateList);
		if (window.FindButton(CRestructureText.CloseButton) is { } close)
		{
			close.Pressed += Close;
		}
		window.PutAwayBy(Close);
		if (window.TryFindButton(CRestructureText.GroupTick) is { } tick)
		{
			tick.Checked = s_grouped;
			tick.Pressed += () =>
			{
				if (_design is not null)
				{
					_design.Grouped = s_grouped = tick.Checked;
					_dirty = true;
				}
			};
		}
		Count(CRestructureText.FewerButton, button => _design?.SetCount(_design.Count - (button.LastPressCtrl ? 5 : 1)));
		Count(CRestructureText.MoreButton, button => _design?.SetCount(_design.Count + (button.LastPressCtrl ? 5 : 1)));
		Count(CRestructureText.MostButton, _ => _design?.ToMost());
		if (window.FindButton(CRestructureText.ExecuteButton) is { } execute)
		{
			execute.Pressed += Execute;
		}
		// Where the units formed go after: the two buttons step through staying and each neighbour, and the map marks the choice.
		Func<CTooltip> destinationTip = () => CRestructureText.DestinationTooltip(_context.Localisation.Localise);
		foreach ((string name, bool forward) in new[] { (CRestructureText.DestinationPrevious, false), (CRestructureText.DestinationNext, true) })
		{
			if (window.TryFindButton(name) is { } step)
			{
				step.Tooltip = destinationTip;
				step.Pressed += () =>
				{
					if (_design is null)
					{
						return;
					}
					_design.StepDestination(forward);
					_chosen = (_design.Location, _design.Destination?.Id ?? 0);
					MarkDestination();
					_dirty = true;
				};
			}
		}
		if (window.TryFindElement(CRestructureText.DestinationText) is { } destination)
		{
			destination.PassiveTooltip = destinationTip;
		}
		if (!_design.OffersDestination)
		{
			foreach (string name in CRestructureText.NotAir)
			{
				if (window.TryFindElement(name) is { } element)
				{
					element.Visible = false;
				}
			}
		}
		if (!_design.IsLand)
		{
			foreach (string name in CRestructureText.LandOnly)
			{
				if (window.TryFindElement(name) is { } element)
				{
					element.Visible = false;
				}
			}
		}
		Write();
	}

	/// <summary>Has the map mark the province chosen, as it marks where a unit is sent.</summary>
	private void MarkDestination()
	{
		if (_design is { Destination: { } province, Units.Count: > 0 })
		{
			DestinationMarked?.Invoke(_design.Units[0], province.Id);
		}
	}

	private void Count(string name, Action<CGuiButton> change)
	{
		if (_window?.FindButton(name) is { } button)
		{
			button.Pressed += () =>
			{
				change(button);
				_dirty = true;
			};
		}
	}

	public void Close()
	{
		if (_window is null)
		{
			return;
		}
		RememberPlace();
		_window.Leave();
		_window = null;
		_availableList = null;
		_templateList = null;
		_design = null;
		_ordered = null;
		_orderedMove = null;
	}

	/// <summary>A window that is not where it came up was dragged: the next comes up where it was left.</summary>
	private void RememberPlace()
	{
		if (_window is not null && _window.IsInsideTree() && _window.GlobalPosition.DistanceSquaredTo(_cameUpAt) > 0.25f)
		{
			s_place = _window.GlobalPosition;
		}
	}

	public override void _Process(double delta)
	{
		if (_window is null || _design is null)
		{
			return;
		}
		RememberPlace();
		if (_ordered is not null)
		{
			FollowOrder();
			return;
		}
		// Shut where the units are no longer the selection, or may no longer be restructured.
		IReadOnlyList<CUnit> selected = Selection?.Invoke() ?? Array.Empty<CUnit>();
		if (!SameUnits(selected, _design.Units) || !CRestructure.MayRestructure(_simulation.State, _design.Units))
		{
			Close();
			return;
		}
		if (_dirty || Signature() != _signature)
		{
			Write();
		}
	}

	private static bool SameUnits(IReadOnlyList<CUnit> selected, IReadOnlyList<CUnit> units)
	{
		if (selected.Count != units.Count)
		{
			return false;
		}
		foreach (CUnit unit in units)
		{
			bool found = false;
			foreach (CUnit other in selected)
			{
				found |= ReferenceEquals(other, unit);
			}
			if (!found)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>What the units hold, to tell when it has changed under the window: each unit's number and its brigades'.</summary>
	private string Signature()
	{
		var text = new StringBuilder();
		foreach (CUnit unit in _design!.Units)
		{
			text.Append(unit.Id).Append(':');
			foreach (CSubUnit subUnit in unit.SubUnits)
			{
				text.Append(subUnit.Id).Append(',');
			}
		}
		return text.ToString();
	}

	/// <summary>Both lists and every figure, as the window opens and whenever the template, the number or the units' brigades change.</summary>
	private void Write()
	{
		CRestructureDesign design = _design!;
		_dirty = false;
		_signature = Signature();
		design.Refresh();
		Func<string, string> localise = _context.Localisation.Localise;

		Fill(_availableList, CRestructureText.EntryName, design.Available(), CRestructureText.SelectButton,
			CRestructureText.AddTipKey, row => CRestructureText.Count(row, design.Count),
			row => !design.MayAdd(row.Slot), row => design.Add(row.Slot));
		Fill(_templateList, CRestructureText.TemplateEntryName, design.TemplateRows(), CRestructureText.RemoveButton,
			CRestructureText.RemoveTipKey, CRestructureText.Each, _ => false, row => design.Remove(row.Slot));

		CRestructurePlan? plan = design.Plan();
		Set(CRestructureText.SizeText, CRestructureText.Size(design));
		Set(CRestructureText.CombinedArmsText, CRestructureText.CombinedArms(design));
		Set(CRestructureText.UnitsText, CRestructureText.Units(design));
		Set(CRestructureText.SummaryText, CRestructureText.Summary(localise, plan));
		// The three a window may be without - an older file of a mod's: asked for with no word in the log.
		string destination = CRestructureText.Destination(localise, design);
		if (_window!.TryFindElement(CRestructureText.DestinationText) is CGuiTextBox where && where.Text != destination)
		{
			where.Text = destination;
		}
		bool nowhere = design.Destinations().Count == 0;
		foreach (string name in new[] { CRestructureText.DestinationPrevious, CRestructureText.DestinationNext })
		{
			if (_window.TryFindButton(name) is { } step && step.Disabled != nowhere)
			{
				step.Disabled = nowhere;
			}
		}
		Disable(CRestructureText.FewerButton, design.Count <= 1);
		Disable(CRestructureText.MoreButton, design.Count >= design.Most);
		Disable(CRestructureText.MostButton, design.Count >= design.Most);
		Disable(CRestructureText.ExecuteButton, plan is null);
		if (_window!.TryFindButton(CRestructureText.GroupTick) is { } tick && tick.Checked != design.Grouped)
		{
			tick.Checked = design.Grouped;
		}
	}

	private void Fill(CGuiListBox? list, string entryType, List<CRestructureRow> rows, string buttonName, string tipKey,
		Func<CRestructureRow, string> figure, Func<CRestructureRow, bool> greyed, Action<CRestructureRow> pressed)
	{
		if (list is null)
		{
			return;
		}
		Func<string, string> localise = _context.Localisation.Localise;
		list.ClearKeepingPlace();
		foreach (CRestructureRow row in rows)
		{
			if (CGuiWindow.CreateEntry(_context, entryType) is not { } entry)
			{
				break;
			}
			if (entry.FindTextBox(CRestructureText.NameText) is { } name)
			{
				name.Text = CRestructureText.Name(localise, row.Slot);
			}
			if (entry.FindTextBox(CRestructureText.CountText) is { } count)
			{
				count.Text = figure(row);
			}
			// A type with no counter of its own keeps the one the file gives, as in the lists a unit is built from.
			if (row.Shown is { } shown)
			{
				entry.TryFindIcon("counter_type")?.SetSprite(CounterPrefix + shown.Key);
			}
			entry.TryFindIcon("counter_size")?.SetFrame(1);
			entry.Publish("arms", row.GroupNumber.ToString(System.Globalization.CultureInfo.InvariantCulture));
			if (entry.FindButton(buttonName) is { } button)
			{
				// Coloured by its combined arms group, as those lists' lines are.
				if (CRestructureText.RowSprite(((CGuiButtonType)button.GuiType).Sprite, row.GroupNumber,
					sprite => _context.Sprites.Find(sprite) is not null) is { } sprite)
				{
					button.SetSprite(sprite);
				}
				button.Disabled = greyed(row);
				button.Pressed += () =>
				{
					pressed(row);
					_dirty = true;
				};
			}
			entry.SetTooltips(_ => CRestructureText.RowTooltip(localise, row, tipKey), CRestructureText.NameText,
				CRestructureText.CountText);
			list.Add(entry);
		}
	}

	private void Set(string name, string text)
	{
		if (_window?.FindTextBox(name) is { } box && box.Text != text)
		{
			box.Text = text;
		}
	}

	private void Disable(string name, bool disabled)
	{
		if (_window?.FindButton(name) is { } button && button.Disabled != disabled)
		{
			button.Disabled = disabled;
		}
	}

	/// <summary>The button: the order posted, and the window waiting until it has run.</summary>
	private void Execute()
	{
		if (_design?.Plan() is not { } plan || _design.Order() is not { } order)
		{
			return;
		}
		_orderedMove = null;
		foreach (CRestructurePlanUnit planned in plan.Units)
		{
			if (planned.Takes.Count > 0 && planned.Takes[0].Unit is { } from)
			{
				_orderedMove = (planned.Takes[0], from);
				break;
			}
		}
		_orderedAt = _simulation.Executed;
		if (!_simulation.Post(order))
		{
			return;
		}
		MarkDestination();
		_ordered = plan;
		_waited = 0;
		Disable(CRestructureText.ExecuteButton, true);
	}

	/// <summary>
	/// Once the order has run - its first brigade stands in another unit, or, where it moves none, something has run: the
	/// units that are not of the template are selected, the ones it made for what was left over with them, and the window
	/// is brought up for those where they may be restructured, and shut otherwise. With nothing outside the template the
	/// selection is left as it is. An order still not run after a while was refused, and the window is as it was.
	/// </summary>
	private void FollowOrder()
	{
		CRestructurePlan plan = _ordered!;
		bool ran = _orderedMove is { } move ? !ReferenceEquals(move.SubUnit.Unit, move.From) : _simulation.Executed != _orderedAt;
		if (!ran)
		{
			if (++_waited > WaitFrames)
			{
				_ordered = null;
				_dirty = true;
			}
			return;
		}
		var rest = new List<CUnit>();
		foreach (CUnit unit in _design!.Units)
		{
			if (!unit.IsRemoved && unit.SubUnits.Count > 0 && !plan.Kept.Contains(unit))
			{
				rest.Add(unit);
			}
		}
		foreach (CRestructurePlanUnit planned in plan.Units)
		{
			if (planned.Unit is null && !planned.IsTemplate && planned.Takes.Count > 0
				&& planned.Takes[0].Unit is { IsRemoved: false } made && !rest.Contains(made))
			{
				rest.Add(made);
			}
		}
		_ordered = null;
		if (rest.Count == 0)
		{
			Close();
			return;
		}
		SelectionChanging?.Invoke(selection =>
		{
			selection.Clear();
			foreach (CUnit unit in rest)
			{
				selection.Add(unit, unit.Owner);
			}
		});
		if (CRestructure.MayRestructure(_simulation.State, rest))
		{
			Open(rest);
		}
		else
		{
			Close();
		}
	}
}
