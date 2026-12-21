using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace OpenHOI3.Content.Memory;

/// <summary>
/// Ours: a memory report (<c>docs/mechanics/logs.md</c>, section 7) - what the program holds at one moment, written out
/// for whoever looks into a game whose memory climbs: the log's own figures, the collector in detail, the address space
/// summed up, and whatever the program that asks adds of its own - a client its engine's objects and textures. A file
/// <c>memory-&lt;time&gt;.log</c> beside the run's log, never written over. It names no folder of the player's.
/// </summary>
public static class CMemoryReport
{
	/// <summary>The file a report made at a moment is written to, in the logs folder.</summary>
	public static string PathOf(string folder, DateTime now) => Path.Combine(folder, $"memory-{now:yyyy-MM-ddTHH.mm.ss}.log");

	/// <summary>How many of a kind's names are listed, the commonest first (<see cref="Counted"/>).</summary>
	public const int Listed = 40;

	/// <summary>The report's text: a heading, why it was made, then each part under its own heading.</summary>
	public static string Text(DateTime now, string why, CMemoryFigures figures, IReadOnlyList<string> collector,
		IReadOnlyList<CMemoryRegion> regions, IEnumerable<CMemoryReportSection> more)
	{
		var text = new StringBuilder();
		text.Append("OpenHOI3 memory report, ").Append(now.ToString("yyyy-MM-dd HH:mm:ss")).Append('\n');
		text.Append(why).Append('\n');
		Part(text, new CMemoryReportSection("In all", new[] { figures.ToString() }));
		Part(text, new CMemoryReportSection("The collector", collector));
		Part(text, new CMemoryReportSection("The address space", CMemoryMapText.Lines(regions)));
		foreach (CMemoryReportSection section in more)
		{
			Part(text, section);
		}
		return text.ToString();
	}

	/// <summary>
	/// Writes a report made now into the logs folder and answers its path; null where it could not be written, which
	/// <paramref name="problem"/> is told.
	/// </summary>
	public static string? Write(string folder, DateTime now, string text, Action<string>? problem = null)
	{
		try
		{
			Directory.CreateDirectory(folder);
			string path = PathOf(folder, now);
			File.WriteAllText(path, text);
			return path;
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			problem?.Invoke($"The memory report could not be written into '{folder}': {e.Message}");
			return null;
		}
	}

	/// <summary>
	/// Names counted, the commonest first and equal counts by name, for a part that lists what there is of each class or
	/// kind: its sum, then the <see cref="Listed"/> commonest, then how many more names the rest are.
	/// </summary>
	public static IReadOnlyList<string> Counted(IEnumerable<string> names, string what)
	{
		return Counted(names.GroupBy(n => n, StringComparer.Ordinal).Select(g => (g.Key, g.Count())), what);
	}

	/// <summary>The same of names counted already, for what there is too much of to hand over one by one.</summary>
	public static IReadOnlyList<string> Counted(IEnumerable<(string Name, int Count)> counts, string what)
	{
		List<(string Name, int Count)> counted = counts
			.OrderByDescending(c => c.Count).ThenBy(c => c.Name, StringComparer.Ordinal).ToList();
		// Written the same on every machine, whatever its own way with figures.
		var lines = new List<string> { FormattableString.Invariant($"{counted.Sum(c => c.Count):#,0} {what} of {counted.Count:#,0} classes") };
		foreach ((string name, int count) in counted.Take(Listed))
		{
			lines.Add(FormattableString.Invariant($"  {count,9:#,0}  {name}"));
		}
		if (counted.Count > Listed)
		{
			lines.Add(FormattableString.Invariant($"  {counted.Skip(Listed).Sum(c => c.Count),9:#,0}  in {counted.Count - Listed:#,0} more classes"));
		}
		return lines;
	}

	private static void Part(StringBuilder text, CMemoryReportSection section)
	{
		text.Append('\n').Append("== ").Append(section.Title).Append(" ==\n");
		foreach (string line in section.Lines)
		{
			text.Append(line).Append('\n');
		}
	}
}
