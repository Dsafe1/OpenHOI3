using System;

namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// Where a record's columns keep their rows (<c>docs/mechanics/playthrough.md</c>, section 4.3): chunks of up to
/// <see cref="CPlaythroughColumn.ChunkRows"/> numbers, each at an address that does not move while the column holds it.
/// In memory (<see cref="CPlaythroughMemoryStore"/>), the tests' and the tool's; or in a file of the game's own, mapped
/// (<see cref="CPlaythroughFileStore"/>), the client's. Asked for room by the one thread that writes the record at a time -
/// the hours' worker, the load, or a page packing an index while no hours run - so it takes no lock.
/// </summary>
public abstract class CPlaythroughStore : IDisposable
{
	/// <summary>
	/// The store a new record is made with: a file of its own in <see cref="Folder"/> where one is set - the client sets it
	/// as it starts - else memory.
	/// </summary>
	public static CPlaythroughStore ForNewRecord() =>
		Folder is { } folder ? new CPlaythroughFileStore(folder) : CPlaythroughMemoryStore.Shared;

	/// <summary>
	/// The folder a record's file goes in, or null to keep records in memory: the process's setting, not a game's - each
	/// game made after it is set has a file of its own there (<see cref="CPlaythroughStoreFolder"/>).
	/// </summary>
	public static string? Folder { get; set; }

	/// <summary>Whether a chunk's room may be less than a whole chunk and grow: memory's, where an empty chunk costs its room.</summary>
	public abstract bool SmallChunks { get; }

	/// <summary>Room for <paramref name="rows"/> numbers - a whole chunk's in a file - its address, and the array holding it in memory.</summary>
	internal abstract nint Take(int rows, out int[]? array);

	/// <summary>A chunk of room given back, which the store may hand out again.</summary>
	internal abstract void Give(nint chunk);

	/// <summary>The bytes of the store's file, or nought in memory.</summary>
	public virtual long FileBytes => 0;

	/// <summary>The store's file, or null in memory.</summary>
	public virtual string? FilePath => null;

	public virtual void Dispose()
	{
		GC.SuppressFinalize(this);
	}
}
