using System;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Script;

/// <summary>
/// An enhanced game's effects on a country's units by their names - <c>remove_unit</c>, <c>convert_brigade</c> and
/// <c>upgrade_brigade</c>. A name is matched whole, case and all, as <c>remove_brigade</c> matches one, so what a player
/// has renamed is not found. <c>docs/mechanics/effects.md</c>, section 10.4.
/// </summary>
public static class CUnitEffects
{
	public static bool TryRun(CGameState state, CEffect effect, CEventScope scope)
	{
		if (effect.Keyword is not ("remove_unit" or "convert_brigade" or "upgrade_brigade"))
		{
			return false;
		}
		CCountry? country = state.Country(scope.Country);
		if (effect.Keyword == "remove_unit")
		{
			if (Unit(country, effect.Argument.Text) is { } unit)
			{
				CPendingUnitRemovals.Queue(state, unit, EUnitRemoval.Script);
			}
			return true;
		}
		if (Brigade(state, effect, country) is not var (brigade, type))
		{
			return true;
		}
		string? named = CEffects.Field(effect, "new_name")?.Text;
		if (effect.Keyword == "convert_brigade")
		{
			CBrigadeConversion.Convert(state, brigade, type, named, CEffects.Field(effect, "strength")?.Amount,
				CEffects.Field(effect, "organisation")?.Amount);
		}
		else
		{
			CBrigadeUpgrades.Start(state, brigade, type, named, CEffects.Field(effect, "progress")?.Amount ?? CFixedPoint.Zero);
		}
		return true;
	}

	/// <summary>The first unit of the country with exactly that name, in the order they were made, or null.</summary>
	public static CUnit? Unit(CCountry? country, string name)
	{
		if (country is null || name.Length == 0)
		{
			return null;
		}
		foreach (CUnit unit in country.UnitsInOrder())
		{
			if (!unit.IsRemoved && unit.Name.Equals(name, StringComparison.Ordinal))
			{
				return unit;
			}
		}
		return null;
	}

	/// <summary>
	/// The brigade a block names and the type it is to become, or null where there is no such brigade or type, or the type is
	/// of another arm: a ship becomes a ship.
	/// </summary>
	public static (CSubUnit Brigade, CSubUnitType Type)? Brigade(CGameState state, CEffect effect, CCountry? country)
	{
		return CEffects.Field(effect, "name") is { } name && CEffects.Field(effect, "type") is { } typed
			&& state.SubUnitTypes.TryGetValue(typed.Text, out CSubUnitType? type)
			&& CRemoveBrigade.First(country, name.Text) is { Unit: not null } brigade && brigade.Type.Branch == type.Branch
			? (brigade, type)
			: null;
	}
}
