using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Modifiers;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// The officer ratio: how many of the officers a country's units call for it has. See
/// <c>docs/mechanics/organisation.md</c>, section 1.
/// </summary>
public static class COfficers
{
	/// <summary>The define the ratio is never above.</summary>
	public const string MostRatio = "MAX_OFFICERS";

	/// <summary>
	/// The officers a country's units call for: each brigade's, ship's and wing's own
	/// figure, whatever state it is in - those of a unit finished and not yet placed
	/// among them.
	/// </summary>
	public static CFixedPoint Needed(CCountry country, CGameState? state = null)
	{
		return Needed(country, LentOut(country, state));
	}

	/// <summary>The same, with the units it has lent within its faction found already (<see cref="LentOut(CCountry, CGameState?)"/>).</summary>
	private static CFixedPoint Needed(CCountry country, List<CUnit> lentOut)
	{
		CFixedPoint needed = CFixedPoint.Zero;
		foreach (CUnit unit in Counted(country, lentOut))
		{
			foreach (CSubUnit subUnit in unit.SubUnits)
			{
				needed += subUnit.Stats.Officers;
			}
		}
		foreach (CUnit unit in country.Deployments)
		{
			foreach (CSubUnit subUnit in unit.SubUnits)
			{
				needed += subUnit.Stats.Officers;
			}
		}
		return needed;
	}

	/// <summary>
	/// What it has over what is called for, and never above the define. A country whose
	/// units call for none has all it needs.
	/// </summary>
	public static CFixedPoint Ratio(CGameState state, CFixedPoint officers, CFixedPoint needed)
	{
		if (needed.Raw <= 0)
		{
			return CFixedPoint.One;
		}
		long ratio = officers.Raw * CFixedPoint.Scale / needed.Raw;
		long most = state.Defines[CManpower.MilitarySection, MostRatio].Raw;
		return new CFixedPoint(ratio > most ? most : ratio);
	}

	/// <summary>
	/// The brigades of its land units - those finished and not yet placed among them - but a reserve's while the country
	/// is not mobilised.
	/// </summary>
	public static int LandBrigadesInService(CCountry country, CGameState? state = null)
	{
		return LandBrigadesInService(country, LentOut(country, state));
	}

	private static int LandBrigadesInService(CCountry country, List<CUnit> lentOut)
	{
		int count = 0;
		foreach (CUnit unit in Counted(country, lentOut))
		{
			count += InService(country, unit);
		}
		foreach (CUnit unit in country.Deployments)
		{
			count += InService(country, unit);
		}
		return count;
	}

	/// <summary>
	/// Counts every country's need again and works out its ratio, and its land brigades in service with them. The units
	/// lent within a faction are found in one walk of every country's units for the whole pass (<see cref="CLentUnits"/>),
	/// where each member walking every other member's grew with the square of the faction: 22 ms an hour on BlackICE's
	/// 1960 save, its Allies some fifty strong (<c>docs/performance.md</c>, section 17). The sums are the same; only
	/// the walk is shared.
	/// </summary>
	public static void Update(CGameState state)
	{
		var lent = new CLentUnits(state);
		var lentOut = new List<CUnit>();
		foreach (CCountry country in state.Countries)
		{
			lent.Of(country, lentOut);
			if (state.CheckKept)
			{
				// The country's own walk of the other members' units, set beside the shared one (CGameState.CheckKept).
				List<CUnit> walked = LentOut(country, state);
				if (!walked.SequenceEqual(lentOut))
				{
					throw new InvalidOperationException($"{country.Tag}'s units lent within its faction: {lentOut.Count} found "
						+ $"in the pass's walk, {walked.Count} in its own");
				}
			}
			country.OfficersNeeded = Needed(country, lentOut);
			country.LandBrigadesInService = LandBrigadesInService(country, lentOut);
			country.OfficerRatio = Ratio(state, country.Officers, country.OfficersNeeded);
		}
	}

	/// <summary>
	/// The units a country's count takes, the original's <c>CCountry::RecountUnitTotals</c>: those in its own list that are not
	/// on loan to it, and those it has lent to another member of its own faction, which stand in that member's list - so a
	/// host counts nothing it holds on loan, and a unit lent outside the lender's faction is counted by neither. The United
	/// States, lending the Phillippine Force to the Philippines at a new game's third hour, needs 300 officers fewer until its
	/// three new armies' headquarters bring the need back; Japan, having lent 52 units to Manchukuo and Mengkukuo by July
	/// 1941, counts their 18,090 (reversing/findings/FINDINGS-liveread.md, sections 79 and 107).
	/// </summary>
	private static IEnumerable<CUnit> Counted(CCountry country, List<CUnit> lentOut)
	{
		foreach (CUnit unit in country.AllUnits())
		{
			if (unit.Lender is null)
			{
				yield return unit;
			}
		}
		foreach (CUnit unit in lentOut)
		{
			yield return unit;
		}
	}

	/// <summary>
	/// The units a country has lent to another member of its own faction, member by member in the order of the countries
	/// and each member's units in the order of its walk; none without a faction, or without the game to look in.
	/// </summary>
	private static List<CUnit> LentOut(CCountry country, CGameState? state)
	{
		var lentOut = new List<CUnit>();
		if (state is null || country.Faction.Length == 0)
		{
			return lentOut;
		}
		foreach (CCountry member in state.Countries)
		{
			if (member == country || member.Faction != country.Faction)
			{
				continue;
			}
			foreach (CUnit unit in member.AllUnits())
			{
				if (unit.Lender == country.Tag)
				{
					lentOut.Add(unit);
				}
			}
		}
		return lentOut;
	}

	private static int InService(CCountry country, CUnit unit)
	{
		if (!Theatres.CTheatres.IsLand(unit))
		{
			return 0;
		}
		int count = 0;
		foreach (CSubUnit subUnit in unit.SubUnits)
		{
			if (country.Mobilised || !subUnit.IsReserve)
			{
				count++;
			}
		}
		return count;
	}
}
