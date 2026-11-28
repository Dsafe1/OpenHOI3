using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Saves;
using OpenHOI3.Lua;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Replay;

/// <summary>
/// Whether the unit AI's passes run side by side play the same game as in turn (<c>docs/mechanics/agents.md</c>,
/// section 12): a save loaded twice, one game's passes side by side and the other's in turn, run hour by hour. At the
/// first hour they part it tells the first command that differs, with those around it, every figure of the hash that
/// differs, and the two states set beside each other field by field.
///
///   OpenHOI3.SaveCheck pairdiff &lt;install folder&gt; &lt;save&gt; [hours]
/// </summary>
internal static class CPairDiff
{
	public static int Run(string[] args)
	{
		if (args.Length < 3)
		{
			Console.Error.WriteLine("usage: OpenHOI3.SaveCheck pairdiff <install folder> <save> [hours]");
			return 2;
		}
		int hours = args.Length > 3 && int.TryParse(args[3], out int h) ? h : 24;
		var warnings = new List<string>();
		CDirectorySettings directories = CToolDirectories.At(args[1]);
		CLocalisation localisation = CLocalisation.Load(directories, warn: warnings.Add);
		CMap map = CMap.Load(directories, warnings.Add);
		using var scriptsA = new CAiScripts(directories, _ => { });
		using var scriptsB = new CAiScripts(directories, _ => { });
		// Each game its own countries: a game holds the definitions' country objects and changes them.
		(CGameState a, _) = CSaveLoader.Load(directories, map, localisation, CCountries.Load(directories, localisation, warnings.Add),
			args[2], null, scriptsA, warnings.Add);
		(CGameState b, _) = CSaveLoader.Load(directories, map, localisation, CCountries.Load(directories, localisation, warnings.Add),
			args[2], null, scriptsB, warnings.Add);
		a.AiInTurn = false;
		b.AiInTurn = true;
		var runA = new CSimulation(a);
		var runB = new CSimulation(b);
		var ranA = new List<string>();
		var ranB = new List<string>();
		runA.CommandRan = (command, ran) => ranA.Add(Describe(command, ran));
		runB.CommandRan = (command, ran) => ranB.Add(Describe(command, ran));
		for (int hour = 1; hour <= hours; hour++)
		{
			ranA.Clear();
			ranB.Clear();
			runA.RunHours(1);
			runB.RunHours(1);
			ulong[] pa = CStateHash.Of(a);
			ulong[] pb = CStateHash.Of(b);
			string[] parted = CStateHash.Parts.Where((_, i) => pa[i] != pb[i]).ToArray();
			if (parted.Length == 0 && ranA.SequenceEqual(ranB))
			{
				continue;
			}
			Console.WriteLine($"hour {hour} ({a.Date} {a.Hour}): side by side and in turn part" +
				(parted.Length > 0 ? $" in {string.Join(", ", parted)}" : " in the commands alone"));
			TellCommands(ranA, ranB);
			Dictionary<string, ulong> fields = CStateHash.Fields(a).ToDictionary(pair => pair.Key, pair => pair.Value);
			foreach (string figure in CStateHash.Fields(b).Where(pair => !fields.TryGetValue(pair.Key, out ulong value) || value != pair.Value)
				.Select(pair => pair.Key).Take(80))
			{
				Console.WriteLine("  figure " + figure);
			}
			var diff = new CStateDiff(examples: 3, skippedFields: CReloadCheck.Skipped);
			foreach (CCountry country in a.Countries)
			{
				diff.Compare(country, b.Country(country.Tag), $"country[{country.Tag}]");
			}
			diff.Compare(a, b, "state");
			Console.WriteLine($"  {diff.Groups.Count} paths differ");
			foreach (var (path, (count, example)) in diff.Groups.OrderBy(pair => pair.Key, StringComparer.Ordinal).Take(200))
			{
				Console.WriteLine($"  {count,7}  {path}   e.g. {example}");
			}
			return 1;
		}
		Console.WriteLine($"{hours} hours: the same");
		return 0;
	}

	/// <summary>A command as its kind and every field, so that two of one kind that differ in anything tell apart.</summary>
	private static string Describe(CCommand command, bool ran)
	{
		const System.Reflection.BindingFlags fields = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic
			| System.Reflection.BindingFlags.Public;
		Type kind = command.GetType();
		string values = string.Join(",", kind.GetFields(fields).Select(field => $"{field.Name}={field.GetValue(command)}"));
		return $"{kind.Name} {values} {(ran ? "ran" : "refused")}";
	}

	/// <summary>Where the hour's commands first differ, and the few before and after.</summary>
	private static void TellCommands(List<string> ranA, List<string> ranB)
	{
		int at = 0;
		while (at < ranA.Count && at < ranB.Count && ranA[at] == ranB[at])
		{
			at++;
		}
		if (at == ranA.Count && at == ranB.Count)
		{
			Console.WriteLine($"  the hour's {ranA.Count} commands are the same");
			return;
		}
		Console.WriteLine($"  the commands part at {at} of {ranA.Count} / {ranB.Count}:");
		for (int i = Math.Max(0, at - 5); i < Math.Min(Math.Max(ranA.Count, ranB.Count), at + 8); i++)
		{
			Console.WriteLine($"  {i,5}  side by side: {(i < ranA.Count ? ranA[i] : "-")}");
			Console.WriteLine($"  {i,5}  in turn:      {(i < ranB.Count ? ranB[i] : "-")}");
		}
	}
}
