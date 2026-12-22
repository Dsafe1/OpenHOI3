using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The quiet fronts of an enhanced game (<see cref="CQuietFront"/>): which enemy-held provinces each AI country keeps its
/// land units out of this hour. Ours. See <c>docs/mechanics/moving.md</c>, section 11.7.
/// </summary>
public static class CQuietFronts
{
	/// <summary>
	/// Every country's barred provinces worked out again, before the hour's passes: they run side by side and only read
	/// them. None for a country a person plays, nor in a faithful game.
	/// </summary>
	public static void Refresh(CGameState state)
	{
		bool any = state.Rules.Enhanced && state.QuietFronts.Count > 0;
		foreach (CCountry country in state.Countries)
		{
			HashSet<int> barred = country.UnitAi.BarredProvinces;
			barred.Clear();
			if (!any || !country.UnitAi.RunsUnits || state.Played.Contains(country.Tag) || !state.IsAtWar(country.Tag))
			{
				continue;
			}
			foreach (CQuietFront front in state.QuietFronts)
			{
				if (EnemyHeld(state, country, front) is { Count: > 0 } held
					&& CConditions.Holds(state, front.Trigger, CEventScope.Start(country.Tag))
					&& (front.UnlessDefendersBelow <= 0 || Defenders(state, country, held) >= front.UnlessDefendersBelow))
				{
					barred.UnionWith(held);
				}
			}
		}
	}

	/// <summary>Whether the country's land units are kept out of the province this hour.</summary>
	public static bool IsBarred(CCountry country, int province)
	{
		return country.UnitAi.BarredProvinces.Contains(province);
	}

	/// <summary>Whether a way there leads the unit into a province its country is kept out of.</summary>
	public static bool Bars(CGameState state, CCountry country, CUnit unit, int province, ERouteSafety safety)
	{
		HashSet<int> barred = country.UnitAi.BarredProvinces;
		if (barred.Count == 0 || !CTheatres.IsLand(unit))
		{
			return false;
		}
		return barred.Contains(province)
			|| (CRouteFinder.Find(state, country, unit, unit.Location, province, landSafety: safety) is { } way && way.Exists(barred.Contains));
	}

	/// <summary>
	/// The country's land units on their way into a barred province, or supporting an attack on one, stood down: at the
	/// start of its pass, for the hour a front falls quiet.
	/// </summary>
	public static void CallBack(CGameState state, CCountry country)
	{
		HashSet<int> barred = country.UnitAi.BarredProvinces;
		if (barred.Count == 0)
		{
			return;
		}
		foreach (CUnit unit in country.AllUnits())
		{
			if (CTheatres.IsLand(unit) && !unit.IsRetreating && unit.Path.Exists(barred.Contains))
			{
				CAiMoves.StandDown(state, country, unit, "a quiet front");
			}
		}
	}

	private static List<int> EnemyHeld(CGameState state, CCountry country, CQuietFront front)
	{
		var held = new List<int>();
		foreach (int id in front.Provinces)
		{
			if (state.Province(id).Controller is { } holder && CCountryLists.IsEnemy(state, country, holder))
			{
				held.Add(id);
			}
		}
		return held;
	}

	private static int Defenders(CGameState state, CCountry country, List<int> provinces)
	{
		int count = 0;
		foreach (int id in provinces)
		{
			foreach (CUnit unit in state.Positions.Of(id))
			{
				if (unit.Kind == EUnitKind.Division && CCountryLists.IsEnemy(state, country, unit.Owner))
				{
					count++;
				}
			}
		}
		return count;
	}
}
