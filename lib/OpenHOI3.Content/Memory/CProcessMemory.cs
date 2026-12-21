using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;

namespace OpenHOI3.Content.Memory;

/// <summary>
/// Ours: the process's memory as the system counts it and the collector's as the runtime does
/// (<c>docs/mechanics/logs.md</c>, section 6). Reading it costs a call to the system and none to the collector: nothing
/// is collected for it, so the heap is as its last collection left it.
/// </summary>
public static class CProcessMemory
{
	/// <summary>The program's own process, kept and refreshed for its figures rather than looked up each time.</summary>
	private static readonly Process Own = Process.GetCurrentProcess();

	private static readonly object Lock = new();

	/// <summary>The process's and the collector's figures now; the engine's are the caller's to add.</summary>
	public static CMemoryFigures Read()
	{
		long own, resident, peak;
		lock (Lock)
		{
			Own.Refresh();
			own = Own.PrivateMemorySize64;
			resident = Own.WorkingSet64;
			peak = Own.PeakWorkingSet64;
		}
		GCMemoryInfo collector = GC.GetGCMemoryInfo();
		// A collection of an older generation counts in each younger one's too: the youngest's count is all of them.
		int collections = GC.CollectionCount(0);
		// Before the first collection the collector has nothing to say of its heap: what is allocated stands for both.
		long heap = collector.HeapSizeBytes > 0 ? collector.HeapSizeBytes : GC.GetTotalMemory(false);
		long committed = collector.TotalCommittedBytes > 0 ? collector.TotalCommittedBytes : heap;
		return new CMemoryFigures(own, resident, peak, heap, committed, collections, GC.CollectionCount(GC.MaxGeneration));
	}

	/// <summary>
	/// The collector in detail, for a report (section 7): each generation as the last collection left it, what is free
	/// within the heap, what waits to be finalised, and what the runtime has allocated and paused for since the start.
	/// </summary>
	public static IReadOnlyList<string> CollectorLines()
	{
		GCMemoryInfo info = GC.GetGCMemoryInfo();
		var lines = new List<string>
		{
			$"heap {Mb(info.HeapSizeBytes)} MB, {Mb(info.FragmentedBytes)} MB of it free between objects; committed "
				+ $"{Mb(info.TotalCommittedBytes)} MB",
		};
		string[] names = { "generation 0", "generation 1", "generation 2", "large objects", "pinned objects" };
		ReadOnlySpan<GCGenerationInfo> generations = info.GenerationInfo;
		for (int index = 0; index < generations.Length && index < names.Length; index++)
		{
			lines.Add($"{names[index],-15} {Mb(generations[index].SizeAfterBytes),8} MB, "
				+ $"{Mb(generations[index].FragmentationAfterBytes)} MB of it free");
		}
		lines.Add($"collections by generation: {GC.CollectionCount(0)}, {GC.CollectionCount(1)}, {GC.CollectionCount(2)}; "
			+ $"paused {GC.GetTotalPauseDuration().TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture)} s in all, "
			+ $"{info.PauseTimePercentage.ToString("0.0", CultureInfo.InvariantCulture)}% of the time");
		lines.Add($"allocated since the start {Mb(GC.GetTotalAllocatedBytes())} MB; "
			+ $"{info.FinalizationPendingCount.ToString("#,0", CultureInfo.InvariantCulture)} objects were waiting to be finalised "
			+ $"at the last collection; {info.PinnedObjectsCount} pinned");
		lines.Add($"the machine's memory {Mb(info.TotalAvailableMemoryBytes)} MB, {Mb(info.MemoryLoadBytes)} MB of it in use; "
			+ $"the collector holds itself back from {Mb(info.HighMemoryLoadThresholdBytes)} MB");
		lines.Add($"{(System.Runtime.GCSettings.IsServerGC ? "server" : "workstation")} collector, "
			+ $"{(info.Concurrent ? "its last collection in the background" : "its last collection blocking")}; "
			+ $".NET {Environment.Version}");
		return lines;
	}

	private static string Mb(long bytes) => (bytes / (1024 * 1024)).ToString("#,0", CultureInfo.InvariantCulture);
}
