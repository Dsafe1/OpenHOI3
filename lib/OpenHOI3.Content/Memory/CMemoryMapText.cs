using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OpenHOI3.Content.Memory;

/// <summary>
/// Ours: a process's allocations summed up for a report (<c>docs/mechanics/logs.md</c>, section 7) - how much is the
/// process's own, mapped and program files; the process's own by size, by the sizes that come again and again, and its
/// largest; and the files that take the most. What grows shows in it: a heap that climbs is a few very large
/// allocations, a driver's or an allocator's blocks are one size many times over.
/// </summary>
public static class CMemoryMapText
{
	private const long Kb = 1024, Mb = 1024 * Kb;

	/// <summary>The upper bounds the process's own allocations are counted under, by what each has backed.</summary>
	private static readonly (long UpTo, string Name)[] Sizes =
	{
		(64 * Kb, "up to 64 KB"), (Mb, "up to 1 MB"), (16 * Mb, "up to 16 MB"), (64 * Mb, "up to 64 MB"),
		(256 * Mb, "up to 256 MB"), (long.MaxValue, "larger"),
	};

	/// <summary>How many of the sizes that come again, of the largest allocations and of the files are listed.</summary>
	public const int Listed = 20;

	/// <summary>A file is listed from this much backed.</summary>
	public const long FileFrom = 8 * Mb;

	public static IReadOnlyList<string> Lines(IReadOnlyList<CMemoryRegion> regions)
	{
		var lines = new List<string>();
		if (regions.Count == 0)
		{
			lines.Add("The system gives no list of the process's allocations here.");
			return lines;
		}
		foreach (EMemoryKind kind in new[] { EMemoryKind.Private, EMemoryKind.Mapped, EMemoryKind.Image })
		{
			List<CMemoryRegion> of = regions.Where(r => r.Kind == kind).ToList();
			lines.Add($"{Word(kind),-18} {Count(of.Count),9} allocations, {InMb(of.Sum(r => r.Committed)),9} MB backed "
				+ $"of {InMb(of.Sum(r => r.Reserved))} MB of addresses");
		}
		List<CMemoryRegion> own = regions.Where(r => r.Kind == EMemoryKind.Private).ToList();

		lines.Add("");
		lines.Add("The process's own, by what each allocation has backed:");
		long from = -1;
		foreach ((long upTo, string name) in Sizes)
		{
			List<CMemoryRegion> of = own.Where(r => r.Committed > from && r.Committed <= upTo).ToList();
			lines.Add($"  {name,-14} {Count(of.Count),9} allocations, {InMb(of.Sum(r => r.Committed)),9} MB");
			from = upTo;
		}

		lines.Add("");
		lines.Add($"The process's own, by the sizes that come more than once, the {Listed} that hold the most:");
		foreach (var same in own.Where(r => r.Committed > 0).GroupBy(r => r.Reserved).Where(g => g.Count() > 1)
			.OrderByDescending(g => g.Sum(r => r.Committed)).ThenBy(g => g.Key).Take(Listed))
		{
			lines.Add($"  {Size(same.Key),12} of addresses x {Count(same.Count()),7}: {InMb(same.Sum(r => r.Committed)),9} MB backed");
		}

		lines.Add("");
		lines.Add($"The process's {Listed} largest allocations of its own:");
		foreach (CMemoryRegion region in own.OrderByDescending(r => r.Committed).ThenByDescending(r => r.Reserved).Take(Listed))
		{
			lines.Add($"  {Size(region.Committed),12} backed of {Size(region.Reserved)}");
		}

		lines.Add("");
		lines.Add($"Files with {InMb(FileFrom)} MB or more backed:");
		foreach (var file in regions.Where(r => r.Kind != EMemoryKind.Private).GroupBy(r => r.Name)
			.Select(g => (Name: g.Key, Committed: g.Sum(r => r.Committed)))
			.Where(f => f.Committed >= FileFrom).OrderByDescending(f => f.Committed).ThenBy(f => f.Name, System.StringComparer.Ordinal))
		{
			lines.Add($"  {InMb(file.Committed),9} MB  {(file.Name.Length > 0 ? file.Name : "(no file's: a shared section)")}");
		}
		return lines;
	}

	private static string Word(EMemoryKind kind) => kind switch
	{
		EMemoryKind.Private => "the process's own",
		EMemoryKind.Mapped => "mapped files",
		_ => "program files",
	};

	private static string Count(long count) => count.ToString("#,0", CultureInfo.InvariantCulture);

	private static string InMb(long bytes) => Count(bytes / Mb);

	/// <summary>A size in the unit that keeps it a short number.</summary>
	private static string Size(long bytes) => bytes >= Mb
		? (bytes / (double)Mb).ToString("#,0.#", CultureInfo.InvariantCulture) + " MB"
		: (bytes / (double)Kb).ToString("#,0", CultureInfo.InvariantCulture) + " KB";
}
