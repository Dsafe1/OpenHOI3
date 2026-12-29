using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Sim.Research;

/// <summary>
/// An enhanced game's unit effects a technology gives only while a condition holds for the country: the types a mod's
/// <c>common/openhoi/technology_conditions.txt</c> names under the technology, with their figures and a
/// <c>trigger</c>. A brigade of such a type holds the technology as it holds any other, brought up to it by the
/// upgrades while the condition holds and put back to nothing at its next upgrade once it does not
/// (<see cref="Units.CUpgrades"/>). See <c>docs/mechanics/research.md</c>, section 12.
/// </summary>
public static class CTechnologyConditions
{
	/// <summary>Whether the effects a technology gives its conditional types count for the country now.</summary>
	public static bool Holds(CGameState state, CCountry country, CTechnology technology)
	{
		return technology.UnitCondition is not { } condition
			|| CConditions.All(state, condition, CResearch.AllowScope(country), null);
	}

	/// <summary>Whether the technology's effects on the type hang on <see cref="CTechnology.UnitCondition"/>.</summary>
	public static bool IsConditional(CTechnology technology, string type)
	{
		return technology.ConditionalTypes.Count > 0 && technology.ConditionalTypes.Contains(type);
	}
}
