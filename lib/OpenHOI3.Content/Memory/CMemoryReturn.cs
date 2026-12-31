using System;
using System.Diagnostics;
using System.Runtime;
using System.Runtime.InteropServices;

namespace OpenHOI3.Content.Memory;

/// <summary>
/// Ours: the memory a load has used and let go of given back to the system. A load of a long game allocates several times
/// what it keeps, and the runtime's collector, having grown its heap for it, keeps what it freed committed - nearly twice
/// what is live, until the game's own allocations have used it again. One collection that compacts every generation and
/// decommits what it leaves free gives it back (<c>docs/performance.md</c>, section 12). The C library, whose heap the engine's
/// own objects are in, keeps the holes a load leaves in the same way, and is asked for its whole free pages too where it can be:
/// on Linux (section 49).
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
		ReturnPages();
		TimeSpan took = watch.Elapsed;
		GCMemoryInfo after = GC.GetGCMemoryInfo();
		return new CMemoryReturned(took, residentBefore, Environment.WorkingSet, committedBefore, after.TotalCommittedBytes,
			after.HeapSizeBytes, after.FragmentedBytes, after.PinnedObjectsCount);
	}

	/// <summary>Every whole free page of the C library's heap to the system; nothing where the library is another's.</summary>
	private static void ReturnPages()
	{
		if (!OperatingSystem.IsLinux())
		{
			return;
		}
		try
		{
			malloc_trim(0);
		}
		catch (Exception missing) when (missing is DllNotFoundException or EntryPointNotFoundException)
		{
			// A system whose C library is not GNU's has no such call.
		}
	}

	[DllImport("libc.so.6")]
	private static extern int malloc_trim(nuint pad);
}
