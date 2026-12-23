using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Commands;

/// <summary>
/// A country writing its note on a unit line of its build queue over again, an enhanced game's own: every unit the line
/// still delivers bears the new one. See <c>docs/mechanics/buildqueue.md</c>, section 10.
/// </summary>
public sealed class CSetProductionNoteCommand : CCommand
{
	private readonly CCountryTag _country;
	private readonly int _construction;
	private readonly string _note;

	public CSetProductionNoteCommand(CCountryTag country, int construction, string note)
	{
		_country = country;
		_construction = construction;
		_note = note;
	}

	/// <summary>A line delivered or cancelled meanwhile takes no note, and neither does a building's or a convoy's.</summary>
	public override bool MayExecute(CGameState state)
	{
		return Line(state) is { IsUnit: true };
	}

	public override void Execute(CGameState state)
	{
		Line(state)!.Note = CProductionNote.Clean(_note);
	}

	private CConstruction? Line(CGameState state)
	{
		return state.Country(_country)?.Constructions.Find(construction => construction.Id == _construction);
	}
}
