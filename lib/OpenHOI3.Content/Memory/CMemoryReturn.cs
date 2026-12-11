using System;
using System.Diagnostics;
using System.Runtime;

namespace OpenHOI3.Content.Memory;

/// <summary>
/// Ours: the memory a load has used and let go of given back to the system. A load of a long game allocates several times
/// what it keeps, and the runtime's collector, having grown its heap for it, keeps what it freed committed - nearly twice
/// what is live, until the game's own allocations have used it again. One collection that compacts every generation and
/// decommits what it leaves free gives it back (<c>docs/performance.md</c>, section 12).
///
/// It stops every managed thread while it runs - a second after the longest loads - so it is asked for only where
/// nothing is played: behind the loading screen, before a session's hours begin, and in the tools after a load. It
/// changes nothing in the game: the collector only moves and frees what nothing reaches.
/// </summary>
public static class CMemoryReturn
{
	/// <summary>Collects, compacts and decommits everything, and says what it took and what it gave back.</summary>
	public static CMemoryReturned GiveBack()
	{
		long residentBefore = Environment.WorkingSet;
		long committedBefore = GC.GetGCMemoryInfo().TotalCommittedBytes;
		var watch = Stopwatch.StartNew();
		// The large objects compacted too: .NET 8's aggressive collection leaves their holes unless asked - 1,257 MB of
		// BlackICE's 1960 save - where .NET 9's compacts them anyway.
		GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
		// Aggressive: every generation compacted, and every free part of the heap decommitted. A forced collection
		// compacts as much and leaves the freed regions committed for the heap to grow into again.
		GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
		TimeSpan took = watch.Elapsed;
		GCMemoryInfo after = GC.GetGCMemoryInfo();
		return new CMemoryReturned(took, residentBefore, Environment.WorkingSet, committedBefore, after.TotalCommittedBytes,
			after.HeapSizeBytes, after.FragmentedBytes, after.PinnedObjectsCount);
	}
}
