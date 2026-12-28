using System.Collections.Generic;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Commands;

/// <summary>
/// One change of the player's to his own order and groups of fleets or air units in the outliner. It does something in an
/// enhanced game alone, and to nothing but the list: the one that is shown, whose groups cannot be made, renamed or deleted
/// where they are headquarters. See <c>docs/mechanics/outliner.md</c>, section 10.
/// </summary>
public sealed class CArrangeOutlinerCommand : CCommand
{
	private readonly CCountryTag _country;
	private readonly EUnitKind _kind;
	private readonly EOutlinerChange _change;
	private readonly int _subject;
	private readonly string _name;
	private readonly int _group;
	private readonly int _beforeUnit;
	private readonly int _beforeGroup;
	private readonly int[]? _units;

	/// <param name="kind">Whose list: the fleets' or the air units'.</param>
	/// <param name="subject">The number of the group, which is its unit's for a headquarters; of the unit moved, where <paramref name="units"/> names none.</param>
	/// <param name="name">What a group made or renamed is called.</param>
	/// <param name="place">Where what is moved goes.</param>
	/// <param name="units">The numbers of several units moved together.</param>
	public CArrangeOutlinerCommand(CCountryTag country, EUnitKind kind, EOutlinerChange change, int subject = 0, string name = "",
		COutlinerPlace place = default, IEnumerable<int>? units = null)
	{
		_units = units is null ? null : new List<int>(units).ToArray();
		_country = country;
		_kind = kind;
		_change = change;
		_subject = subject;
		_name = name;
		_group = place.Group;
		_beforeUnit = place.BeforeUnit;
		_beforeGroup = place.BeforeGroup;
	}

	private bool Names => _change is EOutlinerChange.AddGroup or EOutlinerChange.RenameGroup;

	public override bool MayExecute(CGameState state)
	{
		if (!state.Rules.Enhanced || state.Country(_country)?.OutlinerLayout(_kind) is not { } layout
			|| Names && CleanName(_name).Length == 0)
		{
			return false;
		}
		if (_change is EOutlinerChange.MoveUnit or EOutlinerChange.OpenSection or EOutlinerChange.CloseSection
			or EOutlinerChange.ShowGroups or EOutlinerChange.ShowHeadquarters)
		{
			return true;
		}
		if (layout.ByHeadquarters)
		{
			return !Names && _change != EOutlinerChange.DeleteGroup && Commands(state.Country(_country)!);
		}
		return _change == EOutlinerChange.AddGroup || layout.Group(_subject) is not null;
	}

	/// <summary>Whether the subject is a headquarters straight above a unit of the kind.</summary>
	private bool Commands(CCountry country)
	{
		foreach (CUnit unit in country.AllUnits())
		{
			if (unit.Kind == _kind && !unit.IsRemoved && COutlinerLayout.HeadquartersOf(unit)?.Id == _subject)
			{
				return true;
			}
		}
		return false;
	}

	public override void Execute(CGameState state)
	{
		CCountry country = state.Country(_country)!;
		COutlinerLayout section = country.OutlinerLayout(_kind)!;
		if (_change is EOutlinerChange.ShowGroups or EOutlinerChange.ShowHeadquarters)
		{
			section.ByHeadquarters = _change == EOutlinerChange.ShowHeadquarters;
			return;
		}
		COutlinerLayout layout = section.Shown;
		layout.BringUpToDate(country);
		var place = new COutlinerPlace(_group, _beforeUnit, _beforeGroup);
		switch (_change)
		{
			case EOutlinerChange.AddGroup:
				layout.AddGroup(CleanName(_name));
				// Made in a closed section it would not be seen.
				section.IsOpen = true;
				break;
			case EOutlinerChange.RenameGroup:
				layout.Group(_subject)!.Name = CleanName(_name);
				break;
			case EOutlinerChange.OpenGroup:
			case EOutlinerChange.CloseGroup:
				layout.Group(_subject)!.IsOpen = _change == EOutlinerChange.OpenGroup;
				break;
			case EOutlinerChange.DeleteGroup:
				layout.RemoveGroup(_subject);
				break;
			case EOutlinerChange.MoveGroup:
				layout.MoveGroup(_subject, place);
				break;
			case EOutlinerChange.MoveUnit:
				layout.MoveUnits(_units ?? new[] { _subject }, place);
				break;
			case EOutlinerChange.SortGroupByName:
			case EOutlinerChange.SortGroupBySize:
				layout.SortGroup(_subject, country, bySize: _change == EOutlinerChange.SortGroupBySize);
				break;
			case EOutlinerChange.OpenSection:
			case EOutlinerChange.CloseSection:
				section.IsOpen = _change == EOutlinerChange.OpenSection;
				break;
		}
	}

	/// <summary>A group's name as it may be kept: a note's rules, and shorter.</summary>
	public static string CleanName(string? name) => CProductionNote.Clean(name, COutlinerGroup.MostCharacters);
}
