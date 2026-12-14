using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agreements;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Revolts;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

/// <summary>
/// A trial, not a check: no reference save has a rising in it. On a new game the occupier is put at war
/// with the occupied and given ten of its provinces away from the capital; then a rising of the roll's three
/// brigades is made in the first province it holds of the occupied's, and another in its own land where nobody stands; and
/// the days are run, telling each faction's armies and land, and every rising the roll makes:
///
///   OpenHOI3.SaveCheck rebels &lt;install folder&gt; [occupier] [occupied] [days] [seed] [peace] [at=ID] [norising] [airtrace=TEXT]
///       [enhanced] [without=FIX ...]
///
/// Germany and Poland for thirty days with nothing given. With <c>peace</c> there is no war and no occupied land:
/// the one rising in the country's own land, which a country at peace has to put down. Each day told also says, for
/// every province the rebels hold, how many of the country's land units stand beside it and how many are bound for
/// it. <c>at=</c> makes the rising in the country's own land in that province; <c>norising</c> makes none, the control.
/// At the end, every change of base the occupier's air units were given and how often each changed agent;
/// <c>airtrace=</c> writes the occupier's AI trace lines holding the text. <c>enhanced</c> plays it by an enhanced game's
/// rules, every fix on but those <c>without=</c> names. See <c>docs/mechanics/rebels.md</c>.
/// </summary>
internal static class CRebelsTrial
{
	/// <summary>How many of the occupied's provinces the occupier is given.</summary>
	private const int Held = 10;

	public static int Run(string[] args)
	{
		if (args.Length < 2)
		{
			Console.Error.WriteLine("usage: OpenHOI3.SaveCheck rebels <install folder> [occupier] [occupied] [days] [seed] [peace] [at=ID] [norising] [airtrace=TEXT] [enhanced] [without=FIX ...]");
			return 2;
		}
		string[] tags = args.Skip(2).Where(a => a.Length == 3 && !int.TryParse(a, out _)).ToArray();
		int[] numbers = args.Skip(2).Select(a => int.TryParse(a, out int n) ? n : -1).Where(n => n >= 0).ToArray();
		CCountryTag occupierTag = new(tags.Length > 0 ? tags[0] : "GER");
		CCountryTag occupiedTag = new(tags.Length > 1 ? tags[1] : "POL");
		int days = numbers.Length > 0 ? numbers[0] : 30;
		bool peace = args.Skip(2).Contains("peace");

		var warnings = new List<string>();
		CDirectorySettings directories = CToolDirectories.At(args[1]);
		CLocalisation localisation = CLocalisation.Load(directories, warn: warnings.Add);
		CCountries countries = CCountries.Load(directories, localisation, warnings.Add);
		CMap map = CMap.Load(directories, warnings.Add);
		CGameState state = CGameStateLoader.LoadStart(directories, map, localisation, countries, warnings.Add);
		if (numbers.Length > 1)
		{
			state.Seed = (uint)numbers[1];
		}
		CToolRules.Apply(state, args);
		var told = new List<CPactMessage>();
		state.PactMessaged += told.Add;
		if (state.Country(occupierTag) is not { } occupier || state.Country(occupiedTag) is not { } occupied)
		{
			Console.Error.WriteLine("no such country");
			return 2;
		}
		string Name(CCountryTag? tag) => state.Country(tag)?.Name ?? tag?.Value ?? "nobody";

		Console.WriteLine($"rebel types: {string.Join(", ", state.RebelTypes.Select(Describe))}");

		// The war, the occupied's units gone, and its land held but for the capital and the land beside it.
		var held = new List<CProvince>();
		if (!peace)
		{
			CDeclarations.Apply(state, occupier, occupied, true, null);
			foreach (CUnit unit in occupied.UnitsInOrder())
			{
				OpenHOI3.Sim.Combat.CCombatRetreat.RemoveFromGame(state, unit, OpenHOI3.Sim.Units.EUnitRemoval.Unknown);
			}
			CProvince capital = state.Province(occupied.Capital);
			var kept = new HashSet<int>(capital.Edges.Select(edge => edge.To)) { capital.Id };
			// Ten of them, so that the occupied does not surrender.
			held = state.Provinces.Where(p => p.Owner == occupiedTag && !kept.Contains(p.Id)).Take(Held).ToList();
			foreach (CProvince province in held)
			{
				CProvinceHands.SetController(state, province, occupierTag, consequences: true);
			}
		}
		OpenHOI3.Sim.Modifiers.CProvinceModifiers.Rebuild(state);
		Console.WriteLine($"{occupierTag} holds {held.Count} of {occupiedTag}'s provinces, at {OpenHOI3.Sim.Occupation.COccupationPolicies.Of(state, occupier, occupied).Name}");
		foreach (CProvince province in held.Take(3).Append(state.Province(occupier.Capital)))
		{
			CRebelType? likely = CRebelChoice.TypeFor(state, province);
			CCountryTag? freed = likely is { Independence: true } ? CRebelChoice.IndependenceOf(state, likely, province) : null;
			Console.WriteLine($"   {province.Id} {province.Name}: likely {likely?.Name ?? "none"}{(freed is { } f ? $", freeing {f}" : "")}");
		}

		if (held.Count > 0)
		{
			Rise(state, held[0], Name, told);
		}
		// The second in the occupier's own land, where no unit stands and some type would rise.
		// at=ID: the rising in that province of the country's own instead.
		CProvince? home = args.FirstOrDefault(a => a.StartsWith("at=")) is { } at && int.TryParse(at[3..], out int atId)
			? state.Province(atId)
			: state.Provinces.FirstOrDefault(p => p.Owner == occupierTag && p.Controller == occupierTag
			&& state.UnitsIn(p.Id).Count == 0 && CRebelChoice.TypeFor(state, p) is not null && CRebelFactions.AreaOf(state, p.Id) is not null);
		// norising: the control, the same days with no rising in the country's own land.
		if (!args.Skip(2).Contains("norising"))
		{
			Rise(state, home ?? state.Province(occupier.Capital), Name, told);
		}

		int factionsMade = state.LastRebelId;
		// Every change of base the occupier's air groups are given, by group: a group sent back and forth is the fault the
		// trial was widened for (French planes changing bases on a rising in France, 2026-12-14).
		var rebases = new Dictionary<int, List<string>>();
		var agents = new Dictionary<int, string>();
		var agentChanges = new Dictionary<int, int>();
		// airtrace=TEXT: the occupier's AI trace, its lines holding TEXT alone, each with its date.
		if (args.FirstOrDefault(a => a.StartsWith("airtrace=")) is { } airTrace)
		{
			string only = airTrace["airtrace=".Length..];
			state.AiTrace = (occupierTag, line =>
			{
				if (line.Contains(only))
				{
					Console.WriteLine($"{state.Date} {line}");
				}
			});
		}
		for (int day = 1; day <= days; day++)
		{
			CDate today = state.Date;
			while (state.Date == today)
			{
				CTick.RunHour(state);
				var hour = new List<CCommand>(state.Outbox);
				CCommand.DropRefused(state, hour);
				foreach (CCommand command in hour)
				{
					if (command.MayExecute(state))
					{
						// "order RebaseAir to unit N at P"
						if (command is CSetUnitOrderCommand && command.ToString() is { } text && text.StartsWith("order RebaseAir ")
							&& text.Split(' ') is { Length: 7 } words && int.TryParse(words[4], out int id)
							&& occupier.AllUnits().Any(u => u.Id == id))
						{
							if (!rebases.TryGetValue(id, out List<string>? list))
							{
								rebases[id] = list = new List<string>();
							}
							list.Add($"{state.Date} -> {words[6]}");
						}
						command.Execute(state);
					}
				}
				state.Outbox.Clear();
			}
			// Each air unit's agent at the day's end, and every change of it: the daily distribution handing a unit back and
			// forth is what sends it between bases.
			foreach (CUnit air in occupier.AllUnits().Where(u => !u.IsRemoved && u.Kind == EUnitKind.Air))
			{
				string agentName = OpenHOI3.Sim.Agents.CAgentUnits.NearestAgent(air)?.Unit?.Name ?? "none";
				if (agents.TryGetValue(air.Id, out string? was) && was != agentName)
				{
					agentChanges[air.Id] = agentChanges.GetValueOrDefault(air.Id) + 1;
				}
				agents[air.Id] = agentName;
			}
			if (day == 1 || day % 5 == 0 || day == days)
			{
				Console.WriteLine($"{state.Date}:");
				foreach (CRebelFaction faction in state.RebelFactions)
				{
					var armies = faction.Armies.Select(id => CRebelFactions.FindUnit(state, id)).Where(u => u is not null)
						.Select(u => $"{u!.Name} at {u.Location}{(u.IsMoving ? $" to {string.Join(",", u.Path)} ({u.MovementProgress})" : "")} org {u.SubUnits[0].Organisation}{(u.IsFighting ? " fighting" : "")} ({u.SubUnits.Count})");
					Console.WriteLine($"   {faction.Name}: holds {(faction.Provinces.Count == 0 ? "nothing" : string.Join(" ", faction.Provinces))}; {string.Join("; ", armies)}");
				}
				// What its owner has beside each province the rebels hold, and how much of it is on its way in.
				foreach (CProvince lost in state.Provinces.Where(p => CRebelFactions.IsRebels(p.Controller)))
				{
					CCountryTag? loser = lost.Owner;
					var beside = lost.Edges.SelectMany(edge => state.UnitsIn(edge.To))
						.Where(u => u.Owner == loser && OpenHOI3.Sim.Theatres.CTheatres.IsLand(u) && u.SubUnits.Count > 0).Distinct().ToList();
					int bound = state.Provinces.SelectMany(p => state.UnitsIn(p.Id))
						.Count(u => u.Owner == loser && u.IsMoving && u.Path.Count > 0 && u.Path[^1] == lost.Id);
					Console.WriteLine($"   the rebels hold {lost.Id} {lost.Name}: {beside.Count} of {loser}'s land units beside it, {bound} bound for it");
				}
			}
		}
		Console.WriteLine($"{occupierTag}'s air groups given a change of base: {rebases.Count}, {rebases.Values.Sum(l => l.Count)} changes");
		foreach ((int id, List<string> list) in rebases.OrderByDescending(pair => pair.Value.Count))
		{
			string name = occupier.AllUnits().FirstOrDefault(u => u.Id == id)?.Name ?? id.ToString();
			Console.WriteLine($"   {name}: {list.Count}, under {agents.GetValueOrDefault(id, "none")} with {agentChanges.GetValueOrDefault(id)} changes of agent: " +
				$"{string.Join("; ", list.Take(12))}{(list.Count > 12 ? " ..." : "")}");
		}
		Console.WriteLine($"factions made by the roll in {days} days: {state.LastRebelId - factionsMade}; standing {state.RebelFactions.Count}");
		Console.WriteLine($"provinces the rebels hold: {state.Provinces.Count(p => CRebelFactions.IsRebels(p.Controller))}");
		Console.WriteLine($"told: {string.Join(", ", told.GroupBy(m => m.We).Select(g => $"{g.Key} x{g.Count()}"))}");
		return 0;
	}

	private static string Describe(CRebelType type)
	{
		var keys = new List<string> { $"factor {type.SpawnChance.Days}" };
		if (type.Independence)
		{
			keys.Add("independence");
		}
		if (type.IsTriggeredOnly)
		{
			keys.Add("triggered only");
		}
		return $"{type.Name} ({string.Join(", ", keys)}, {type.Unit})";
	}

	private static void Rise(CGameState state, CProvince province, Func<CCountryTag?, string> name, List<CPactMessage> told)
	{
		int heard = told.Count;
		CCountryTag? holder = province.Controller;
		CRebelType? type = CRebelChoice.TypeFor(state, province);
		CRisings.Rise(state, province, type, CRevoltRoll.Brigades);
		Console.WriteLine();
		Console.WriteLine($"a rising of {type?.Name ?? "nobody"} in {province.Id} {province.Name}, held by {name(holder)}:");
		// The faction there: the one holding the province or with an army in it.
		if ((CRebelFactions.Holding(state, province.Id) ?? state.RebelFactions.LastOrDefault()) is not { } made)
		{
			Console.WriteLine("   nothing made");
			return;
		}
		Console.WriteLine($"   faction {made.Name}: country {made.Country}, targets {string.Join(" ", made.Targets)}, frees {made.Independence?.Value ?? "nobody"}, government {made.Government?.Name ?? "none"}");
		foreach (int id in made.Armies)
		{
			if (CRebelFactions.FindUnit(state, id) is not { } army)
			{
				continue;
			}
			Console.WriteLine($"   {army.Name}, {army.Owner}'s, {(army.IsFighting ? "fighting" : "not fighting")}: " +
				string.Join("; ", army.SubUnits.Select(b => $"{b.Name} exp {b.Experience} str {b.Strength} org {b.Organisation} tech {string.Join(",", b.TechnologyLevels.Values)}")));
		}
		Console.WriteLine($"   the province now held by {name(province.Controller)}; told: {string.Join(", ", told.Skip(heard).Select(m => $"{m.We} to {m.Told}"))}");
	}
}
