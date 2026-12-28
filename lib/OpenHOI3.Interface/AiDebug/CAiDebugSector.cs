using System.Collections.Generic;

namespace OpenHOI3.Interface.AiDebug;

/// <summary>
/// A command's stretch of its agent's line as the AI debugger shows it (<c>docs/mechanics/sectors.md</c>): the command, the one
/// above it, its places, and those of them that are garrison posts and not of the line.
/// </summary>
public sealed record CAiDebugSector(int Command, string Name, string Above, IReadOnlyList<int> Provinces, IReadOnlyList<int> Posts);
