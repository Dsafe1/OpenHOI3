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
/// A new game set beside the original's own, with no savegame: Their Finest Hour's 1936 made here with Germany played
/// and nothing ordered, and its figures set beside those the original's new game holds, which the specs list and say how
/// anybody with the original finds again (<c>docs/mechanics/stockpile.md</c>, section 3, for the Normal game mode;
/// <c>docs/mechanics/supply.md</c>, section 19, *Measured*, for Arcade):
///
///   OpenHOI3.SaveCheck startfigures &lt;install folder&gt; [arcade]
///
/// At the first screen, each of the eight great powers' stockpile of supplies and fuel, its free transports and
/// escorts and how many convoys it has - and in Arcade its usage too; then, in Arcade, Germany's stockpile 4, 11 and 31
/// midnights on, the game run with the install's Lua for every other country. A figure of the original's this engine
/// does not give yet is listed as a known gap and told apart from a miss; one that closes is told too, to be taken off
/// the list. The figures are the unmodded game's. They were read off one game of the original's and are met here by a
/// game of another seed, so the ones met do not hang on the seed: a new game of the original's made as the spec says
/// shows them again.
/// </summary>
internal static class CStartFiguresCheck
{
	public const string Command = "startfigures";

	/// <summary>
	/// A great power's first screen in the original, in thousandths; a usage of -1 is not set beside ours - a Normal
	/// game's is what the network took, another rule's figure.
	/// </summary>
	private sealed record CFirstScreen(string Tag, long Supplies, long Fuel, long UsedSupplies, long UsedFuel, int Transports,
		int Escorts, int Convoys);

	/// <summary>The Normal game mode's first screen (stockpile.md, section 3).</summary>
	private static readonly CFirstScreen[] Normal =
	{
		new("GER", 8410780, 5833290, -1, -1, 72, 2, 2),
		new("ENG", 13186906, 11923350, -1, -1, 80, 78, 78),
		new("FRA", 10703586, 7760114, -1, -1, 49, 44, 44),
		new("ITA", 8519283, 4740276, -1, -1, 34, 0, 6),
		new("SOV", 10224009, 6896910, -1, -1, 80, 2, 2),
		new("USA", 8488369, 10113250, -1, -1, 128, 17, 17),
		new("JAP", 14910280, 10459700, -1, -1, 47, 27, 27),
		new("CHI", 5137580, 841392, -1, -1, 30, 0, 0),
	};

	/// <summary>
	/// What of the Normal first screen is one game's, by country and figure: the supplies of five stockpiles, which the
	/// filling along the network leaves and the original's own runs part in - the United Kingdom's by 256.5, six convoys
	/// to British India landing on the second day in the game the table was read off and not in two others, where this
	/// engine stands with the two (stockpile.md, section 3).
	/// </summary>
	private static readonly HashSet<string> NormalGaps = new(StringComparer.Ordinal)
	{
		"ENG stockpile of supplies", "ITA stockpile of supplies", "USA stockpile of supplies", "JAP stockpile of supplies",
		"CHI stockpile of supplies",
	};

	/// <summary>The Arcade game mode's first screen (supply.md, section 19, *Measured*).</summary>
	private static readonly CFirstScreen[] Arcade =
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
	/// Germany's stockpile in the original's Arcade game with nothing ordered, so many midnights after the first screen,
	/// in thousandths: supplies and fuel. It gains 173.661 and 110.000 a midnight until, late in January, a destroyer
	/// flotilla's upgrade is done and it uses a little more - which the last of the three holds.
	/// </summary>
	private static readonly (int Midnights, long Supplies, long Fuel)[] GermanyLaterInArcade =
	{
		(4, 9518960, 6474810),
		(11, 10734587, 7244810),
		(31, 14207767, 9444810),
	};

	public static int Run(string[] args)
	{
		if (args.Length < 2)
		{
			Console.Error.WriteLine($"usage: OpenHOI3.SaveCheck {Command} <install folder> [arcade]");
			return 2;
		}
		bool arcade = CToolGameMode.Of(args) == CGamePlaySettings.ArcadeMode;
		var warnings = new List<string>();
		CDirectorySettings directories = CToolDirectories.At(args[1]);
		CLocalisation localisation = CLocalisation.Load(directories, warn: warnings.Add);
		CCountries countries = CCountries.Load(directories, localisation, warnings.Add);
		CMap map = CMap.Load(directories, warnings.Add);
		using var scripts = new OpenHOI3.Lua.CAiScripts(directories, warnings.Add);
		var germany = new CCountryTag("GER");
		CGameState state = CGameStateLoader.LoadStart(directories, map, localisation, countries, warnings.Add, aiScripts: scripts,
			played: new[] { germany }, gameMode: CToolGameMode.Of(args));
		Console.WriteLine($"a new game in the {(arcade ? "Arcade" : "Normal")} game mode, Germany played and nothing ordered: "
			+ $"{state.Date}.{state.Hour}");

		int misses = 0;
		int gaps = 0;
		int closed = 0;
		HashSet<string> known = arcade ? new HashSet<string>() : NormalGaps;
		void Line(string what, long ours, long theirs, bool thousandths = true)
		{
			bool same = ours == theirs;
			string Text(long value) => thousandths ? new CFixedPoint(value).ToString() : value.ToString();
			string verdict;
			if (same && known.Contains(what))
			{
				verdict = "CLOSED  ";
				closed++;
			}
			else if (same)
			{
				verdict = "agree   ";
			}
			else if (known.Contains(what))
			{
				verdict = "known   ";
				gaps++;
			}
			else
			{
				verdict = "DISAGREE";
				misses++;
			}
			Console.WriteLine($"{verdict}  {what}: ours {Text(ours)}, the original's {Text(theirs)}");
		}

		Console.WriteLine("the first screen:");
		foreach (CFirstScreen power in arcade ? Arcade : Normal)
		{
			if (state.Country(new CCountryTag(power.Tag)) is not { } country || state.Stockpile(country) is not { } stockpile)
			{
				Console.WriteLine($"DISAGREE  {power.Tag}: no such country with a seat");
				misses++;
				continue;
			}
			Line($"{power.Tag} stockpile of supplies", stockpile[EGoods.Supplies].Raw, power.Supplies);
			Line($"{power.Tag} stockpile of fuel", stockpile[EGoods.Fuel].Raw, power.Fuel);
			if (power.UsedSupplies >= 0)
			{
				Line($"{power.Tag} usage of supplies", country.Usage[EGoods.Supplies].Raw, power.UsedSupplies);
				Line($"{power.Tag} usage of fuel", country.Usage[EGoods.Fuel].Raw, power.UsedFuel);
				long others = Enum.GetValues<EGoods>().Where(goods => goods is not (EGoods.Supplies or EGoods.Fuel))
					.Sum(goods => Math.Abs(country.Usage[goods].Raw));
				Line($"{power.Tag} usage of every other good", others, 0);
			}
			Line($"{power.Tag} free transports", country.Transports, power.Transports, thousandths: false);
			Line($"{power.Tag} free escorts", country.Escorts, power.Escorts, thousandths: false);
			Line($"{power.Tag} convoys", country.Convoys.Count, power.Convoys, thousandths: false);
			if (arcade)
			{
				Line($"{power.Tag} supply convoys", country.Convoys.Count(convoy => convoy.IsSupply), 0, thousandths: false);
			}
		}

		if (arcade)
		{
			CCountry played = state.Country(germany)!;
			var simulation = new CSimulation(state);
			int day = 0;
			foreach ((int after, long supplies, long fuel) in GermanyLaterInArcade)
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
		}

		string tail = gaps == 0 ? "" : $"; {gaps} known gaps, as listed";
		if (closed > 0)
		{
			tail += $"; {closed} listed as gaps are the original's now - take them off the list and out of the spec";
		}
		Console.WriteLine((misses == 0 ? "every other figure the original's" : $"{misses} figures are not the original's") + tail);
		return misses == 0 && closed == 0 ? 0 : 1;
	}
}
