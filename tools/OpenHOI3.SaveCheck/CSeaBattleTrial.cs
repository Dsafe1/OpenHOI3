using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

/// <summary>
/// Fights one battle at sea with an install's own fleets and says how it went:
///
///   OpenHOI3.SaveCheck seabattle &lt;install folder&gt; [attacker tag] [defender tag] [seed] [sea=ID or TERRAIN]
///       [enhanced] [without=FIX ...]
///
/// It is a trial and not a check: no savegame has a battle at sea in it to set this
/// against. The two countries are put at war if they are not, the strongest fleet of
/// each is put in the sea province the first one's port opens onto, the first country is
/// played by a person - an idle fleet of anybody else's starts no battle - and the hours
/// are let go by until the battle is over. With no tags it is Germany against the United
/// Kingdom. <c>sea=</c> names the sea instead, by a province's number or by a terrain, the
/// first sea province of it. The sea's terrain and the game's rules are said, and after the
/// first round what the hour made of each ship. <c>enhanced</c> and <c>without=</c> change the
/// rules it is fought by (<c>CToolRules</c>). See <c>docs/mechanics/navalcombat.md</c>.
/// </summary>
public static class CSeaBattleTrial
{
	private const int MostHours = 24 * 30;
	private const string SeaSwitch = "sea=";

	public static int Run(string[] args)
	{
		if (args.Length < 2)
		{
			Console.Error.WriteLine("usage: OpenHOI3.SaveCheck seabattle <install folder> [attacker tag] [defender tag] [seed] [sea=ID or TERRAIN] [enhanced] [without=FIX ...]");
			return 2;
		}
		string? where = args.LastOrDefault(argument => argument.StartsWith(SeaSwitch, StringComparison.Ordinal))?[SeaSwitch.Length..];
		// enhanced and without=NAME: the battle fought by other rules than the folders' (CToolRules).
		string[] rules = args.Where(argument => argument == CToolRules.EnhancedSwitch
			|| argument.StartsWith(CToolRules.WithoutSwitch, StringComparison.Ordinal)).ToArray();
		args = args.Where(argument => !argument.StartsWith(SeaSwitch, StringComparison.Ordinal) && !rules.Contains(argument)).ToArray();
		var warnings = new List<string>();
		CDirectorySettings directories = CToolDirectories.At(args[1]);
		CLocalisation localisation = CLocalisation.Load(directories, warn: warnings.Add);
		CCountries countries = CCountries.Load(directories, localisation, warnings.Add);
		CMap map = CMap.Load(directories, warnings.Add);
		CGameState state = CGameStateLoader.LoadStart(directories, map, localisation, countries, warnings.Add);
		CToolRules.Apply(state, rules);
		var simulation = new CSimulation(state);

		var attackerTag = new CCountryTag(args.Length > 2 ? args[2].ToUpperInvariant() : "GER");
		var defenderTag = new CCountryTag(args.Length > 3 ? args[3].ToUpperInvariant() : "ENG");
		if (args.Length > 4 && uint.TryParse(args[4], out uint seed))
		{
			state.Seed = seed;
		}
		if (state.Country(attackerTag) is not { } attackers || state.Country(defenderTag) is not { } defenders)
		{
			Console.Error.WriteLine($"no such country: {attackerTag} or {defenderTag}");
			return 2;
		}
		if (!CMovementRules.IsEnemy(state, attackerTag, defenderTag))
		{
			simulation.Post(new CStartWarCommand(attackerTag, defenderTag));
			simulation.Pump();
			Console.WriteLine($"{attackers.Name} and {defenders.Name} were at peace and are now at war.");
		}
		state.Played.Add(attackerTag);

		if (Strongest(attackers) is not { } ours || Strongest(defenders) is not { } theirs)
		{
			Console.WriteLine("One of the two has no fleet that can fight.");
			return 1;
		}
		CProvince here = state.Province(ours.Location);
		CProvince? sea;
		if (where is null)
		{
			sea = CMovementRules.SeaEnd(state, here);
			if (sea is null)
			{
				Console.WriteLine($"{ours.Name} lies in {here.Name}, which no sea is reached from.");
				return 1;
			}
		}
		else
		{
			sea = int.TryParse(where, out int id)
				? state.Provinces.FirstOrDefault(province => province.Id == id && province.IsSea)
				: state.Provinces.FirstOrDefault(province => province.IsSea
					&& string.Equals(province.Terrain?.Name, where, StringComparison.OrdinalIgnoreCase));
			if (sea is null)
			{
				Console.WriteLine($"{SeaSwitch}{where}: no sea province of that number or terrain. The seas' terrains: "
					+ string.Join(", ", state.Provinces.Where(province => province.IsSea && province.Terrain is not null)
						.Select(province => province.Terrain!.Name).Distinct().OrderBy(name => name, StringComparer.Ordinal)));
				return 1;
			}
		}
		// The trial's own doing: both fleets are simply put there.
		Put(state, ours, sea.Id);
		Put(state, theirs, sea.Id);
		Console.WriteLine($"{state.Date} {state.Hour}:00  {Describe(ours)} and {Describe(theirs)} are put in {sea.Name} ({sea.Id}).");
		Console.WriteLine($"    the sea's terrain: {sea.Terrain?.Name ?? "none"}; the rules: "
			+ (state.Rules.Text.Length == 0 ? "the original's" : state.Rules.Text));

		CCombat? combat = null;
		int sightedAfter = 0;
		for (int hour = 1; hour <= MostHours; hour++)
		{
			simulation.RunHours(1);
			CCombat? now = CCombats.In(state, sea.Id, ECombatKind.Naval);
			if (combat is null && now is not null)
			{
				combat = now;
				sightedAfter = hour;
				Console.WriteLine($"{state.Date} {state.Hour}:00  sighted after {hour} hours; the battle begins. Positioning "
					+ $"{now.Attacker.Positioning} against {now.Defender.Positioning}.");
				Console.WriteLine("    " + Distances(ours));
				Console.WriteLine("    " + Distances(theirs));
			}
			if (combat is not null && now is not null && (now.Duration is 1 or 2 or 4 || now.Duration % 12 == 0))
			{
				Console.WriteLine($"{state.Date} {state.Hour}:00  round {now.Duration}"
					+ (CWeatherIsNight(state, sea) ? " (night)" : "") + $": {Describe(ours)}"
					+ (ours.Disengage > 0 ? $", breaking away {ours.Disengage}" : "") + $"; {Describe(theirs)}"
					+ (theirs.Disengage > 0 ? $", breaking away {theirs.Disengage}" : "")
					+ $"; in reach {InReach(state, now.Attacker, now.Defender)} and {InReach(state, now.Defender, now.Attacker)}");
			}
			if (combat is not null && now is not null && now.Duration == 1)
			{
				foreach (string line in WhatTheHourMade("attacking", now.Attacker).Concat(WhatTheHourMade("defending", now.Defender)))
				{
					Console.WriteLine("    " + line);
				}
			}
			if (combat is not null && now is null)
			{
				Console.WriteLine($"{state.Date} {state.Hour}:00  the battle is over after {combat.Duration} hours: "
					+ (combat.IsConcluded ? (combat.AttackerLost ? "the attacker gave way" : "the defender gave way") : "both broke off")
					+ $". Sunk: {Names(combat.Attacker.Sunk)} and {Names(combat.Defender.Sunk)}.");
				Console.WriteLine("    " + After(state, ours));
				Console.WriteLine("    " + After(state, theirs));
				Console.WriteLine("Their leaders now:");
				foreach (string line in CLeaderGainText.Lines(ours).Concat(CLeaderGainText.Lines(theirs)))
				{
					Console.WriteLine(line);
				}
				return 0;
			}
		}
		Console.WriteLine(combat is null
			? $"Nothing was sighted in {MostHours} hours."
			: $"The battle was still being fought after {MostHours} hours (sighted after {sightedAfter}).");
		if (combat is null)
		{
			// Why not, as far as the fleets say it: where each now is, and the submarines that start nothing against screens.
			Console.WriteLine($"    {ours.Name}: in {state.Province(ours.Location).Name}, {CShipCensus.Of(ours).Submarines} submarines, "
				+ $"order {ours.Order}; {theirs.Name}: in {state.Province(theirs.Location).Name}, {CShipCensus.Of(theirs).Screens} screens");
		}
		return 0;
	}

	private static bool CWeatherIsNight(CGameState state, CProvince province)
	{
		return OpenHOI3.Sim.Weather.CDaylight.IsNight(state, province);
	}

	/// <summary>The fleet of a country with the most sea attack in it.</summary>
	private static CUnit? Strongest(CCountry country)
	{
		CUnit? best = null;
		long most = 0;
		foreach (CUnit unit in country.AllUnits())
		{
			if (unit.Kind != EUnitKind.Navy || unit.Location <= 0)
			{
				continue;
			}
			long attack = unit.SubUnits.Sum(ship => ship.Stats[CNavalFire.SeaAttack].Raw);
			if (attack > most)
			{
				most = attack;
				best = unit;
			}
		}
		return best;
	}

	private static void Put(CGameState state, CUnit fleet, int province)
	{
		state.Positions.Move(fleet, fleet.Location, province);
		fleet.Location = province;
		fleet.Path.Clear();
	}

	private static int InReach(CGameState state, CCombatSide side, CCombatSide other)
	{
		int count = 0;
		foreach (CUnit fleet in side.Units)
		{
			foreach (CSubUnit ship in fleet.SubUnits)
			{
				long reach = CNavalTargets.ReachNow(state, ship);
				if (other.Units.Any(unit => unit.SubUnits.Any(target => target.Distance.Raw + ship.Distance.Raw <= reach)))
				{
					count++;
				}
			}
		}
		return count;
	}

	/// <summary>
	/// What the hour made of a side's ships: each one's attack and the things noted on it, attack and defence, ships
	/// that came out alike on one line.
	/// </summary>
	private static IEnumerable<string> WhatTheHourMade(string role, CCombatSide side)
	{
		return side.Units.SelectMany(fleet => fleet.SubUnits)
			.Select(ship => $"{ship.Type.Key}: attack x {ship.CombatAttack}"
				+ (ship.CombatModifiers.Count == 0
					? ""
					: " (" + string.Join(", ", ship.CombatModifiers.Select(noted => $"{noted.Kind} {noted.Attack}/{noted.Defence}")) + ")"))
			.GroupBy(line => line)
			.Select(group => $"{role}: " + (group.Count() > 1 ? group.Count() + " x " : "") + group.Key);
	}

	private static string Describe(CUnit fleet)
	{
		return $"{fleet.Name} ({fleet.Owner}, {fleet.SubUnits.Count} ships, strength {CUnitTotals.Strength(fleet)}, "
			+ $"organisation {CUnitTotals.AverageOrganisation(fleet)})";
	}

	private static string Distances(CUnit fleet)
	{
		return fleet.Name + ": " + string.Join(", ",
			fleet.SubUnits.Select(ship => $"{ship.Type.Key} at {ship.Distance} (reach {new CFixedPoint(CNavalBattle.Reach(ship))})"));
	}

	private static string Names(List<CSubUnit> ships)
	{
		return ships.Count == 0 ? "nothing" : string.Join(", ", ships.Select(ship => ship.ToString()));
	}

	private static string After(CGameState state, CUnit fleet)
	{
		if (fleet.IsRemoved)
		{
			return $"{fleet.Name}: removed from the game";
		}
		return Describe(fleet) + (fleet.IsRetreating && fleet.IsMoving
			? $", falling back to {state.Province(fleet.Path[^1]).Name}"
			: $", in {state.Province(fleet.Location).Name}, {fleet.EngageWait} hours before it will start another");
	}
}
