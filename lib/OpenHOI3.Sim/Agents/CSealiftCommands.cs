using System.Collections.Generic;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The choice <c>front_sectors</c>: a division the sealift means for other land than its corps is given to one that is there or
/// goes there, before it sails, and where there is none a corps is made for those that go together. Ours; the original leaves
/// one with a target alone until it has landed. See <c>docs/mechanics/sectors.md</c>, section 6.4.
/// </summary>
public static class CSealiftCommands
{
	/// <summary>The divisions a corps takes.</summary>
	private const int Room = 5;

	/// <summary>The divisions bound for one block of land without a corps that one is made for.</summary>
	private const int WorthACorps = 2;

	public static void Arrange(CGameState state, CCountry country, CAgent agent)
	{
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		var corps = new List<CUnit>();
		var leaving = new List<(CUnit Division, int Land)>();
		foreach (CUnit unit in agent.Land)
		{
			if (unit.IsRemoved)
			{
				continue;
			}
			if (unit.Kind == EUnitKind.Corps)
			{
				corps.Add(unit);
			}
			// One already aboard, or waiting for a drop, is left until it is down.
			else if (unit.Kind == EUnitKind.Division && unit.SealiftTarget > 0 && unit.Transport is null && unit.Staging <= 0 && !unit.IsFighting
				&& !unit.IsRetreating && !CAgentUnits.IsGarrison(unit) && Land(unit) is >= 0 and var land
				&& land != LandOf(CAgentUnits.DestinationOrPlace(unit)) && !(unit.Parent is { Kind: EUnitKind.Corps } own && IsBoundFor(own, land)))
			{
				leaving.Add((unit, land));
			}
		}
		corps.Sort((a, b) => a.Id.CompareTo(b.Id));
		leaving.Sort((a, b) => a.Division.Id.CompareTo(b.Division.Id));
		var without = new SortedDictionary<int, List<CUnit>>();
		foreach ((CUnit division, int land) in leaving)
		{
			CUnit? best = null;
			long least = long.MaxValue;
			foreach (CUnit command in corps)
			{
				if (Divisions(command).Count + command.Promised < Room && IsBoundFor(command, land)
					&& CMapDistance.Between(state.Province(division.SealiftTarget), state.Province(PlaceOf(command, land)), state.MapWidth) is var way
					&& way < least)
				{
					least = way;
					best = command;
				}
			}
			if (best is not null)
			{
				CCommandLadder.Put(state, country, division, best, "to the corps it sails to");
				continue;
			}
			if (!without.TryGetValue(land, out List<CUnit>? together))
			{
				without[land] = together = new List<CUnit>();
			}
			together.Add(division);
		}
		if (CNamedTypes.Find(state, ENamedType.HqBrigade) is not { } hq)
		{
			return;
		}
		foreach (List<CUnit> together in without.Values)
		{
			// Made over the first; the others find it the next day.
			if (together.Count >= WorthACorps && country.Manpower.Raw >= hq.Stats[CSubUnitStats.BuildCostManpower].Raw)
			{
				state.AttachTrace?.Invoke(together[0], together[0], "a new corps that sails");
				state.Outbox.Add(new CCreateHigherCommand(state, country.Tag, together[0].Id));
			}
		}

		int LandOf(int province) => network.AreaOf(province)?.RegionGroup?.Order ?? -1;

		int Land(CUnit division) => LandOf(Bound(division));

		bool IsBoundFor(CUnit command, int land)
		{
			List<CUnit> divisions = Divisions(command);
			return 2 * divisions.FindAll(division => Land(division) == land).Count > divisions.Count;
		}

		int PlaceOf(CUnit command, int land) => Bound(Divisions(command).Find(division => Land(division) == land)!);
	}

	private static int Bound(CUnit division)
	{
		return division.SealiftTarget > 0 ? division.SealiftTarget : CAgentUnits.DestinationOrPlace(division);
	}

	private static List<CUnit> Divisions(CUnit corps)
	{
		return corps.Children.FindAll(child => child.Kind == EUnitKind.Division && !child.IsRemoved);
	}
}
