namespace OpenHOI3.Content.Memory;

/// <summary>
/// Ours: one object of the program's whose size can be told, for the largest of them to be named
/// (<c>docs/mechanics/logs.md</c>, section 7).
/// </summary>
/// <param name="Name">What it is and, where it has one, its own name: a class, a size, a file's name, the node that draws it.</param>
/// <param name="Bytes">What it holds.</param>
/// <param name="About">Whether that is worked out from its size and format rather than counted: a texture's, a mesh's.</param>
public sealed record CMemoryObject(string Name, long Bytes, bool About);
