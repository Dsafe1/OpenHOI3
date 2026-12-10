using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Memory;

/// <summary>
/// Ours: what one <see cref="CMemoryReturn.GiveBack"/> took and gave back - the process's resident memory and the
/// collector's committed memory before and after, the heap left and the free space within it that could not be
/// compacted away, in bytes, and the pinned objects it was left around.
/// </summary>
public sealed record CMemoryReturned(TimeSpan Took, long ResidentBefore, long ResidentAfter, long CommittedBefore,
	long CommittedAfter, long Heap, long Fragmented, long Pinned)
{
	/// <summary>
	/// The line for the log, with the collector's settings that decide how much it keeps - which kind, and how hard it
	/// compacts (<c>System.GC.ConserveMemory</c>, from the runtime's configuration) - and the runtime's version.
	/// </summary>
	public override string ToString()
	{
		const double Mb = 1024 * 1024;
		IReadOnlyDictionary<string, object> settings = GC.GetConfigurationVariables();
		string conserve = settings.TryGetValue("GCConserveMem", out object? level) ? level.ToString() ?? "?" : "?";
		string kind = System.Runtime.GCSettings.IsServerGC ? "server" : "workstation";
		return $"Memory given back in {Took.TotalMilliseconds:0} ms: resident {ResidentBefore / Mb:0} -> {ResidentAfter / Mb:0} MB, "
			+ $"the collector's committed {CommittedBefore / Mb:0} -> {CommittedAfter / Mb:0} MB, heap {Heap / Mb:0} MB "
			+ $"of which {Fragmented / Mb:0} MB free between {Pinned} pinned objects "
			+ $"({kind} collector, conserving memory at {conserve}; .NET {Environment.Version}).";
	}
}
