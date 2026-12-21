namespace OpenHOI3.Content.Memory;

/// <summary>
/// Ours: one allocation of the process's address space (<c>docs/mechanics/logs.md</c>, section 7) - on Windows all that
/// one reservation holds, on Linux one line of the process's map.
/// </summary>
/// <param name="Reserved">The addresses it takes, in bytes.</param>
/// <param name="Committed">What of it is backed: committed on Windows, resident on Linux, which commits nothing ahead.</param>
/// <param name="Kind">Whose it is.</param>
/// <param name="Name">The file's name without its folders, for a mapped file or an image; empty for the process's own.</param>
public sealed record CMemoryRegion(long Reserved, long Committed, EMemoryKind Kind, string Name);
