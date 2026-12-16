using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.MapCheck;

/// <summary>
/// The map check from the command line (<c>docs/mapinspector.md</c>, section 5):
///
///   OpenHOI3.SaveCheck mapcheck &lt;install&gt; [mod=&lt;name&gt;] [all] [check=&lt;name&gt;] [province=&lt;number&gt;]
///
/// Lists what looks wrong in the mod's map files, each with the file and the line to mend it at: only what the base game's
/// map has not got too, unless <c>all</c> asks for everything. <c>check=</c> lists one kind; <c>province=</c> prints one province's
/// sheet instead. Answers 1 where anything is listed, so that a script can ask it, 0 where nothing is and 2 for a wrong line.
/// </summary>
public static class CMapCheckCommand
{
	public static int Run(string[] args)
	{
		const string usage = "mapcheck: OpenHOI3.SaveCheck mapcheck <install> [mod=<name>] [all] [check=<name>] [province=<number>]";
		if (args.Length < 2)
		{
			Console.Error.WriteLine(usage);
			return 2;
		}
		CDirectorySettings? directories = CToolDirectories.Make(args[1], ref args);
		if (directories is null)
		{
			return 2;
		}
		bool all = false;
		EMapCheck? only = null;
		int province = 0;
		foreach (string argument in args.Skip(2))
		{
			if (argument == "all")
			{
				all = true;
			}
			else if (argument.StartsWith("check=", StringComparison.Ordinal) && CMapChecks.Named(argument["check=".Length..]) is { } named)
			{
				only = named;
			}
			else if (argument.StartsWith("province=", StringComparison.Ordinal)
				&& int.TryParse(argument["province=".Length..], NumberStyles.None, CultureInfo.InvariantCulture, out province))
			{
			}
			else
			{
				Console.Error.WriteLine($"mapcheck: '{argument}' is not understood. {usage}");
				Console.Error.WriteLine("The checks: " + string.Join(", ", Enum.GetValues<EMapCheck>().Select(CMapChecks.Name)));
				return 2;
			}
		}
		Console.OutputEncoding = System.Text.Encoding.UTF8;
		var clock = Stopwatch.StartNew();
		CMapCheckReport report = CMapCheckReport.Make(directories);
		long took = clock.ElapsedMilliseconds;
		if (province > 0)
		{
			return Sheet(report, province);
		}
		IReadOnlyList<CMapFinding> listed = all ? report.All : report.New;
		foreach (IGrouping<EMapCheck, CMapFinding> kind in listed.Where(one => only is null || one.Check == only).GroupBy(one => one.Check))
		{
			Console.WriteLine($"{CMapChecks.Title(kind.Key)} ({CMapChecks.Name(kind.Key)}): {kind.Count()}");
			foreach (CMapFinding one in kind)
			{
				string who = one.Province > 0 ? $"{one.Province} {report.Facts.Name(one.Province)}: " : "";
				Console.WriteLine($"  {who}{one.Text}");
				Console.WriteLine($"      {report.Facts.Say(one.Place)}");
			}
			Console.WriteLine();
		}
		foreach (string problem in report.Silence.Problems)
		{
			Console.WriteLine(problem);
		}
		foreach (string idle in report.Silence.Idle(report.All))
		{
			Console.WriteLine($"{CMapSilence.RelativePath}: '{idle}' silences nothing any more.");
		}
		int count = listed.Count(one => only is null || one.Check == only);
		Console.WriteLine($"{count} found in {took} ms" + (all || directories.Mods.Count == 0 ? "" :
			$"; {report.Old.Count} more are the base game's too, {report.Silenced.Count} silenced"));
		return count > 0 ? 1 : 0;
	}

	private static int Sheet(CMapCheckReport report, int province)
	{
		if (province >= report.Facts.Map.ProvinceCount)
		{
			Console.Error.WriteLine($"mapcheck: the map's provinces run to {report.Facts.Map.ProvinceCount - 1}");
			return 2;
		}
		CProvinceSheet sheet = CProvinceSheet.Of(report, province);
		Console.WriteLine(sheet.Title);
		foreach (CSheetPart part in sheet.Parts)
		{
			Console.WriteLine();
			Console.WriteLine(part.Title);
			foreach (CSheetRow row in part.Rows)
			{
				Console.WriteLine($"  {(row.Amiss ? "!" : " ")} {row.Label,-24} {row.Value}{(row.Place is { } place ? $"   [{report.Facts.Say(place)}]" : "")}");
			}
		}
		return 0;
	}
}
