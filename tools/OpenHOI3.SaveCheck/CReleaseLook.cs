using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

/// <summary>
/// A look at the army each country gets as it is released: on a new game, every country with no land whose cores somebody
/// owns is made a puppet by the owner of most of them, as the politics screen does it, one after another:
///
///   OpenHOI3.SaveCheck release &lt;install folder&gt; [TAG ...]
///
/// Every such country with no tag given. A country named that has land is first stripped of it, all it owns given to
/// Germany - or to France where it is Germany - its units gone. See <c>docs/mechanics/rebels.md</c>, section 12.
/// </summary>
internal static class CReleaseLook
{
	public static int Run(string[] args)
	{
		if (args.Length < 2)
		{
			Console.Error.WriteLine("usage: OpenHOI3.SaveCheck release <install folder> [TAG ...]");
			return 2;
		}
		var warnings = new List<string>();
		CDirectorySettings directories = CToolDirectories.At(args[1]);
		CLocalisation localisation = CLocalisation.Load(directories, warn: warnings.Add);
		CCountries countries = CCountries.Load(directories, localisation, warnings.Add);
		CMap map = CMap.Load(directories, warnings.Add);
		CGameState state = CGameStateLoader.LoadStart(directories, map, localisation, countries, warnings.Add, firstDays: false);
		foreach (string warning in warnings.Where(line => line.Contains("released_armies", StringComparison.Ordinal)))
		{
			Console.WriteLine(warning);
		}
		Console.WriteLine($"enhanced: {state.Rules.Enhanced}; entries: {string.Join(", ", state.ReleasedArmies.Select(entry => entry.Name))}");
		string[] named = args.Skip(2).Where(arg => arg.Length == 3).Select(arg => arg.ToUpperInvariant()).ToArray();
		foreach (string tag in named)
		{
			Strip(state, new CCountryTag(tag));
		}
		foreach (CCountry country in state.Countries.ToArray())
		{
			if ((named.Length > 0 && !named.Contains(country.Tag.Value)) || state.Provinces.Any(province => province.Owner == country.Tag))
			{
				continue;
			}
			var owners = state.Provinces.Where(province => province.Cores.Contains(country.Tag) && province.Owner is not null)
				.GroupBy(province => province.Owner!.Value).OrderByDescending(group => group.Count()).FirstOrDefault();
			if (owners is null)
			{
				continue;
			}
			var command = new CCreateVassalCommand(country.Tag, owners.Key);
			if (!command.MayExecute(state))
			{
				continue;
			}
			command.Execute(state);
			List<CProvince> land = state.Provinces.Where(province => province.Owner == country.Tag).ToList();
			Console.WriteLine($"{country.Tag} from {owners.Key}: {land.Count} provinces, {land.Count(province => province.Modifier["ic"] > CFixedPoint.Zero)} with industry, "
				+ $"capital {country.Capital}, {country.Units.Count} divisions");
			foreach (CUnit unit in country.Units)
			{
				Console.WriteLine($"   {unit.Location,6} {unit.Name}: " + string.Join(", ", unit.SubUnits.Select(brigade =>
					$"{brigade.Type.Key} {brigade.Strength}/{CUnits.MaxStrength(state, country, brigade)} t{brigade.Type.Technologies.Sum(technology => brigade.TechnologyLevels.GetValueOrDefault(technology.Name))}")));
			}
		}
		return 0;
	}

	private static void Strip(CGameState state, CCountryTag tag)
	{
		var to = new CCountryTag(tag.Value == "GER" ? "FRA" : "GER");
		foreach (CProvince province in state.Provinces.Where(province => province.Owner == tag).ToArray())
		{
			CProvinceHands.ChangeOwner(state, province, to, consequences: false, peaceful: true);
		}
		state.Country(tag)?.Units.Clear();
		state.ForgetPositions();
	}
}
