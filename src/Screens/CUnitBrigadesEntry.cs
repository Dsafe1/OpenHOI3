using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Screens;

/// <summary>
/// The brigades of a selected unit: the <c>sup_subunits</c> window, a heading and a
/// list of one row each. The window is as high as its rows, up to the height the file
/// gives it - twice that for a fleet with little aboard - and makes its list as high; past that the list scrolls. See <c>docs/mechanics/unitpanel.md</c>,
/// section 6.
/// </summary>
public sealed class CUnitBrigadesEntry : CUnitPanelEntry
{
	private readonly CGuiContext _context;
	private readonly CGameState _state;
	private readonly CCountry _owner;
	private readonly CUnit _unit;
	private readonly CCountry? _player;

	private readonly CGuiTextBox? _header;
	private readonly CGuiListBox? _list;
	private readonly int _label;
	private readonly int _fileHeight;
	private int _rowHeight;
	/// <summary>The rows made; how many the list has, made or not; and what they stand for.</summary>
	private readonly List<CUnitBrigadeRow> _rows = new();
	private int _count;
	private readonly List<Sim.Construction.CConstruction> _lines = new();
	private readonly List<CSubUnit> _subUnits = new();

	/// <summary>The ribbon under the mouse where it opens the whole unit's card: brighter by a third.</summary>
	private static readonly Godot.Color RibbonLit = new(1.35f, 1.35f, 1.35f);

	/// <summary>A brigade's row was clicked.</summary>
	public event System.Action<CSubUnit>? BrigadeChosen;

	/// <summary>The left button went down on a brigade's row.</summary>
	public event System.Action<CSubUnit>? BrigadeDragStarted;

	/// <summary>The ribbon over the brigades was clicked, in an enhanced game: the whole unit's card is wanted.</summary>
	public event System.Action<CUnit>? UnitCardWanted;

	/// <summary>A brigade's upgrade button was pressed.</summary>
	public event System.Action<CUnitBrigadeRow>? UpgradeWanted;

	private CUnitBrigadesEntry(CGuiWindow window, CGuiContext context, CGameState state, CCountry owner, CCountry? player, CUnit unit)
		: base(window)
	{
		_context = context;
		_state = state;
		_owner = owner;
		_player = player;
		_unit = unit;

		_header = window.FindTextBox("header");
		_list = window.FindListBox("list");
		_label = (int)(window.FindIcon("bg_label_brigade")?.Size.Y ?? 0f);
		_fileHeight = (int)window.Size.Y;
		// Only a fleet says anything here: how its ships get in each other's way.
		Set(window.FindTextBox("positioning"), "");
		// Before the rows are made: each row answers for its own elements.
		AnswerFor(name => CBrigadeTooltips.Window(context.Localisation.Localise, state, unit, name), "positioning");
		// An enhanced game's: the ribbon opens the card of the whole unit (brigadecard.md, section 7). Its tooltip is
		// set after the entry's own answers, which would otherwise answer for it with nothing; and it brightens under
		// the mouse, as a button does, to say it may be pressed.
		if (state.Rules.Enhanced && CUnitCardText.HasCard(unit) && window.FindIcon("bg_label_brigade") is { } ribbon)
		{
			ribbon.Clicked += () => UnitCardWanted?.Invoke(unit);
			ribbon.Tooltip = () => new CTooltip { Text = context.Localisation.Localise(CUnitCardText.RibbonTip) };
			ribbon.MouseEntered += () => ribbon.Brighten(RibbonLit);
			ribbon.MouseExited += () => ribbon.Brighten(Godot.Colors.White);
		}
		Fill();
	}

	public static CUnitBrigadesEntry? Create(CGuiContext context, CGameState state, CCountry owner, CCountry? player, CUnit unit)
	{
		CGuiWindow? window = CGuiWindow.CreateEntry(context, "sup_subunits");
		return window is null ? null : new CUnitBrigadesEntry(window, context, state, owner, player, unit);
	}

	/// <summary>The cards that are up, whose brigades' rows are marked; none where nobody opens any.</summary>
	public CBrigadeCards? Cards { get; set; }

	/// <summary>The cards' count of openings and shuttings the rows were last marked for.</summary>
	private int _markedFor = -1;

	/// <summary>A card opened or shut is the player's doing and no command of the game's: looked for each frame, by one number.</summary>
	public override void Follow()
	{
		if (Cards is not { } cards || _markedFor == cards.Changes)
		{
			return;
		}
		_markedFor = cards.Changes;
		foreach (CUnitBrigadeRow row in _rows)
		{
			row.SetCardOpen(row.SubUnit is { } subUnit && cards.Has(subUnit));
		}
	}

	public override void Update()
	{
		Resized = false;
		// Filled again when the unit's brigades are no longer the rows'.
		if (!_lines.SequenceEqual(_unit.UpgradeLines) || !_subUnits.SequenceEqual(_unit.SubUnits))
		{
			Fill();
			return;
		}
		Set(_header, CUnitPanelText.BrigadesHeader(_context.Localisation.Localise, _unit));
		foreach (CUnitBrigadeRow row in _rows)
		{
			row.Update();
		}
		// The room changes as a fleet takes units aboard or puts them off.
		Resized = Resize();
	}

	/// <summary>
	/// The window as high as its label and its rows within the room it has, and its list made as high as those rows -
	/// which is what says how many the list shows before it scrolls, not the height the file gives the list.
	/// </summary>
	private bool Resize()
	{
		bool isFleet = _unit.Kind == EUnitKind.Navy;
		int room = CUnitPanelText.BrigadesRoom(_label, _fileHeight, isFleet, isFleet ? CTransportText.Rows(_unit).Count : 0);
		int height = CUnitPanelText.BrigadesListHeight(_count, _rowHeight, room);
		// The original leaves the list as it is where there is no row.
		if (_count > 0)
		{
			_list?.SetHeight(height);
		}
		return SetHeight(_label + height);
	}

	private void Fill()
	{
		Set(_header, CUnitPanelText.BrigadesHeader(_context.Localisation.Localise, _unit));
		_list?.Clear();
		_rows.Clear();
		_markedFor = -1;
		_lines.Clear();
		_lines.AddRange(_unit.UpgradeLines);
		_subUnits.Clear();
		_subUnits.AddRange(_unit.SubUnits);
		_count = 0;
		_rowHeight = 0;
		_list?.Fill(() =>
		{
			foreach (Sim.Construction.CConstruction line in _lines)
			{
				Put(() => CUnitBrigadeRow.CreateForLine(_context, _state, _owner, line));
			}
			foreach (CSubUnit subUnit in _subUnits)
			{
				Put(() => MakeRow(subUnit));
			}
		});
		Resized = Resize();
	}

	/// <summary>
	/// A row at the list's end: made now, or in a mod's declared window, once the first has told how high one is, as it comes
	/// near view - a fleet of 1960 has 274 ships, whose rows held the frame it was selected in a fifth of a second.
	/// </summary>
	private void Put(System.Func<CUnitBrigadeRow?> make)
	{
		if (_rowHeight > 0 && Window.IsDeclared)
		{
			_count++;
			_list?.AddLater(_rowHeight, () => Kept(make())?.Window);
			return;
		}
		if (Kept(make()) is { } row)
		{
			_count++;
			_list?.Add(row.Window);
			_rowHeight = (int)row.Window.Size.Y;
		}
	}

	private CUnitBrigadeRow? Kept(CUnitBrigadeRow? row)
	{
		if (row is not null)
		{
			_rows.Add(row);
			row.SetCardOpen(row.SubUnit is { } subUnit && Cards?.Has(subUnit) == true);
		}
		return row;
	}

	private CUnitBrigadeRow? MakeRow(CSubUnit subUnit)
	{
		if (CUnitBrigadeRow.Create(_context, _state, _owner, _player, subUnit) is not { } row)
		{
			return null;
		}
		row.Chosen += chosen => BrigadeChosen?.Invoke(chosen);
		row.DragStarted += dragged => BrigadeDragStarted?.Invoke(dragged);
		row.UpgradeWanted += wanted => UpgradeWanted?.Invoke(wanted);
		return row;
	}
}
