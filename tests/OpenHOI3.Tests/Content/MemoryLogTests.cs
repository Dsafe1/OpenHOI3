using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Content.Memory;
using Xunit;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// <c>docs/mechanics/logs.md</c>, sections 6 and 7: the log's memory line as it is worded, when a line and a report are
/// owed, the address space summed up from allocations given, Linux's map read, and a report's text and file.
/// </summary>
public sealed class MemoryLogTests
{
	private const long Mb = 1024 * 1024, Gb = 1024 * Mb;

	[Fact]
	public void TheLineSaysTheProcessTheCollectorAndWhereThereIsOneTheEngine()
	{
		var figures = new CMemoryFigures(Private: 5199 * Mb, Resident: 2164 * Mb, PeakResident: 2800 * Mb, Managed: 810 * Mb,
			ManagedCommitted: 1258 * Mb, Collections: 1412, FullCollections: 6);
		Assert.Equal("Memory: 5,199 MB the process's own, 2,164 MB resident; the collector's heap 810 MB of 1,258 MB committed, "
			+ "1,412 collections, 6 of them full.", figures.ToString());

		CMemoryFigures withEngine = figures with
		{
			Video = 2100 * Mb, Textures = 1480 * Mb, Buffers = 300 * Mb, Objects = 212345, Resources = 3456, Nodes = 9876,
		};
		Assert.Equal("Memory: 5,199 MB the process's own, 2,164 MB resident; the collector's heap 810 MB of 1,258 MB committed, "
			+ "1,412 collections, 6 of them full; video 2,100 MB, 1,480 of it textures and 300 buffers; "
			+ "212,345 objects, 9,876 of them nodes and 3,456 resources.", withEngine.ToString());
	}

	[Fact]
	public void TheFiguresAreKeyedInMegabytesAndTheEnginesOnlyWhereGiven()
	{
		var figures = new CMemoryFigures(5199 * Mb, 2164 * Mb, 2800 * Mb, 810 * Mb, 1258 * Mb, 1412, 6);
		Assert.Equal(new[] { "private_mb", "resident_mb", "peak_resident_mb", "managed_mb", "managed_committed_mb", "collections", "collections_full" },
			figures.Keyed().Select(k => k.Key));
		Assert.Equal(5199.0, figures.Keyed()[0].Value);

		IReadOnlyList<(string Key, double Value)> keyed = (figures with { Video = 2100 * Mb, Textures = Mb, Buffers = 0, Objects = 7, Resources = 2, Nodes = 3 }).Keyed();
		Assert.Equal(new[] { "video_mb", "textures_mb", "buffers_mb", "objects", "resources", "nodes" }, keyed.Skip(7).Select(k => k.Key));
		Assert.Equal(new[] { 2100.0, 1.0, 0.0, 7.0, 2.0, 3.0 }, keyed.Skip(7).Select(k => k.Value));
	}

	[Fact]
	public void ALineIsOwedAtOnceThenEveryFiveMinutesOrAGigabyteFromTheLast()
	{
		var watch = new CMemoryWatch();
		Assert.True(watch.LineDue(0, 5 * Gb));
		Assert.False(watch.LineDue(10_000, 5 * Gb + 900 * Mb));
		Assert.False(watch.LineDue(CMemoryWatch.LineEveryMs - 1, 5 * Gb));
		Assert.True(watch.LineDue(CMemoryWatch.LineEveryMs, 5 * Gb));

		// A gigabyte up from the last line's figure, and then a gigabyte down from that one's: each at once.
		Assert.True(watch.LineDue(CMemoryWatch.LineEveryMs + 10_000, 6 * Gb));
		Assert.False(watch.LineDue(CMemoryWatch.LineEveryMs + 20_000, 6 * Gb + 500 * Mb));
		Assert.True(watch.LineDue(CMemoryWatch.LineEveryMs + 30_000, 5 * Gb));
	}

	[Fact]
	public void AReportIsOwedOnceALevelFromTwelveGigabytesOnEveryEightMore()
	{
		var watch = new CMemoryWatch();
		Assert.False(watch.ReportDue(11 * Gb));
		Assert.True(watch.ReportDue(12 * Gb));
		// Back under and over again: the level is done.
		Assert.False(watch.ReportDue(9 * Gb));
		Assert.False(watch.ReportDue(19 * Gb));
		Assert.True(watch.ReportDue(20 * Gb));
		// Two levels crossed between two looks are one report, and the next is the level after them.
		Assert.True(watch.ReportDue(37 * Gb));
		Assert.False(watch.ReportDue(43 * Gb));
		Assert.True(watch.ReportDue(44 * Gb));
	}

	[Fact]
	public void LinuxMapIsReadIntoAllocationsByWhoseTheyAre()
	{
		string[] smaps =
		{
			"55d0c0a00000-55d0c0a21000 r-xp 00000000 08:02 1311 /home/somebody/games/OpenHOI3/OpenHOI3.x86_64",
			"Size:                132 kB",
			"KernelPageSize:        4 kB",
			"Rss:                 100 kB",
			"VmFlags: rd ex mr mw me",
			"55d0c2b00000-55d0c6b00000 rw-p 00000000 00:00 0 [heap]",
			"Size:              65536 kB",
			"Rss:               40960 kB",
			"7f10a0000000-7f10e0000000 rw-p 00000000 00:00 0",
			"Size:            1048576 kB",
			"Rss:              524288 kB",
			"7f2000000000-7f2064000000 r--s 00000000 08:02 99 /home/somebody/.local/share/OpenHOI3/record/a game.bin",
			"Size:            1638400 kB",
			"Rss:              204800 kB",
		};
		IReadOnlyList<CMemoryRegion> regions = CSmaps.Parse(smaps);
		Assert.Equal(new[]
		{
			new CMemoryRegion(132 * 1024, 100 * 1024, EMemoryKind.Image, "OpenHOI3.x86_64"),
			new CMemoryRegion(64 * Mb, 40 * Mb, EMemoryKind.Private, ""),
			new CMemoryRegion(1024 * Mb, 512 * Mb, EMemoryKind.Private, ""),
			// A file's name alone, its spaces kept and its folders left out.
			new CMemoryRegion(1600 * Mb, 200 * Mb, EMemoryKind.Mapped, "a game.bin"),
		}, regions);
	}

	[Fact]
	public void TheAddressSpaceIsSummedByKindBySizeAndByTheSizesThatComeAgain()
	{
		var regions = new List<CMemoryRegion>
		{
			new(1600 * Mb, 200 * Mb, EMemoryKind.Mapped, "a game.bin"),
			new(2 * Mb, 2 * Mb, EMemoryKind.Image, "OpenHOI3.exe"),
			new(1024 * Mb, 512 * Mb, EMemoryKind.Private, ""),
			new(4 * 1024, 4 * 1024, EMemoryKind.Private, ""),
		};
		// Forty blocks of one size, as a driver's or an allocator's are.
		regions.AddRange(Enumerable.Repeat(new CMemoryRegion(64 * Mb, 64 * Mb, EMemoryKind.Private, ""), 40));

		IReadOnlyList<string> lines = CMemoryMapText.Lines(regions);
		Assert.Equal("the process's own         42 allocations,     3,072 MB backed of 3,584 MB of addresses", lines[0]);
		Assert.Equal("mapped files               1 allocations,       200 MB backed of 1,600 MB of addresses", lines[1]);
		Assert.Equal("program files              1 allocations,         2 MB backed of 2 MB of addresses", lines[2]);
		Assert.Contains("  up to 64 KB            1 allocations,         0 MB", lines);
		Assert.Contains("  up to 64 MB           40 allocations,     2,560 MB", lines);
		Assert.Contains("  larger                 1 allocations,       512 MB", lines);
		// One size many times over is a line; a size that comes once is not.
		Assert.Contains("         64 MB of addresses x      40:     2,560 MB backed", lines);
		Assert.DoesNotContain(lines, line => line.Contains("1,024 MB of addresses x"));
		// The largest first, with what it has backed of what it takes.
		int largest = lines.ToList().FindIndex(line => line.StartsWith("The process's 20 largest", StringComparison.Ordinal));
		Assert.Equal("        512 MB backed of 1,024 MB", lines[largest + 1]);
		// A file from eight megabytes on; the program's own two are under it.
		Assert.Contains("        200 MB  a game.bin", lines);
		Assert.DoesNotContain(lines, line => line.Contains("OpenHOI3.exe"));

		Assert.Equal(new[] { "The system gives no list of the process's allocations here." }, CMemoryMapText.Lines(Array.Empty<CMemoryRegion>()));
	}

	[Fact]
	public void NamesAreCountedTheCommonestFirstAndTheRestSummed()
	{
		IEnumerable<string> names = Enumerable.Repeat("Godot.ImageTexture", 3).Append("Godot.Node").Concat(Enumerable.Repeat("Godot.ArrayMesh", 3));
		Assert.Equal(new[] { "7 held of 3 classes", "          3  Godot.ArrayMesh", "          3  Godot.ImageTexture", "          1  Godot.Node" },
			CMemoryReport.Counted(names, "held"));

		IReadOnlyList<string> many = CMemoryReport.Counted(Enumerable.Range(0, CMemoryReport.Listed + 2).SelectMany(n => new[] { "C" + n.ToString("00") }), "held");
		Assert.Equal(CMemoryReport.Listed + 2, many.Count);
		Assert.Equal("          2  in 2 more classes", many[^1]);

		// Names counted already - too many to hand over one by one - are listed the same.
		Assert.Equal(new[] { "48,311,331 held of 2 classes", "  48,311,329  Godot.StringName", "          2  Godot.Collections.Array" },
			CMemoryReport.Counted(new[] { ("Godot.Collections.Array", 2), ("Godot.StringName", 48311329) }, "held"));

		// Thousands are set apart the same on every machine, whatever its own way with figures.
		Assert.Equal(new[] { "18,553 nodes of 1 classes", "     18,553  Godot.MeshInstance3D" },
			CMemoryReport.Counted(Enumerable.Repeat("Godot.MeshInstance3D", 18553), "nodes"));
	}

	[Fact]
	public void TheTenClassesThereAreMostOfAndTheTenLargestObjectsAreNamed()
	{
		// Twelve classes, the n-th with n objects, and twelve objects of a megabyte more each.
		IEnumerable<string> classes = Enumerable.Range(1, 12).SelectMany(n => Enumerable.Repeat("Godot.Class" + n.ToString("00"), n));
		IEnumerable<CMemoryObject> sized = Enumerable.Range(1, 12).Select(n => new CMemoryObject("ImageTexture " + n.ToString("00"), n * Mb, About: n % 2 == 0));
		CMemoryTop top = CMemoryTop.Of(classes, sized);
		Assert.Equal(CMemoryTop.Named, top.Numerous.Count);
		Assert.Equal(("Godot.Class12", 12), top.Numerous[0]);
		Assert.Equal(("Godot.Class03", 3), top.Numerous[^1]);
		Assert.Equal(CMemoryTop.Named, top.Largest.Count);
		Assert.Equal(new CMemoryObject("ImageTexture 12", 12 * Mb, true), top.Largest[0]);
		Assert.Equal(new CMemoryObject("ImageTexture 03", 3 * Mb, false), top.Largest[^1]);

		// Equal counts and equal sizes stand by name, so two reports of one game read alike.
		CMemoryTop equal = CMemoryTop.Of(new[] { "B", "A", "C", "C" }, new[] { new CMemoryObject("b", Mb, false), new CMemoryObject("a", Mb, false) });
		Assert.Equal(new[] { ("C", 2), ("A", 1), ("B", 1) }, equal.Numerous);
		Assert.Equal(new[] { "a", "b" }, equal.Largest.Select(one => one.Name));

		IReadOnlyList<string> lines = CMemoryTop.Of(Enumerable.Repeat("Godot.MeshInstance3D", 18553),
			new[] { new CMemoryObject("ImageTexture 5616 x 2160 Rgba8", 48522240, true), new CMemoryObject("Image 2048 x 2048 Rgba8 'a.dds'", 16 * Mb, false) }).Lines();
		Assert.Equal(new[]
		{
			"The 1 classes there are most objects of:",
			"     18,553  Godot.MeshInstance3D",
			"",
			"The 2 largest objects whose size can be told - \"about\" where it is worked out from a size and a format:",
			"  about      46.3 MB  ImageTexture 5616 x 2160 Rgba8",
			"             16.0 MB  Image 2048 x 2048 Rgba8 'a.dds'",
		}, lines);
	}

	[Fact]
	public void AReportHasItsPartsUnderHeadingsAndAFileNamedByItsTime()
	{
		var now = new DateTime(1936, 9, 1, 14, 5, 9);
		var figures = new CMemoryFigures(5 * Gb, 2 * Gb, 3 * Gb, Gb, 2 * Gb, 10, 1);
		string text = CMemoryReport.Text(now, "Asked for by a test.", figures, new[] { "heap 1,024 MB" },
			new[] { new CMemoryRegion(Mb, Mb, EMemoryKind.Private, "") },
			new[] { new CMemoryReportSection("The nodes in the tree, by class", new[] { "1 nodes of 1 classes" }) });
		string[] lines = text.Split('\n');
		Assert.Equal("OpenHOI3 memory report, 1936-09-01 14:05:09", lines[0]);
		Assert.Equal("Asked for by a test.", lines[1]);
		Assert.Equal(new[] { "== In all ==", "== The collector ==", "== The address space ==", "== The nodes in the tree, by class ==" },
			lines.Where(line => line.StartsWith("== ", StringComparison.Ordinal)));
		Assert.Contains(figures.ToString(), lines);
		Assert.Contains("heap 1,024 MB", lines);
		Assert.Contains("1 nodes of 1 classes", lines);

		string folder = Path.Combine(Path.GetTempPath(), "ohoi-memory-" + Guid.NewGuid().ToString("N"), "logs");
		try
		{
			string? path = CMemoryReport.Write(folder, now, text);
			Assert.Equal(Path.Combine(folder, "memory-1936-09-01T14.05.09.log"), path);
			Assert.Equal(text, File.ReadAllText(path!));
		}
		finally
		{
			Directory.Delete(Path.GetDirectoryName(folder)!, recursive: true);
		}
	}

	[Fact]
	public void TheProcessAndItsAddressSpaceAreReadFromTheSystem()
	{
		CMemoryFigures figures = CProcessMemory.Read();
		Assert.True(figures.Private > 0 && figures.Resident > 0 && figures.PeakResident >= figures.Resident / 2);
		Assert.False(figures.HasEngine);
		Assert.NotEmpty(CProcessMemory.CollectorLines());

		// A buffer of the test's own shows as the process's own on the two systems that give a list.
		if (!OperatingSystem.IsWindows() && !OperatingSystem.IsLinux())
		{
			Assert.Empty(CMemoryMapReader.Read());
			return;
		}
		IReadOnlyList<CMemoryRegion> regions = CMemoryMapReader.Read();
		Assert.Contains(regions, region => region.Kind == EMemoryKind.Private && region.Committed > 0);
		Assert.Contains(regions, region => region.Kind == EMemoryKind.Image && region.Name.Length > 0);
		long own = regions.Where(r => r.Kind == EMemoryKind.Private).Sum(r => r.Committed);
		// Within a factor of the process's own as the system counts it: the two are read apart, and Linux counts what is resident.
		Assert.InRange(own, figures.Private / 8, figures.Private * 2 + figures.Resident * 2);
		Assert.All(regions, region => Assert.DoesNotContain(Path.DirectorySeparatorChar, region.Name));
	}
}
