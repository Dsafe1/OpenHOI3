using System;
using System.Runtime.CompilerServices;

namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// A record's chunks in the process's memory (<c>docs/mechanics/playthrough.md</c>, section 4.3): each an array on the
/// pinned heap, which the collector never moves, so that its address holds for as long as its column keeps the array.
/// Holds nothing itself - a chunk given back is the collector's once its column lets go of it - so one serves every record.
/// </summary>
public sealed class CPlaythroughMemoryStore : CPlaythroughStore
{
	public static CPlaythroughMemoryStore Shared { get; } = new();

	public override bool SmallChunks => true;

	internal override unsafe nint Take(int rows, out int[]? array)
	{
		array = GC.AllocateUninitializedArray<int>(rows, pinned: true);
		return (nint)Unsafe.AsPointer(ref array[0]);
	}

	internal override void Give(nint chunk)
	{
	}

	/// <summary>Never let go: it holds nothing.</summary>
	public override void Dispose()
	{
	}
}
