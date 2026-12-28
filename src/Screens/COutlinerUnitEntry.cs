using System;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Screens;

/// <summary>
/// A unit's row in the outliner: an <c>outliner_unit_entry_bg</c> window, whose <c>outliner_standard</c> is the whole
/// row, and in it an <c>outliner_top_unit_entry</c> window with the expand button, the name, the figure and the arrow of
/// a unit on the move. A land row is indented by <c>outliner_browser_offset</c> a level. See
/// <c>docs/mechanics/outliner.md</c>, section 5.
/// </summary>
public sealed class COutlinerUnitEntry
{
	private readonly CGameState _state;
	private readonly CCountry _player;
	private readonly CUnit _unit;
	private readonly COutlinerRow _row;
	private readonly CGuiTextBox? _name;
	private readonly CGuiTextBox? _figure;
	private readonly CGuiIcon? _moving;
	private readonly CGuiButton? _expand;
	/// <summary>Whether its name is written as a land row's: in the land section, and a headquarters wherever it stands.</summary>
	private readonly bool _landName;
	private string _figureFor;
	private CGuiWindow? _selected;

	/// <summary>Raised when the row is pressed, with whether Ctrl was held.</summary>
	public event Action<bool>? Chosen;

	/// <summary>Raised when the expand button is pressed.</summary>
	public event Action? ExpandPressed;

	/// <summary>Raised as the row's button goes down: a drag of its unit may follow.</summary>
	public event Action? DragStarted;

	private COutlinerUnitEntry(CGuiContext context, CGuiWindow window, CGuiWindow unitWindow, CGameState state, CCountry player,
		COutlinerRow row, bool expanded)
	{
		Window = window;
		_state = state;
		_player = player;
		_unit = row.Unit!;
		_row = row;
		// An enhanced game's Alt and a click on the row: the unit's page (wiki.md, section 1).
		CWikiClicks.Mark(window, () => CWikiTargets.Unit(_unit.Id));
		bool headquarters = COutlinerText.IsHeadquartersRow(row);
		_landName = row.Section == EOutlinerSection.LandUnits || headquarters;
		window.AddChild(unitWindow);
		// What lies over the row's button takes none of its clicks, the expand button aside.
		unitWindow.MouseFilter = Control.MouseFilterEnum.Ignore;
		if ((row.Section == EOutlinerSection.LandUnits || COutlinerContents.InHierarchy(state))
			&& context.Types.FindPosition("outliner_browser_offset") is { } offset)
		{
			unitWindow.Position = new Vector2(offset.Position.X * row.Depth, unitWindow.Position.Y);
		}
		else if (row.GroupId > 0)
		{
			// A unit in one of the player's groups stands under it as a land unit under its headquarters does (section 10).
			unitWindow.Position = new Vector2(COutliner.Indent, unitWindow.Position.Y);
		}
		_name = unitWindow.FindTextBox("entry_text");
		_figure = unitWindow.FindTextBox("info_text");
		_moving = unitWindow.FindIcon("movment");
		_expand = unitWindow.FindButton("expand_button");
		_expand?.SetFrame(expanded ? 2 : 1);
		if (_expand is not null)
		{
			_expand.Pressed += () => ExpandPressed?.Invoke();
		}
		if (_figure is not null)
		{
			_figure.Text = COutlinerText.RowFigure(state, row, made: true);
		}
		_figureFor = Figure();
		Update();

		Func<string, CTooltip> tooltip = name => COutlinerTooltips.Unit(context.Localisation.Localise, state, _unit,
			// Its figure is no strength there, so its tooltip is the row's.
			headquarters && name == COutlinerTooltips.FigureElement ? "" : name);
		window.SetTooltips(tooltip);
		unitWindow.SetTooltips(tooltip, "entry_text", "info_text", "movment");
		if (window.FindButton("outliner_standard") is { } background)
		{
			background.Pressed += () => Chosen?.Invoke(background.LastPressCtrl);
			// Held, the row's unit is picked up for the order of battle browser (oobbrowser.md, section 6).
			background.HeldDown += () => DragStarted?.Invoke();
		}
	}

	public CGuiWindow Window { get; }

	/// <summary>
	/// The mod's picture under the text of a selected unit's row, made the first time it is selected; nothing where the mod
	/// has none (section 10).
	/// </summary>
	public void ShowSelected(CGuiContext context, bool selected)
	{
		if (_selected is null)
		{
			if (!selected || context.Types.FindWindow(COutlinerGroupText.SelectedWindow) is null
				|| CGuiWindow.CreateEntry(context, COutlinerGroupText.SelectedWindow) is not { } made)
			{
				return;
			}
			_selected = made;
			Window.AddChild(made);
			made.PassMouse();
			// Over the row's own picture, under what is written on it.
			Window.MoveChild(made, Mathf.Max(0, Window.GetChildCount() - 2));
		}
		_selected.Visible = selected;
	}

	public CUnit Unit => _unit;

	public static COutlinerUnitEntry? Create(CGuiContext context, CGameState state, CCountry player, COutlinerRow row,
		bool expanded)
	{
		CGuiWindow? window = CGuiWindow.CreateEntry(context, "outliner_unit_entry_bg");
		CGuiWindow? unitWindow = CGuiWindow.CreateEntry(context, "outliner_top_unit_entry");
		if (window is null || unitWindow is null || row.Unit is null)
		{
			window?.QueueFree();
			unitWindow?.QueueFree();
			return null;
		}
		return new COutlinerUnitEntry(context, window, unitWindow, state, player, row, expanded);
	}

	/// <summary>
	/// Each frame: the name, the figure where what it counts has changed - written plainly, the shatter's red gone - the
	/// arrow, and the expand button enabled only with subordinates to show.
	/// </summary>
	public void Update()
	{
		if (_name is not null)
		{
			_name.Text = COutlinerText.UnitName(_player, _unit, _landName);
		}
		string figure = Figure();
		if (_figure is not null && figure != _figureFor)
		{
			_figureFor = figure;
			_figure.Text = figure;
		}
		if (_moving is not null)
		{
			_moving.Visible = _unit.IsMoving;
		}
		if (_expand is not null)
		{
			_expand.Disabled = _unit.Children.Count == 0;
		}
	}

	/// <summary>The outliner's rows made again and this one kept: its figure as a row just made writes it.</summary>
	public void MadeAgain()
	{
		if (_figure is not null)
		{
			_figure.Text = COutlinerText.RowFigure(_state, _row, made: true);
		}
		_figureFor = Figure();
		Update();
	}

	private string Figure() => COutlinerText.RowFigure(_state, _row, made: false);
}
