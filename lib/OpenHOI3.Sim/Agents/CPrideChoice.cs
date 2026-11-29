using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The pride of the fleet a country the AI runs names, at its hour: none while any of its ships is one already - the walk
/// stops at the first it meets - and otherwise the ship of a type that may be one with the greatest hull and technology
/// levels held, in single precision, above nought and the first of equals, walking the country's fleets in their order
/// and each fleet's ships. The original's <c>CEU3AI_ChoosePride</c>. See <c>docs/mechanics/brigadecard.md</c>, section 4.1.
/// </summary>
public static class CPrideChoice
{
	public static void Choose(CGameState state, CCountry country)
	{
		CSubUnit? best = null;
		float bestScore = 0f;
		foreach (CUnit unit in country.UnitsInOrder())
		{
			if (unit.Kind != EUnitKind.Navy)
			{
				continue;
			}
			foreach (CSubUnit ship in unit.SubUnits)
			{
				if (ship.IsPride)
				{
					return;
				}
				if (!ship.Type.Flag(CPride.CanBePride))
				{
					continue;
				}
				float score = Score(ship);
				if (score > bestScore)
				{
					bestScore = score;
					best = ship;
				}
			}
		}
		if (best is not null)
		{
			state.Outbox.Add(new CMakePrideCommand(country.Tag, best.Id));
		}
	}

	/// <summary>Its hull, through a whole figure and back as the original takes it, and its technology levels held.</summary>
	private static float Score(CSubUnit ship)
	{
		float hull = (float)((double)(float)((double)(float)ship.Stats[CNavalBattle.Hull].Raw / 1000.0) * 1000.0);
		return (float)((double)hull + (float)CUnitSupply.LevelsHeld(ship));
	}
}
