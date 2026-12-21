using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Settings;

/// <summary>
/// The Arcade game mode set beside the original's, with no savegame: a new game of Their Finest Hour's 1936 made here in
/// Arcade, Germany played and nothing ordered, and its figures set beside those the original's own new game has, which
/// <c>docs/mechanics/supply.md</c>, section 19, *Measured*, lists and says how anybody with the original finds again:
///
///   OpenHOI3.SaveCheck arcadestart &lt;install folder&gt;
///
/// At the first screen, each of the eight great powers' stockpile of supplies and fuel, its usage of the two, its free
/// transports and escorts and how many convoys it has; then Germany's stockpile 4, 11 and 31 midnights on, the game run
/// with the install's Lua for every other country. The figures are the unmodded game's. They were read off one game of
/// the original's and are met here by a game of another seed, so they do not hang on the seed: a new game of the
/// original's made as the spec says shows them again.
/// </summary>
internal static class CArcadeStartCheck
{
	/// <summary>A great power's first screen in the original's Arcade game, in thousandths: the spec's table.</summary>
	private sealed record CFirstScreen(string Tag, long Supplies, long Fuel, long UsedSupplies, long UsedFuel, int Transports,
		int Escorts, int Convoys);

	private static readonly CFirstScreen[] Original =
	{
		new("GER", 8824316, 6034810, 90863, 63292, 0, 1, 1),
		new("ENG", 13152082, 11987230, 140268, 132067, 0, 17, 17),
		new("FRA", 10713644, 7895130, 112269, 86492, 0, 8, 8),
		new("ITA", 8710624, 4833400, 96391, 61919, 0, 0, 1),
		new("SOV", 10367720, 7059360, 103777, 65563, 0, 0, 0),
		new("USA", 8652186, 10282300, 92375, 112390, 0, 3, 3),
		new("JAP", 14745180, 10578100, 156055, 115788, 0, 3, 3),
		new("CHI", 5096228, 866620, 57386, 9318, 0, 0, 0),
	};

	/// <summary>
	/// Germany's stockpile in the original with nothing ordered, so many midnights after the first screen, in thousandths:
	/// supplies and fuel. It gains 173.661 and 110.000 a midnight until, late in January, a destroyer flotilla's upgrade
	/// is done and it uses a little more - which the last of the three holds.
	/// </summary>
	private static readonly (int Midnights, long Supplies, long Fuel)[] GermanyLater =
	{
		(4, 9518960, 6474810),
		(11, 10734587, 7244810),
		(31, 14207767, 9444810),
	};

	public static int Run(string[] args)
	{
		if (args.Length < 2)
		{
			Console.Error.WriteLine("usage: OpenHOI3.SaveCheck arcadestart <install folder>");
			return 2;
		}
		var warnings = new List<string>();
		CDirectorySettings directories = CToolDirectories.At(args[1]);
		CLocalisation localisation = CLocalisation.Load(directories, warn: warnings.Add);
		CCountries countries = CCountries.Load(directories, localisation, warnings.Add);
		CMap map = CMap.Load(directories, warnings.Add);
		using var scripts = new OpenHOI3.Lua.CAiScripts(directories, warnings.Add);
		var germany = new CCountryTag("GER");
		CGameState state = CGameStateLoader.LoadStart(directories, map, localisation, countries, warnings.Add, aiScripts: scripts,
			played: new[] { germany }, gameMode: CGamePlaySettings.ArcadeMode);
		Console.WriteLine($"a new game in the Arcade game mode, Germany played and nothing ordered: {state.Date}.{state.Hour}");

		int misses = 0;
		void Line(string what, long ours, long theirs, bool thousandths = true)
		{
			bool same = ours == theirs;
			misses += same ? 0 : 1;
			string Text(long value) => thousandths ? new CFixedPoint(value).ToString() : value.ToString();
			Console.WriteLine($"{(same ? "agree   " : "DISAGREE")}  {what}: ours {Text(ours)}, the original's {Text(theirs)}");
		}

		Console.WriteLine("the first screen:");
		foreach (CFirstScreen power in Original)
		{
			if (state.Country(new CCountryTag(power.Tag)) is not { } country || state.Stockpile(country) is not { } stockpile)
			{
				Console.WriteLine($"DISAGREE  {power.Tag}: no such country with a seat");
				misses++;
				continue;
			}
			Line($"{power.Tag} stockpile of supplies", stockpile[EGoods.Supplies].Raw, power.Supplies);
			Line($"{power.Tag} stockpile of fuel", stockpile[EGoods.Fuel].Raw, power.Fuel);
			Line($"{power.Tag} usage of supplies", country.Usage[EGoods.Supplies].Raw, power.UsedSupplies);
			Line($"{power.Tag} usage of fuel", country.Usage[EGoods.Fuel].Raw, power.UsedFuel);
			long others = Enum.GetValues<EGoods>().Where(goods => goods is not (EGoods.Supplies or EGoods.Fuel))
				.Sum(goods => Math.Abs(country.Usage[goods].Raw));
			Line($"{power.Tag} usage of every other good", others, 0);
			Line($"{power.Tag} free transports", country.Transports, power.Transports, thousandths: false);
			Line($"{power.Tag} free escorts", country.Escorts, power.Escorts, thousandths: false);
			Line($"{power.Tag} convoys", country.Convoys.Count, power.Convoys, thousandths: false);
			Line($"{power.Tag} supply convoys", country.Convoys.Count(convoy => convoy.IsSupply), 0, thousandths: false);
		}

		CCountry played = state.Country(germany)!;
		var simulation = new CSimulation(state);
		int day = 0;
		foreach ((int after, long supplies, long fuel) in GermanyLater)
		{
			simulation.RunHours((after - day) * CGameState.HoursPerDay);
			simulation.Pump();
			day = after;
			Console.WriteLine($"{after} midnights on, {state.Date}.{state.Hour}:");
			Line("GER stockpile of supplies", state.Stockpile(played)![EGoods.Supplies].Raw, supplies);
			Line("GER stockpile of fuel", state.Stockpile(played)![EGoods.Fuel].Raw, fuel);
			Line("GER free transports", played.Transports, 0, thousandths: false);
			Line("GER supply convoys", played.Convoys.Count(convoy => convoy.IsSupply), 0, thousandths: false);
		}

		Console.WriteLine(misses == 0 ? "every figure the original's" : $"{misses} figures are not the original's");
		return misses == 0 ? 0 : 1;
	}
}
