using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Supply;

/// <summary>
/// What a country uses of supplies and fuel in a day in the Arcade game mode, where no network draws anything out of its
/// capital: its usage is set to nothing, all seven goods, and what each of its units uses of the two is added - what it
/// uses, not what it was given, and the fuel of a unit that burns none today with the rest. Made in the original's daily
/// rebuild of who stands where (<c>CCountry::RebuildNeighbours</c>), so at the head of the day, before any country's
/// own, and again wherever that rebuild is run for a country in the day - which then loses what the day's industry had
/// counted as used. A Normal game leaves the usage to the pass and the units' draw. Not made as a save is loaded, where
/// the original's entering makes it: the save holds the usage, and a game loaded has to play on as the game played on
/// does - the Lua's trade reads the figure between midnights. See <c>docs/mechanics/supply.md</c>, section 19.
/// </summary>
public static class CArcadeUsage
{
	/// <summary>Every country's, in turn; nothing in a Normal game.</summary>
	public static void CountDaily(CGameState state)
	{
		if (!state.GamePlay.IsArcade)
		{
			return;
		}
		foreach (CCountry country in state.Countries)
		{
			Count(state, country);
		}
	}

	/// <summary>One country's; nothing in a Normal game.</summary>
	public static void Count(CGameState state, CCountry country)
	{
		if (!state.GamePlay.IsArcade)
		{
			return;
		}
		country.Usage.Clear();
		foreach (CUnit unit in country.AllUnits())
		{
			CCountry figures = state.Country(unit.FiguresOwner) ?? country;
			long supplies = CUnitSupply.SupplyConsumption(state, figures, unit).Raw;
			if (supplies > 0)
			{
				CSupplyPass.Add(country.Usage, EGoods.Supplies, supplies);
			}
			long fuel = CUnitSupply.FuelConsumption(state, figures, unit).Raw;
			if (fuel > 0)
			{
				CSupplyPass.Add(country.Usage, EGoods.Fuel, fuel);
			}
		}
	}
}
