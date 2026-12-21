namespace OpenHOI3.Content.Memory;

/// <summary>Whose a piece of the process's address space is (<see cref="CMemoryRegion"/>).</summary>
public enum EMemoryKind
{
	/// <summary>The process's own: its heaps, its stacks, what the graphics driver keeps in it.</summary>
	Private,

	/// <summary>A file's or a shared section's pages, mapped in: the playthrough record's file among them.</summary>
	Mapped,

	/// <summary>A program file's: the executable and the libraries it loads.</summary>
	Image,
}
