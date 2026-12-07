using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;

/// <summary>
/// <c>load</c>'s <c>voyages=TAG</c>: the game run hour by hour, and each of that country's divisions told as it is given
/// a sealift target or loses it, goes aboard and comes ashore - dated, with where it stands, the block of land it stands
/// in and its strength share - and at the end how many crossed water, how often, and which came ashore more than once.
/// It is how a division shipped out and back again is found (<c>docs/savecheck.md</c>, <c>load</c>).
/// </summary>
internal static class CVoyageLog
{
	public static void Run(CSimulation simulation, CGameState state, string tag, int hours)
	{
		if (state.Country(new CCountryTag(tag)) is not { } country)
		{
			Console.WriteLine($"voyages: no country {tag}");
			simulation.RunHours(hours);
			return;
		}
		var before = new Dictionary<int, (int Target, bool Aboard, int Location)>();
		// Whose each division was an hour ago: its nearest agent's headquarters, or why it had none.
		var hands = new Dictionary<int, string>();
		var landings = new Dictionary<int, List<string>>();
		var names = new Dictionary<int, string>();
		int given = 0;
		int taken = 0;
		foreach (CUnit unit in Divisions(country))
		{
			before[unit.Id] = (unit.SealiftTarget, unit.Transport is not null, unit.Location);
		}
		for (int hour = 0; hour < hours; hour++)
		{
			simulation.RunHours(1);
			CSupplyNetwork network = CSupplyNetworks.Refresh(state);
			foreach (CUnit unit in Divisions(country))
			{
				bool aboard = unit.Transport is not null;
				if (!before.TryGetValue(unit.Id, out var was))
				{
					before[unit.Id] = (unit.SealiftTarget, aboard, unit.Location);
					continue;
				}
				names[unit.Id] = unit.Name;
				string stamp = $"voyage {state.Date} {state.Hour}:00 {unit.Name}#{unit.Id}";
				if (was.Target != unit.SealiftTarget)
				{
					if (unit.SealiftTarget > 0)
					{
						given++;
					}
					else
					{
						taken++;
					}
					Console.WriteLine($"{stamp} at {unit.Location} ({Block(network, unit.Location)}): target {was.Target} -> {unit.SealiftTarget}" +
						$" ({Block(network, unit.SealiftTarget)}), garrison {unit.IsGarrison}");
				}
				if (!was.Aboard && aboard)
				{
					CUnitShares.Of(state, unit, out long strength, out _);
					Console.WriteLine($"{stamp} aboard at {unit.Location} ({Block(network, was.Location)}), bound {unit.SealiftTarget}, strength {strength}");
				}
				else if (was.Aboard && !aboard)
				{
					CUnitShares.Of(state, unit, out long strength, out _);
					Console.WriteLine($"{stamp} ashore at {unit.Location} ({Block(network, unit.Location)}), target {unit.SealiftTarget}, strength {strength}");
					if (!landings.TryGetValue(unit.Id, out List<string>? list))
					{
						landings[unit.Id] = list = new List<string>();
					}
					list.Add($"{state.Date} at {unit.Location}");
				}
				// Each midnight aboard: the sea it is in, that sea's attrition for its first brigade and what it has left, since a
				// passenger suffers the attrition of the sea it sails (docs/mechanics/transport.md, section 5).
				if (aboard && state.Hour == 0 && unit.SubUnits.Count > 0 && unit.Location > 0 && unit.Location < state.Provinces.Count)
				{
					OpenHOI3.Sim.Provinces.CProvince sea = state.Province(unit.Location);
					CUnitShares.Of(state, unit, out long left, out _);
					Console.WriteLine($"{stamp} aboard in {unit.Location} ({sea.Terrain?.Name ?? "no terrain"}): attrition " +
						$"{CAttrition.Of(state, sea, unit.SubUnits[0])}, strength {left}");
				}
				before[unit.Id] = (unit.SealiftTarget, aboard, unit.Location);
				// A division holding a target that changes hands - to an invasion, to no headquarters, to another theatre's
				// agent - is out of its agent's land units until that agent sorts them again.
				string whose = Hands(unit);
				if (unit.SealiftTarget > 0 && hands.TryGetValue(unit.Id, out string? was2) && was2 != whose)
				{
					Console.WriteLine($"{stamp} at {unit.Location}: its agent {was2} -> {whose}");
				}
				hands[unit.Id] = whose;
			}
		}
		Console.WriteLine($"voyages of {tag} in {hours} hours: {given} targets given, {taken} taken away, " +
			$"{landings.Count} divisions came ashore {landings.Values.Sum(list => list.Count)} times, {landings.Values.Count(list => list.Count > 1)} of them more than once");
		foreach ((int id, List<string> list) in landings.Where(pair => pair.Value.Count > 1).OrderByDescending(pair => pair.Value.Count))
		{
			Console.WriteLine($"  {names.GetValueOrDefault(id)}#{id}: {string.Join("; ", list)}");
		}
	}

	/// <summary>The headquarters of the nearest agent up a unit's chain, or why it has none: an invasion's, or no agent above.</summary>
	private static string Hands(CUnit unit)
	{
		CUnit? top = unit;
		for (CUnit? at = unit; at is not null; at = at.Parent)
		{
			if (at.Invasion is not null)
			{
				return $"none (in the invasion on {at.Name}#{at.Id})";
			}
			if (at.Agent is { } agent)
			{
				return agent.Unit?.Name ?? "an agent with no unit";
			}
			top = at;
		}
		return $"none (no agent above {top!.Name}#{top.Id}, {top.Kind})";
	}

	private static IEnumerable<CUnit> Divisions(CCountry country)
	{
		return country.AllUnits().Where(unit => unit.Kind == EUnitKind.Division && !unit.IsRemoved).ToList();
	}

	/// <summary>The block of land a province lies in, by its region group's order, or "sea" for one in no area.</summary>
	private static string Block(CSupplyNetwork network, int province)
	{
		if (province <= 0)
		{
			return "none";
		}
		return network.AreaOf(province)?.RegionGroup is { } group ? "block " + group.Order : "sea";
	}
}
