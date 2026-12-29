using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Sim.Script;

/// <summary>
/// The conditions whose key is a name rather than a keyword - a government position, a building,
/// a technology, a unit type, a law group: <c>docs/mechanics/triggers.md</c>, sections 5 and 7.
/// </summary>
public static class CNamedConditions
{
	public static bool Holds(CGameState state, CTrigger trigger, CEventScope scope)
	{
		long wanted = CConditions.WholeOf(trigger.Argument.Amount);
		// The scope's country looked up only by the names that read it: a building's is asked of every province of a
		// country in an any_owned_province walk (docs/performance.md, section 29).
		switch (trigger.Kind)
		{
			case ETriggerKind.GovernmentPosition:
				return state.Country(scope.Country) is { } governed
					&& governed.Government.TryGetValue(trigger.Key, out CMinister? holder)
					&& (trigger.Argument.IsMinisterType
						? holder.TypeIn(trigger.Key)?.Name.Equals(trigger.Argument.Text, StringComparison.Ordinal) == true
						: holder.Id == wanted);
			case ETriggerKind.Building:
				return Built(state, CConditions.Here(state, scope), trigger.Key) >= wanted;
			case ETriggerKind.Technology:
				return (state.Country(scope.Country)?.TechnologyLevels.GetValueOrDefault(trigger.Key) ?? 0) >= wanted;
			case ETriggerKind.UnitType:
				// The type is compared with each brigade's own copy of it, which is never the same.
				return 0 >= wanted;
			case ETriggerKind.LawGroup:
				return state.Country(scope.Country) is { } country && country.Laws.TryGetValue(trigger.Key, out CLaw? law)
					&& law.Name.Equals(trigger.Argument.Text, StringComparison.Ordinal);
			default:
				throw new InvalidOperationException($"'{trigger.Key}' is no name a condition answers");
		}
	}

	/// <summary>The level of the building built in the province, in whole levels; nought for a name no building has.</summary>
	public static long Built(CGameState state, CProvince province, string key)
	{
		// The first building of that key, found by key where every ask walked the buildings comparing (CGameState.BuildingsByKey).
		CBuilding? found = state.BuildingsByKey.GetValueOrDefault(key);
		if (state.CheckKept && !ReferenceEquals(found, Walked(state, key)))
		{
			throw new InvalidOperationException($"the building of key '{key}' found by key is not the walk's");
		}
		return found is not null ? CConditions.WholeOf(province.BuildingMaxLevel(found)) : 0;
	}

	/// <summary>The first building of the key as written, by a walk of them all: what the buildings by key stand for.</summary>
	private static CBuilding? Walked(CGameState state, string key)
	{
		foreach (CBuilding building in state.Buildings)
		{
			if (building.Key.Equals(key, StringComparison.Ordinal))
			{
				return building;
			}
		}
		return null;
	}
}
