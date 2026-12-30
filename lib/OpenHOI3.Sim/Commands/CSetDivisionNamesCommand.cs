using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Commands;

/// <summary>
/// How the divisions of a design are named, and the number they go on with, as the player sets them in the division
/// designer. An enhanced game's alone. See <c>docs/mechanics/builders.md</c>, section 14.
/// </summary>
public sealed class CSetDivisionNamesCommand : CCommand
{
	/// <summary>In the place of a template's: the design on show belongs to none.</summary>
	public const int NoTemplate = -1;

	/// <summary>In the place of a number: the text's count is left as it is.</summary>
	public const int CountAsItIs = 0;

	private readonly CCountryTag _country;
	private readonly int _template;
	private readonly string _scheme;
	private readonly int _first;

	/// <param name="template">Which of the country's templates keeps the text, counted from nought, or <see cref="NoTemplate"/>.</param>
	/// <param name="scheme">The player's own names, as <see cref="CDivisionNames.Clean"/> leaves them; nothing for the country's.</param>
	/// <param name="first">The number the text's count goes on with, or <see cref="CountAsItIs"/>.</param>
	public CSetDivisionNamesCommand(CCountryTag country, int template, string scheme, int first)
	{
		_country = country;
		_template = template;
		_scheme = scheme;
		_first = first;
	}

	public override bool MayExecute(CGameState state)
	{
		return state.Rules.Enhanced && state.Country(_country) is { } country
			&& _template >= NoTemplate && _template < country.Templates.Count
			&& _first is >= CountAsItIs and <= CDivisionNames.MostNumber
			&& _scheme == CDivisionNames.Clean(_scheme);
	}

	public override void Execute(CGameState state)
	{
		CCountry country = state.Country(_country)!;
		if (_template != NoTemplate)
		{
			country.Templates[_template].NameScheme = _scheme;
		}
		if (_scheme.Length > 0 && _first != CountAsItIs)
		{
			CDivisionNames.SetCounter(country, _scheme, _first);
		}
	}
}
